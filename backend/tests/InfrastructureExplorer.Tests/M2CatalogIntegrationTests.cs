using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using InfrastructureExplorer.Api;
using InfrastructureExplorer.Domain;
using InfrastructureExplorer.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace InfrastructureExplorer.Tests;

public sealed class ExplorerApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestConnectionString =
        "Host=localhost;Port=5432;Database=infra_explorer_test;Username=postgres;Password=postgres";

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = TestConnectionString,
                ["Auth:EnableSyntheticDevAuth"] = "true",
                ["Auth:OidcAuthority"] = "",
            });
        });
    }

    public async Task InitializeAsync()
    {
        await ResetAndSeedAsync();
    }

    public async Task ResetAndSeedAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
        await SyntheticSeedData.SeedAsync(db);
    }

    public new Task DisposeAsync() => Task.CompletedTask;

    public HttpClient CreateClientAs(string devUserId)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(SyntheticDevAuthMiddleware.DevUserHeader, devUserId);
        return client;
    }
}

public sealed class M2CatalogIntegrationTests(ExplorerApiFactory factory) : IClassFixture<ExplorerApiFactory>
{
    [Fact]
    public async Task Seed_Is_Idempotent_And_Preserves_Canonical_Ids_For_E2E_M1_01()
    {
        await factory.ResetAndSeedAsync();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();

        var beforeIds = await db.CatalogObjects
            .OrderBy(o => o.ObjectKey)
            .Select(o => new { o.ObjectKey, o.Id })
            .ToListAsync();

        // Run seed a second time and verify canonical IDs and counts stay identical.
        await SyntheticSeedData.SeedAsync(db);

        var afterIds = await db.CatalogObjects
            .OrderBy(o => o.ObjectKey)
            .Select(o => new { o.ObjectKey, o.Id })
            .ToListAsync();

        Assert.Equal(beforeIds, afterIds);
        Assert.Contains(afterIds, x => x.ObjectKey == "SVC-AUTH-TOKEN" && x.Id == SyntheticSeedData.ObjSvcAuthTokenId);
        Assert.Contains(afterIds, x => x.ObjectKey == "APP-DIGITAL-BANKING" && x.Id == SyntheticSeedData.ObjAppDigitalBankingId);
        Assert.Contains(afterIds, x => x.ObjectKey == "APP-AI-AGENT" && x.Id == SyntheticSeedData.ObjAppAiAgentId);
    }

    [Fact]
    public async Task Containment_Cycles_Are_Rejected_By_Api_And_Database_Trigger()
    {
        await factory.ResetAndSeedAsync();
        using var client = factory.CreateClientAs("editor-core");

        // Create chain: SVC-CYCLE-A -> SVC-CYCLE-B -> SVC-CYCLE-C
        var aResp = await client.PostAsJsonAsync("/api/v1/objects", new CreateObjectRequest(
            "SVC-CYCLE-A", "Cycle Service A", "Synthetic test A", "Service",
            SyntheticSeedData.WsCoreId, null, "QA", "Synthetic", DataClassification.Internal, null, null, "{}"));
        Assert.Equal(HttpStatusCode.Created, aResp.StatusCode);
        var objA = (await aResp.Content.ReadFromJsonAsync<CatalogObjectDetailDto>(ExplorerApiFactory.JsonOptions))!.Object;

        var bResp = await client.PostAsJsonAsync("/api/v1/objects", new CreateObjectRequest(
            "SVC-CYCLE-B", "Cycle Service B", "Synthetic test B", "Service",
            SyntheticSeedData.WsCoreId, objA.Id, "QA", "Synthetic", DataClassification.Internal, null, null, "{}"));
        Assert.Equal(HttpStatusCode.Created, bResp.StatusCode);
        var objB = (await bResp.Content.ReadFromJsonAsync<CatalogObjectDetailDto>(ExplorerApiFactory.JsonOptions))!.Object;

        var cResp = await client.PostAsJsonAsync("/api/v1/objects", new CreateObjectRequest(
            "SVC-CYCLE-C", "Cycle Service C", "Synthetic test C", "Service",
            SyntheticSeedData.WsCoreId, objB.Id, "QA", "Synthetic", DataClassification.Internal, null, null, "{}"));
        Assert.Equal(HttpStatusCode.Created, cResp.StatusCode);
        var objC = (await cResp.Content.ReadFromJsonAsync<CatalogObjectDetailDto>(ExplorerApiFactory.JsonOptions))!.Object;

        // 1. Self-parent attempt rejected (422)
        var selfMove = await client.PostAsJsonAsync($"/api/v1/objects/{objA.Id}/move", new MoveObjectRequest(objA.Id, objA.RowVersion));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, selfMove.StatusCode);
        var selfErr = await selfMove.Content.ReadFromJsonAsync<ApiErrorResponse>(ExplorerApiFactory.JsonOptions);
        Assert.Equal("CONTAINMENT_CYCLE", selfErr!.Code);

