using System.Net;
using System.Net.Http.Json;
using InfrastructureExplorer.Domain;
using InfrastructureExplorer.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InfrastructureExplorer.Tests;

[Collection("Database")]
public sealed class M4EnterpriseMapIntegrationTests(ExplorerApiFactory factory)
{
    [Fact]
    public async Task E2E_M1_01_Published_Provenance_And_Draft_Isolation_EndToEnd()
    {
        await factory.ResetAndSeedAsync();
        using var editor = factory.CreateClientAs("editor-core");
        using var viewer = factory.CreateClientAs("viewer-core");

        var svcAuthId = SyntheticSeedData.ObjSvcAuthTokenId;
        var appDigitalId = SyntheticSeedData.ObjAppDigitalBankingId;
        var appAiId = SyntheticSeedData.ObjAppAiAgentId;

        // Step 1: Create draft v1 of DIA-CHANNELS-01 and DIA-AI-AGENT-01 without publishing.
        async Task<Guid> CreateDiagramAsync(string title)
        {
            using var res = await editor.PostAsJsonAsync("/api/v1/diagrams",
                new CreateBuilderDiagram(SyntheticSeedData.WsCoreId, title, false));
            Assert.Equal(HttpStatusCode.Created, res.StatusCode);
            return await res.Content.ReadFromJsonAsync<Guid>();
        }

        var diagChannels = await CreateDiagramAsync("DIA-CHANNELS-01");
        var diagAiAgent = await CreateDiagramAsync("DIA-AI-AGENT-01");

        using var saveCh = await editor.PutAsJsonAsync($"/api/v1/diagrams/{diagChannels}/draft",
            new SaveBuilderDraft(1, new BuilderDraft(
                [new(appDigitalId, 40, 80), new(svcAuthId, 340, 80)],
                [new(SyntheticSeedData.RelDigitalBankingAuthId, "animated")])));
        Assert.Equal(HttpStatusCode.OK, saveCh.StatusCode);

        using var saveAi = await editor.PutAsJsonAsync($"/api/v1/diagrams/{diagAiAgent}/draft",
            new SaveBuilderDraft(1, new BuilderDraft(
                [new(appAiId, 40, 80), new(svcAuthId, 340, 80)],
                [new(SyntheticSeedData.RelAiAgentAuthId, "animated")])));
        Assert.Equal(HttpStatusCode.OK, saveAi.StatusCode);

        // Before publication: Enterprise Map and Dependency Explorer expose zero unpublished drafts.
        var emptyMap = await viewer.GetFromJsonAsync<EnterpriseMapResponseDto>("/api/v1/enterprise-map", ExplorerApiFactory.JsonOptions);
        Assert.Empty(emptyMap!.Nodes);
        Assert.Empty(emptyMap.Edges);
        using var unpubDeps = await viewer.GetAsync($"/api/v1/enterprise-map/dependencies/{svcAuthId}?direction=upstream");
        Assert.Equal(HttpStatusCode.NotFound, unpubDeps.StatusCode);

        // Step 2: Publish both diagrams atomically (REL-MAN-01 and REL-MAN-02).
        using var pubChRes = await editor.PostAsJsonAsync($"/api/v1/diagrams/{diagChannels}/publish",
            new BuilderTransition(2, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.OK, pubChRes.StatusCode);
        var relMan01 = (await pubChRes.Content.ReadFromJsonAsync<DiagramVersion>())!.ReleaseId!.Value;

        using var pubAiRes = await editor.PostAsJsonAsync($"/api/v1/diagrams/{diagAiAgent}/publish",
            new BuilderTransition(2, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.OK, pubAiRes.StatusCode);
        var relMan02 = (await pubAiRes.Content.ReadFromJsonAsync<DiagramVersion>())!.ReleaseId!.Value;

        var upstream = await viewer.GetFromJsonAsync<EnterpriseMapResponseDto>(
            $"/api/v1/enterprise-map/dependencies/{svcAuthId}?direction=upstream&depth=1", ExplorerApiFactory.JsonOptions);
        Assert.Equal("ArchitectureMode", upstream!.Mode);
        Assert.Equal(3, upstream.Nodes.Length); // SVC-AUTH-TOKEN + 2 upstream dependents
        Assert.Equal(2, upstream.Edges.Length);

        var edgeCh = Assert.Single(upstream.Edges, e => e.RelationshipId == SyntheticSeedData.RelDigitalBankingAuthId);
        var provCh = Assert.Single(edgeCh.Provenance);
        Assert.Equal(diagChannels, provCh.DiagramId);
        Assert.Equal(relMan01, provCh.ReleaseId);

        var edgeAi = Assert.Single(upstream.Edges, e => e.RelationshipId == SyntheticSeedData.RelAiAgentAuthId);
        var provAi = Assert.Single(edgeAi.Provenance);
        Assert.Equal(diagAiAgent, provAi.DiagramId);
        Assert.Equal(relMan02, provAi.ReleaseId);

        // Every returned provenance link opens the exact authorized published release.
        using var openProv = await viewer.GetAsync($"/api/v1/diagrams/{provAi.DiagramId}/releases/{provAi.ReleaseId}");
        Assert.Equal(HttpStatusCode.OK, openProv.StatusCode);

        // Step 3: Edit draft v2 of DIA-AI-AGENT-01 to use a CALLS_API relationship without publishing.
        using var createRelRes = await editor.PostAsJsonAsync("/api/v1/relationships", new CreateRelationshipRequest(
            "REL-AI-INTROSPECT", appAiId, svcAuthId, "CALLS_API", SyntheticSeedData.WsCoreId,
            "Token-Introspect", "8443", "E2E-M1-01 draft v2 update", "High", DataClassification.Internal, null));
        Assert.Equal(HttpStatusCode.Created, createRelRes.StatusCode);
        var relIntrospectId = (await createRelRes.Content.ReadFromJsonAsync<RelationshipDto>(ExplorerApiFactory.JsonOptions))!.Id;

        using var saveAiV2 = await editor.PutAsJsonAsync($"/api/v1/diagrams/{diagAiAgent}/draft",
            new SaveBuilderDraft(3, new BuilderDraft(
                [new(appAiId, 60, 100), new(svcAuthId, 380, 100)],
                [new(relIntrospectId, "dashed")])));
        Assert.Equal(HttpStatusCode.OK, saveAiV2.StatusCode);

        // Draft v2 must NOT leak into Dependency Explorer before publish (AC-011).
        var stillV1 = await viewer.GetFromJsonAsync<EnterpriseMapResponseDto>(
            $"/api/v1/enterprise-map/dependencies/{svcAuthId}?direction=upstream&depth=1", ExplorerApiFactory.JsonOptions);
        Assert.Contains(stillV1!.Edges, e => e.RelationshipId == SyntheticSeedData.RelAiAgentAuthId);
        Assert.DoesNotContain(stillV1.Edges, e => e.RelationshipId == relIntrospectId);

        // Step 4: Publish draft v2 (REL-MAN-03) -> Dependency Explorer updates immediately.
        using var pubAiV2Res = await editor.PostAsJsonAsync($"/api/v1/diagrams/{diagAiAgent}/publish",
            new BuilderTransition(4, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.OK, pubAiV2Res.StatusCode);
        var relMan03 = (await pubAiV2Res.Content.ReadFromJsonAsync<DiagramVersion>())!.ReleaseId!.Value;

        var afterV2 = await viewer.GetFromJsonAsync<EnterpriseMapResponseDto>(
            $"/api/v1/enterprise-map/dependencies/{svcAuthId}?direction=upstream&depth=1", ExplorerApiFactory.JsonOptions);
        var updatedAiEdge = Assert.Single(afterV2!.Edges, e => e.RelationshipId == relIntrospectId);
        Assert.Equal("CALLS_API", updatedAiEdge.RelationshipTypeKey);
        Assert.Equal("Token-Introspect", updatedAiEdge.Protocol);
        var updatedProv = Assert.Single(updatedAiEdge.Provenance);
        Assert.Equal(diagAiAgent, updatedProv.DiagramId);
        Assert.Equal(relMan03, updatedProv.ReleaseId);
        Assert.Equal(4, updatedProv.ReleaseVersion);

        // DIA-CHANNELS-01 (REL-MAN-01) remains unchanged and REL-MAN-02 stays intact in history.
        var unchangedChEdge = Assert.Single(afterV2.Edges, e => e.RelationshipId == SyntheticSeedData.RelDigitalBankingAuthId);
        Assert.Equal(relMan01, Assert.Single(unchangedChEdge.Provenance).ReleaseId);
        using var oldRelease = await viewer.GetAsync($"/api/v1/diagrams/{diagAiAgent}/releases/{relMan02}");
        Assert.Equal(HttpStatusCode.OK, oldRelease.StatusCode);
    }

    [Fact]
    public async Task Enterprise_Map_Enforces_CrossWorkspace_Authorization_Count_Hiding_And_Revocation()
    {
        await factory.ResetAndSeedAsync();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            await SyntheticSeedData.SeedPublishedWalkthroughDiagramsAsync(db);
            // Second run must be idempotent with zero duplicate diagrams or releases.
            await SyntheticSeedData.SeedPublishedWalkthroughDiagramsAsync(db);
        }

        using var anon = factory.CreateClient();
        using var editorCore = factory.CreateClientAs("editor-core");
        using var viewerCore = factory.CreateClientAs("viewer-core");
        using var editorPayments = factory.CreateClientAs("editor-payments");

        // Unauthenticated requests return 401 (AC-039).
        foreach (var path in new[]
        {
            "/api/v1/enterprise-map",
            $"/api/v1/enterprise-map/dependencies/{SyntheticSeedData.ObjSvcAuthTokenId}",
            "/api/v1/enterprise-map/search?q=Token",
        })
        {
            using var unauth = await anon.GetAsync(path);
            Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);
        }

        // Cross-workspace filter denied with 403 when caller lacks access to target workspace.
        using var deniedWs = await editorPayments.GetAsync($"/api/v1/enterprise-map?workspaceId={SyntheticSeedData.WsCoreId}");
        Assert.Equal(HttpStatusCode.Forbidden, deniedWs.StatusCode);

        // editor-core (Core Editor/Restricted + Payments Viewer/Internal) sees all 4 diagrams, unified canonical SVC-AUTH-TOKEN.
        using var coreResp = await editorCore.GetAsync("/api/v1/enterprise-map");
        Assert.Equal(HttpStatusCode.OK, coreResp.StatusCode);
        Assert.Contains("no-store", coreResp.Headers.CacheControl?.ToString() ?? string.Empty);
        var coreRaw = await coreResp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("svc-auth-token.internal.bambuchabank.example", coreRaw);
        Assert.DoesNotContain("AUTH-Z1", coreRaw);
        Assert.DoesNotContain("LEDGER-RW-POOL", coreRaw);
        Assert.DoesNotContain("pg-ledger-primary", coreRaw);

        var coreMap = System.Text.Json.JsonSerializer.Deserialize<EnterpriseMapResponseDto>(coreRaw, ExplorerApiFactory.JsonOptions)!;
        var coreAuthNode = Assert.Single(coreMap.Nodes, n => n.ObjectId == SyntheticSeedData.ObjSvcAuthTokenId);
        Assert.True(coreAuthNode.IsReusedAcrossDiagrams);
        Assert.True(coreAuthNode.IsReusedViaGrant);
        Assert.Equal(3, coreAuthNode.PublishedDiagramCount);
        Assert.Equal(3, coreAuthNode.UpstreamCount);
        Assert.Contains(coreMap.Nodes, n => n.ObjectId == SyntheticSeedData.ObjDbLedgerCoreId);
        var coreDigitalNode = Assert.Single(coreMap.Nodes, n => n.ObjectId == SyntheticSeedData.ObjAppDigitalBankingId);
        Assert.Equal(2, coreDigitalNode.DownstreamCount); // SVC-AUTH-TOKEN + DB-LEDGER-CORE

        // viewer-core (Core Viewer/Internal) must NOT see Restricted DB-LEDGER-CORE, REL-004, Payments, or their counts (AC-024).
        var viewerMap = await viewerCore.GetFromJsonAsync<EnterpriseMapResponseDto>("/api/v1/enterprise-map", ExplorerApiFactory.JsonOptions);
        Assert.DoesNotContain(viewerMap!.Nodes, n => n.ObjectId == SyntheticSeedData.ObjDbLedgerCoreId);
        Assert.DoesNotContain(viewerMap.Nodes, n => n.ObjectId == SyntheticSeedData.ObjAppPaymentSwitchId);
        Assert.DoesNotContain(viewerMap.Edges, e => e.RelationshipId == SyntheticSeedData.RelDigitalBankingLedgerId);
        var viewerAuthNode = Assert.Single(viewerMap.Nodes, n => n.ObjectId == SyntheticSeedData.ObjSvcAuthTokenId);
        Assert.Equal(2, viewerAuthNode.PublishedDiagramCount);
        Assert.Equal(2, viewerAuthNode.UpstreamCount);
        var viewerDigitalNode = Assert.Single(viewerMap.Nodes, n => n.ObjectId == SyntheticSeedData.ObjAppDigitalBankingId);
        Assert.Equal(1, viewerDigitalNode.DownstreamCount); // Only SVC-AUTH-TOKEN — Restricted ledger count omitted!
        using var viewerHiddenDeps = await viewerCore.GetAsync($"/api/v1/enterprise-map/dependencies/{SyntheticSeedData.ObjDbLedgerCoreId}");
        Assert.Equal(HttpStatusCode.NotFound, viewerHiddenDeps.StatusCode);

        // editor-payments sees ONLY Payments diagram; zero Core diagrams or counts leaked.
        var payMap = await editorPayments.GetFromJsonAsync<EnterpriseMapResponseDto>("/api/v1/enterprise-map", ExplorerApiFactory.JsonOptions);
        Assert.Equal(2, payMap!.Nodes.Length);
        var payAuthNode = Assert.Single(payMap.Nodes, n => n.ObjectId == SyntheticSeedData.ObjSvcAuthTokenId);
        Assert.Equal(1, payAuthNode.PublishedDiagramCount);
        Assert.Equal(1, payAuthNode.UpstreamCount);
        Assert.Equal(SyntheticSeedData.DiagPaymentsId, Assert.Single(payAuthNode.Provenance).DiagramId);

        // Search returns only authorized published hits.
        var paySearch = await editorPayments.GetFromJsonAsync<EnterpriseMapSearchHitDto[]>(
            "/api/v1/enterprise-map/search?q=Token", ExplorerApiFactory.JsonOptions);
        Assert.Single(paySearch!, h => h.ObjectId == SyntheticSeedData.ObjSvcAuthTokenId);
        var payHiddenSearch = await editorPayments.GetFromJsonAsync<EnterpriseMapSearchHitDto[]>(
            "/api/v1/enterprise-map/search?q=Ledger", ExplorerApiFactory.JsonOptions);
        Assert.Empty(payHiddenSearch!);

        // Revoking cross-workspace reuse grant immediately removes Payments published diagram & object access (AC-026).
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            var grant = await db.ObjectReuseGrants.SingleAsync(g => g.Id == SyntheticSeedData.GrantAuthTokenToPaymentsId);
            grant.IsActive = false;
            await db.SaveChangesAsync();
        }

        var revokedMap = await editorPayments.GetFromJsonAsync<EnterpriseMapResponseDto>("/api/v1/enterprise-map", ExplorerApiFactory.JsonOptions);
        Assert.Empty(revokedMap!.Nodes);
        using var revokedDeps = await editorPayments.GetAsync($"/api/v1/enterprise-map/dependencies/{SyntheticSeedData.ObjSvcAuthTokenId}");
        Assert.Equal(HttpStatusCode.NotFound, revokedDeps.StatusCode);
    }

