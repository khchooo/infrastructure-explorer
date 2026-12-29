using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using InfrastructureExplorer.Domain;
using InfrastructureExplorer.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InfrastructureExplorer.Tests;

[Collection("Database")]
public sealed class M9SimulationPresentationTests(ExplorerApiFactory factory)
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly Guid ObjGwEngProxyId = Guid.Parse("22222222-2222-2222-2222-222222222227");
    private static readonly Guid ObjJiraNode01Id = Guid.Parse("22222222-2222-2222-2222-222222222228");
    private static readonly Guid ObjJiraNode02Id = Guid.Parse("22222222-2222-2222-2222-222222222229");
    private static readonly Guid ObjDbJiraSharedId = Guid.Parse("22222222-2222-2222-2222-22222222222a");
    private static readonly Guid ObjDbBackupVaultId = Guid.Parse("22222222-2222-2222-2222-222222222226");
    private static readonly Guid ObjSvcTelemetryHubId = Guid.Parse("22222222-2222-2222-2222-222222222230");
    private static readonly Guid DiaJiraDcId = Guid.Parse("55555555-5555-5555-5555-555555555507");

    private async Task ResetAndSeedM9Async()
    {
        await factory.ResetAndSeedAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        await SyntheticSeedData.SeedEnterpriseAiAgentReferenceAsync(db);
        await SyntheticSeedData.SeedPublishedWalkthroughDiagramsAsync(db);
        await SyntheticSeedData.SeedPortfolioDomainsAsync(db);
        await M5cExpandedPortfolioSeed.SeedAsync(db);
        await SimulationPresentationService.SeedBaselineM9Async(db);
        await SimulationPresentationService.SeedBaselineM9Async(db); // Idempotent
    }

    [Fact]
    public void M9_DeterministicEngine_Verifies_Quorums_NoArrowInference_UnknownNotHealthy_And_HardCycles()
    {
        var app = Guid.NewGuid();
        var p1 = Guid.NewGuid();
        var p2 = Guid.NewGuid();
        var p3 = Guid.NewGuid();
        var opt = Guid.NewGuid();
        var unrelated = Guid.NewGuid();

        var rules = new List<DependencyRuleInput>
        {
            new(Guid.NewGuid(), app, "2-of-3 Compute Pool", false, QuorumMode.K_OF_N, 2, [p1, p2, p3]),
            new(Guid.NewGuid(), app, "Optional Metrics", true, QuorumMode.ALL, 1, [opt]),
        };

        // AC-019: Acyclic hard rules pass; adding hard cycle fails
        Assert.False(DeterministicSimulationEngine.HasHardDependencyCycle(rules));
        var cyclicRules = rules.Append(new DependencyRuleInput(Guid.NewGuid(), p1, "Bad Cycle", false, QuorumMode.ALL, 1, [app]));
        Assert.True(DeterministicSimulationEngine.HasHardDependencyCycle(cyclicRules));

        // AC-010: Failing unrelated node with no rule does not propagate
        var noRuleEval = DeterministicSimulationEngine.Evaluate([app, p1, p2, p3, opt, unrelated], rules, new HashSet<Guid> { unrelated }, new HashSet<Guid>());
        Assert.Equal(SimulatedObjectState.AssumedAvailable, noRuleEval[app].State);
        Assert.Equal(SimulatedObjectState.DirectlyFailed, noRuleEval[unrelated].State);

        // AC-017: 2-of-3 quorum — 1 failed => RedundancyDegraded; 2 failed => Unavailable
        var degEval = DeterministicSimulationEngine.Evaluate([app, p1, p2, p3, opt], rules, new HashSet<Guid> { p1 }, new HashSet<Guid>());
        Assert.Equal(SimulatedObjectState.RedundancyDegraded, degEval[app].State);

        var unavailEval = DeterministicSimulationEngine.Evaluate([app, p1, p2, p3, opt], rules, new HashSet<Guid> { p1, p2 }, new HashSet<Guid>());
        Assert.Equal(SimulatedObjectState.Unavailable, unavailEval[app].State);

        // Optional provider failure => OptionalDegraded
        var optEval = DeterministicSimulationEngine.Evaluate([app, p1, p2, p3, opt], rules, new HashSet<Guid> { opt }, new HashSet<Guid>());
        Assert.Equal(SimulatedObjectState.OptionalDegraded, optEval[app].State);

        // AC-020: 1 failed + 1 unknown leaves only 1 known available < 2 required => Unknown (never healthy!)
        var unkEval = DeterministicSimulationEngine.Evaluate([app, p1, p2, p3, opt], rules, new HashSet<Guid> { p1 }, new HashSet<Guid> { p2 });
        Assert.Equal(SimulatedObjectState.Unknown, unkEval[app].State);
    }

    [Fact]
    public async Task M9_ApiSimulation_Enforces_AC010_AC017_AC018_AC019_AC020_And_ZeroCanonicalWrites()
    {
        await ResetAndSeedM9Async();
        using var editorCore = factory.CreateClientAs("editor-core");

        int rowVersionBefore;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            rowVersionBefore = (await db.CatalogObjects.AsNoTracking().FirstAsync(o => o.Id == ObjGwEngProxyId)).RowVersion;
        }

        // AC-010: Failing DB-BACKUP-VAULT (communication arrow only, no dependency rule) causes ZERO propagation
        var backupFailResp = await editorCore.PostAsJsonAsync("/api/v1/simulations/evaluate", new EvaluateSimulationRequest(
            FailedObjectIds: [ObjDbBackupVaultId],
            DiagramId: DiaJiraDcId));
        Assert.Equal(HttpStatusCode.OK, backupFailResp.StatusCode);
        var backupFail = await backupFailResp.Content.ReadFromJsonAsync<SimulationEvaluationResponseDto>(JsonOpts);
        Assert.NotNull(backupFail);
        Assert.True(backupFail.IsolatedFromRealSystems);
        Assert.False(backupFail.MutatesCanonicalState);
        Assert.Equal("DirectlyFailed", backupFail.Results.Single(r => r.ObjectId == ObjDbBackupVaultId).State);
        Assert.Equal("AssumedAvailable", backupFail.Results.Single(r => r.ObjectId == ObjGwEngProxyId).State);

        // AC-017a: Failing Jira Node 01 alone -> GW-ENG-PROXY is RedundancyDegraded (Node 02 satisfies 1-of-2 quorum)
        var node1Fail = await (await editorCore.PostAsJsonAsync("/api/v1/simulations/evaluate", new EvaluateSimulationRequest(
            FailedObjectIds: [ObjJiraNode01Id],
            DiagramId: DiaJiraDcId))).Content.ReadFromJsonAsync<SimulationEvaluationResponseDto>(JsonOpts);
        Assert.Equal("RedundancyDegraded", node1Fail!.Results.Single(r => r.ObjectId == ObjGwEngProxyId).State);

        // AC-017b: Failing BOTH Jira Node 01 and Node 02 -> GW-ENG-PROXY is Unavailable
        var bothNodesFail = await (await editorCore.PostAsJsonAsync("/api/v1/simulations/evaluate", new EvaluateSimulationRequest(
            FailedObjectIds: [ObjJiraNode01Id, ObjJiraNode02Id],
            DiagramId: DiaJiraDcId))).Content.ReadFromJsonAsync<SimulationEvaluationResponseDto>(JsonOpts);
        Assert.Equal("Unavailable", bothNodesFail!.Results.Single(r => r.ObjectId == ObjGwEngProxyId).State);

        // AC-017c: Failing Shared DB -> GW-ENG-PROXY, Node 01, Node 02 all Unavailable
        var dbFail = await (await editorCore.PostAsJsonAsync("/api/v1/simulations/evaluate", new EvaluateSimulationRequest(
            FailedObjectIds: [ObjDbJiraSharedId],
            DiagramId: DiaJiraDcId))).Content.ReadFromJsonAsync<SimulationEvaluationResponseDto>(JsonOpts);
        Assert.Equal("Unavailable", dbFail!.Results.Single(r => r.ObjectId == ObjGwEngProxyId).State);
        Assert.Equal("Unavailable", dbFail.Results.Single(r => r.ObjectId == ObjJiraNode01Id).State);
        Assert.Equal("Unavailable", dbFail.Results.Single(r => r.ObjectId == ObjJiraNode02Id).State);

        // Optional capability degradation: failing SVC-TELEMETRY-HUB -> GW-ENG-PROXY is OptionalDegraded
        var optFail = await (await editorCore.PostAsJsonAsync("/api/v1/simulations/evaluate", new EvaluateSimulationRequest(
            FailedObjectIds: [ObjSvcTelemetryHubId],
            DiagramId: DiaJiraDcId))).Content.ReadFromJsonAsync<SimulationEvaluationResponseDto>(JsonOpts);
        Assert.Equal("OptionalDegraded", optFail!.Results.Single(r => r.ObjectId == ObjGwEngProxyId).State);

        // AC-020: Unknown DB -> GW-ENG-PROXY is Unknown (never AssumedAvailable!)
        var unkDb = await (await editorCore.PostAsJsonAsync("/api/v1/simulations/evaluate", new EvaluateSimulationRequest(
            UnknownObjectIds: [ObjDbJiraSharedId],
            DiagramId: DiaJiraDcId))).Content.ReadFromJsonAsync<SimulationEvaluationResponseDto>(JsonOpts);
        Assert.Equal("Unknown", unkDb!.Results.Single(r => r.ObjectId == ObjGwEngProxyId).State);

        // AC-018: Cross-view shared canonical SVC-AUTH-TOKEN outage impacts BOTH Digital Banking and Enterprise AI Agent
        var sharedAuthFail = await (await editorCore.PostAsJsonAsync("/api/v1/simulations/evaluate", new EvaluateSimulationRequest(
            FailedObjectIds: [SyntheticSeedData.ObjSvcAuthTokenId]))).Content.ReadFromJsonAsync<SimulationEvaluationResponseDto>(JsonOpts);
        Assert.Equal("Unavailable", sharedAuthFail!.Results.Single(r => r.ObjectId == SyntheticSeedData.ObjAppDigitalBankingId).State);
        Assert.Equal("Unavailable", sharedAuthFail.Results.Single(r => r.ObjectId == SyntheticSeedData.ObjAppAiAgentId).State);

        // AC-019: Creating cyclic hard dependency rule (Node 01 -> GW-ENG-PROXY) rejected with 422 DEPENDENCY_RULE_CYCLE
        var cycleResp = await editorCore.PostAsJsonAsync("/api/v1/dependency-rules", new CreateDependencyRuleRequest(
            DependentObjectId: ObjJiraNode01Id,
            GroupName: "Invalid Cyclic Hard Rule",
            IsOptional: false,
            QuorumMode: "ALL",
            QuorumK: 1,
            ProviderObjectIds: [ObjGwEngProxyId],
            Description: "Should be rejected by cycle validator",
            OwnerTeam: "QA"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, cycleResp.StatusCode);
        var cycleErr = await cycleResp.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOpts);
        Assert.Equal("DEPENDENCY_RULE_CYCLE", cycleErr?.Code);

        // Confirm zero canonical state mutation
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            var rowVersionAfter = (await db.CatalogObjects.AsNoTracking().FirstAsync(o => o.Id == ObjGwEngProxyId)).RowVersion;
            Assert.Equal(rowVersionBefore, rowVersionAfter);
        }
    }

    [Fact]
    public async Task M9_SavedScenarios_PinnedPresentations_And_ServerAuthIsolation()
    {
        await ResetAndSeedM9Async();
        using var admin = factory.CreateClientAs("admin-sec");
        using var editorCore = factory.CreateClientAs("editor-core");
        using var viewer = factory.CreateClientAs("viewer-core");

        // 1. Viewer cannot create dependency rules, scenarios, or presentations (403)
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync("/api/v1/scenarios", new CreateSimulationScenarioRequest(
            SyntheticSeedData.WsCoreId, "Denied Viewer Scenario", null, DiaJiraDcId, null, [ObjJiraNode01Id], [], null))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync("/api/v1/presentations", new CreatePresentationRequest(
            SyntheticSeedData.WsCoreId, "Denied Viewer Deck", null))).StatusCode);

        // 2. AC-034: Pinned presentation playback uses exact pinned v2 release + SensitiveModeForcedOff=true
        var playbackResp = await viewer.GetAsync($"/api/v1/presentations/{SimulationPresentationService.PresentationExecDeckId}/playback");
        Assert.Equal(HttpStatusCode.OK, playbackResp.StatusCode);
        var playback = await playbackResp.Content.ReadFromJsonAsync<PresentationPlaybackDto>(JsonOpts);
        Assert.NotNull(playback);
        Assert.True(playback.SensitiveModeForcedOff);
        Assert.Equal(3, playback.Slides.Count);
        Assert.All(playback.Slides, s =>
        {
            Assert.True(s.SensitiveModeForcedOff);
            Assert.NotNull(s.PinnedReleaseGraph);
            Assert.Equal("Published", s.PinnedReleaseGraph!.State);
        });
        // Slide 2 replays Jira Node 01 Failover simulation overlay deterministically
        var slide2 = playback.Slides[1];
        Assert.NotNull(slide2.SimulationOverlay);
        Assert.Equal("RedundancyDegraded", slide2.SimulationOverlay!.Results.Single(r => r.ObjectId == ObjGwEngProxyId).State);

        // 3. AC-024: Hidden Restricted provider in a rule never leaks its key/ID to viewer-core and yields Unknown!
        var restrictedRuleResp = await admin.PostAsJsonAsync("/api/v1/dependency-rules", new CreateDependencyRuleRequest(
            DependentObjectId: SyntheticSeedData.ObjAppAiAgentId,
            GroupName: "Restricted Ledger Settlement Dependency",
            IsOptional: false,
            QuorumMode: "ALL",
            QuorumK: 1,
            ProviderObjectIds: [SyntheticSeedData.ObjDbLedgerCoreId],
            Description: "Synthetic hidden-provider auth test",
            OwnerTeam: "Security"));
        Assert.Equal(HttpStatusCode.Created, restrictedRuleResp.StatusCode);

        var viewerRulesResp = await viewer.GetAsync($"/api/v1/dependency-rules?objectId={SyntheticSeedData.ObjAppAiAgentId}");
        var viewerRulesRaw = await viewerRulesResp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("DB-LEDGER-CORE", viewerRulesRaw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(SyntheticSeedData.ObjDbLedgerCoreId.ToString(), viewerRulesRaw, StringComparison.OrdinalIgnoreCase);

        var viewerSim = await (await viewer.PostAsJsonAsync("/api/v1/simulations/evaluate", new EvaluateSimulationRequest())).Content.ReadFromJsonAsync<SimulationEvaluationResponseDto>(JsonOpts);
        Assert.NotNull(viewerSim);
        // Viewer cannot assess the Restricted provider -> AI Agent evaluates as Unknown ("impact cannot be fully assessed"), NOT AssumedAvailable!
        Assert.Equal("Unknown", viewerSim.Results.Single(r => r.ObjectId == SyntheticSeedData.ObjAppAiAgentId).State);

        // 4. Scenario create & delete lifecycle
        var createScen = await editorCore.PostAsJsonAsync("/api/v1/scenarios", new CreateSimulationScenarioRequest(
            SyntheticSeedData.WsCoreId,
            "M9 Custom Scenario",
            "Verify scenario persistence",
            DiaJiraDcId,
            null,
            [ObjJiraNode02Id],
            [],
            "Synthetic assumption"));
        Assert.Equal(HttpStatusCode.Created, createScen.StatusCode);
        var created = await createScen.Content.ReadFromJsonAsync<SimulationScenarioDto>(JsonOpts);
        Assert.NotNull(created);
        Assert.Equal(HttpStatusCode.OK, (await editorCore.DeleteAsync($"/api/v1/scenarios/{created.Id}")).StatusCode);
    }
}
