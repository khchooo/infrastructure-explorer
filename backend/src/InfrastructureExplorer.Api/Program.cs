using System.Text.Json.Serialization;
using InfrastructureExplorer.Api;
using InfrastructureExplorer.Domain;
using InfrastructureExplorer.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var authOptions = new AuthOptions();
builder.Configuration.GetSection("Auth").Bind(authOptions);

// Enforce refusal to start with synthetic Dev Auth outside Development (OQ-04).
DevAuthStartupGuard.ValidateOrThrow(builder.Environment, authOptions);

builder.Services.AddSingleton(sp =>
{
    var opts = new AuthOptions();
    sp.GetRequiredService<IConfiguration>().GetSection("Auth").Bind(opts);
    return opts;
});
builder.Services.AddSingleton<OidcBearerTokenValidator>();
builder.Services.AddSingleton<OidcClaimsUserMapper>();
builder.Services.AddSingleton(sp =>
{
    var opts = new JiraIntegrationOptions();
    sp.GetRequiredService<IConfiguration>().GetSection("Integrations:Jira").Bind(opts);
    return opts;
});
builder.Services.AddSingleton(sp =>
{
    var opts = new LiveStatusOptions();
    sp.GetRequiredService<IConfiguration>().GetSection("Integrations:LiveStatus").Bind(opts);
    return opts;
});
builder.Services.AddSingleton(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var boundAuth = new AuthOptions();
    cfg.GetSection("Auth").Bind(boundAuth);
    var jiraOpts = sp.GetRequiredService<JiraIntegrationOptions>();
    var liveOpts = sp.GetRequiredService<LiveStatusOptions>();
    return new SecurityPolicySettings(
        EnvironmentName: builder.Environment.EnvironmentName,
        EnableSyntheticDevAuth: boundAuth.EnableSyntheticDevAuth,
        OidcConfigured: !string.IsNullOrWhiteSpace(boundAuth.OidcAuthority),
        OidcRequireHttpsMetadata: boundAuth.OidcRequireHttpsMetadata,
        RequireStepUpForReveal: boundAuth.RequireStepUpForReveal,
        RevealSessionTtlMinutes: boundAuth.RevealSessionTtlMinutes,
        AllowSensitiveExport: boundAuth.AllowSensitiveExport,
        JiraEnabled: jiraOpts.Enabled,
        LiveStatusEnabled: liveOpts.Enabled);
});
builder.Services.AddSingleton(sp =>
{
    var opts = new SetupOptions();
    sp.GetRequiredService<IConfiguration>().GetSection("Setup").Bind(opts);
    return opts;
});
builder.Services.AddSingleton<SecretProtectionService>();
builder.Services.AddScoped<RequestUserAccessor>();
builder.Services.AddScoped<AuthorizationPolicyService>();
builder.Services.AddScoped<SetupAndLocalAuthService>();
builder.Services.AddScoped<UserAndAuthAdminService>();
builder.Services.AddHostedService<LdapSyncHostedService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<BuilderService>();
builder.Services.AddScoped<EnterpriseMapService>();
builder.Services.AddScoped<ObjectDetailApiService>();
builder.Services.AddScoped<PortfolioService>();
builder.Services.AddScoped<IJiraFixtureConnector, SyntheticJiraFixtureConnector>();
builder.Services.AddScoped<JiraIntegrationService>();
builder.Services.AddScoped<ILiveStatusMonitoringAdapter, SyntheticMonitoringFixtureAdapter>();
builder.Services.AddScoped<LiveStatusService>();
builder.Services.AddScoped<AdminAuditSecurityService>();
builder.Services.AddScoped<SimulationPresentationService>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");

builder.Services.AddDbContext<ExplorerDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql =>
        npgsql.MigrationsAssembly(typeof(ExplorerDbContext).Assembly.FullName)));

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:4173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders(SecurityHeadersAndCorrelationMiddleware.CorrelationHeader);
    });
});

var app = builder.Build();

// Re-enforce startup security guard using final resolved configuration (covers runtime & test overrides).
DevAuthStartupGuard.ValidateOrThrow(app.Environment, app.Services.GetRequiredService<AuthOptions>());

