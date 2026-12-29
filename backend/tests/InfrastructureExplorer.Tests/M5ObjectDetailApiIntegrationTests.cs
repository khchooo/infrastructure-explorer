using System.Net;
using System.Net.Http.Json;
using InfrastructureExplorer.Domain;
using InfrastructureExplorer.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InfrastructureExplorer.Tests;

[Collection("Database")]
public sealed class M5ObjectDetailApiIntegrationTests(ExplorerApiFactory factory)
{
    [Fact]
    public async Task Scoped_Object_Detail_Returns_Only_Authorized_Direct_Children_And_Recursive_DrillDown()
    {
        await factory.ResetAndSeedAsync();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            await SyntheticSeedData.SeedEnterpriseAiAgentReferenceAsync(db);
            await SyntheticSeedData.SeedEnterpriseAiAgentReferenceAsync(db); // Idempotent
            await SyntheticSeedData.SeedPublishedWalkthroughDiagramsAsync(db);
        }

        using var editor = factory.CreateClientAs("editor-core");
        using var viewer = factory.CreateClientAs("viewer-core");

        // 1. Editor inspecting Enterprise AI Agent Gateway sees 6 authorized direct children (including Restricted Audit Store),
        //    never grandchildren, unrelated peers, or external providers (AC-005 / BR-006).
        using var aiResp = await editor.GetAsync($"/api/v1/objects/{SyntheticSeedData.ObjAppAiAgentId}/scoped-detail");
        Assert.Equal(HttpStatusCode.OK, aiResp.StatusCode);
        Assert.Contains("no-store", aiResp.Headers.CacheControl?.ToString() ?? string.Empty);
        var rawAi = await aiResp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("ai-agent-gw.internal.bambuchabank.example", rawAi);
        Assert.DoesNotContain("AI-POL-01", rawAi);
        Assert.DoesNotContain("ai-audit-db.internal.bambuchabank.example", rawAi);

        var aiDetail = System.Text.Json.JsonSerializer.Deserialize<ScopedObjectDetailDto>(rawAi, ExplorerApiFactory.JsonOptions)!;
        Assert.Equal(6, aiDetail.InternalChildren.Length);
        Assert.Contains(aiDetail.InternalChildren, c => c.ObjectKey == "GW-AI-API");
        Assert.Contains(aiDetail.InternalChildren, c => c.ObjectKey == "SVC-AI-ORCHESTRATOR" && c.DirectChildCount == 2);
        Assert.Contains(aiDetail.InternalChildren, c => c.ObjectKey == "SVC-AI-GUARDRAIL");
        Assert.Contains(aiDetail.InternalChildren, c => c.ObjectKey == "DB-AI-VECTOR-INDEX");
        Assert.Contains(aiDetail.InternalChildren, c => c.ObjectKey == "SVC-AI-MODEL-GW");
        Assert.Contains(aiDetail.InternalChildren, c => c.ObjectKey == "DB-AI-AUDIT-STORE");
        // Strictly no grandchildren, external DBs, or peers inside InternalChildren!
        Assert.DoesNotContain(aiDetail.InternalChildren, c => c.ObjectKey is "SVC-AI-TOOL-ROUTER" or "SVC-AI-PROMPT-BUILDER" or "SVC-AUTH-TOKEN" or "APP-DIGITAL-BANKING" or "DB-LEDGER-CORE");

        // Internal edges connect ONLY direct children of APP-AI-AGENT.
        Assert.Equal(5, aiDetail.InternalEdges.Length);
        Assert.All(aiDetail.InternalEdges, e =>
        {
            Assert.Contains(aiDetail.InternalChildren, c => c.Id == e.SourceObjectId);
            Assert.Contains(aiDetail.InternalChildren, c => c.Id == e.TargetObjectId);
        });

        // External dependencies remain strictly separate.
        Assert.Single(aiDetail.ExternalUpstream, e => e.CounterpartyKey == "APP-DIGITAL-BANKING");
        Assert.Single(aiDetail.ExternalDownstream, e => e.CounterpartyKey == "SVC-AUTH-TOKEN");

