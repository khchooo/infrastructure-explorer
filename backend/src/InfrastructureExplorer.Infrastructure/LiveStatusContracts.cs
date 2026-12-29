namespace InfrastructureExplorer.Infrastructure;

public sealed class LiveStatusOptions
{
    public bool Enabled { get; set; } = true;
    public string ConnectorMode { get; set; } = "SyntheticFixture";
    public string SourceName { get; set; } = "Synthetic Monitoring API (Bambuchabank)";
    public int DefaultFreshnessTtlSeconds { get; set; } = 300;
    public bool SimulateOutage { get; set; }
}

/// <summary>
/// Normalized Live Status states. Never defaults to Healthy; Unknown covers stale/unavailable/errored checks,
/// and Unmonitored covers canonical objects with no mapped monitoring check.
/// </summary>
public enum NormalizedLiveStatus
{
    Unmonitored = 0,
    Unknown = 1,
    Operational = 2,
    Maintenance = 3,
    Degraded = 4,
    Unavailable = 5,
}

public sealed record MonitoringCheckObservation(
    string ExternalCheckId,
    string RawState,
    DateTime ObservedAtUtc,
    string Summary);

public sealed record MonitoringAdapterBatchResult(
    string SourceName,
    DateTime FetchedAtUtc,
    bool IsAvailable,
    string ErrorMessage,
    IReadOnlyDictionary<string, MonitoringCheckObservation> ObservationsByCheckId);

public interface ILiveStatusMonitoringAdapter
{
    Task<MonitoringAdapterBatchResult> FetchChecksAsync(
        IReadOnlyCollection<string> externalCheckIds,
        string scenario,
        CancellationToken ct);
}

public sealed record MonitoringCheckMappingDto(
    Guid Id,
    Guid ObjectId,
    string ObjectKey,
    string ObjectTitle,
    string SourceName,
    string ExternalCheckId,
    string CheckDisplayName,
    int FreshnessTtlSeconds,
    bool IsEnabled,
    DateTime UpdatedAtUtc);

public sealed record UpsertMonitoringMappingRequest(
    Guid ObjectId,
    string ExternalCheckId,
    string CheckDisplayName,
    int FreshnessTtlSeconds = 300,
    string? SourceName = null);

public sealed record LiveStatusCheckEvaluationDto(
    Guid MappingId,
    string ExternalCheckId,
    string CheckDisplayName,
    string SourceName,
    string NormalizedStatus,
    string RawState,
    DateTime? ObservedAtUtc,
    DateTime FetchedAtUtc,
    int FreshnessTtlSeconds,
    int? AgeSeconds,
    bool IsStale,
    string Reason);

public sealed record ObjectLiveStatusDto(
    Guid ObjectId,
    string ObjectKey,
    string Title,
    string Category,
    string WorkspaceKey,
    string NormalizedStatus,
    bool IsStale,
    int MappedCheckCount,
    DateTime? ObservedAtUtc,
    DateTime FetchedAtUtc,
    int? FreshnessTtlSeconds,
    int? AgeSeconds,
    string SourceName,
    string Reason,
    IReadOnlyList<LiveStatusCheckEvaluationDto> Checks);

public sealed record LiveStatusSummaryDto(
    int OperationalCount,
    int DegradedCount,
    int UnavailableCount,
    int MaintenanceCount,
    int UnknownCount,
    int UnmonitoredCount);

public sealed record LiveStatusSnapshotResponseDto(
    bool Enabled,
    bool AdapterAvailable,
    string ConnectorMode,
    string SourceName,
    string ScenarioKey,
    DateTime FetchedAtUtc,
    string AdapterError,
    LiveStatusSummaryDto Summary,
    IReadOnlyList<ObjectLiveStatusDto> Items);

public sealed record LiveStatusAdapterHealthDto(
    bool Enabled,
    string ConnectorMode,
    string SourceName,
    int DefaultFreshnessTtlSeconds,
    bool ReadOnly,
    bool CanManageMappings,
    int AuthorizedMappedObjectCount);

/// <summary>
/// Pure deterministic normalizer and staleness evaluator for M7 Live Status.
/// </summary>
public static class LiveStatusNormalizer
{
    public static (NormalizedLiveStatus Status, bool IsStale, int? AgeSeconds, string Reason) EvaluateObservation(
        MonitoringCheckObservation? observation,
        bool adapterAvailable,
        string adapterError,
        DateTime fetchedAtUtc,
        int freshnessTtlSeconds)
    {
        if (!adapterAvailable)
        {
            return (
                NormalizedLiveStatus.Unknown,
                true,
                null,
                string.IsNullOrWhiteSpace(adapterError)
                    ? "Monitoring adapter unavailable; status reported as Unknown."
                    : adapterError);
        }

        if (observation is null)
        {
            return (
                NormalizedLiveStatus.Unknown,
                true,
                null,
                "Configured check returned no observation from monitoring API; status reported as Unknown.");
        }

        var ageSeconds = Math.Max(0, (int)Math.Round((fetchedAtUtc - observation.ObservedAtUtc).TotalSeconds));
        if (ageSeconds > freshnessTtlSeconds)
        {
            return (
                NormalizedLiveStatus.Unknown,
                true,
                ageSeconds,
                $"Observation expired ({ageSeconds}s old > {freshnessTtlSeconds}s TTL); stale status reported as Unknown.");
        }

        var raw = (observation.RawState ?? string.Empty).Trim().ToLowerInvariant();
        return raw switch
        {
            "operational" or "up" or "ok" => (NormalizedLiveStatus.Operational, false, ageSeconds, observation.Summary),
            "degraded" or "warning" or "warn" => (NormalizedLiveStatus.Degraded, false, ageSeconds, observation.Summary),
            "unavailable" or "down" or "critical" or "error" => (NormalizedLiveStatus.Unavailable, false, ageSeconds, observation.Summary),
            "maintenance" or "maint" => (NormalizedLiveStatus.Maintenance, false, ageSeconds, observation.Summary),
            _ => (
                NormalizedLiveStatus.Unknown,
                true,
                ageSeconds,
                $"Unrecognized monitoring state '{observation.RawState}'; status reported as Unknown."),
        };
    }

