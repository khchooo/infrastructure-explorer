using System.Net;
using System.Net.Http.Json;
using InfrastructureExplorer.Domain;
using InfrastructureExplorer.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InfrastructureExplorer.Tests;

[Collection("Database")]
public sealed class M6JiraIntegrationsTests(ExplorerApiFactory factory)
{
    private async Task ResetAndSeedCoreWithoutJiraAsync()
    {
        await factory.ResetAndSeedAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        await SyntheticSeedData.SeedEnterpriseAiAgentReferenceAsync(db);
        await SyntheticSeedData.SeedPublishedWalkthroughDiagramsAsync(db);
        await SyntheticSeedData.SeedPortfolioDomainsAsync(db);
        await M5cExpandedPortfolioSeed.SeedAsync(db);
    }

    [Fact]
    public async Task JiraSync_DryRun_KeyRename_ConflictPreservation_And_OutageStale_Work_EndToEnd()
    {
        await ResetAndSeedCoreWithoutJiraAsync();

        using var editorCore = factory.CreateClientAs("editor-core");
        using var adminSec = factory.CreateClientAs("admin-sec");

        // 1. Dry-run validates records and reports conflicts/unmapped WITHOUT writing any rows
        using var dryRes = await editorCore.PostAsJsonAsync(
            "/api/v1/integrations/jira/sync",
            new JiraSyncRequest("all", DryRun: true, Scenario: "baseline"));
        Assert.Equal(HttpStatusCode.OK, dryRes.StatusCode);
        var dry = await dryRes.Content.ReadFromJsonAsync<JiraSyncResultDto>(ExplorerApiFactory.JsonOptions);
        Assert.NotNull(dry);
        Assert.True(dry!.IsDryRun);
        Assert.Equal(10, dry.AssetsSeen);
        Assert.Equal(0, dry.AssetsUpserted);
        Assert.Equal(1, dry.AssetsUnmapped);
        Assert.Equal(1, dry.AssetsConflicted);
        Assert.Equal(9, dry.DebtSeen);
        Assert.Equal(0, dry.DebtUpserted);
        Assert.Equal(1, dry.DebtUnmapped);

        var assetsBeforeApply = await adminSec.GetFromJsonAsync<JiraAssetsResponseDto>(
            "/api/v1/integrations/jira/assets", ExplorerApiFactory.JsonOptions);
        Assert.Empty(assetsBeforeApply!.Items);

        // 2. Real baseline fixture sync upserts assets & debt without mutating authoritative Explorer objects
        using var syncRes = await adminSec.PostAsJsonAsync(
            "/api/v1/integrations/jira/sync",
            new JiraSyncRequest("all", DryRun: false, Scenario: "baseline"));
        Assert.Equal(HttpStatusCode.OK, syncRes.StatusCode);
        var sync = await syncRes.Content.ReadFromJsonAsync<JiraSyncResultDto>(ExplorerApiFactory.JsonOptions);
        Assert.Equal(10, sync!.AssetsUpserted);
        Assert.Equal(9, sync.DebtUpserted);
        Assert.Equal(1, sync.AssetsConflicted);
        Assert.Equal(1, sync.AssetsUnmapped);
        Assert.Equal(1, sync.DebtUnmapped);

        // Verify authoritative Explorer object owner was NOT overwritten by conflicting Jira Asset owner!
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            var authTokenObj = await db.CatalogObjects.AsNoTracking()
                .SingleAsync(o => o.Id == SyntheticSeedData.ObjSvcAuthTokenId);
            Assert.NotEqual("Legacy IAM Operations", authTokenObj.OwnerTeam);
        }

        // Verify asset conflict & unmapped flags
        var adminAssets = await adminSec.GetFromJsonAsync<JiraAssetsResponseDto>(
            "/api/v1/integrations/jira/assets", ExplorerApiFactory.JsonOptions);
        Assert.Equal(10, adminAssets!.Items.Count);
        Assert.Equal(8, adminAssets.MappedCount);
        Assert.Equal(1, adminAssets.UnmappedCount);
        Assert.Equal(1, adminAssets.ConflictCount);
        var conflictAsset = Assert.Single(adminAssets.Items, a => a.ExternalAssetId == "JA-10003");
        Assert.Equal("Conflict", conflictAsset.MappingStatus);
        Assert.Contains("preserved unchanged", conflictAsset.ConflictNotes);
        var unmappedAsset = Assert.Single(adminAssets.Items, a => a.ExternalAssetId == "JA-99001");
        Assert.Equal("Unmapped", unmappedAsset.MappingStatus);