        // Provided and consumed APIs for Enterprise AI Agent Gateway.
        var providedAssistant = Assert.Single(aiDetail.ProvidedApis, a => a.ApiKey == "API-AI-ASSISTANT");
        Assert.Contains(providedAssistant.Consumers, c => c.ObjectKey == "APP-DIGITAL-BANKING");
        Assert.Single(aiDetail.ConsumedApis, a => a.ApiKey == "API-OIDC-TOKEN" && a.ProviderObjectKey == "SVC-AUTH-TOKEN");
        Assert.Contains(aiDetail.PublishedDiagrams, d => d.DiagramId == SyntheticSeedData.DiagAiAgentId);

        // 2. Recursive drill-down into SVC-AI-ORCHESTRATOR returns its parent breadcrumb and ONLY its 2 direct sub-services.
        var orchDetail = await editor.GetFromJsonAsync<ScopedObjectDetailDto>(
            $"/api/v1/objects/{SyntheticSeedData.ObjSvcAiOrchestratorId}/scoped-detail", ExplorerApiFactory.JsonOptions);
        Assert.Single(orchDetail!.ParentChain, p => p.Id == SyntheticSeedData.ObjAppAiAgentId);
        Assert.Equal(2, orchDetail.InternalChildren.Length);
        Assert.Contains(orchDetail.InternalChildren, c => c.ObjectKey == "SVC-AI-TOOL-ROUTER");
        Assert.Contains(orchDetail.InternalChildren, c => c.ObjectKey == "SVC-AI-PROMPT-BUILDER");
        Assert.Single(orchDetail.InternalEdges, e => e.RelationshipKey == "REL-AI-006");
        Assert.Single(orchDetail.ProvidedApis, a => a.ApiKey == "API-AI-ORCHESTRATE");
        Assert.Equal(2, orchDetail.ConsumedApis.Length);

        // 3. Viewer with Internal clearance sees ONLY the 5 Internal direct children (Restricted DB-AI-AUDIT-STORE & REL-AI-005 omitted).
        var viewerAi = await viewer.GetFromJsonAsync<ScopedObjectDetailDto>(
            $"/api/v1/objects/{SyntheticSeedData.ObjAppAiAgentId}/scoped-detail", ExplorerApiFactory.JsonOptions);
        Assert.Equal(5, viewerAi!.InternalChildren.Length);
        Assert.DoesNotContain(viewerAi.InternalChildren, c => c.ObjectKey == "DB-AI-AUDIT-STORE");
        Assert.Equal(4, viewerAi.InternalEdges.Length);
        Assert.DoesNotContain(viewerAi.InternalEdges, e => e.RelationshipKey == "REL-AI-005");

