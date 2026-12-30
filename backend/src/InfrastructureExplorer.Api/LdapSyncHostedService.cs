using InfrastructureExplorer.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace InfrastructureExplorer.Api;

/// <summary>
/// Periodic background worker that executes scheduled LDAP user synchronizations
/// when LDAP is enabled and sync_interval_minutes > 0. Failures are isolated and
/// never impact Infrastructure Explorer availability.
/// </summary>
public sealed class LdapSyncHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<LdapSyncHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Delay initial check slightly so startup migrations finish first.
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var svc = scope.ServiceProvider.GetRequiredService<UserAndAuthAdminService>();
                if (await svc.ShouldRunScheduledSyncAsync(stoppingToken))
                {
                    await svc.SyncUsersAsync(
                        actorId: "system:ldap-scheduler",
                        triggerMode: "Scheduled",
                        correlationId: Guid.NewGuid().ToString("N")[..16],
                        requireAdminCheck: false,
                        actor: null,
                        ct: stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Scheduled LDAP sync check skipped.");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