        // 2. Multi-hop ancestor cycle attempt (A under C) rejected (422)
        var cycleMove = await client.PostAsJsonAsync($"/api/v1/objects/{objA.Id}/move", new MoveObjectRequest(objC.Id, objA.RowVersion));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, cycleMove.StatusCode);
        var cycleErr = await cycleMove.Content.ReadFromJsonAsync<ApiErrorResponse>(ExplorerApiFactory.JsonOptions);
        Assert.Equal("CONTAINMENT_CYCLE", cycleErr!.Code);

        // 3. Direct SQL bypass attempt MUST still be rejected by PostgreSQL trigger (SQLSTATE 23514)
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        var pgEx = await Assert.ThrowsAsync<PostgresException>(async () =>
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE catalog_objects SET \"ParentObjectId\" = {objC.Id} WHERE \"Id\" = {objA.Id}"));
        Assert.Equal("23514", pgEx.SqlState);
    }

    [Fact]
    public async Task Invalid_Relationship_Endpoints_Are_Rejected()
    {
        await factory.ResetAndSeedAsync();
        using var client = factory.CreateClientAs("editor-core");

        // READS_WRITES requires Target to be Database; SVC-AUTH-TOKEN is a Service -> 422
        var badTarget = await client.PostAsJsonAsync("/api/v1/relationships", new CreateRelationshipRequest(
            "REL-BAD-01",
            SyntheticSeedData.ObjAppDigitalBankingId,
            SyntheticSeedData.ObjSvcAuthTokenId,
            "READS_WRITES",
            SyntheticSeedData.WsCoreId,
            "SQL",
            "5432",
            "Invalid target type test",
            "Standard",
            DataClassification.Internal,
            null));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, badTarget.StatusCode);
        var err = await badTarget.Content.ReadFromJsonAsync<ApiErrorResponse>(ExplorerApiFactory.JsonOptions);
        Assert.Equal("INVALID_RELATIONSHIP_ENDPOINT", err!.Code);

        // Self-loop relationship rejected (422)
        var selfLoop = await client.PostAsJsonAsync("/api/v1/relationships", new CreateRelationshipRequest(
            "REL-BAD-02",
            SyntheticSeedData.ObjSvcAuthTokenId,
            SyntheticSeedData.ObjSvcAuthTokenId,
            "DEPENDS_ON",
            SyntheticSeedData.WsCoreId,
            "HTTPS",
            "443",
            "Self loop test",
            "Standard",
            DataClassification.Internal,
            null));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, selfLoop.StatusCode);
    }

    [Fact]
    public async Task Authorized_CrossWorkspace_Reuse_Works_And_Ungranted_Access_Is_Denied()
    {
        await factory.ResetAndSeedAsync();
        using var paymentsClient = factory.CreateClientAs("editor-payments");

        // Payments editor sees APP-PAYMENT-SWITCH (own workspace) and SVC-AUTH-TOKEN (via GRANT-001),
        // and does NOT see APP-AI-AGENT (no grant), DB-LEDGER-CORE (Restricted), or SVC-VAULT-HSM (Security).
        var list = await paymentsClient.GetFromJsonAsync<List<CatalogObjectSummaryDto>>(
            "/api/v1/objects", ExplorerApiFactory.JsonOptions);
        Assert.NotNull(list);
        Assert.Contains(list, o => o.ObjectKey == "APP-PAYMENT-SWITCH" && !o.IsReusedViaGrant);
        Assert.Contains(list, o => o.ObjectKey == "SVC-AUTH-TOKEN" && o.IsReusedViaGrant);
        Assert.DoesNotContain(list, o => o.ObjectKey == "APP-AI-AGENT");
        Assert.DoesNotContain(list, o => o.ObjectKey == "DB-LEDGER-CORE");
        Assert.DoesNotContain(list, o => o.ObjectKey == "SVC-VAULT-HSM");

        // Search must also never leak unauthorized objects!
        var searchVault = await paymentsClient.GetFromJsonAsync<List<CatalogObjectSummaryDto>>(
            "/api/v1/objects?search=VAULT", ExplorerApiFactory.JsonOptions);
        Assert.Empty(searchVault!);

        // Direct GET on ungranted cross-workspace object -> 403
        var directVault = await paymentsClient.GetAsync($"/api/v1/objects/{SyntheticSeedData.ObjSvcVaultHsmId}");
        Assert.Equal(HttpStatusCode.Forbidden, directVault.StatusCode);

        // Authorized reuse: Payments editor CAN create relationship in Payments referencing SVC-AUTH-TOKEN
        var okRel = await paymentsClient.PostAsJsonAsync("/api/v1/relationships", new CreateRelationshipRequest(
            "REL-PAY-AUTH-2",
            SyntheticSeedData.ObjAppPaymentSwitchId,
            SyntheticSeedData.ObjSvcAuthTokenId,
            "CALLS_API",
            SyntheticSeedData.WsPaymentsId,
            "HTTPS",
            "8443",
            "Token introspection via explicit reuse grant",
            "High",
            DataClassification.Internal,
            null));
        Assert.Equal(HttpStatusCode.Created, okRel.StatusCode);

        // Reuse grant does NOT allow editing canonical SVC-AUTH-TOKEN in Core workspace (AC-025)
        var editReused = await paymentsClient.PatchAsJsonAsync(
            $"/api/v1/objects/{SyntheticSeedData.ObjSvcAuthTokenId}",
            new UpdateObjectRequest("Tampered Title", "Nope", "Payments", "Synthetic", DataClassification.Internal, null, null, "{}", 1));
        Assert.Equal(HttpStatusCode.Forbidden, editReused.StatusCode);

        // Denied cross-workspace attempt: linking to APP-AI-AGENT (no reuse grant to Payments) -> 403
        var deniedRel = await paymentsClient.PostAsJsonAsync("/api/v1/relationships", new CreateRelationshipRequest(
            "REL-PAY-DENIED",
            SyntheticSeedData.ObjAppPaymentSwitchId,
            SyntheticSeedData.ObjAppAiAgentId,
            "CALLS_API",
            SyntheticSeedData.WsPaymentsId,
            "HTTPS",
            "443",
            "Unauthorized cross-workspace link attempt",
            "Standard",
            DataClassification.Internal,
            null));
        Assert.Equal(HttpStatusCode.Forbidden, deniedRel.StatusCode);
        var deniedErr = await deniedRel.Content.ReadFromJsonAsync<ApiErrorResponse>(ExplorerApiFactory.JsonOptions);
        Assert.Equal("CROSS_WORKSPACE_REUSE_DENIED", deniedErr!.Code);
    }

    [Fact]
    public async Task Classification_Filtering_And_Default_Off_Sensitive_Projection_Are_Enforced_ServerSide()
    {
        await factory.ResetAndSeedAsync();

        // Unauthenticated -> 401
        using var anonClient = factory.CreateClient();
        var anonResp = await anonClient.GetAsync("/api/v1/objects");
        Assert.Equal(HttpStatusCode.Unauthorized, anonResp.StatusCode);

        // viewer-core has Internal clearance and canRevealSensitive=false
        using var viewerClient = factory.CreateClientAs("viewer-core");
        var viewerObjects = await viewerClient.GetFromJsonAsync<List<CatalogObjectSummaryDto>>(
            "/api/v1/objects", ExplorerApiFactory.JsonOptions);
        Assert.NotNull(viewerObjects);
        Assert.Contains(viewerObjects, o => o.ObjectKey == "SVC-AUTH-TOKEN");
        Assert.DoesNotContain(viewerObjects, o => o.ObjectKey == "DB-LEDGER-CORE"); // Restricted
        Assert.DoesNotContain(viewerObjects, o => o.ObjectKey == "SVC-VAULT-HSM");  // HighlyRestricted

        // Restricted relationship REL-004 must be hidden from Internal-only viewer
        var viewerRels = await viewerClient.GetFromJsonAsync<List<RelationshipDto>>(
            "/api/v1/relationships", ExplorerApiFactory.JsonOptions);
        Assert.DoesNotContain(viewerRels!, r => r.RelationshipKey == "REL-004");

        // Viewer requesting revealSensitive=true -> 403
        var viewerReveal = await viewerClient.GetAsync($"/api/v1/objects/{SyntheticSeedData.ObjSvcAuthTokenId}?revealSensitive=true");
        Assert.Equal(HttpStatusCode.Forbidden, viewerReveal.StatusCode);

        // editor-core has Restricted clearance + canRevealSensitive=true:
        // Default request (revealSensitive omitted/false) MUST NOT ship sensitive values!
        using var editorClient = factory.CreateClientAs("editor-core");
        var defaultResp = await editorClient.GetAsync($"/api/v1/objects/{SyntheticSeedData.ObjSvcAuthTokenId}");
        Assert.Equal(HttpStatusCode.OK, defaultResp.StatusCode);
        Assert.Contains("no-store", defaultResp.Headers.CacheControl?.ToString() ?? string.Empty);

        var rawDefaultBody = await defaultResp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("svc-auth-token.internal.bambuchabank.example", rawDefaultBody);
        Assert.DoesNotContain("AUTH-Z1", rawDefaultBody);

        var defaultDto = JsonSerializer.Deserialize<CatalogObjectDetailDto>(rawDefaultBody, ExplorerApiFactory.JsonOptions)!;
        Assert.True(defaultDto.Object.HasSensitiveFields);
        Assert.False(defaultDto.Object.SensitiveFieldsRevealed);
        Assert.Null(defaultDto.Object.SensitiveEndpoint);
        Assert.Null(defaultDto.Object.SensitiveNotes);

        // Explicit authorized reveal returns restricted values and records audit without secret text
        var revealedDto = await editorClient.GetFromJsonAsync<CatalogObjectDetailDto>(
            $"/api/v1/objects/{SyntheticSeedData.ObjSvcAuthTokenId}?revealSensitive=true",
            ExplorerApiFactory.JsonOptions);
        Assert.True(revealedDto!.Object.SensitiveFieldsRevealed);
        Assert.Equal("svc-auth-token.internal.bambuchabank.example:8443", revealedDto.Object.SensitiveEndpoint);
        Assert.Contains("AUTH-Z1", revealedDto.Object.SensitiveNotes);
    }

    [Theory]
    [InlineData("Production", true, "")]
    [InlineData("Staging", true, "https://idp.bambuchabank.example")]
    [InlineData("Production", false, "")]
    public void Startup_Guard_Refuses_Dev_Auth_Or_Missing_Oidc_Outside_Development(
        string environmentName,
        bool enableSyntheticDevAuth,
        string oidcAuthority)
    {
        var env = new StubHostEnvironment(environmentName);
        var opts = new AuthOptions
        {
            EnableSyntheticDevAuth = enableSyntheticDevAuth,
            OidcAuthority = oidcAuthority,
        };

        var ex = Assert.Throws<InvalidOperationException>(() => DevAuthStartupGuard.ValidateOrThrow(env, opts));
        Assert.Contains("SECURITY_GUARD", ex.Message);
    }

    [Fact]
    public void Host_Refuses_To_Boot_With_Dev_Auth_In_Production_Environment()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
        {
            using var prodFactory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.ConfigureAppConfiguration((_, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] = ExplorerApiFactory.TestConnectionString,
                        ["Auth:EnableSyntheticDevAuth"] = "true",
                        ["Auth:OidcAuthority"] = "",
                    });
                });
            });

            _ = prodFactory.CreateClient();
        });

        Assert.Contains("SECURITY_GUARD", ex.Message);
    }

    private sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "InfrastructureExplorer.Api";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
