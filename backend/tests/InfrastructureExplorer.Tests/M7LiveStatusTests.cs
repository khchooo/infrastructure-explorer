using System.Net;
using System.Net.Http.Json;
using InfrastructureExplorer.Api;
using InfrastructureExplorer.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InfrastructureExplorer.Tests;

[Collection("Database")]
public sealed class M7LiveStatusTests(ExplorerApiFactory factory)
{
    private async Task ResetAndSeedM7Async()
    {
        await factory.ResetAndSeedAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        await SyntheticSeedData.SeedEnterpriseAiAgentReferenceAsync(db);
        await SyntheticSeedData.SeedPublishedWalkthroughDiagramsAsync(db);
        await SyntheticSeedData.SeedPortfolioDomainsAsync(db);
        await M5cExpandedPortfolioSeed.SeedAsync(db);
        await LiveStatusService.SeedBaselineMappingsAsync(db);
        await LiveStatusService.SeedBaselineMappingsAsync(db); // Idempotent
    }

    [Fact]
    public void Normalizer_Evaluates_Fresh_Stale_Unknown_Unmonitored_And_MultiCheck_Precedence()
    {
        var now = new DateTime(2026, 12, 29, 16, 0, 0, DateTimeKind.Utc);

        // Fresh operational state
        var fresh = LiveStatusNormalizer.EvaluateObservation(
            new MonitoringCheckObservation("CHK-1", "operational", now.AddSeconds(-45), "OK"),
            adapterAvailable: true,
            adapterError: string.Empty,
            fetchedAtUtc: now,
            freshnessTtlSeconds: 300);
        Assert.Equal(NormalizedLiveStatus.Operational, fresh.Status);
        Assert.False(fresh.IsStale);
        Assert.Equal(45, fresh.AgeSeconds);

        // Expired TTL -> deterministic Unknown (never Healthy!)
        var stale = LiveStatusNormalizer.EvaluateObservation(
            new MonitoringCheckObservation("CHK-2", "operational", now.AddSeconds(-301), "Old"),
            adapterAvailable: true,
            adapterError: string.Empty,
            fetchedAtUtc: now,
            freshnessTtlSeconds: 300);
        Assert.Equal(NormalizedLiveStatus.Unknown, stale.Status);
        Assert.True(stale.IsStale);
        Assert.Equal(301, stale.AgeSeconds);

        // Unrecognized state -> Unknown
        var unknownRaw = LiveStatusNormalizer.EvaluateObservation(
            new MonitoringCheckObservation("CHK-3", "mystery_state", now.AddSeconds(-10), ""),
            adapterAvailable: true,
            adapterError: string.Empty,
            fetchedAtUtc: now,
            freshnessTtlSeconds: 300);
        Assert.Equal(NormalizedLiveStatus.Unknown, unknownRaw.Status);
        Assert.True(unknownRaw.IsStale);

        // Adapter outage -> Unknown
        var outage = LiveStatusNormalizer.EvaluateObservation(
            null,
            adapterAvailable: false,
            adapterError: "HTTP 503",
            fetchedAtUtc: now,
            freshnessTtlSeconds: 300);
        Assert.Equal(NormalizedLiveStatus.Unknown, outage.Status);
        Assert.True(outage.IsStale);

        // Multi-check aggregation precedence: never mask Unknown behind Operational!
        Assert.Equal(NormalizedLiveStatus.Unmonitored, LiveStatusNormalizer.Aggregate([]));
        Assert.Equal(
            NormalizedLiveStatus.Unknown,
            LiveStatusNormalizer.Aggregate([NormalizedLiveStatus.Operational, NormalizedLiveStatus.Unknown]));
        Assert.Equal(
            NormalizedLiveStatus.Degraded,
            LiveStatusNormalizer.Aggregate([NormalizedLiveStatus.Operational, NormalizedLiveStatus.Unknown, NormalizedLiveStatus.Degraded]));
        Assert.Equal(
            NormalizedLiveStatus.Unavailable,
            LiveStatusNormalizer.Aggregate([NormalizedLiveStatus.Degraded, NormalizedLiveStatus.Unavailable]));
    }

