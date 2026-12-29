using System.Net;
using System.Net.Http.Json;
using InfrastructureExplorer.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace InfrastructureExplorer.Tests;

[Collection("Database")]
public sealed class M5cDomainMapAndExpandedSeedTests(ExplorerApiFactory factory)
{
    private async Task ResetAndSeedM5cAsync()
    {
        await factory.ResetAndSeedAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        await SyntheticSeedData.SeedEnterpriseAiAgentReferenceAsync(db);
        await SyntheticSeedData.SeedPublishedWalkthroughDiagramsAsync(db);
        await SyntheticSeedData.SeedPortfolioDomainsAsync(db);
        await M5cExpandedPortfolioSeed.SeedAsync(db);
        await M5cExpandedPortfolioSeed.SeedAsync(db); // Strictly idempotent
    }

    [Fact]
    public async Task DomainMap_Enforces_ServerSide_Authorization_And_Computes_Shared_Objects_From_Published_Releases()
    {
        await ResetAndSeedM5cAsync();

        // Unauthenticated -> 401
        using var anon = factory.CreateClient();
        using var unauthRes = await anon.GetAsync("/api/v1/enterprise-map/domains");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthRes.StatusCode);

        // editor-core sees all 7 authorized published domains (6 Core + 1 Payments Viewer) and shared canonical objects
        using var editorCore = factory.CreateClientAs("editor-core");
        using var coreRes = await editorCore.GetAsync("/api/v1/enterprise-map/domains");
        Assert.Equal(HttpStatusCode.OK, coreRes.StatusCode);
        Assert.Contains("no-store", coreRes.Headers.CacheControl?.ToString() ?? string.Empty);

        var coreMap = await coreRes.Content.ReadFromJsonAsync<EnterpriseDomainMapDto>(ExplorerApiFactory.JsonOptions);
        Assert.NotNull(coreMap);
        Assert.Equal("ArchitectureMode", coreMap!.Mode);
        Assert.Equal(7, coreMap.PublishedDiagramCount);
        Assert.Equal(7, coreMap.Domains.Length);
        Assert.True(coreMap.CanonicalObjectCount >= 25);
        Assert.True(coreMap.SharedObjectCount >= 4);

        var sharedAuth = Assert.Single(coreMap.SharedObjects, o => o.ObjectKey == "SVC-AUTH-TOKEN");
        Assert.Equal(5, sharedAuth.PublishedDiagramCount);
        Assert.True(sharedAuth.IsReusedViaGrant);
        Assert.Contains(coreMap.Memberships, m => m.DiagramId == SyntheticSeedData.DiagJiraDcId && m.ObjectId == sharedAuth.ObjectId);
        Assert.Contains(coreMap.Memberships, m => m.DiagramId == SyntheticSeedData.DiagPaymentsId && m.ObjectId == sharedAuth.ObjectId);

        // viewer-core (Core Viewer, Internal clearance) must NOT see Restricted Core Ledger or Payments domain
        using var viewerCore = factory.CreateClientAs("viewer-core");
        var viewerMap = await viewerCore.GetFromJsonAsync<EnterpriseDomainMapDto>("/api/v1/enterprise-map/domains", ExplorerApiFactory.JsonOptions);
        Assert.NotNull(viewerMap);
        Assert.Equal(5, viewerMap!.PublishedDiagramCount);
        Assert.DoesNotContain(viewerMap.Domains, d => d.DiagramId == SyntheticSeedData.DiagCoreLedgerId);
        Assert.DoesNotContain(viewerMap.Domains, d => d.DiagramId == SyntheticSeedData.DiagPaymentsId);
        var viewerAuth = Assert.Single(viewerMap.SharedObjects, o => o.ObjectKey == "SVC-AUTH-TOKEN");
        Assert.Equal(4, viewerAuth.PublishedDiagramCount); // Payments omitted from count!

