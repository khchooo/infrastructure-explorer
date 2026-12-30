using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace InfrastructureExplorer.Infrastructure;

public sealed class SetupOptions
{
    public bool AutoMigrateOnStartup { get; set; } = true;
    public string? InstallToken { get; set; }
    public bool AllowDemoImport { get; set; }
    public int SessionTtlHours { get; set; } = 12;
}

public sealed record SetupStatusDto(
    bool SetupRequired,
    bool SetupCompleted,
    string OrganizationName,
    string DefaultLanguage,
    string Timezone,
    Guid? DefaultWorkspaceId,
    bool DemoImportAllowed,
    bool HasExistingCatalogData,
    DateTime? SetupCompletedAtUtc);

public sealed record CompleteSetupRequest(
    string InstallToken,
    string OrganizationName,
    string DefaultLanguage,
    string Timezone,
    string DefaultWorkspaceKey,
    string DefaultWorkspaceName,
    string AdminUsername,
    string AdminDisplayName,
    string AdminEmail,
    string AdminPassword);

public sealed record LocalLoginRequest(
    string Username,
    string Password);

public sealed record LocalAuthSessionDto(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string UserId,
    string Username,
    string DisplayName,
    string SystemRole,
    string OrganizationName,
    string DefaultLanguage,
    string Timezone);

public sealed record DemoImportResultDto(
    bool Imported,
    int WorkspaceCount,
    int ObjectCount,
    int DiagramCount,
    DateTime ImportedAtUtc);

