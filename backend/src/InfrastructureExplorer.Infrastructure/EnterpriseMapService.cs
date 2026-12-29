using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureExplorer.Infrastructure;

public sealed record EdgeProvenanceDto(
    Guid DiagramId,
    string DiagramTitle,
    Guid WorkspaceId,
    string WorkspaceKey,
    Guid ReleaseId,
    int ReleaseVersion,
    DateTime PublishedAtUtc);

public sealed record NodeProvenanceDto(
    Guid DiagramId,
    string DiagramTitle,
    Guid WorkspaceId,
    string WorkspaceKey,
    Guid ReleaseId,
    int ReleaseVersion);

public sealed record EnterpriseMapNodeDto(
    Guid ObjectId,
    string ObjectKey,
    string Title,
    string ObjectTypeKey,
    string Category,
    Guid WorkspaceId,
    string WorkspaceKey,
    string OwnerTeam,
    string Classification,
    bool IsReusedAcrossDiagrams,
    bool IsReusedViaGrant,
    int PublishedDiagramCount,
    int UpstreamCount,
    int DownstreamCount,
    bool HasMoreUpstream,
    bool HasMoreDownstream,
    NodeProvenanceDto[] Provenance);

public sealed record EnterpriseMapEdgeDto(
    Guid RelationshipId,
    string RelationshipKey,
    Guid SourceObjectId,
    Guid TargetObjectId,
    string RelationshipTypeKey,
    string RelationshipTypeName,
    string Category,
    string Protocol,
    string ChannelOrPort,
    string Criticality,
    string Style,
    EdgeProvenanceDto[] Provenance);

public sealed record EnterpriseMapBoundsDto(int MaxNodes, int MaxDepth, string Direction);

public sealed record EnterpriseMapResponseDto(
    string Mode,
    EnterpriseMapNodeDto[] Nodes,
    EnterpriseMapEdgeDto[] Edges,
    bool Truncated,
    EnterpriseMapBoundsDto AppliedBounds);

public sealed record EnterpriseMapSearchHitDto(
    Guid ObjectId,
    string ObjectKey,
    string Title,
    string ObjectTypeKey,
    string Category,
    string WorkspaceKey,
    int PublishedDiagramCount);

public sealed record DomainMapMemberObjectDto(
    Guid ObjectId,
    string ObjectKey,
    string Title,
    string ObjectTypeKey,
    string Category,
    bool IsShared);

public sealed record EnterpriseDomainSummaryDto(
    Guid DiagramId,
    string Title,
    Guid WorkspaceId,
    string WorkspaceKey,
    Guid ReleaseId,
    int ReleaseVersion,
    DateTime PublishedAtUtc,
    int ObjectCount,
    int RelationshipCount,
    int SharedObjectCount,
    DomainMapMemberObjectDto[] Objects);

public sealed record SharedDomainObjectDto(
    Guid ObjectId,
    string ObjectKey,
    string Title,
    string ObjectTypeKey,
    string Category,
    Guid WorkspaceId,
    string WorkspaceKey,
    string OwnerTeam,
    string Classification,
    bool IsReusedViaGrant,
    int PublishedDiagramCount,
    NodeProvenanceDto[] Domains);

public sealed record DomainObjectMembershipDto(
    Guid DiagramId,
    Guid ObjectId);

public sealed record EnterpriseDomainMapDto(
    string Mode,
    int PublishedDiagramCount,
    int CanonicalObjectCount,
    int SharedObjectCount,
    EnterpriseDomainSummaryDto[] Domains,
    SharedDomainObjectDto[] SharedObjects,
    DomainObjectMembershipDto[] Memberships);

public sealed class EnterpriseMapService(ExplorerDbContext db, AuthorizationPolicyService policy)
{
    public const int DefaultOverviewLimit = 150;
    public const int DefaultDependencyLimit = 100;
    public const int MaxNodeLimit = 300;
    public const int MaxDepthLimit = 4;

