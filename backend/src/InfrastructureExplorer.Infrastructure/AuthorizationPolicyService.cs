using InfrastructureExplorer.Domain;

namespace InfrastructureExplorer.Infrastructure;

public sealed class AuthorizationPolicyService
{
    public bool CanReadObject(
        UserContext user,
        CatalogObject obj,
        IEnumerable<ObjectReuseGrant> objectReuseGrants,
        DateTime utcNow,
        out bool isReusedViaGrant)
    {
        isReusedViaGrant = false;

        var directGrant = user.GetWorkspaceGrant(obj.WorkspaceId);
        if (directGrant is not null && directGrant.Clearance >= obj.Classification)
        {
            return true;
        }

        // Cross-workspace read is permitted ONLY when an active reuse grant targets a workspace
        // where the user has access AND sufficient classification clearance.
        foreach (var reuse in objectReuseGrants)
        {
            if (reuse.ObjectId != obj.Id || !reuse.IsCurrentlyEffective(utcNow))
            {
                continue;
            }

            var targetWsGrant = user.GetWorkspaceGrant(reuse.TargetWorkspaceId);
            if (targetWsGrant is not null && targetWsGrant.Clearance >= obj.Classification)
            {
                isReusedViaGrant = true;
                return true;
            }
        }

        return false;
    }

    public bool CanEditObject(UserContext user, CatalogObject obj)
    {
        // Reuse grants never authorize editing the canonical object in its home workspace (AC-025).
        var homeGrant = user.GetWorkspaceGrant(obj.WorkspaceId);
        return homeGrant is not null
            && homeGrant.Role >= WorkspaceRole.Editor
            && homeGrant.Clearance >= obj.Classification;
    }

    public bool CanManageReuseGrants(UserContext user, CatalogObject obj)
    {
        var homeGrant = user.GetWorkspaceGrant(obj.WorkspaceId);
        return homeGrant is not null
            && homeGrant.Role >= WorkspaceRole.Admin
            && homeGrant.Clearance >= obj.Classification;
    }

    public bool CanUseObjectInWorkspace(
        UserContext user,
        CatalogObject obj,
        Guid targetWorkspaceId,
        IEnumerable<ObjectReuseGrant> objectReuseGrants,
        DateTime utcNow)
    {
        var targetWsGrant = user.GetWorkspaceGrant(targetWorkspaceId);
        if (targetWsGrant is null || targetWsGrant.Clearance < obj.Classification)
        {
            return false;
        }

        if (obj.WorkspaceId == targetWorkspaceId)
        {
            return true;
        }

        return objectReuseGrants.Any(g =>
            g.ObjectId == obj.Id
            && g.TargetWorkspaceId == targetWorkspaceId
            && g.IsCurrentlyEffective(utcNow));
    }

    public bool CanReadRelationship(
        UserContext user,
        CatalogRelationship rel,
        IEnumerable<ObjectReuseGrant> sourceGrants,
        IEnumerable<ObjectReuseGrant> targetGrants,
        DateTime utcNow)
    {
        var relWsGrant = user.GetWorkspaceGrant(rel.WorkspaceId);
        if (relWsGrant is null || relWsGrant.Clearance < rel.Classification)
        {
            return false;
        }

        return CanReadObject(user, rel.SourceObject, sourceGrants, utcNow, out _)
            && CanReadObject(user, rel.TargetObject, targetGrants, utcNow, out _);
    }

    public bool CanRevealSensitive(UserContext user, Guid workspaceId)
    {
        if (!user.CanRevealSensitive)
        {
            return false;
        }

        var grant = user.GetWorkspaceGrant(workspaceId);
        return grant is not null && grant.Clearance >= DataClassification.Restricted;
    }

    public bool CanRequestRevealGlobally(UserContext user) =>
        user.CanRevealSensitive && user.MaxClearance >= DataClassification.Restricted;
}
