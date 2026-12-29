using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using InfrastructureExplorer.Api;
using InfrastructureExplorer.Domain;
using InfrastructureExplorer.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Xunit;

namespace InfrastructureExplorer.Tests;

[Collection("Database")]
public sealed class M8SecurityAuditPilotTests(ExplorerApiFactory factory)
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    private async Task ResetAndSeedM8Async()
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
    public async Task M8_OidcJwtAuth_ValidatesRealRsaTokens_RejectsTamperedExpiredWrongAudAlgNone_AndEnforcesProductionGuard()
    {
        await ResetAndSeedM8Async();

        // 1. Startup guard verification (OQ-04)
        var prodEnv = new FakeHostEnvironment { EnvironmentName = Environments.Production };
        Assert.Throws<InvalidOperationException>(() => DevAuthStartupGuard.ValidateOrThrow(
            prodEnv, new AuthOptions { EnableSyntheticDevAuth = true, OidcAuthority = "https://idp.example", OidcAudience = "aud" }));
        Assert.Throws<InvalidOperationException>(() => DevAuthStartupGuard.ValidateOrThrow(
            prodEnv, new AuthOptions { EnableSyntheticDevAuth = false, OidcAuthority = "", OidcAudience = "aud" }));
        Assert.Throws<InvalidOperationException>(() => DevAuthStartupGuard.ValidateOrThrow(
            prodEnv, new AuthOptions { EnableSyntheticDevAuth = false, OidcAuthority = "https://idp.example", OidcAudience = "" }));
        Assert.Throws<InvalidOperationException>(() => DevAuthStartupGuard.ValidateOrThrow(
            prodEnv, new AuthOptions { EnableSyntheticDevAuth = false, OidcAuthority = "http://idp.example", OidcAudience = "aud", OidcRequireHttpsMetadata = true }));
        DevAuthStartupGuard.ValidateOrThrow(
            prodEnv, new AuthOptions { EnableSyntheticDevAuth = false, OidcAuthority = "https://idp.bambuchabank.example/realms/infra", OidcAudience = "infrastructure-explorer", OidcRequireHttpsMetadata = true });

        // 2. Ephemeral RSA-2048 keypair + JWKS for live RS256 Bearer validation
        using var rsa = RSA.Create(2048);
        var pub = rsa.ExportParameters(false);
        var jwksJson = JsonSerializer.Serialize(new
        {
            keys = new[]
            {
                new
                {
                    kty = "RSA",
                    kid = "m8-synth-key-1",
                    use = "sig",
                    alg = "RS256",
                    n = Base64UrlEncode(pub.Modulus!),
                    e = Base64UrlEncode(pub.Exponent!),
                }
            }
        });

        const string authority = "https://idp.bambuchabank.example/realms/infra";
        const string audience = "infrastructure-explorer";

        using var oidcFactory = factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:EnableSyntheticDevAuth"] = "false",
                ["Auth:OidcAuthority"] = authority,
                ["Auth:OidcAudience"] = audience,
                ["Auth:OidcRequireHttpsMetadata"] = "true",
                ["Auth:OidcStaticJwksJson"] = jwksJson,
                ["Auth:OidcRoleMappings:0:GroupOrRole"] = "infra-core-editors",
                ["Auth:OidcRoleMappings:0:WorkspaceKey"] = "WS-BAMBUCHA-CORE",
                ["Auth:OidcRoleMappings:0:Role"] = "Editor",
                ["Auth:OidcRoleMappings:0:Clearance"] = "Restricted",
                ["Auth:OidcRoleMappings:0:CanRevealSensitive"] = "true",
                ["Auth:OidcRoleMappings:1:GroupOrRole"] = "infra-auditors",
                ["Auth:OidcRoleMappings:1:WorkspaceKey"] = "WS-BAMBUCHA-CORE",
                ["Auth:OidcRoleMappings:1:Role"] = "Viewer",
                ["Auth:OidcRoleMappings:1:Clearance"] = "Internal",
                ["Auth:OidcRoleMappings:1:CanReadAudit"] = "true",
            });
        }));

        using var client = oidcFactory.CreateClient();
        var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // X-Dev-User must be rejected when EnableSyntheticDevAuth is false
        using var devAttempt = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me");
        devAttempt.Headers.Add("X-Dev-User", "admin-sec");
        var devResp = await client.SendAsync(devAttempt);
        Assert.Equal(HttpStatusCode.Unauthorized, devResp.StatusCode);

        // Valid RS256 OIDC Bearer token succeeds and maps groups + step-up MFA claims
        var validToken = SignRs256Jwt(rsa, "m8-synth-key-1", new Dictionary<string, object>
        {
            ["iss"] = authority,
            ["aud"] = audience,
            ["sub"] = "oidc-ani-sargsyan",
            ["name"] = "Ani Sargsyan (OIDC Synthetic)",
            ["groups"] = new[] { "infra-core-editors", "infra-auditors" },
            ["amr"] = new[] { "pwd", "mfa" },
            ["nbf"] = nowUnix - 30,
            ["exp"] = nowUnix + 600,
        });

        using var validReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me");
        validReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", validToken);
        var validResp = await client.SendAsync(validReq);
        Assert.Equal(HttpStatusCode.OK, validResp.StatusCode);
        var me = await validResp.Content.ReadFromJsonAsync<DevIdentitySummaryDto>(JsonOpts);
        Assert.NotNull(me);
        Assert.Equal("oidc-ani-sargsyan", me.UserId);
        Assert.Equal("OIDC", me.AuthScheme);
        Assert.True(me.CanRevealSensitive);
        Assert.True(me.CanReadAudit);
        Assert.True(me.HasStepUpMfa);
        Assert.Contains(me.WorkspaceGrants, g => g.WorkspaceKey == "WS-BAMBUCHA-CORE" && g.Role == WorkspaceRole.Editor);

        // Expired token rejected
        var expiredToken = SignRs256Jwt(rsa, "m8-synth-key-1", new Dictionary<string, object>
        {
            ["iss"] = authority,
            ["aud"] = audience,
            ["sub"] = "oidc-expired",
            ["exp"] = nowUnix - 300,
        });
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendBearerAsync(client, expiredToken)).StatusCode);

        // Wrong audience rejected
        var wrongAudToken = SignRs256Jwt(rsa, "m8-synth-key-1", new Dictionary<string, object>
        {
            ["iss"] = authority,
            ["aud"] = "wrong-client-app",
            ["sub"] = "oidc-wrong-aud",
            ["exp"] = nowUnix + 600,
        });
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendBearerAsync(client, wrongAudToken)).StatusCode);

        // Tampered signature rejected
        var parts = validToken.Split('.');
        var tamperedPayload = Base64UrlEncode(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            iss = authority,
            aud = audience,
            sub = "tampered-admin",
            exp = nowUnix + 600,
        })));
        var tamperedToken = $"{parts[0]}.{tamperedPayload}.{parts[2]}";
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendBearerAsync(client, tamperedToken)).StatusCode);

        // alg:none downgrade attack rejected
        var algNoneHeader = Base64UrlEncode(Encoding.UTF8.GetBytes("""{"alg":"none","typ":"JWT"}"""));
        var algNoneToken = $"{algNoneHeader}.{parts[1]}.";
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendBearerAsync(client, algNoneToken)).StatusCode);
    }

    [Fact]
    public async Task M8_ImmutableAuditTrigger_SecurityHeaders_InputSanitizer_And_AuditAccessScoping()
    {
        await ResetAndSeedM8Async();

        using var admin = factory.CreateClientAs("admin-sec");
        using var auditor = factory.CreateClientAs("auditor-sec");
        using var viewer = factory.CreateClientAs("viewer-core");
        using var editorCore = factory.CreateClientAs("editor-core");

        // 1. /health/ready + HTTP security headers & correlation ID (NFR-11)
        var readyResp = await admin.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, readyResp.StatusCode);
        Assert.True(readyResp.Headers.Contains("X-Correlation-Id"));
        Assert.Equal("nosniff", readyResp.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", readyResp.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", readyResp.Headers.GetValues("Referrer-Policy").Single());

        var postureResp = await admin.GetAsync("/api/v1/admin/security-posture");
        Assert.Equal(HttpStatusCode.OK, postureResp.StatusCode);
        Assert.Contains("no-store", postureResp.Headers.CacheControl?.ToString() ?? string.Empty);
        var posture = await postureResp.Content.ReadFromJsonAsync<SecurityPostureDto>(JsonOpts);
        Assert.NotNull(posture);
        Assert.True(posture.AuditImmutabilityTriggerActive);
        Assert.True(posture.SecurityHeadersActive);
        Assert.False(posture.AllowSensitiveExport);

        // 2. Audit access scoping: viewer denied (403) and logged; auditor & admin allowed
        var viewerAuditResp = await viewer.GetAsync("/api/v1/admin/audit");
        Assert.Equal(HttpStatusCode.Forbidden, viewerAuditResp.StatusCode);

        var auditorResp = await auditor.GetAsync("/api/v1/admin/audit?action=QUERY_AUDIT_LOG&outcome=Denied");
        Assert.Equal(HttpStatusCode.OK, auditorResp.StatusCode);
        var auditPage = await auditorResp.Content.ReadFromJsonAsync<AuditLogPageDto>(JsonOpts);
        Assert.NotNull(auditPage);
        Assert.Contains(auditPage.Items, e => e.ActorId == "viewer-core" && e.Action == "QUERY_AUDIT_LOG" && e.Outcome == "Denied");

        // 3. Database-level audit_events immutability trigger rejects UPDATE and DELETE (AC-036)
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            var sampleAudit = await db.AuditEvents.AsNoTracking().FirstAsync();

            var updateEx = await Assert.ThrowsAsync<PostgresException>(() =>
                db.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE audit_events SET \"Outcome\" = 'Tampered' WHERE \"Id\" = {sampleAudit.Id}"));
            Assert.Equal("23514", updateEx.SqlState);
            Assert.Contains("AUDIT_IMMUTABLE", updateEx.MessageText);

            var deleteEx = await Assert.ThrowsAsync<PostgresException>(() =>
                db.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM audit_events WHERE \"Id\" = {sampleAudit.Id}"));
            Assert.Equal("23514", deleteEx.SqlState);
            Assert.Contains("AUDIT_IMMUTABLE", deleteEx.MessageText);
        }

        // 4. Server-side XSS / SVG / unsafe URI rejection (AC-029)
        var xssObjResp = await editorCore.PostAsJsonAsync("/api/v1/objects", new CreateObjectRequest(
            ObjectKey: "APP-XSS-TEST",
            Title: "<script>alert('xss')</script>",
            Description: "Attempted script injection",
            ObjectTypeKey: "Application",
            WorkspaceId: SyntheticSeedData.WsCoreId,
            ParentObjectId: null,
            OwnerTeam: "Security Test",
            Environment: "Synthetic",
            Classification: DataClassification.Internal,
            SensitiveEndpoint: null,
            SensitiveNotes: null,
            AttributesJson: null));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, xssObjResp.StatusCode);
        var xssErr = await xssObjResp.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOpts);
        Assert.Equal("UNSAFE_INPUT_REJECTED", xssErr?.Code);

        var svgDiagResp = await editorCore.PostAsJsonAsync("/api/v1/diagrams", new CreateBuilderDiagram(
            SyntheticSeedData.WsCoreId,
            "<svg onload=alert(1)>Malicious Diagram</svg>",
            false));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, svgDiagResp.StatusCode);

        var jsUriApiResp = await editorCore.PostAsJsonAsync("/api/v1/apis", new CreateApiContractRequest(
            ApiKey: "API-UNSAFE-URI",
            Name: "Unsafe URI Contract",
            Protocol: "HTTPS",
            ContractVersion: "v1",
            EndpointPattern: "javascript:alert(1)",
            AuthScheme: "OAuth2",
            Description: "Unsafe URI test",
            OwnerTeam: "Security Test",
            Classification: DataClassification.Internal,
            ProviderObjectId: SyntheticSeedData.ObjSvcAuthTokenId));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, jsUriApiResp.StatusCode);
    }

    [Fact]
    public async Task M8_SensitiveRevealSessions_StepUpMfa_SanitizedExport_And_ReuseGrantRevocation()
    {
        await ResetAndSeedM8Async();

        using var admin = factory.CreateClientAs("admin-sec");
        using var editorCore = factory.CreateClientAs("editor-core");
        using var viewer = factory.CreateClientAs("viewer-core");
        using var auditor = factory.CreateClientAs("auditor-sec");
        using var editorPayments = factory.CreateClientAs("editor-payments");

        // 1. Viewer cannot activate sensitive reveal session (AC-022)
        var viewerReveal = await viewer.PostAsJsonAsync("/api/v1/sensitive-access/reveal", new SensitiveRevealRequest("Unauthorized attempt"));
        Assert.Equal(HttpStatusCode.Forbidden, viewerReveal.StatusCode);

        // 2. Authorized editor activates reveal session -> active -> hides -> revoked (AC-023)
        var revealResp = await editorCore.PostAsJsonAsync("/api/v1/sensitive-access/reveal", new SensitiveRevealRequest("Architecture review"));
        Assert.Equal(HttpStatusCode.OK, revealResp.StatusCode);
        var revealed = await revealResp.Content.ReadFromJsonAsync<SensitiveRevealStatusDto>(JsonOpts);
        Assert.NotNull(revealed);
        Assert.True(revealed.IsActive);
        Assert.NotNull(revealed.SessionId);
        Assert.True(revealed.RemainingSeconds > 0);
        Assert.False(revealed.AllowSensitiveExport);

        // 3. Sanitized JSON Export (AC-027): even while reveal is active, includeSensitive=true is denied (403)
        var sensitiveExportResp = await editorCore.PostAsJsonAsync(
            "/api/v1/exports/architecture",
            new ArchitectureExportRequest(WorkspaceId: SyntheticSeedData.WsCoreId, IncludeSensitive: true));
        Assert.Equal(HttpStatusCode.Forbidden, sensitiveExportResp.StatusCode);

        // Default sanitized export succeeds with zero sensitive values and only authorized objects
        var safeExportResp = await viewer.PostAsJsonAsync(
            "/api/v1/exports/architecture",
            new ArchitectureExportRequest(WorkspaceId: null, IncludeSensitive: false));
        Assert.Equal(HttpStatusCode.OK, safeExportResp.StatusCode);
        var rawExportJson = await safeExportResp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("sensitiveEndpoint", rawExportJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("sensitiveNotes", rawExportJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("sensitiveDetails", rawExportJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DB-LEDGER-CORE", rawExportJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("APP-PAYMENT-SWITCH", rawExportJson, StringComparison.OrdinalIgnoreCase);

        var safeExport = JsonSerializer.Deserialize<SanitizedArchitectureExportDto>(rawExportJson, JsonOpts);
        Assert.NotNull(safeExport);
        Assert.True(safeExport.Sanitized);
        Assert.True(safeExport.SensitiveFieldsOmitted);
        Assert.NotEmpty(safeExport.Objects);
        Assert.NotEmpty(safeExport.PublishedDiagrams);

        // Hide reveal session revokes immediately
        var hideResp = await editorCore.PostAsync("/api/v1/sensitive-access/hide", null);
        Assert.Equal(HttpStatusCode.OK, hideResp.StatusCode);
        var hidden = await hideResp.Content.ReadFromJsonAsync<SensitiveRevealStatusDto>(JsonOpts);
        Assert.NotNull(hidden);
        Assert.False(hidden.IsActive);

        // 4. Step-up MFA requirement blocks users without HasStepUpMfa when enabled
        using var stepUpFactory = factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:RequireStepUpForReveal"] = "true",
            });
        }));
        using var stepUpEditor = stepUpFactory.CreateClient();
        stepUpEditor.DefaultRequestHeaders.Add("X-Dev-User", "editor-core");
        var stepUpOk = await stepUpEditor.PostAsJsonAsync("/api/v1/sensitive-access/reveal", new SensitiveRevealRequest("MFA verified"));
        Assert.Equal(HttpStatusCode.OK, stepUpOk.StatusCode);

        // 5. Admin Reuse Grant Revocation (AC-026): create temporary object + grant -> verify payments sees it -> revoke -> payments denied
        var tempObjResp = await admin.PostAsJsonAsync("/api/v1/objects", new CreateObjectRequest(
            ObjectKey: "SVC-M8-REVOKE-TEST",
            Title: "M8 Revocation Test Service",
            Description: "Synthetic temporary service for M8 grant revocation verification",
            ObjectTypeKey: "Service",
            WorkspaceId: SyntheticSeedData.WsCoreId,
            ParentObjectId: null,
            OwnerTeam: "Security Governance",
            Environment: "Synthetic",
            Classification: DataClassification.Internal,
            SensitiveEndpoint: null,
            SensitiveNotes: null,
            AttributesJson: null));
        Assert.Equal(HttpStatusCode.Created, tempObjResp.StatusCode);
        var tempObj = await tempObjResp.Content.ReadFromJsonAsync<CatalogObjectDetailDto>(JsonOpts);
        Assert.NotNull(tempObj);

        var createGrantResp = await admin.PostAsJsonAsync(
            $"/api/v1/objects/{tempObj.Object.Id}/reuse-grants",
            new CreateReuseGrantRequest(SyntheticSeedData.WsPaymentsId, "Temporary M8 grant", null));
        Assert.Equal(HttpStatusCode.Created, createGrantResp.StatusCode);
        var createdGrant = await createGrantResp.Content.ReadFromJsonAsync<ReuseGrantDto>(JsonOpts);
        Assert.NotNull(createdGrant);

        // Payments editor can read while active
        Assert.Equal(HttpStatusCode.OK, (await editorPayments.GetAsync($"/api/v1/objects/{tempObj.Object.Id}")).StatusCode);

        // Auditor can list grants but cannot revoke (403)
        var auditorGrantsResp = await auditor.GetAsync("/api/v1/admin/reuse-grants");
        Assert.Equal(HttpStatusCode.OK, auditorGrantsResp.StatusCode);
        var auditorRevokeResp = await auditor.PostAsJsonAsync(
            $"/api/v1/admin/reuse-grants/{createdGrant.Id}/revoke",
            new RevokeReuseGrantRequest("Auditor should be denied"));
        Assert.Equal(HttpStatusCode.Forbidden, auditorRevokeResp.StatusCode);

        // Admin revokes grant -> Payments immediately loses access (404 non-disclosing)
        var adminRevokeResp = await admin.PostAsJsonAsync(
            $"/api/v1/admin/reuse-grants/{createdGrant.Id}/revoke",
            new RevokeReuseGrantRequest("Completed M8 revocation test"));
        Assert.Equal(HttpStatusCode.OK, adminRevokeResp.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await editorPayments.GetAsync($"/api/v1/objects/{tempObj.Object.Id}")).StatusCode);
    }

    private static async Task<HttpResponseMessage> SendBearerAsync(HttpClient client, string token)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(req);
    }

    private static string SignRs256Jwt(RSA rsa, string kid, Dictionary<string, object> claims)
    {
        var headerJson = JsonSerializer.Serialize(new { alg = "RS256", typ = "JWT", kid });
        var payloadJson = JsonSerializer.Serialize(claims);
        var headerB64 = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        var payloadB64 = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        var signingInput = Encoding.ASCII.GetBytes($"{headerB64}.{payloadB64}");
        var sig = rsa.SignData(signingInput, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{headerB64}.{payloadB64}.{Base64UrlEncode(sig)}";
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "InfrastructureExplorer.Api";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
