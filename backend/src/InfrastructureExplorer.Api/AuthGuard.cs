using InfrastructureExplorer.Domain;
using InfrastructureExplorer.Infrastructure;

namespace InfrastructureExplorer.Api;

public sealed class AuthOptions
{
    public bool EnableSyntheticDevAuth { get; set; } = false;
    public string? OidcAuthority { get; set; }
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

        if (!environment.IsDevelopment() && string.IsNullOrWhiteSpace(options.OidcAuthority))
        {
            throw new InvalidOperationException(
                "SECURITY_GUARD: Corporate OIDC authority (Auth:OidcAuthority) is required outside the Development environment.");
        }
    }
}

public sealed class RequestUserAccessor
{
    public UserContext? CurrentUser { get; set; }
}

public sealed class SyntheticDevAuthMiddleware(RequestDelegate next, IHostEnvironment env, AuthOptions authOptions)
{
    public const string DevUserHeader = "X-Dev-User";

    public async Task InvokeAsync(HttpContext context, RequestUserAccessor accessor)
    {
        if (context.Request.Path.StartsWithSegments("/api/v1"))
        {
            context.Response.Headers.CacheControl = "no-store";
        }

        // Health and dev-identity discovery endpoints do not require X-Dev-User.
        if (context.Request.Path.Equals("/health", StringComparison.OrdinalIgnoreCase)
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

        if (env.IsDevelopment() && authOptions.EnableSyntheticDevAuth)
        {
            var header = context.Request.Headers[DevUserHeader].FirstOrDefault();
            var user = SyntheticIdentities.Resolve(header);
            if (user is null)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new ApiErrorResponse(
                    "UNAUTHENTICATED",
                    $"Missing or unknown synthetic identity header '{DevUserHeader}'."));
                return;
            }

            accessor.CurrentUser = user;
            await next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new ApiErrorResponse(
            "UNAUTHENTICATED",
            "Authentication is required."));
    }
}
