using InfrastructureExplorer.Domain;

namespace InfrastructureExplorer.Infrastructure;

/// <summary>
/// Synthetic development-only identities for M2 verification.
/// Never enabled outside ASPNETCORE_ENVIRONMENT=Development.
/// </summary>
public static class SyntheticIdentities
{
    public static readonly IReadOnlyDictionary<string, UserContext> All = new Dictionary<string, UserContext>(StringComparer.OrdinalIgnoreCase)
    {
        ["editor-core"] = new UserContext(
            UserId: "editor-core",
            DisplayName: "Maya Petrosyan",
            Title: "Core Platform Editor (Synthetic)",
            CanRevealSensitive: true,
            WorkspaceGrants:
            [
                new WorkspaceGrant(SyntheticSeedData.WsCoreId, "WS-BAMBUCHA-CORE", WorkspaceRole.Editor, DataClassification.Restricted),
                new WorkspaceGrant(SyntheticSeedData.WsPaymentsId, "WS-BAMBUCHA-PAYMENTS", WorkspaceRole.Viewer, DataClassification.Internal),
            ],
            CanReadAudit: false,
            CanExportSensitive: false,
            HasStepUpMfa: true),

        ["editor-payments"] = new UserContext(
            UserId: "editor-payments",
            DisplayName: "Aram Hakobyan",
            Title: "Payments Editor (Synthetic)",
            CanRevealSensitive: false,
            WorkspaceGrants:
            [
                new WorkspaceGrant(SyntheticSeedData.WsPaymentsId, "WS-BAMBUCHA-PAYMENTS", WorkspaceRole.Editor, DataClassification.Internal),
            ],
            CanReadAudit: false,
            CanExportSensitive: false,
            HasStepUpMfa: false),

        ["viewer-core"] = new UserContext(
            UserId: "viewer-core",
            DisplayName: "Elena Smirnova",
            Title: "Core Platform Viewer (Synthetic)",
            CanRevealSensitive: false,
            WorkspaceGrants:
            [
                new WorkspaceGrant(SyntheticSeedData.WsCoreId, "WS-BAMBUCHA-CORE", WorkspaceRole.Viewer, DataClassification.Internal),
            ],
            CanReadAudit: false,
            CanExportSensitive: false,
            HasStepUpMfa: false),

        ["auditor-sec"] = new UserContext(
            UserId: "auditor-sec",
            DisplayName: "Lilit Grigoryan",
            Title: "Security & Compliance Auditor (Synthetic)",
            CanRevealSensitive: false,
            WorkspaceGrants:
            [
                new WorkspaceGrant(SyntheticSeedData.WsCoreId, "WS-BAMBUCHA-CORE", WorkspaceRole.Viewer, DataClassification.Internal),
                new WorkspaceGrant(SyntheticSeedData.WsPaymentsId, "WS-BAMBUCHA-PAYMENTS", WorkspaceRole.Viewer, DataClassification.Internal),
                new WorkspaceGrant(SyntheticSeedData.WsSecurityId, "WS-BAMBUCHA-SECURITY", WorkspaceRole.Viewer, DataClassification.Internal),
            ],
            CanReadAudit: true,
            CanExportSensitive: false,
            HasStepUpMfa: true),

        ["admin-sec"] = new UserContext(
            UserId: "admin-sec",
            DisplayName: "Tigran Sargsyan",
            Title: "Architecture & Security Admin (Synthetic)",
            CanRevealSensitive: true,
            WorkspaceGrants:
            [
                new WorkspaceGrant(SyntheticSeedData.WsCoreId, "WS-BAMBUCHA-CORE", WorkspaceRole.Admin, DataClassification.HighlyRestricted),
                new WorkspaceGrant(SyntheticSeedData.WsPaymentsId, "WS-BAMBUCHA-PAYMENTS", WorkspaceRole.Admin, DataClassification.HighlyRestricted),
                new WorkspaceGrant(SyntheticSeedData.WsSecurityId, "WS-BAMBUCHA-SECURITY", WorkspaceRole.Admin, DataClassification.HighlyRestricted),
            ],
            CanReadAudit: true,
            CanExportSensitive: false,
            HasStepUpMfa: true),
    };

    public static UserContext? Resolve(string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        return All.TryGetValue(userId.Trim(), out var ctx) ? ctx : null;
    }

    public static IReadOnlyList<DevIdentitySummaryDto> ListSummaries() =>
        All.Values
            .Select(u => new DevIdentitySummaryDto(
                u.UserId,
                u.DisplayName,
                u.Title,
                u.CanRevealSensitive,
                u.WorkspaceGrants,
                u.CanQueryAudit,
                u.IsAnyWorkspaceAdmin,
                u.CanExportSensitive,
                u.HasStepUpMfa,
                u.AuthScheme))
            .ToList();
}