    [Fact]
    public async Task Dependency_Explorer_Handles_Cycles_Bounded_Depth_And_Deduplicated_Edge_Provenance()
    {
        await factory.ResetAndSeedAsync();
        using var editor = factory.CreateClientAs("editor-core");

        async Task<Guid> CreateServiceAsync(string key)
        {
            using var res = await editor.PostAsJsonAsync("/api/v1/objects", new CreateObjectRequest(
                key, $"Synthetic {key}", "", "Service", SyntheticSeedData.WsCoreId, null,
                "Platform", "Synthetic", DataClassification.Internal, null, null, "{}"));
            Assert.Equal(HttpStatusCode.Created, res.StatusCode);
            return (await res.Content.ReadFromJsonAsync<CatalogObjectDetailDto>(ExplorerApiFactory.JsonOptions))!.Object.Id;
        }

        async Task<Guid> CreateCallAsync(string key, Guid src, Guid tgt)
        {
            using var res = await editor.PostAsJsonAsync("/api/v1/relationships", new CreateRelationshipRequest(
                key, src, tgt, "CALLS_API", SyntheticSeedData.WsCoreId,
                "gRPC", "9090", "Synthetic cycle link", "Standard", DataClassification.Internal, null));
            Assert.Equal(HttpStatusCode.Created, res.StatusCode);
            return (await res.Content.ReadFromJsonAsync<RelationshipDto>(ExplorerApiFactory.JsonOptions))!.Id;
        }

        var a = await CreateServiceAsync("SVC-CYC-A");
        var b = await CreateServiceAsync("SVC-CYC-B");
        var c = await CreateServiceAsync("SVC-CYC-C");
        var rAb = await CreateCallAsync("REL-CYC-AB", a, b);
        var rBc = await CreateCallAsync("REL-CYC-BC", b, c);
        var rCa = await CreateCallAsync("REL-CYC-CA", c, a);

        // Publish diagram 1 with full cycle A -> B -> C -> A, and diagram 2 also containing A -> B (shared edge provenance).
        async Task<Guid> CreateAndPublishAsync(string title, BuilderDraft draft)
        {
            using var cRes = await editor.PostAsJsonAsync("/api/v1/diagrams",
                new CreateBuilderDiagram(SyntheticSeedData.WsCoreId, title, false));
            var dId = await cRes.Content.ReadFromJsonAsync<Guid>();
            using var sRes = await editor.PutAsJsonAsync($"/api/v1/diagrams/{dId}/draft", new SaveBuilderDraft(1, draft));
            Assert.Equal(HttpStatusCode.OK, sRes.StatusCode);
            using var pRes = await editor.PostAsJsonAsync($"/api/v1/diagrams/{dId}/publish", new BuilderTransition(2, Guid.NewGuid()));
            Assert.Equal(HttpStatusCode.OK, pRes.StatusCode);
            return dId;
        }

        var d1 = await CreateAndPublishAsync("Cycle Diagram 1", new BuilderDraft(
            [new(a, 0, 0), new(b, 200, 0), new(c, 400, 0)],
            [new(rAb, "solid"), new(rBc, "dashed"), new(rCa, "animated")]));
        var d2 = await CreateAndPublishAsync("Cycle Diagram 2", new BuilderDraft(
            [new(a, 20, 20), new(b, 240, 20)],
            [new(rAb, "animated")]));

        // Invalid direction -> 422.
        using var badDir = await editor.GetAsync($"/api/v1/enterprise-map/dependencies/{a}?direction=sideways");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, badDir.StatusCode);