// Support explicit CLI commands: --migrate and/or --seed for repeatable setup.
if (args.Contains("--migrate", StringComparer.OrdinalIgnoreCase)
    || args.Contains("--seed", StringComparer.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
    if (args.Contains("--migrate", StringComparer.OrdinalIgnoreCase))
    {
        var setupSvc = scope.ServiceProvider.GetRequiredService<SetupAndLocalAuthService>();
        await setupSvc.BootstrapSystemAsync(applyMigrations: true);
        Console.WriteLine("Migrations and mandatory system configuration applied successfully.");
    }

    if (args.Contains("--seed", StringComparer.OrdinalIgnoreCase))
    {
        var seedJiraOptions = scope.ServiceProvider.GetRequiredService<JiraIntegrationOptions>();
        var seedLiveOptions = scope.ServiceProvider.GetRequiredService<LiveStatusOptions>();
        await SyntheticSeedData.SeedAsync(db);
        await SyntheticSeedData.SeedEnterpriseAiAgentReferenceAsync(db);
        await SyntheticSeedData.SeedPublishedWalkthroughDiagramsAsync(db);
        await SyntheticSeedData.SeedPortfolioDomainsAsync(db);
        await M5cExpandedPortfolioSeed.SeedAsync(db);
        await JiraIntegrationService.SeedBaselineFixturesAsync(db, seedJiraOptions);
        await LiveStatusService.SeedBaselineMappingsAsync(db, seedLiveOptions);
        await SimulationPresentationService.SeedBaselineM9Async(db);
        Console.WriteLine("Synthetic M2-M9 seed data applied idempotently.");
    }

    return;
}

// Repeatable, advisory-locked clean-install bootstrap on startup (zero synthetic demo data).
{
    using var bootstrapScope = app.Services.CreateScope();
    var setupOpts = bootstrapScope.ServiceProvider.GetRequiredService<SetupOptions>();
    var setupSvc = bootstrapScope.ServiceProvider.GetRequiredService<SetupAndLocalAuthService>();
    await setupSvc.BootstrapSystemAsync(applyMigrations: setupOpts.AutoMigrateOnStartup);
}

app.UseCors();
app.UseMiddleware<SecurityHeadersAndCorrelationMiddleware>();
app.UseMiddleware<SyntheticDevAuthMiddleware>();

app.MapGet("/health", async (ExplorerDbContext db, SecurityPolicySettings posture, AuthOptions opts, CancellationToken ct) =>
{
    var canConnect = await db.Database.CanConnectAsync(ct);
    var authMode = ResolveAuthMode(app.Environment.IsDevelopment(), posture, opts);
    return canConnect
        ? Results.Ok(new
        {
            status = "ok",
            mode = "ArchitectureMode",
            database = "connected",
            authMode,
        })
        : Results.Problem("Database unavailable", statusCode: 503);
});

app.MapGet("/health/ready", async (ExplorerDbContext db, SecurityPolicySettings posture, CancellationToken ct) =>
{
    var canConnect = await db.Database.CanConnectAsync(ct);
    if (!canConnect)
    {
        return Results.Problem("Database unavailable", statusCode: 503);
    }

    var pendingMigrations = (await db.Database.GetPendingMigrationsAsync(ct)).ToList();
    return pendingMigrations.Count == 0
        ? Results.Ok(new
        {
            status = "ready",
            mode = "ArchitectureMode",
            database = "connected",
            pendingMigrations = 0,
            oidcConfigured = posture.OidcConfigured,
        })
        : Results.Json(new
        {
            status = "degraded",
            database = "connected",
            pendingMigrations = pendingMigrations.Count,
        }, statusCode: 503);
});

var v1 = app.MapGroup("/api/v1");
var diagrams = v1.MapGroup("/diagrams");
diagrams.MapGet("/", async (RequestUserAccessor user, BuilderService builderService, CancellationToken ct) =>
    Results.Ok(await builderService.ListAsync(user.CurrentUser!, ct)));
diagrams.MapPost("/", async (CreateBuilderDiagram request, RequestUserAccessor user, BuilderService builderService, CancellationToken ct) =>
    ToHttpResult(await builderService.CreateAsync(user.CurrentUser!, request, ct)));
diagrams.MapGet("/{id:guid}/draft", async (Guid id, RequestUserAccessor user, BuilderService builderService, CancellationToken ct) =>
    BuilderRead(await builderService.ReadDraftAsync(user.CurrentUser!, id, ct)));
diagrams.MapPut("/{id:guid}/draft", async (Guid id, SaveBuilderDraft request, RequestUserAccessor user, BuilderService builderService, CancellationToken ct) =>
    ToHttpResult(await builderService.SaveAsync(user.CurrentUser!, id, request, ct)));
diagrams.MapGet("/{id:guid}/published", async (Guid id, RequestUserAccessor user, BuilderService builderService, CancellationToken ct) =>
    BuilderRead(await builderService.ReadReleaseAsync(user.CurrentUser!, id, null, ct)));
diagrams.MapGet("/{id:guid}/releases/{releaseId:guid}", async (Guid id, Guid releaseId, RequestUserAccessor user, BuilderService builderService, CancellationToken ct) =>
    BuilderRead(await builderService.ReadReleaseAsync(user.CurrentUser!, id, releaseId, ct)));
diagrams.MapGet("/{id:guid}/releases", async (Guid id, RequestUserAccessor user, BuilderService builderService, CancellationToken ct) =>
    BuilderRead(await builderService.HistoryAsync(user.CurrentUser!, id, ct)));
diagrams.MapPost("/{id:guid}/{action:regex(^(submit|approve|publish)$)}", async (
    Guid id, string action, BuilderTransition request, HttpContext http, RequestUserAccessor user, BuilderService builderService, CancellationToken ct) =>
{
    if (action == "publish" && http.Request.Headers.TryGetValue("Idempotency-Key", out var header))
    {
        if (!Guid.TryParse(header.ToString(), out var key) || key == Guid.Empty
            || (request.RequestKey.HasValue && request.RequestKey.Value != key))
        {
            return Results.Json(new ApiErrorResponse("DIAGRAM_REQUEST_KEY_INVALID", "Provide one valid publication request key."), statusCode: 422);
        }
        request = request with { RequestKey = key };
    }
    return ToHttpResult(await builderService.TransitionAsync(user.CurrentUser!, id, action, request, ct));
});
v1.MapGet("/objects/{id:guid}/where-used", async (Guid id, RequestUserAccessor user, BuilderService builderService, CancellationToken ct) =>
    Results.Ok(await builderService.WhereUsedAsync(user.CurrentUser!, id, ct)));
v1.MapGet("/objects/{id:guid}/scoped-detail", async (Guid id, RequestUserAccessor user, ObjectDetailApiService detailService, CancellationToken ct) =>
    ToHttpResult(await detailService.GetScopedDetailAsync(user.CurrentUser!, id, ct)));

var apis = v1.MapGroup("/apis");
apis.MapGet("/", async (string? search, Guid? workspaceId, Guid? objectId, RequestUserAccessor user, ObjectDetailApiService detailService, CancellationToken ct) =>
    ToHttpResult(await detailService.ListApisAsync(user.CurrentUser!, search, workspaceId, objectId, ct)));
apis.MapPost("/", async (CreateApiContractRequest request, RequestUserAccessor user, ObjectDetailApiService detailService, CancellationToken ct) =>
{
    var res = await detailService.CreateApiContractAsync(user.CurrentUser!, request, ct);
    return ToHttpResult(res, res.IsSuccess ? $"/api/v1/apis/{res.Value!.Id}" : null);
});
apis.MapPost("/{apiId:guid}/consumers", async (Guid apiId, LinkApiConsumerRequest request, RequestUserAccessor user, ObjectDetailApiService detailService, CancellationToken ct) =>
    ToHttpResult(await detailService.LinkApiConsumerAsync(user.CurrentUser!, apiId, request, ct)));

v1.MapGet("/portfolio/overview", async (HttpContext http, RequestUserAccessor user, PortfolioService portfolio, CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await portfolio.GetOverviewAsync(user.CurrentUser!, ct));
});
v1.MapGet("/search", async (string? q, int? limit, HttpContext http, RequestUserAccessor user, PortfolioService portfolio, CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await portfolio.GlobalSearchAsync(user.CurrentUser!, q, limit, ct));
});

