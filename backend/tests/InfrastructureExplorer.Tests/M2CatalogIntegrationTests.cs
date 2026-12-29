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

[CollectionDefinition("Database")]
public sealed class DatabaseCollection : ICollectionFixture<ExplorerApiFactory>;

[Collection("Database")]
public sealed class M2CatalogIntegrationTests(ExplorerApiFactory factory)
{
    [Fact]
    public async Task Builder_Separates_Placement_Draft_And_Immutable_Publication()
    {
        await factory.ResetAndSeedAsync();
        using var editor = factory.CreateClientAs("editor-core");
        using var viewer = factory.CreateClientAs("viewer-core");
        using var other = factory.CreateClientAs("editor-payments");
        var objectId = SyntheticSeedData.ObjSvcAuthTokenId;
        using var createdObject = await editor.PostAsJsonAsync("/api/v1/objects", new CreateObjectRequest(
            "SVC-M3-NEW", "Synthetic builder service", "", "Service", SyntheticSeedData.WsCoreId, null,
            "QA", "Synthetic", DataClassification.Internal, null, null, "{}"));
        Assert.Equal(HttpStatusCode.Created, createdObject.StatusCode);
        var newObject = (await createdObject.Content.ReadFromJsonAsync<CatalogObjectDetailDto>())!.Object.Id;
        var graph = new BuilderDraft(
            [new(objectId, 20, 40), new(SyntheticSeedData.ObjAppDigitalBankingId, 220, 40), new(newObject, 80, 200)],
            [new(SyntheticSeedData.RelDigitalBankingAuthId, "animated")]);

        async Task<Guid> CreateAsync(string title)
        {
            using var response = await editor.PostAsJsonAsync("/api/v1/diagrams", new CreateBuilderDiagram(SyntheticSeedData.WsCoreId, title, false));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return await response.Content.ReadFromJsonAsync<Guid>();
        }

        var first = await CreateAsync("Synthetic channels");
        var second = await CreateAsync("Synthetic services");
        var firstPath = $"/api/v1/diagrams/{first}";
        var secondPath = $"/api/v1/diagrams/{second}";
        using var draftDenied = await viewer.GetAsync($"{firstPath}/draft");
        Assert.Equal(HttpStatusCode.NotFound, draftDenied.StatusCode);
        using var bad = await editor.PutAsJsonAsync($"{firstPath}/draft", new SaveBuilderDraft(1,
            new BuilderDraft([new(objectId, 0, 0)], graph.Links)));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, bad.StatusCode);
        using var save = await editor.PutAsJsonAsync($"{firstPath}/draft", new SaveBuilderDraft(1, graph));
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);
        var saved = (await save.Content.ReadFromJsonAsync<DiagramVersion>())!;
        using var secondSave = await editor.PutAsJsonAsync($"{secondPath}/draft", new SaveBuilderDraft(1, new BuilderDraft([new(objectId, 600, 60)], [])));
        Assert.Equal(HttpStatusCode.OK, secondSave.StatusCode);
        var secondDraft = (await secondSave.Content.ReadFromJsonAsync<DiagramVersion>())!;
        Assert.Equal(600, Assert.Single(secondDraft.Graph.Nodes).X);
        var used = await editor.GetFromJsonAsync<Guid[]>($"/api/v1/objects/{objectId}/where-used");
        Assert.Equal(new[] { first, second }.Order(), used!.Order());

        using var stale = await editor.PutAsJsonAsync($"{firstPath}/draft", new SaveBuilderDraft(1, graph));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var command = new BuilderTransition(saved.Version, Guid.NewGuid());
        using var published = await editor.PostAsJsonAsync($"{firstPath}/publish", command);
        Assert.Equal(HttpStatusCode.OK, published.StatusCode);
        var firstRelease = (await published.Content.ReadFromJsonAsync<DiagramVersion>())!;
        using var replayRequest = new HttpRequestMessage(HttpMethod.Post, $"{firstPath}/publish")
        {
            Content = JsonContent.Create(command with { RequestKey = null }),
        };
        replayRequest.Headers.Add("Idempotency-Key", command.RequestKey.ToString());
        using var replay = await editor.SendAsync(replayRequest);
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.Equal(firstRelease.ReleaseId, (await replay.Content.ReadFromJsonAsync<DiagramVersion>())!.ReleaseId);
        using var inaccessible = await other.GetAsync($"{firstPath}/published");
        Assert.Equal(HttpStatusCode.NotFound, inaccessible.StatusCode);

        using var remove = await editor.PutAsJsonAsync($"{firstPath}/draft",
            new SaveBuilderDraft(saved.Version + 1, new BuilderDraft([], [])));
        Assert.Equal(HttpStatusCode.OK, remove.StatusCode);
        var reader = await viewer.GetFromJsonAsync<DiagramVersion>($"{firstPath}/published");
        Assert.Equal(20, reader!.Graph.Nodes.Single(node => node.ObjectId == objectId).X);
        Assert.Contains(reader.Graph.Nodes, node => node.ObjectId == newObject);
        Assert.Single(reader.Graph.Edges);
        Assert.Single((await viewer.GetFromJsonAsync<BuilderRelease[]>($"{firstPath}/releases"))!);
        Assert.Equal(objectId, Assert.Single((await editor.GetFromJsonAsync<DiagramVersion>($"{secondPath}/draft"))!.Graph.Nodes).ObjectId);
        using var retire = await editor.PostAsJsonAsync($"/api/v1/objects/{objectId}/retire", new RetireObjectRequest(1));
        Assert.Equal(HttpStatusCode.Conflict, retire.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        Assert.Equal(1, await db.AuditEvents.CountAsync(audit => audit.Action == "DIAGRAM_PUBLISH" && audit.TargetId == first));
        Assert.Equal(1, await db.CatalogObjects.CountAsync(item => item.Id == objectId));
        var exception = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE builder_releases SET version = 99 WHERE id = {firstRelease.ReleaseId}"));
        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);

        var competing = await Task.WhenAll(
            editor.PutAsJsonAsync($"{secondPath}/draft", new SaveBuilderDraft(secondDraft.Version, new BuilderDraft([new(objectId, 610, 60)], []))),
            editor.PutAsJsonAsync($"{secondPath}/draft", new SaveBuilderDraft(secondDraft.Version, new BuilderDraft([new(objectId, 620, 60)], []))));
        Assert.Single(competing, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(competing, response => response.StatusCode == HttpStatusCode.Conflict);

        var changed = (await remove.Content.ReadFromJsonAsync<DiagramVersion>())!;
        using var publishSecond = await editor.PostAsJsonAsync($"{firstPath}/publish", new BuilderTransition(changed.Version, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.OK, publishSecond.StatusCode);
        Assert.Empty((await viewer.GetFromJsonAsync<DiagramVersion>($"{firstPath}/published"))!.Graph.Nodes);
        var archived = await viewer.GetFromJsonAsync<DiagramVersion>($"{firstPath}/releases/{firstRelease.ReleaseId}");
        Assert.Equal(reader.Graph.Nodes, archived!.Graph.Nodes);
        Assert.Equal(reader.Graph.Edges, archived.Graph.Edges);
        var canonical = await db.CatalogObjects.SingleAsync(item => item.Id == objectId);
        canonical.Classification = DataClassification.HighlyRestricted;
        await db.SaveChangesAsync();
        using var reclassified = await viewer.GetAsync($"{firstPath}/releases/{firstRelease.ReleaseId}");
        Assert.Equal(HttpStatusCode.NotFound, reclassified.StatusCode);
    }

    [Fact]
    public async Task Builder_Four_Eyes_Rejects_Self_Approval_And_Stale_Review()
    {
        await factory.ResetAndSeedAsync();
        using var editor = factory.CreateClientAs("editor-core");
        using var approver = factory.CreateClientAs("admin-sec");
        using var created = await editor.PostAsJsonAsync("/api/v1/diagrams", new CreateBuilderDiagram(SyntheticSeedData.WsCoreId, "Synthetic review", true));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var path = $"/api/v1/diagrams/{await created.Content.ReadFromJsonAsync<Guid>()}";
        var draft = new BuilderDraft([new(SyntheticSeedData.ObjSvcAuthTokenId, 0, 0)], []);
        using var save = await editor.PutAsJsonAsync($"{path}/draft", new SaveBuilderDraft(1, draft));
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);
        var submission = new BuilderTransition(2, null);
        using var submit = await editor.PostAsJsonAsync($"{path}/submit", submission);
        Assert.Equal(HttpStatusCode.OK, submit.StatusCode);
        using var self = await editor.PostAsJsonAsync($"{path}/approve", submission);
        Assert.Equal(HttpStatusCode.Forbidden, self.StatusCode);
        using var approval = await approver.PostAsJsonAsync($"{path}/approve", submission);
        Assert.Equal(HttpStatusCode.OK, approval.StatusCode);
        using var change = await editor.PutAsJsonAsync($"{path}/draft", new SaveBuilderDraft(2, new BuilderDraft([new(SyntheticSeedData.ObjSvcAuthTokenId, 100, 100)], [])));
        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        using var stale = await editor.PostAsJsonAsync($"{path}/publish", new BuilderTransition(3, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        using var resubmit = await editor.PostAsJsonAsync($"{path}/submit", new BuilderTransition(3, null));
        Assert.Equal(HttpStatusCode.OK, resubmit.StatusCode);
        using var reapprove = await approver.PostAsJsonAsync($"{path}/approve", new BuilderTransition(3, null));
        Assert.Equal(HttpStatusCode.OK, reapprove.StatusCode);
        using var published = await editor.PostAsJsonAsync($"{path}/publish", new BuilderTransition(3, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.OK, published.StatusCode);

        using var adminCreated = await approver.PostAsJsonAsync("/api/v1/diagrams", new CreateBuilderDiagram(SyntheticSeedData.WsCoreId, "Synthetic reviewer separation", true));
        Assert.Equal(HttpStatusCode.Created, adminCreated.StatusCode);
        var adminPath = $"/api/v1/diagrams/{await adminCreated.Content.ReadFromJsonAsync<Guid>()}";
        using var adminSubmit = await approver.PostAsJsonAsync($"{adminPath}/submit", new BuilderTransition(1, null));
        Assert.Equal(HttpStatusCode.OK, adminSubmit.StatusCode);
        using var adminSelfApproval = await approver.PostAsJsonAsync($"{adminPath}/approve", new BuilderTransition(1, null));
        Assert.Equal(HttpStatusCode.Forbidden, adminSelfApproval.StatusCode);

        // Canonical object change after approval invalidates approval (AC-014) and permits fresh re-submission without deadlock.
        using var staleCatalogPathRes = await editor.PostAsJsonAsync("/api/v1/diagrams", new CreateBuilderDiagram(SyntheticSeedData.WsCoreId, "Synthetic catalog invalidation", true));
        Assert.Equal(HttpStatusCode.Created, staleCatalogPathRes.StatusCode);
        var staleDiagId = await staleCatalogPathRes.Content.ReadFromJsonAsync<Guid>();
        var stalePath = $"/api/v1/diagrams/{staleDiagId}";
        using var saveBeforeCatalog = await editor.PutAsJsonAsync($"{stalePath}/draft", new SaveBuilderDraft(1, draft));
        Assert.Equal(HttpStatusCode.OK, saveBeforeCatalog.StatusCode);
        using var submitBeforeCatalog = await editor.PostAsJsonAsync($"{stalePath}/submit", new BuilderTransition(2, null));
        Assert.Equal(HttpStatusCode.OK, submitBeforeCatalog.StatusCode);
        using var approveBeforeCatalog = await approver.PostAsJsonAsync($"{stalePath}/approve", new BuilderTransition(2, null));
        Assert.Equal(HttpStatusCode.OK, approveBeforeCatalog.StatusCode);
        using var editCanonical = await editor.PatchAsJsonAsync($"/api/v1/objects/{SyntheticSeedData.ObjSvcAuthTokenId}",
            new UpdateObjectRequest("Identity Token Service Updated", "Synthetic update", "Identity Platform Team",
                "Synthetic", DataClassification.Internal, null, null, "{}", 1));
        Assert.Equal(HttpStatusCode.OK, editCanonical.StatusCode);
        using var publishAfterCatalogEdit = await editor.PostAsJsonAsync($"{stalePath}/publish", new BuilderTransition(2, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.Conflict, publishAfterCatalogEdit.StatusCode);
        var staleDraft = await editor.GetFromJsonAsync<DiagramVersion>($"{stalePath}/draft");
        Assert.Equal("Draft", staleDraft!.State);
        Assert.False(staleDraft.CanApprove);
        using var resubmitAfterCatalog = await editor.PostAsJsonAsync($"{stalePath}/submit", new BuilderTransition(2, null));
        Assert.Equal(HttpStatusCode.OK, resubmitAfterCatalog.StatusCode);
        using var reapproveAfterCatalog = await approver.PostAsJsonAsync($"{stalePath}/approve", new BuilderTransition(2, null));
        Assert.Equal(HttpStatusCode.OK, reapproveAfterCatalog.StatusCode);
        using var publishRecovered = await editor.PostAsJsonAsync($"{stalePath}/publish", new BuilderTransition(2, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.OK, publishRecovered.StatusCode);
    }

    [Fact]
    public async Task Builder_Enforces_CrossWorkspace_Reuse_Revocation_Redaction_And_Concurrent_Publish()
    {
        await factory.ResetAndSeedAsync();
        using var anon = factory.CreateClient();
        using var payments = factory.CreateClientAs("editor-payments");
        using var coreEditor = factory.CreateClientAs("editor-core");
        using var coreViewer = factory.CreateClientAs("viewer-core");

        // Unauthenticated requests to builder routes return 401.
        foreach (var route in new[] { "/api/v1/diagrams", $"/api/v1/objects/{SyntheticSeedData.ObjSvcAuthTokenId}/where-used" })
        {
            using var unauth = await anon.GetAsync(route);
            Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);
        }

        // Cross-workspace creation denied without Editor access in Core.
        using var forbiddenCreate = await payments.PostAsJsonAsync("/api/v1/diagrams",
            new CreateBuilderDiagram(SyntheticSeedData.WsCoreId, "Denied Core Diagram", false));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);

        // Payments editor creates a diagram reusing SVC-AUTH-TOKEN via GRANT-001 and REL-003.
        using var payCreated = await payments.PostAsJsonAsync("/api/v1/diagrams",
            new CreateBuilderDiagram(SyntheticSeedData.WsPaymentsId, "Payments Reuse Architecture", false));
        Assert.Equal(HttpStatusCode.Created, payCreated.StatusCode);
        var payDiagId = await payCreated.Content.ReadFromJsonAsync<Guid>();
        var payPath = $"/api/v1/diagrams/{payDiagId}";

        // Ungranted Core/Security objects cannot be placed on a Payments diagram.
        using var ungranted = await payments.PutAsJsonAsync($"{payPath}/draft", new SaveBuilderDraft(1,
            new BuilderDraft([new(SyntheticSeedData.ObjAppAiAgentId, 0, 0)], [])));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, ungranted.StatusCode);

        var payDraft = new BuilderDraft(
            [new(SyntheticSeedData.ObjAppPaymentSwitchId, 40, 40), new(SyntheticSeedData.ObjSvcAuthTokenId, 320, 40)],
            [new(SyntheticSeedData.RelPaymentSwitchAuthId, "animated")]);
        using var paySave = await payments.PutAsJsonAsync($"{payPath}/draft", new SaveBuilderDraft(1, payDraft));
        Assert.Equal(HttpStatusCode.OK, paySave.StatusCode);
        Assert.Contains("no-store", paySave.Headers.CacheControl?.ToString() ?? string.Empty);

        // Sensitive fields must never appear in draft or published diagram payloads (AC-021).
        var rawDraft = await paySave.Content.ReadAsStringAsync();
        Assert.DoesNotContain("svc-auth-token.internal.bambuchabank.example", rawDraft);
        Assert.DoesNotContain("AUTH-Z1", rawDraft);

        // Draft isolation in Where Used: unpublished Core diagram does not appear for viewer-core.
        using var coreCreated = await coreEditor.PostAsJsonAsync("/api/v1/diagrams",
            new CreateBuilderDiagram(SyntheticSeedData.WsCoreId, "Unpublished Core Draft", false));
        Assert.Equal(HttpStatusCode.Created, coreCreated.StatusCode);
        var coreDiagId = await coreCreated.Content.ReadFromJsonAsync<Guid>();
        using var coreSave = await coreEditor.PutAsJsonAsync($"/api/v1/diagrams/{coreDiagId}/draft",
            new SaveBuilderDraft(1, new BuilderDraft([new(SyntheticSeedData.ObjSvcAuthTokenId, 20, 20)], [])));
        Assert.Equal(HttpStatusCode.OK, coreSave.StatusCode);
        var viewerWhereUsed = await coreViewer.GetFromJsonAsync<Guid[]>($"/api/v1/objects/{SyntheticSeedData.ObjSvcAuthTokenId}/where-used");
        Assert.DoesNotContain(coreDiagId, viewerWhereUsed!);

        // Concurrent publish with identical Idempotency-Key returns same release with single audit event (AC-013).
        var sameKey = Guid.NewGuid();
        var concurrentSame = await Task.WhenAll(
            payments.PostAsJsonAsync($"{payPath}/publish", new BuilderTransition(2, sameKey)),
            payments.PostAsJsonAsync($"{payPath}/publish", new BuilderTransition(2, sameKey)));
        Assert.All(concurrentSame, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var r1 = (await concurrentSame[0].Content.ReadFromJsonAsync<DiagramVersion>())!;
        var r2 = (await concurrentSame[1].Content.ReadFromJsonAsync<DiagramVersion>())!;
        Assert.Equal(r1.ReleaseId, r2.ReleaseId);

        // Replay with same key but mismatched version is rejected with 409 Conflict.
        using var mismatchedReplay = await payments.PostAsJsonAsync($"{payPath}/publish", new BuilderTransition(3, sameKey));
        Assert.Equal(HttpStatusCode.Conflict, mismatchedReplay.StatusCode);

        // Concurrent publish with different keys commits once and rejects the second with 409 Conflict (AC-012).
        using var nextSave = await payments.PutAsJsonAsync($"{payPath}/draft", new SaveBuilderDraft(3,
            new BuilderDraft([new(SyntheticSeedData.ObjAppPaymentSwitchId, 80, 80), new(SyntheticSeedData.ObjSvcAuthTokenId, 360, 80)],
                [new(SyntheticSeedData.RelPaymentSwitchAuthId, "solid")])));
        Assert.Equal(HttpStatusCode.OK, nextSave.StatusCode);
        var concurrentDiff = await Task.WhenAll(
            payments.PostAsJsonAsync($"{payPath}/publish", new BuilderTransition(4, Guid.NewGuid())),
            payments.PostAsJsonAsync($"{payPath}/publish", new BuilderTransition(4, Guid.NewGuid())));
        Assert.Single(concurrentDiff, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(concurrentDiff, response => response.StatusCode == HttpStatusCode.Conflict);

        // Verify sensitive redaction on published snapshot, CREATE_DIAGRAM audit, single publish audit for replay, and DELETE immutability.
        using var pubResp = await payments.GetAsync($"{payPath}/published");
        Assert.Equal(HttpStatusCode.OK, pubResp.StatusCode);
        Assert.Contains("no-store", pubResp.Headers.CacheControl?.ToString() ?? string.Empty);
        var rawPub = await pubResp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("svc-auth-token.internal.bambuchabank.example", rawPub);
        Assert.DoesNotContain("AUTH-Z1", rawPub);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        Assert.Equal(1, await db.AuditEvents.CountAsync(a => a.Action == "CREATE_DIAGRAM" && a.TargetId == payDiagId));
        Assert.Equal(2, await db.AuditEvents.CountAsync(a => a.Action == "DIAGRAM_PUBLISH" && a.TargetId == payDiagId));
        var deleteEx = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM builder_releases WHERE id = {r1.ReleaseId}"));
        Assert.Equal(PostgresErrorCodes.CheckViolation, deleteEx.SqlState);

        // Revoking cross-workspace reuse grant enforces current authorization on historical releases (AC-026).
        var grant = await db.ObjectReuseGrants.SingleAsync(g => g.Id == SyntheticSeedData.GrantAuthTokenToPaymentsId);
        grant.IsActive = false;
        await db.SaveChangesAsync();
        using var revokedPublished = await payments.GetAsync($"{payPath}/releases/{r1.ReleaseId}");
        Assert.Equal(HttpStatusCode.NotFound, revokedPublished.StatusCode);
        var revokedHistory = await payments.GetFromJsonAsync<BuilderRelease[]>($"{payPath}/releases");
        Assert.Empty(revokedHistory!);
    }

    [Fact]
    public async Task Object_Type_Schema_Validates_Writes_And_Retirement_Preserves_Identity()
    {
        await factory.ResetAndSeedAsync();
        using var admin = factory.CreateClientAs("admin-sec");
        using var editor = factory.CreateClientAs("editor-core");
        var type = new CreateObjectTypeRequest("SyntheticQueue", "Synthetic queue", "data", [],
            new Dictionary<string, CatalogAttributeRule>
            {
                ["capacity"] = new("number", true, null, CopyOnClone: true),
                ["region"] = new("enum", true, ["north", "south"], CopyOnClone: true),
            });
        using var denied = await editor.PostAsJsonAsync("/api/v1/object-types", type);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using var typeResponse = await admin.PostAsJsonAsync("/api/v1/object-types", type);
        Assert.Equal(HttpStatusCode.Created, typeResponse.StatusCode);

        var request = new CreateObjectRequest("QUEUE-SYNTHETIC", "Synthetic queue", "", type.Key,
            SyntheticSeedData.WsCoreId, null, "QA", "Synthetic", DataClassification.Internal, null, null,
            """{"capacity":"invalid","region":"north"}""");
        using var malformedClassification = await editor.PostAsJsonAsync("/api/v1/objects",
            request with { Classification = (DataClassification)(-1) });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, malformedClassification.StatusCode);
        using var invalid = await editor.PostAsJsonAsync("/api/v1/objects", request);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);
        using var created = await editor.PostAsJsonAsync("/api/v1/objects",
            request with { AttributesJson = """{"capacity":5,"region":"north"}""" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var item = (await created.Content.ReadFromJsonAsync<CatalogObjectDetailDto>(ExplorerApiFactory.JsonOptions))!.Object;

        using var clone = await editor.PostAsJsonAsync($"/api/v1/objects/{item.Id}/clone",
            new CloneObjectRequest("QUEUE-CLONE", "Cloned queue", request.WorkspaceId, null));
        Assert.Equal(HttpStatusCode.Created, clone.StatusCode);
        var cloned = (await clone.Content.ReadFromJsonAsync<CatalogObjectDetailDto>(ExplorerApiFactory.JsonOptions))!;
        using var attributes = JsonDocument.Parse(cloned.AttributesJson);
        Assert.Equal(5, attributes.RootElement.GetProperty("capacity").GetInt32());

        using var retired = await editor.PostAsJsonAsync($"/api/v1/objects/{item.Id}/retire",
            new RetireObjectRequest(item.RowVersion));
        Assert.Equal(HttpStatusCode.OK, retired.StatusCode);
        var historical = (await retired.Content.ReadFromJsonAsync<CatalogObjectDetailDto>(ExplorerApiFactory.JsonOptions))!.Object;
        Assert.Equal(item.Id, historical.Id);
        Assert.Equal("Retired", historical.Lifecycle);
        var active = await editor.GetFromJsonAsync<List<CatalogObjectSummaryDto>>("/api/v1/objects", ExplorerApiFactory.JsonOptions);
        Assert.DoesNotContain(active!, entry => entry.Id == item.Id);
    }

    [Fact]
    public async Task Catalog_Routes_Reject_Missing_And_Unknown_Identities()
    {
        using var anonymous = factory.CreateClient();
        using var unknown = factory.CreateClientAs("unknown-synthetic-user");
        foreach (var path in new[] { "/api/v1/objects", "/api/v1/relationships", "/api/v1/object-types" })
        {
            using var missingResponse = await anonymous.GetAsync(path);
            using var invalidResponse = await unknown.GetAsync(path);
            Assert.Equal(HttpStatusCode.Unauthorized, missingResponse.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, invalidResponse.StatusCode);
        }
    }

    [Fact]
    public async Task Clone_Creates_An_Isolated_Canonical_Object()
    {
        await factory.ResetAndSeedAsync();
        using var client = factory.CreateClientAs("admin-sec");
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        var source = await db.CatalogObjects.SingleAsync(o => o.ObjectKey == "SVC-AUTH-TOKEN");
        source.SensitiveNotes = "Synthetic source-only note";
        source.AttributesJson = """{"externalId":"synthetic-source-only"}""";
        await db.SaveChangesAsync();

        var request = new CloneObjectRequest("SVC-CLONE", "Synthetic clone", source.WorkspaceId, null);
        using var response = await client.PostAsJsonAsync($"/api/v1/objects/{source.Id}/clone", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = (await response.Content.ReadFromJsonAsync<CatalogObjectDetailDto>(ExplorerApiFactory.JsonOptions))!;
        Assert.NotEqual(source.Id, result.Object.Id);
        Assert.NotEqual(Guid.Empty, result.Object.Id);
        Assert.Empty(result.ReuseGrants);
        Assert.Empty(result.IncomingRelationships);
        Assert.Empty(result.OutgoingRelationships);
        Assert.Empty(result.DirectChildren);
        var stored = await db.CatalogObjects.AsNoTracking().SingleAsync(o => o.Id == result.Object.Id);
        Assert.Equal(source.Classification, stored.Classification);
        Assert.Null(stored.SensitiveNotes);
        Assert.Null(stored.SensitiveEndpoint);
        Assert.Equal("{}", stored.AttributesJson);
        Assert.Equal("Synthetic source-only note", source.SensitiveNotes);

        using var viewer = factory.CreateClientAs("viewer-core");
        using var denied = await viewer.PostAsJsonAsync($"/api/v1/objects/{source.Id}/clone",
            request with { ObjectKey = "DENIED-CLONE" });
        Assert.False(denied.IsSuccessStatusCode);
        Assert.False(await db.CatalogObjects.AnyAsync(o => o.ObjectKey == "DENIED-CLONE"));
    }

    [Fact]
    public async Task Opposite_Moves_Commit_At_Most_One_Change()
    {
        await factory.ResetAndSeedAsync();
        using var client = factory.CreateClientAs("editor-core");
        async Task<CatalogObjectSummaryDto> CreateRootAsync(string key)
        {
            using var response = await client.PostAsJsonAsync("/api/v1/objects", new CreateObjectRequest(
                key, key, "", "Service", SyntheticSeedData.WsCoreId, null, "QA", "Synthetic",
                DataClassification.Internal, null, null, "{}"));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<CatalogObjectDetailDto>(ExplorerApiFactory.JsonOptions))!.Object;
        }

        var a = await CreateRootAsync("SVC-RACE-A");
        var b = await CreateRootAsync("SVC-RACE-B");
        var responses = await Task.WhenAll(
            client.PostAsJsonAsync($"/api/v1/objects/{a.Id}/move", new MoveObjectRequest(b.Id, a.RowVersion)),
            client.PostAsJsonAsync($"/api/v1/objects/{b.Id}/move", new MoveObjectRequest(a.Id, b.RowVersion)));
        foreach (var response in responses.Where(response => (int)response.StatusCode >= 500))
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.Fail($"Hierarchy move returned {response.StatusCode}: {body.Split('\n')[0]}");
        }
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, response => response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        var records = await db.CatalogObjects.AsNoTracking().Where(o => o.Id == a.Id || o.Id == b.Id).ToListAsync();
        Assert.Single(records, record => record.ParentObjectId.HasValue && record.RowVersion == 2);
        Assert.Single(records, record => record.ParentObjectId is null && record.RowVersion == 1);
        Assert.Equal(1, await db.AuditEvents.CountAsync(audit =>
            audit.Action == "MOVE_OBJECT" && (audit.TargetId == a.Id || audit.TargetId == b.Id)));
        var changed = records.Single(record => record.ParentObjectId.HasValue);
        using var stale = await client.PostAsJsonAsync($"/api/v1/objects/{changed.Id}/move", new MoveObjectRequest(null, 1));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
    }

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

        // Direct GET on an ungranted cross-workspace object is indistinguishable from a missing object.
        var directVault = await paymentsClient.GetAsync($"/api/v1/objects/{SyntheticSeedData.ObjSvcVaultHsmId}");
        Assert.Equal(HttpStatusCode.NotFound, directVault.StatusCode);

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

        // APP-AI-AGENT is outside the caller's scope.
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
        Assert.Equal(HttpStatusCode.NotFound, deniedRel.StatusCode);
        var deniedErr = await deniedRel.Content.ReadFromJsonAsync<ApiErrorResponse>(ExplorerApiFactory.JsonOptions);
        Assert.Equal("ENDPOINT_NOT_FOUND", deniedErr!.Code);
    }

    [Fact]
    public async Task Hidden_And_Missing_Objects_Return_Identical_Errors()
    {
        await factory.ResetAndSeedAsync();
        using var caller = factory.CreateClientAs("editor-payments");
        var hidden = SyntheticSeedData.ObjSvcVaultHsmId;
        var missing = Guid.NewGuid();
        var visible = SyntheticSeedData.ObjSvcAuthTokenId;
        var patch = new UpdateObjectRequest("Synthetic edit", "", "QA", "Synthetic",
            DataClassification.Internal, null, null, "{}", 1);
        var move = new MoveObjectRequest(null, 1);
        var grant = new CreateReuseGrantRequest(SyntheticSeedData.WsPaymentsId, "Synthetic test", null);
        var relationship = new CreateRelationshipRequest("REL-SCOPE-TEST", SyntheticSeedData.ObjAppPaymentSwitchId,
            visible, "CALLS_API", SyntheticSeedData.WsPaymentsId, "HTTPS", "443", "Synthetic test",
            "Standard", DataClassification.Internal, null);
        Func<Guid, Task<HttpResponseMessage>>[] routes =
        [
            id => caller.GetAsync($"/api/v1/objects/{id}"),
            id => caller.PatchAsJsonAsync($"/api/v1/objects/{id}", patch),
            id => caller.PostAsJsonAsync($"/api/v1/objects/{id}/move", move),
            id => caller.PostAsJsonAsync($"/api/v1/objects/{id}/reuse-grants", grant),
            id => caller.GetAsync($"/api/v1/relationships?objectId={id}"),
            id => caller.PostAsJsonAsync("/api/v1/relationships", relationship with { TargetObjectId = id }),
            id => caller.PostAsJsonAsync("/api/v1/relationships", relationship with { SourceObjectId = id }),
        ];
        foreach (var route in routes)
        {
            using var hiddenResponse = await route(hidden);
            using var missingResponse = await route(missing);
            Assert.Equal(HttpStatusCode.NotFound, hiddenResponse.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
            Assert.Equal(await missingResponse.Content.ReadAsStringAsync(), await hiddenResponse.Content.ReadAsStringAsync());
        }
        foreach (var route in routes[1..4])
        {
            using var denied = await route(visible);
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        }

        using var core = factory.CreateClientAs("editor-core");
        using var visibleEndpointDenied = await core.PostAsJsonAsync("/api/v1/relationships",
            relationship with { WorkspaceId = SyntheticSeedData.WsCoreId });
        Assert.Equal(HttpStatusCode.Forbidden, visibleEndpointDenied.StatusCode);
    }

    [Fact]
    public async Task Relationship_Reveal_Records_Redacted_Allowed_And_Denied_Events()
    {
        await factory.ResetAndSeedAsync();
        using var editor = factory.CreateClientAs("editor-core");
        using var viewer = factory.CreateClientAs("viewer-core");
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        var rel = await db.CatalogRelationships.SingleAsync(r => r.RelationshipKey == "REL-003");
        const string syntheticValue = "Synthetic relationship audit sentinel";
        rel.SensitiveDetails = syntheticValue;
        await db.SaveChangesAsync();

        var defaults = await editor.GetFromJsonAsync<List<RelationshipDto>>("/api/v1/relationships", ExplorerApiFactory.JsonOptions);
        Assert.All(defaults!, item => Assert.Null(item.SensitiveDetails));
        Assert.False(await db.AuditEvents.AnyAsync(a => a.Action.StartsWith("REVEAL_SENSITIVE_RELATIONSHIP")));

        using var denied = await viewer.GetAsync("/api/v1/relationships?revealSensitive=true");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using var deniedScope = await editor.GetAsync($"/api/v1/relationships?revealSensitive=true&workspaceId={SyntheticSeedData.WsPaymentsId}");
        Assert.Equal(HttpStatusCode.Forbidden, deniedScope.StatusCode);
        var listed = await editor.GetFromJsonAsync<List<RelationshipDto>>("/api/v1/relationships?revealSensitive=true",
            ExplorerApiFactory.JsonOptions);
        Assert.Null(Assert.Single(listed!, item => item.Id == rel.Id).SensitiveDetails);
        Assert.NotNull(Assert.Single(listed!, item => item.RelationshipKey == "REL-001").SensitiveDetails);

        var detail = await editor.GetFromJsonAsync<CatalogObjectDetailDto>(
            $"/api/v1/objects/{SyntheticSeedData.ObjSvcAuthTokenId}?revealSensitive=true", ExplorerApiFactory.JsonOptions);
        Assert.Null(Assert.Single(detail!.IncomingRelationships, item => item.Id == rel.Id).SensitiveDetails);
        Assert.NotNull(Assert.Single(detail.IncomingRelationships, item => item.RelationshipKey == "REL-001").SensitiveDetails);

        var events = await db.AuditEvents.AsNoTracking().Where(a => a.Action.StartsWith("REVEAL_SENSITIVE_RELATIONSHIP")).ToListAsync();
        Assert.Contains(events, a => a.ActorId == "viewer-core" && a.Outcome == "Denied" && a.TargetId == null);
        Assert.Contains(events, a => a.WorkspaceId == SyntheticSeedData.WsPaymentsId && a.Outcome == "Denied" && a.TargetId == null);
        Assert.Equal(2, events.Count(a => a.TargetId == rel.Id && a.Outcome == "Denied"));
        Assert.Equal(2, events.Count(a => a.TargetId == SyntheticSeedData.RelDigitalBankingAuthId && a.Outcome == "Allowed"));
        Assert.All(events, a =>
        {
            Assert.DoesNotContain(syntheticValue, a.DetailsRedacted);
            Assert.DoesNotContain("aud=bambucha", a.DetailsRedacted);
        });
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