    [Fact]
    public async Task LiveStatus_Reports_Fresh_Stale_Unknown_Unmonitored_Outage_And_Decoupled_Mapping_Crud()
    {
        await ResetAndSeedM7Async();
        using var editorCore = factory.CreateClientAs("editor-core");

        // 1. Baseline snapshot: Operational, Degraded, expired-TTL Unknown, Maintenance, Unavailable, and Unmonitored
        using var snapRes = await editorCore.GetAsync("/api/v1/integrations/live-status/objects?scenario=baseline");
        Assert.Equal(HttpStatusCode.OK, snapRes.StatusCode);
        Assert.Contains("no-store", snapRes.Headers.CacheControl?.ToString() ?? string.Empty);

        var snap = await snapRes.Content.ReadFromJsonAsync<LiveStatusSnapshotResponseDto>(ExplorerApiFactory.JsonOptions);
        Assert.NotNull(snap);
        Assert.True(snap!.Enabled);
        Assert.True(snap.AdapterAvailable);
        Assert.DoesNotContain(snap.Items, i => string.Equals(i.NormalizedStatus, "Healthy", StringComparison.OrdinalIgnoreCase));

        var jira1 = Assert.Single(snap.Items, i => i.ObjectKey == "APP-JIRA-NODE-01");
        Assert.Equal("Operational", jira1.NormalizedStatus);
        Assert.False(jira1.IsStale);
        Assert.NotNull(jira1.ObservedAtUtc);

        var jira2 = Assert.Single(snap.Items, i => i.ObjectKey == "APP-JIRA-NODE-02");
        Assert.Equal("Degraded", jira2.NormalizedStatus);

        var jiraNfs = Assert.Single(snap.Items, i => i.ObjectKey == "STO-JIRA-SHARED-HOME");
        Assert.Equal("Unknown", jiraNfs.NormalizedStatus); // 18m old > 300s TTL -> Unknown!
        Assert.True(jiraNfs.IsStale);

        var vault = Assert.Single(snap.Items, i => i.ObjectKey == "DB-BACKUP-VAULT");
        Assert.Equal("Maintenance", vault.NormalizedStatus);

        var paySwitch = Assert.Single(snap.Items, i => i.ObjectKey == "APP-PAYMENT-SWITCH");
        Assert.Equal("Unavailable", paySwitch.NormalizedStatus);

        var telemetryHub = Assert.Single(snap.Items, i => i.ObjectKey == "SVC-TELEMETRY-HUB");
        Assert.Equal("Unmonitored", telemetryHub.NormalizedStatus);
        Assert.Equal(0, telemetryHub.MappedCheckCount);
        Assert.Null(telemetryHub.ObservedAtUtc);

        // 2. All-stale scenario transitions every mapped object to Unknown while unmapped stays Unmonitored
        var allStale = await editorCore.GetFromJsonAsync<LiveStatusSnapshotResponseDto>(
            "/api/v1/integrations/live-status/objects?scenario=all_stale", ExplorerApiFactory.JsonOptions);
        Assert.Equal(0, allStale!.Summary.OperationalCount);
        Assert.Equal(0, allStale.Summary.DegradedCount);
        Assert.True(allStale.Summary.UnknownCount >= 10);
        Assert.True(allStale.Summary.UnmonitoredCount >= 1);
        Assert.Equal("Unmonitored", Assert.Single(allStale.Items, i => i.ObjectKey == "SVC-TELEMETRY-HUB").NormalizedStatus);

        // 3. Outage scenario reports AdapterAvailable=false & mapped=Unknown without breaking Architecture Mode
        var outage = await editorCore.GetFromJsonAsync<LiveStatusSnapshotResponseDto>(
            "/api/v1/integrations/live-status/objects?scenario=outage", ExplorerApiFactory.JsonOptions);
        Assert.False(outage!.AdapterAvailable);
        Assert.False(string.IsNullOrWhiteSpace(outage.AdapterError));
        Assert.Equal("Unknown", Assert.Single(outage.Items, i => i.ObjectKey == "APP-JIRA-NODE-01").NormalizedStatus);
        Assert.Equal("Unmonitored", Assert.Single(outage.Items, i => i.ObjectKey == "SVC-TELEMETRY-HUB").NormalizedStatus);

        var overviewDuringOutage = await editorCore.GetFromJsonAsync<PortfolioOverviewDto>(
            "/api/v1/portfolio/overview", ExplorerApiFactory.JsonOptions);
        Assert.Equal(7, overviewDuringOutage!.Domains.Length);

        // 4. Adding & removing a check mapping never mutates canonical CatalogObject.RowVersion
        int rowVersionBefore;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            rowVersionBefore = (await db.CatalogObjects.AsNoTracking()
                .SingleAsync(o => o.Id == M5cExpandedPortfolioSeed.ObjSvcTelemetryHubId)).RowVersion;
        }