var enterpriseMap = v1.MapGroup("/enterprise-map");
enterpriseMap.MapGet("/", async (
    string? search,
    Guid? workspaceId,
    string[]? category,
    string? relationshipType,
    int? limit,
    RequestUserAccessor user,
    EnterpriseMapService mapService,
    CancellationToken ct) =>
    ToHttpResult(await mapService.GetOverviewAsync(user.CurrentUser!, search, workspaceId, category, relationshipType, limit, ct)));
enterpriseMap.MapGet("/dependencies/{objectId:guid}", async (
    Guid objectId,
    string? direction,
    int? depth,
    string[]? category,
    string? relationshipType,
    Guid[]? excludeObjectIds,
    int? limit,
    RequestUserAccessor user,
    EnterpriseMapService mapService,
    CancellationToken ct) =>
    ToHttpResult(await mapService.GetDependenciesAsync(
        user.CurrentUser!, objectId, direction, depth, category, relationshipType, excludeObjectIds, limit, ct)));
enterpriseMap.MapGet("/domains", async (
    HttpContext http,
    RequestUserAccessor user,
    EnterpriseMapService mapService,
    CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await mapService.GetDomainMapAsync(user.CurrentUser!, ct));
});
enterpriseMap.MapGet("/search", async (
    string? q,
    Guid? workspaceId,
    string[]? category,
    int? limit,
    RequestUserAccessor user,
    EnterpriseMapService mapService,
    CancellationToken ct) =>
    ToHttpResult(await mapService.SearchAsync(user.CurrentUser!, q, workspaceId, category, limit, ct)));

var jira = v1.MapGroup("/integrations/jira");
jira.MapGet("/status", async (
    HttpContext http,
    RequestUserAccessor user,
    JiraIntegrationService jiraService,
    CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await jiraService.GetStatusAsync(user.CurrentUser!, ct));
});
jira.MapGet("/assets", async (
    string? status,
    string? search,
    Guid? objectId,
    HttpContext http,
    RequestUserAccessor user,
    JiraIntegrationService jiraService,
    CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await jiraService.ListAssetsAsync(user.CurrentUser!, status, search, objectId, ct));
});
jira.MapGet("/tech-debt", async (
    string? severity,
    string? status,
    string? category,
    string? search,
    Guid? objectId,
    bool? includeResolved,
    HttpContext http,
    RequestUserAccessor user,
    JiraIntegrationService jiraService,
    CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await jiraService.ListTechDebtAsync(
        user.CurrentUser!, severity, status, category, search, objectId, includeResolved ?? true, ct));
});
jira.MapGet("/objects/{objectId:guid}", async (
    Guid objectId,
    HttpContext http,
    RequestUserAccessor user,
    JiraIntegrationService jiraService,
    CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await jiraService.GetObjectSummaryAsync(user.CurrentUser!, objectId, ct));
});
jira.MapGet("/overlay", async (
    Guid[]? objectIds,
    HttpContext http,
    RequestUserAccessor user,
    JiraIntegrationService jiraService,
    CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await jiraService.GetDiagramOverlayAsync(user.CurrentUser!, objectIds, ct));
});
jira.MapPost("/sync", async (
    JiraSyncRequest request,
    HttpContext http,
    RequestUserAccessor user,
    JiraIntegrationService jiraService,
    CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await jiraService.RunSyncAsync(user.CurrentUser!, request, ct));
});

