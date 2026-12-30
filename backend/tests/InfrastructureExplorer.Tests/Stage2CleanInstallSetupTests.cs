using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using InfrastructureExplorer.Api;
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
public sealed class Stage2CleanInstallSetupTests(ExplorerApiFactory factory)
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    private async Task ResetToCompletelyEmptyDatabaseAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
        await db.Database.EnsureDeletedAsync();
    }

    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "InfrastructureExplorer.Api";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public void Stage2_ProductionGuard_AllowsLocalAccountsWithoutOidc_WhileStillForbiddingDevAuth()
    {
        var prodEnv = new FakeHostEnvironment { EnvironmentName = Environments.Production };

        // Standalone LocalAuth in Production is valid (no OIDC required for clean install).
        DevAuthStartupGuard.ValidateOrThrow(
            prodEnv,
            new AuthOptions { EnableSyntheticDevAuth = false, EnableLocalAccounts = true, OidcAuthority = "", OidcAudience = "" });

        // DevAuth outside Development remains strictly forbidden even when LocalAccounts is enabled.
        Assert.Throws<InvalidOperationException>(() => DevAuthStartupGuard.ValidateOrThrow(
            prodEnv,
            new AuthOptions { EnableSyntheticDevAuth = true, EnableLocalAccounts = true }));

        // Neither OIDC nor LocalAccounts outside Development is rejected.
        Assert.Throws<InvalidOperationException>(() => DevAuthStartupGuard.ValidateOrThrow(
            prodEnv,
            new AuthOptions { EnableSyntheticDevAuth = false, EnableLocalAccounts = false }));
    }

    [Fact]
    public async Task Stage2_CleanInstallBootstrap_ProtectedSetup_Concurrency_LoginLogout_AndOptionalDemoImport()
    {
        await ResetToCompletelyEmptyDatabaseAsync();

        const string installToken = "ie_setup_stage2_test_token_9876543210";

        await using var prodFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Production);
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Auth:EnableSyntheticDevAuth"] = "false",
                    ["Auth:EnableLocalAccounts"] = "true",
                    ["Auth:OidcAuthority"] = "",
                    ["Auth:OidcAudience"] = "",
                    ["Setup:AutoMigrateOnStartup"] = "true",
                    ["Setup:InstallToken"] = installToken,
                    ["Setup:AllowDemoImport"] = "true",
                });
            });
        });

        using var client = prodFactory.CreateClient();

        // 1. Clean empty DB must have mandatory types only, ZERO synthetic objects/workspaces, and setupRequired=true.
        var statusRes = await client.GetAsync("/api/v1/setup/status");
        Assert.Equal(HttpStatusCode.OK, statusRes.StatusCode);
        var status = await statusRes.Content.ReadFromJsonAsync<SetupStatusDto>(JsonOpts);
        Assert.NotNull(status);
        Assert.True(status!.SetupRequired);
        Assert.False(status.SetupCompleted);
        Assert.False(status.HasExistingCatalogData);

        // Dev identities endpoint must NOT exist in Production.
        var devIdRes = await client.GetAsync("/api/v1/dev/identities");
        Assert.Equal(HttpStatusCode.Unauthorized, devIdRes.StatusCode);

        // Verify DB has mandatory object_types & relationship_types, zero workspaces/objects, and token is hashed (never plaintext).
        using (var scope = prodFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            Assert.True(await db.ObjectTypes.CountAsync() >= 8);
            Assert.True(await db.RelationshipTypes.CountAsync() >= 10);
            Assert.Equal(0, await db.Workspaces.CountAsync());
            Assert.Equal(0, await db.CatalogObjects.CountAsync());

            var conn = (NpgsqlConnection)db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("SELECT install_token_hash FROM system_settings WHERE id = 1", conn);
            var storedHash = (string?)await cmd.ExecuteScalarAsync();
            Assert.False(string.IsNullOrWhiteSpace(storedHash));
            Assert.NotEqual(installToken, storedHash);
            Assert.Equal(PasswordSecurity.ComputeSha256Hex(installToken), storedHash);
        }

        // 2. Invalid install token is rejected (403).
        var badTokenRes = await client.PostAsJsonAsync("/api/v1/setup/complete", new CompleteSetupRequest(
            InstallToken: "wrong-token",
            OrganizationName: "Bambuchabank Clean Prod",
            DefaultLanguage: "en",
            Timezone: "Asia/Yerevan",
            DefaultWorkspaceKey: "CORE",
            DefaultWorkspaceName: "Core Infrastructure",
            AdminUsername: "sysadmin",
            AdminDisplayName: "First System Admin",
            AdminEmail: "sysadmin@bambuchabank.example",
            AdminPassword: "Strong!Password2026"));
        Assert.Equal(HttpStatusCode.Forbidden, badTokenRes.StatusCode);

        // 3. Weak password is rejected (422).
        var weakPwdRes = await client.PostAsJsonAsync("/api/v1/setup/complete", new CompleteSetupRequest(
            InstallToken: installToken,
            OrganizationName: "Bambuchabank Clean Prod",
            DefaultLanguage: "en",
            Timezone: "Asia/Yerevan",
            DefaultWorkspaceKey: "CORE",
            DefaultWorkspaceName: "Core Infrastructure",
            AdminUsername: "sysadmin",
            AdminDisplayName: "First System Admin",
            AdminEmail: "sysadmin@bambuchabank.example",
            AdminPassword: "weak"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, weakPwdRes.StatusCode);

        // 4. Concurrent setup attempts: exactly ONE succeeds (201) and the second gets 409 SETUP_ALREADY_COMPLETED.
        var validPayload = new CompleteSetupRequest(
            InstallToken: installToken,
            OrganizationName: "Bambuchabank Clean Prod",
            DefaultLanguage: "hy",
            Timezone: "Asia/Yerevan",
            DefaultWorkspaceKey: "CORE",
            DefaultWorkspaceName: "Core Infrastructure",
            AdminUsername: "sysadmin",
            AdminDisplayName: "First System Admin",
            AdminEmail: "sysadmin@bambuchabank.example",
            AdminPassword: "Strong!Password2026");

        var raceResults = await Task.WhenAll(
            client.PostAsJsonAsync("/api/v1/setup/complete", validPayload),
            client.PostAsJsonAsync("/api/v1/setup/complete", validPayload));

        var createdRes = raceResults.Single(r => r.StatusCode == HttpStatusCode.Created);
        var conflictRes = raceResults.Single(r => r.StatusCode == HttpStatusCode.Conflict);
        var conflictBody = await conflictRes.Content.ReadAsStringAsync();
        Assert.Contains("SETUP_ALREADY_COMPLETED", conflictBody, StringComparison.Ordinal);

        var setupSession = await createdRes.Content.ReadFromJsonAsync<LocalAuthSessionDto>(JsonOpts);
        Assert.NotNull(setupSession);
        Assert.StartsWith(SetupAndLocalAuthService.SessionTokenPrefix, setupSession!.AccessToken, StringComparison.Ordinal);
        Assert.Equal("SystemAdministrator", setupSession.SystemRole);

        // 5. Setup cannot be reused and install_token_hash is cleared to NULL.
        var postStatus = await client.GetFromJsonAsync<SetupStatusDto>("/api/v1/setup/status", JsonOpts);
        Assert.NotNull(postStatus);
        Assert.False(postStatus!.SetupRequired);
        Assert.True(postStatus.SetupCompleted);
        Assert.Equal("Bambuchabank Clean Prod", postStatus.OrganizationName);
        Assert.Equal("hy", postStatus.DefaultLanguage);

        using (var scope = prodFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            var conn = (NpgsqlConnection)db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("SELECT install_token_hash FROM system_settings WHERE id = 1", conn);
            var clearedHash = await cmd.ExecuteScalarAsync();
            Assert.True(clearedHash is null || clearedHash == DBNull.Value);
        }

        // 6. Authenticated /api/v1/me works with LocalAuth Bearer session token, and catalog still has 0 synthetic objects.
        using (var meReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me"))
        {
            meReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", setupSession.AccessToken);
            var meRes = await client.SendAsync(meReq);
            Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
            var meJson = await meRes.Content.ReadAsStringAsync();
            Assert.Contains("LocalAuth", meJson, StringComparison.Ordinal);
            Assert.Contains("First System Admin", meJson, StringComparison.Ordinal);
        }

        using (var objReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/objects"))
        {
            objReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", setupSession.AccessToken);
            var objRes = await client.SendAsync(objReq);
            Assert.Equal(HttpStatusCode.OK, objRes.StatusCode);
            var objs = await objRes.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
            Assert.Equal(0, objs.GetArrayLength());
        }

        // 7. Logout revokes the session token immediately.
        using (var logoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout"))
        {
            logoutReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", setupSession.AccessToken);
            var logoutRes = await client.SendAsync(logoutReq);
            Assert.Equal(HttpStatusCode.OK, logoutRes.StatusCode);
        }

        using (var revokedReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me"))
        {
            revokedReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", setupSession.AccessToken);
            var revokedRes = await client.SendAsync(revokedReq);
            Assert.Equal(HttpStatusCode.Unauthorized, revokedRes.StatusCode);
        }

        // 8. Re-login with invalid password fails (401); valid password issues a fresh session.
        var badLoginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new LocalLoginRequest("sysadmin", "Wrong!Password2026"));
        Assert.Equal(HttpStatusCode.Unauthorized, badLoginRes.StatusCode);

        var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new LocalLoginRequest("sysadmin", "Strong!Password2026"));
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        var loginSession = await loginRes.Content.ReadFromJsonAsync<LocalAuthSessionDto>(JsonOpts);
        Assert.NotNull(loginSession);

        // 9. Optional isolated demo import works when explicitly authorized and enabled.
        using (var importReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/setup/import-demo"))
        {
            importReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", loginSession!.AccessToken);
            var importRes = await client.SendAsync(importReq);
            Assert.Equal(HttpStatusCode.OK, importRes.StatusCode);
            var importDto = await importRes.Content.ReadFromJsonAsync<DemoImportResultDto>(JsonOpts);
            Assert.NotNull(importDto);
            Assert.True(importDto!.Imported);
            Assert.True(importDto.ObjectCount > 0);
            Assert.True(importDto.DiagramCount > 0);
        }
    }
}
