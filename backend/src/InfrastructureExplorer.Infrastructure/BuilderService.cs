using System.Data;
using System.Text.Json;
using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureExplorer.Infrastructure;

public sealed record BuilderPlacement(Guid ObjectId, double X, double Y);
public sealed record BuilderLink(Guid RelationshipId, string Style);
public sealed record BuilderZone(string Id, string Label, double X, double Y, double Width, double Height, string? Color = null);
public sealed record BuilderDraft(BuilderPlacement[] Placements, BuilderLink[] Links, BuilderZone[]? Zones = null);
public sealed record BuilderNode(Guid ObjectId, double X, double Y, string Key, string Title, string Category, int Revision, int Classification);
public sealed record BuilderEdge(
    Guid RelationshipId,
    Guid SourceId,
    Guid TargetId,
    string Type,
    string Category,
    string Style,
    int Revision,
    int Classification,
    string? Protocol = null,
    string? ChannelOrPort = null);
public sealed record BuilderGraph(BuilderNode[] Nodes, BuilderEdge[] Edges, BuilderZone[]? Zones = null);
public sealed record SaveBuilderDraft(int Version, BuilderDraft Draft);
public sealed record CreateBuilderDiagram(Guid WorkspaceId, string Title, bool FourEyes);
public sealed record BuilderTransition(int Version, Guid? RequestKey);
public sealed record DiagramListItem(Guid Id, Guid WorkspaceId, string Title, bool FourEyes, Guid? ActiveRelease, bool CanEdit);
public sealed record DiagramVersion(int Version, BuilderGraph Graph, Guid? ReleaseId, string State, bool CanApprove);
public sealed record BuilderRelease(Guid Id, int Version, DateTime PublishedAt);