var liveStatus = v1.MapGroup("/integrations/live-status");
liveStatus.MapGet("/health", async (
    HttpContext http,
    RequestUserAccessor user,
    LiveStatusService liveStatusService,
    CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await liveStatusService.GetHealthAsync(user.CurrentUser!, ct));
});
liveStatus.MapGet("/objects", async (
    Guid[]? objectIds,
    string? scenario,
    HttpContext http,
    RequestUserAccessor user,
    LiveStatusService liveStatusService,
    CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await liveStatusService.GetSnapshotAsync(user.CurrentUser!, objectIds, scenario, ct));
});
liveStatus.MapGet("/objects/{objectId:guid}", async (
    Guid objectId,
    string? scenario,
    HttpContext http,
    RequestUserAccessor user,
    LiveStatusService liveStatusService,
    CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await liveStatusService.GetObjectStatusAsync(user.CurrentUser!, objectId, scenario, ct));
});
liveStatus.MapGet("/mappings", async (
    Guid? objectId,
    HttpContext http,
    RequestUserAccessor user,
    LiveStatusService liveStatusService,
    CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await liveStatusService.ListAuthorizedMappingsAsync(user.CurrentUser!, objectId, ct));
});
liveStatus.MapPost("/mappings", async (
    UpsertMonitoringMappingRequest request,
    HttpContext http,
    RequestUserAccessor user,
    LiveStatusService liveStatusService,
    CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await liveStatusService.UpsertMappingAsync(user.CurrentUser!, request, ct));
});
liveStatus.MapDelete("/mappings/{mappingId:guid}", async (
    Guid mappingId,
    HttpContext http,
    RequestUserAccessor user,
    LiveStatusService liveStatusService,
    CancellationToken ct) =>
{
    http.Response.Headers.CacheControl = "no-store";
    return ToHttpResult(await liveStatusService.DeleteMappingAsync(user.CurrentUser!, mappingId, ct));
});

var admin = v1.MapGroup("/admin");
admin.MapGet("/audit", async (
    string? action,
    string? outcome,
    string? actorId,
    Guid? workspaceId,
    string? search,
    int? limit,
    RequestUserAccessor accessor,
    AdminAuditSecurityService adminService,
    CancellationToken ct) =>
    ToHttpResult(await adminService.QueryAuditAsync(
        accessor.CurrentUser!, action, outcome, actorId, workspaceId, search, limit, accessor.CorrelationId, ct)));
admin.MapGet("/reuse-grants", async (
    RequestUserAccessor accessor,
    AdminAuditSecurityService adminService,
    CancellationToken ct) =>
    ToHttpResult(await adminService.ListReuseGrantsAsync(accessor.CurrentUser!, ct)));
admin.MapPost("/reuse-grants/{grantId:guid}/revoke", async (
    Guid grantId,
    RevokeReuseGrantRequest? request,
    RequestUserAccessor accessor,
    AdminAuditSecurityService adminService,
    CancellationToken ct) =>
    ToHttpResult(await adminService.RevokeReuseGrantAsync(
        accessor.CurrentUser!, grantId, request, accessor.CorrelationId, ct)));
admin.MapGet("/security-posture", async (
    RequestUserAccessor accessor,
    AdminAuditSecurityService adminService,
    CancellationToken ct) =>
    ToHttpResult(await adminService.GetSecurityPostureAsync(accessor.CurrentUser!, ct)));

var sensitiveAccess = v1.MapGroup("/sensitive-access");
sensitiveAccess.MapGet("/status", async (
    RequestUserAccessor accessor,
    AdminAuditSecurityService adminService,
    CancellationToken ct) =>
    ToHttpResult(await adminService.GetRevealStatusAsync(accessor.CurrentUser!, ct)));
sensitiveAccess.MapPost("/reveal", async (
    SensitiveRevealRequest? request,
    RequestUserAccessor accessor,
    AdminAuditSecurityService adminService,
    CancellationToken ct) =>
    ToHttpResult(await adminService.RequestRevealSessionAsync(
        accessor.CurrentUser!, request, accessor.CorrelationId, ct)));
