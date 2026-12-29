using InfrastructureExplorer.Domain;

namespace InfrastructureExplorer.Infrastructure;

public sealed class JiraIntegrationOptions
{
    public bool Enabled { get; set; } = true;
    public string ConnectorMode { get; set; } = "SyntheticFixture";
    public string InstanceId { get; set; } = "jira-bambucha-synth";
    public string ProjectKey { get; set; } = "TDM";
    public string IssueType { get; set; } = "Technical Debt";
    public bool SimulateOutage { get; set; }
}

public sealed record JiraSyncRequest(
    string? Target = "all",
    bool DryRun = false,
    string? Scenario = "baseline");

public sealed record JiraSyncRunSummaryDto(
    Guid Id,
    string ConnectorKey,
    string InstanceId,
    string ScenarioKey,
    bool IsDryRun,
    string Status,
    int RecordsSeen,
    int RecordsUpserted,
    int RecordsUnmapped,
    int RecordsConflicted,
    string ErrorSummary,
    DateTime StartedAtUtc,
    DateTime CompletedAtUtc,
    string TriggeredBy);

public sealed record JiraConnectorHealthDto(
    string ConnectorKey,
    bool Enabled,
    string ConnectorMode,
    string InstanceId,
    string Status,
    bool IsStale,
    DateTime? LastSuccessfulSyncAtUtc,
    DateTime? LastAttemptAtUtc,
    string LastError);

public sealed record JiraIntegrationStatusDto(
    bool Enabled,
    string ConnectorMode,
    string InstanceId,
    string ProjectKey,
    string IssueType,
    bool ReadOnly,
    bool CanSync,
    JiraConnectorHealthDto AssetsConnector,
    JiraConnectorHealthDto TechDebtConnector,
    IReadOnlyList<JiraSyncRunSummaryDto> RecentRuns);

public sealed record JiraAssetMappingDto(
    Guid Id,
    string JiraInstanceId,
    string ExternalAssetId,
    string ExternalAssetKey,
    string AssetType,
    string DisplayName,
    string ExternalOwner,
    string ExternalStatus,
    Guid? CanonicalObjectId,
    string? CanonicalObjectKey,
    string? CanonicalObjectTitle,
    string? CanonicalOwnerTeam,
    string MappingStatus,
    string ConflictNotes,
    string Classification,
    DateTime SourceUpdatedAtUtc,
    DateTime LastSyncedAtUtc,
    bool IsStale,
    IReadOnlyDictionary<string, string> ExternalAttributes);

public sealed record JiraAssetsResponseDto(
    bool Enabled,
    JiraConnectorHealthDto Health,
    int MappedCount,
    int UnmappedCount,
    int ConflictCount,
    IReadOnlyList<JiraAssetMappingDto> Items);

public sealed record JiraRemediationTaskDto(
    string IssueId,
    string IssueKey,
    string Summary,
    string Status,
    bool Eligible,
    string Classification);

public sealed record JiraLinkedObjectRefDto(
    Guid ObjectId,
    string ObjectKey,
    string Title,
    string Category,
    string WorkspaceKey,
    Guid? PrimaryDiagramId,
    Guid? PrimaryReleaseId);

public sealed record JiraTechDebtItemDto(
    Guid Id,
    string JiraInstanceId,
    string JiraIssueId,
    string JiraIssueKey,
    string JiraProjectKey,
    string IssueType,
    string Summary,
    string Category,
    string Severity,
    string LifecycleStatus,
    bool IsActive,
    bool IsOverdue,
    bool IsDeferredOrAccepted,
    string BusinessImpact,
    string OwnerTeam,
    string Classification,
    DateTime? TargetDateUtc,
    DateTime? ReviewDateUtc,
    string ValidationEvidence,
    int CompletedEligibleTasks,
    int TotalEligibleTasks,
    int? ProgressPercent,
    IReadOnlyList<JiraRemediationTaskDto> RemediationTasks,
    decimal? PrincipalEstimate,
    decimal? RecurringInterest,
    decimal? CostOfDelay,
    string CostCurrency,
    string CostPeriod,
    string CostAssumptions,
    bool IsUnmapped,
    DateTime SourceCreatedAtUtc,
    DateTime SourceUpdatedAtUtc,
    DateTime LastSyncedAtUtc,
    bool IsStale,
    IReadOnlyList<JiraLinkedObjectRefDto> LinkedObjects);