        // Downstream depth=1 from A reaches B only, with HasMoreDownstream=true on B.
        var depth1 = await editor.GetFromJsonAsync<EnterpriseMapResponseDto>(
            $"/api/v1/enterprise-map/dependencies/{a}?direction=downstream&depth=1", ExplorerApiFactory.JsonOptions);
        Assert.Equal(2, depth1!.Nodes.Length);
        var bNode = Assert.Single(depth1.Nodes, n => n.ObjectId == b);
        Assert.True(bNode.HasMoreDownstream);

        // Shared edge A->B is deduplicated to 1 edge with 2 source-diagram provenance entries and animated style preference.
        var abEdge = Assert.Single(depth1.Edges, e => e.RelationshipId == rAb);
        Assert.Equal("animated", abEdge.Style);
        Assert.Equal(new[] { d1, d2 }.Order(), abEdge.Provenance.Select(p => p.DiagramId).Order());

        // Downstream depth=4 terminates cleanly on cycle A -> B -> C -> A without infinite loop (AC-019).
        var depth4 = await editor.GetFromJsonAsync<EnterpriseMapResponseDto>(
            $"/api/v1/enterprise-map/dependencies/{a}?direction=downstream&depth=4", ExplorerApiFactory.JsonOptions);
        Assert.Equal(3, depth4!.Nodes.Length);
        Assert.Equal(3, depth4.Edges.Length);
        Assert.False(depth4.Truncated);
    }
}