sensitiveAccess.MapPost("/hide", async (
    RequestUserAccessor accessor,
    AdminAuditSecurityService adminService,
    CancellationToken ct) =>
    ToHttpResult(await adminService.HideRevealSessionAsync(
        accessor.CurrentUser!, accessor.CorrelationId, ct)));

v1.MapPost("/exports/architecture", async (
    ArchitectureExportRequest? request,
    RequestUserAccessor accessor,
    AdminAuditSecurityService adminService,
    CancellationToken ct) =>
    ToHttpResult(await adminService.ExportSanitizedArchitectureAsync(
        accessor.CurrentUser!, request, accessor.CorrelationId, ct)));

var rules = v1.MapGroup("/dependency-rules");
rules.MapGet("/", async (
    Guid? objectId,
    RequestUserAccessor accessor,
    SimulationPresentationService simService,
    CancellationToken ct) =>
    ToHttpResult(await simService.ListDependencyRulesAsync(accessor.CurrentUser!, objectId, ct)));
rules.MapPost("/", async (
    CreateDependencyRuleRequest request,
    RequestUserAccessor accessor,
    SimulationPresentationService simService,
    CancellationToken ct) =>
{
    var res = await simService.CreateDependencyRuleAsync(accessor.CurrentUser!, request, accessor.CorrelationId, ct);
    return ToHttpResult(res, res.IsSuccess ? $"/api/v1/dependency-rules/{res.Value!.Id}" : null);
});
rules.MapDelete("/{ruleId:guid}", async (
    Guid ruleId,
    RequestUserAccessor accessor,
    SimulationPresentationService simService,
    CancellationToken ct) =>
    ToHttpResult(await simService.DeleteDependencyRuleAsync(accessor.CurrentUser!, ruleId, accessor.CorrelationId, ct)));

v1.MapPost("/simulations/evaluate", async (
    EvaluateSimulationRequest? request,
    RequestUserAccessor accessor,
    SimulationPresentationService simService,
    CancellationToken ct) =>
    ToHttpResult(await simService.EvaluateSimulationAsync(accessor.CurrentUser!, request, ct)));

var scenarios = v1.MapGroup("/scenarios");
scenarios.MapGet("/", async (
    RequestUserAccessor accessor,
    SimulationPresentationService simService,
    CancellationToken ct) =>
    ToHttpResult(await simService.ListScenariosAsync(accessor.CurrentUser!, ct)));
scenarios.MapPost("/", async (
    CreateSimulationScenarioRequest request,
    RequestUserAccessor accessor,
    SimulationPresentationService simService,
    CancellationToken ct) =>
{
    var res = await simService.CreateScenarioAsync(accessor.CurrentUser!, request, accessor.CorrelationId, ct);
    return ToHttpResult(res, res.IsSuccess ? $"/api/v1/scenarios/{res.Value!.Id}" : null);
});
scenarios.MapDelete("/{scenarioId:guid}", async (
    Guid scenarioId,
    RequestUserAccessor accessor,
    SimulationPresentationService simService,
    CancellationToken ct) =>
    ToHttpResult(await simService.DeleteScenarioAsync(accessor.CurrentUser!, scenarioId, accessor.CorrelationId, ct)));

var presentations = v1.MapGroup("/presentations");
presentations.MapGet("/", async (
    RequestUserAccessor accessor,
    SimulationPresentationService simService,
    CancellationToken ct) =>
    ToHttpResult(await simService.ListPresentationsAsync(accessor.CurrentUser!, ct)));
presentations.MapPost("/", async (
    CreatePresentationRequest request,
    RequestUserAccessor accessor,
    SimulationPresentationService simService,
    CancellationToken ct) =>
{
    var res = await simService.CreatePresentationAsync(accessor.CurrentUser!, request, accessor.CorrelationId, ct);
    return ToHttpResult(res, res.IsSuccess ? $"/api/v1/presentations/{res.Value!.Id}" : null);
});
presentations.MapPost("/{presentationId:guid}/slides", async (
    Guid presentationId,
    AddPresentationSlideRequest request,
    RequestUserAccessor accessor,
    SimulationPresentationService simService,
    CancellationToken ct) =>
    ToHttpResult(await simService.AddPresentationSlideAsync(accessor.CurrentUser!, presentationId, request, accessor.CorrelationId, ct)));
presentations.MapGet("/{presentationId:guid}/playback", async (
    Guid presentationId,
    RequestUserAccessor accessor,
    SimulationPresentationService simService,
    CancellationToken ct) =>
    ToHttpResult(await simService.GetPresentationPlaybackAsync(accessor.CurrentUser!, presentationId, ct)));

v1.MapGet("/setup/status", async (SetupAndLocalAuthService setupSvc, CancellationToken ct) =>
    Results.Ok(await setupSvc.GetSetupStatusAsync(app.Environment.IsDevelopment(), ct)));

v1.MapPost("/setup/complete", async (
    CompleteSetupRequest request,
    RequestUserAccessor accessor,
    SetupAndLocalAuthService setupSvc,
    CancellationToken ct) =>
    ToHttpResult(await setupSvc.CompleteSetupAsync(request, accessor.CorrelationId, ct)));

