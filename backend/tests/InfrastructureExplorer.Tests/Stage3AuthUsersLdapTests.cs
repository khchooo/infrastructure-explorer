using System.Formats.Asn1;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using InfrastructureExplorer.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Xunit;

namespace InfrastructureExplorer.Tests;

[Collection("Database")]
public sealed class Stage3AuthUsersLdapTests(ExplorerApiFactory factory)
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    /// <summary>
    /// Isolated in-process RFC 4511 LDAPv3 test server on 127.0.0.1 ephemeral port
    /// for deterministic acceptance testing without external network or real AD access.
    /// </summary>
    private sealed class IsolatedTestLdapServer : IAsyncDisposable
    {
        private readonly TcpListener _listener;
        private readonly CancellationTokenSource _cts = new();
        private readonly Task _acceptLoop;

        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        private readonly Dictionary<string, string> _passwords = new(StringComparer.OrdinalIgnoreCase)
        {
            ["cn=svc-bind,dc=bambuchabank,dc=local"] = "Bind!Secret2026",
            ["cn=alice.arch,ou=Users,dc=bambuchabank,dc=local"] = "Alice!Ldap2026",
            ["cn=bob.unlisted,ou=Users,dc=bambuchabank,dc=local"] = "Bob!Ldap2026",
        };

        private readonly List<(string Dn, Dictionary<string, string[]> Attrs)> _users =
        [
            (
                "cn=alice.arch,ou=Users,dc=bambuchabank,dc=local",
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["sAMAccountName"] = ["alice.arch"],
                    ["displayName"] = ["Alice Architect"],
                    ["mail"] = ["alice@bambuchabank.example"],
                    ["memberOf"] = ["cn=Infra-Architects,ou=Groups,dc=bambuchabank,dc=local"],
                }
            ),
            (
                "cn=bob.unlisted,ou=Users,dc=bambuchabank,dc=local",
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["sAMAccountName"] = ["bob.unlisted"],
                    ["displayName"] = ["Bob Unlisted"],
                    ["mail"] = ["bob@bambuchabank.example"],
                    ["memberOf"] = ["cn=Other-Dept,ou=Groups,dc=bambuchabank,dc=local"],
                }
            ),
        ];

        private readonly List<(string Dn, Dictionary<string, string[]> Attrs)> _groups =
        [
            (
                "cn=Infra-Architects,ou=Groups,dc=bambuchabank,dc=local",
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["cn"] = ["Infra-Architects"],
                    ["member"] = ["cn=alice.arch,ou=Users,dc=bambuchabank,dc=local"],
                }
            ),
        ];

        public IsolatedTestLdapServer()
        {
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            _acceptLoop = Task.Run(AcceptAsync);
        }

        private async Task AcceptAsync()
        {
            while (!_cts.IsCancellationRequested)
            {
                try
                {
                    var tcp = await _listener.AcceptTcpClientAsync(_cts.Token);
                    _ = Task.Run(() => HandleClientAsync(tcp, _cts.Token));
                }
                catch
                {
                    break;
                }
            }
        }

        private async Task HandleClientAsync(TcpClient tcp, CancellationToken ct)
        {
            using (tcp)
            await using (var stream = tcp.GetStream())
            {
                try
                {
                    while (!ct.IsCancellationRequested)
                    {
                        var msg = await ReadBerMessageAsync(stream, ct);
                        if (msg is null) break;

                        var reader = new AsnReader(msg, AsnEncodingRules.BER);
                        var seq = reader.ReadSequence();
                        var msgId = (int)seq.ReadInteger();
                        var tag = seq.PeekTag();

                        if (tag.TagClass == TagClass.Application && tag.TagValue == 0)
                        {
                            // BindRequest
                            var bind = seq.ReadSequence(new Asn1Tag(TagClass.Application, 0, true));
                            _ = bind.ReadInteger();
                            var dn = Encoding.UTF8.GetString(bind.ReadOctetString());
                            var pwd = Encoding.UTF8.GetString(bind.ReadOctetString(new Asn1Tag(TagClass.ContextSpecific, 0, false)));
                            var ok = _passwords.TryGetValue(dn, out var expected) && expected == pwd;
                            await WriteLdapResultAsync(stream, msgId, 1, ok ? 0 : 49, ok ? "OK" : "Invalid credentials", ct);
                        }
                        else if (tag.TagClass == TagClass.Application && tag.TagValue == 3)
                        {
                            // SearchRequest
                            var sr = seq.ReadSequence(new Asn1Tag(TagClass.Application, 3, true));
                            var baseDn = Encoding.UTF8.GetString(sr.ReadOctetString());
                            _ = sr.ReadEnumeratedBytes();
                            _ = sr.ReadEnumeratedBytes();
                            _ = sr.ReadInteger();
                            _ = sr.ReadInteger();
                            _ = sr.ReadBoolean();
                            var filterRaw = Encoding.UTF8.GetString(sr.ReadEncodedValue().Span);

                            var source = baseDn.Contains("ou=Groups", StringComparison.OrdinalIgnoreCase)
                                || filterRaw.Contains("group", StringComparison.OrdinalIgnoreCase)
                                ? _groups
                                : _users;

                            foreach (var entry in source)
                            {
                                // Simple filter check: if searching for a specific username, match it.
                                if (source == _users)
                                {
                                    var uname = entry.Attrs["sAMAccountName"][0];
                                    if (filterRaw.Contains("alice.arch", StringComparison.OrdinalIgnoreCase) && uname != "alice.arch") continue;
                                    if (filterRaw.Contains("bob.unlisted", StringComparison.OrdinalIgnoreCase) && uname != "bob.unlisted") continue;
                                    if (filterRaw.Contains("unknown.user", StringComparison.OrdinalIgnoreCase)) continue;
                                }

                                await WriteSearchEntryAsync(stream, msgId, entry.Dn, entry.Attrs, ct);
                            }

                            await WriteLdapResultAsync(stream, msgId, 5, 0, "OK", ct);
                        }
                    }
                }
                catch
                {
                    // client closed
                }
            }
        }

        private static async Task<byte[]?> ReadBerMessageAsync(NetworkStream stream, CancellationToken ct)
        {
            var head = new byte[2];
            var r = await stream.ReadAsync(head.AsMemory(0, 1), ct);
            if (r == 0) return null;
            if (await stream.ReadAsync(head.AsMemory(1, 1), ct) == 0) return null;

            var header = new List<byte> { head[0], head[1] };
            int len;
            if ((head[1] & 0x80) == 0)
            {
                len = head[1];
            }
            else
            {
                var n = head[1] & 0x7F;
                var lb = new byte[n];
                var off = 0;
                while (off < n) off += await stream.ReadAsync(lb.AsMemory(off, n - off), ct);
                header.AddRange(lb);
                len = 0;
                foreach (var b in lb) len = (len << 8) | b;
            }

            var body = new byte[len];
            var boff = 0;
            while (boff < len) boff += await stream.ReadAsync(body.AsMemory(boff, len - boff), ct);
            var full = new byte[header.Count + len];
            header.CopyTo(full, 0);
            Buffer.BlockCopy(body, 0, full, header.Count, len);
            return full;
        }

        private enum TestLdapResultCode
        {
            Success = 0,
            InvalidCredentials = 49,
        }

        private static async Task WriteLdapResultAsync(NetworkStream stream, int msgId, int appTag, int code, string msg, CancellationToken ct)
        {
            var w = new AsnWriter(AsnEncodingRules.BER);
            using (w.PushSequence())
            {
                w.WriteInteger(msgId);
                using (w.PushSequence(new Asn1Tag(TagClass.Application, appTag, true)))
                {
                    w.WriteEnumeratedValue((TestLdapResultCode)code);
                    w.WriteOctetString([]);
                    w.WriteOctetString(Encoding.UTF8.GetBytes(msg));
                }
            }
            await stream.WriteAsync(w.Encode(), ct);
            await stream.FlushAsync(ct);
        }

        private static async Task WriteSearchEntryAsync(NetworkStream stream, int msgId, string dn, Dictionary<string, string[]> attrs, CancellationToken ct)
        {
            var w = new AsnWriter(AsnEncodingRules.BER);
            using (w.PushSequence())
            {
                w.WriteInteger(msgId);
                using (w.PushSequence(new Asn1Tag(TagClass.Application, 4, true)))
                {
                    w.WriteOctetString(Encoding.UTF8.GetBytes(dn));
                    using (w.PushSequence())
                    {
                        foreach (var kv in attrs)
                        {
                            using (w.PushSequence())
                            {
                                w.WriteOctetString(Encoding.UTF8.GetBytes(kv.Key));
                                using (w.PushSetOf())
                                {
                                    foreach (var v in kv.Value)
                                    {
                                        w.WriteOctetString(Encoding.UTF8.GetBytes(v));
                                    }
                                }
                            }
                        }
                    }
                }
            }
            await stream.WriteAsync(w.Encode(), ct);
            await stream.FlushAsync(ct);
        }

        public async ValueTask DisposeAsync()
        {
            _cts.Cancel();
            _listener.Stop();
            try { await _acceptLoop; } catch { /* ignore */ }
            _cts.Dispose();
        }
    }

    [Fact]
    public async Task Stage3_UserRoleManagement_IsolatedLdapAuth_GroupPolicy_Sync_AndOutageEmergencyAdmin()
    {
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
            await db.Database.EnsureDeletedAsync();
        }

        const string installToken = "ie_setup_stage3_test_token_11223344";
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
                    ["Security:SecretEncryptionKey"] = "stage3-isolated-test-encryption-key-2026",
                });
            });
        });

        using var client = prodFactory.CreateClient();

        // 1. Complete initial setup to create the Emergency System Administrator
        var setupRes = await client.PostAsJsonAsync("/api/v1/setup/complete", new CompleteSetupRequest(
            InstallToken: installToken,
            OrganizationName: "Bambuchabank Stage3",
            DefaultLanguage: "en",
            Timezone: "Asia/Yerevan",
            DefaultWorkspaceKey: "CORE",
            DefaultWorkspaceName: "Core Infrastructure",
            AdminUsername: "emergencyadmin",
            AdminDisplayName: "Emergency Admin",
            AdminEmail: "admin@bambuchabank.example",
            AdminPassword: "Emergency!Password2026"));
        Assert.Equal(HttpStatusCode.Created, setupRes.StatusCode);
        var adminSession = await setupRes.Content.ReadFromJsonAsync<LocalAuthSessionDto>(JsonOpts);
        Assert.NotNull(adminSession);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminSession!.AccessToken);

        // 2. Verify 6 built-in roles & local user management + last-admin lockout protection
        var roles = await client.GetFromJsonAsync<List<BuiltInRoleDto>>("/api/v1/admin/roles", JsonOpts);
        Assert.NotNull(roles);
        Assert.Equal(6, roles!.Count);

        var users = await client.GetFromJsonAsync<List<ManagedUserDto>>("/api/v1/admin/users", JsonOpts);
        Assert.NotNull(users);
        var emergencyUser = Assert.Single(users!);
        Assert.True(emergencyUser.IsEmergencyAdmin);

        // Cannot disable last active SystemAdministrator
        var disableLastRes = await client.PatchAsJsonAsync($"/api/v1/admin/users/{emergencyUser.Id}", new UpdateManagedUserRequest(IsActive: false));
        Assert.Equal(HttpStatusCode.Conflict, disableLastRes.StatusCode);

        // Create a Viewer local user and confirm non-admin gets 403 on admin endpoints
        var createViewerRes = await client.PostAsJsonAsync("/api/v1/admin/users", new CreateManagedUserRequest(
            "viewer.local", "Local Viewer", "viewer@bambuchabank.example", "Viewer!Password2026", "Viewer"));
        Assert.Equal(HttpStatusCode.Created, createViewerRes.StatusCode);

        using var viewerClient = prodFactory.CreateClient();
        var viewerLoginRes = await viewerClient.PostAsJsonAsync("/api/v1/auth/login", new LocalLoginRequest("viewer.local", "Viewer!Password2026"));
        Assert.Equal(HttpStatusCode.OK, viewerLoginRes.StatusCode);
        var viewerSess = await viewerLoginRes.Content.ReadFromJsonAsync<LocalAuthSessionDto>(JsonOpts);
        viewerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", viewerSess!.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewerClient.GetAsync("/api/v1/admin/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewerClient.GetAsync("/api/v1/admin/auth/ldap")).StatusCode);

        // 3. Start isolated RFC 4511 LDAP server and configure LDAP + Group->Role mapping
        var ldapServer = new IsolatedTestLdapServer();
        try
        {
            var putLdapRes = await client.PutAsJsonAsync("/api/v1/admin/auth/ldap", new UpdateLdapConfigRequest(
                Enabled: true,
                Host: "127.0.0.1",
                Port: ldapServer.Port,
                SecurityMode: "None",
                TrustedCaPem: null,
                ClearTrustedCaPem: false,
                BaseDn: "dc=bambuchabank,dc=local",
                UserSearchBase: "ou=Users,dc=bambuchabank,dc=local",
                GroupSearchBase: "ou=Groups,dc=bambuchabank,dc=local",
                BindDn: "cn=svc-bind,dc=bambuchabank,dc=local",
                BindSecret: "Bind!Secret2026",
                ClearBindSecret: false,
                UserSearchFilter: "(&(objectClass=user)(sAMAccountName={username}))",
                GroupSearchFilter: "(objectClass=group)",
                UsernameAttribute: "sAMAccountName",
                DisplayNameAttribute: "displayName",
                EmailAttribute: "mail",
                GroupMembershipAttribute: "memberOf",
                AllowedGroups: ["Infra-Architects"],
                ConnectTimeoutSeconds: 5,
                SearchTimeoutSeconds: 10,
                SyncIntervalMinutes: 60));
            Assert.Equal(HttpStatusCode.OK, putLdapRes.StatusCode);
            var ldapDto = await putLdapRes.Content.ReadFromJsonAsync<LdapConfigDto>(JsonOpts);
            Assert.NotNull(ldapDto);
            Assert.True(ldapDto!.HasBindSecret);
            Assert.DoesNotContain("Bind!Secret2026", ldapDto.BindSecretRedacted, StringComparison.Ordinal);

            var mapRes = await client.PostAsJsonAsync("/api/v1/admin/auth/ldap/role-mappings", new UpsertLdapGroupRoleMappingRequest(
                "Infra-Architects", "InfrastructureArchitect", "*", "Editor", "Restricted", true, false, false));
            Assert.Equal(HttpStatusCode.OK, mapRes.StatusCode);

            // 4. Test Connection, Preview Users, Preview Groups, Test Authentication
            var connRes = await client.PostAsync("/api/v1/admin/auth/ldap/test-connection", null);
            Assert.Equal(HttpStatusCode.OK, connRes.StatusCode);
            var connDto = await connRes.Content.ReadFromJsonAsync<LdapTestConnectionResultDto>(JsonOpts);
            Assert.True(connDto!.Success, $"LDAP test-connection failed: {connDto.Message}");

            var previewUsers = await client.GetFromJsonAsync<List<LdapPreviewUserDto>>("/api/v1/admin/auth/ldap/preview-users", JsonOpts);
            Assert.Equal(2, previewUsers!.Count);
            Assert.Contains(previewUsers, u => u.Username == "alice.arch" && u.AllowedByPolicy && u.ResolvedSystemRole == "InfrastructureArchitect");
            Assert.Contains(previewUsers, u => u.Username == "bob.unlisted" && !u.AllowedByPolicy);

            var previewGroups = await client.GetFromJsonAsync<List<LdapPreviewGroupDto>>("/api/v1/admin/auth/ldap/preview-groups", JsonOpts);
            Assert.Single(previewGroups!);

            var testAuthOk = await client.PostAsJsonAsync("/api/v1/admin/auth/ldap/test-auth", new LdapTestAuthRequest("alice.arch", "Alice!Ldap2026"));
            var testAuthOkDto = await testAuthOk.Content.ReadFromJsonAsync<LdapTestAuthResultDto>(JsonOpts);
            Assert.True(testAuthOkDto!.Authenticated && testAuthOkDto.AllowedByGroupPolicy);
            Assert.Equal("InfrastructureArchitect", testAuthOkDto.ResolvedSystemRole);

            // 5. Real /api/v1/auth/login via LDAP: valid allowed user succeeds, wrong password fails, non-allowed group gets 403
            using var anonClient = prodFactory.CreateClient();
            var aliceLogin = await anonClient.PostAsJsonAsync("/api/v1/auth/login", new LocalLoginRequest("alice.arch", "Alice!Ldap2026"));
            Assert.Equal(HttpStatusCode.OK, aliceLogin.StatusCode);
            var aliceSess = await aliceLogin.Content.ReadFromJsonAsync<LocalAuthSessionDto>(JsonOpts);
            Assert.Equal("InfrastructureArchitect", aliceSess!.SystemRole);

            // Verify AD password is NEVER stored in local_users!
            using (var scope = prodFactory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ExplorerDbContext>();
                var conn = (NpgsqlConnection)db.Database.GetDbConnection();
                if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand("SELECT password_hash, auth_source FROM local_users WHERE username = 'alice.arch'", conn);
                await using var r = await cmd.ExecuteReaderAsync();
                Assert.True(await r.ReadAsync());
                Assert.Equal(string.Empty, r.GetString(0));
                Assert.Equal("LDAP", r.GetString(1));
            }

            var badPwdLogin = await anonClient.PostAsJsonAsync("/api/v1/auth/login", new LocalLoginRequest("alice.arch", "WrongPassword!"));
            Assert.Equal(HttpStatusCode.Unauthorized, badPwdLogin.StatusCode);

            var bobLogin = await anonClient.PostAsJsonAsync("/api/v1/auth/login", new LocalLoginRequest("bob.unlisted", "Bob!Ldap2026"));
            Assert.Equal(HttpStatusCode.Forbidden, bobLogin.StatusCode);

            // 6. Manual LDAP Sync & Sync History
            var syncRes = await client.PostAsync("/api/v1/admin/auth/ldap/sync", null);
            Assert.Equal(HttpStatusCode.OK, syncRes.StatusCode);
            var syncDto = await syncRes.Content.ReadFromJsonAsync<LdapSyncRunDto>(JsonOpts);
            Assert.Equal("Succeeded", syncDto!.Status);
            Assert.Equal(2, syncDto.UsersScanned);

            // Disable alice.arch -> login must be denied (403 ACCOUNT_DISABLED)
            var allUsers = await client.GetFromJsonAsync<List<ManagedUserDto>>("/api/v1/admin/users", JsonOpts);
            var aliceRow = allUsers!.Single(u => u.Username == "alice.arch");
            Assert.Equal(HttpStatusCode.OK, (await client.PatchAsJsonAsync($"/api/v1/admin/users/{aliceRow.Id}", new UpdateManagedUserRequest(IsActive: false))).StatusCode);
            var disabledAliceLogin = await anonClient.PostAsJsonAsync("/api/v1/auth/login", new LocalLoginRequest("alice.arch", "Alice!Ldap2026"));
            Assert.Equal(HttpStatusCode.Forbidden, disabledAliceLogin.StatusCode);
        }
        finally
        {
            await ldapServer.DisposeAsync();
        }

        // 7. LDAP Outage Resilience: with LDAP server shut down, sync records Failed gracefully AND Emergency Local Admin still signs in!
        var outageSyncRes = await client.PostAsync("/api/v1/admin/auth/ldap/sync", null);
        Assert.Equal(HttpStatusCode.OK, outageSyncRes.StatusCode);
        var outageSyncDto = await outageSyncRes.Content.ReadFromJsonAsync<LdapSyncRunDto>(JsonOpts);
        Assert.Equal("Failed", outageSyncDto!.Status);

        using var emergencyClient = prodFactory.CreateClient();
        var emergencyLogin = await emergencyClient.PostAsJsonAsync("/api/v1/auth/login", new LocalLoginRequest("emergencyadmin", "Emergency!Password2026"));
        Assert.Equal(HttpStatusCode.OK, emergencyLogin.StatusCode);
    }
}