    public async Task<ServiceResult<EnterpriseMapResponseDto>> GetOverviewAsync(
        UserContext user,
        string? search,
        Guid? workspaceId,
        string[]? categories,
        string? relationshipType,
        int? limit,
        CancellationToken ct)
    {
        if (workspaceId.HasValue && !user.HasWorkspaceAccess(workspaceId.Value))
        {
            return ServiceResult<EnterpriseMapResponseDto>.Fail(
                403, "WORKSPACE_ACCESS_DENIED", "Caller does not have access to the requested workspace.");
        }

        var maxNodes = Math.Clamp(limit ?? DefaultOverviewLimit, 1, MaxNodeLimit);
        var graph = await LoadAuthorizedPublishedGraphAsync(user, ct);

        var categorySet = NormalizeFilterSet(categories);
        var relTypeKey = string.IsNullOrWhiteSpace(relationshipType) ? null : relationshipType.Trim();
        var term = string.IsNullOrWhiteSpace(search) ? null : search.Trim();

        var filteredEdges = graph.Edges.Values
            .Where(e =>
                (!workspaceId.HasValue || e.Provenance.Any(p => p.WorkspaceId == workspaceId.Value))
                && (relTypeKey is null || e.Relationship.RelationshipType.Key.Equals(relTypeKey, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var edgeEndpointIds = relTypeKey is null
            ? null
            : filteredEdges.SelectMany(e => new[] { e.Relationship.SourceObjectId, e.Relationship.TargetObjectId }).ToHashSet();

        var matchingNodes = graph.Nodes.Values
            .Where(n =>
                (!workspaceId.HasValue || n.Object.WorkspaceId == workspaceId.Value || n.Provenance.Any(p => p.WorkspaceId == workspaceId.Value))
                && (categorySet.Count == 0 || categorySet.Contains(n.Object.ObjectType.Category))
                && (edgeEndpointIds is null || edgeEndpointIds.Contains(n.Object.Id))
                && (term is null || MatchesSearch(n.Object, term)))
            .OrderByDescending(n => n.Provenance.Count)
            .ThenBy(n => n.Object.ObjectKey, StringComparer.Ordinal)
            .ToList();

        var truncated = matchingNodes.Count > maxNodes;
        var selectedNodes = matchingNodes.Take(maxNodes).ToList();
        var selectedNodeIds = selectedNodes.Select(n => n.Object.Id).ToHashSet();

        var returnedEdges = filteredEdges
            .Where(e => selectedNodeIds.Contains(e.Relationship.SourceObjectId) && selectedNodeIds.Contains(e.Relationship.TargetObjectId))
            .OrderBy(e => e.Relationship.RelationshipKey, StringComparer.Ordinal)
            .Select(ToEdgeDto)
            .ToArray();

        var returnedNodes = selectedNodes
            .Select(n => ToNodeDto(n, graph, selectedNodeIds, categorySet, relTypeKey))
            .ToArray();

        return ServiceResult<EnterpriseMapResponseDto>.Ok(new EnterpriseMapResponseDto(
            Mode: "ArchitectureMode",
            Nodes: returnedNodes,
            Edges: returnedEdges,
            Truncated: truncated,
            AppliedBounds: new EnterpriseMapBoundsDto(maxNodes, 0, "both")));
    }

    public async Task<ServiceResult<EnterpriseMapResponseDto>> GetDependenciesAsync(
        UserContext user,
        Guid objectId,
        string? direction,
        int? depth,
        string[]? categories,
        string? relationshipType,
        Guid[]? excludeObjectIds,
        int? limit,
        CancellationToken ct)
    {
        var normalizedDirection = string.IsNullOrWhiteSpace(direction) ? "both" : direction.Trim().ToLowerInvariant();
        if (normalizedDirection is not ("both" or "upstream" or "downstream"))
        {
            return ServiceResult<EnterpriseMapResponseDto>.Fail(
                422, "INVALID_DIRECTION", "Direction must be 'both', 'upstream', or 'downstream'.");
        }

        var maxDepth = Math.Clamp(depth ?? 1, 1, MaxDepthLimit);
        var maxNodes = Math.Clamp(limit ?? DefaultDependencyLimit, 1, MaxNodeLimit);
        var graph = await LoadAuthorizedPublishedGraphAsync(user, ct);

        if (!graph.Nodes.ContainsKey(objectId))
        {
            return ServiceResult<EnterpriseMapResponseDto>.Fail(
                404, "DEPENDENCY_OBJECT_NOT_FOUND", "Published object is unavailable.");
        }

        var categorySet = NormalizeFilterSet(categories);
        var relTypeKey = string.IsNullOrWhiteSpace(relationshipType) ? null : relationshipType.Trim();
        var excluded = excludeObjectIds is { Length: > 0 } ? excludeObjectIds.ToHashSet() : [];

        // Cycle-safe bounded BFS traversal over authorized published edges (AC-019).
        var visited = new HashSet<Guid> { objectId };
        var queue = new Queue<(Guid Id, int Hop)>();
        queue.Enqueue((objectId, 0));
        var truncated = false;

        while (queue.Count > 0)
        {
            var (currentId, hop) = queue.Dequeue();
            if (hop >= maxDepth)
            {
                continue;
            }

            foreach (var neighborId in EnumerateAuthorizedNeighbors(graph, currentId, normalizedDirection, categorySet, relTypeKey))
            {
                if (visited.Contains(neighborId))
                {
                    continue;
                }

                if (visited.Count >= maxNodes)
                {
                    truncated = true;
                    break;
                }

                visited.Add(neighborId);
                queue.Enqueue((neighborId, hop + 1));
            }

            if (truncated)
            {
                break;
            }
        }

        // Preserve focus node even if caller passed it in excludeObjectIds; filter optional excluded set for incremental expansion checks.
        var knownIds = visited.Union(excluded).ToHashSet();

        var returnedNodes = visited
            .Select(id => graph.Nodes[id])
            .OrderByDescending(n => n.Object.Id == objectId)
            .ThenBy(n => n.Object.ObjectKey, StringComparer.Ordinal)
            .Select(n => ToNodeDto(n, graph, knownIds, categorySet, relTypeKey))
            .ToArray();

        var returnedEdges = graph.Edges.Values
            .Where(e =>
                visited.Contains(e.Relationship.SourceObjectId)
                && visited.Contains(e.Relationship.TargetObjectId)
                && (relTypeKey is null || e.Relationship.RelationshipType.Key.Equals(relTypeKey, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(e => e.Relationship.RelationshipKey, StringComparer.Ordinal)
            .Select(ToEdgeDto)
            .ToArray();

        return ServiceResult<EnterpriseMapResponseDto>.Ok(new EnterpriseMapResponseDto(
            Mode: "ArchitectureMode",
            Nodes: returnedNodes,
            Edges: returnedEdges,
            Truncated: truncated,
            AppliedBounds: new EnterpriseMapBoundsDto(maxNodes, maxDepth, normalizedDirection)));
    }

    public async Task<ServiceResult<EnterpriseMapSearchHitDto[]>> SearchAsync(
        UserContext user,
        string? query,
        Guid? workspaceId,
        string[]? categories,
        int? limit,
        CancellationToken ct)
    {
        if (workspaceId.HasValue && !user.HasWorkspaceAccess(workspaceId.Value))
        {
            return ServiceResult<EnterpriseMapSearchHitDto[]>.Fail(
                403, "WORKSPACE_ACCESS_DENIED", "Caller does not have access to the requested workspace.");
        }

        var maxHits = Math.Clamp(limit ?? 25, 1, 50);
        var graph = await LoadAuthorizedPublishedGraphAsync(user, ct);
        var categorySet = NormalizeFilterSet(categories);
        var term = string.IsNullOrWhiteSpace(query) ? null : query.Trim();

        var hits = graph.Nodes.Values
            .Where(n =>
                (!workspaceId.HasValue || n.Object.WorkspaceId == workspaceId.Value || n.Provenance.Any(p => p.WorkspaceId == workspaceId.Value))
                && (categorySet.Count == 0 || categorySet.Contains(n.Object.ObjectType.Category))
                && (term is null || MatchesSearch(n.Object, term)))
            .OrderByDescending(n => n.Provenance.Count)
            .ThenBy(n => n.Object.ObjectKey, StringComparer.Ordinal)
            .Take(maxHits)
            .Select(n => new EnterpriseMapSearchHitDto(
                n.Object.Id,
                n.Object.ObjectKey,
                n.Object.Title,
                n.Object.ObjectType.Key,
                n.Object.ObjectType.Category,
                n.Object.Workspace.Key,
                n.Provenance.Count))
            .ToArray();

        return ServiceResult<EnterpriseMapSearchHitDto[]>.Ok(hits);
    }

    public async Task<ServiceResult<EnterpriseDomainMapDto>> GetDomainMapAsync(
        UserContext user,
        CancellationToken ct)
    {
        var graph = await LoadAuthorizedPublishedGraphAsync(user, ct);

        var sharedIds = graph.Nodes.Values
            .Where(n => n.Provenance.Count > 1)
            .Select(n => n.Object.Id)
            .ToHashSet();

        var domains = graph.AuthorizedDiagrams
            .OrderBy(d => d.DiagramTitle, StringComparer.OrdinalIgnoreCase)
            .Select(d =>
            {
                var members = d.ObjectIds
                    .Where(graph.Nodes.ContainsKey)
                    .Select(id => graph.Nodes[id].Object)
                    .OrderBy(o => o.Title, StringComparer.OrdinalIgnoreCase)
                    .Select(o => new DomainMapMemberObjectDto(
                        o.Id,
                        o.ObjectKey,
                        o.Title,
                        o.ObjectType.Key,
                        o.ObjectType.Category,
                        sharedIds.Contains(o.Id)))
                    .ToArray();

                return new EnterpriseDomainSummaryDto(
                    d.DiagramId,
                    d.DiagramTitle,
                    d.WorkspaceId,
                    d.WorkspaceKey,
                    d.ReleaseId,
                    d.ReleaseVersion,
                    d.PublishedAtUtc,
                    members.Length,
                    d.EdgeCount,
                    members.Count(m => m.IsShared),
                    members);
            })
            .ToArray();

        var sharedObjects = graph.Nodes.Values
            .Where(n => sharedIds.Contains(n.Object.Id))
            .OrderByDescending(n => n.Provenance.Count)
            .ThenBy(n => n.Object.Title, StringComparer.OrdinalIgnoreCase)
            .Select(n => new SharedDomainObjectDto(
                n.Object.Id,
                n.Object.ObjectKey,
                n.Object.Title,
                n.Object.ObjectType.Key,
                n.Object.ObjectType.Category,
                n.Object.WorkspaceId,
                n.Object.Workspace.Key,
                n.Object.OwnerTeam,
                n.Object.Classification.ToString(),
                n.IsReusedViaGrant,
                n.Provenance.Count,
                [.. n.Provenance.OrderBy(p => p.DiagramTitle, StringComparer.OrdinalIgnoreCase)]))
            .ToArray();

        var memberships = domains
            .SelectMany(d => d.Objects
                .Where(o => o.IsShared)
                .Select(o => new DomainObjectMembershipDto(d.DiagramId, o.ObjectId)))
            .ToArray();

        return ServiceResult<EnterpriseDomainMapDto>.Ok(new EnterpriseDomainMapDto(
            Mode: "ArchitectureMode",
            PublishedDiagramCount: domains.Length,
            CanonicalObjectCount: graph.Nodes.Count,
            SharedObjectCount: sharedObjects.Length,
            Domains: domains,
            SharedObjects: sharedObjects,
            Memberships: memberships));
    }

    private async Task<AuthorizedPublishedGraph> LoadAuthorizedPublishedGraphAsync(UserContext user, CancellationToken ct)
    {
        var accessibleWorkspaces = user.AccessibleWorkspaceIds.ToArray();
        if (accessibleWorkspaces.Length == 0)
        {
            return AuthorizedPublishedGraph.Empty;
        }

        // SQL 1: Active published diagrams in accessible workspaces (excludes all unpublished drafts).
        var diagrams = await db.Database.SqlQuery<PublishedDiagramRow>($"""
            SELECT d.id AS "DiagramId", d.title AS "DiagramTitle", d.workspace_id AS "WorkspaceId",
                w."Key" AS "WorkspaceKey", r.id AS "ReleaseId", r.version AS "ReleaseVersion",
                r.published_at AS "PublishedAtUtc"
            FROM builder_diagrams d
            INNER JOIN builder_releases r ON r.id = d.active_release
            INNER JOIN workspaces w ON w."Id" = d.workspace_id
            WHERE d.workspace_id = ANY ({accessibleWorkspaces})
            ORDER BY d.title, d.id
            """).ToListAsync(ct);

        if (diagrams.Count == 0)
        {
            return AuthorizedPublishedGraph.Empty;
        }

        var diagramIds = diagrams.Select(d => d.DiagramId).ToArray();

        // SQL 2 & 3: Indexed published nodes and edges for those active releases.
        var nodeRows = await db.Database.SqlQuery<PublishedNodeIndexRow>($"""
            SELECT diagram_id AS "DiagramId", object_id AS "ObjectId", snapshot_classification AS "SnapshotClassification"
            FROM published_diagram_nodes
            WHERE diagram_id = ANY ({diagramIds})
            """).ToListAsync(ct);

        var edgeRows = await db.Database.SqlQuery<PublishedEdgeIndexRow>($"""
            SELECT diagram_id AS "DiagramId", relationship_id AS "RelationshipId",
                source_object_id AS "SourceObjectId", target_object_id AS "TargetObjectId",
                flow_style AS "FlowStyle", snapshot_classification AS "SnapshotClassification"
            FROM published_diagram_edges
            WHERE diagram_id = ANY ({diagramIds})
            """).ToListAsync(ct);

        var objectIds = nodeRows.Select(n => n.ObjectId).Distinct().ToArray();
        var relationshipIds = edgeRows.Select(e => e.RelationshipId).Distinct().ToArray();

        // SQL 4 & 5: Batch-load canonical catalog records and reuse grants (zero N+1).
        var objects = objectIds.Length == 0
            ? []
            : await db.CatalogObjects.AsNoTracking()
                .Include(o => o.ObjectType)
                .Include(o => o.Workspace)
                .Include(o => o.ReuseGrants)
                .Where(o => objectIds.Contains(o.Id))
                .ToDictionaryAsync(o => o.Id, ct);

        var relationships = relationshipIds.Length == 0
            ? []
            : await db.CatalogRelationships.AsNoTracking()
                .Include(r => r.RelationshipType)
                .Where(r => relationshipIds.Contains(r.Id))
                .ToDictionaryAsync(r => r.Id, ct);

        var nodesByDiagram = nodeRows.GroupBy(n => n.DiagramId).ToDictionary(g => g.Key, g => g.ToList());
        var edgesByDiagram = edgeRows.GroupBy(e => e.DiagramId).ToDictionary(g => g.Key, g => g.ToList());

        var now = DateTime.UtcNow;
        var canonicalNodes = new Dictionary<Guid, AggregatedNode>();
        var canonicalEdges = new Dictionary<Guid, AggregatedEdge>();
        var authorizedDiagrams = new List<AuthorizedDiagramInfo>();

        foreach (var diagram in diagrams)
        {
            var wsGrant = user.GetWorkspaceGrant(diagram.WorkspaceId);
            if (wsGrant is null)
            {
                continue;
            }

            var wsClearance = (int)wsGrant.Clearance;
            var dNodes = nodesByDiagram.TryGetValue(diagram.DiagramId, out var dn) ? dn : [];
            var dEdges = edgesByDiagram.TryGetValue(diagram.DiagramId, out var de) ? de : [];

            // Apply the exact same fail-closed release authorization contract as BuilderService.ReadReleaseAsync.
            var releaseAuthorized = true;
            var placedIds = new HashSet<Guid>(dNodes.Count);
            foreach (var n in dNodes)
            {
                if (n.SnapshotClassification > wsClearance
                    || !objects.TryGetValue(n.ObjectId, out var obj)
                    || !policy.CanReadObject(user, obj, obj.ReuseGrants, now, out _)
                    || !policy.CanUseObjectInWorkspace(user, obj, diagram.WorkspaceId, obj.ReuseGrants, now))
                {
                    releaseAuthorized = false;
                    break;
                }

                placedIds.Add(n.ObjectId);
            }

            if (releaseAuthorized)
            {
                foreach (var e in dEdges)
                {
                    if (e.SnapshotClassification > wsClearance
                        || !relationships.TryGetValue(e.RelationshipId, out var rel)
                        || rel.WorkspaceId != diagram.WorkspaceId
                        || wsGrant.Clearance < rel.Classification
                        || !placedIds.Contains(rel.SourceObjectId)
                        || !placedIds.Contains(rel.TargetObjectId))
                    {
                        releaseAuthorized = false;
                        break;
                    }
                }
            }

            if (!releaseAuthorized)
            {
                continue;
            }

            authorizedDiagrams.Add(new AuthorizedDiagramInfo(
                diagram.DiagramId,
                diagram.DiagramTitle,
                diagram.WorkspaceId,
                diagram.WorkspaceKey,
                diagram.ReleaseId,
                diagram.ReleaseVersion,
                diagram.PublishedAtUtc,
                [.. placedIds],
                dEdges.Count));

            var nodeProv = new NodeProvenanceDto(
                diagram.DiagramId, diagram.DiagramTitle, diagram.WorkspaceId, diagram.WorkspaceKey,
                diagram.ReleaseId, diagram.ReleaseVersion);

            foreach (var n in dNodes)
            {
                var obj = objects[n.ObjectId];
                if (!canonicalNodes.TryGetValue(obj.Id, out var agg))
                {
                    policy.CanReadObject(user, obj, obj.ReuseGrants, now, out var reusedViaGrant);
                    agg = new AggregatedNode(obj, reusedViaGrant, []);
                    canonicalNodes[obj.Id] = agg;
                }
                else if (obj.WorkspaceId != diagram.WorkspaceId)
                {
                    agg.IsReusedViaGrant = true;
                }

                agg.Provenance.Add(nodeProv);
            }

            var edgeProv = new EdgeProvenanceDto(
                diagram.DiagramId, diagram.DiagramTitle, diagram.WorkspaceId, diagram.WorkspaceKey,
                diagram.ReleaseId, diagram.ReleaseVersion, diagram.PublishedAtUtc);

            foreach (var e in dEdges)
            {
                var rel = relationships[e.RelationshipId];
                if (!canonicalEdges.TryGetValue(rel.Id, out var aggEdge))
                {
                    aggEdge = new AggregatedEdge(rel, e.FlowStyle, []);
                    canonicalEdges[rel.Id] = aggEdge;
                }
                else
                {
                    aggEdge.Style = PreferFlowStyle(aggEdge.Style, e.FlowStyle);
                }

                aggEdge.Provenance.Add(edgeProv);
            }
        }

        // Build authorized adjacency maps strictly from the authorized canonical edges.
        var incoming = new Dictionary<Guid, List<AggregatedEdge>>();
        var outgoing = new Dictionary<Guid, List<AggregatedEdge>>();
        foreach (var edge in canonicalEdges.Values)
        {
            if (!outgoing.TryGetValue(edge.Relationship.SourceObjectId, out var outList))
            {
                outList = [];
                outgoing[edge.Relationship.SourceObjectId] = outList;
            }
            outList.Add(edge);

            if (!incoming.TryGetValue(edge.Relationship.TargetObjectId, out var inList))
            {
                inList = [];
                incoming[edge.Relationship.TargetObjectId] = inList;
            }
            inList.Add(edge);
        }

        return new AuthorizedPublishedGraph(canonicalNodes, canonicalEdges, incoming, outgoing, authorizedDiagrams);
    }

    private static IEnumerable<Guid> EnumerateAuthorizedNeighbors(
        AuthorizedPublishedGraph graph,
        Guid currentId,
        string direction,
        HashSet<string> categorySet,
        string? relTypeKey)
    {
        if (direction is "both" or "upstream" && graph.Incoming.TryGetValue(currentId, out var inEdges))
        {
            foreach (var edge in inEdges)
            {
                if (relTypeKey is not null && !edge.Relationship.RelationshipType.Key.Equals(relTypeKey, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var neighbor = graph.Nodes[edge.Relationship.SourceObjectId];
                if (categorySet.Count == 0 || categorySet.Contains(neighbor.Object.ObjectType.Category))
                {
                    yield return neighbor.Object.Id;
                }
            }
        }

        if (direction is "both" or "downstream" && graph.Outgoing.TryGetValue(currentId, out var outEdges))
        {
            foreach (var edge in outEdges)
            {
                if (relTypeKey is not null && !edge.Relationship.RelationshipType.Key.Equals(relTypeKey, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var neighbor = graph.Nodes[edge.Relationship.TargetObjectId];
                if (categorySet.Count == 0 || categorySet.Contains(neighbor.Object.ObjectType.Category))
                {
                    yield return neighbor.Object.Id;
                }
            }
        }
    }

    private static EnterpriseMapNodeDto ToNodeDto(
        AggregatedNode node,
        AuthorizedPublishedGraph graph,
        HashSet<Guid> visibleNodeIds,
        HashSet<string> categorySet,
        string? relTypeKey)
    {
        var upstreamNeighbors = graph.Incoming.TryGetValue(node.Object.Id, out var inEdges)
            ? inEdges
                .Where(e => relTypeKey is null || e.Relationship.RelationshipType.Key.Equals(relTypeKey, StringComparison.OrdinalIgnoreCase))
                .Select(e => e.Relationship.SourceObjectId)
                .Where(id => categorySet.Count == 0 || categorySet.Contains(graph.Nodes[id].Object.ObjectType.Category))
                .Distinct()
                .ToList()
            : [];

        var downstreamNeighbors = graph.Outgoing.TryGetValue(node.Object.Id, out var outEdges)
            ? outEdges
                .Where(e => relTypeKey is null || e.Relationship.RelationshipType.Key.Equals(relTypeKey, StringComparison.OrdinalIgnoreCase))
                .Select(e => e.Relationship.TargetObjectId)
                .Where(id => categorySet.Count == 0 || categorySet.Contains(graph.Nodes[id].Object.ObjectType.Category))
                .Distinct()
                .ToList()
            : [];

        var provenance = node.Provenance
            .OrderBy(p => p.DiagramTitle, StringComparer.Ordinal)
            .ThenBy(p => p.DiagramId)
            .ToArray();

        return new EnterpriseMapNodeDto(
            ObjectId: node.Object.Id,
            ObjectKey: node.Object.ObjectKey,
            Title: node.Object.Title,
            ObjectTypeKey: node.Object.ObjectType.Key,
            Category: node.Object.ObjectType.Category,
            WorkspaceId: node.Object.WorkspaceId,
            WorkspaceKey: node.Object.Workspace.Key,
            OwnerTeam: node.Object.OwnerTeam,
            Classification: node.Object.Classification.ToString(),
            IsReusedAcrossDiagrams: provenance.Length > 1,
            IsReusedViaGrant: node.IsReusedViaGrant,
            PublishedDiagramCount: provenance.Length,
            UpstreamCount: upstreamNeighbors.Count,
            DownstreamCount: downstreamNeighbors.Count,
            HasMoreUpstream: upstreamNeighbors.Any(id => !visibleNodeIds.Contains(id)),
            HasMoreDownstream: downstreamNeighbors.Any(id => !visibleNodeIds.Contains(id)),
            Provenance: provenance);
    }

    private static EnterpriseMapEdgeDto ToEdgeDto(AggregatedEdge edge)
    {
        var r = edge.Relationship;
        var provenance = edge.Provenance
            .OrderBy(p => p.DiagramTitle, StringComparer.Ordinal)
            .ThenBy(p => p.DiagramId)
            .ToArray();

        return new EnterpriseMapEdgeDto(
            RelationshipId: r.Id,
            RelationshipKey: r.RelationshipKey,
            SourceObjectId: r.SourceObjectId,
            TargetObjectId: r.TargetObjectId,
            RelationshipTypeKey: r.RelationshipType.Key,
            RelationshipTypeName: r.RelationshipType.Name,
            Category: r.RelationshipType.DefaultFlowCategory,
            Protocol: r.Protocol,
            ChannelOrPort: r.ChannelOrPort,
            Criticality: r.Criticality,
            Style: edge.Style,
            Provenance: provenance);
    }

    private static bool MatchesSearch(CatalogObject obj, string term) =>
        obj.ObjectKey.Contains(term, StringComparison.OrdinalIgnoreCase)
        || obj.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
        || obj.OwnerTeam.Contains(term, StringComparison.OrdinalIgnoreCase)
        || obj.ObjectType.Key.Contains(term, StringComparison.OrdinalIgnoreCase)
        || obj.Workspace.Key.Contains(term, StringComparison.OrdinalIgnoreCase);

    private static HashSet<string> NormalizeFilterSet(string[]? values)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (values is null)
        {
            return set;
        }

        foreach (var raw in values)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                set.Add(part);
            }
        }

        return set;
    }

    private static string PreferFlowStyle(string current, string candidate)
    {
        static int Rank(string style) => style switch { "animated" => 3, "dashed" => 2, _ => 1 };
        return Rank(candidate) > Rank(current) ? candidate : current;
    }

    private sealed class AggregatedNode(CatalogObject obj, bool isReusedViaGrant, List<NodeProvenanceDto> provenance)
    {
        public CatalogObject Object { get; } = obj;
        public bool IsReusedViaGrant { get; set; } = isReusedViaGrant;
        public List<NodeProvenanceDto> Provenance { get; } = provenance;
    }

    private sealed class AggregatedEdge(CatalogRelationship relationship, string style, List<EdgeProvenanceDto> provenance)
    {
        public CatalogRelationship Relationship { get; } = relationship;
        public string Style { get; set; } = style;
        public List<EdgeProvenanceDto> Provenance { get; } = provenance;
    }

    private sealed record AuthorizedDiagramInfo(
        Guid DiagramId,
        string DiagramTitle,
        Guid WorkspaceId,
        string WorkspaceKey,
        Guid ReleaseId,
        int ReleaseVersion,
        DateTime PublishedAtUtc,
        Guid[] ObjectIds,
        int EdgeCount);

    private sealed record AuthorizedPublishedGraph(
        Dictionary<Guid, AggregatedNode> Nodes,
        Dictionary<Guid, AggregatedEdge> Edges,
        Dictionary<Guid, List<AggregatedEdge>> Incoming,
        Dictionary<Guid, List<AggregatedEdge>> Outgoing,
        List<AuthorizedDiagramInfo> AuthorizedDiagrams)
    {
        public static readonly AuthorizedPublishedGraph Empty = new([], [], [], [], []);
    }

    private sealed record PublishedDiagramRow(
        Guid DiagramId,
        string DiagramTitle,
        Guid WorkspaceId,
        string WorkspaceKey,
        Guid ReleaseId,
        int ReleaseVersion,
        DateTime PublishedAtUtc);

    private sealed record PublishedNodeIndexRow(Guid DiagramId, Guid ObjectId, int SnapshotClassification);

    private sealed record PublishedEdgeIndexRow(
        Guid DiagramId,
        Guid RelationshipId,
        Guid SourceObjectId,
        Guid TargetObjectId,
        string FlowStyle,
        int SnapshotClassification);
}