v1.MapPost("/setup/import-demo", async (
    RequestUserAccessor accessor,
    SetupAndLocalAuthService setupSvc,
    JiraIntegrationOptions jiraOpts,
    LiveStatusOptions liveOpts,
    CancellationToken ct) =>
    ToHttpResult(await setupSvc.ImportDemoDataAsync(
        accessor.CurrentUser!,
        app.Environment.IsDevelopment(),
        jiraOpts,
        liveOpts,
        accessor.CorrelationId,
        ct)));

v1.MapGet("/auth/config", async (
    SecurityPolicySettings posture,
    AuthOptions opts,
    SetupAndLocalAuthService setupSvc,
    CancellationToken ct) =>
{
    var setupStatus = await setupSvc.GetSetupStatusAsync(app.Environment.IsDevelopment(), ct);
    return Results.Ok(new
    {
        authMode = ResolveAuthMode(app.Environment.IsDevelopment(), posture, opts),
        syntheticDevAuthEnabled = app.Environment.IsDevelopment() && opts.EnableSyntheticDevAuth,
        localAccountsEnabled = opts.EnableLocalAccounts,
        oidcConfigured = posture.OidcConfigured,
        oidcAuthority = posture.OidcConfigured ? opts.OidcAuthority : null,
        oidcAudience = posture.OidcConfigured ? opts.OidcAudience : null,
        setupRequired = setupStatus.SetupRequired,
        setupCompleted = setupStatus.SetupCompleted,
        organizationName = setupStatus.OrganizationName,
        defaultLanguage = setupStatus.DefaultLanguage,
        timezone = setupStatus.Timezone,
        demoImportAllowed = setupStatus.DemoImportAllowed,
    });
});

v1.MapPost("/auth/login", async (
    LocalLoginRequest request,
    AuthOptions opts,
    RequestUserAccessor accessor,
    SetupAndLocalAuthService setupSvc,
    UserAndAuthAdminService userAuthSvc,
    CancellationToken ct) =>
{
    if (!opts.EnableLocalAccounts)
    {
        return Results.Json(
            new ApiErrorResponse("LOCAL_AUTH_DISABLED", "Local account authentication is disabled.", accessor.CorrelationId),
            statusCode: StatusCodes.Status403Forbidden);
    }

    return ToHttpResult(await setupSvc.LoginAsync(request, accessor.CorrelationId, userAuthSvc, ct));
});

