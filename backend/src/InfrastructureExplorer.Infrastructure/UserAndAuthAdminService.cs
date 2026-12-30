using System.Data;
using System.Diagnostics;
using System.Text.Json;
using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace InfrastructureExplorer.Infrastructure;

public sealed record BuiltInRoleDto(
    string RoleKey,
    string DisplayName,
    string Description,
    string DefaultWorkspaceRole,
    string DefaultClearance,
    bool CanManageUsersAndAuth,
    bool CanEditArchitecture,
    bool CanPublishArchitecture,
    bool CanManageIntegrations,
    bool CanRunSimulation,
    bool CanReadAudit,
    bool CanRevealSensitive);

public sealed record WorkspacePermissionOverrideDto(
    string WorkspaceKey,
    string Role,
    string Clearance);

public sealed record ManagedUserDto(
    Guid Id,
    string Username,
    string DisplayName,
    string Email,
    string SystemRole,
    string AuthSource,
    string? ExternalDn,
    bool IsEmergencyAdmin,
    bool IsActive,
    IReadOnlyList<string> LdapGroups,
    IReadOnlyList<WorkspacePermissionOverrideDto> WorkspaceOverrides,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc);

public sealed record CreateManagedUserRequest(
    string Username,
    string DisplayName,
    string Email,
    string Password,
    string SystemRole,
    IReadOnlyList<WorkspacePermissionOverrideDto>? WorkspaceOverrides = null);

public sealed record UpdateManagedUserRequest(
    string? DisplayName = null,
    string? Email = null,
    string? SystemRole = null,
    bool? IsActive = null,
    string? NewPassword = null,
    IReadOnlyList<WorkspacePermissionOverrideDto>? WorkspaceOverrides = null);

public sealed record AuthMethodSettingsDto(
    bool LocalAccountsEnabled,
    bool LdapEnabled,
    bool OidcEnabled,
    string OidcAuthority,
    string OidcAudience,
    bool OidcRequireHttps,
    int SessionTtlHours,
    DateTime UpdatedAtUtc,
    string? UpdatedBy);

public sealed record UpdateAuthMethodSettingsRequest(
    bool LocalAccountsEnabled,
    bool LdapEnabled,
    bool OidcEnabled,
    string? OidcAuthority,
    string? OidcAudience,
    bool OidcRequireHttps,
    int SessionTtlHours);

public sealed record LdapConfigDto(
    bool Enabled,
    string Host,
    int Port,
    string SecurityMode,
    bool HasTrustedCaPem,
    string BaseDn,
    string UserSearchBase,
    string GroupSearchBase,
    string BindDn,
    bool HasBindSecret,
    string BindSecretRedacted,
    string UserSearchFilter,
    string GroupSearchFilter,
    string UsernameAttribute,
    string DisplayNameAttribute,
    string EmailAttribute,
    string GroupMembershipAttribute,
    IReadOnlyList<string> AllowedGroups,
    int ConnectTimeoutSeconds,
    int SearchTimeoutSeconds,
    int SyncIntervalMinutes,
    DateTime? LastSyncAtUtc,
    string? LastSyncStatus,
    DateTime UpdatedAtUtc,
    string? UpdatedBy);

public sealed record UpdateLdapConfigRequest(
    bool Enabled,
    string Host,
    int Port,
    string SecurityMode,
    string? TrustedCaPem,
    bool ClearTrustedCaPem,
    string BaseDn,
    string UserSearchBase,
    string GroupSearchBase,
    string BindDn,
    string? BindSecret,
    bool ClearBindSecret,
    string UserSearchFilter,
    string GroupSearchFilter,
    string UsernameAttribute,
    string DisplayNameAttribute,
    string EmailAttribute,
    string GroupMembershipAttribute,
    IReadOnlyList<string>? AllowedGroups,
    int ConnectTimeoutSeconds,
    int SearchTimeoutSeconds,
    int SyncIntervalMinutes);

public sealed record LdapTestConnectionResultDto(
    bool Success,
    long ElapsedMs,
    string SecurityMode,
    string Message);

public sealed record LdapTestAuthRequest(string Username, string Password);

public sealed record LdapTestAuthResultDto(
    bool Authenticated,
    bool AllowedByGroupPolicy,
    string? UserDn,
    string? DisplayName,
    string? Email,
    string ResolvedSystemRole,
    IReadOnlyList<string> Groups,
    string Message);

public sealed record LdapPreviewUserDto(
    string Username,
    string DisplayName,
    string Email,
    string Dn,
    IReadOnlyList<string> Groups,
    bool AllowedByPolicy,
    string ResolvedSystemRole);

public sealed record LdapPreviewGroupDto(
    string Name,
    string Dn,
    int MemberCount);

public sealed record LdapGroupRoleMappingDto(
    Guid Id,
    string GroupIdentifier,
    string SystemRole,
    string WorkspaceKey,
    string WorkspaceRole,
    string Clearance,
    bool CanRevealSensitive,
    bool CanReadAudit,
    bool CanExportSensitive,
    DateTime CreatedAtUtc);

public sealed record UpsertLdapGroupRoleMappingRequest(
    string GroupIdentifier,
    string SystemRole,
    string WorkspaceKey,
    string WorkspaceRole,
    string Clearance,
    bool CanRevealSensitive,
    bool CanReadAudit,
    bool CanExportSensitive);

public sealed record LdapSyncRunDto(
    Guid Id,
    string TriggerMode,
    string TriggeredBy,
    string Status,
    int UsersScanned,
    int UsersCreated,
    int UsersUpdated,
    int UsersDisabled,
    string? ErrorSummary,
    DateTime StartedAtUtc,
    DateTime? CompletedAtUtc);

public sealed record LdapAuthenticatedPrincipal(
    Guid UserId,
    string Username,
    string DisplayName,
    string SystemRole);

