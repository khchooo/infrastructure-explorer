using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureExplorer.Infrastructure;

public sealed record PortfolioPreviewNodeDto(Guid ObjectId, string ObjectKey, string Title, string Category);

public sealed record PortfolioDomainCardDto(
    Guid DiagramId,
    string Title,
    Guid WorkspaceId,
    string WorkspaceKey,
    string WorkspaceName,
    Guid ReleaseId,
    int ReleaseVersion,
    DateTime PublishedAtUtc,
    int NodeCount,
    int EdgeCount,
    int ZoneCount,
    bool CanEdit,
    PortfolioPreviewNodeDto[] PreviewNodes);

public sealed record BrowseCategoryCountDto(string CategoryKey, int Count);

public sealed record PortfolioAuditItemDto(
    Guid Id,
    string ActorId,
    string Action,
    string TargetType,
    Guid? TargetId,
    string Outcome,
    string DetailsRedacted,
    DateTime OccurredAtUtc);

public sealed record PortfolioOverviewDto(
    int PublishedDiagramCount,
    int CanonicalObjectCount,
    int ApiContractCount,
    int OwnershipTeamCount,
    PortfolioDomainCardDto[] Domains,
    BrowseCategoryCountDto[] BrowseCategories,
    PortfolioAuditItemDto[] RecentChanges);

public sealed record GlobalSearchObjectHitDto(
    Guid Id,
    string ObjectKey,
    string Title,
    string ObjectTypeKey,
    string Category,
    string WorkspaceKey,
    string OwnerTeam);

public sealed record GlobalSearchDiagramHitDto(
    Guid Id,
    string Title,
    string WorkspaceKey,
    Guid? ActiveRelease,
    bool CanEdit);

public sealed record GlobalSearchApiHitDto(
    Guid Id,
    string ApiKey,
    string Name,
    string Protocol,
    string EndpointPattern,
    Guid ProviderObjectId,
    string ProviderObjectKey);

public sealed record GlobalSearchResultDto(
    GlobalSearchObjectHitDto[] Objects,
    GlobalSearchDiagramHitDto[] Diagrams,
    GlobalSearchApiHitDto[] Apis);