        using var addMapRes = await editorCore.PostAsJsonAsync(
            "/api/v1/integrations/live-status/mappings",
            new UpsertMonitoringMappingRequest(
                M5cExpandedPortfolioSeed.ObjSvcTelemetryHubId,
                "CHK-SYNTH-TELEMETRY",
                "Synthetic Telemetry Ingest Check",
                120));
        Assert.Equal(HttpStatusCode.OK, addMapRes.StatusCode);
        var createdMap = await addMapRes.Content.ReadFromJsonAsync<MonitoringCheckMappingDto>(ExplorerApiFactory.JsonOptions);
        Assert.NotNull(createdMap);

        // Newly mapped check with no observation in fixture reports Unknown (never Healthy!)
        var hubStatus = await editorCore.GetFromJsonAsync<ObjectLiveStatusDto>(
            $"/api/v1/integrations/live-status/objects/{M5cExpandedPortfolioSeed.ObjSvcTelemetryHubId}",
            ExplorerApiFactory.JsonOptions);
        Assert.Equal("Unknown", hubStatus!.NormalizedStatus);
        Assert.Equal(1, hubStatus.MappedCheckCount);

        using var delRes = await editorCore.DeleteAsync($"/api/v1/integrations/live-status/mappings/{createdMap!.Id}");
        Assert.Equal(HttpStatusCode.OK, delRes.StatusCode);