public sealed record JiraTechDebtSummaryDto(
    int ActiveCount,
    int CriticalCount,
    int HighCount,
    int MediumCount,
    int LowCount,
    int OverdueCount,
    int DeferredOrAcceptedCount,
    int ResolvedCount,
    int UnmappedCount,
    decimal KnownPrincipalTotal,
    decimal KnownRecurringInterestTotal,
    int UnknownCostCount,
    string CostCurrency);

public sealed record JiraTechDebtResponseDto(
    bool Enabled,
    JiraConnectorHealthDto Health,
    JiraTechDebtSummaryDto Summary,
    IReadOnlyList<JiraTechDebtItemDto> Items);

public sealed record JiraObjectSummaryDto(
    bool Enabled,
    bool IsStale,
    DateTime? LastSuccessfulSyncAtUtc,
    IReadOnlyList<JiraAssetMappingDto> Assets,
    IReadOnlyList<JiraTechDebtItemDto> TechDebtItems);

public sealed record JiraOverlayBadgeDto(
    Guid ObjectId,
    int ActiveDebtCount,
    string HighestSeverity,
    bool IsStale);

public sealed record JiraOverlayResponseDto(
    bool Enabled,
    bool IsStale,
    DateTime? LastSuccessfulSyncAtUtc,
    IReadOnlyList<JiraOverlayBadgeDto> Badges);

public sealed record JiraSyncPreviewRowDto(
    string RecordKind,
    string ExternalId,
    string ExternalKey,
    string DisplayName,
    string Action,
    string MappingStatus,
    string Note);

public sealed record JiraSyncResultDto(
    bool Enabled,
    bool IsDryRun,
    string ScenarioKey,
    string Status,
    string Message,
    int AssetsSeen,
    int AssetsUpserted,
    int AssetsUnmapped,
    int AssetsConflicted,
    int DebtSeen,
    int DebtUpserted,
    int DebtUnmapped,
    IReadOnlyList<JiraSyncPreviewRowDto> PreviewRows);

// Fixture payloads from external read-only adapter boundary (100% synthetic Bambuchabank data)
public sealed record ExternalJiraAssetRecord(
    string ExternalAssetId,
    string ExternalAssetKey,
    string AssetType,
    string DisplayName,
    string ExternalOwner,
    string ExternalStatus,
    string? TargetObjectKey,
    Guid? WorkspaceId,
    DataClassification Classification,
    DateTime SourceUpdatedAtUtc,
    IReadOnlyDictionary<string, string> ExternalAttributes);

public sealed record ExternalJiraRemediationTask(
    string IssueId,
    string IssueKey,
    string Summary,
    string Status,
    bool Eligible,
    DataClassification Classification);

public sealed record ExternalJiraDebtRecord(
    string JiraIssueId,
    string JiraIssueKey,
    string JiraProjectKey,
    string IssueType,
    string Summary,
    string Category,
    string Severity,
    string LifecycleStatus,
    string BusinessImpact,
    string OwnerTeam,
    DataClassification Classification,
    Guid? WorkspaceId,
    DateTime? TargetDateUtc,
    DateTime? ReviewDateUtc,
    string ValidationEvidence,
    IReadOnlyList<ExternalJiraRemediationTask> RemediationTasks,
    decimal? PrincipalEstimate,
    decimal? RecurringInterest,
    decimal? CostOfDelay,
    string CostCurrency,
    string CostPeriod,
    string CostAssumptions,
    IReadOnlyList<string> TargetObjectKeys,
    DateTime SourceCreatedAtUtc,
    DateTime SourceUpdatedAtUtc);

public interface IJiraFixtureConnector
{
    Task<IReadOnlyList<ExternalJiraAssetRecord>> FetchAssetsAsync(string scenario, CancellationToken ct);
    Task<IReadOnlyList<ExternalJiraDebtRecord>> FetchTechDebtAsync(string scenario, CancellationToken ct);
}

public sealed class JiraConnectorOutageException(string message) : Exception(message);