public sealed class BuilderService(ExplorerDbContext db, AuthorizationPolicyService policy)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly BuilderDraft Empty = new([], [], []);

    public async Task<DiagramListItem[]> ListAsync(UserContext user, CancellationToken ct)
    {
        var rows = await Rows(ct);
        var result = new List<DiagramListItem>();
        foreach (var row in rows.Where(row => user.HasWorkspaceAccess(row.WorkspaceId)))
        {
            var canEdit = user.HasWorkspaceAccess(row.WorkspaceId, WorkspaceRole.Editor);
            if (canEdit || (row.ActiveRelease is Guid release && await ReadReleaseAsync(user, row.Id, release, ct) is not null))
            {
                result.Add(new(row.Id, row.WorkspaceId, row.Title, row.FourEyes, row.ActiveRelease, canEdit));
            }
        }
        return [.. result];
    }

    public async Task<ServiceResult<Guid>> CreateAsync(UserContext user, CreateBuilderDiagram request, CancellationToken ct)
    {
        if (!user.HasWorkspaceAccess(request.WorkspaceId, WorkspaceRole.Editor))
        {
            return ServiceResult<Guid>.Fail(403, "DIAGRAM_EDIT_DENIED", "Editor access is required.");
        }
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 200)
        {
            return ServiceResult<Guid>.Fail(422, "DIAGRAM_TITLE_INVALID", "Enter a title of up to 200 characters.");
        }
        var unsafeTitle = SecurityInputSanitizer.ValidateSafeText(request.Title, "title");
        if (unsafeTitle is not null)
        {
            return ServiceResult<Guid>.Fail(422, "UNSAFE_INPUT_REJECTED", unsafeTitle);
        }
        var id = Guid.NewGuid();
        var json = Encode(Empty);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO builder_diagrams (id, workspace_id, title, four_eyes, version, draft, last_editor)
            VALUES ({id}, {request.WorkspaceId}, {request.Title.Trim()}, {request.FourEyes}, 1, CAST({json} AS jsonb), {user.UserId})
            """, ct);
        await Audit(user, id, request.WorkspaceId, 1, "CREATE_DIAGRAM", ct);
        await tx.CommitAsync(ct);
        return ServiceResult<Guid>.Created(id);
    }

    public async Task<DiagramVersion?> ReadDraftAsync(UserContext user, Guid diagramId, CancellationToken ct)
    {
        var row = await Find(diagramId, false, ct);
        if (row is null || !user.HasWorkspaceAccess(row.WorkspaceId, WorkspaceRole.Editor))
        {
            return null;
        }
        var graph = await ProjectAsync(user, row.WorkspaceId, Decode<BuilderDraft>(row.Draft), false, ct);
        return graph is null ? null : DraftVersion(row, user, graph);
    }

    public async Task<DiagramVersion?> ReadReleaseAsync(UserContext user, Guid diagramId, Guid? releaseId, CancellationToken ct)
    {
        var row = await Find(diagramId, false, ct);
        if (row is null || !user.HasWorkspaceAccess(row.WorkspaceId))
        {
            return null;
        }
        var id = releaseId ?? row.ActiveRelease;
        if (id is null)
        {
            return null;
        }
        var revision = (await db.Database.SqlQuery<ReleaseRow>($"""
            SELECT id AS "Id", version AS "Version", snapshot::text AS "Snapshot"
            FROM builder_releases WHERE diagram_id = {diagramId} AND id = {id.Value}
            """).ToListAsync(ct)).SingleOrDefault();
        if (revision is null)
        {
            return null;
        }
        var graph = Decode<BuilderGraph>(revision.Snapshot);
        var clearance = (int)user.GetWorkspaceGrant(row.WorkspaceId)!.Clearance;
        if (graph.Nodes.Any(node => node.Classification > clearance) || graph.Edges.Any(edge => edge.Classification > clearance))
        {
            return null;
        }
        return await ProjectAsync(user, row.WorkspaceId, References(graph), false, ct) is null
            ? null : new(revision.Version, graph, revision.Id, "Published", false);
    }

    public async Task<BuilderRelease[]?> HistoryAsync(UserContext user, Guid diagramId, CancellationToken ct)
    {
        var diagram = await Find(diagramId, false, ct);
        if (diagram is null || !user.HasWorkspaceAccess(diagram.WorkspaceId))
        {
            return null;
        }
        var releases = await db.Database.SqlQuery<BuilderRelease>($"""
            SELECT id AS "Id", version AS "Version", published_at AS "PublishedAt"
            FROM builder_releases WHERE diagram_id = {diagramId} ORDER BY version DESC
            """).ToListAsync(ct);
        var visible = new List<BuilderRelease>();
        foreach (var release in releases)
        {
            if (await ReadReleaseAsync(user, diagramId, release.Id, ct) is not null)
            {
                visible.Add(release);
            }
        }
        return [.. visible];
    }

    public async Task<Guid[]> WhereUsedAsync(UserContext user, Guid objectId, CancellationToken ct)
    {
        var ids = new List<Guid>();
        foreach (var diagram in await ListAsync(user, ct))
        {
            var published = await ReadReleaseAsync(user, diagram.Id, null, ct);
            var draft = diagram.CanEdit ? await ReadDraftAsync(user, diagram.Id, ct) : null;
            if (published?.Graph.Nodes.Any(node => node.ObjectId == objectId) == true
                || draft?.Graph.Nodes.Any(node => node.ObjectId == objectId) == true)
            {
                ids.Add(diagram.Id);
            }
        }
        return [.. ids];
    }

    public async Task<ServiceResult<DiagramVersion>> SaveAsync(UserContext user, Guid id, SaveBuilderDraft request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var row = await Find(id, true, ct);
        if (row is null || !user.HasWorkspaceAccess(row.WorkspaceId))
        {
            return Missing();
        }
        if (!user.HasWorkspaceAccess(row.WorkspaceId, WorkspaceRole.Editor))
        {
            return Denied();
        }
        if (row.Version != request.Version)
        {
            return Conflict();
        }
        if (await ProjectAsync(user, row.WorkspaceId, Decode<BuilderDraft>(row.Draft), false, ct) is null)
        {
            return Missing();
        }
        var graph = await ProjectAsync(user, row.WorkspaceId, request.Draft, true, ct);
        if (graph is null)
        {
            return ServiceResult<DiagramVersion>.Fail(422, "DIAGRAM_INVALID", "Draft has invalid or unavailable placements or relationships.");
        }
        var draft = Encode(request.Draft);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE builder_diagrams SET version = version + 1, draft = CAST({draft} AS jsonb),
                last_editor = {user.UserId}, submitted_by = NULL, approved_by = NULL, approved_snapshot = NULL
            WHERE id = {id}
            """, ct);
        await Audit(user, row, "SAVE_DIAGRAM_DRAFT", ct);
        await tx.CommitAsync(ct);
        return ServiceResult<DiagramVersion>.Ok(new(row.Version + 1, graph, null, "Draft", false));
    }

    public async Task<ServiceResult<DiagramVersion>> TransitionAsync(
        UserContext user, Guid id, string action, BuilderTransition request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var row = await Find(id, true, ct);
        if (row is null || !user.HasWorkspaceAccess(row.WorkspaceId))
        {
            return Missing();
        }
        if (!user.HasWorkspaceAccess(row.WorkspaceId, WorkspaceRole.Editor))
        {
            return Denied();
        }
        if (action == "publish" && request.RequestKey is Guid key && key != Guid.Empty)
        {
            var existing = await db.Database.SqlQuery<ReplayRow>($"""
                SELECT id AS "Id", version AS "Version", publisher AS "Publisher" FROM builder_releases
                WHERE diagram_id = {id} AND request_key = {key}
                """).ToListAsync(ct);
            if (existing.SingleOrDefault() is { } replay)
            {
                if (replay.Version != request.Version || replay.Publisher != user.UserId)
                {
                    return Conflict();
                }
                var released = await ReadReleaseAsync(user, id, replay.Id, ct);
                return released is null ? Missing() : ServiceResult<DiagramVersion>.Ok(released);
            }
        }
        if (row.Version != request.Version)
        {
            return Conflict();
        }
        var graph = await ProjectAsync(user, row.WorkspaceId, Decode<BuilderDraft>(row.Draft), true, ct);
        if (graph is null)
        {
            return Missing();
        }
        var snapshot = Encode(graph);
        var snapshotCurrent = IsSnapshotCurrent(row, snapshot);
        Guid? releaseId = null;
        DiagramVersion result;
        switch (action)
        {
            case "submit" when row.FourEyes && (row.SubmittedBy is null || !snapshotCurrent):
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE builder_diagrams SET submitted_by = {user.UserId}, approved_by = NULL, approved_snapshot = CAST({snapshot} AS jsonb) WHERE id = {id}
                    """, ct);
                result = new(row.Version, graph, null, "InReview", false);
                break;
            case "approve" when CanApprove(row, user):
                if (!snapshotCurrent)
                {
                    return Conflict();
                }
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE builder_diagrams SET approved_by = {user.UserId} WHERE id = {id}
                    """, ct);
                result = new(row.Version, graph, null, "Approved", false);
                break;
            case "publish" when request.RequestKey is Guid publishKey && publishKey != Guid.Empty:
                if (row.FourEyes && (row.ApprovedBy is null || !snapshotCurrent))
                {
                    return Conflict();
                }
                releaseId = Guid.NewGuid();
                var publishedAt = DateTime.UtcNow;
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO builder_releases (id, diagram_id, version, request_key, publisher, published_at, snapshot)
                    VALUES ({releaseId.Value}, {id}, {row.Version}, {publishKey}, {user.UserId}, {publishedAt}, CAST({snapshot} AS jsonb))
                    """, ct);
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE builder_diagrams SET active_release = {releaseId.Value}, version = version + 1,
                        submitted_by = NULL, approved_by = NULL, approved_snapshot = NULL WHERE id = {id}
                    """, ct);
                await SyncPublishedIndexAsync(id, releaseId.Value, row.Version, publishedAt, row.WorkspaceId, graph, ct);
                result = new(row.Version, graph, releaseId, "Published", false);
                break;
            default:
                return action == "approve" ? Denied() : Conflict();
        }
        await Audit(user, row, $"DIAGRAM_{action.ToUpperInvariant()}", ct);
        await tx.CommitAsync(ct);
        return ServiceResult<DiagramVersion>.Ok(result);
    }

    private async Task<BuilderGraph?> ProjectAsync(
        UserContext user, Guid workspace, BuilderDraft? draft, bool activeOnly, CancellationToken ct)
    {
        if (draft?.Placements is null || draft.Links is null || draft.Placements.Length > 500 || draft.Links.Length > 1500
            || draft.Placements.Any(p => p is null || !double.IsFinite(p.X) || !double.IsFinite(p.Y)
                || Math.Abs(p.X) > 100_000 || Math.Abs(p.Y) > 100_000)
            || draft.Links.Any(link => link is null || link.Style is not ("solid" or "dashed" or "animated")))
        {
            return null;
        }
        var rawZones = draft.Zones ?? [];
        if (rawZones.Length > 30
            || rawZones.Any(z => z is null
                || string.IsNullOrWhiteSpace(z.Id) || z.Id.Trim().Length > 64
                || string.IsNullOrWhiteSpace(z.Label) || z.Label.Trim().Length > 120
                || !double.IsFinite(z.X) || !double.IsFinite(z.Y)
                || !double.IsFinite(z.Width) || !double.IsFinite(z.Height)
                || Math.Abs(z.X) > 100_000 || Math.Abs(z.Y) > 100_000
                || z.Width < 120 || z.Width > 10_000
                || z.Height < 80 || z.Height > 10_000
                || (z.Color is not null && z.Color.Trim().Length > 32)))
        {
            return null;
        }
        var zones = rawZones
            .Select(z => new BuilderZone(
                z.Id.Trim(),
                z.Label.Trim(),
                z.X,
                z.Y,
                z.Width,
                z.Height,
                string.IsNullOrWhiteSpace(z.Color) ? null : z.Color.Trim()))
            .ToArray();
        if (zones.Select(z => z.Id).Distinct(StringComparer.Ordinal).Count() != zones.Length)
        {
            return null;
        }
        var ids = draft.Placements.Select(p => p.ObjectId).ToArray();
        var relationIds = draft.Links.Select(p => p.RelationshipId).ToArray();
        if (ids.Distinct().Count() != ids.Length || relationIds.Distinct().Count() != relationIds.Length)
        {
            return null;
        }
        if (activeOnly && ids.Length != 0)
        {
            await db.Database.SqlQuery<Guid>($"""
                SELECT "Id" AS "Value" FROM catalog_objects WHERE "Id" = ANY ({ids}) ORDER BY "Id" FOR SHARE
                """).ToListAsync(ct);
        }
        var objects = await db.CatalogObjects.AsNoTracking().Include(o => o.ObjectType).Include(o => o.ReuseGrants)
            .Where(o => ids.Contains(o.Id)).ToDictionaryAsync(o => o.Id, ct);
        var now = DateTime.UtcNow;
        if (objects.Count != ids.Length || objects.Values.Any(o =>
            (activeOnly && o.Lifecycle != RecordLifecycle.Active)
            || !policy.CanReadObject(user, o, o.ReuseGrants, now, out _)
            || !policy.CanUseObjectInWorkspace(user, o, workspace, o.ReuseGrants, now)))
        {
            return null;
        }
        var relations = await db.CatalogRelationships.AsNoTracking().Include(r => r.RelationshipType)
            .Where(r => relationIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, ct);
        if (relations.Count != relationIds.Length || relations.Values.Any(r =>
            (activeOnly && r.Lifecycle != RecordLifecycle.Active) || r.WorkspaceId != workspace
            || !objects.ContainsKey(r.SourceObjectId) || !objects.ContainsKey(r.TargetObjectId)
            || user.GetWorkspaceGrant(workspace)!.Clearance < r.Classification))
        {
            return null;
        }
        return new(
            [.. draft.Placements.Select(p =>
            {
                var o = objects[p.ObjectId];
                return new BuilderNode(o.Id, p.X, p.Y, o.ObjectKey, o.Title, o.ObjectType.Category, o.RowVersion, (int)o.Classification);
            })],
            [.. draft.Links.Select(p =>
            {
                var r = relations[p.RelationshipId];
                return new BuilderEdge(
                    r.Id,
                    r.SourceObjectId,
                    r.TargetObjectId,
                    r.RelationshipType.Name,
                    r.RelationshipType.DefaultFlowCategory,
                    p.Style,
                    r.RowVersion,
                    (int)r.Classification,
                    string.IsNullOrWhiteSpace(r.Protocol) ? null : r.Protocol,
                    string.IsNullOrWhiteSpace(r.ChannelOrPort) ? null : r.ChannelOrPort);
            })],
            zones);
    }

    private static BuilderDraft References(BuilderGraph graph) => new(
        [.. graph.Nodes.Select(n => new BuilderPlacement(n.ObjectId, n.X, n.Y))],
        [.. graph.Edges.Select(e => new BuilderLink(e.RelationshipId, e.Style))],
        graph.Zones ?? []);

    private async Task SyncPublishedIndexAsync(
        Guid diagramId, Guid releaseId, int releaseVersion, DateTime publishedAt, Guid workspaceId, BuilderGraph graph, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DELETE FROM published_diagram_edges WHERE diagram_id = {diagramId};
            DELETE FROM published_diagram_nodes WHERE diagram_id = {diagramId};
            """, ct);

        if (graph.Nodes.Length > 0)
        {
            var objectIds = graph.Nodes.Select(n => n.ObjectId).ToArray();
            var classifications = graph.Nodes.Select(n => n.Classification).ToArray();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO published_diagram_nodes (
                    diagram_id, release_id, release_version, workspace_id, object_id, snapshot_classification)
                SELECT {diagramId}, {releaseId}, {releaseVersion}, {workspaceId}, u.object_id, u.classification
                FROM unnest({objectIds}::uuid[], {classifications}::integer[]) AS u(object_id, classification)
                """, ct);
        }

        if (graph.Edges.Length > 0)
        {
            var relIds = graph.Edges.Select(e => e.RelationshipId).ToArray();
            var sourceIds = graph.Edges.Select(e => e.SourceId).ToArray();
            var targetIds = graph.Edges.Select(e => e.TargetId).ToArray();
            var styles = graph.Edges.Select(e => e.Style).ToArray();
            var classifications = graph.Edges.Select(e => e.Classification).ToArray();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO published_diagram_edges (
                    diagram_id, release_id, release_version, published_at, workspace_id,
                    relationship_id, source_object_id, target_object_id, flow_style, snapshot_classification)
                SELECT {diagramId}, {releaseId}, {releaseVersion}, {publishedAt}, {workspaceId},
                    u.relationship_id, u.source_id, u.target_id, u.style, u.classification
                FROM unnest({relIds}::uuid[], {sourceIds}::uuid[], {targetIds}::uuid[], {styles}::varchar[], {classifications}::integer[])
                    AS u(relationship_id, source_id, target_id, style, classification)
                """, ct);
        }
    }

    private Task Audit(UserContext user, DiagramRow row, string action, CancellationToken ct) =>
        Audit(user, row.Id, row.WorkspaceId, row.Version, action, ct);

    private async Task Audit(UserContext user, Guid targetId, Guid workspaceId, int version, string action, CancellationToken ct)
    {
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = action,
            TargetType = "Diagram",
            TargetId = targetId,
            WorkspaceId = workspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Diagram version {version}.",
            OccurredAtUtc = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(ct);
    }

    private const string SelectRows = """
        SELECT id AS "Id", workspace_id AS "WorkspaceId", title AS "Title", four_eyes AS "FourEyes",
            version AS "Version", draft::text AS "Draft", last_editor AS "LastEditor",
            submitted_by AS "SubmittedBy", approved_by AS "ApprovedBy", approved_snapshot::text AS "ApprovedSnapshot",
            active_release AS "ActiveRelease" FROM builder_diagrams
        """;
    private const string SelectOne = SelectRows + " WHERE id = {0}";
    private const string SelectOneLocked = SelectOne + " FOR UPDATE";

    private Task<List<DiagramRow>> Rows(CancellationToken ct) =>
        db.Database.SqlQueryRaw<DiagramRow>(SelectRows + " ORDER BY title, id").ToListAsync(ct);

    private async Task<DiagramRow?> Find(Guid id, bool locked, CancellationToken ct) =>
        (await (locked
            ? db.Database.SqlQueryRaw<DiagramRow>(SelectOneLocked, id)
            : db.Database.SqlQueryRaw<DiagramRow>(SelectOne, id))
            .ToListAsync(ct)).SingleOrDefault();

    private static DiagramVersion DraftVersion(DiagramRow row, UserContext user, BuilderGraph graph)
    {
        var current = !row.FourEyes || row.SubmittedBy is null || IsSnapshotCurrent(row, Encode(graph));
        var state = !current ? "Draft" : row.ApprovedBy is not null ? "Approved" : row.SubmittedBy is not null ? "InReview" : "Draft";
        return new(row.Version, graph, null, state, current && CanApprove(row, user));
    }

    private static bool IsSnapshotCurrent(DiagramRow row, string snapshot) =>
        row.ApprovedSnapshot is not null && Encode(Decode<BuilderGraph>(row.ApprovedSnapshot)) == snapshot;

    private static bool CanApprove(DiagramRow row, UserContext user) =>
        row.FourEyes && row.SubmittedBy is not null && row.ApprovedBy is null
        && row.SubmittedBy != user.UserId && row.LastEditor != user.UserId
        && user.HasWorkspaceAccess(row.WorkspaceId, WorkspaceRole.Admin);

    private static string Encode<T>(T value) => JsonSerializer.Serialize(value, Json);
    private static T Decode<T>(string value) => JsonSerializer.Deserialize<T>(value, Json)!;
    private static ServiceResult<DiagramVersion> Missing() => ServiceResult<DiagramVersion>.Fail(404, "DIAGRAM_NOT_FOUND", "Diagram is unavailable.");
    private static ServiceResult<DiagramVersion> Denied() => ServiceResult<DiagramVersion>.Fail(403, "DIAGRAM_ACTION_DENIED", "You cannot perform this diagram action.");
    private static ServiceResult<DiagramVersion> Conflict() => ServiceResult<DiagramVersion>.Fail(409, "DIAGRAM_CONFLICT", "Reload the draft and verify its version or review state.");

    private sealed record DiagramRow(Guid Id, Guid WorkspaceId, string Title, bool FourEyes, int Version, string Draft,
        string LastEditor, string? SubmittedBy, string? ApprovedBy, string? ApprovedSnapshot, Guid? ActiveRelease);
    private sealed record ReleaseRow(Guid Id, int Version, string Snapshot);
    private sealed record ReplayRow(Guid Id, int Version, string Publisher);
}
