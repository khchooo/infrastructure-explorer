namespace InfrastructureExplorer.Domain;

public sealed record WorkspaceGrant(
    Guid WorkspaceId,
    string WorkspaceKey,
    WorkspaceRole Role,
    DataClassification Clearance);

public sealed record UserContext(
    string UserId,
    string DisplayName,
    string Title,
    bool CanRevealSensitive,
    IReadOnlyList<WorkspaceGrant> WorkspaceGrants,
    bool CanReadAudit = false,
    bool CanExportSensitive = false,
    bool HasStepUpMfa = false,
    string AuthScheme = "SyntheticDevAuth")
{
    public WorkspaceGrant? GetWorkspaceGrant(Guid workspaceId) =>
        WorkspaceGrants.FirstOrDefault(g => g.WorkspaceId == workspaceId);

    public IReadOnlySet<Guid> AccessibleWorkspaceIds =>
        WorkspaceGrants.Select(g => g.WorkspaceId).ToHashSet();

    public bool HasWorkspaceAccess(Guid workspaceId, WorkspaceRole minimumRole = WorkspaceRole.Viewer)
    {
        var grant = GetWorkspaceGrant(workspaceId);
        return grant is not null && grant.Role >= minimumRole;
    }

    public DataClassification? EffectiveClearanceForWorkspace(Guid workspaceId) =>
        GetWorkspaceGrant(workspaceId)?.Clearance;

    public DataClassification MaxClearance =>
        WorkspaceGrants.Count == 0
            ? DataClassification.Internal
            : WorkspaceGrants.Max(g => g.Clearance);

    public bool IsAnyWorkspaceAdmin =>
        WorkspaceGrants.Any(g => g.Role >= WorkspaceRole.Admin);

    public bool CanQueryAudit => CanReadAudit || IsAnyWorkspaceAdmin;
}
