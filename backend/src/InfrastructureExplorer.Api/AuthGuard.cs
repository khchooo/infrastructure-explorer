using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using InfrastructureExplorer.Domain;
using InfrastructureExplorer.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureExplorer.Api;

public sealed class OidcRoleMappingRule
{
    public string GroupOrRole { get; set; } = string.Empty;
    public string WorkspaceKey { get; set; } = string.Empty;
    public string Role { get; set; } = nameof(WorkspaceRole.Viewer);
    public string Clearance { get; set; } = nameof(DataClassification.Internal);
    public bool CanRevealSensitive { get; set; }
    public bool CanReadAudit { get; set; }
    public bool CanExportSensitive { get; set; }
}

public sealed class AuthOptions
{
    public bool EnableSyntheticDevAuth { get; set; }
    public bool EnableLocalAccounts { get; set; }
    public string? OidcAuthority { get; set; }
    public string? OidcAudience { get; set; }
    public bool OidcRequireHttpsMetadata { get; set; } = true;
    public string? OidcStaticJwksJson { get; set; }
    public int OidcClockSkewSeconds { get; set; } = 60;
    public bool RequireStepUpForReveal { get; set; }
    public int RevealSessionTtlMinutes { get; set; } = 15;
    public bool AllowSensitiveExport { get; set; }
    public List<OidcRoleMappingRule> OidcRoleMappings { get; set; } = [];
}

public static class DevAuthStartupGuard
{
    public static void ValidateOrThrow(IHostEnvironment environment, AuthOptions options)
    {
        if (options.EnableSyntheticDevAuth && !environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "SECURITY_GUARD: Auth:EnableSyntheticDevAuth cannot be enabled outside the Development environment.");
        }

        var oidcConfigured = !string.IsNullOrWhiteSpace(options.OidcAuthority);
        if (!environment.IsDevelopment() && !oidcConfigured && !options.EnableLocalAccounts)
        {
            throw new InvalidOperationException(
                "SECURITY_GUARD: Corporate OIDC authority (Auth:OidcAuthority) or Local Accounts (Auth:EnableLocalAccounts) is required outside the Development environment.");
        }

        if (!environment.IsDevelopment() && oidcConfigured && string.IsNullOrWhiteSpace(options.OidcAudience))
        {
            throw new InvalidOperationException(
                "SECURITY_GUARD: Corporate OIDC audience (Auth:OidcAudience) is required when Auth:OidcAuthority is configured.");
        }

        if (oidcConfigured && options.OidcRequireHttpsMetadata)
        {
            if (!Uri.TryCreate(options.OidcAuthority, UriKind.Absolute, out var uri)
                || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "SECURITY_GUARD: Auth:OidcAuthority must use HTTPS when OidcRequireHttpsMetadata is enabled.");
            }
        }
    }
}

public sealed class RequestUserAccessor
{
    public UserContext? CurrentUser { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
}

public sealed record ValidatedOidcClaims(
    string Subject,
    string DisplayName,
    IReadOnlyList<string> GroupsAndRoles,
    bool HasStepUpMfa);

public sealed record OidcValidationResult(
    bool IsValid,
    ValidatedOidcClaims? Claims,
    string? FailureReason);

/// <summary>
/// Standards-compliant RS256 / ES256 OIDC JWT Bearer validator built on .NET 10 cryptography
/// with zero unapproved third-party dependencies. Supports live HTTPS OIDC discovery + JWKS
/// caching and static JWKS configuration for isolated synthetic verification.
/// </summary>
public sealed class OidcBearerTokenValidator(AuthOptions options)
{
    private static readonly HttpClient DiscoveryHttp = new()
    {
        Timeout = TimeSpan.FromSeconds(5),
    };

    private static readonly HashSet<string> MfaAmrValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "mfa", "otp", "hwk", "swk", "fido", "webauthn", "rsa", "sms", "totp"
    };

    private readonly ConcurrentDictionary<string, (DateTime ExpiresUtc, JsonDocument Jwks)> _jwksCache = new();

    public async Task<OidcValidationResult> ValidateAsync(string rawJwt, DateTime utcNow, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(options.OidcAuthority))
        {
            return new OidcValidationResult(false, null, "OIDC authority is not configured.");
        }