        // Verify lifecycle & progress rules (GOV-TD-005, GOV-TD-006, GOV-TD-007)
        var adminDebt = await adminSec.GetFromJsonAsync<JiraTechDebtResponseDto>(
            "/api/v1/integrations/jira/tech-debt?includeResolved=true", ExplorerApiFactory.JsonOptions);
        Assert.Equal(9, adminDebt!.Items.Count);
        Assert.Equal(8, adminDebt.Summary.ActiveCount); // TDM-108 is Resolved; Deferred TDM-106 stays Active
        Assert.Equal(1, adminDebt.Summary.ResolvedCount);
        Assert.Equal(1, adminDebt.Summary.DeferredOrAcceptedCount);
        Assert.Equal(1, adminDebt.Summary.UnmappedCount);
        Assert.True(adminDebt.Summary.UnknownCostCount >= 2); // TDM-103 and TDM-999 have unknown cost != 0

        var tdm101 = Assert.Single(adminDebt.Items, d => d.JiraIssueId == "JI-10101");
        Assert.Equal("TDM-101", tdm101.JiraIssueKey);
        Assert.Equal(2, tdm101.CompletedEligibleTasks);
        Assert.Equal(5, tdm101.TotalEligibleTasks);
        Assert.Equal(40, tdm101.ProgressPercent); // Cancelled REM-106 excluded!

        var tdm103 = Assert.Single(adminDebt.Items, d => d.JiraIssueId == "JI-10103");
        Assert.Null(tdm103.ProgressPercent); // 0 eligible tasks = N/A
        Assert.Null(tdm103.PrincipalEstimate); // Unknown != 0

        var tdm104 = Assert.Single(adminDebt.Items, d => d.JiraIssueId == "JI-10104");
        Assert.Equal(100, tdm104.ProgressPercent); // 2/2 Done
        Assert.Equal("Validation", tdm104.LifecycleStatus);
        Assert.True(tdm104.IsActive); // All tasks done does NOT auto-resolve!

        var tdm106 = Assert.Single(adminDebt.Items, d => d.JiraIssueId == "JI-10106");
        Assert.Equal("Deferred", tdm106.LifecycleStatus);
        Assert.True(tdm106.IsActive);
        Assert.True(tdm106.IsDeferredOrAccepted);

        // 3. Key rename re-sync updates in place with ZERO duplicate rows (GOV-TD-001)
        using var renameRes = await adminSec.PostAsJsonAsync(
            "/api/v1/integrations/jira/sync",
            new JiraSyncRequest("all", DryRun: false, Scenario: "key_rename"));
        Assert.Equal(HttpStatusCode.OK, renameRes.StatusCode);

        var assetsAfterRename = await adminSec.GetFromJsonAsync<JiraAssetsResponseDto>(
            "/api/v1/integrations/jira/assets", ExplorerApiFactory.JsonOptions);
        Assert.Equal(10, assetsAfterRename!.Items.Count);
        Assert.Single(assetsAfterRename.Items, a => a.ExternalAssetId == "JA-10001" && a.ExternalAssetKey == "AST-8001");
        Assert.DoesNotContain(assetsAfterRename.Items, a => a.ExternalAssetKey == "AST-1001");

        var debtAfterRename = await adminSec.GetFromJsonAsync<JiraTechDebtResponseDto>(
            "/api/v1/integrations/jira/tech-debt?includeResolved=true", ExplorerApiFactory.JsonOptions);
        Assert.Equal(9, debtAfterRename!.Items.Count);
        Assert.Single(debtAfterRename.Items, d => d.JiraIssueId == "JI-10101" && d.JiraIssueKey == "TDM-901");
        Assert.DoesNotContain(debtAfterRename.Items, d => d.JiraIssueKey == "TDM-101");