/// <summary>
/// 100% synthetic Bambuchabank fixture connector supporting baseline, key_rename, and outage scenarios.
/// Performs zero real network calls and contains zero bank credentials, URLs, or exports.
/// </summary>
public sealed class SyntheticJiraFixtureConnector(JiraIntegrationOptions options) : IJiraFixtureConnector
{
    private static readonly DateTime BaseCreated = new(2026, 9, 15, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime BaseUpdated = new(2026, 12, 28, 14, 30, 0, DateTimeKind.Utc);

    public Task<IReadOnlyList<ExternalJiraAssetRecord>> FetchAssetsAsync(string scenario, CancellationToken ct)
    {
        if (options.SimulateOutage || string.Equals(scenario, "outage", StringComparison.OrdinalIgnoreCase))
        {
            throw new JiraConnectorOutageException(
                "Synthetic Jira Assets fixture simulated an upstream REST API timeout (HTTP 504). Previously synced mappings were preserved and marked stale.");
        }

        var renamed = string.Equals(scenario, "key_rename", StringComparison.OrdinalIgnoreCase);

        IReadOnlyList<ExternalJiraAssetRecord> records =
        [
            new(
                "JA-10001",
                renamed ? "AST-8001" : "AST-1001",
                "Application Node",
                "Jira Data Center Node 01 (CMDB)",
                "Developer Platform Team",
                "In Production (Synthetic)",
                "APP-JIRA-NODE-01",
                SyntheticSeedData.WsCoreId,
                DataClassification.Internal,
                BaseUpdated,
                new Dictionary<string, string> { ["tier"] = "Tier-2", ["os"] = "Linux 24.04 Synthetic", ["datacenter"] = "DC-SYNTH-A" }),
            new(
                "JA-10002",
                "AST-1002",
                "Database Cluster",
                "Jira Shared PostgreSQL Store (CMDB)",
                "Database Platform Team",
                "In Production (Synthetic)",
                "DB-JIRA-SHARED",
                SyntheticSeedData.WsCoreId,
                DataClassification.Internal,
                BaseUpdated,
                new Dictionary<string, string> { ["engine"] = "PostgreSQL 16", ["ha"] = "Primary/Standby", ["backupPolicy"] = "Daily-Immutable" }),
            new(
                "JA-10003",
                "AST-1003",
                "Security Service",
                "Identity Token Service (CMDB)",
                "Legacy IAM Operations", // Intentionally differs from canonical owner "Identity Platform Team" -> Conflict (never overwrites Explorer!)
                "In Production (Synthetic)",
                "SVC-AUTH-TOKEN",
                SyntheticSeedData.WsCoreId,
                DataClassification.Internal,
                BaseUpdated,
                new Dictionary<string, string> { ["tier"] = "Tier-0", ["protocol"] = "OIDC / OAuth2", ["rto"] = "15m" }),
            new(
                "JA-10004",
                "AST-1004",
                "Application Platform",
                "Bambucha Digital Banking (CMDB)",
                "Digital Channels Team",
                "In Production (Synthetic)",
                "APP-DIGITAL-BANKING",
                SyntheticSeedData.WsCoreId,
                DataClassification.Internal,
                BaseUpdated,
                new Dictionary<string, string> { ["tier"] = "Tier-1", ["channel"] = "Web & Mobile" }),
            new(
                "JA-10005",
                "AST-1005",
                "AI Platform",
                "Enterprise AI Agent Gateway (CMDB)",
                "AI Platform Team",
                "Pilot (Synthetic)",
                "APP-AI-AGENT",
                SyntheticSeedData.WsCoreId,
                DataClassification.Internal,
                BaseUpdated,
                new Dictionary<string, string> { ["tier"] = "Tier-2", ["hosting"] = "Internal GPU Pool" }),
            new(
                "JA-10006",
                "AST-1006",
                "Compute Hardware",
                "GPU Inference Server A (CMDB)",
                "AI Infrastructure Team",
                "Pilot (Synthetic)",
                "SYS-AI-GPU-A",
                SyntheticSeedData.WsCoreId,
                DataClassification.Internal,
                BaseUpdated,
                new Dictionary<string, string> { ["accelerators"] = "4x Synthetic L40S", ["rack"] = "SYNTH-R04" }),
            new(
                "JA-10007",
                "AST-1007",
                "Core Database",
                "Core Ledger PostgreSQL Cluster (CMDB)",
                "Core Data Engineering",
                "In Production (Synthetic)",
                "DB-LEDGER-CORE",
                SyntheticSeedData.WsCoreId,
                DataClassification.Restricted,
                BaseUpdated,
                new Dictionary<string, string> { ["tier"] = "Tier-0", ["encryption"] = "TDE + HSM Synthetic" }),
            new(
                "JA-10008",
                "AST-1008",
                "Payments Switch",
                "Card & Instant Payment Switch (CMDB)",
                "Payments Engineering",
                "In Production (Synthetic)",
                "APP-PAYMENT-SWITCH",
                SyntheticSeedData.WsPaymentsId,
                DataClassification.Internal,
                BaseUpdated,
                new Dictionary<string, string> { ["tier"] = "Tier-0", ["scheme"] = "ISO-20022 Synthetic" }),
            new(
                "JA-10009",
                "AST-1009",
                "Hardware Security Module",
                "Hardware Security Vault HSM (CMDB)",
                "Cryptography & IAM",
                "In Production (Synthetic)",
                "SVC-VAULT-HSM",
                SyntheticSeedData.WsSecurityId,
                DataClassification.HighlyRestricted,
                BaseUpdated,
                new Dictionary<string, string> { ["tier"] = "Tier-0", ["fips"] = "Synthetic Level-3" }),
            new(
                "JA-99001",
                "AST-9901",
                "Legacy Appliance",
                "Unmapped Synthetic Reporting Node",
                "Operations Reporting",
                "Pending Decommission",
                "APP-NONEXISTENT-LEGACY", // Intentionally unmapped -> flagged explicitly (GOV-TD-001)
                SyntheticSeedData.WsCoreId,
                DataClassification.Internal,
                BaseUpdated,
                new Dictionary<string, string> { ["reason"] = "Not yet registered in Explorer catalog" }),
        ];

        return Task.FromResult(records);
    }

    public Task<IReadOnlyList<ExternalJiraDebtRecord>> FetchTechDebtAsync(string scenario, CancellationToken ct)
    {
        if (options.SimulateOutage || string.Equals(scenario, "outage", StringComparison.OrdinalIgnoreCase))
        {
            throw new JiraConnectorOutageException(
                "Synthetic Jira Technical Debt fixture simulated an upstream REST API timeout (HTTP 504). Previously synced debt items were preserved and marked stale.");
        }

        var renamed = string.Equals(scenario, "key_rename", StringComparison.OrdinalIgnoreCase);
        var projectKey = string.IsNullOrWhiteSpace(options.ProjectKey) ? "TDM" : options.ProjectKey;
        var issueType = string.IsNullOrWhiteSpace(options.IssueType) ? "Technical Debt" : options.IssueType;

        IReadOnlyList<ExternalJiraDebtRecord> records =
        [
            new(
                "JI-10101",
                renamed ? $"{projectKey}-901" : $"{projectKey}-101",
                projectKey,
                issueType,
                "Rotate legacy RSA-2048 signing keys on Identity Token Service to ECDSA P-384",
                "Security & Cryptography",
                "Critical",
                "InProgress",
                "Shared identity provider used across 5 published domains; delayed rotation raises token-replay exposure.",
                "Identity & Access Platform",
                DataClassification.Internal,
                SyntheticSeedData.WsCoreId,
                new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc), // Overdue
                new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc),
                "Pending dual-key rollover test in synthetic staging.",
                [
                    new("JI-20101", "REM-101", "Add dual-JWKS signing support", "Done", true, DataClassification.Internal),
                    new("JI-20102", "REM-102", "Validate Digital Banking OIDC client", "Done", true, DataClassification.Internal),
                    new("JI-20103", "REM-103", "Validate Jira DC OIDC client", "InProgress", true, DataClassification.Internal),
                    new("JI-20104", "REM-104", "Cutover Payment Switch trust store", "Open", true, DataClassification.Internal),
                    new("JI-20105", "REM-105", "Decommission RSA-2048 keyslot", "Open", true, DataClassification.Internal),
                    new("JI-20106", "REM-106", "Superseded manual cert script", "Cancelled", false, DataClassification.Internal),
                ], // 2 of 5 eligible complete = 40% (GOV-TD-006)
                42000m,
                3500m,
                8000m,
                "USD",
                "Monthly",
                "Synthetic engineering estimate (6 person-weeks + dual-key ops overhead).",
                ["SVC-AUTH-TOKEN", "APP-DIGITAL-BANKING"], // Many-to-many link (GOV-TD-002)
                BaseCreated,
                BaseUpdated),
            new(
                "JI-10102",
                $"{projectKey}-102",
                projectKey,
                issueType,
                "Eliminate synchronous NFSv4 attachment lock contention across Jira DC nodes",
                "Availability & Performance",
                "High",
                "Planned",
                "Attachment bursts cause index queue spikes on Jira Node 01 and Node 02 during release cutovers.",
                "Developer Platform Team",
                DataClassification.Internal,
                SyntheticSeedData.WsCoreId,
                new DateTime(2027, 2, 28, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2027, 1, 20, 0, 0, 0, DateTimeKind.Utc),
                "Architecture review approved async object-store migration spike.",
                [
                    new("JI-20201", "REM-201", "Benchmark synthetic NFSv4 mount options", "Done", true, DataClassification.Internal),
                    new("JI-20202", "REM-202", "Decouple Lucene index flush worker", "Open", true, DataClassification.Internal),
                ],
                28000m,
                2100m,
                null,
                "USD",
                "Monthly",
                "Principal estimated from synthetic storage team sizing; cost of delay unknown.",
                ["APP-JIRA-NODE-01", "APP-JIRA-NODE-02", "STO-JIRA-SHARED-HOME"],
                BaseCreated.AddDays(3),
                BaseUpdated),
            new(
                "JI-10103",
                $"{projectKey}-103",
                projectKey,
                issueType,
                "Upgrade Jira Shared PostgreSQL connection pooler to transaction-mode multiplexing",
                "Data & Storage",
                "Medium",
                "Prioritized",
                "Session-mode pooling limits horizontal cluster scaling beyond 2 Jira nodes.",
                "Database Engineering",
                DataClassification.Internal,
                SyntheticSeedData.WsCoreId,
                new DateTime(2027, 3, 30, 0, 0, 0, DateTimeKind.Utc),
                null,
                "",
                [], // Zero eligible tasks -> progress N/A (GOV-TD-006)
                null, // Unknown cost != 0 (GOV-TD-007)
                null,
                null,
                "USD",
                "Monthly",
                "Cost estimate pending database sizing workshop.",
                ["DB-JIRA-SHARED"],
                BaseCreated.AddDays(7),
                BaseUpdated),
            new(
                "JI-10104",
                $"{projectKey}-104",
                projectKey,
                issueType,
                "Add deterministic prompt-injection regression gate to Enterprise AI Agent Guardrail",
                "AI Safety & Compliance",
                "High",
                "Validation", // All 2/2 remediation tasks Done, yet NOT auto-resolved until Jira validation completes (GOV-TD-005!)
                "Prevents policy bypasses in synthetic Enterprise AI Agent prompt orchestration.",
                "AI Architecture Team",
                DataClassification.Internal,
                SyntheticSeedData.WsCoreId,
                new DateTime(2027, 1, 10, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2027, 1, 5, 0, 0, 0, DateTimeKind.Utc),
                "Awaiting synthetic InfoSec validation sign-off before Resolved transition in Jira.",
                [
                    new("JI-20401", "REM-401", "Add synthetic red-team policy corpus", "Done", true, DataClassification.Internal),
                    new("JI-20402", "REM-402", "Wire guardrail CI threshold check", "Done", true, DataClassification.Internal),
                ],
                18500m,
                900m,
                4000m,
                "USD",
                "Monthly",
                "Synthetic AI platform validation estimate.",
                ["APP-AI-AGENT", "SVC-AI-GUARDRAIL"],
                BaseCreated.AddDays(10),
                BaseUpdated),
            new(
                "JI-10105",
                $"{projectKey}-105",
                projectKey,
                issueType,
                "Partition Core Ledger historical journal tables before Q3 synthetic volume milestone",
                "Scalability & Data",
                "Critical",
                "InProgress",
                "Unpartitioned journal table increases vacuum duration on Restricted Core Ledger cluster.",
                "Core Banking Engineering",
                DataClassification.Restricted, // Restricted issue: hidden from Viewer / Payments! (GOV-TD-009)
                SyntheticSeedData.WsCoreId,
                new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), // Overdue
                new DateTime(2027, 1, 12, 0, 0, 0, DateTimeKind.Utc),
                "Partitioning script validated on synthetic Core Ledger clone.",
                [
                    new("JI-20501", "REM-501", "Create monthly range partition template", "Done", true, DataClassification.Restricted),
                    new("JI-20502", "REM-502", "Run zero-downtime synthetic backfill", "InProgress", true, DataClassification.Restricted),
                ],
                65000m,
                5400m,
                15000m,
                "USD",
                "Monthly",
                "Restricted Core Ledger capacity estimate.",
                ["DB-LEDGER-CORE"],
                BaseCreated.AddDays(12),
                BaseUpdated),
            new(
                "JI-10106",
                $"{projectKey}-106",
                projectKey,
                issueType,
                "Dual-home ISO-20022 Payment Switch retry queue across active/standby links",
                "Resilience & DR",
                "High",
                "Deferred", // Deferred / AcceptedRisk is NOT Resolved (GOV-TD-005)
                "Single-link retry path adds manual recovery minutes during synthetic network failover.",
                "Payments Switching Team",
                DataClassification.Internal,
                SyntheticSeedData.WsPaymentsId,
                new DateTime(2027, 6, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                "Risk deferral logged in risk register until Q2 switch upgrade window.",
                [
                    new("JI-20601", "REM-601", "Draft active-active ISO retry topology", "Open", true, DataClassification.Internal),
                ],
                31000m,
                1800m,
                6000m,
                "USD",
                "Monthly",
                "Payments engineering synthetic estimate.",
                ["APP-PAYMENT-SWITCH"],
                BaseCreated.AddDays(15),
                BaseUpdated),
            new(
                "JI-10107",
                $"{projectKey}-107",
                projectKey,
                issueType,
                "Enforce HSM quorum firmware attestation across standby crypto modules",
                "Security & Cryptography",
                "Critical",
                "Assessment",
                "Highly restricted cryptographic attestation policy alignment.",
                "Security Cryptography Team",
                DataClassification.HighlyRestricted, // HighlyRestricted: only Admin/Security sees it! (GOV-TD-009)
                SyntheticSeedData.WsSecurityId,
                new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2027, 1, 18, 0, 0, 0, DateTimeKind.Utc),
                "Under security architecture assessment.",
                [
                    new("JI-20701", "REM-701", "Verify synthetic HSM attestation script", "Open", true, DataClassification.HighlyRestricted),
                ],
                52000m,
                null,
                null,
                "USD",
                "Monthly",
                "Security engineering synthetic estimate.",
                ["SVC-VAULT-HSM"],
                BaseCreated.AddDays(18),
                BaseUpdated),
            new(
                "JI-10108",
                $"{projectKey}-108",
                projectKey,
                issueType,
                "Standardize immutable backup checksum verification schedule",
                "Backup & Recovery",
                "Low",
                "Resolved",
                "Completed automated checksum verification for synthetic backup vault snapshots.",
                "Platform Infrastructure",
                DataClassification.Internal,
                SyntheticSeedData.WsCoreId,
                new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                "Validated in synthetic DR drill #2026-12; signed off in Jira.",
                [
                    new("JI-20801", "REM-801", "Enable SHA-256 vault manifest verification", "Done", true, DataClassification.Internal),
                ],
                9500m,
                0m,
                0m,
                "USD",
                "Monthly",
                "Completed synthetic remediation cost.",
                ["DB-BACKUP-VAULT"],
                BaseCreated.AddDays(2),
                BaseUpdated),
            new(
                "JI-99109",
                $"{projectKey}-999",
                projectKey,
                issueType,
                "Retire unmapped synthetic batch scheduler host",
                "Lifecycle & Obsolescence",
                "Medium",
                "Identified",
                "Flagged in Jira TDM but not yet linked to any registered Explorer canonical object.",
                "Operations Reporting",
                DataClassification.Internal,
                SyntheticSeedData.WsCoreId,
                new DateTime(2027, 4, 15, 0, 0, 0, DateTimeKind.Utc),
                null,
                "",
                [],
                null,
                null,
                null,
                "USD",
                "Monthly",
                "Pending canonical catalog registration.",
                ["APP-UNREGISTERED-BATCH"], // Intentionally unmapped -> is_unmapped = true (GOV-TD-001)
                BaseCreated.AddDays(20),
                BaseUpdated),
        ];

        return Task.FromResult(records);
    }
}