        var parts = rawJwt.Split('.');
        if (parts.Length != 3)
        {
            return new OidcValidationResult(false, null, "Malformed JWT structure.");
        }

        byte[] headerBytes;
        byte[] payloadBytes;
        byte[] signatureBytes;
        try
        {
            headerBytes = Base64UrlDecode(parts[0]);
            payloadBytes = Base64UrlDecode(parts[1]);
            signatureBytes = Base64UrlDecode(parts[2]);
        }
        catch (FormatException)
        {
            return new OidcValidationResult(false, null, "Malformed Base64Url JWT encoding.");
        }

        using var headerDoc = JsonDocument.Parse(headerBytes);
        using var payloadDoc = JsonDocument.Parse(payloadBytes);

        var alg = headerDoc.RootElement.TryGetProperty("alg", out var algEl) ? algEl.GetString() : null;
        if (!string.Equals(alg, "RS256", StringComparison.Ordinal)
            && !string.Equals(alg, "ES256", StringComparison.Ordinal))
        {
            return new OidcValidationResult(false, null, "Unsupported or disallowed JWT signing algorithm.");
        }

        var kid = headerDoc.RootElement.TryGetProperty("kid", out var kidEl) ? kidEl.GetString() : null;
        var jwksDoc = await ResolveJwksAsync(utcNow, ct);
        if (jwksDoc is null)
        {
            return new OidcValidationResult(false, null, "Unable to retrieve OIDC signing keys.");
        }

        var signingInput = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");
        if (!VerifySignatureWithJwks(jwksDoc, alg!, kid, signingInput, signatureBytes))
        {
            return new OidcValidationResult(false, null, "Invalid JWT signature.");
        }

        var root = payloadDoc.RootElement;
        var expectedIssuer = options.OidcAuthority.TrimEnd('/');
        var tokenIssuer = root.TryGetProperty("iss", out var issEl) ? issEl.GetString()?.TrimEnd('/') : null;
        if (!string.Equals(tokenIssuer, expectedIssuer, StringComparison.Ordinal))
        {
            return new OidcValidationResult(false, null, "JWT issuer mismatch.");
        }

        if (!string.IsNullOrWhiteSpace(options.OidcAudience) && !MatchesAudience(root, options.OidcAudience.Trim()))
        {
            return new OidcValidationResult(false, null, "JWT audience mismatch.");
        }

        var skew = TimeSpan.FromSeconds(Math.Clamp(options.OidcClockSkewSeconds, 0, 300));
        var nowUnix = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
        if (!root.TryGetProperty("exp", out var expEl) || !expEl.TryGetInt64(out var exp))
        {
            return new OidcValidationResult(false, null, "JWT missing expiration claim.");
        }
        if (nowUnix > exp + (long)skew.TotalSeconds)
        {
            return new OidcValidationResult(false, null, "JWT has expired.");
        }
        if (root.TryGetProperty("nbf", out var nbfEl) && nbfEl.TryGetInt64(out var nbf)
            && nowUnix + (long)skew.TotalSeconds < nbf)
        {
            return new OidcValidationResult(false, null, "JWT is not yet valid.");
        }

        var subject = root.TryGetProperty("sub", out var subEl) ? subEl.GetString()?.Trim() : null;
        if (string.IsNullOrWhiteSpace(subject))
        {
            return new OidcValidationResult(false, null, "JWT missing subject claim.");
        }

        var displayName =
            (root.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : null)
            ?? (root.TryGetProperty("preferred_username", out var prefEl) ? prefEl.GetString() : null)
            ?? subject;

        var groups = ExtractStringList(root, "groups")
            .Concat(ExtractStringList(root, "roles"))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var amr = ExtractStringList(root, "amr");
        var hasStepUp = amr.Any(a => MfaAmrValues.Contains(a));

