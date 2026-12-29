using System.Data;
using System.Text.Json;
using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InfrastructureExplorer.Infrastructure;

public sealed record ServiceResult<T>(
    bool IsSuccess,
    int StatusCode,
    T? Value = default,
    ApiErrorResponse? Error = null)
{
    public static ServiceResult<T> Ok(T value) => new(true, 200, value);
    public static ServiceResult<T> Created(T value) => new(true, 201, value);
    public static ServiceResult<T> Fail(int statusCode, string code, string message, string? detail = null) =>
        new(false, statusCode, default, new ApiErrorResponse(code, message, detail));
}

public sealed class CatalogService(
    ExplorerDbContext db,
    AuthorizationPolicyService policy)
{
    public async Task<IReadOnlyList<WorkspaceDto>> GetWorkspacesAsync(UserContext user, CancellationToken ct)
    {
        var accessibleIds = user.AccessibleWorkspaceIds;
        var workspaces = await db.Workspaces
            .AsNoTracking()
            .Where(w => accessibleIds.Contains(w.Id))
            .OrderBy(w => w.Key)
            .ToListAsync(ct);

        return workspaces.Select(w =>
        {
            var grant = user.GetWorkspaceGrant(w.Id)!;
            return new WorkspaceDto(
                w.Id,
                w.Key,
                w.Name,
                w.Description,
                w.DefaultClassification.ToString(),
                grant.Role.ToString(),
                grant.Clearance.ToString());
        }).ToList();
    }

    public async Task<IReadOnlyList<ObjectTypeDto>> GetObjectTypesAsync(CancellationToken ct) =>
        await db.ObjectTypes
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.Key)
            .Select(t => new ObjectTypeDto(t.Id, t.Key, t.Name, t.Category, t.AllowedParentTypeKeys, t.SchemaVersion, t.AttributeSchemaJson))
            .ToListAsync(ct);

    public async Task<ServiceResult<ObjectTypeDto>> CreateObjectTypeAsync(
        UserContext user, CreateObjectTypeRequest request, CancellationToken ct)
    {
        var workspaceIds = await db.Workspaces.Select(w => w.Id).ToListAsync(ct);
        if (workspaceIds.Count == 0 || workspaceIds.Any(id => !user.HasWorkspaceAccess(id, WorkspaceRole.Admin)))
        {
            return ServiceResult<ObjectTypeDto>.Fail(403, "TYPE_ADMIN_REQUIRED", "Administration across all workspaces is required.");
        }

        var key = request.Key?.Trim() ?? string.Empty;
        var name = request.Name?.Trim() ?? string.Empty;
        var category = request.Category?.Trim() ?? string.Empty;
        var parents = request.AllowedParentTypeKeys ?? [];
        var attributes = request.Attributes ?? [];
        if (key.Length is 0 or > 64 || name.Length is 0 or > 120 || category.Length is 0 or > 32
            || attributes.Count > 64 || attributes.Any(pair => pair.Key.Length is 0 or > 64
                || pair.Value is null || pair.Value.Kind is not ("string" or "number" or "boolean" or "enum")
                || (pair.Value.Kind == "enum" && (pair.Value.Options is not { Length: > 0 and <= 64 }
                    || pair.Value.Options.Any(option => string.IsNullOrWhiteSpace(option) || option.Length > 120)))))
        {
            return ServiceResult<ObjectTypeDto>.Fail(422, "INVALID_OBJECT_TYPE", "The type metadata or attribute schema is invalid.");
        }

        var parentKeys = await db.ObjectTypes.Where(t => t.IsActive).Select(t => t.Key).ToListAsync(ct);
        if (parents.Any(parent => parent != key && !parentKeys.Contains(parent, StringComparer.Ordinal)))
        {
            return ServiceResult<ObjectTypeDto>.Fail(422, "INVALID_PARENT_TYPE", "A declared parent type is unavailable.");
        }

        var type = new ObjectType
        {
            Id = Guid.NewGuid(),
            Key = key,
            Name = name,
            Category = category,
            AllowedParentTypeKeys = parents.Distinct(StringComparer.Ordinal).ToArray(),
            AttributeSchemaJson = JsonSerializer.Serialize(attributes),
        };
        db.ObjectTypes.Add(type);
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "CREATE_OBJECT_TYPE",
            TargetType = "ObjectType",
            TargetId = type.Id,
            Outcome = "Allowed",
            OccurredAtUtc = DateTime.UtcNow,
        });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return ServiceResult<ObjectTypeDto>.Fail(409, "DUPLICATE_OBJECT_TYPE", "An object type with this key already exists.");
        }

        return ServiceResult<ObjectTypeDto>.Created(new(
            type.Id, type.Key, type.Name, type.Category, type.AllowedParentTypeKeys, type.SchemaVersion, type.AttributeSchemaJson));
    }

    public async Task<IReadOnlyList<RelationshipTypeDto>> GetRelationshipTypesAsync(CancellationToken ct) =>
        await db.RelationshipTypes
            .AsNoTracking()
            .OrderBy(t => t.Key)
            .Select(t => new RelationshipTypeDto(
                t.Id,
                t.Key,
                t.Name,
                t.AllowedSourceTypeKeys,
                t.AllowedTargetTypeKeys,
                t.DefaultFlowCategory,
                t.IsDirected))
            .ToListAsync(ct);

    public async Task<ServiceResult<IReadOnlyList<CatalogObjectSummaryDto>>> ListObjectsAsync(
        UserContext user,
        string? search,
        Guid? workspaceId,
        string? objectTypeKey,
        bool revealSensitive,
        CancellationToken ct)
    {
        if (revealSensitive && !policy.CanRequestRevealGlobally(user))
        {
            await RecordAuditAsync(user.UserId, "REVEAL_SENSITIVE_LIST", "CatalogObject", null, workspaceId, "Denied", "Caller lacks sensitive reveal grant.", ct);
            return ServiceResult<IReadOnlyList<CatalogObjectSummaryDto>>.Fail(
                403,
                "SENSITIVE_REVEAL_DENIED",
                "Caller is not authorized to reveal sensitive fields.");
        }

        if (workspaceId.HasValue && !user.HasWorkspaceAccess(workspaceId.Value))
        {
            return ServiceResult<IReadOnlyList<CatalogObjectSummaryDto>>.Fail(
                403,
                "WORKSPACE_ACCESS_DENIED",
                "Caller does not have access to the requested workspace.");
        }

        var utcNow = DateTime.UtcNow;
        var objects = await db.CatalogObjects
            .AsNoTracking()
            .Include(o => o.ObjectType)
            .Include(o => o.Workspace)
            .Include(o => o.ParentObject)
            .Include(o => o.ReuseGrants)
            .Where(o => o.Lifecycle == RecordLifecycle.Active)
            .OrderBy(o => o.ObjectKey)
            .ToListAsync(ct);

        var results = new List<CatalogObjectSummaryDto>();
        var term = search?.Trim();

        foreach (var obj in objects)
        {
            if (!policy.CanReadObject(user, obj, obj.ReuseGrants, utcNow, out var isReusedViaGrant))
            {
                continue;
            }

            if (workspaceId.HasValue)
            {
                if (!policy.CanUseObjectInWorkspace(user, obj, workspaceId.Value, obj.ReuseGrants, utcNow))
                {
                    continue;
                }

                isReusedViaGrant = obj.WorkspaceId != workspaceId.Value;
            }

            if (!string.IsNullOrWhiteSpace(objectTypeKey)
                && !obj.ObjectType.Key.Equals(objectTypeKey.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Never match against restricted sensitive fields in search unless explicitly authorized & revealed.
            var allowRevealForObject = revealSensitive && policy.CanRevealSensitive(user, obj.WorkspaceId);
            if (!string.IsNullOrWhiteSpace(term))
            {
                var matched = obj.ObjectKey.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || obj.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || obj.Description.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || obj.OwnerTeam.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || obj.ObjectType.Key.Contains(term, StringComparison.OrdinalIgnoreCase);

                if (!matched)
                {
                    continue;
                }
            }

            string? visibleParentKey = null;
            if (obj.ParentObject is not null)
            {
                var parentGrants = await db.ObjectReuseGrants
                    .AsNoTracking()
                    .Where(g => g.ObjectId == obj.ParentObject.Id)
                    .ToListAsync(ct);
                if (policy.CanReadObject(user, obj.ParentObject, parentGrants, utcNow, out _))
                {
                    visibleParentKey = obj.ParentObject.ObjectKey;
                }
            }

            results.Add(CatalogProjectionMapper.ToSummary(obj, isReusedViaGrant, allowRevealForObject, visibleParentKey,
                policy.CanRevealSensitive(user, obj.WorkspaceId)));
        }

        if (revealSensitive)
        {
            await RecordAuditAsync(user.UserId, "REVEAL_SENSITIVE_LIST", "CatalogObject", null, workspaceId, "Allowed", $"Returned {results.Count} authorized objects.", ct);
        }

        return ServiceResult<IReadOnlyList<CatalogObjectSummaryDto>>.Ok(results);
    }

    public async Task<ServiceResult<CatalogObjectDetailDto>> GetObjectDetailAsync(
        UserContext user,
        Guid id,
        bool revealSensitive,
        CancellationToken ct)
    {
        var utcNow = DateTime.UtcNow;
        var obj = await db.CatalogObjects
            .AsNoTracking()
            .Include(o => o.ObjectType)
            .Include(o => o.Workspace)
            .Include(o => o.ParentObject)
            .Include(o => o.ReuseGrants).ThenInclude(g => g.TargetWorkspace)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        if (obj is null || !policy.CanReadObject(user, obj, obj.ReuseGrants, utcNow, out var isReusedViaGrant))
        {
            await RecordAuditAsync(user.UserId, "READ_OBJECT", "CatalogObject", id, null, "Denied", "Object unavailable to caller.", ct);
            if (revealSensitive)
            {
                await RecordAuditAsync(user.UserId, "REVEAL_SENSITIVE_RELATIONSHIP_LIST", "CatalogRelationship", null, null, "Denied", "Object detail unavailable to caller.", ct);
            }
            return ServiceResult<CatalogObjectDetailDto>.Fail(404, "OBJECT_NOT_FOUND", "Catalog object not found.");
        }

        var allowReveal = false;
        if (revealSensitive)
        {
            if (!policy.CanRevealSensitive(user, obj.WorkspaceId))
            {
                await RecordAuditAsync(user.UserId, "REVEAL_SENSITIVE", "CatalogObject", id, obj.WorkspaceId, "Denied", "Missing reveal grant or insufficient clearance.", ct);
                await RecordAuditAsync(user.UserId, "REVEAL_SENSITIVE_RELATIONSHIP_LIST", "CatalogRelationship", null, null, "Denied", "Object detail reveal was denied.", ct);
                return ServiceResult<CatalogObjectDetailDto>.Fail(403, "SENSITIVE_REVEAL_DENIED", "You are not authorized to reveal sensitive fields for this object.");
            }

            allowReveal = true;
            await RecordAuditAsync(user.UserId, "REVEAL_SENSITIVE", "CatalogObject", id, obj.WorkspaceId, "Allowed", "Authorized sensitive detail reveal.", ct);
        }

        string? visibleParentKey = null;
        if (obj.ParentObject is not null)
        {
            var parentGrants = await db.ObjectReuseGrants.AsNoTracking().Where(g => g.ObjectId == obj.ParentObject.Id).ToListAsync(ct);
            if (policy.CanReadObject(user, obj.ParentObject, parentGrants, utcNow, out _))
            {
                visibleParentKey = obj.ParentObject.ObjectKey;
            }
        }

        // Scoped direct containment children (BR-006: only authorized direct children).
        var rawChildren = await db.CatalogObjects
            .AsNoTracking()
            .Include(c => c.ObjectType)
            .Include(c => c.ReuseGrants)
            .Where(c => c.ParentObjectId == obj.Id && c.Lifecycle == RecordLifecycle.Active)
            .OrderBy(c => c.ObjectKey)
            .ToListAsync(ct);

        var children = rawChildren
            .Where(c => policy.CanReadObject(user, c, c.ReuseGrants, utcNow, out _))
            .Select(c => new ChildObjectRefDto(c.Id, c.ObjectKey, c.Title, c.ObjectType.Key, c.ObjectType.Category, c.Classification.ToString()))
            .ToList();

        var rawRels = await db.CatalogRelationships
            .AsNoTracking()
            .Include(r => r.SourceObject).ThenInclude(o => o.ReuseGrants)
            .Include(r => r.TargetObject).ThenInclude(o => o.ReuseGrants)
            .Include(r => r.RelationshipType)
            .Include(r => r.Workspace)
            .Where(r => r.Lifecycle == RecordLifecycle.Active && (r.SourceObjectId == obj.Id || r.TargetObjectId == obj.Id))
            .OrderBy(r => r.RelationshipKey)
            .ToListAsync(ct);

        var outgoing = new List<RelationshipDto>();
        var incoming = new List<RelationshipDto>();
        foreach (var rel in rawRels)
        {
            if (!policy.CanReadRelationship(user, rel, rel.SourceObject.ReuseGrants, rel.TargetObject.ReuseGrants, utcNow))
            {
                continue;
            }

            var canReveal = policy.CanRevealSensitive(user, rel.WorkspaceId);
            if (allowReveal)
            {
                TrackRelationshipReveal(user, rel, canReveal);
            }

            var dto = CatalogProjectionMapper.ToRelationshipDto(rel, allowReveal && canReveal, canReveal);
            if (rel.SourceObjectId == obj.Id)
            {
                outgoing.Add(dto);
            }
            else
            {
                incoming.Add(dto);
            }
        }

        // Only disclose reuse grants for workspaces visible to the caller (or home workspace admins/editors).
        var canSeeAllGrants = user.HasWorkspaceAccess(obj.WorkspaceId, WorkspaceRole.Editor);
        var grants = obj.ReuseGrants
            .Where(g => g.IsCurrentlyEffective(utcNow) && (canSeeAllGrants || user.HasWorkspaceAccess(g.TargetWorkspaceId)))
            .OrderBy(g => g.TargetWorkspace.Key)
            .Select(g => new ReuseGrantDto(
                g.Id,
                g.ObjectId,
                obj.ObjectKey,
                g.TargetWorkspaceId,
                g.TargetWorkspace.Key,
                g.TargetWorkspace.Name,
                g.GrantedBy,
                g.Reason,
                g.IsActive,
                g.CreatedAtUtc,
                g.ExpiresAtUtc))
            .ToList();

        if (allowReveal)
        {
            await db.SaveChangesAsync(ct);
        }

        var summary = CatalogProjectionMapper.ToSummary(obj, isReusedViaGrant, allowReveal, visibleParentKey,
            policy.CanRevealSensitive(user, obj.WorkspaceId));
        var detail = new CatalogObjectDetailDto(
            Object: summary,
            Description: obj.Description,
            AttributesJson: obj.AttributesJson,
            CanEdit: policy.CanEditObject(user, obj),
            CanManageReuseGrants: policy.CanManageReuseGrants(user, obj),
            DirectChildren: children,
            OutgoingRelationships: outgoing,
            IncomingRelationships: incoming,
            ReuseGrants: grants);

        return ServiceResult<CatalogObjectDetailDto>.Ok(detail);
    }

    public async Task<ServiceResult<CatalogObjectDetailDto>> CloneObjectAsync(
        UserContext user, Guid sourceId, CloneObjectRequest request, CancellationToken ct)
    {
        var source = await db.CatalogObjects.AsNoTracking()
            .Include(o => o.ObjectType)
            .Include(o => o.ReuseGrants)
            .FirstOrDefaultAsync(o => o.Id == sourceId && o.Lifecycle == RecordLifecycle.Active, ct);
        if (source is null || !policy.CanReadObject(user, source, source.ReuseGrants, DateTime.UtcNow, out _))
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(404, "OBJECT_NOT_FOUND", "Catalog object not found.");
        }

        if (!policy.CanUseObjectInWorkspace(user, source, request.WorkspaceId, source.ReuseGrants, DateTime.UtcNow))
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(403, "CLONE_SCOPE_DENIED", "The source is unavailable for cloning in the destination workspace.");
        }

        // Only explicitly cloneable attributes are carried forward, never legacy free-form JSON.
        var schema = ReadAttributeSchema(source.ObjectType);
        using var attributes = JsonDocument.Parse(source.AttributesJson);
        var copied = attributes.RootElement.EnumerateObject()
            .Where(attribute => schema.TryGetValue(attribute.Name, out var rule) && rule.CopyOnClone)
            .ToDictionary(attribute => attribute.Name, attribute => attribute.Value);
        var create = new CreateObjectRequest(
            request.ObjectKey, request.Title, string.Empty, source.ObjectType.Key, request.WorkspaceId,
            request.ParentObjectId, string.Empty, source.Environment, source.Classification, null, null,
            JsonSerializer.Serialize(copied));
        return await CreateObjectAsync(user, create, ct);
    }

    public async Task<ServiceResult<CatalogObjectDetailDto>> CreateObjectAsync(
        UserContext user,
        CreateObjectRequest request,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Classification))
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(422, "INVALID_CLASSIFICATION", "Classification is invalid.");
        }

        if (string.IsNullOrWhiteSpace(request.ObjectKey) || string.IsNullOrWhiteSpace(request.Title)
            || request.ObjectKey.Trim().Length > 64 || request.Title.Trim().Length > 200)
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(
                422, "VALIDATION_ERROR", "Object key and title are required and must fit their catalog limits.");
        }

        var unsafeError = SecurityInputSanitizer.ValidateFirstUnsafe(
            (request.ObjectKey, "objectKey"),
            (request.Title, "title"),
            (request.Description, "description"),
            (request.OwnerTeam, "ownerTeam"),
            (request.Environment, "environment"),
            (request.SensitiveEndpoint, "sensitiveEndpoint"),
            (request.SensitiveNotes, "sensitiveNotes"));
        if (unsafeError is not null)
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(422, "UNSAFE_INPUT_REJECTED", unsafeError);
        }

        var wsGrant = user.GetWorkspaceGrant(request.WorkspaceId);
        if (wsGrant is null || wsGrant.Role < WorkspaceRole.Editor)
        {
            await RecordAuditAsync(user.UserId, "CREATE_OBJECT", "CatalogObject", null, request.WorkspaceId, "Denied", "Caller lacks Editor role in workspace.", ct);
            return ServiceResult<CatalogObjectDetailDto>.Fail(403, "WORKSPACE_EDIT_DENIED", "Editor role in the target workspace is required to create objects.");
        }

        if (wsGrant.Clearance < request.Classification)
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(403, "CLEARANCE_INSUFFICIENT", "Caller clearance is lower than the requested object classification.");
        }

        var objectType = await db.ObjectTypes.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Key == (request.ObjectTypeKey ?? string.Empty).Trim() && t.IsActive, ct);
        if (objectType is null)
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(422, "INVALID_OBJECT_TYPE", $"Unknown or inactive object type '{request.ObjectTypeKey}'.");
        }

        var normalizedKey = request.ObjectKey.Trim().ToUpperInvariant();
        if (await db.CatalogObjects.AnyAsync(o => o.ObjectKey == normalizedKey, ct))
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(409, "DUPLICATE_OBJECT_KEY", $"An object with key '{normalizedKey}' already exists.");
        }

        var attributesJson = string.IsNullOrWhiteSpace(request.AttributesJson) ? "{}" : request.AttributesJson.Trim();
        if (!AreAttributesValid(attributesJson, objectType))
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(422, "INVALID_ATTRIBUTES_JSON", "Attributes must match the object type schema.");
        }

        if (request.ParentObjectId.HasValue)
        {
            var parent = await db.CatalogObjects
                .AsNoTracking()
                .Include(p => p.ObjectType)
                .FirstOrDefaultAsync(p => p.Id == request.ParentObjectId.Value && p.Lifecycle == RecordLifecycle.Active, ct);

            if (parent is null)
            {
                return ServiceResult<CatalogObjectDetailDto>.Fail(422, "INVALID_PARENT", "Specified parent object does not exist.");
            }

            if (parent.Classification > wsGrant.Clearance)
            {
                return ServiceResult<CatalogObjectDetailDto>.Fail(422, "INVALID_PARENT", "Specified parent object does not exist.");
            }

            if (parent.WorkspaceId != request.WorkspaceId)
            {
                return ServiceResult<CatalogObjectDetailDto>.Fail(422, "CROSS_WORKSPACE_PARENT_FORBIDDEN", "Canonical containment parent must belong to the same workspace.");
            }

            if (objectType.AllowedParentTypeKeys.Length > 0 && !objectType.AllowedParentTypeKeys.Contains(parent.ObjectType.Key, StringComparer.OrdinalIgnoreCase))
            {
                return ServiceResult<CatalogObjectDetailDto>.Fail(422, "INVALID_PARENT_TYPE", $"Object type '{objectType.Key}' cannot be contained under parent type '{parent.ObjectType.Key}'.");
            }
        }

        var now = DateTime.UtcNow;
        var entity = new CatalogObject
        {
            Id = Guid.NewGuid(),
            ObjectKey = normalizedKey,
            ObjectTypeId = objectType.Id,
            WorkspaceId = request.WorkspaceId,
            ParentObjectId = request.ParentObjectId,
            Title = request.Title.Trim(),
            Description = (request.Description ?? string.Empty).Trim(),
            OwnerTeam = string.IsNullOrWhiteSpace(request.OwnerTeam) ? "Unassigned" : request.OwnerTeam.Trim(),
            Environment = string.IsNullOrWhiteSpace(request.Environment) ? "Synthetic" : request.Environment.Trim(),
            Classification = request.Classification,
            Lifecycle = RecordLifecycle.Active,
            SensitiveEndpoint = policy.CanRevealSensitive(user, request.WorkspaceId) ? request.SensitiveEndpoint?.Trim() : null,
            SensitiveNotes = policy.CanRevealSensitive(user, request.WorkspaceId) ? request.SensitiveNotes?.Trim() : null,
            AttributesJson = attributesJson,
            RowVersion = 1,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };

        db.CatalogObjects.Add(entity);
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "CREATE_OBJECT",
            TargetType = "CatalogObject",
            TargetId = entity.Id,
            WorkspaceId = entity.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Created {entity.ObjectKey} ({objectType.Key}, {entity.Classification}).",
            OccurredAtUtc = now,
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(409, "DUPLICATE_OBJECT_KEY", "An object with this key already exists.");
        }

        var created = await GetObjectDetailAsync(user, entity.Id, revealSensitive: false, ct);
        return ServiceResult<CatalogObjectDetailDto>.Created(created.Value!);
    }

    public async Task<ServiceResult<CatalogObjectDetailDto>> UpdateObjectAsync(
        UserContext user,
        Guid id,
        UpdateObjectRequest request,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Classification))
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(422, "INVALID_CLASSIFICATION", "Classification is invalid.");
        }

        var unsafeUpdate = SecurityInputSanitizer.ValidateFirstUnsafe(
            (request.Title, "title"),
            (request.Description, "description"),
            (request.OwnerTeam, "ownerTeam"),
            (request.Environment, "environment"),
            (request.SensitiveEndpoint, "sensitiveEndpoint"),
            (request.SensitiveNotes, "sensitiveNotes"));
        if (unsafeUpdate is not null)
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(422, "UNSAFE_INPUT_REJECTED", unsafeUpdate);
        }

        var obj = await db.CatalogObjects.Include(o => o.ObjectType).Include(o => o.ReuseGrants)
            .FirstOrDefaultAsync(o => o.Id == id, ct);
        if (!CanSeeObject(user, obj, DateTime.UtcNow))
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(404, "OBJECT_NOT_FOUND", "Catalog object not found.");
        }

        if (!policy.CanEditObject(user, obj))
        {
            await RecordAuditAsync(user.UserId, "UPDATE_OBJECT", "CatalogObject", id, obj.WorkspaceId, "Denied", "Caller lacks edit permission in home workspace.", ct);
            return ServiceResult<CatalogObjectDetailDto>.Fail(403, "OBJECT_EDIT_DENIED", "You do not have permission to edit this canonical object.");
        }

        var homeGrant = user.GetWorkspaceGrant(obj.WorkspaceId)!;
        if (homeGrant.Clearance < request.Classification)
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(403, "CLEARANCE_INSUFFICIENT", "Caller clearance is lower than requested classification.");
        }

        if (obj.RowVersion != request.ExpectedRowVersion)
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(409, "CONCURRENCY_CONFLICT", $"Expected rowVersion {request.ExpectedRowVersion}, but current rowVersion is {obj.RowVersion}.");
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(422, "VALIDATION_ERROR", "Title is required.");
        }

        var attributesJson = string.IsNullOrWhiteSpace(request.AttributesJson) ? obj.AttributesJson : request.AttributesJson.Trim();
        if (!AreAttributesValid(attributesJson, obj.ObjectType))
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(422, "INVALID_ATTRIBUTES_JSON", "Attributes must match the object type schema.");
        }

        obj.Title = request.Title.Trim();
        obj.Description = (request.Description ?? string.Empty).Trim();
        obj.OwnerTeam = string.IsNullOrWhiteSpace(request.OwnerTeam) ? obj.OwnerTeam : request.OwnerTeam.Trim();
        obj.Environment = string.IsNullOrWhiteSpace(request.Environment) ? obj.Environment : request.Environment.Trim();
        obj.Classification = request.Classification;
        obj.AttributesJson = attributesJson;

        if (policy.CanRevealSensitive(user, obj.WorkspaceId))
        {
            obj.SensitiveEndpoint = string.IsNullOrWhiteSpace(request.SensitiveEndpoint) ? null : request.SensitiveEndpoint.Trim();
            obj.SensitiveNotes = string.IsNullOrWhiteSpace(request.SensitiveNotes) ? null : request.SensitiveNotes.Trim();
        }

        obj.RowVersion += 1;
        obj.UpdatedAtUtc = DateTime.UtcNow;

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "UPDATE_OBJECT",
            TargetType = "CatalogObject",
            TargetId = obj.Id,
            WorkspaceId = obj.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Updated {obj.ObjectKey} to rowVersion {obj.RowVersion}.",
            OccurredAtUtc = obj.UpdatedAtUtc,
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(409, "CONCURRENCY_CONFLICT", "Concurrent update conflict detected.");
        }

        return await GetObjectDetailAsync(user, obj.Id, revealSensitive: false, ct);
    }

    public async Task<ServiceResult<CatalogObjectDetailDto>> RetireObjectAsync(
        UserContext user, Guid id, RetireObjectRequest request, CancellationToken ct)
    {
        var obj = await db.CatalogObjects.Include(o => o.ReuseGrants).FirstOrDefaultAsync(o => o.Id == id, ct);
        if (!CanSeeObject(user, obj, DateTime.UtcNow))
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(404, "OBJECT_NOT_FOUND", "Catalog object not found.");
        }
        if (!policy.CanEditObject(user, obj))
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(403, "OBJECT_EDIT_DENIED", "You do not have permission to retire this canonical object.");
        }
        if (obj.RowVersion != request.ExpectedRowVersion)
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(409, "CONCURRENCY_CONFLICT", "The catalog object changed. Reload and retry.");
        }
        if (obj.Lifecycle == RecordLifecycle.Retired)
        {
            return await GetObjectDetailAsync(user, id, revealSensitive: false, ct);
        }

        obj.Lifecycle = RecordLifecycle.Retired;
        obj.RowVersion++;
        obj.UpdatedAtUtc = DateTime.UtcNow;
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "RETIRE_OBJECT",
            TargetType = "CatalogObject",
            TargetId = id,
            WorkspaceId = obj.WorkspaceId,
            Outcome = "Allowed",
            OccurredAtUtc = obj.UpdatedAtUtc,
        });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(409, "CONCURRENCY_CONFLICT", "The catalog object changed. Reload and retry.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { ConstraintName: "ck_builder_object_in_use" })
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(409, "OBJECT_IN_USE", "Remove the object from active diagrams before retiring it.");
        }

        return await GetObjectDetailAsync(user, id, revealSensitive: false, ct);
    }

    public async Task<ServiceResult<CatalogObjectDetailDto>> MoveObjectAsync(
        UserContext user,
        Guid id,
        MoveObjectRequest request,
        CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var obj = await db.CatalogObjects
            .Include(o => o.ObjectType)
            .Include(o => o.ReuseGrants)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        if (!CanSeeObject(user, obj, DateTime.UtcNow))
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(404, "OBJECT_NOT_FOUND", "Catalog object not found.");
        }

        if (!policy.CanEditObject(user, obj))
        {
            await tx.RollbackAsync(ct);
            await RecordAuditAsync(user.UserId, "MOVE_OBJECT", "CatalogObject", id, obj.WorkspaceId, "Denied", "Caller lacks move permission.", ct);
            return ServiceResult<CatalogObjectDetailDto>.Fail(403, "OBJECT_MOVE_DENIED", "You do not have permission to move this object.");
        }

        if (obj.RowVersion != request.ExpectedRowVersion)
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(409, "CONCURRENCY_CONFLICT", $"Expected rowVersion {request.ExpectedRowVersion}, but current rowVersion is {obj.RowVersion}.");
        }

        if (request.NewParentObjectId == obj.Id)
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(422, "CONTAINMENT_CYCLE", "An object cannot be its own containment parent.");
        }

        if (request.NewParentObjectId.HasValue)
        {
            var newParent = await db.CatalogObjects
                .Include(p => p.ObjectType)
                .Include(p => p.ReuseGrants)
                .FirstOrDefaultAsync(p => p.Id == request.NewParentObjectId.Value && p.Lifecycle == RecordLifecycle.Active, ct);

            if (!CanSeeObject(user, newParent, DateTime.UtcNow))
            {
                return ServiceResult<CatalogObjectDetailDto>.Fail(422, "INVALID_PARENT", "Target parent object does not exist.");
            }

            if (newParent.Classification > user.GetWorkspaceGrant(obj.WorkspaceId)!.Clearance)
            {
                return ServiceResult<CatalogObjectDetailDto>.Fail(422, "INVALID_PARENT", "Target parent object does not exist.");
            }

            if (newParent.WorkspaceId != obj.WorkspaceId)
            {
                return ServiceResult<CatalogObjectDetailDto>.Fail(422, "CROSS_WORKSPACE_PARENT_FORBIDDEN", "Containment parent must reside in the same workspace.");
            }

            if (obj.ObjectType.AllowedParentTypeKeys.Length > 0
                && !obj.ObjectType.AllowedParentTypeKeys.Contains(newParent.ObjectType.Key, StringComparer.OrdinalIgnoreCase))
            {
                return ServiceResult<CatalogObjectDetailDto>.Fail(422, "INVALID_PARENT_TYPE", $"Object type '{obj.ObjectType.Key}' cannot be moved under '{newParent.ObjectType.Key}'.");
            }

            // Walk ancestors to detect multi-hop cycles before commit (backed additionally by DB trigger).
            var cursorId = newParent.ParentObjectId;
            var visited = new HashSet<Guid> { newParent.Id };
            while (cursorId.HasValue)
            {
                if (cursorId.Value == obj.Id)
                {
                    return ServiceResult<CatalogObjectDetailDto>.Fail(422, "CONTAINMENT_CYCLE", "Moving this object under one of its descendants would create a containment cycle.");
                }

                if (!visited.Add(cursorId.Value))
                {
                    return ServiceResult<CatalogObjectDetailDto>.Fail(422, "CONTAINMENT_CYCLE", "Containment cycle detected in ancestry.");
                }

                cursorId = await db.CatalogObjects
                    .Where(x => x.Id == cursorId.Value)
                    .Select(x => x.ParentObjectId)
                    .FirstOrDefaultAsync(ct);
            }
        }

        obj.ParentObjectId = request.NewParentObjectId;
        obj.RowVersion += 1;
        obj.UpdatedAtUtc = DateTime.UtcNow;

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "MOVE_OBJECT",
            TargetType = "CatalogObject",
            TargetId = obj.Id,
            WorkspaceId = obj.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Moved {obj.ObjectKey} under parent {request.NewParentObjectId?.ToString() ?? "ROOT"}.",
            OccurredAtUtc = obj.UpdatedAtUtc,
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (Exception ex) when (ex.GetBaseException() is PostgresException { SqlState: PostgresErrorCodes.CheckViolation })
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(422, "CONTAINMENT_CYCLE", "Containment cycle rejected by database constraint.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(409, "CONCURRENCY_CONFLICT", "The catalog object changed. Reload and retry.");
        }
        catch (Exception ex) when (ex.GetBaseException() is PostgresException
        { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected })
        {
            return ServiceResult<CatalogObjectDetailDto>.Fail(409, "CONCURRENCY_CONFLICT", "Concurrent hierarchy move conflict; please retry.");
        }

        return await GetObjectDetailAsync(user, obj.Id, revealSensitive: false, ct);
    }

    public async Task<ServiceResult<IReadOnlyList<RelationshipDto>>> ListRelationshipsAsync(
        UserContext user,
        Guid? workspaceId,
        Guid? objectId,
        bool revealSensitive,
        CancellationToken ct)
    {
        if (revealSensitive && !policy.CanRequestRevealGlobally(user))
        {
            await RecordAuditAsync(user.UserId, "REVEAL_SENSITIVE_RELATIONSHIP_LIST", "CatalogRelationship", null, workspaceId, "Denied", "Caller lacks relationship reveal permission.", ct);
            return ServiceResult<IReadOnlyList<RelationshipDto>>.Fail(403, "SENSITIVE_REVEAL_DENIED", "Caller is not authorized to reveal sensitive relationship details.");
        }

        if (workspaceId.HasValue && !user.HasWorkspaceAccess(workspaceId.Value))
        {
            if (revealSensitive)
            {
                await RecordAuditAsync(user.UserId, "REVEAL_SENSITIVE_RELATIONSHIP_LIST", "CatalogRelationship", null, workspaceId, "Denied", "Relationship workspace unavailable to caller.", ct);
            }
            return ServiceResult<IReadOnlyList<RelationshipDto>>.Fail(403, "WORKSPACE_ACCESS_DENIED", "Caller does not have access to the requested workspace.");
        }

        var utcNow = DateTime.UtcNow;
        if (objectId.HasValue)
        {
            var subject = await db.CatalogObjects.AsNoTracking().Include(o => o.ReuseGrants)
                .FirstOrDefaultAsync(o => o.Id == objectId.Value, ct);
            if (!CanSeeObject(user, subject, utcNow))
            {
                if (revealSensitive)
                {
                    await RecordAuditAsync(user.UserId, "REVEAL_SENSITIVE_RELATIONSHIP_LIST", "CatalogRelationship", null, workspaceId, "Denied", "Relationship filter object unavailable to caller.", ct);
                }
                return ServiceResult<IReadOnlyList<RelationshipDto>>.Fail(404, "OBJECT_NOT_FOUND", "Catalog object not found.");
            }
        }

        if (revealSensitive && workspaceId is Guid scopedWorkspace && !policy.CanRevealSensitive(user, scopedWorkspace))
        {
            await RecordAuditAsync(user.UserId, "REVEAL_SENSITIVE_RELATIONSHIP_LIST", "CatalogRelationship", null, workspaceId, "Denied", "Caller lacks reveal permission in the requested workspace.", ct);
            return ServiceResult<IReadOnlyList<RelationshipDto>>.Fail(403, "SENSITIVE_REVEAL_DENIED", "Caller is not authorized to reveal sensitive relationship details.");
        }

        var query = db.CatalogRelationships
            .AsNoTracking()
            .Include(r => r.SourceObject).ThenInclude(o => o.ReuseGrants)
            .Include(r => r.TargetObject).ThenInclude(o => o.ReuseGrants)
            .Include(r => r.RelationshipType)
            .Include(r => r.Workspace)
            .Where(r => r.Lifecycle == RecordLifecycle.Active);

        if (workspaceId.HasValue)
        {
            query = query.Where(r => r.WorkspaceId == workspaceId.Value);
        }

        if (objectId.HasValue)
        {
            query = query.Where(r => r.SourceObjectId == objectId.Value || r.TargetObjectId == objectId.Value);
        }

        var items = await query.OrderBy(r => r.RelationshipKey).ToListAsync(ct);
        var visible = new List<RelationshipDto>();

        foreach (var rel in items)
        {
            if (!policy.CanReadRelationship(user, rel, rel.SourceObject.ReuseGrants, rel.TargetObject.ReuseGrants, utcNow))
            {
                continue;
            }

            var canReveal = policy.CanRevealSensitive(user, rel.WorkspaceId);
            if (revealSensitive)
            {
                TrackRelationshipReveal(user, rel, canReveal);
            }
            visible.Add(CatalogProjectionMapper.ToRelationshipDto(rel, revealSensitive && canReveal, canReveal));
        }

        if (revealSensitive)
        {
            await RecordAuditAsync(user.UserId, "REVEAL_SENSITIVE_RELATIONSHIP_LIST", "CatalogRelationship", null, workspaceId, "Allowed", "Relationship reveal request evaluated within authorized scope.", ct);
        }

        return ServiceResult<IReadOnlyList<RelationshipDto>>.Ok(visible);
    }

    public async Task<ServiceResult<RelationshipDto>> CreateRelationshipAsync(
        UserContext user,
        CreateRelationshipRequest request,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Classification))
        {
            return ServiceResult<RelationshipDto>.Fail(422, "INVALID_CLASSIFICATION", "Classification is invalid.");
        }

        if (string.IsNullOrWhiteSpace(request.RelationshipKey))
        {
            return ServiceResult<RelationshipDto>.Fail(422, "VALIDATION_ERROR", "RelationshipKey is required.");
        }

        var unsafeRel = SecurityInputSanitizer.ValidateFirstUnsafe(
            (request.RelationshipKey, "relationshipKey"),
            (request.Protocol, "protocol"),
            (request.ChannelOrPort, "channelOrPort"),
            (request.Purpose, "purpose"),
            (request.SensitiveDetails, "sensitiveDetails"));
        if (unsafeRel is not null)
        {
            return ServiceResult<RelationshipDto>.Fail(422, "UNSAFE_INPUT_REJECTED", unsafeRel);
        }

        if (request.SourceObjectId == request.TargetObjectId)
        {
            return ServiceResult<RelationshipDto>.Fail(422, "SELF_RELATIONSHIP_FORBIDDEN", "Source and target objects must be distinct.");
        }

        var wsGrant = user.GetWorkspaceGrant(request.WorkspaceId);
        if (wsGrant is null || wsGrant.Role < WorkspaceRole.Editor)
        {
            await RecordAuditAsync(user.UserId, "CREATE_RELATIONSHIP", "CatalogRelationship", null, request.WorkspaceId, "Denied", "Caller lacks Editor role in workspace.", ct);
            return ServiceResult<RelationshipDto>.Fail(403, "WORKSPACE_EDIT_DENIED", "Editor role in the relationship workspace is required.");
        }

        if (wsGrant.Clearance < request.Classification)
        {
            return ServiceResult<RelationshipDto>.Fail(403, "CLEARANCE_INSUFFICIENT", "Caller clearance is lower than relationship classification.");
        }

        var relType = await db.RelationshipTypes.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Key == request.RelationshipTypeKey.Trim(), ct);
        if (relType is null)
        {
            return ServiceResult<RelationshipDto>.Fail(422, "INVALID_RELATIONSHIP_TYPE", $"Unknown relationship type '{request.RelationshipTypeKey}'.");
        }

        var normalizedKey = request.RelationshipKey.Trim().ToUpperInvariant();
        if (await db.CatalogRelationships.AnyAsync(r => r.RelationshipKey == normalizedKey, ct))
        {
            return ServiceResult<RelationshipDto>.Fail(409, "DUPLICATE_RELATIONSHIP_KEY", $"Relationship key '{normalizedKey}' already exists.");
        }

        var source = await db.CatalogObjects
            .AsNoTracking()
            .Include(o => o.ObjectType)
            .Include(o => o.ReuseGrants)
            .FirstOrDefaultAsync(o => o.Id == request.SourceObjectId && o.Lifecycle == RecordLifecycle.Active, ct);

        var target = await db.CatalogObjects
            .AsNoTracking()
            .Include(o => o.ObjectType)
            .Include(o => o.ReuseGrants)
            .FirstOrDefaultAsync(o => o.Id == request.TargetObjectId && o.Lifecycle == RecordLifecycle.Active, ct);

        var utcNow = DateTime.UtcNow;
        if (!CanSeeObject(user, source, utcNow) || !CanSeeObject(user, target, utcNow))
        {
            return ServiceResult<RelationshipDto>.Fail(404, "ENDPOINT_NOT_FOUND", "A relationship endpoint is unavailable.");
        }

        // Enforce explicit cross-workspace reuse grants for both endpoints!
        if (!policy.CanUseObjectInWorkspace(user, source, request.WorkspaceId, source.ReuseGrants, utcNow))
        {
            await RecordAuditAsync(user.UserId, "CREATE_RELATIONSHIP", "CatalogRelationship", source.Id, request.WorkspaceId, "Denied", "Unauthorized cross-workspace reuse of source object.", ct);
            return ServiceResult<RelationshipDto>.Fail(403, "CROSS_WORKSPACE_REUSE_DENIED", "Source object is not authorized for use in this workspace (missing explicit reuse grant or clearance).");
        }

        if (!policy.CanUseObjectInWorkspace(user, target, request.WorkspaceId, target.ReuseGrants, utcNow))
        {
            await RecordAuditAsync(user.UserId, "CREATE_RELATIONSHIP", "CatalogRelationship", target.Id, request.WorkspaceId, "Denied", "Unauthorized cross-workspace reuse of target object.", ct);
            return ServiceResult<RelationshipDto>.Fail(403, "CROSS_WORKSPACE_REUSE_DENIED", "Target object is not authorized for use in this workspace (missing explicit reuse grant or clearance).");
        }

        // Enforce typed relationship endpoint compatibility (FR-REL-001, AC-009).
        if (!relType.AllowedSourceTypeKeys.Contains(source.ObjectType.Key, StringComparer.OrdinalIgnoreCase))
        {
            return ServiceResult<RelationshipDto>.Fail(
                422,
                "INVALID_RELATIONSHIP_ENDPOINT",
                $"Relationship type '{relType.Key}' does not allow source type '{source.ObjectType.Key}'. Allowed: {string.Join(", ", relType.AllowedSourceTypeKeys)}.");
        }

        if (!relType.AllowedTargetTypeKeys.Contains(target.ObjectType.Key, StringComparer.OrdinalIgnoreCase))
        {
            return ServiceResult<RelationshipDto>.Fail(
                422,
                "INVALID_RELATIONSHIP_ENDPOINT",
                $"Relationship type '{relType.Key}' does not allow target type '{target.ObjectType.Key}'. Allowed: {string.Join(", ", relType.AllowedTargetTypeKeys)}.");
        }

        var entity = new CatalogRelationship
        {
            Id = Guid.NewGuid(),
            RelationshipKey = normalizedKey,
            SourceObjectId = source.Id,
            TargetObjectId = target.Id,
            RelationshipTypeId = relType.Id,
            WorkspaceId = request.WorkspaceId,
            Protocol = string.IsNullOrWhiteSpace(request.Protocol) ? "Unspecified" : request.Protocol.Trim(),
            ChannelOrPort = (request.ChannelOrPort ?? string.Empty).Trim(),
            Purpose = (request.Purpose ?? string.Empty).Trim(),
            Criticality = string.IsNullOrWhiteSpace(request.Criticality) ? "Standard" : request.Criticality.Trim(),
            Classification = request.Classification,
            SensitiveDetails = policy.CanRevealSensitive(user, request.WorkspaceId) && !string.IsNullOrWhiteSpace(request.SensitiveDetails)
                ? request.SensitiveDetails.Trim()
                : null,
            Lifecycle = RecordLifecycle.Active,
            RowVersion = 1,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow,
        };

        db.CatalogRelationships.Add(entity);
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "CREATE_RELATIONSHIP",
            TargetType = "CatalogRelationship",
            TargetId = entity.Id,
            WorkspaceId = entity.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Created {entity.RelationshipKey}: {source.ObjectKey} --[{relType.Key}]--> {target.ObjectKey}.",
            OccurredAtUtc = utcNow,
        });

        await db.SaveChangesAsync(ct);

        var loaded = await db.CatalogRelationships
            .AsNoTracking()
            .Include(r => r.SourceObject)
            .Include(r => r.TargetObject)
            .Include(r => r.RelationshipType)
            .Include(r => r.Workspace)
            .FirstAsync(r => r.Id == entity.Id, ct);

        return ServiceResult<RelationshipDto>.Created(CatalogProjectionMapper.ToRelationshipDto(loaded, revealSensitive: false));
    }

    public async Task<ServiceResult<ReuseGrantDto>> CreateReuseGrantAsync(
        UserContext user,
        Guid objectId,
        CreateReuseGrantRequest request,
        CancellationToken ct)
    {
        var obj = await db.CatalogObjects
            .AsNoTracking()
            .Include(o => o.ReuseGrants)
            .FirstOrDefaultAsync(o => o.Id == objectId && o.Lifecycle == RecordLifecycle.Active, ct);

        if (!CanSeeObject(user, obj, DateTime.UtcNow))
        {
            return ServiceResult<ReuseGrantDto>.Fail(404, "OBJECT_NOT_FOUND", "Catalog object not found.");
        }

        if (!policy.CanManageReuseGrants(user, obj))
        {
            await RecordAuditAsync(user.UserId, "GRANT_REUSE", "ObjectReuseGrant", objectId, obj.WorkspaceId, "Denied", "Admin role in object home workspace required.", ct);
            return ServiceResult<ReuseGrantDto>.Fail(403, "REUSE_GRANT_DENIED", "Admin role in the object's home workspace is required to grant cross-workspace reuse.");
        }

        if (request.TargetWorkspaceId == obj.WorkspaceId)
        {
            return ServiceResult<ReuseGrantDto>.Fail(422, "SAME_WORKSPACE_GRANT", "Object already belongs to the target workspace.");
        }

        var targetWs = await db.Workspaces.AsNoTracking().FirstOrDefaultAsync(w => w.Id == request.TargetWorkspaceId, ct);
        if (targetWs is null)
        {
            return ServiceResult<ReuseGrantDto>.Fail(422, "INVALID_WORKSPACE", "Target workspace does not exist.");
        }

        var existing = await db.ObjectReuseGrants
            .FirstOrDefaultAsync(g => g.ObjectId == objectId && g.TargetWorkspaceId == request.TargetWorkspaceId, ct);

        var now = DateTime.UtcNow;
        if (existing is not null)
        {
            existing.IsActive = true;
            existing.Reason = string.IsNullOrWhiteSpace(request.Reason) ? existing.Reason : request.Reason.Trim();
            existing.ExpiresAtUtc = request.ExpiresAtUtc;
            existing.GrantedBy = user.UserId;
        }
        else
        {
            existing = new ObjectReuseGrant
            {
                Id = Guid.NewGuid(),
                ObjectId = objectId,
                TargetWorkspaceId = request.TargetWorkspaceId,
                GrantedBy = user.UserId,
                Reason = string.IsNullOrWhiteSpace(request.Reason) ? "Explicit cross-workspace reuse grant." : request.Reason.Trim(),
                IsActive = true,
                CreatedAtUtc = now,
                ExpiresAtUtc = request.ExpiresAtUtc,
            };
            db.ObjectReuseGrants.Add(existing);
        }

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "GRANT_REUSE",
            TargetType = "ObjectReuseGrant",
            TargetId = existing.Id,
            WorkspaceId = obj.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Granted reuse of {obj.ObjectKey} to workspace {targetWs.Key}.",
            OccurredAtUtc = now,
        });

        await db.SaveChangesAsync(ct);

        return ServiceResult<ReuseGrantDto>.Created(new ReuseGrantDto(
            existing.Id,
            existing.ObjectId,
            obj.ObjectKey,
            existing.TargetWorkspaceId,
            targetWs.Key,
            targetWs.Name,
            existing.GrantedBy,
            existing.Reason,
            existing.IsActive,
            existing.CreatedAtUtc,
            existing.ExpiresAtUtc));
    }

    private bool CanSeeObject(UserContext user, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] CatalogObject? obj, DateTime utcNow) =>
        obj is not null && policy.CanReadObject(user, obj, obj.ReuseGrants, utcNow, out _);

    private void TrackRelationshipReveal(UserContext user, CatalogRelationship relationship, bool allowed) =>
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "REVEAL_SENSITIVE_RELATIONSHIP",
            TargetType = "CatalogRelationship",
            TargetId = relationship.Id,
            WorkspaceId = relationship.WorkspaceId,
            Outcome = allowed ? "Allowed" : "Denied",
            DetailsRedacted = allowed ? "Relationship reveal authorized." : "Relationship reveal permission denied.",
            OccurredAtUtc = DateTime.UtcNow,
        });

    private async Task RecordAuditAsync(
        string actorId,
        string action,
        string targetType,
        Guid? targetId,
        Guid? workspaceId,
        string outcome,
        string detailsRedacted,
        CancellationToken ct)
    {
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = actorId,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            WorkspaceId = workspaceId,
            Outcome = outcome,
            DetailsRedacted = detailsRedacted,
            OccurredAtUtc = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(ct);
    }

    private static Dictionary<string, CatalogAttributeRule> ReadAttributeSchema(ObjectType type) =>
        JsonSerializer.Deserialize<Dictionary<string, CatalogAttributeRule>>(type.AttributeSchemaJson) ?? [];

    private static bool AreAttributesValid(string json, ObjectType type)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object || json.Length > 32_768)
            {
                return false;
            }

            var schema = ReadAttributeSchema(type);
            var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            foreach (var attribute in doc.RootElement.EnumerateObject())
            {
                if (!values.TryAdd(attribute.Name, attribute.Value))
                {
                    return false;
                }
            }
            if (schema.Count == 0) return true;
            if (values.Keys.Any(key => !schema.ContainsKey(key))) return false;

            return schema.All(pair =>
            {
                if (!values.TryGetValue(pair.Key, out var value)) return !pair.Value.Required;
                return pair.Value.Kind switch
                {
                    "string" => value.ValueKind == JsonValueKind.String,
                    "number" => value.ValueKind == JsonValueKind.Number,
                    "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
                    "enum" => value.ValueKind == JsonValueKind.String
                        && pair.Value.Options!.Contains(value.GetString(), StringComparer.Ordinal),
                    _ => false,
                };
            });
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