public sealed class UserAndAuthAdminService(
    ExplorerDbContext db,
    SecretProtectionService secretProtector,
    ILogger<UserAndAuthAdminService> logger)
{
    public const long LdapSyncAdvisoryLockKey = 9090055;

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static readonly HashSet<string> ValidSystemRoles = new(StringComparer.Ordinal)
    {
        "SystemAdministrator",
        "InfrastructureArchitect",
        "InfrastructureEngineer",
        "IntegrationAdministrator",
        "SecurityReviewer",
        "Viewer",
    };

    private static readonly HashSet<string> ValidSecurityModes = new(StringComparer.Ordinal)
    {
        "LDAPS",
        "StartTLS",
        "None",
    };

    private static readonly IReadOnlyList<BuiltInRoleDto> BuiltInRoles =
    [
        new("SystemAdministrator", "System Administrator", "Full platform administration, user/role management, authentication, integrations, and audit access.", "Admin", "HighlyRestricted", true, true, true, true, true, true, true),
        new("InfrastructureArchitect", "Infrastructure Architect", "Authors, reviews, and publishes enterprise architecture diagrams, canonical objects, and simulations.", "Editor", "Restricted", false, true, true, false, true, false, true),
        new("InfrastructureEngineer", "Infrastructure Engineer", "Maintains infrastructure catalog objects, draft diagrams, and technical debt remediation tracking.", "Editor", "Internal", false, true, false, false, true, false, false),
        new("IntegrationAdministrator", "Integration Administrator", "Configures and monitors external Jira Data Center, Jira Assets, and Live Status adapters.", "Admin", "Restricted", false, false, false, true, false, true, false),
        new("SecurityReviewer", "Security Reviewer", "Reviews classified architecture details, sensitive reveal sessions, and immutable audit trails.", "Viewer", "HighlyRestricted", false, false, false, false, true, true, true),
        new("Viewer", "Viewer", "Read-only access to authorized published architecture diagrams, dependency maps, and documentation.", "Viewer", "Internal", false, false, false, false, false, false, false),
    ];

    public IReadOnlyList<BuiltInRoleDto> GetBuiltInRoles() => BuiltInRoles;

    private static bool IsSystemAdmin(UserContext user) => user.IsAnyWorkspaceAdmin;

    public async Task EnsureDefaultAuthRowsAsync(CancellationToken ct = default)
    {
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            await using var cmd = new NpgsqlCommand(
                """
                INSERT INTO auth_method_settings (id) VALUES (1) ON CONFLICT (id) DO NOTHING;
                INSERT INTO ldap_configurations (id) VALUES (1) ON CONFLICT (id) DO NOTHING;
                """, conn);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    public async Task<ServiceResult<IReadOnlyList<ManagedUserDto>>> ListUsersAsync(UserContext user, CancellationToken ct = default)
    {
        if (!IsSystemAdmin(user))
        {
            return ServiceResult<IReadOnlyList<ManagedUserDto>>.Fail(403, "FORBIDDEN", "Administrator access is required to manage users.");
        }

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            var list = new List<ManagedUserDto>();
            await using var cmd = new NpgsqlCommand(
                """
                SELECT id, username, display_name, email, system_role, auth_source, external_dn,
                       is_emergency_admin, is_active, ldap_groups_json::text, workspace_overrides_json::text,
                       created_at_utc, last_login_at_utc
                FROM local_users
                ORDER BY is_emergency_admin DESC, username ASC;
                """, conn);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(ReadManagedUser(reader));
            }
            return ServiceResult<IReadOnlyList<ManagedUserDto>>.Ok(list);
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    public async Task<ServiceResult<ManagedUserDto>> CreateLocalUserAsync(
        UserContext actor,
        CreateManagedUserRequest request,
        string correlationId,
        CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<ManagedUserDto>.Fail(403, "FORBIDDEN", "Administrator access is required to create users.");
        }

        var username = request.Username?.Trim().ToLowerInvariant() ?? string.Empty;
        if (!PasswordSecurity.IsValidUsername(username))
        {
            return ServiceResult<ManagedUserDto>.Fail(422, "VALIDATION_ERROR", "Username must be 3-64 alphanumeric characters (._- allowed).");
        }

        var displayName = request.DisplayName?.Trim() ?? string.Empty;
        if (displayName.Length < 2 || displayName.Length > 160)
        {
            return ServiceResult<ManagedUserDto>.Fail(422, "VALIDATION_ERROR", "Display name must be between 2 and 160 characters.");
        }

        var email = request.Email?.Trim() ?? string.Empty;
        if (email.Length > 200 || (!string.IsNullOrEmpty(email) && !email.Contains('@')))
        {
            return ServiceResult<ManagedUserDto>.Fail(422, "VALIDATION_ERROR", "Email format is invalid.");
        }

        if (!ValidSystemRoles.Contains(request.SystemRole))
        {
            return ServiceResult<ManagedUserDto>.Fail(422, "VALIDATION_ERROR", "Invalid system role.");
        }

        var pwdError = PasswordSecurity.ValidatePasswordStrength(request.Password);
        if (pwdError is not null)
        {
            return ServiceResult<ManagedUserDto>.Fail(422, "WEAK_PASSWORD", pwdError);
        }

        var overrides = SanitizeOverrides(request.WorkspaceOverrides);
        var id = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var hash = PasswordSecurity.HashPassword(request.Password);

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            await using var cmd = new NpgsqlCommand(
                """
                INSERT INTO local_users (
                    id, username, display_name, email, password_hash, system_role,
                    auth_source, is_emergency_admin, is_active, workspace_overrides_json,
                    created_at_utc, updated_at_utc
                )
                VALUES (@id, @u, @dn, @em, @ph, @role, 'Local', false, true, @ovr::jsonb, @now, @now);
                """, conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("u", username);
            cmd.Parameters.AddWithValue("dn", displayName);
            cmd.Parameters.AddWithValue("em", email);
            cmd.Parameters.AddWithValue("ph", hash);
            cmd.Parameters.AddWithValue("role", request.SystemRole);
            cmd.Parameters.AddWithValue("ovr", JsonSerializer.Serialize(overrides, WebJson));
            cmd.Parameters.AddWithValue("now", now);

            try
            {
                await cmd.ExecuteNonQueryAsync(ct);
            }
            catch (PostgresException pgEx) when (pgEx.SqlState == "23505")
            {
                return ServiceResult<ManagedUserDto>.Fail(409, "USERNAME_EXISTS", $"Username '{username}' already exists.");
            }

            await WriteAuditAsync(actor.UserId, "CREATE_LOCAL_USER", "LocalUser", id, "Allowed",
                $"Created local user '{username}' with role '{request.SystemRole}'.", correlationId, actor.AuthScheme, ct);

            return ServiceResult<ManagedUserDto>.Created(new ManagedUserDto(
                id, username, displayName, email, request.SystemRole, "Local", null, false, true, [], overrides, now, null));
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    public async Task<ServiceResult<ManagedUserDto>> UpdateUserAsync(
        UserContext actor,
        Guid targetUserId,
        UpdateManagedUserRequest request,
        string correlationId,
        CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<ManagedUserDto>.Fail(403, "FORBIDDEN", "Administrator access is required to update users.");
        }

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            ManagedUserDto? current = null;
            await using (var readCmd = new NpgsqlCommand(
                """
                SELECT id, username, display_name, email, system_role, auth_source, external_dn,
                       is_emergency_admin, is_active, ldap_groups_json::text, workspace_overrides_json::text,
                       created_at_utc, last_login_at_utc
                FROM local_users WHERE id = @id LIMIT 1;
                """, conn))
            {
                readCmd.Parameters.AddWithValue("id", targetUserId);
                await using var r = await readCmd.ExecuteReaderAsync(ct);
                if (await r.ReadAsync(ct))
                {
                    current = ReadManagedUser(r);
                }
            }

            if (current is null)
            {
                return ServiceResult<ManagedUserDto>.Fail(404, "USER_NOT_FOUND", "User was not found.");
            }

            var nextDisplay = string.IsNullOrWhiteSpace(request.DisplayName) ? current.DisplayName : request.DisplayName.Trim();
            var nextEmail = request.Email is null ? current.Email : request.Email.Trim();
            var nextRole = string.IsNullOrWhiteSpace(request.SystemRole) ? current.SystemRole : request.SystemRole.Trim();
            var nextActive = request.IsActive ?? current.IsActive;
            var nextOverrides = request.WorkspaceOverrides is null
                ? current.WorkspaceOverrides
                : SanitizeOverrides(request.WorkspaceOverrides);

            if (!ValidSystemRoles.Contains(nextRole))
            {
                return ServiceResult<ManagedUserDto>.Fail(422, "VALIDATION_ERROR", "Invalid system role.");
            }

            // Prevent locking out the last active SystemAdministrator / emergency admin.
            if (current.SystemRole == "SystemAdministrator" && (!nextActive || nextRole != "SystemAdministrator"))
            {
                await using var countCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM local_users WHERE system_role = 'SystemAdministrator' AND is_active = true AND id <> @id",
                    conn);
                countCmd.Parameters.AddWithValue("id", targetUserId);
                var otherAdmins = Convert.ToInt64(await countCmd.ExecuteScalarAsync(ct));
                if (otherAdmins == 0)
                {
                    return ServiceResult<ManagedUserDto>.Fail(
                        409,
                        "LAST_ADMIN_PROTECTED",
                        "Cannot disable or demote the last active System Administrator.");
                }
            }

            string? newHash = null;
            if (!string.IsNullOrEmpty(request.NewPassword))
            {
                if (string.Equals(current.AuthSource, "LDAP", StringComparison.OrdinalIgnoreCase))
                {
                    return ServiceResult<ManagedUserDto>.Fail(
                        422,
                        "LDAP_PASSWORD_MANAGED_EXTERNALLY",
                        "Active Directory / LDAP user passwords are never stored or changed in Infrastructure Explorer.");
                }

                var pwdError = PasswordSecurity.ValidatePasswordStrength(request.NewPassword);
                if (pwdError is not null)
                {
                    return ServiceResult<ManagedUserDto>.Fail(422, "WEAK_PASSWORD", pwdError);
                }

                newHash = PasswordSecurity.HashPassword(request.NewPassword);
            }

            await using (var upd = new NpgsqlCommand(
                """
                UPDATE local_users
                SET display_name = @dn,
                    email = @em,
                    system_role = @role,
                    is_active = @act,
                    workspace_overrides_json = @ovr::jsonb,
                    password_hash = COALESCE(@ph, password_hash),
                    updated_at_utc = now()
                WHERE id = @id;
                """, conn))
            {
                upd.Parameters.AddWithValue("id", targetUserId);
                upd.Parameters.AddWithValue("dn", nextDisplay);
                upd.Parameters.AddWithValue("em", nextEmail);
                upd.Parameters.AddWithValue("role", nextRole);
                upd.Parameters.AddWithValue("act", nextActive);
                upd.Parameters.AddWithValue("ovr", JsonSerializer.Serialize(nextOverrides, WebJson));
                upd.Parameters.AddWithValue("ph", (object?)newHash ?? DBNull.Value);
                await upd.ExecuteNonQueryAsync(ct);
            }

            if (!nextActive)
            {
                await using var revoke = new NpgsqlCommand(
                    "UPDATE local_user_sessions SET revoked_at_utc = now() WHERE user_id = @id AND revoked_at_utc IS NULL",
                    conn);
                revoke.Parameters.AddWithValue("id", targetUserId);
                await revoke.ExecuteNonQueryAsync(ct);
            }

            await WriteAuditAsync(actor.UserId, "UPDATE_USER", "LocalUser", targetUserId, "Allowed",
                $"Updated user '{current.Username}' (role='{nextRole}', active={nextActive}).", correlationId, actor.AuthScheme, ct);

            return ServiceResult<ManagedUserDto>.Ok(current with
            {
                DisplayName = nextDisplay,
                Email = nextEmail,
                SystemRole = nextRole,
                IsActive = nextActive,
                WorkspaceOverrides = nextOverrides,
            });
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    public async Task<ServiceResult<AuthMethodSettingsDto>> GetAuthMethodSettingsAsync(UserContext actor, CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<AuthMethodSettingsDto>.Fail(403, "FORBIDDEN", "Administrator access is required.");
        }

        await EnsureDefaultAuthRowsAsync(ct);
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            await using var cmd = new NpgsqlCommand(
                """
                SELECT local_accounts_enabled, ldap_enabled, oidc_enabled, oidc_authority, oidc_audience,
                       oidc_require_https, session_ttl_hours, updated_at_utc, updated_by
                FROM auth_method_settings WHERE id = 1;
                """, conn);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            await r.ReadAsync(ct);
            return ServiceResult<AuthMethodSettingsDto>.Ok(new AuthMethodSettingsDto(
                r.GetBoolean(0), r.GetBoolean(1), r.GetBoolean(2),
                r.GetString(3), r.GetString(4), r.GetBoolean(5),
                r.GetInt32(6), r.GetDateTime(7), r.IsDBNull(8) ? null : r.GetString(8)));
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    public async Task<ServiceResult<AuthMethodSettingsDto>> UpdateAuthMethodSettingsAsync(
        UserContext actor,
        UpdateAuthMethodSettingsRequest request,
        string correlationId,
        CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<AuthMethodSettingsDto>.Fail(403, "FORBIDDEN", "Administrator access is required.");
        }

        if (!request.LocalAccountsEnabled && !request.LdapEnabled && !request.OidcEnabled)
        {
            return ServiceResult<AuthMethodSettingsDto>.Fail(
                422, "VALIDATION_ERROR", "At least one authentication method must remain enabled.");
        }

        var authority = request.OidcAuthority?.Trim() ?? string.Empty;
        var audience = request.OidcAudience?.Trim() ?? string.Empty;
        if (request.OidcEnabled && request.OidcRequireHttps && !string.IsNullOrWhiteSpace(authority))
        {
            if (!Uri.TryCreate(authority, UriKind.Absolute, out var uri)
                || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                return ServiceResult<AuthMethodSettingsDto>.Fail(422, "VALIDATION_ERROR", "OIDC authority must use HTTPS.");
            }
        }

        var ttl = Math.Clamp(request.SessionTtlHours, 1, 72);
        await EnsureDefaultAuthRowsAsync(ct);

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            await using var cmd = new NpgsqlCommand(
                """
                UPDATE auth_method_settings
                SET local_accounts_enabled = @loc,
                    ldap_enabled = @ldap,
                    oidc_enabled = @oidc,
                    oidc_authority = @auth,
                    oidc_audience = @aud,
                    oidc_require_https = @https,
                    session_ttl_hours = @ttl,
                    updated_at_utc = now(),
                    updated_by = @by
                WHERE id = 1;
                UPDATE ldap_configurations SET enabled = @ldap, updated_at_utc = now(), updated_by = @by WHERE id = 1;
                """, conn);
            cmd.Parameters.AddWithValue("loc", request.LocalAccountsEnabled);
            cmd.Parameters.AddWithValue("ldap", request.LdapEnabled);
            cmd.Parameters.AddWithValue("oidc", request.OidcEnabled);
            cmd.Parameters.AddWithValue("auth", authority);
            cmd.Parameters.AddWithValue("aud", audience);
            cmd.Parameters.AddWithValue("https", request.OidcRequireHttps);
            cmd.Parameters.AddWithValue("ttl", ttl);
            cmd.Parameters.AddWithValue("by", actor.UserId);
            await cmd.ExecuteNonQueryAsync(ct);

            await WriteAuditAsync(actor.UserId, "UPDATE_AUTH_METHODS", "AuthMethodSettings", null, "Allowed",
                $"Updated auth methods (local={request.LocalAccountsEnabled}, ldap={request.LdapEnabled}, oidc={request.OidcEnabled}).",
                correlationId, actor.AuthScheme, ct);

            return await GetAuthMethodSettingsAsync(actor, ct);
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    public async Task<ServiceResult<LdapConfigDto>> GetLdapConfigAsync(UserContext actor, CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<LdapConfigDto>.Fail(403, "FORBIDDEN", "Administrator access is required.");
        }

        var cfg = await LoadInternalLdapConfigAsync(ct);
        return ServiceResult<LdapConfigDto>.Ok(ToPublicLdapConfig(cfg));
    }

    public async Task<ServiceResult<LdapConfigDto>> UpdateLdapConfigAsync(
        UserContext actor,
        UpdateLdapConfigRequest request,
        string correlationId,
        CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<LdapConfigDto>.Fail(403, "FORBIDDEN", "Administrator access is required.");
        }

        if (!ValidSecurityModes.Contains(request.SecurityMode))
        {
            return ServiceResult<LdapConfigDto>.Fail(422, "VALIDATION_ERROR", "Security mode must be LDAPS, StartTLS, or None.");
        }

        if (request.Port is < 1 or > 65535)
        {
            return ServiceResult<LdapConfigDto>.Fail(422, "VALIDATION_ERROR", "Port must be between 1 and 65535.");
        }

        var current = await LoadInternalLdapConfigAsync(ct);
        string? nextBindSecretProtected = current.BindSecretProtected;
        if (request.ClearBindSecret)
        {
            nextBindSecretProtected = null;
        }
        else if (!string.IsNullOrWhiteSpace(request.BindSecret))
        {
            nextBindSecretProtected = secretProtector.Protect(request.BindSecret);
        }

        string? nextTrustedCa = current.TrustedCaPem;
        if (request.ClearTrustedCaPem)
        {
            nextTrustedCa = null;
        }
        else if (!string.IsNullOrWhiteSpace(request.TrustedCaPem))
        {
            nextTrustedCa = request.TrustedCaPem.Trim();
        }

        var allowedGroups = (request.AllowedGroups ?? [])
            .Select(g => g.Trim())
            .Where(g => !string.IsNullOrEmpty(g))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            await using var cmd = new NpgsqlCommand(
                """
                UPDATE ldap_configurations
                SET enabled = @en,
                    host = @host,
                    port = @port,
                    security_mode = @sec,
                    trusted_ca_pem = @ca,
                    base_dn = @bdn,
                    user_search_base = @usb,
                    group_search_base = @gsb,
                    bind_dn = @binddn,
                    bind_secret_protected = @bsec,
                    user_search_filter = @uf,
                    group_search_filter = @gf,
                    username_attribute = @ua,
                    display_name_attribute = @da,
                    email_attribute = @ea,
                    group_membership_attribute = @ga,
                    allowed_groups_json = @ag::jsonb,
                    connect_timeout_seconds = @ct,
                    search_timeout_seconds = @st,
                    sync_interval_minutes = @si,
                    updated_at_utc = now(),
                    updated_by = @by
                WHERE id = 1;
                UPDATE auth_method_settings SET ldap_enabled = @en, updated_at_utc = now(), updated_by = @by WHERE id = 1;
                """, conn);
            cmd.Parameters.AddWithValue("en", request.Enabled);
            cmd.Parameters.AddWithValue("host", request.Host?.Trim() ?? string.Empty);
            cmd.Parameters.AddWithValue("port", request.Port);
            cmd.Parameters.AddWithValue("sec", request.SecurityMode);
            cmd.Parameters.AddWithValue("ca", (object?)nextTrustedCa ?? DBNull.Value);
            cmd.Parameters.AddWithValue("bdn", request.BaseDn?.Trim() ?? string.Empty);
            cmd.Parameters.AddWithValue("usb", request.UserSearchBase?.Trim() ?? string.Empty);
            cmd.Parameters.AddWithValue("gsb", request.GroupSearchBase?.Trim() ?? string.Empty);
            cmd.Parameters.AddWithValue("binddn", request.BindDn?.Trim() ?? string.Empty);
            cmd.Parameters.AddWithValue("bsec", (object?)nextBindSecretProtected ?? DBNull.Value);
            cmd.Parameters.AddWithValue("uf", string.IsNullOrWhiteSpace(request.UserSearchFilter) ? "(&(objectClass=user)(sAMAccountName={username}))" : request.UserSearchFilter.Trim());
            cmd.Parameters.AddWithValue("gf", string.IsNullOrWhiteSpace(request.GroupSearchFilter) ? "(objectClass=group)" : request.GroupSearchFilter.Trim());
            cmd.Parameters.AddWithValue("ua", string.IsNullOrWhiteSpace(request.UsernameAttribute) ? "sAMAccountName" : request.UsernameAttribute.Trim());
            cmd.Parameters.AddWithValue("da", string.IsNullOrWhiteSpace(request.DisplayNameAttribute) ? "displayName" : request.DisplayNameAttribute.Trim());
            cmd.Parameters.AddWithValue("ea", string.IsNullOrWhiteSpace(request.EmailAttribute) ? "mail" : request.EmailAttribute.Trim());
            cmd.Parameters.AddWithValue("ga", string.IsNullOrWhiteSpace(request.GroupMembershipAttribute) ? "memberOf" : request.GroupMembershipAttribute.Trim());
            cmd.Parameters.AddWithValue("ag", JsonSerializer.Serialize(allowedGroups, WebJson));
            cmd.Parameters.AddWithValue("ct", Math.Clamp(request.ConnectTimeoutSeconds, 1, 60));
            cmd.Parameters.AddWithValue("st", Math.Clamp(request.SearchTimeoutSeconds, 1, 120));
            cmd.Parameters.AddWithValue("si", Math.Clamp(request.SyncIntervalMinutes, 0, 1440));
            cmd.Parameters.AddWithValue("by", actor.UserId);
            await cmd.ExecuteNonQueryAsync(ct);

            await WriteAuditAsync(actor.UserId, "UPDATE_LDAP_CONFIG", "LdapConfiguration", null, "Allowed",
                $"Updated LDAP configuration (host='{request.Host?.Trim()}', port={request.Port}, mode='{request.SecurityMode}', enabled={request.Enabled}).",
                correlationId, actor.AuthScheme, ct);

            return await GetLdapConfigAsync(actor, ct);
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    public async Task<ServiceResult<LdapTestConnectionResultDto>> TestConnectionAsync(
        UserContext actor,
        string correlationId,
        CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<LdapTestConnectionResultDto>.Fail(403, "FORBIDDEN", "Administrator access is required.");
        }

        var cfg = await LoadInternalLdapConfigAsync(ct);
        var sw = Stopwatch.StartNew();
        try
        {
            await using var client = new LdapProtocolClient();
            await client.ConnectAsync(ToConnectionSettings(cfg), ct);
            var bindPassword = secretProtector.Resolve(cfg.BindSecretProtected) ?? string.Empty;
            var bindRes = await client.BindAsync(cfg.BindDn, bindPassword, cfg.SearchTimeoutSeconds, ct);
            sw.Stop();

            await WriteAuditAsync(actor.UserId, "TEST_LDAP_CONNECTION", "LdapConfiguration", null,
                bindRes.Success ? "Allowed" : "Denied",
                $"LDAP connection test to '{cfg.Host}:{cfg.Port}' ({cfg.SecurityMode}): {(bindRes.Success ? "Succeeded" : bindRes.Message)}.",
                correlationId, actor.AuthScheme, ct);

            return ServiceResult<LdapTestConnectionResultDto>.Ok(new LdapTestConnectionResultDto(
                bindRes.Success, sw.ElapsedMilliseconds, cfg.SecurityMode,
                bindRes.Success ? "Connected and bound successfully." : bindRes.Message));
        }
        catch (Exception ex)
        {
            sw.Stop();
            await WriteAuditAsync(actor.UserId, "TEST_LDAP_CONNECTION", "LdapConfiguration", null, "Denied",
                $"LDAP connection test failed: {ex.GetType().Name}.", correlationId, actor.AuthScheme, ct);
            return ServiceResult<LdapTestConnectionResultDto>.Ok(new LdapTestConnectionResultDto(
                false, sw.ElapsedMilliseconds, cfg.SecurityMode, ex.Message));
        }
    }

    public async Task<ServiceResult<LdapTestAuthResultDto>> TestAuthenticationAsync(
        UserContext actor,
        LdapTestAuthRequest request,
        string correlationId,
        CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<LdapTestAuthResultDto>.Fail(403, "FORBIDDEN", "Administrator access is required.");
        }

        var result = await ExecuteLdapBindAuthCoreAsync(request.Username, request.Password, ct);
        await WriteAuditAsync(actor.UserId, "TEST_LDAP_AUTH", "LdapConfiguration", null,
            result.Authenticated && result.AllowedByGroupPolicy ? "Allowed" : "Denied",
            $"LDAP test authentication for '{request.Username?.Trim()}': authenticated={result.Authenticated}, allowed={result.AllowedByGroupPolicy}, role={result.ResolvedSystemRole}.",
            correlationId, actor.AuthScheme, ct);

        return ServiceResult<LdapTestAuthResultDto>.Ok(result);
    }

    public async Task<ServiceResult<IReadOnlyList<LdapPreviewUserDto>>> PreviewUsersAsync(
        UserContext actor,
        int limit = 25,
        CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<IReadOnlyList<LdapPreviewUserDto>>.Fail(403, "FORBIDDEN", "Administrator access is required.");
        }

        var cfg = await LoadInternalLdapConfigAsync(ct);
        var mappings = await LoadRoleMappingsInternalAsync(ct);

        try
        {
            await using var client = new LdapProtocolClient();
            await client.ConnectAsync(ToConnectionSettings(cfg), ct);
            var bindPassword = secretProtector.Resolve(cfg.BindSecretProtected) ?? string.Empty;
            var bindRes = await client.BindAsync(cfg.BindDn, bindPassword, cfg.SearchTimeoutSeconds, ct);
            if (!bindRes.Success)
            {
                return ServiceResult<IReadOnlyList<LdapPreviewUserDto>>.Fail(502, "LDAP_BIND_FAILED", bindRes.Message);
            }

            var filter = cfg.UserSearchFilter.Replace("{username}", "*", StringComparison.OrdinalIgnoreCase);
            var searchBase = string.IsNullOrWhiteSpace(cfg.UserSearchBase) ? cfg.BaseDn : cfg.UserSearchBase;
            var (res, entries) = await client.SearchAsync(
                searchBase,
                filter,
                [cfg.UsernameAttribute, cfg.DisplayNameAttribute, cfg.EmailAttribute, cfg.GroupMembershipAttribute],
                Math.Clamp(limit, 1, 200),
                cfg.SearchTimeoutSeconds,
                ct);

            if (!res.Success)
            {
                return ServiceResult<IReadOnlyList<LdapPreviewUserDto>>.Fail(502, "LDAP_SEARCH_FAILED", res.Message);
            }

            var preview = entries.Select(e =>
            {
                var uname = (e.GetFirst(cfg.UsernameAttribute) ?? string.Empty).Trim().ToLowerInvariant();
                var dname = (e.GetFirst(cfg.DisplayNameAttribute) ?? uname).Trim();
                var mail = (e.GetFirst(cfg.EmailAttribute) ?? string.Empty).Trim();
                var groups = e.GetAll(cfg.GroupMembershipAttribute);
                var allowed = IsAllowedByGroups(groups, cfg.AllowedGroups);
                var role = ResolveSystemRoleFromMappings(groups, mappings);
                return new LdapPreviewUserDto(uname, dname, mail, e.Dn, groups, allowed, role);
            }).Where(u => !string.IsNullOrWhiteSpace(u.Username)).ToList();

            return ServiceResult<IReadOnlyList<LdapPreviewUserDto>>.Ok(preview);
        }
        catch (Exception ex)
        {
            return ServiceResult<IReadOnlyList<LdapPreviewUserDto>>.Fail(502, "LDAP_UNAVAILABLE", $"Unable to reach LDAP server: {ex.Message}");
        }
    }

    public async Task<ServiceResult<IReadOnlyList<LdapPreviewGroupDto>>> PreviewGroupsAsync(
        UserContext actor,
        int limit = 50,
        CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<IReadOnlyList<LdapPreviewGroupDto>>.Fail(403, "FORBIDDEN", "Administrator access is required.");
        }

        var cfg = await LoadInternalLdapConfigAsync(ct);
        try
        {
            await using var client = new LdapProtocolClient();
            await client.ConnectAsync(ToConnectionSettings(cfg), ct);
            var bindPassword = secretProtector.Resolve(cfg.BindSecretProtected) ?? string.Empty;
            var bindRes = await client.BindAsync(cfg.BindDn, bindPassword, cfg.SearchTimeoutSeconds, ct);
            if (!bindRes.Success)
            {
                return ServiceResult<IReadOnlyList<LdapPreviewGroupDto>>.Fail(502, "LDAP_BIND_FAILED", bindRes.Message);
            }

            var searchBase = string.IsNullOrWhiteSpace(cfg.GroupSearchBase) ? cfg.BaseDn : cfg.GroupSearchBase;
            var (res, entries) = await client.SearchAsync(
                searchBase,
                cfg.GroupSearchFilter,
                ["cn", "member", "uniqueMember"],
                Math.Clamp(limit, 1, 200),
                cfg.SearchTimeoutSeconds,
                ct);

            if (!res.Success)
            {
                return ServiceResult<IReadOnlyList<LdapPreviewGroupDto>>.Fail(502, "LDAP_SEARCH_FAILED", res.Message);
            }

            var groups = entries.Select(e =>
            {
                var name = e.GetFirst("cn") ?? ExtractCnFromDn(e.Dn);
                var count = e.GetAll("member").Count + e.GetAll("uniqueMember").Count;
                return new LdapPreviewGroupDto(name, e.Dn, count);
            }).ToList();

            return ServiceResult<IReadOnlyList<LdapPreviewGroupDto>>.Ok(groups);
        }
        catch (Exception ex)
        {
            return ServiceResult<IReadOnlyList<LdapPreviewGroupDto>>.Fail(502, "LDAP_UNAVAILABLE", $"Unable to reach LDAP server: {ex.Message}");
        }
    }

    public async Task<ServiceResult<LdapSyncRunDto>> SyncUsersAsync(
        string actorId,
        string triggerMode,
        string correlationId,
        bool requireAdminCheck,
        UserContext? actor,
        CancellationToken ct = default)
    {
        if (requireAdminCheck && (actor is null || !IsSystemAdmin(actor)))
        {
            return ServiceResult<LdapSyncRunDto>.Fail(403, "FORBIDDEN", "Administrator access is required to run LDAP synchronization.");
        }

        var cfg = await LoadInternalLdapConfigAsync(ct);
        if (!cfg.Enabled && triggerMode == "Scheduled")
        {
            return ServiceResult<LdapSyncRunDto>.Fail(409, "LDAP_DISABLED", "LDAP synchronization is disabled.");
        }

        var runId = Guid.NewGuid();
        var startedAt = DateTime.UtcNow;
        var mappings = await LoadRoleMappingsInternalAsync(ct);

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            await using var tx = await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
            await using (var lockCmd = new NpgsqlCommand("SELECT pg_try_advisory_xact_lock(@k)", conn, tx))
            {
                lockCmd.Parameters.AddWithValue("k", LdapSyncAdvisoryLockKey);
                var acquired = Convert.ToBoolean(await lockCmd.ExecuteScalarAsync(ct));
                if (!acquired)
                {
                    await tx.RollbackAsync(ct);
                    return ServiceResult<LdapSyncRunDto>.Fail(409, "SYNC_IN_PROGRESS", "An LDAP synchronization run is already in progress.");
                }
            }

            await using (var insertRun = new NpgsqlCommand(
                """
                INSERT INTO ldap_sync_runs (id, trigger_mode, triggered_by, status, started_at_utc)
                VALUES (@id, @tm, @by, 'Running', @st);
                """, conn, tx))
            {
                insertRun.Parameters.AddWithValue("id", runId);
                insertRun.Parameters.AddWithValue("tm", triggerMode);
                insertRun.Parameters.AddWithValue("by", actorId);
                insertRun.Parameters.AddWithValue("st", startedAt);
                await insertRun.ExecuteNonQueryAsync(ct);
            }

            int scanned = 0, created = 0, updated = 0, disabled = 0;
            string status = "Succeeded";
            string? errorSummary = null;

            try
            {
                await using var client = new LdapProtocolClient();
                await client.ConnectAsync(ToConnectionSettings(cfg), ct);
                var bindPassword = secretProtector.Resolve(cfg.BindSecretProtected) ?? string.Empty;
                var bindRes = await client.BindAsync(cfg.BindDn, bindPassword, cfg.SearchTimeoutSeconds, ct);
                if (!bindRes.Success)
                {
                    throw new InvalidOperationException($"LDAP bind failed: {bindRes.Message}");
                }

                var filter = cfg.UserSearchFilter.Replace("{username}", "*", StringComparison.OrdinalIgnoreCase);
                var searchBase = string.IsNullOrWhiteSpace(cfg.UserSearchBase) ? cfg.BaseDn : cfg.UserSearchBase;
                var (searchRes, entries) = await client.SearchAsync(
                    searchBase,
                    filter,
                    [cfg.UsernameAttribute, cfg.DisplayNameAttribute, cfg.EmailAttribute, cfg.GroupMembershipAttribute],
                    1000,
                    cfg.SearchTimeoutSeconds,
                    ct);

                if (!searchRes.Success)
                {
                    throw new InvalidOperationException($"LDAP search failed: {searchRes.Message}");
                }

                scanned = entries.Count;
                var syncedUsernames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var entry in entries)
                {
                    var uname = (entry.GetFirst(cfg.UsernameAttribute) ?? string.Empty).Trim().ToLowerInvariant();
                    if (!PasswordSecurity.IsValidUsername(uname)) continue;

                    var groups = entry.GetAll(cfg.GroupMembershipAttribute);
                    if (!IsAllowedByGroups(groups, cfg.AllowedGroups)) continue;

                    syncedUsernames.Add(uname);
                    var displayName = (entry.GetFirst(cfg.DisplayNameAttribute) ?? uname).Trim();
                    var email = (entry.GetFirst(cfg.EmailAttribute) ?? string.Empty).Trim();
                    var role = ResolveSystemRoleFromMappings(groups, mappings);
                    var groupsJson = JsonSerializer.Serialize(groups, WebJson);

                    await using var checkCmd = new NpgsqlCommand(
                        "SELECT id, auth_source FROM local_users WHERE username = @u LIMIT 1", conn, tx);
                    checkCmd.Parameters.AddWithValue("u", uname);
                    Guid? existingId = null;
                    string? existingSource = null;
                    await using (var r = await checkCmd.ExecuteReaderAsync(ct))
                    {
                        if (await r.ReadAsync(ct))
                        {
                            existingId = r.GetGuid(0);
                            existingSource = r.GetString(1);
                        }
                    }

                    if (existingId is null)
                    {
                        await using var ins = new NpgsqlCommand(
                            """
                            INSERT INTO local_users (
                                id, username, display_name, email, password_hash, system_role,
                                auth_source, external_dn, ldap_groups_json, is_emergency_admin, is_active,
                                created_at_utc, updated_at_utc
                            )
                            VALUES (@id, @u, @dn, @em, '', @role, 'LDAP', @edn, @grp::jsonb, false, true, now(), now());
                            """, conn, tx);
                        ins.Parameters.AddWithValue("id", Guid.NewGuid());
                        ins.Parameters.AddWithValue("u", uname);
                        ins.Parameters.AddWithValue("dn", displayName);
                        ins.Parameters.AddWithValue("em", email);
                        ins.Parameters.AddWithValue("role", role);
                        ins.Parameters.AddWithValue("edn", entry.Dn);
                        ins.Parameters.AddWithValue("grp", groupsJson);
                        await ins.ExecuteNonQueryAsync(ct);
                        created++;
                    }
                    else if (string.Equals(existingSource, "LDAP", StringComparison.OrdinalIgnoreCase))
                    {
                        await using var upd = new NpgsqlCommand(
                            """
                            UPDATE local_users
                            SET display_name = @dn,
                                email = @em,
                                system_role = @role,
                                external_dn = @edn,
                                ldap_groups_json = @grp::jsonb,
                                updated_at_utc = now()
                            WHERE id = @id;
                            """, conn, tx);
                        upd.Parameters.AddWithValue("id", existingId.Value);
                        upd.Parameters.AddWithValue("dn", displayName);
                        upd.Parameters.AddWithValue("em", email);
                        upd.Parameters.AddWithValue("role", role);
                        upd.Parameters.AddWithValue("edn", entry.Dn);
                        upd.Parameters.AddWithValue("grp", groupsJson);
                        await upd.ExecuteNonQueryAsync(ct);
                        updated++;
                    }
                }

                // Disable previously synced LDAP users no longer present in allowed directory results (never touch Local users!).
                await using var disableCmd = new NpgsqlCommand(
                    """
                    UPDATE local_users
                    SET is_active = false, updated_at_utc = now()
                    WHERE auth_source = 'LDAP'
                      AND is_active = true
                      AND NOT (username = ANY(@active))
                    RETURNING id;
                    """, conn, tx);
                disableCmd.Parameters.AddWithValue("active", syncedUsernames.ToArray());
                var disabledIds = new List<Guid>();
                await using (var dr = await disableCmd.ExecuteReaderAsync(ct))
                {
                    while (await dr.ReadAsync(ct)) disabledIds.Add(dr.GetGuid(0));
                }
                disabled = disabledIds.Count;
                if (disabledIds.Count > 0)
                {
                    await using var revokeCmd = new NpgsqlCommand(
                        "UPDATE local_user_sessions SET revoked_at_utc = now() WHERE user_id = ANY(@ids) AND revoked_at_utc IS NULL",
                        conn, tx);
                    revokeCmd.Parameters.AddWithValue("ids", disabledIds.ToArray());
                    await revokeCmd.ExecuteNonQueryAsync(ct);
                }
            }
            catch (Exception ex)
            {
                status = "Failed";
                errorSummary = ex.Message.Length > 950 ? ex.Message[..950] : ex.Message;
                logger.LogWarning(ex, "LDAP synchronization run {RunId} failed gracefully without affecting application availability.", runId);
            }

            var completedAt = DateTime.UtcNow;
            await using (var finishRun = new NpgsqlCommand(
                """
                UPDATE ldap_sync_runs
                SET status = @st, users_scanned = @sc, users_created = @cr, users_updated = @up,
                    users_disabled = @dis, error_summary = @err, completed_at_utc = @comp
                WHERE id = @id;
                UPDATE ldap_configurations SET last_sync_at_utc = @comp, last_sync_status = @st WHERE id = 1;
                """, conn, tx))
            {
                finishRun.Parameters.AddWithValue("id", runId);
                finishRun.Parameters.AddWithValue("st", status);
                finishRun.Parameters.AddWithValue("sc", scanned);
                finishRun.Parameters.AddWithValue("cr", created);
                finishRun.Parameters.AddWithValue("up", updated);
                finishRun.Parameters.AddWithValue("dis", disabled);
                finishRun.Parameters.AddWithValue("err", (object?)errorSummary ?? DBNull.Value);
                finishRun.Parameters.AddWithValue("comp", completedAt);
                await finishRun.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync(ct);

            await WriteAuditAsync(actorId, "LDAP_USER_SYNC", "LdapSyncRun", runId,
                status == "Succeeded" ? "Allowed" : "Denied",
                $"LDAP {triggerMode} sync {status}: scanned={scanned}, created={created}, updated={updated}, disabled={disabled}.",
                correlationId, actor?.AuthScheme ?? "System", ct);

            return ServiceResult<LdapSyncRunDto>.Ok(new LdapSyncRunDto(
                runId, triggerMode, actorId, status, scanned, created, updated, disabled, errorSummary, startedAt, completedAt));
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    public async Task<ServiceResult<IReadOnlyList<LdapSyncRunDto>>> ListSyncRunsAsync(
        UserContext actor, int limit = 25, CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<IReadOnlyList<LdapSyncRunDto>>.Fail(403, "FORBIDDEN", "Administrator access is required.");
        }

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            var items = new List<LdapSyncRunDto>();
            await using var cmd = new NpgsqlCommand(
                """
                SELECT id, trigger_mode, triggered_by, status, users_scanned, users_created, users_updated,
                       users_disabled, error_summary, started_at_utc, completed_at_utc
                FROM ldap_sync_runs
                ORDER BY started_at_utc DESC
                LIMIT @lim;
                """, conn);
            cmd.Parameters.AddWithValue("lim", Math.Clamp(limit, 1, 100));
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                items.Add(new LdapSyncRunDto(
                    r.GetGuid(0), r.GetString(1), r.GetString(2), r.GetString(3),
                    r.GetInt32(4), r.GetInt32(5), r.GetInt32(6), r.GetInt32(7),
                    r.IsDBNull(8) ? null : r.GetString(8), r.GetDateTime(9), r.IsDBNull(10) ? null : r.GetDateTime(10)));
            }
            return ServiceResult<IReadOnlyList<LdapSyncRunDto>>.Ok(items);
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    public async Task<ServiceResult<IReadOnlyList<LdapGroupRoleMappingDto>>> ListGroupRoleMappingsAsync(
        UserContext actor, CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<IReadOnlyList<LdapGroupRoleMappingDto>>.Fail(403, "FORBIDDEN", "Administrator access is required.");
        }

        return ServiceResult<IReadOnlyList<LdapGroupRoleMappingDto>>.Ok(await LoadRoleMappingsInternalAsync(ct));
    }

    public async Task<ServiceResult<LdapGroupRoleMappingDto>> UpsertGroupRoleMappingAsync(
        UserContext actor,
        UpsertLdapGroupRoleMappingRequest request,
        string correlationId,
        CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<LdapGroupRoleMappingDto>.Fail(403, "FORBIDDEN", "Administrator access is required.");
        }

        var group = request.GroupIdentifier?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(group) || group.Length > 300)
        {
            return ServiceResult<LdapGroupRoleMappingDto>.Fail(422, "VALIDATION_ERROR", "Group identifier is required.");
        }

        if (!ValidSystemRoles.Contains(request.SystemRole))
        {
            return ServiceResult<LdapGroupRoleMappingDto>.Fail(422, "VALIDATION_ERROR", "Invalid system role.");
        }

        var wsKey = string.IsNullOrWhiteSpace(request.WorkspaceKey) ? "*" : request.WorkspaceKey.Trim().ToUpperInvariant();
        if (!Enum.TryParse<WorkspaceRole>(request.WorkspaceRole, true, out var wsRole))
        {
            return ServiceResult<LdapGroupRoleMappingDto>.Fail(422, "VALIDATION_ERROR", "Invalid workspace role.");
        }

        if (!Enum.TryParse<DataClassification>(request.Clearance, true, out var clearance))
        {
            return ServiceResult<LdapGroupRoleMappingDto>.Fail(422, "VALIDATION_ERROR", "Invalid data classification clearance.");
        }

        var id = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            await using var cmd = new NpgsqlCommand(
                """
                INSERT INTO ldap_group_role_mappings (
                    id, group_identifier, system_role, workspace_key, workspace_role, clearance,
                    can_reveal_sensitive, can_read_audit, can_export_sensitive, created_at_utc, created_by
                )
                VALUES (@id, @grp, @sr, @ws, @wr, @cl, @rev, @aud, @exp, @now, @by)
                ON CONFLICT ((lower(group_identifier)), (lower(workspace_key)))
                DO UPDATE SET
                    system_role = EXCLUDED.system_role,
                    workspace_role = EXCLUDED.workspace_role,
                    clearance = EXCLUDED.clearance,
                    can_reveal_sensitive = EXCLUDED.can_reveal_sensitive,
                    can_read_audit = EXCLUDED.can_read_audit,
                    can_export_sensitive = EXCLUDED.can_export_sensitive
                RETURNING id, created_at_utc;
                """, conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("grp", group);
            cmd.Parameters.AddWithValue("sr", request.SystemRole);
            cmd.Parameters.AddWithValue("ws", wsKey);
            cmd.Parameters.AddWithValue("wr", wsRole.ToString());
            cmd.Parameters.AddWithValue("cl", clearance.ToString());
            cmd.Parameters.AddWithValue("rev", request.CanRevealSensitive);
            cmd.Parameters.AddWithValue("aud", request.CanReadAudit);
            cmd.Parameters.AddWithValue("exp", request.CanExportSensitive);
            cmd.Parameters.AddWithValue("now", now);
            cmd.Parameters.AddWithValue("by", actor.UserId);

            Guid savedId;
            DateTime createdAt;
            await using (var r = await cmd.ExecuteReaderAsync(ct))
            {
                await r.ReadAsync(ct);
                savedId = r.GetGuid(0);
                createdAt = r.GetDateTime(1);
            }

            await WriteAuditAsync(actor.UserId, "UPSERT_LDAP_ROLE_MAPPING", "LdapGroupRoleMapping", savedId, "Allowed",
                $"Mapped AD group '{group}' -> role '{request.SystemRole}' (workspace='{wsKey}').", correlationId, actor.AuthScheme, ct);

            return ServiceResult<LdapGroupRoleMappingDto>.Ok(new LdapGroupRoleMappingDto(
                savedId, group, request.SystemRole, wsKey, wsRole.ToString(), clearance.ToString(),
                request.CanRevealSensitive, request.CanReadAudit, request.CanExportSensitive, createdAt));
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    public async Task<ServiceResult<bool>> DeleteGroupRoleMappingAsync(
        UserContext actor,
        Guid mappingId,
        string correlationId,
        CancellationToken ct = default)
    {
        if (!IsSystemAdmin(actor))
        {
            return ServiceResult<bool>.Fail(403, "FORBIDDEN", "Administrator access is required.");
        }

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            await using var cmd = new NpgsqlCommand("DELETE FROM ldap_group_role_mappings WHERE id = @id", conn);
            cmd.Parameters.AddWithValue("id", mappingId);
            var affected = await cmd.ExecuteNonQueryAsync(ct);
            if (affected == 0)
            {
                return ServiceResult<bool>.Fail(404, "MAPPING_NOT_FOUND", "Group role mapping not found.");
            }

            await WriteAuditAsync(actor.UserId, "DELETE_LDAP_ROLE_MAPPING", "LdapGroupRoleMapping", mappingId, "Allowed",
                $"Deleted LDAP group role mapping '{mappingId}'.", correlationId, actor.AuthScheme, ct);
            return ServiceResult<bool>.Ok(true);
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    /// <summary>
    /// Authenticates an Active Directory / LDAP user directly against the configured directory.
    /// AD passwords are NEVER persisted to the database or written to logs.
    /// </summary>
    public async Task<(bool Success, string? ErrorCode, string? ErrorMessage, LdapAuthenticatedPrincipal? Principal)>
        AuthenticateLdapUserAsync(string username, string password, string correlationId, CancellationToken ct = default)
    {
        var cfg = await LoadInternalLdapConfigAsync(ct);
        if (!cfg.Enabled || string.IsNullOrWhiteSpace(cfg.Host))
        {
            return (false, "LDAP_DISABLED", "LDAP authentication is not enabled.", null);
        }

        var authResult = await ExecuteLdapBindAuthCoreAsync(username, password, ct);
        if (!authResult.Authenticated)
        {
            return (false, "INVALID_CREDENTIALS", authResult.Message, null);
        }

        if (!authResult.AllowedByGroupPolicy)
        {
            await WriteAuditAsync($"ldap:{username.Trim().ToLowerInvariant()}", "LDAP_LOGIN", "LocalUser", null, "Denied",
                "LDAP authentication succeeded but user is not a member of any allowed AD group.", correlationId, "LDAP", ct);
            return (false, "LDAP_GROUP_FORBIDDEN", "Your Active Directory account is not in an allowed access group.", null);
        }

        var cleanUsername = username.Trim().ToLowerInvariant();
        var displayName = string.IsNullOrWhiteSpace(authResult.DisplayName) ? cleanUsername : authResult.DisplayName;
        var email = authResult.Email ?? string.Empty;
        var groupsJson = JsonSerializer.Serialize(authResult.Groups, WebJson);

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            Guid userId;
            await using (var find = new NpgsqlCommand(
                "SELECT id, is_active, auth_source FROM local_users WHERE username = @u LIMIT 1", conn))
            {
                find.Parameters.AddWithValue("u", cleanUsername);
                await using var r = await find.ExecuteReaderAsync(ct);
                if (await r.ReadAsync(ct))
                {
                    userId = r.GetGuid(0);
                    var isActive = r.GetBoolean(1);
                    if (!isActive)
                    {
                        await r.CloseAsync();
                        await WriteAuditAsync($"ldap:{cleanUsername}", "LDAP_LOGIN", "LocalUser", userId, "Denied",
                            "LDAP login denied: account is disabled in Infrastructure Explorer.", correlationId, "LDAP", ct);
                        return (false, "ACCOUNT_DISABLED", "This user account has been disabled.", null);
                    }
                }
                else
                {
                    userId = Guid.NewGuid();
                    await r.CloseAsync();
                    await using var ins = new NpgsqlCommand(
                        """
                        INSERT INTO local_users (
                            id, username, display_name, email, password_hash, system_role,
                            auth_source, external_dn, ldap_groups_json, is_emergency_admin, is_active,
                            created_at_utc, updated_at_utc
                        )
                        VALUES (@id, @u, @dn, @em, '', @role, 'LDAP', @edn, @grp::jsonb, false, true, now(), now());
                        """, conn);
                    ins.Parameters.AddWithValue("id", userId);
                    ins.Parameters.AddWithValue("u", cleanUsername);
                    ins.Parameters.AddWithValue("dn", displayName);
                    ins.Parameters.AddWithValue("em", email);
                    ins.Parameters.AddWithValue("role", authResult.ResolvedSystemRole);
                    ins.Parameters.AddWithValue("edn", (object?)authResult.UserDn ?? DBNull.Value);
                    ins.Parameters.AddWithValue("grp", groupsJson);
                    await ins.ExecuteNonQueryAsync(ct);
                }
            }

            await using (var upd = new NpgsqlCommand(
                """
                UPDATE local_users
                SET display_name = @dn,
                    email = @em,
                    system_role = @role,
                    external_dn = @edn,
                    ldap_groups_json = @grp::jsonb,
                    updated_at_utc = now()
                WHERE id = @id AND auth_source = 'LDAP';
                """, conn))
            {
                upd.Parameters.AddWithValue("id", userId);
                upd.Parameters.AddWithValue("dn", displayName);
                upd.Parameters.AddWithValue("em", email);
                upd.Parameters.AddWithValue("role", authResult.ResolvedSystemRole);
                upd.Parameters.AddWithValue("edn", (object?)authResult.UserDn ?? DBNull.Value);
                upd.Parameters.AddWithValue("grp", groupsJson);
                await upd.ExecuteNonQueryAsync(ct);
            }

            return (true, null, null, new LdapAuthenticatedPrincipal(userId, cleanUsername, displayName, authResult.ResolvedSystemRole));
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    public async Task<bool> ShouldRunScheduledSyncAsync(CancellationToken ct = default)
    {
        var cfg = await LoadInternalLdapConfigAsync(ct);
        if (!cfg.Enabled || cfg.SyncIntervalMinutes <= 0 || string.IsNullOrWhiteSpace(cfg.Host))
        {
            return false;
        }

        if (!cfg.LastSyncAtUtc.HasValue)
        {
            return true;
        }

        return DateTime.UtcNow - cfg.LastSyncAtUtc.Value >= TimeSpan.FromMinutes(cfg.SyncIntervalMinutes);
    }

    private async Task<LdapTestAuthResultDto> ExecuteLdapBindAuthCoreAsync(string username, string password, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return new LdapTestAuthResultDto(false, false, null, null, null, "Viewer", [], "Username and password are required.");
        }

        var cfg = await LoadInternalLdapConfigAsync(ct);
        var mappings = await LoadRoleMappingsInternalAsync(ct);

        try
        {
            await using var searchClient = new LdapProtocolClient();
            await searchClient.ConnectAsync(ToConnectionSettings(cfg), ct);
            var bindPassword = secretProtector.Resolve(cfg.BindSecretProtected) ?? string.Empty;
            var svcBind = await searchClient.BindAsync(cfg.BindDn, bindPassword, cfg.SearchTimeoutSeconds, ct);
            if (!svcBind.Success)
            {
                return new LdapTestAuthResultDto(false, false, null, null, null, "Viewer", [], $"LDAP bind account failed: {svcBind.Message}");
            }

            var escapedUser = LdapProtocolClient.EscapeFilterValue(username.Trim());
            var filter = cfg.UserSearchFilter.Replace("{username}", escapedUser, StringComparison.OrdinalIgnoreCase);
            var searchBase = string.IsNullOrWhiteSpace(cfg.UserSearchBase) ? cfg.BaseDn : cfg.UserSearchBase;

            var (searchRes, entries) = await searchClient.SearchAsync(
                searchBase,
                filter,
                [cfg.UsernameAttribute, cfg.DisplayNameAttribute, cfg.EmailAttribute, cfg.GroupMembershipAttribute],
                5,
                cfg.SearchTimeoutSeconds,
                ct);

            if (!searchRes.Success || entries.Count == 0)
            {
                return new LdapTestAuthResultDto(false, false, null, null, null, "Viewer", [], "Invalid username or password.");
            }

            var userEntry = entries[0];
            await using var userClient = new LdapProtocolClient();
            await userClient.ConnectAsync(ToConnectionSettings(cfg), ct);
            var userBind = await userClient.BindAsync(userEntry.Dn, password, cfg.SearchTimeoutSeconds, ct);
            if (!userBind.Success)
            {
                return new LdapTestAuthResultDto(false, false, userEntry.Dn, null, null, "Viewer", [], "Invalid username or password.");
            }

            var groups = userEntry.GetAll(cfg.GroupMembershipAttribute);
            var allowed = IsAllowedByGroups(groups, cfg.AllowedGroups);
            var role = ResolveSystemRoleFromMappings(groups, mappings);
            var displayName = userEntry.GetFirst(cfg.DisplayNameAttribute) ?? username.Trim();
            var email = userEntry.GetFirst(cfg.EmailAttribute) ?? string.Empty;

            return new LdapTestAuthResultDto(
                true, allowed, userEntry.Dn, displayName, email, role, groups,
                allowed ? "LDAP authentication and group policy succeeded." : "Authenticated in LDAP, but not a member of an allowed group.");
        }
        catch (Exception ex)
        {
            return new LdapTestAuthResultDto(false, false, null, null, null, "Viewer", [], $"LDAP server unavailable: {ex.Message}");
        }
    }

    private sealed record InternalLdapConfig(
        bool Enabled,
        string Host,
        int Port,
        string SecurityMode,
        string? TrustedCaPem,
        string BaseDn,
        string UserSearchBase,
        string GroupSearchBase,
        string BindDn,
        string? BindSecretProtected,
        string UserSearchFilter,
        string GroupSearchFilter,
        string UsernameAttribute,
        string DisplayNameAttribute,
        string EmailAttribute,
        string GroupMembershipAttribute,
        IReadOnlyList<string> AllowedGroups,
        int ConnectTimeoutSeconds,
        int SearchTimeoutSeconds,
        int SyncIntervalMinutes,
        DateTime? LastSyncAtUtc,
        string? LastSyncStatus,
        DateTime UpdatedAtUtc,
        string? UpdatedBy);

    private async Task<InternalLdapConfig> LoadInternalLdapConfigAsync(CancellationToken ct)
    {
        await EnsureDefaultAuthRowsAsync(ct);
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            await using var cmd = new NpgsqlCommand(
                """
                SELECT enabled, host, port, security_mode, trusted_ca_pem, base_dn, user_search_base, group_search_base,
                       bind_dn, bind_secret_protected, user_search_filter, group_search_filter,
                       username_attribute, display_name_attribute, email_attribute, group_membership_attribute,
                       allowed_groups_json::text, connect_timeout_seconds, search_timeout_seconds, sync_interval_minutes,
                       last_sync_at_utc, last_sync_status, updated_at_utc, updated_by
                FROM ldap_configurations WHERE id = 1;
                """, conn);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            await r.ReadAsync(ct);
            var allowed = JsonSerializer.Deserialize<List<string>>(r.GetString(16), WebJson) ?? [];
            return new InternalLdapConfig(
                r.GetBoolean(0), r.GetString(1), r.GetInt32(2), r.GetString(3),
                r.IsDBNull(4) ? null : r.GetString(4), r.GetString(5), r.GetString(6), r.GetString(7),
                r.GetString(8), r.IsDBNull(9) ? null : r.GetString(9), r.GetString(10), r.GetString(11),
                r.GetString(12), r.GetString(13), r.GetString(14), r.GetString(15),
                allowed, r.GetInt32(17), r.GetInt32(18), r.GetInt32(19),
                r.IsDBNull(20) ? null : r.GetDateTime(20), r.IsDBNull(21) ? null : r.GetString(21),
                r.GetDateTime(22), r.IsDBNull(23) ? null : r.GetString(23));
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    private LdapConfigDto ToPublicLdapConfig(InternalLdapConfig c) => new(
        c.Enabled, c.Host, c.Port, c.SecurityMode, !string.IsNullOrWhiteSpace(c.TrustedCaPem),
        c.BaseDn, c.UserSearchBase, c.GroupSearchBase, c.BindDn,
        !string.IsNullOrWhiteSpace(c.BindSecretProtected),
        secretProtector.DescribeRedacted(c.BindSecretProtected),
        c.UserSearchFilter, c.GroupSearchFilter, c.UsernameAttribute, c.DisplayNameAttribute,
        c.EmailAttribute, c.GroupMembershipAttribute, c.AllowedGroups,
        c.ConnectTimeoutSeconds, c.SearchTimeoutSeconds, c.SyncIntervalMinutes,
        c.LastSyncAtUtc, c.LastSyncStatus, c.UpdatedAtUtc, c.UpdatedBy);

    private static LdapConnectionSettings ToConnectionSettings(InternalLdapConfig c) => new(
        c.Host, c.Port, c.SecurityMode, c.TrustedCaPem, c.ConnectTimeoutSeconds, c.SearchTimeoutSeconds);

    private async Task<IReadOnlyList<LdapGroupRoleMappingDto>> LoadRoleMappingsInternalAsync(CancellationToken ct)
    {
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            var items = new List<LdapGroupRoleMappingDto>();
            await using var cmd = new NpgsqlCommand(
                """
                SELECT id, group_identifier, system_role, workspace_key, workspace_role, clearance,
                       can_reveal_sensitive, can_read_audit, can_export_sensitive, created_at_utc
                FROM ldap_group_role_mappings
                ORDER BY group_identifier ASC, workspace_key ASC;
                """, conn);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                items.Add(new LdapGroupRoleMappingDto(
                    r.GetGuid(0), r.GetString(1), r.GetString(2), r.GetString(3),
                    r.GetString(4), r.GetString(5), r.GetBoolean(6), r.GetBoolean(7),
                    r.GetBoolean(8), r.GetDateTime(9)));
            }
            return items;
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync();
        }
    }

    private static bool IsAllowedByGroups(IReadOnlyList<string> userGroups, IReadOnlyList<string> allowedGroups)
    {
        if (allowedGroups.Count == 0) return true;
        return userGroups.Any(ug =>
            allowedGroups.Any(ag =>
                string.Equals(ug, ag, StringComparison.OrdinalIgnoreCase)
                || string.Equals(ExtractCnFromDn(ug), ExtractCnFromDn(ag), StringComparison.OrdinalIgnoreCase)));
    }

    private static string ResolveSystemRoleFromMappings(
        IReadOnlyList<string> userGroups,
        IReadOnlyList<LdapGroupRoleMappingDto> mappings)
    {
        var roleRank = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Viewer"] = 0,
            ["InfrastructureEngineer"] = 1,
            ["InfrastructureArchitect"] = 2,
            ["SecurityReviewer"] = 3,
            ["IntegrationAdministrator"] = 4,
            ["SystemAdministrator"] = 5,
        };

        var bestRole = "Viewer";
        var bestRank = 0;

        foreach (var m in mappings)
        {
            var matched = userGroups.Any(ug =>
                string.Equals(ug, m.GroupIdentifier, StringComparison.OrdinalIgnoreCase)
                || string.Equals(ExtractCnFromDn(ug), ExtractCnFromDn(m.GroupIdentifier), StringComparison.OrdinalIgnoreCase));
            if (matched && roleRank.TryGetValue(m.SystemRole, out var rank) && rank > bestRank)
            {
                bestRank = rank;
                bestRole = m.SystemRole;
            }
        }

        return bestRole;
    }

    private static string ExtractCnFromDn(string dnOrName)
    {
        var trimmed = dnOrName.Trim();
        if (!trimmed.Contains('=')) return trimmed;
        var first = trimmed.Split(',')[0].Trim();
        var idx = first.IndexOf('=');
        return idx >= 0 ? first[(idx + 1)..].Trim() : trimmed;
    }

    private static IReadOnlyList<WorkspacePermissionOverrideDto> SanitizeOverrides(
        IReadOnlyList<WorkspacePermissionOverrideDto>? raw)
    {
        if (raw is null || raw.Count == 0) return [];
        var list = new List<WorkspacePermissionOverrideDto>();
        foreach (var item in raw)
        {
            var wsKey = item.WorkspaceKey?.Trim().ToUpperInvariant() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(wsKey)) continue;
            var role = Enum.TryParse<WorkspaceRole>(item.Role, true, out var r) ? r.ToString() : nameof(WorkspaceRole.Viewer);
            var clearance = Enum.TryParse<DataClassification>(item.Clearance, true, out var c) ? c.ToString() : nameof(DataClassification.Internal);
            list.Add(new WorkspacePermissionOverrideDto(wsKey, role, clearance));
        }
        return list;
    }

    private static ManagedUserDto ReadManagedUser(NpgsqlDataReader r)
    {
        var groups = JsonSerializer.Deserialize<List<string>>(r.GetString(9), WebJson) ?? [];
        var overrides = JsonSerializer.Deserialize<List<WorkspacePermissionOverrideDto>>(r.GetString(10), WebJson) ?? [];
        return new ManagedUserDto(
            r.GetGuid(0),
            r.GetString(1),
            r.GetString(2),
            r.GetString(3),
            r.GetString(4),
            r.GetString(5),
            r.IsDBNull(6) ? null : r.GetString(6),
            r.GetBoolean(7),
            r.GetBoolean(8),
            groups,
            overrides,
            r.GetDateTime(11),
            r.IsDBNull(12) ? null : r.GetDateTime(12));
    }

    private async Task WriteAuditAsync(
        string actorId,
        string action,
        string targetType,
        Guid? targetId,
        string outcome,
        string details,
        string correlationId,
        string authScheme,
        CancellationToken ct)
    {
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = actorId,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            Outcome = outcome,
            DetailsRedacted = details,
            CorrelationId = correlationId,
            AuthScheme = authScheme,
            OccurredAtUtc = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(ct);
    }
}