        // 4. Simulated outage preserves ALL active debt & assets marked STALE (never resolves or deletes! GOV-TD-008)
        using var outageRes = await adminSec.PostAsJsonAsync(
            "/api/v1/integrations/jira/sync",
            new JiraSyncRequest("all", DryRun: false, Scenario: "outage"));
        Assert.Equal(HttpStatusCode.OK, outageRes.StatusCode);
        var outage = await outageRes.Content.ReadFromJsonAsync<JiraSyncResultDto>(ExplorerApiFactory.JsonOptions);
        Assert.Equal("Stale", outage!.Status);

        var debtDuringOutage = await adminSec.GetFromJsonAsync<JiraTechDebtResponseDto>(
            "/api/v1/integrations/jira/tech-debt?includeResolved=true", ExplorerApiFactory.JsonOptions);
        Assert.True(debtDuringOutage!.Health.IsStale);
        Assert.Equal("Stale", debtDuringOutage.Health.Status);
        Assert.NotNull(debtDuringOutage.Health.LastSuccessfulSyncAtUtc);
        Assert.Equal(9, debtDuringOutage.Items.Count);
        Assert.Equal(8, debtDuringOutage.Summary.ActiveCount); // Still active, NOT marked resolved!
        Assert.All(debtDuringOutage.Items, item => Assert.True(item.IsStale));