        // editor-payments sees ONLY Payments domain (1 domain -> 0 shared objects across multiple visible domains)
        using var editorPayments = factory.CreateClientAs("editor-payments");
        var payMap = await editorPayments.GetFromJsonAsync<EnterpriseDomainMapDto>("/api/v1/enterprise-map/domains", ExplorerApiFactory.JsonOptions);
        Assert.NotNull(payMap);
        Assert.Equal(1, payMap!.PublishedDiagramCount);
        Assert.Equal(0, payMap.SharedObjectCount);
        Assert.Empty(payMap.SharedObjects);
        Assert.Equal(SyntheticSeedData.DiagPaymentsId, Assert.Single(payMap.Domains).DiagramId);
    }

    [Fact]
    public async Task ExpandedSeed_Preserves_Immutable_V1_Releases_Populates_Protocols_And_Supports_Multilevel_DrillDown()
    {
        await ResetAndSeedM5cAsync();
        using var editor = factory.CreateClientAs("editor-core");

        // 1. Jira Data Center has both immutable v1 and expanded v2 active release with Protocol metadata
        var history = await editor.GetFromJsonAsync<BuilderRelease[]>(
            $"/api/v1/diagrams/{SyntheticSeedData.DiagJiraDcId}/releases", ExplorerApiFactory.JsonOptions);
        Assert.NotNull(history);
        Assert.Equal(2, history!.Length);
        Assert.Contains(history, r => r.Id == SyntheticSeedData.RelJiraDcV1Id && r.Version == 1);
        Assert.Contains(history, r => r.Id == M5cExpandedPortfolioSeed.RelJiraDcV2Id && r.Version == 2);

        var jiraV1 = await editor.GetFromJsonAsync<DiagramVersion>(
            $"/api/v1/diagrams/{SyntheticSeedData.DiagJiraDcId}/releases/{SyntheticSeedData.RelJiraDcV1Id}", ExplorerApiFactory.JsonOptions);
        Assert.Equal(5, jiraV1!.Graph.Nodes.Length);

        var jiraV2 = await editor.GetFromJsonAsync<DiagramVersion>(
            $"/api/v1/diagrams/{SyntheticSeedData.DiagJiraDcId}/published", ExplorerApiFactory.JsonOptions);
        Assert.Equal(2, jiraV2!.Version);
        Assert.Equal(8, jiraV2.Graph.Nodes.Length);
        Assert.Equal(10, jiraV2.Graph.Edges.Length);
        Assert.All(jiraV2.Graph.Edges, e => Assert.False(string.IsNullOrWhiteSpace(e.Protocol)));

        // 2. Portfolio overview exposes real defined RTO attributes from catalog objects
        var overview = await editor.GetFromJsonAsync<PortfolioOverviewDto>("/api/v1/portfolio/overview", ExplorerApiFactory.JsonOptions);
        var jiraCard = Assert.Single(overview!.Domains, d => d.DiagramId == SyntheticSeedData.DiagJiraDcId);
        Assert.Equal("4h", jiraCard.Rto);
        Assert.Equal(2, jiraCard.ReleaseVersion);

        // 3. Jira Data Center 4-level drill-down: APP-JIRA-NODE-01 -> APP-JIRA-CORE -> SVC-JIRA-WORKFLOW -> SVC-JIRA-TRANSITIONS
        var jiraL2 = await editor.GetFromJsonAsync<ScopedObjectDetailDto>(
            $"/api/v1/objects/{SyntheticSeedData.ObjAppJiraNode1Id}/scoped-detail", ExplorerApiFactory.JsonOptions);
        Assert.Equal(5, jiraL2!.InternalChildren.Length);
        Assert.Contains(jiraL2.InternalChildren, c => c.ObjectKey == "APP-JIRA-CORE" && c.DirectChildCount == 2);

        var jiraL3 = await editor.GetFromJsonAsync<ScopedObjectDetailDto>(
            $"/api/v1/objects/{M5cExpandedPortfolioSeed.ObjAppJiraCoreId}/scoped-detail", ExplorerApiFactory.JsonOptions);
        Assert.Single(jiraL3!.ParentChain, p => p.Id == SyntheticSeedData.ObjAppJiraNode1Id);
        Assert.Equal(2, jiraL3.InternalChildren.Length);
        Assert.Contains(jiraL3.InternalChildren, c => c.ObjectKey == "SVC-JIRA-WORKFLOW" && c.DirectChildCount == 2);

        var jiraL4 = await editor.GetFromJsonAsync<ScopedObjectDetailDto>(
            $"/api/v1/objects/{M5cExpandedPortfolioSeed.ObjSvcJiraWorkflowId}/scoped-detail", ExplorerApiFactory.JsonOptions);
        Assert.Equal(2, jiraL4!.ParentChain.Length);
        Assert.Equal(2, jiraL4.InternalChildren.Length);
        Assert.Contains(jiraL4.InternalChildren, c => c.ObjectKey == "SVC-JIRA-TRANSITIONS");

        // 4. Enterprise AI Agent Local Inference -> GPU Compute Server A -> Hardware Components
        var aiModelGw = await editor.GetFromJsonAsync<ScopedObjectDetailDto>(
            $"/api/v1/objects/{SyntheticSeedData.ObjSvcAiModelGwId}/scoped-detail", ExplorerApiFactory.JsonOptions);
        Assert.Equal(4, aiModelGw!.InternalChildren.Length);
        Assert.Contains(aiModelGw.InternalChildren, c => c.ObjectKey == "SYS-AI-GPU-A" && c.DirectChildCount == 4);

        var gpuServer = await editor.GetFromJsonAsync<ScopedObjectDetailDto>(
            $"/api/v1/objects/{M5cExpandedPortfolioSeed.ObjSysAiGpuAId}/scoped-detail", ExplorerApiFactory.JsonOptions);
        Assert.Equal(4, gpuServer!.InternalChildren.Length);
        Assert.Contains(gpuServer.InternalChildren, c => c.ObjectKey == "HW-AI-GPU-L40S");
        Assert.Contains(gpuServer.InternalChildren, c => c.ObjectKey == "HW-AI-NVME-A");
    }
}