        return new OidcValidationResult(
            true,
            new ValidatedOidcClaims(subject, displayName.Trim(), groups, hasStepUp),
            null);
    }

    private async Task<JsonDocument?> ResolveJwksAsync(DateTime utcNow, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(options.OidcStaticJwksJson))
        {
            try
            {
                return JsonDocument.Parse(options.OidcStaticJwksJson);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        var authority = options.OidcAuthority!.TrimEnd('/');
        if (_jwksCache.TryGetValue(authority, out var cached) && cached.ExpiresUtc > utcNow)
        {
            return cached.Jwks;
        }

        if (!Uri.TryCreate(authority, UriKind.Absolute, out var authorityUri)
            || (options.OidcRequireHttpsMetadata
                && !string.Equals(authorityUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        try
        {
            var discoveryUrl = $"{authority}/.well-known/openid-configuration";
            using var discoveryResp = await DiscoveryHttp.GetAsync(discoveryUrl, ct);
            if (!discoveryResp.IsSuccessStatusCode)
            {
                return null;
            }

            using var discoveryDoc = JsonDocument.Parse(await discoveryResp.Content.ReadAsStringAsync(ct));
            var jwksUriRaw = discoveryDoc.RootElement.TryGetProperty("jwks_uri", out var jwksEl) ? jwksEl.GetString() : null;
            if (!Uri.TryCreate(jwksUriRaw, UriKind.Absolute, out var jwksUri)
                || !string.Equals(jwksUri.Host, authorityUri.Host, StringComparison.OrdinalIgnoreCase)
                || (options.OidcRequireHttpsMetadata
                    && !string.Equals(jwksUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
            {
                // SSRF guard: jwks_uri must remain on the configured OIDC authority host and HTTPS.
                return null;
            }

            using var jwksResp = await DiscoveryHttp.GetAsync(jwksUri, ct);
            if (!jwksResp.IsSuccessStatusCode)
            {
                return null;
            }

            var jwksDoc = JsonDocument.Parse(await jwksResp.Content.ReadAsStringAsync(ct));
            _jwksCache[authority] = (utcNow.AddMinutes(10), jwksDoc);
            return jwksDoc;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool VerifySignatureWithJwks(
        JsonDocument jwksDoc, string alg, string? kid, byte[] signingInput, byte[] signature)
    {
        if (!jwksDoc.RootElement.TryGetProperty("keys", out var keys) || keys.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (var key in keys.EnumerateArray())
        {
            var keyKid = key.TryGetProperty("kid", out var kidEl) ? kidEl.GetString() : null;
            if (!string.IsNullOrWhiteSpace(kid) && !string.Equals(kid, keyKid, StringComparison.Ordinal))
            {
                continue;
            }

            var kty = key.TryGetProperty("kty", out var ktyEl) ? ktyEl.GetString() : null;
            if (alg == "RS256" && string.Equals(kty, "RSA", StringComparison.Ordinal))
            {
                var n = key.TryGetProperty("n", out var nEl) ? nEl.GetString() : null;
                var e = key.TryGetProperty("e", out var eEl) ? eEl.GetString() : null;
                if (string.IsNullOrWhiteSpace(n) || string.IsNullOrWhiteSpace(e))
                {
                    continue;
                }

                using var rsa = RSA.Create();
                rsa.ImportParameters(new RSAParameters
                {
                    Modulus = Base64UrlDecode(n),
                    Exponent = Base64UrlDecode(e),
                });
                if (rsa.VerifyData(signingInput, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                {
                    return true;
                }
            }
            else if (alg == "ES256" && string.Equals(kty, "EC", StringComparison.Ordinal))
            {
                var x = key.TryGetProperty("x", out var xEl) ? xEl.GetString() : null;
                var y = key.TryGetProperty("y", out var yEl) ? yEl.GetString() : null;
                if (string.IsNullOrWhiteSpace(x) || string.IsNullOrWhiteSpace(y))
                {
                    continue;
                }

                using var ecdsa = ECDsa.Create(new ECParameters
                {
                    Curve = ECCurve.NamedCurves.nistP256,
                    Q = new ECPoint { X = Base64UrlDecode(x), Y = Base64UrlDecode(y) }
                });
                if (ecdsa.VerifyData(signingInput, signature, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool MatchesAudience(JsonElement root, string expectedAudience)
    {
        if (!root.TryGetProperty("aud", out var audEl))
        {
            return false;
        }

        if (audEl.ValueKind == JsonValueKind.String)
        {
            return string.Equals(audEl.GetString(), expectedAudience, StringComparison.Ordinal);
        }

        if (audEl.ValueKind == JsonValueKind.Array)
        {
            return audEl.EnumerateArray()
                .Any(item => item.ValueKind == JsonValueKind.String
                    && string.Equals(item.GetString(), expectedAudience, StringComparison.Ordinal));
        }

        return false;
    }

    private static IEnumerable<string> ExtractStringList(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var el))
        {
            yield break;
        }

        if (el.ValueKind == JsonValueKind.String)
        {
            var val = el.GetString();
            if (!string.IsNullOrWhiteSpace(val))
            {
                yield return val;
            }
        }
        else if (el.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in el.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    var val = item.GetString();
                    if (!string.IsNullOrWhiteSpace(val))
                    {
                        yield return val;
                    }
                }
            }
        }
    }

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
            case 1: throw new FormatException("Invalid Base64Url length.");
        }
        return Convert.FromBase64String(padded);
    }
}

public sealed class OidcClaimsUserMapper(AuthOptions options)
{
    public async Task<UserContext> MapToUserContextAsync(
        ValidatedOidcClaims claims,
        ExplorerDbContext db,
        CancellationToken ct)
    {
        var matchedRules = options.OidcRoleMappings
            .Where(r => !string.IsNullOrWhiteSpace(r.GroupOrRole)
                && claims.GroupsAndRoles.Contains(r.GroupOrRole, StringComparer.OrdinalIgnoreCase))
            .ToList();

        var workspaces = await db.Workspaces.AsNoTracking()
            .ToDictionaryAsync(w => w.Key, StringComparer.OrdinalIgnoreCase, ct);

        var grantsByWorkspace = new Dictionary<Guid, WorkspaceGrant>();
        var canReveal = false;
        var canReadAudit = false;
        var canExportSensitive = false;

        foreach (var rule in matchedRules)
        {
            if (rule.CanRevealSensitive) canReveal = true;
            if (rule.CanReadAudit) canReadAudit = true;
            if (rule.CanExportSensitive) canExportSensitive = true;

            if (string.IsNullOrWhiteSpace(rule.WorkspaceKey)
                || !workspaces.TryGetValue(rule.WorkspaceKey.Trim(), out var ws))
            {
                continue;
            }

            if (!Enum.TryParse<WorkspaceRole>(rule.Role, ignoreCase: true, out var parsedRole))
            {
                parsedRole = WorkspaceRole.Viewer;
            }
            if (!Enum.TryParse<DataClassification>(rule.Clearance, ignoreCase: true, out var parsedClearance))
            {
                parsedClearance = DataClassification.Internal;
            }

            if (grantsByWorkspace.TryGetValue(ws.Id, out var existing))
            {
                grantsByWorkspace[ws.Id] = existing with
                {
                    Role = parsedRole > existing.Role ? parsedRole : existing.Role,
                    Clearance = parsedClearance > existing.Clearance ? parsedClearance : existing.Clearance,
                };
            }
            else
            {
                grantsByWorkspace[ws.Id] = new WorkspaceGrant(ws.Id, ws.Key, parsedRole, parsedClearance);
            }
        }

        return new UserContext(
            UserId: claims.Subject,
            DisplayName: claims.DisplayName,
            Title: "Corporate OIDC Identity",
            CanRevealSensitive: canReveal,
            WorkspaceGrants: grantsByWorkspace.Values.ToList(),
            CanReadAudit: canReadAudit,
            CanExportSensitive: options.AllowSensitiveExport && canExportSensitive,
            HasStepUpMfa: claims.HasStepUpMfa,
            AuthScheme: "OIDC");
    }
}

public sealed partial class SecurityHeadersAndCorrelationMiddleware(RequestDelegate next)
{
    public const string CorrelationHeader = "X-Correlation-Id";

    [GeneratedRegex(@"^[A-Za-z0-9\-_\.]{6,64}$", RegexOptions.CultureInvariant)]
    private static partial Regex SafeCorrelationRegex();

    public async Task InvokeAsync(HttpContext context, RequestUserAccessor accessor)
    {
        var incoming = context.Request.Headers[CorrelationHeader].FirstOrDefault()?.Trim();
        var correlationId = !string.IsNullOrWhiteSpace(incoming) && SafeCorrelationRegex().IsMatch(incoming)
            ? incoming
            : Guid.NewGuid().ToString("N")[..16];

        accessor.CorrelationId = correlationId;
        context.TraceIdentifier = correlationId;

        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers[CorrelationHeader] = correlationId;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
            if (context.Request.Path.StartsWithSegments("/api/v1"))
            {
                headers.CacheControl = "no-store";
                headers["Pragma"] = "no-cache";
                headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
            }
            return Task.CompletedTask;
        });

        await next(context);
    }
}

public sealed class SyntheticDevAuthMiddleware(
    RequestDelegate next,
    IHostEnvironment env,
    AuthOptions authOptions,
    OidcBearerTokenValidator oidcValidator,
    OidcClaimsUserMapper oidcMapper)
{
    public const string DevUserHeader = "X-Dev-User";

    public async Task InvokeAsync(
        HttpContext context,
        RequestUserAccessor accessor,
        ExplorerDbContext db,
        SetupAndLocalAuthService setupAuth)
    {
        if (context.Request.Path.StartsWithSegments("/api/v1"))
        {
            context.Response.Headers.CacheControl = "no-store";
        }

        // Health, auth-config, initial setup, local login, and dev-identity discovery endpoints do not require prior authentication.
        if (context.Request.Path.Equals("/health", StringComparison.OrdinalIgnoreCase)
            || context.Request.Path.Equals("/health/ready", StringComparison.OrdinalIgnoreCase)
            || context.Request.Path.Equals("/api/v1/auth/config", StringComparison.OrdinalIgnoreCase)
            || context.Request.Path.Equals("/api/v1/auth/login", StringComparison.OrdinalIgnoreCase)
            || context.Request.Path.Equals("/api/v1/setup/status", StringComparison.OrdinalIgnoreCase)
            || context.Request.Path.Equals("/api/v1/setup/complete", StringComparison.OrdinalIgnoreCase)
            || (env.IsDevelopment() && authOptions.EnableSyntheticDevAuth
                && context.Request.Path.Equals("/api/v1/dev/identities", StringComparison.OrdinalIgnoreCase)))
        {
            await next(context);
            return;
        }

        if (!context.Request.Path.StartsWithSegments("/api/v1"))
        {
            await next(context);
            return;
        }

        // 1. Bearer token path: LocalAuth revocable session token OR Corporate OIDC JWT.
        var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(authHeader)
            && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var rawToken = authHeader["Bearer ".Length..].Trim();

            if (rawToken.StartsWith(SetupAndLocalAuthService.SessionTokenPrefix, StringComparison.Ordinal))
            {
                if (!authOptions.EnableLocalAccounts)
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsJsonAsync(new ApiErrorResponse(
                        "LOCAL_AUTH_DISABLED",
                        "Local account authentication is disabled.",
                        accessor.CorrelationId));
                    return;
                }

                var localUser = await setupAuth.ResolveSessionUserAsync(rawToken, context.RequestAborted);
                if (localUser is null)
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsJsonAsync(new ApiErrorResponse(
                        "LOCAL_SESSION_INVALID",
                        "Local session is invalid, expired, or revoked.",
                        accessor.CorrelationId));
                    return;
                }

                accessor.CurrentUser = localUser;
                await next(context);
                return;
            }

            var validation = await oidcValidator.ValidateAsync(rawToken, DateTime.UtcNow, context.RequestAborted);
            if (!validation.IsValid || validation.Claims is null)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new ApiErrorResponse(
                    "OIDC_TOKEN_INVALID",
                    "Bearer token validation failed.",
                    accessor.CorrelationId));
                return;
            }

            accessor.CurrentUser = await oidcMapper.MapToUserContextAsync(validation.Claims, db, context.RequestAborted);
            await next(context);
            return;
        }

        // 2. Development-only synthetic identity header (strictly impossible outside Development).
        if (env.IsDevelopment() && authOptions.EnableSyntheticDevAuth)
        {
            var header = context.Request.Headers[DevUserHeader].FirstOrDefault();
            var user = SyntheticIdentities.Resolve(header);
            if (user is null)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new ApiErrorResponse(
                    "UNAUTHENTICATED",
                    $"Missing or unknown synthetic identity header '{DevUserHeader}'.",
                    accessor.CorrelationId));
                return;
            }

            accessor.CurrentUser = user;
            await next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new ApiErrorResponse(
            "UNAUTHENTICATED",
            "Authentication is required.",
            accessor.CorrelationId));
    }
}