        // 5. Recovery sync clears stale flag cleanly
        using var recoverRes = await adminSec.PostAsJsonAsync(
            "/api/v1/integrations/jira/sync",
            new JiraSyncRequest("all", DryRun: false, Scenario: "baseline"));
        Assert.Equal(HttpStatusCode.OK, recoverRes.StatusCode);
        var debtRecovered = await adminSec.GetFromJsonAsync<JiraTechDebtResponseDto>(
            "/api/v1/integrations/jira/tech-debt?includeResolved=true", ExplorerApiFactory.JsonOptions);
        Assert.False(debtRecovered!.Health.IsStale);
        Assert.All(debtRecovered.Items, item => Assert.False(item.IsStale));
    }

    [Fact]
    public async Task JiraEndpoints_Enforce_FailClosed_Authorization_Deduplicated_Overlay_And_Disabled_Degradation()
    {
        await ResetAndSeedCoreWithoutJiraAsync();

        // Seed baseline Jira fixtures idempotently
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            await JiraIntegrationService.SeedBaselineFixturesAsync(db);
            await JiraIntegrationService.SeedBaselineFixturesAsync(db); // Second call is a no-op
        }

        // 1. Unauthenticated -> 401
        using var anon = factory.CreateClient();
        using var unauthStatus = await anon.GetAsync("/api/v1/integrations/jira/status");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthStatus.StatusCode);

        // 2. Viewer cannot run sync -> 403; cannot see Restricted TDM-105, HighlyRestricted TDM-107, or Payments TDM-106
        using var viewerCore = factory.CreateClientAs("viewer-core");
        using var viewerSync = await viewerCore.PostAsJsonAsync(
            "/api/v1/integrations/jira/sync",
            new JiraSyncRequest("all", DryRun: true, Scenario: "baseline"));
        Assert.Equal(HttpStatusCode.Forbidden, viewerSync.StatusCode);

        using var viewerDebtRes = await viewerCore.GetAsync("/api/v1/integrations/jira/tech-debt?includeResolved=true");
        Assert.Equal(HttpStatusCode.OK, viewerDebtRes.StatusCode);
        Assert.Contains("no-store", viewerDebtRes.Headers.CacheControl?.ToString() ?? string.Empty);
        var viewerDebt = await viewerDebtRes.Content.ReadFromJsonAsync<JiraTechDebtResponseDto>(ExplorerApiFactory.JsonOptions);
        Assert.NotNull(viewerDebt);
        Assert.DoesNotContain(viewerDebt!.Items, d => d.JiraIssueKey == "TDM-105"); // Restricted Core Ledger hidden
        Assert.DoesNotContain(viewerDebt.Items, d => d.JiraIssueKey == "TDM-106"); // Payments hidden
        Assert.DoesNotContain(viewerDebt.Items, d => d.JiraIssueKey == "TDM-107"); // HighlyRestricted HSM hidden
        Assert.Contains(viewerDebt.Items, d => d.JiraIssueKey == "TDM-101"); // Internal Core visible
        Assert.Equal(1, viewerDebt.Summary.CriticalCount); // Only TDM-101 (NOT TDM-105 or TDM-107!)

        // Viewer diagram overlay must NOT leak Restricted DB-LEDGER-CORE debt count (GOV-TD-003, GOV-TD-009)
        var viewerOverlay = await viewerCore.GetFromJsonAsync<JiraOverlayResponseDto>(
            $"/api/v1/integrations/jira/overlay?objectIds={SyntheticSeedData.ObjSvcAuthTokenId}&objectIds={SyntheticSeedData.ObjDbLedgerCoreId}",
            ExplorerApiFactory.JsonOptions);
        Assert.Single(viewerOverlay!.Badges, b => b.ObjectId == SyntheticSeedData.ObjSvcAuthTokenId && b.ActiveDebtCount == 1);
        Assert.DoesNotContain(viewerOverlay.Badges, b => b.ObjectId == SyntheticSeedData.ObjDbLedgerCoreId);

        // 3. editor-payments sees Payments TDM-106 AND shared TDM-101 linked ONLY to SVC-AUTH-TOKEN (not APP-DIGITAL-BANKING!)
        using var editorPayments = factory.CreateClientAs("editor-payments");
        var payDebt = await editorPayments.GetFromJsonAsync<JiraTechDebtResponseDto>(
            "/api/v1/integrations/jira/tech-debt?includeResolved=true", ExplorerApiFactory.JsonOptions);
        Assert.Equal(2, payDebt!.Items.Count);
        Assert.Contains(payDebt.Items, d => d.JiraIssueKey == "TDM-106");
        var sharedTdm101 = Assert.Single(payDebt.Items, d => d.JiraIssueKey == "TDM-101");
        Assert.Single(sharedTdm101.LinkedObjects);
        Assert.Equal("SVC-AUTH-TOKEN", sharedTdm101.LinkedObjects[0].ObjectKey);

        // editor-payments requesting unauthorized Core Ledger object summary gets 404 (not 403 existence leak)
        using var payHiddenObj = await editorPayments.GetAsync($"/api/v1/integrations/jira/objects/{SyntheticSeedData.ObjDbLedgerCoreId}");
        Assert.Equal(HttpStatusCode.NotFound, payHiddenObj.StatusCode);

        // 4. Disabled Jira integration degrades cleanly without affecting core M2-M5C workflows
        using var disabledFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Integrations:Jira:Enabled"] = "false",
                });
            });
        });

        using var disabledClient = disabledFactory.CreateClient();
        disabledClient.DefaultRequestHeaders.Add(InfrastructureExplorer.Api.SyntheticDevAuthMiddleware.DevUserHeader, "editor-core");

        var disabledStatus = await disabledClient.GetFromJsonAsync<JiraIntegrationStatusDto>(
            "/api/v1/integrations/jira/status", ExplorerApiFactory.JsonOptions);
        Assert.False(disabledStatus!.Enabled);
        Assert.Equal("Disabled", disabledStatus.AssetsConnector.Status);
        Assert.False(disabledStatus.CanSync);

        var disabledDebt = await disabledClient.GetFromJsonAsync<JiraTechDebtResponseDto>(
            "/api/v1/integrations/jira/tech-debt", ExplorerApiFactory.JsonOptions);
        Assert.False(disabledDebt!.Enabled);
        Assert.Empty(disabledDebt.Items);

        using var disabledSync = await disabledClient.PostAsJsonAsync(
            "/api/v1/integrations/jira/sync",
            new JiraSyncRequest("all", false, "baseline"));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, disabledSync.StatusCode);

        // Core portfolio overview remains 100% operational when Jira integration is disabled
        var overview = await disabledClient.GetFromJsonAsync<PortfolioOverviewDto>(
            "/api/v1/portfolio/overview", ExplorerApiFactory.JsonOptions);
        Assert.Equal(7, overview!.Domains.Length);
    }
}