        // Removing mapping returns object back to Unmonitored and leaves canonical RowVersion unchanged
        var hubAfterDelete = await editorCore.GetFromJsonAsync<ObjectLiveStatusDto>(
            $"/api/v1/integrations/live-status/objects/{M5cExpandedPortfolioSeed.ObjSvcTelemetryHubId}",
            ExplorerApiFactory.JsonOptions);
        Assert.Equal("Unmonitored", hubAfterDelete!.NormalizedStatus);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            var rowVersionAfter = (await db.CatalogObjects.AsNoTracking()
                .SingleAsync(o => o.Id == M5cExpandedPortfolioSeed.ObjSvcTelemetryHubId)).RowVersion;
            Assert.Equal(rowVersionBefore, rowVersionAfter);
        }
    }

    [Fact]
    public async Task LiveStatus_Enforces_ServerSide_Authorization_And_Disabled_Degradation()
    {
        await ResetAndSeedM7Async();

        // 1. Unauthenticated -> 401
        using var anon = factory.CreateClient();
        using var unauthRes = await anon.GetAsync("/api/v1/integrations/live-status/objects");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthRes.StatusCode);

        // 2. viewer-core cannot see Restricted DB-LEDGER-CORE or Payments APP-PAYMENT-SWITCH and cannot create mappings (403)
        using var viewerCore = factory.CreateClientAs("viewer-core");
        var viewerSnap = await viewerCore.GetFromJsonAsync<LiveStatusSnapshotResponseDto>(
            $"/api/v1/integrations/live-status/objects?objectIds={SyntheticSeedData.ObjSvcAuthTokenId}&objectIds={SyntheticSeedData.ObjDbLedgerCoreId}&objectIds={SyntheticSeedData.ObjAppPaymentSwitchId}",
            ExplorerApiFactory.JsonOptions);
        Assert.Single(viewerSnap!.Items);
        Assert.Equal("SVC-AUTH-TOKEN", viewerSnap.Items[0].ObjectKey);

        using var viewerHidden = await viewerCore.GetAsync($"/api/v1/integrations/live-status/objects/{SyntheticSeedData.ObjDbLedgerCoreId}");
        Assert.Equal(HttpStatusCode.NotFound, viewerHidden.StatusCode);

        using var viewerWrite = await viewerCore.PostAsJsonAsync(
            "/api/v1/integrations/live-status/mappings",
            new UpsertMonitoringMappingRequest(SyntheticSeedData.ObjSvcAuthTokenId, "CHK-X", "Viewer attempt", 300));
        Assert.Equal(HttpStatusCode.Forbidden, viewerWrite.StatusCode);

        // 3. editor-payments can read shared SVC-AUTH-TOKEN live status via GRANT-001, but gets 403 trying to edit its mappings
        using var editorPayments = factory.CreateClientAs("editor-payments");
        var payShared = await editorPayments.GetFromJsonAsync<ObjectLiveStatusDto>(
            $"/api/v1/integrations/live-status/objects/{SyntheticSeedData.ObjSvcAuthTokenId}",
            ExplorerApiFactory.JsonOptions);
        Assert.Equal("Operational", payShared!.NormalizedStatus);

        using var payWriteShared = await editorPayments.PostAsJsonAsync(
            "/api/v1/integrations/live-status/mappings",
            new UpsertMonitoringMappingRequest(SyntheticSeedData.ObjSvcAuthTokenId, "CHK-PAY-ILLEGAL", "Cross-workspace attempt", 300));
        Assert.Equal(HttpStatusCode.Forbidden, payWriteShared.StatusCode);

        using var payHiddenLedger = await editorPayments.GetAsync($"/api/v1/integrations/live-status/objects/{SyntheticSeedData.ObjDbLedgerCoreId}");
        Assert.Equal(HttpStatusCode.NotFound, payHiddenLedger.StatusCode);

        // 4. Disabled Live Status adapter degrades cleanly without affecting Architecture Mode (AC-016)
        using var disabledFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Integrations:LiveStatus:Enabled"] = "false",
                });
            });
        });

        using var disabledClient = disabledFactory.CreateClient();
        disabledClient.DefaultRequestHeaders.Add(SyntheticDevAuthMiddleware.DevUserHeader, "editor-core");

        var disabledHealth = await disabledClient.GetFromJsonAsync<LiveStatusAdapterHealthDto>(
            "/api/v1/integrations/live-status/health", ExplorerApiFactory.JsonOptions);
        Assert.False(disabledHealth!.Enabled);
        Assert.False(disabledHealth.CanManageMappings);

        var disabledSnap = await disabledClient.GetFromJsonAsync<LiveStatusSnapshotResponseDto>(
            "/api/v1/integrations/live-status/objects", ExplorerApiFactory.JsonOptions);
        Assert.False(disabledSnap!.Enabled);
        Assert.Empty(disabledSnap.Items);

        using var disabledWrite = await disabledClient.PostAsJsonAsync(
            "/api/v1/integrations/live-status/mappings",
            new UpsertMonitoringMappingRequest(SyntheticSeedData.ObjSvcAuthTokenId, "CHK-DIS", "Disabled", 300));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, disabledWrite.StatusCode);

        var domainMap = await disabledClient.GetFromJsonAsync<EnterpriseDomainMapDto>(
            "/api/v1/enterprise-map/domains", ExplorerApiFactory.JsonOptions);
        Assert.Equal(7, domainMap!.PublishedDiagramCount);
    }
}