        // Viewer cannot read Restricted Audit Store scoped detail or Restricted API contract.
        using var deniedAuditDetail = await viewer.GetAsync($"/api/v1/objects/{SyntheticSeedData.ObjDbAiAuditStoreId}/scoped-detail");
        Assert.Equal(HttpStatusCode.NotFound, deniedAuditDetail.StatusCode);
        var viewerApis = await viewer.GetFromJsonAsync<ApiContractDto[]>("/api/v1/apis", ExplorerApiFactory.JsonOptions);
        Assert.DoesNotContain(viewerApis!, a => a.ApiKey == "API-AI-AUDIT-INGEST");
    }

    [Fact]
    public async Task Api_Catalog_Enforces_Permissions_Validation_And_CrossWorkspace_Consumer_Scoping()
    {
        await factory.ResetAndSeedAsync();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            await SyntheticSeedData.SeedEnterpriseAiAgentReferenceAsync(db);
        }

        using var anon = factory.CreateClient();
        using var editorCore = factory.CreateClientAs("editor-core");
        using var viewerCore = factory.CreateClientAs("viewer-core");
        using var editorPayments = factory.CreateClientAs("editor-payments");

        // Unauthenticated requests -> 401 (AC-039).
        foreach (var path in new[] { $"/api/v1/objects/{SyntheticSeedData.ObjAppAiAgentId}/scoped-detail", "/api/v1/apis" })
        {
            using var unauth = await anon.GetAsync(path);
            Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);
        }

        // Payments editor cannot read ungranted Core AI Agent scoped detail -> 404.
        using var ungrantedDetail = await editorPayments.GetAsync($"/api/v1/objects/{SyntheticSeedData.ObjAppAiAgentId}/scoped-detail");
        Assert.Equal(HttpStatusCode.NotFound, ungrantedDetail.StatusCode);

        // Payments editor CAN read reused SVC-AUTH-TOKEN via GRANT-001, and sees ONLY Payments consumer on API-OIDC-TOKEN (zero Core consumer leakage!).
        var payAuthDetail = await editorPayments.GetFromJsonAsync<ScopedObjectDetailDto>(
            $"/api/v1/objects/{SyntheticSeedData.ObjSvcAuthTokenId}/scoped-detail", ExplorerApiFactory.JsonOptions);
        var oidcApi = Assert.Single(payAuthDetail!.ProvidedApis, a => a.ApiKey == "API-OIDC-TOKEN");
        var visibleConsumer = Assert.Single(oidcApi.Consumers);
        Assert.Equal("APP-PAYMENT-SWITCH", visibleConsumer.ObjectKey);

        // Viewer cannot create API contract -> 403.
        var newApiReq = new CreateApiContractRequest(
            "API-SYNTH-NEW", "Synthetic Health-Free Metadata API", "REST-HTTPS", "v1.0",
            "/api/v1/metadata/summary", "OAuth2-OIDC", "Synthetic API contract", "AI Platform Team",
            SyntheticSeedData.ObjAppAiAgentId, DataClassification.Internal);
        using var viewerCreate = await viewerCore.PostAsJsonAsync("/api/v1/apis", newApiReq);
        Assert.Equal(HttpStatusCode.Forbidden, viewerCreate.StatusCode);

        // Editor creates API contract -> 201, duplicate key -> 409, self-consumer -> 422, valid consumer link -> 200 + audit.
        using var createdRes = await editorCore.PostAsJsonAsync("/api/v1/apis", newApiReq);
        Assert.Equal(HttpStatusCode.Created, createdRes.StatusCode);
        var createdApi = (await createdRes.Content.ReadFromJsonAsync<ApiContractDto>(ExplorerApiFactory.JsonOptions))!;

        using var duplicateRes = await editorCore.PostAsJsonAsync("/api/v1/apis", newApiReq);
        Assert.Equal(HttpStatusCode.Conflict, duplicateRes.StatusCode);

        using var selfLink = await editorCore.PostAsJsonAsync($"/api/v1/apis/{createdApi.Id}/consumers",
            new LinkApiConsumerRequest(SyntheticSeedData.ObjAppAiAgentId, "Self link should fail"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, selfLink.StatusCode);

        using var linkedRes = await editorCore.PostAsJsonAsync($"/api/v1/apis/{createdApi.Id}/consumers",
            new LinkApiConsumerRequest(SyntheticSeedData.ObjAppDigitalBankingId, "Fetch synthetic metadata"));
        Assert.Equal(HttpStatusCode.OK, linkedRes.StatusCode);
        var linkedApi = (await linkedRes.Content.ReadFromJsonAsync<ApiContractDto>(ExplorerApiFactory.JsonOptions))!;
        Assert.Single(linkedApi.Consumers, c => c.ObjectKey == "APP-DIGITAL-BANKING");

        using var scopeCheck = factory.Services.CreateScope();
        var dbCheck = scopeCheck.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        Assert.Equal(1, await dbCheck.AuditEvents.CountAsync(a => a.Action == "CREATE_API_CONTRACT" && a.TargetId == createdApi.Id));
        Assert.Equal(1, await dbCheck.AuditEvents.CountAsync(a => a.Action == "LINK_API_CONSUMER" && a.TargetId == createdApi.Id));
    }
}