public sealed class PortfolioService(
    ExplorerDbContext db,
    AuthorizationPolicyService policy,
    BuilderService builderService,
    ObjectDetailApiService apiService)
{
    public async Task<ServiceResult<PortfolioOverviewDto>> GetOverviewAsync(UserContext user, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var allWorkspaces = await db.Workspaces.AsNoTracking().ToDictionaryAsync(w => w.Id, ct);
        var authorizedWorkspaceIds = allWorkspaces.Keys.Where(id => user.HasWorkspaceAccess(id)).ToHashSet();

        var allObjects = await db.CatalogObjects
            .AsNoTracking()
            .Include(o => o.ObjectType)
            .Include(o => o.ReuseGrants)
            .Where(o => o.Lifecycle == RecordLifecycle.Active)
            .ToListAsync(ct);

        var visibleObjects = allObjects
            .Where(o => policy.CanReadObject(user, o, o.ReuseGrants, now, out _))
            .ToList();

        var apisResult = await apiService.ListApisAsync(user, null, null, null, ct);
        var visibleApis = apisResult.IsSuccess && apisResult.Value is not null ? apisResult.Value : [];

        var diagrams = await builderService.ListAsync(user, ct);
        var domainCards = new List<PortfolioDomainCardDto>();
        foreach (var diagram in diagrams)
        {
            if (diagram.ActiveRelease is not Guid activeReleaseId)
            {
                continue;
            }
            var release = await builderService.ReadReleaseAsync(user, diagram.Id, activeReleaseId, ct);
            if (release is null)
            {
                continue;
            }
            var history = await builderService.HistoryAsync(user, diagram.Id, ct);
            var publishedAt = history?.FirstOrDefault(r => r.Id == activeReleaseId)?.PublishedAt ?? DateTime.UtcNow;
            var ws = allWorkspaces.GetValueOrDefault(diagram.WorkspaceId);
            domainCards.Add(new PortfolioDomainCardDto(
                diagram.Id,
                diagram.Title,
                diagram.WorkspaceId,
                ws?.Key ?? string.Empty,
                ws?.Name ?? string.Empty,
                activeReleaseId,
                release.Version,
                publishedAt,
                release.Graph.Nodes.Length,
                release.Graph.Edges.Length,
                release.Graph.Zones?.Length ?? 0,
                diagram.CanEdit,
                [.. release.Graph.Nodes.Take(4).Select(n => new PortfolioPreviewNodeDto(n.ObjectId, n.Key, n.Title, n.Category))]));
        }

        var teamCount = visibleObjects
            .Select(o => o.OwnerTeam?.Trim())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        var categoryCounts = ComputeBrowseCategoryCounts(visibleObjects);

        var recentAudit = await db.AuditEvents
            .AsNoTracking()
            .Where(a => a.WorkspaceId != null && authorizedWorkspaceIds.Contains(a.WorkspaceId.Value))
            .OrderByDescending(a => a.OccurredAtUtc)
            .Take(10)
            .Select(a => new PortfolioAuditItemDto(
                a.Id,
                a.ActorId,
                a.Action,
                a.TargetType,
                a.TargetId,
                a.Outcome,
                a.DetailsRedacted,
                a.OccurredAtUtc))
            .ToArrayAsync(ct);

        return ServiceResult<PortfolioOverviewDto>.Ok(new PortfolioOverviewDto(
            domainCards.Count,
            visibleObjects.Count,
            visibleApis.Length,
            teamCount,
            [.. domainCards.OrderBy(d => d.Title, StringComparer.OrdinalIgnoreCase)],
            categoryCounts,
            recentAudit));
    }

    public async Task<ServiceResult<GlobalSearchResultDto>> GlobalSearchAsync(
        UserContext user,
        string? query,
        int? limit,
        CancellationToken ct)
    {
        var term = query?.Trim() ?? string.Empty;
        var cap = Math.Clamp(limit ?? 12, 1, 40);
        var now = DateTime.UtcNow;

        var workspaces = await db.Workspaces.AsNoTracking().ToDictionaryAsync(w => w.Id, ct);

        var allObjects = await db.CatalogObjects
            .AsNoTracking()
            .Include(o => o.ObjectType)
            .Include(o => o.ReuseGrants)
            .Where(o => o.Lifecycle == RecordLifecycle.Active)
            .ToListAsync(ct);

        var objectHits = allObjects
            .Where(o => policy.CanReadObject(user, o, o.ReuseGrants, now, out _))
            .Where(o => string.IsNullOrEmpty(term)
                || o.ObjectKey.Contains(term, StringComparison.OrdinalIgnoreCase)
                || o.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                || o.OwnerTeam.Contains(term, StringComparison.OrdinalIgnoreCase)
                || o.ObjectType.Key.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(o => o.Title, StringComparer.OrdinalIgnoreCase)
            .Take(cap)
            .Select(o => new GlobalSearchObjectHitDto(
                o.Id,
                o.ObjectKey,
                o.Title,
                o.ObjectType.Key,
                o.ObjectType.Category,
                workspaces.TryGetValue(o.WorkspaceId, out var ws) ? ws.Key : string.Empty,
                o.OwnerTeam))
            .ToArray();

        var diagrams = await builderService.ListAsync(user, ct);
        var diagramHits = diagrams
            .Where(d => string.IsNullOrEmpty(term)
                || d.Title.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(d => d.Title, StringComparer.OrdinalIgnoreCase)
            .Take(cap)
            .Select(d => new GlobalSearchDiagramHitDto(
                d.Id,
                d.Title,
                workspaces.TryGetValue(d.WorkspaceId, out var ws) ? ws.Key : string.Empty,
                d.ActiveRelease,
                d.CanEdit))
            .ToArray();

        var apisResult = await apiService.ListApisAsync(user, null, null, null, ct);
        var apiHits = (apisResult.IsSuccess && apisResult.Value is not null ? apisResult.Value : [])
            .Where(a => string.IsNullOrEmpty(term)
                || a.ApiKey.Contains(term, StringComparison.OrdinalIgnoreCase)
                || a.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                || a.Protocol.Contains(term, StringComparison.OrdinalIgnoreCase)
                || a.EndpointPattern.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .Take(cap)
            .Select(a => new GlobalSearchApiHitDto(
                a.Id,
                a.ApiKey,
                a.Name,
                a.Protocol,
                a.EndpointPattern,
                a.ProviderObjectId,
                a.ProviderObjectKey))
            .ToArray();

        return ServiceResult<GlobalSearchResultDto>.Ok(new GlobalSearchResultDto(objectHits, diagramHits, apiHits));
    }

    public static string MapBrowseCategory(CatalogObject obj)
    {
        var typeKey = obj.ObjectType.Key.ToLowerInvariant();
        var cat = obj.ObjectType.Category.ToLowerInvariant();
        var keyUpper = obj.ObjectKey.ToUpperInvariant();

        if (keyUpper.Contains("BACKUP", StringComparison.Ordinal) || keyUpper.Contains("-DR-", StringComparison.Ordinal) || keyUpper.Contains("FAILOVER", StringComparison.Ordinal))
        {
            return "backup_dr";
        }
        if (keyUpper.Contains("DC-", StringComparison.Ordinal))
        {
            return "data_centers";
        }
        if (keyUpper.Contains("VAULT", StringComparison.Ordinal) || keyUpper.Contains("HSM", StringComparison.Ordinal) || keyUpper.Contains("GUARDRAIL", StringComparison.Ordinal))
        {
            return "security";
        }
        if (cat == "auth" || keyUpper.Contains("AUTH", StringComparison.Ordinal) || keyUpper.Contains("IDENTITY", StringComparison.Ordinal) || keyUpper.Contains("SSO", StringComparison.Ordinal))
        {
            return "identity";
        }
        if (typeKey == "database")
        {
            return "databases";
        }
        if (typeKey == "gateway")
        {
            return "network";
        }
        if (typeKey == "queue" || cat == "events")
        {
            return "integrations";
        }
        if (typeKey == "application")
        {
            return "applications";
        }
        if (typeKey == "service")
        {
            return "integrations";
        }
        if (typeKey == "system")
        {
            return "servers";
        }
        return "applications";
    }

    private static BrowseCategoryCountDto[] ComputeBrowseCategoryCounts(List<CatalogObject> objects)
    {
        string[] orderedCategories =
        [
            "applications",
            "network",
            "data_centers",
            "virtualization",
            "servers",
            "databases",
            "storage",
            "integrations",
            "security",
            "identity",
            "cloud",
            "backup_dr",
        ];

        var counts = objects
            .GroupBy(MapBrowseCategory)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);

        return [.. orderedCategories.Select(c => new BrowseCategoryCountDto(c, counts.GetValueOrDefault(c, 0)))];
    }
}