    /// <summary>
    /// Combines multiple mapped checks on a single canonical object deterministically.
    /// Worst-case precedence: Unavailable > Degraded > Unknown > Maintenance > Operational.
    /// Never masks Unknown or Unavailable behind an Operational check.
    /// </summary>
    public static NormalizedLiveStatus Aggregate(IReadOnlyList<NormalizedLiveStatus> checkStatuses)
    {
        if (checkStatuses.Count == 0)
        {
            return NormalizedLiveStatus.Unmonitored;
        }

        if (checkStatuses.Contains(NormalizedLiveStatus.Unavailable)) return NormalizedLiveStatus.Unavailable;
        if (checkStatuses.Contains(NormalizedLiveStatus.Degraded)) return NormalizedLiveStatus.Degraded;
        if (checkStatuses.Contains(NormalizedLiveStatus.Unknown)) return NormalizedLiveStatus.Unknown;
        if (checkStatuses.Contains(NormalizedLiveStatus.Maintenance)) return NormalizedLiveStatus.Maintenance;
        return NormalizedLiveStatus.Operational;
    }
}

/// <summary>
/// 100% synthetic read-only monitoring API fixture adapter for Bambuchabank.
/// Performs zero network scans, direct host probes, SSH, or live production calls.
/// </summary>
public sealed class SyntheticMonitoringFixtureAdapter(LiveStatusOptions options) : ILiveStatusMonitoringAdapter
{
    public Task<MonitoringAdapterBatchResult> FetchChecksAsync(
        IReadOnlyCollection<string> externalCheckIds,
        string scenario,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var mode = string.IsNullOrWhiteSpace(scenario) ? "baseline" : scenario.Trim().ToLowerInvariant();

        if (options.SimulateOutage || mode == "outage")
        {
            return Task.FromResult(new MonitoringAdapterBatchResult(
                options.SourceName,
                now,
                IsAvailable: false,
                ErrorMessage: "Synthetic monitoring API adapter simulated HTTP 503 timeout. Mapped objects report Unknown; Architecture Mode remains unaffected.",
                ObservationsByCheckId: new Dictionary<string, MonitoringCheckObservation>(StringComparer.OrdinalIgnoreCase)));
        }

        var allStale = mode == "all_stale";
        var fresh = allStale ? now.AddMinutes(-25) : now.AddSeconds(-42);
        var slightlyOlderFresh = allStale ? now.AddMinutes(-30) : now.AddSeconds(-95);
        var expiredStale = now.AddMinutes(-18); // > 300s TTL -> deterministic Unknown!

        var catalog = new Dictionary<string, MonitoringCheckObservation>(StringComparer.OrdinalIgnoreCase)
        {
            ["CHK-ENG-PROXY-HTTP"] = new("CHK-ENG-PROXY-HTTP", "operational", fresh, "Synthetic ingress check passed (p95 14ms)."),
            ["CHK-JIRA-NODE-01"] = new("CHK-JIRA-NODE-01", "operational", fresh, "Synthetic Jira Node 01 HTTP readiness probe OK."),
            ["CHK-JIRA-NODE-02"] = new("CHK-JIRA-NODE-02", "degraded", slightlyOlderFresh, "Synthetic Jira Node 02 elevated index queue latency."),
            ["CHK-JIRA-PG-PRIMARY"] = new("CHK-JIRA-PG-PRIMARY", "operational", fresh, "Synthetic PostgreSQL primary replication lag < 50ms."),
            ["CHK-JIRA-NFS-MOUNT"] = new("CHK-JIRA-NFS-MOUNT", "operational", expiredStale, "Last synthetic NFS telemetry packet received 18m ago."), // Intentionally stale -> Unknown!
            ["CHK-AUTH-OIDC-JWKS"] = new("CHK-AUTH-OIDC-JWKS", "operational", fresh, "Synthetic OIDC token endpoint check passed."),
            ["CHK-BACKUP-VAULT"] = new("CHK-BACKUP-VAULT", "maintenance", slightlyOlderFresh, "Scheduled synthetic archive compaction window."),
            ["CHK-DIGITAL-WEB"] = new("CHK-DIGITAL-WEB", "operational", fresh, "Synthetic digital banking edge check passed."),
            ["CHK-AI-GATEWAY"] = new("CHK-AI-GATEWAY", "degraded", slightlyOlderFresh, "Synthetic local GPU inference queue above 75%."),
            ["CHK-LEDGER-CORE-DB"] = new("CHK-LEDGER-CORE-DB", "operational", fresh, "Restricted Core Ledger synthetic DB probe passed."),
            ["CHK-PAY-SWITCH-ISO"] = new("CHK-PAY-SWITCH-ISO", "unavailable", fresh, "Synthetic ISO-20022 standby link check failed."),
        };

        var result = new Dictionary<string, MonitoringCheckObservation>(StringComparer.OrdinalIgnoreCase);
        foreach (var checkId in externalCheckIds)
        {
            if (catalog.TryGetValue(checkId, out var obs))
            {
                result[checkId] = obs;
            }
        }

        return Task.FromResult(new MonitoringAdapterBatchResult(
            options.SourceName,
            now,
            IsAvailable: true,
            ErrorMessage: string.Empty,
            ObservationsByCheckId: result));
    }
}