v1.MapPost("/auth/logout", async (
    HttpContext http,
    RequestUserAccessor accessor,
    SetupAndLocalAuthService setupSvc,
    CancellationToken ct) =>
{
    var authHeader = http.Request.Headers.Authorization.FirstOrDefault();
    var rawToken = !string.IsNullOrWhiteSpace(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
        ? authHeader["Bearer ".Length..].Trim()
        : null;
    await setupSvc.LogoutAsync(rawToken, accessor.CurrentUser, accessor.CorrelationId, ct);
    return Results.Ok(new { loggedOut = true });
});

// Stage 3: Centralized User, Role, Auth Method, and Active Directory / LDAP Administration
var adminAuth = v1.MapGroup("/admin");
adminAuth.MapGet("/roles", (UserAndAuthAdminService svc) => Results.Ok(svc.GetBuiltInRoles()));
adminAuth.MapGet("/users", async (RequestUserAccessor accessor, UserAndAuthAdminService svc, CancellationToken ct) =>
    ToHttpResult(await svc.ListUsersAsync(accessor.CurrentUser!, ct)));
adminAuth.MapPost("/users", async (
    CreateManagedUserRequest request,
    RequestUserAccessor accessor,
    UserAndAuthAdminService svc,
    CancellationToken ct) =>
{
    var res = await svc.CreateLocalUserAsync(accessor.CurrentUser!, request, accessor.CorrelationId, ct);
    return ToHttpResult(res, res.IsSuccess ? $"/api/v1/admin/users/{res.Value!.Id}" : null);
});
adminAuth.MapPatch("/users/{userId:guid}", async (
    Guid userId,
    UpdateManagedUserRequest request,
    RequestUserAccessor accessor,
    UserAndAuthAdminService svc,
    CancellationToken ct) =>
    ToHttpResult(await svc.UpdateUserAsync(accessor.CurrentUser!, userId, request, accessor.CorrelationId, ct)));

adminAuth.MapGet("/auth/settings", async (RequestUserAccessor accessor, UserAndAuthAdminService svc, CancellationToken ct) =>
    ToHttpResult(await svc.GetAuthMethodSettingsAsync(accessor.CurrentUser!, ct)));
adminAuth.MapPut("/auth/settings", async (
    UpdateAuthMethodSettingsRequest request,
    RequestUserAccessor accessor,
    UserAndAuthAdminService svc,
    CancellationToken ct) =>
    ToHttpResult(await svc.UpdateAuthMethodSettingsAsync(accessor.CurrentUser!, request, accessor.CorrelationId, ct)));

adminAuth.MapGet("/auth/ldap", async (RequestUserAccessor accessor, UserAndAuthAdminService svc, CancellationToken ct) =>
    ToHttpResult(await svc.GetLdapConfigAsync(accessor.CurrentUser!, ct)));
adminAuth.MapPut("/auth/ldap", async (
    UpdateLdapConfigRequest request,
    RequestUserAccessor accessor,
    UserAndAuthAdminService svc,
    CancellationToken ct) =>
    ToHttpResult(await svc.UpdateLdapConfigAsync(accessor.CurrentUser!, request, accessor.CorrelationId, ct)));
adminAuth.MapPost("/auth/ldap/test-connection", async (
    RequestUserAccessor accessor,
    UserAndAuthAdminService svc,
    CancellationToken ct) =>
    ToHttpResult(await svc.TestConnectionAsync(accessor.CurrentUser!, accessor.CorrelationId, ct)));
adminAuth.MapPost("/auth/ldap/test-auth", async (
    LdapTestAuthRequest request,
    RequestUserAccessor accessor,
    UserAndAuthAdminService svc,
    CancellationToken ct) =>
    ToHttpResult(await svc.TestAuthenticationAsync(accessor.CurrentUser!, request, accessor.CorrelationId, ct)));
adminAuth.MapGet("/auth/ldap/preview-users", async (
    int? limit,
    RequestUserAccessor accessor,
    UserAndAuthAdminService svc,
    CancellationToken ct) =>
    ToHttpResult(await svc.PreviewUsersAsync(accessor.CurrentUser!, limit ?? 25, ct)));
adminAuth.MapGet("/auth/ldap/preview-groups", async (
    int? limit,
    RequestUserAccessor accessor,
    UserAndAuthAdminService svc,
    CancellationToken ct) =>
    ToHttpResult(await svc.PreviewGroupsAsync(accessor.CurrentUser!, limit ?? 50, ct)));
adminAuth.MapPost("/auth/ldap/sync", async (
    RequestUserAccessor accessor,
    UserAndAuthAdminService svc,
    CancellationToken ct) =>
    ToHttpResult(await svc.SyncUsersAsync(
        accessor.CurrentUser!.UserId, "Manual", accessor.CorrelationId, requireAdminCheck: true, accessor.CurrentUser, ct)));
adminAuth.MapGet("/auth/ldap/sync-history", async (
    int? limit,
    RequestUserAccessor accessor,
    UserAndAuthAdminService svc,
    CancellationToken ct) =>
    ToHttpResult(await svc.ListSyncRunsAsync(accessor.CurrentUser!, limit ?? 25, ct)));
adminAuth.MapGet("/auth/ldap/role-mappings", async (
    RequestUserAccessor accessor,
    UserAndAuthAdminService svc,
    CancellationToken ct) =>
    ToHttpResult(await svc.ListGroupRoleMappingsAsync(accessor.CurrentUser!, ct)));
adminAuth.MapPost("/auth/ldap/role-mappings", async (
    UpsertLdapGroupRoleMappingRequest request,
    RequestUserAccessor accessor,
    UserAndAuthAdminService svc,
    CancellationToken ct) =>
    ToHttpResult(await svc.UpsertGroupRoleMappingAsync(accessor.CurrentUser!, request, accessor.CorrelationId, ct)));
adminAuth.MapDelete("/auth/ldap/role-mappings/{mappingId:guid}", async (
    Guid mappingId,
    RequestUserAccessor accessor,
    UserAndAuthAdminService svc,
    CancellationToken ct) =>
    ToHttpResult(await svc.DeleteGroupRoleMappingAsync(accessor.CurrentUser!, mappingId, accessor.CorrelationId, ct)));

if (app.Environment.IsDevelopment() && authOptions.EnableSyntheticDevAuth)
{
    v1.MapGet("/dev/identities", () => Results.Ok(SyntheticIdentities.ListSummaries()));
}

v1.MapGet("/me", (RequestUserAccessor accessor) =>
{
    var u = accessor.CurrentUser!;
    return Results.Ok(new DevIdentitySummaryDto(
        u.UserId,
        u.DisplayName,
        u.Title,
        u.CanRevealSensitive,
        u.WorkspaceGrants,
        u.CanQueryAudit,
        u.IsAnyWorkspaceAdmin,
        u.CanExportSensitive,
        u.HasStepUpMfa,
        u.AuthScheme));
});

v1.MapGet("/workspaces", async (RequestUserAccessor accessor, CatalogService svc, CancellationToken ct) =>
    Results.Ok(await svc.GetWorkspacesAsync(accessor.CurrentUser!, ct)));

v1.MapGet("/object-types", async (CatalogService svc, CancellationToken ct) =>
    Results.Ok(await svc.GetObjectTypesAsync(ct)));

v1.MapPost("/object-types", async (
    CreateObjectTypeRequest request, RequestUserAccessor accessor, CatalogService svc, CancellationToken ct) =>
    ToHttpResult(await svc.CreateObjectTypeAsync(accessor.CurrentUser!, request, ct)));

v1.MapGet("/relationship-types", async (CatalogService svc, CancellationToken ct) =>
    Results.Ok(await svc.GetRelationshipTypesAsync(ct)));

v1.MapGet("/objects", async (
    string? search,
    Guid? workspaceId,
    string? type,
    bool? revealSensitive,
    RequestUserAccessor accessor,
    CatalogService svc,
    CancellationToken ct) =>
{
    var res = await svc.ListObjectsAsync(accessor.CurrentUser!, search, workspaceId, type, revealSensitive ?? false, ct);
    return ToHttpResult(res);
});

v1.MapGet("/objects/{id:guid}", async (
    Guid id,
    bool? revealSensitive,
    RequestUserAccessor accessor,
    CatalogService svc,
    CancellationToken ct) =>
{
    var res = await svc.GetObjectDetailAsync(accessor.CurrentUser!, id, revealSensitive ?? false, ct);
    return ToHttpResult(res);
});

v1.MapPost("/objects", async (
    CreateObjectRequest request,
    RequestUserAccessor accessor,
    CatalogService svc,
    CancellationToken ct) =>
{
    var res = await svc.CreateObjectAsync(accessor.CurrentUser!, request, ct);
    return ToHttpResult(res, res.IsSuccess ? $"/api/v1/objects/{res.Value!.Object.Id}" : null);
});

v1.MapPost("/objects/{id:guid}/clone", async (
    Guid id, CloneObjectRequest request, RequestUserAccessor accessor, CatalogService svc, CancellationToken ct) =>
{
    var res = await svc.CloneObjectAsync(accessor.CurrentUser!, id, request, ct);
    return ToHttpResult(res, res.IsSuccess ? $"/api/v1/objects/{res.Value!.Object.Id}" : null);
});

v1.MapPatch("/objects/{id:guid}", async (
    Guid id,
    UpdateObjectRequest request,
    RequestUserAccessor accessor,
    CatalogService svc,
    CancellationToken ct) =>
{
    var res = await svc.UpdateObjectAsync(accessor.CurrentUser!, id, request, ct);
    return ToHttpResult(res);
});

v1.MapPost("/objects/{id:guid}/retire", async (
    Guid id, RetireObjectRequest request, RequestUserAccessor accessor, CatalogService svc, CancellationToken ct) =>
    ToHttpResult(await svc.RetireObjectAsync(accessor.CurrentUser!, id, request, ct)));

v1.MapPost("/objects/{id:guid}/move", async (
    Guid id,
    MoveObjectRequest request,
    RequestUserAccessor accessor,
    CatalogService svc,
    CancellationToken ct) =>
{
    var res = await svc.MoveObjectAsync(accessor.CurrentUser!, id, request, ct);
    return ToHttpResult(res);
});

v1.MapPost("/objects/{id:guid}/reuse-grants", async (
    Guid id,
    CreateReuseGrantRequest request,
    RequestUserAccessor accessor,
    CatalogService svc,
    CancellationToken ct) =>
{
    var res = await svc.CreateReuseGrantAsync(accessor.CurrentUser!, id, request, ct);
    return ToHttpResult(res);
});

v1.MapGet("/relationships", async (
    Guid? workspaceId,
    Guid? objectId,
    bool? revealSensitive,
    RequestUserAccessor accessor,
    CatalogService svc,
    CancellationToken ct) =>
{
    var res = await svc.ListRelationshipsAsync(accessor.CurrentUser!, workspaceId, objectId, revealSensitive ?? false, ct);
    return ToHttpResult(res);
});

v1.MapPost("/relationships", async (
    CreateRelationshipRequest request,
    RequestUserAccessor accessor,
    CatalogService svc,
    CancellationToken ct) =>
{
    var res = await svc.CreateRelationshipAsync(accessor.CurrentUser!, request, ct);
    return ToHttpResult(res, res.IsSuccess ? $"/api/v1/relationships/{res.Value!.Id}" : null);
});

app.Run();

static string ResolveAuthMode(bool isDevelopment, SecurityPolicySettings posture, AuthOptions opts)
{
    if (isDevelopment && opts.EnableSyntheticDevAuth)
    {
        return "SyntheticDevAuth";
    }

    if (posture.OidcConfigured && opts.EnableLocalAccounts)
    {
        return "OIDC+LocalAuth";
    }

    if (posture.OidcConfigured)
    {
        return "OIDC";
    }

    return opts.EnableLocalAccounts ? "LocalAuth" : "SyntheticDevAuth";
}

static IResult BuilderRead<T>(T? result) where T : class => result is null
    ? Results.NotFound(new ApiErrorResponse("DIAGRAM_NOT_FOUND", "Diagram is unavailable."))
    : Results.Ok(result);

static IResult ToHttpResult<T>(ServiceResult<T> result, string? createdLocation = null)
{
    if (!result.IsSuccess)
    {
        return Results.Json(result.Error, statusCode: result.StatusCode);
    }

    return result.StatusCode == 201 && createdLocation is not null
        ? Results.Created(createdLocation, result.Value)
        : Results.Json(result.Value, statusCode: result.StatusCode);
}

public partial class Program;
