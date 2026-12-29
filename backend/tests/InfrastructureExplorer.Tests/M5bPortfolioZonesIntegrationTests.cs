using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using InfrastructureExplorer.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace InfrastructureExplorer.Tests;

[Collection("Database")]
public sealed class M5bPortfolioZonesIntegrationTests(ExplorerApiFactory factory)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private async Task ResetAndSeedPortfolioAsync()
    {
        await factory.ResetAndSeedAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        await SyntheticSeedData.SeedEnterpriseAiAgentReferenceAsync(db);
        await SyntheticSeedData.SeedPublishedWalkthroughDiagramsAsync(db);
        await SyntheticSeedData.SeedPortfolioDomainsAsync(db);
        await SyntheticSeedData.SeedPortfolioDomainsAsync(db); // Idempotent
    }

    private HttpClient ClientAs(string userId) => factory.CreateClientAs(userId);

    [Fact]
    public async Task PortfolioOverview_And_GlobalSearch_Enforce_ServerSideAuthorization_And_7DomainSeed()
    {
        await ResetAndSeedPortfolioAsync();

        // Core Architect sees all 6 Core published domains (Payments diagram is in WS-BAMBUCHA-PAYMENTS)
        using var coreClient = ClientAs("editor-core");
        var coreOverviewRes = await coreClient.GetAsync("/api/v1/portfolio/overview");
        Assert.Equal(HttpStatusCode.OK, coreOverviewRes.StatusCode);
        Assert.Contains("no-store", coreOverviewRes.Headers.CacheControl?.ToString() ?? string.Empty);

        var coreOverview = await coreOverviewRes.Content.ReadFromJsonAsync<PortfolioOverviewDto>(JsonOptions);
        Assert.NotNull(coreOverview);
        Assert.Equal(7, coreOverview!.PublishedDiagramCount);
        Assert.Contains(coreOverview.Domains, d => d.DiagramId == SyntheticSeedData.DiagJiraDcId && d.ZoneCount == 3);
        Assert.Contains(coreOverview.Domains, d => d.DiagramId == SyntheticSeedData.DiagDcDrId && d.ZoneCount == 3);
        Assert.Contains(coreOverview.Domains, d => d.DiagramId == SyntheticSeedData.DiagIdentityId && d.ZoneCount == 3);
        Assert.Contains(coreOverview.Domains, d => d.DiagramId == SyntheticSeedData.DiagPaymentsId && !d.CanEdit);
        Assert.Equal(12, coreOverview.BrowseCategories.Length);

        // Payments Architect sees only Payments diagram (1), never Core-only diagrams
        using var payOverviewClient = ClientAs("editor-payments");
        var payOverview = await payOverviewClient.GetFromJsonAsync<PortfolioOverviewDto>("/api/v1/portfolio/overview", JsonOptions);
        Assert.NotNull(payOverview);
        Assert.Equal(1, payOverview!.PublishedDiagramCount);
        Assert.All(payOverview.Domains, d => Assert.Equal(SyntheticSeedData.DiagPaymentsId, d.DiagramId));

        // Internal Viewer (viewer-core) never sees Restricted Core Ledger diagram or Restricted objects in overview or global search
        using var viewerClient = ClientAs("viewer-core");
        var viewerOverview = await viewerClient.GetFromJsonAsync<PortfolioOverviewDto>("/api/v1/portfolio/overview", JsonOptions);
        Assert.NotNull(viewerOverview);
        Assert.Equal(5, viewerOverview!.PublishedDiagramCount);
        Assert.DoesNotContain(viewerOverview.Domains, d => d.DiagramId == SyntheticSeedData.DiagCoreLedgerId);

        var viewerSearch = await viewerClient.GetFromJsonAsync<GlobalSearchResultDto>("/api/v1/search?q=LEDGER", JsonOptions);
        Assert.NotNull(viewerSearch);
        Assert.Empty(viewerSearch!.Objects);
        Assert.Empty(viewerSearch.Diagrams);

        // Payments editor global search finds only Payments + granted SVC-AUTH-TOKEN
        using var payClient = ClientAs("editor-payments");
        var paySearch = await payClient.GetFromJsonAsync<GlobalSearchResultDto>("/api/v1/search?q=JIRA", JsonOptions);
        Assert.NotNull(paySearch);
        Assert.Empty(paySearch!.Objects);
        Assert.Empty(paySearch.Diagrams);

        var payTokenSearch = await payClient.GetFromJsonAsync<GlobalSearchResultDto>("/api/v1/search?q=OIDC", JsonOptions);
        Assert.NotNull(payTokenSearch);
        Assert.Contains(payTokenSearch!.Apis, a => a.ApiKey == "API-OIDC-TOKEN");
    }

    [Fact]
    public async Task BuilderZones_RoundTrip_InDraftAndImmutableRelease_And_RejectInvalidGeometry()
    {
        await ResetAndSeedPortfolioAsync();
        using var client = ClientAs("editor-core");

        var createdRes = await client.PostAsJsonAsync("/api/v1/diagrams", new CreateBuilderDiagram(
            SyntheticSeedData.WsCoreId,
            "Zoned Architecture Test",
            false));
        Assert.Equal(HttpStatusCode.Created, createdRes.StatusCode);
        var diagramId = await createdRes.Content.ReadFromJsonAsync<Guid>(JsonOptions);

        // Invalid zone (width < 120) must be rejected with 422
        var invalidRes = await client.PutAsJsonAsync($"/api/v1/diagrams/{diagramId}/draft", new SaveBuilderDraft(
            1,
            new BuilderDraft(
                [new(SyntheticSeedData.ObjAppDigitalBankingId, 100, 120)],
                [],
                [new("z-bad", "TOO NARROW", 40, 60, 50, 150, "#0A64C8")])));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalidRes.StatusCode);

        // Valid presentation zone saves and publishes cleanly without altering canonical parent
        var saveRes = await client.PutAsJsonAsync($"/api/v1/diagrams/{diagramId}/draft", new SaveBuilderDraft(
            1,
            new BuilderDraft(
                [new(SyntheticSeedData.ObjAppDigitalBankingId, 100, 120)],
                [],
                [new("z-edge", "CUSTOMER CHANNELS", 40, 60, 320, 200, "#0A64C8")])));
        Assert.Equal(HttpStatusCode.OK, saveRes.StatusCode);
        var saved = await saveRes.Content.ReadFromJsonAsync<DiagramVersion>(JsonOptions);
        Assert.NotNull(saved?.Graph.Zones);
        Assert.Single(saved!.Graph.Zones!);
        Assert.Equal("CUSTOMER CHANNELS", saved.Graph.Zones![0].Label);

        var pubRes = await client.PostAsJsonAsync(
            $"/api/v1/diagrams/{diagramId}/publish",
            new BuilderTransition(saved.Version, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.OK, pubRes.StatusCode);

        var published = await client.GetFromJsonAsync<DiagramVersion>($"/api/v1/diagrams/{diagramId}/published", JsonOptions);
        Assert.NotNull(published?.Graph.Zones);
        Assert.Single(published!.Graph.Zones!);
        Assert.Equal("z-edge", published.Graph.Zones![0].Id);
    }
}