public static partial class PasswordSecurity
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 310_000;

    [GeneratedRegex(@"^[a-zA-Z0-9._-]{3,64}$", RegexOptions.CultureInvariant)]
    private static partial Regex UsernameRegex();

    [GeneratedRegex(@"^[A-Z0-9_-]{2,32}$", RegexOptions.CultureInvariant)]
    private static partial Regex WorkspaceKeyRegex();

    public static bool IsValidUsername(string? username) =>
        !string.IsNullOrWhiteSpace(username) && UsernameRegex().IsMatch(username.Trim());

    public static bool IsValidWorkspaceKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && WorkspaceKeyRegex().IsMatch(key.Trim().ToUpperInvariant());

    public static string? ValidatePasswordStrength(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 12)
        {
            return "Password must be at least 12 characters long.";
        }

        if (password.Length > 128)
        {
            return "Password must not exceed 128 characters.";
        }

        var hasUpper = password.Any(char.IsUpper);
        var hasLower = password.Any(char.IsLower);
        var hasDigit = password.Any(char.IsDigit);
        var hasSymbol = password.Any(ch => !char.IsLetterOrDigit(ch));

        if (!hasUpper || !hasLower || !hasDigit || !hasSymbol)
        {
            return "Password must include uppercase, lowercase, numeric, and special characters.";
        }

        return null;
    }

    public static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            Iterations,
            HashAlgorithmName.SHA512,
            HashSize);
        return $"PBKDF2-SHA512${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPassword(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(storedHash))
        {
            return false;
        }

        var parts = storedHash.Split('$');
        if (parts.Length != 4 || !string.Equals(parts[0], "PBKDF2-SHA512", StringComparison.Ordinal))
        {
            return false;
        }

        if (!int.TryParse(parts[1], out var iterations) || iterations < 100_000)
        {
            return false;
        }

        byte[] salt;
        byte[] expectedHash;
        try
        {
            salt = Convert.FromBase64String(parts[2]);
            expectedHash = Convert.FromBase64String(parts[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            iterations,
            HashAlgorithmName.SHA512,
            expectedHash.Length);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }

    public static string ComputeSha256Hex(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static bool FixedTimeEqualsHex(string candidateRaw, string expectedSha256Hex)
    {
        if (string.IsNullOrWhiteSpace(candidateRaw) || string.IsNullOrWhiteSpace(expectedSha256Hex))
        {
            return false;
        }

        var candidateHex = ComputeSha256Hex(candidateRaw.Trim());
        var a = Encoding.ASCII.GetBytes(candidateHex);
        var b = Encoding.ASCII.GetBytes(expectedSha256Hex.Trim().ToLowerInvariant());
        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }

    public static string GenerateSecureToken(string prefix = "", int byteCount = 24)
    {
        var bytes = RandomNumberGenerator.GetBytes(byteCount);
        var raw = Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
        return string.IsNullOrEmpty(prefix) ? raw : $"{prefix}{raw}";
    }
}

public sealed class SetupAndLocalAuthService(
    ExplorerDbContext db,
    SetupOptions options,
    ILogger<SetupAndLocalAuthService> logger)
{
    public const long BootstrapAdvisoryLockKey = 9090041;
    public const long SetupCompleteAdvisoryLockKey = 9090042;
    public const string SessionTokenPrefix = "ie_sess_";

    private static readonly HashSet<string> SupportedLanguages = new(StringComparer.OrdinalIgnoreCase)
    {
        "en", "hy", "ru"
    };

    /// <summary>
    /// Idempotent, concurrency-safe startup bootstrap:
    /// 1. Applies EF Core migrations under a PostgreSQL advisory lock.
    /// 2. Ensures mandatory object_types & relationship_types exist (zero synthetic objects/workspaces).
    /// 3. Initializes singleton system_settings row and a one-time installation token hash when uninitialized.
    /// 4. Preserves all existing data on upgrade without overwriting or wiping.
    /// </summary>
    public async Task<string?> BootstrapSystemAsync(bool applyMigrations = true, CancellationToken ct = default)
    {
        if (applyMigrations)
        {
            await db.Database.MigrateAsync(ct);
        }

        await SyntheticSeedData.EnsureMandatoryTypesAsync(db, ct);

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            await using var tx = await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);

            await using (var lockCmd = new NpgsqlCommand("SELECT pg_advisory_xact_lock(@k)", conn, tx))
            {
                lockCmd.Parameters.AddWithValue("k", BootstrapAdvisoryLockKey);
                await lockCmd.ExecuteNonQueryAsync(ct);
            }

            await using (var insertSettings = new NpgsqlCommand(
                """
                INSERT INTO system_settings (id, organization_name, default_language, timezone, setup_completed, updated_at_utc)
                VALUES (1, '', 'en', 'UTC', false, now())
                ON CONFLICT (id) DO NOTHING;
                """, conn, tx))
            {
                await insertSettings.ExecuteNonQueryAsync(ct);
            }

            var setupCompleted = false;
            string? existingTokenHash = null;
            await using (var readSettings = new NpgsqlCommand(
                "SELECT setup_completed, install_token_hash FROM system_settings WHERE id = 1 FOR UPDATE", conn, tx))
            await using (var reader = await readSettings.ExecuteReaderAsync(ct))
            {
                if (await reader.ReadAsync(ct))
                {
                    setupCompleted = reader.GetBoolean(0);
                    existingTokenHash = reader.IsDBNull(1) ? null : reader.GetString(1);
                }
            }

            if (setupCompleted)
            {
                await tx.CommitAsync(ct);
                return null;
            }

            // If an explicit Setup:InstallToken was configured, always sync its SHA-256 hash.
            if (!string.IsNullOrWhiteSpace(options.InstallToken))
            {
                var configuredHash = PasswordSecurity.ComputeSha256Hex(options.InstallToken.Trim());
                if (!string.Equals(existingTokenHash, configuredHash, StringComparison.OrdinalIgnoreCase))
                {
                    await using var updateHash = new NpgsqlCommand(
                        "UPDATE system_settings SET install_token_hash = @h, updated_at_utc = now() WHERE id = 1 AND setup_completed = false",
                        conn, tx);
                    updateHash.Parameters.AddWithValue("h", configuredHash);
                    await updateHash.ExecuteNonQueryAsync(ct);
                }

                await tx.CommitAsync(ct);
                logger.LogInformation("Initial setup is required. Use the configured Setup:InstallToken to complete first-time setup at /setup.");
                return null;
            }

            // Otherwise generate a one-time CSPRNG token if one has not yet been generated.
            if (string.IsNullOrWhiteSpace(existingTokenHash))
            {
                var generatedToken = PasswordSecurity.GenerateSecureToken("ie_setup_", 24);
                var generatedHash = PasswordSecurity.ComputeSha256Hex(generatedToken);
                await using var saveHash = new NpgsqlCommand(
                    "UPDATE system_settings SET install_token_hash = @h, updated_at_utc = now() WHERE id = 1 AND setup_completed = false",
                    conn, tx);
                saveHash.Parameters.AddWithValue("h", generatedHash);
                await saveHash.ExecuteNonQueryAsync(ct);

                await tx.CommitAsync(ct);

                Console.WriteLine("========================================================================");
                Console.WriteLine("INFRASTRUCTURE EXPLORER — FIRST-TIME SETUP REQUIRED");
                Console.WriteLine($"One-Time Installation Token: {generatedToken}");
                Console.WriteLine("Open /setup in your browser to create the first System Administrator.");
                Console.WriteLine("This token is stored only as a SHA-256 hash and is invalidated on setup.");
                Console.WriteLine("========================================================================");
                return generatedToken;
            }

            await tx.CommitAsync(ct);
            return null;
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open)
            {
                await conn.CloseAsync();
            }
        }
    }

    public async Task<SetupStatusDto> GetSetupStatusAsync(bool isDevelopment, CancellationToken ct = default)
    {
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            await using var cmd = new NpgsqlCommand(
                """
                SELECT
                    s.setup_completed,
                    s.organization_name,
                    s.default_language,
                    s.timezone,
                    s.default_workspace_id,
                    s.setup_completed_at_utc,
                    (SELECT COUNT(*) FROM local_users WHERE system_role = 'SystemAdministrator' AND is_active = true) AS admin_count,
                    (SELECT COUNT(*) FROM catalog_objects) AS object_count
                FROM system_settings s
                WHERE s.id = 1;
                """, conn);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
            {
                return new SetupStatusDto(
                    SetupRequired: true,
                    SetupCompleted: false,
                    OrganizationName: string.Empty,
                    DefaultLanguage: "en",
                    Timezone: "UTC",
                    DefaultWorkspaceId: null,
                    DemoImportAllowed: isDevelopment || options.AllowDemoImport,
                    HasExistingCatalogData: false,
                    SetupCompletedAtUtc: null);
            }

            var setupCompleted = reader.GetBoolean(0);
            var orgName = reader.GetString(1);
            var defaultLang = reader.GetString(2);
            var timezone = reader.GetString(3);
            Guid? defaultWsId = reader.IsDBNull(4) ? null : reader.GetGuid(4);
            DateTime? completedAt = reader.IsDBNull(5) ? null : reader.GetDateTime(5);
            var adminCount = reader.GetInt64(6);
            var objectCount = reader.GetInt64(7);

            // In Development with already-seeded catalog objects, do not hijack existing dev workflows.
            var setupRequired = !setupCompleted && adminCount == 0 && !(isDevelopment && objectCount > 0);

            return new SetupStatusDto(
                SetupRequired: setupRequired,
                SetupCompleted: setupCompleted,
                OrganizationName: orgName,
                DefaultLanguage: defaultLang,
                Timezone: timezone,
                DefaultWorkspaceId: defaultWsId,
                DemoImportAllowed: isDevelopment || options.AllowDemoImport,
                HasExistingCatalogData: objectCount > 0,
                SetupCompletedAtUtc: completedAt);
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open)
            {
                await conn.CloseAsync();
            }
        }
    }

    public async Task<ServiceResult<LocalAuthSessionDto>> CompleteSetupAsync(
        CompleteSetupRequest request,
        string correlationId,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.InstallToken))
        {
            return ServiceResult<LocalAuthSessionDto>.Fail(403, "INVALID_INSTALL_TOKEN", "A valid one-time installation token is required.");
        }

        var orgName = request.OrganizationName?.Trim() ?? string.Empty;
        if (orgName.Length < 2 || orgName.Length > 160)
        {
            return ServiceResult<LocalAuthSessionDto>.Fail(422, "VALIDATION_ERROR", "Organization name must be between 2 and 160 characters.");
        }

        var lang = string.IsNullOrWhiteSpace(request.DefaultLanguage) ? "en" : request.DefaultLanguage.Trim().ToLowerInvariant();
        if (!SupportedLanguages.Contains(lang))
        {
            return ServiceResult<LocalAuthSessionDto>.Fail(422, "VALIDATION_ERROR", "Default language must be one of: en, hy, ru.");
        }

        var tz = string.IsNullOrWhiteSpace(request.Timezone) ? "UTC" : request.Timezone.Trim();
        if (tz.Length > 64)
        {
            return ServiceResult<LocalAuthSessionDto>.Fail(422, "VALIDATION_ERROR", "Timezone must not exceed 64 characters.");
        }

        var wsKey = string.IsNullOrWhiteSpace(request.DefaultWorkspaceKey) ? "CORE" : request.DefaultWorkspaceKey.Trim().ToUpperInvariant();
        var wsName = string.IsNullOrWhiteSpace(request.DefaultWorkspaceName) ? $"{orgName} Core Infrastructure" : request.DefaultWorkspaceName.Trim();
        if (!PasswordSecurity.IsValidWorkspaceKey(wsKey))
        {
            return ServiceResult<LocalAuthSessionDto>.Fail(422, "VALIDATION_ERROR", "Default workspace key must be 2-32 uppercase letters, digits, hyphens, or underscores.");
        }

        var username = request.AdminUsername?.Trim().ToLowerInvariant() ?? string.Empty;
        if (!PasswordSecurity.IsValidUsername(username))
        {
            return ServiceResult<LocalAuthSessionDto>.Fail(422, "VALIDATION_ERROR", "Administrator username must be 3-64 alphanumeric characters (._- allowed).");
        }

        var displayName = request.AdminDisplayName?.Trim() ?? string.Empty;
        if (displayName.Length < 2 || displayName.Length > 160)
        {
            return ServiceResult<LocalAuthSessionDto>.Fail(422, "VALIDATION_ERROR", "Administrator display name must be between 2 and 160 characters.");
        }

        var email = request.AdminEmail?.Trim() ?? string.Empty;
        if (email.Length > 200 || (!string.IsNullOrEmpty(email) && !email.Contains('@')))
        {
            return ServiceResult<LocalAuthSessionDto>.Fail(422, "VALIDATION_ERROR", "Administrator email format is invalid.");
        }

        var pwdError = PasswordSecurity.ValidatePasswordStrength(request.AdminPassword);
        if (pwdError is not null)
        {
            return ServiceResult<LocalAuthSessionDto>.Fail(422, "WEAK_PASSWORD", pwdError);
        }

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            await using var tx = await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);

            // Prevent concurrent or repeated setup races across multiple instances or tabs.
            await using (var lockCmd = new NpgsqlCommand("SELECT pg_advisory_xact_lock(@k)", conn, tx))
            {
                lockCmd.Parameters.AddWithValue("k", SetupCompleteAdvisoryLockKey);
                await lockCmd.ExecuteNonQueryAsync(ct);
            }

            bool setupCompleted;
            string? expectedTokenHash;
            await using (var readCmd = new NpgsqlCommand(
                "SELECT setup_completed, install_token_hash FROM system_settings WHERE id = 1 FOR UPDATE", conn, tx))
            await using (var reader = await readCmd.ExecuteReaderAsync(ct))
            {
                if (!await reader.ReadAsync(ct))
                {
                    await tx.RollbackAsync(ct);
                    return ServiceResult<LocalAuthSessionDto>.Fail(500, "SETUP_NOT_INITIALIZED", "System settings row has not been initialized.");
                }

                setupCompleted = reader.GetBoolean(0);
                expectedTokenHash = reader.IsDBNull(1) ? null : reader.GetString(1);
            }

            long existingAdmins;
            await using (var adminCountCmd = new NpgsqlCommand(
                "SELECT COUNT(*) FROM local_users WHERE system_role = 'SystemAdministrator'", conn, tx))
            {
                existingAdmins = Convert.ToInt64(await adminCountCmd.ExecuteScalarAsync(ct));
            }

            if (setupCompleted || existingAdmins > 0)
            {
                await tx.RollbackAsync(ct);
                return ServiceResult<LocalAuthSessionDto>.Fail(
                    409,
                    "SETUP_ALREADY_COMPLETED",
                    "Initial setup has already been completed and cannot be executed again.");
            }

            if (string.IsNullOrWhiteSpace(expectedTokenHash)
                || !PasswordSecurity.FixedTimeEqualsHex(request.InstallToken, expectedTokenHash))
            {
                await tx.RollbackAsync(ct);
                await WriteAuditAsync(
                    actorId: "setup-anonymous",
                    action: "COMPLETE_INITIAL_SETUP",
                    targetType: "SystemSettings",
                    targetId: null,
                    outcome: "Denied",
                    details: "Rejected initial setup attempt due to invalid one-time installation token.",
                    correlationId: correlationId,
                    authScheme: "SetupToken",
                    ct: ct);
                return ServiceResult<LocalAuthSessionDto>.Fail(403, "INVALID_INSTALL_TOKEN", "Invalid one-time installation token.");
            }

            // Ensure default workspace exists (preserve existing workspace with matching key on upgrade).
            Guid workspaceId;
            await using (var findWs = new NpgsqlCommand("SELECT \"Id\" FROM workspaces WHERE \"Key\" = @k LIMIT 1", conn, tx))
            {
                findWs.Parameters.AddWithValue("k", wsKey);
                var existingWs = await findWs.ExecuteScalarAsync(ct);
                if (existingWs is Guid foundWsId)
                {
                    workspaceId = foundWsId;
                }
                else
                {
                    workspaceId = Guid.NewGuid();
                    await using var insertWs = new NpgsqlCommand(
                        """
                        INSERT INTO workspaces ("Id", "Key", "Name", "Description", "DefaultClassification", "CreatedAtUtc")
                        VALUES (@id, @k, @n, @d, 'Internal', now());
                        """, conn, tx);
                    insertWs.Parameters.AddWithValue("id", workspaceId);
                    insertWs.Parameters.AddWithValue("k", wsKey);
                    insertWs.Parameters.AddWithValue("n", wsName);
                    insertWs.Parameters.AddWithValue("d", $"Default workspace created during initial setup for {orgName}.");
                    await insertWs.ExecuteNonQueryAsync(ct);
                }
            }

            var adminId = Guid.NewGuid();
            var passwordHash = PasswordSecurity.HashPassword(request.AdminPassword);
            var now = DateTime.UtcNow;

            await using (var insertAdmin = new NpgsqlCommand(
                """
                INSERT INTO local_users (
                    id, username, display_name, email, password_hash, system_role,
                    is_emergency_admin, is_active, created_at_utc, updated_at_utc, last_login_at_utc
                )
                VALUES (@id, @u, @dn, @em, @ph, 'SystemAdministrator', true, true, @now, @now, @now);
                """, conn, tx))
            {
                insertAdmin.Parameters.AddWithValue("id", adminId);
                insertAdmin.Parameters.AddWithValue("u", username);
                insertAdmin.Parameters.AddWithValue("dn", displayName);
                insertAdmin.Parameters.AddWithValue("em", email);
                insertAdmin.Parameters.AddWithValue("ph", passwordHash);
                insertAdmin.Parameters.AddWithValue("now", now);
                await insertAdmin.ExecuteNonQueryAsync(ct);
            }

            // Permanently invalidate the one-time installation token and mark setup complete.
            await using (var completeSettings = new NpgsqlCommand(
                """
                UPDATE system_settings
                SET organization_name = @org,
                    default_language = @lang,
                    timezone = @tz,
                    default_workspace_id = @ws,
                    setup_completed = true,
                    setup_completed_at_utc = @now,
                    setup_completed_by = @by,
                    install_token_hash = NULL,
                    updated_at_utc = @now
                WHERE id = 1;
                """, conn, tx))
            {
                completeSettings.Parameters.AddWithValue("org", orgName);
                completeSettings.Parameters.AddWithValue("lang", lang);
                completeSettings.Parameters.AddWithValue("tz", tz);
                completeSettings.Parameters.AddWithValue("ws", workspaceId);
                completeSettings.Parameters.AddWithValue("now", now);
                completeSettings.Parameters.AddWithValue("by", $"local:{username}");
                await completeSettings.ExecuteNonQueryAsync(ct);
            }

            var rawSessionToken = PasswordSecurity.GenerateSecureToken(SessionTokenPrefix, 32);
            var sessionHash = PasswordSecurity.ComputeSha256Hex(rawSessionToken);
            var ttlHours = Math.Clamp(options.SessionTtlHours, 1, 72);
            var expiresAt = now.AddHours(ttlHours);

            await using (var insertSession = new NpgsqlCommand(
                """
                INSERT INTO local_user_sessions (id, user_id, token_hash, expires_at_utc, created_at_utc)
                VALUES (@sid, @uid, @th, @exp, @now);
                """, conn, tx))
            {
                insertSession.Parameters.AddWithValue("sid", Guid.NewGuid());
                insertSession.Parameters.AddWithValue("uid", adminId);
                insertSession.Parameters.AddWithValue("th", sessionHash);
                insertSession.Parameters.AddWithValue("exp", expiresAt);
                insertSession.Parameters.AddWithValue("now", now);
                await insertSession.ExecuteNonQueryAsync(ct);
            }

            await using (var auditCmd = new NpgsqlCommand(
                """
                INSERT INTO audit_events (
                    "Id", "ActorId", "Action", "TargetType", "TargetId", "Outcome",
                    "DetailsRedacted", "CorrelationId", "AuthScheme", "OccurredAtUtc"
                )
                VALUES (@id, @actor, 'COMPLETE_INITIAL_SETUP', 'SystemSettings', @tid, 'Allowed', @det, @cid, 'LocalAuth', @now);
                """, conn, tx))
            {
                auditCmd.Parameters.AddWithValue("id", Guid.NewGuid());
                auditCmd.Parameters.AddWithValue("actor", $"local:{username}");
                auditCmd.Parameters.AddWithValue("tid", adminId);
                auditCmd.Parameters.AddWithValue("det", $"Initial setup completed for organization '{orgName}' with default workspace '{wsKey}'.");
                auditCmd.Parameters.AddWithValue("cid", correlationId);
                auditCmd.Parameters.AddWithValue("now", now);
                await auditCmd.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync(ct);

            return ServiceResult<LocalAuthSessionDto>.Created(
                new LocalAuthSessionDto(
                    AccessToken: rawSessionToken,
                    ExpiresAtUtc: expiresAt,
                    UserId: $"local:{username}",
                    Username: username,
                    DisplayName: displayName,
                    SystemRole: "SystemAdministrator",
                    OrganizationName: orgName,
                    DefaultLanguage: lang,
                    Timezone: tz));
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open)
            {
                await conn.CloseAsync();
            }
        }
    }

    public async Task<ServiceResult<LocalAuthSessionDto>> LoginAsync(
        LocalLoginRequest request,
        string correlationId,
        UserAndAuthAdminService? ldapAuthService = null,
        CancellationToken ct = default)
    {
        var username = request.Username?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(request.Password))
        {
            return ServiceResult<LocalAuthSessionDto>.Fail(401, "INVALID_CREDENTIALS", "Invalid username or password.");
        }

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            Guid userId = Guid.Empty;
            string displayName = string.Empty;
            string passwordHash = string.Empty;
            string systemRole = "Viewer";
            bool isActive = false;
            string authSource = "Local";
            bool foundUser = false;

            await using (var findUser = new NpgsqlCommand(
                """
                SELECT id, display_name, password_hash, system_role, is_active, auth_source
                FROM local_users
                WHERE username = @u
                LIMIT 1;
                """, conn))
            {
                findUser.Parameters.AddWithValue("u", username);
                await using var reader = await findUser.ExecuteReaderAsync(ct);
                if (await reader.ReadAsync(ct))
                {
                    foundUser = true;
                    userId = reader.GetGuid(0);
                    displayName = reader.GetString(1);
                    passwordHash = reader.GetString(2);
                    systemRole = reader.GetString(3);
                    isActive = reader.GetBoolean(4);
                    authSource = reader.GetString(5);
                }
            }

            if (foundUser && string.Equals(authSource, "Local", StringComparison.OrdinalIgnoreCase))
            {
                if (!isActive || !PasswordSecurity.VerifyPassword(request.Password, passwordHash))
                {
                    await WriteAuditAsync(
                        $"local:{username}", "LOCAL_LOGIN", "LocalUser", userId, "Denied",
                        isActive ? "Local login failed: invalid password." : "Local login failed: account is disabled.",
                        correlationId, "LocalAuth", ct);
                    return ServiceResult<LocalAuthSessionDto>.Fail(401, "INVALID_CREDENTIALS", "Invalid username or password.");
                }
            }
            else
            {
                // Either an existing LDAP user or a new Active Directory user authenticating for the first time.
                if (ldapAuthService is null)
                {
                    await WriteAuditAsync(
                        $"local:{username}", "LOCAL_LOGIN", "LocalUser", foundUser ? userId : null, "Denied",
                        "Login failed: unknown local account.", correlationId, "LocalAuth", ct);
                    return ServiceResult<LocalAuthSessionDto>.Fail(401, "INVALID_CREDENTIALS", "Invalid username or password.");
                }

                var (ok, errCode, errMsg, principal) = await ldapAuthService.AuthenticateLdapUserAsync(
                    username, request.Password, correlationId, ct);
                if (!ok || principal is null)
                {
                    var statusCode = errCode is "LDAP_GROUP_FORBIDDEN" or "ACCOUNT_DISABLED" ? 403 : 401;
                    return ServiceResult<LocalAuthSessionDto>.Fail(
                        statusCode,
                        errCode ?? "INVALID_CREDENTIALS",
                        errMsg ?? "Invalid username or password.");
                }

                userId = principal.UserId;
                displayName = principal.DisplayName;
                systemRole = principal.SystemRole;
                authSource = "LDAP";
            }

            var now = DateTime.UtcNow;
            var rawToken = PasswordSecurity.GenerateSecureToken(SessionTokenPrefix, 32);
            var tokenHash = PasswordSecurity.ComputeSha256Hex(rawToken);
            var ttlHours = Math.Clamp(options.SessionTtlHours, 1, 72);
            var expiresAt = now.AddHours(ttlHours);

            await using (var createSess = new NpgsqlCommand(
                """
                INSERT INTO local_user_sessions (id, user_id, token_hash, expires_at_utc, created_at_utc)
                VALUES (@sid, @uid, @th, @exp, @now);
                UPDATE local_users SET last_login_at_utc = @now, updated_at_utc = @now WHERE id = @uid;
                """, conn))
            {
                createSess.Parameters.AddWithValue("sid", Guid.NewGuid());
                createSess.Parameters.AddWithValue("uid", userId);
                createSess.Parameters.AddWithValue("th", tokenHash);
                createSess.Parameters.AddWithValue("exp", expiresAt);
                createSess.Parameters.AddWithValue("now", now);
                await createSess.ExecuteNonQueryAsync(ct);
            }

            var orgName = string.Empty;
            var defaultLang = "en";
            var timezone = "UTC";
            await using (var readSettings = new NpgsqlCommand(
                "SELECT organization_name, default_language, timezone FROM system_settings WHERE id = 1", conn))
            await using (var sr = await readSettings.ExecuteReaderAsync(ct))
            {
                if (await sr.ReadAsync(ct))
                {
                    orgName = sr.GetString(0);
                    defaultLang = sr.GetString(1);
                    timezone = sr.GetString(2);
                }
            }

            var principalPrefix = string.Equals(authSource, "LDAP", StringComparison.OrdinalIgnoreCase) ? "ldap" : "local";
            var scheme = string.Equals(authSource, "LDAP", StringComparison.OrdinalIgnoreCase) ? "LDAP" : "LocalAuth";
            var action = string.Equals(authSource, "LDAP", StringComparison.OrdinalIgnoreCase) ? "LDAP_LOGIN" : "LOCAL_LOGIN";

            await WriteAuditAsync(
                $"{principalPrefix}:{username}", action, "LocalUser", userId, "Allowed",
                $"{scheme} authentication succeeded for role '{systemRole}'.", correlationId, scheme, ct);

            return ServiceResult<LocalAuthSessionDto>.Ok(new LocalAuthSessionDto(
                AccessToken: rawToken,
                ExpiresAtUtc: expiresAt,
                UserId: $"{principalPrefix}:{username}",
                Username: username,
                DisplayName: displayName,
                SystemRole: systemRole,
                OrganizationName: orgName,
                DefaultLanguage: defaultLang,
                Timezone: timezone));
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open)
            {
                await conn.CloseAsync();
            }
        }
    }

    public async Task LogoutAsync(string? rawToken, UserContext? user, string correlationId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return;
        }

        var tokenHash = PasswordSecurity.ComputeSha256Hex(rawToken.Trim());
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            await using var cmd = new NpgsqlCommand(
                "UPDATE local_user_sessions SET revoked_at_utc = now() WHERE token_hash = @th AND revoked_at_utc IS NULL",
                conn);
            cmd.Parameters.AddWithValue("th", tokenHash);
            await cmd.ExecuteNonQueryAsync(ct);

            await WriteAuditAsync(
                user?.UserId ?? "local:unknown", "LOCAL_LOGOUT", "LocalSession", null, "Allowed",
                "Local session revoked.", correlationId, "LocalAuth", ct);
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open)
            {
                await conn.CloseAsync();
            }
        }
    }

    public async Task<UserContext?> ResolveSessionUserAsync(string rawToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawToken)
            || !rawToken.StartsWith(SessionTokenPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var tokenHash = PasswordSecurity.ComputeSha256Hex(rawToken.Trim());
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            string username;
            string displayName;
            string systemRole;
            bool isEmergencyAdmin;

            await using (var cmd = new NpgsqlCommand(
                """
                SELECT u.username, u.display_name, u.system_role, u.is_emergency_admin
                FROM local_user_sessions s
                JOIN local_users u ON u.id = s.user_id
                WHERE s.token_hash = @th
                  AND s.revoked_at_utc IS NULL
                  AND s.expires_at_utc > now()
                  AND u.is_active = true
                LIMIT 1;
                """, conn))
            {
                cmd.Parameters.AddWithValue("th", tokenHash);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                if (!await reader.ReadAsync(ct))
                {
                    return null;
                }

                username = reader.GetString(0);
                displayName = reader.GetString(1);
                systemRole = reader.GetString(2);
                isEmergencyAdmin = reader.GetBoolean(3);
            }

            var workspaces = await db.Workspaces.AsNoTracking()
                .OrderBy(w => w.Key)
                .ToListAsync(ct);

            var (wsRole, clearance, canReveal, canReadAudit, canExportSensitive) = MapSystemRolePermissions(systemRole);
            var grants = workspaces
                .Select(w => new WorkspaceGrant(w.Id, w.Key, wsRole, clearance))
                .ToList();

            var title = isEmergencyAdmin ? $"{systemRole} (Emergency Admin)" : systemRole;
            return new UserContext(
                UserId: $"local:{username}",
                DisplayName: displayName,
                Title: title,
                CanRevealSensitive: canReveal,
                WorkspaceGrants: grants,
                CanReadAudit: canReadAudit,
                CanExportSensitive: canExportSensitive,
                HasStepUpMfa: false,
                AuthScheme: "LocalAuth");
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open)
            {
                await conn.CloseAsync();
            }
        }
    }

    public async Task<ServiceResult<DemoImportResultDto>> ImportDemoDataAsync(
        UserContext user,
        bool isDevelopment,
        JiraIntegrationOptions jiraOptions,
        LiveStatusOptions liveOptions,
        string correlationId,
        CancellationToken ct = default)
    {
        if (!isDevelopment && !options.AllowDemoImport)
        {
            return ServiceResult<DemoImportResultDto>.Fail(
                403,
                "DEMO_IMPORT_DISABLED",
                "Optional demonstration-data import is disabled in this environment (set Setup:AllowDemoImport=true to allow).");
        }

        if (!user.IsAnyWorkspaceAdmin)
        {
            return ServiceResult<DemoImportResultDto>.Fail(
                403,
                "FORBIDDEN",
                "Only an authorized administrator can import demonstration data.");
        }

        await SyntheticSeedData.SeedAsync(db, ct);
        await SyntheticSeedData.SeedEnterpriseAiAgentReferenceAsync(db, ct);
        await SyntheticSeedData.SeedPublishedWalkthroughDiagramsAsync(db, ct);
        await SyntheticSeedData.SeedPortfolioDomainsAsync(db, ct);
        await M5cExpandedPortfolioSeed.SeedAsync(db, ct);
        await JiraIntegrationService.SeedBaselineFixturesAsync(db, jiraOptions, ct);
        await LiveStatusService.SeedBaselineMappingsAsync(db, liveOptions, ct);
        await SimulationPresentationService.SeedBaselineM9Async(db, ct);

        var wsCount = await db.Workspaces.CountAsync(ct);
        var objCount = await db.CatalogObjects.CountAsync(ct);
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        int diagramCount;
        try
        {
            await using var countDiag = new NpgsqlCommand("SELECT COUNT(*) FROM builder_diagrams", conn);
            diagramCount = Convert.ToInt32(await countDiag.ExecuteScalarAsync(ct));
        }
        finally
        {
            if (shouldClose && conn.State == ConnectionState.Open)
            {
                await conn.CloseAsync();
            }
        }

        await WriteAuditAsync(
            user.UserId,
            "IMPORT_DEMO_DATA",
            "SystemSettings",
            null,
            "Allowed",
            $"Imported isolated synthetic demonstration dataset ({wsCount} workspaces, {objCount} objects, {diagramCount} diagrams).",
            correlationId,
            user.AuthScheme,
            ct);

        return ServiceResult<DemoImportResultDto>.Ok(new DemoImportResultDto(
            Imported: true,
            WorkspaceCount: wsCount,
            ObjectCount: objCount,
            DiagramCount: diagramCount,
            ImportedAtUtc: DateTime.UtcNow));
    }

    private static (WorkspaceRole Role, DataClassification Clearance, bool CanReveal, bool CanReadAudit, bool CanExportSensitive)
        MapSystemRolePermissions(string systemRole) => systemRole switch
        {
            "SystemAdministrator" => (WorkspaceRole.Admin, DataClassification.HighlyRestricted, true, true, true),
            "InfrastructureArchitect" => (WorkspaceRole.Editor, DataClassification.Restricted, true, false, false),
            "InfrastructureEngineer" => (WorkspaceRole.Editor, DataClassification.Internal, false, false, false),
            "IntegrationAdministrator" => (WorkspaceRole.Admin, DataClassification.Restricted, false, true, false),
            "SecurityReviewer" => (WorkspaceRole.Viewer, DataClassification.HighlyRestricted, true, true, false),
            _ => (WorkspaceRole.Viewer, DataClassification.Internal, false, false, false),
        };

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
