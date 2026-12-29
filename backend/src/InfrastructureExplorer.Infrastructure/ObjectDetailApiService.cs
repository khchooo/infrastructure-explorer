using System.Data;
using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InfrastructureExplorer.Infrastructure;

public sealed record AncestorCrumbDto(Guid Id, string ObjectKey, string Title);

public sealed record ScopedInternalChildDto(
    Guid Id,
    string ObjectKey,
    string Title,
    string ObjectTypeKey,
    string Category,
    string OwnerTeam,
    string Classification,
    int DirectChildCount,
    int ProvidedApiCount);

public sealed record ScopedInternalEdgeDto(
    Guid RelationshipId,
    string RelationshipKey,
    Guid SourceObjectId,
    Guid TargetObjectId,
    string RelationshipTypeKey,
    string RelationshipTypeName,
    string Category,
    string Protocol,
    string ChannelOrPort,
    string Criticality);

public sealed record ScopedExternalDependencyDto(
    Guid RelationshipId,
    string RelationshipKey,
    string Direction,
    Guid CounterpartyId,
    string CounterpartyKey,
    string CounterpartyTitle,
    string CounterpartyTypeKey,
    string CounterpartyCategory,
    string RelationshipTypeKey,
    string RelationshipTypeName,
    string Protocol,
    string ChannelOrPort,
    string Criticality);

public sealed record ApiConsumerSummaryDto(Guid ObjectId, string ObjectKey, string Title, string UsagePurpose);

public sealed record ApiContractDto(
    Guid Id,
    string ApiKey,
    string Name,
    string Protocol,
    string ContractVersion,
    string EndpointPattern,
    string AuthScheme,
    string Description,
    string OwnerTeam,
    Guid WorkspaceId,
    string WorkspaceKey,
    Guid ProviderObjectId,
    string ProviderObjectKey,
    string ProviderObjectTitle,
    string Classification,
    ApiConsumerSummaryDto[] Consumers);

public sealed record CreateApiContractRequest(
    string ApiKey,
    string Name,
    string Protocol,
    string ContractVersion,
    string EndpointPattern,
    string AuthScheme,
    string Description,
    string OwnerTeam,
    Guid ProviderObjectId,
    DataClassification Classification);

public sealed record LinkApiConsumerRequest(Guid ConsumerObjectId, string UsagePurpose);

public sealed record ScopedObjectDetailDto(
    CatalogObjectSummaryDto Object,
    string Description,
    bool CanEdit,
    AncestorCrumbDto[] ParentChain,
    ScopedInternalChildDto[] InternalChildren,
    ScopedInternalEdgeDto[] InternalEdges,
    ScopedExternalDependencyDto[] ExternalUpstream,
    ScopedExternalDependencyDto[] ExternalDownstream,
    ApiContractDto[] ProvidedApis,
    ApiContractDto[] ConsumedApis,
    NodeProvenanceDto[] PublishedDiagrams);

public sealed class ObjectDetailApiService(
    ExplorerDbContext db,
    AuthorizationPolicyService policy,
    EnterpriseMapService enterpriseMap)
{
    public async Task<ServiceResult<ScopedObjectDetailDto>> GetScopedDetailAsync(
        UserContext user, Guid objectId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var obj = await db.CatalogObjects.AsNoTracking()
            .Include(o => o.ObjectType)
            .Include(o => o.Workspace)
            .Include(o => o.ParentObject)
            .Include(o => o.ReuseGrants)
            .FirstOrDefaultAsync(o => o.Id == objectId, ct);

        if (obj is null || !policy.CanReadObject(user, obj, obj.ReuseGrants, now, out var isReusedViaGrant))
        {
            return ServiceResult<ScopedObjectDetailDto>.Fail(404, "OBJECT_NOT_FOUND", "Catalog object not found.");
        }

        // Build authorized ancestor chain (bounded to prevent pathological depth).
        var parentChain = new List<AncestorCrumbDto>();
        var seenAncestors = new HashSet<Guid> { obj.Id };
        var cursorParentId = obj.ParentObjectId;
        while (cursorParentId.HasValue && parentChain.Count < 16 && seenAncestors.Add(cursorParentId.Value))
        {
            var ancestor = await db.CatalogObjects.AsNoTracking()
                .Include(o => o.ReuseGrants)
                .FirstOrDefaultAsync(o => o.Id == cursorParentId.Value, ct);
            if (ancestor is null || !policy.CanReadObject(user, ancestor, ancestor.ReuseGrants, now, out _))
            {
                break;
            }
            parentChain.Add(new AncestorCrumbDto(ancestor.Id, ancestor.ObjectKey, ancestor.Title));
            cursorParentId = ancestor.ParentObjectId;
        }
        parentChain.Reverse();

        string? visibleParentKey = parentChain.Count > 0 ? parentChain[^1].ObjectKey : null;

        // BR-006 / AC-005: Strictly authorized direct children ONLY (never peers, parents, or external systems).
        var rawChildren = await db.CatalogObjects.AsNoTracking()
            .Include(c => c.ObjectType)
            .Include(c => c.ReuseGrants)
            .Where(c => c.ParentObjectId == obj.Id && c.Lifecycle == RecordLifecycle.Active)
            .OrderBy(c => c.ObjectKey)
            .ToListAsync(ct);

        var authorizedChildren = rawChildren
            .Where(c => policy.CanReadObject(user, c, c.ReuseGrants, now, out _))
            .ToList();
        var childIds = authorizedChildren.Select(c => c.Id).ToHashSet();

        // Count authorized grandchildren per direct child so recursive drill-down never discloses hidden child counts.
        var grandChildCounts = new Dictionary<Guid, int>();
        if (childIds.Count > 0)
        {
            var rawGrandChildren = await db.CatalogObjects.AsNoTracking()
                .Include(c => c.ReuseGrants)
                .Where(c => c.ParentObjectId.HasValue && childIds.Contains(c.ParentObjectId.Value) && c.Lifecycle == RecordLifecycle.Active)
                .ToListAsync(ct);
            foreach (var gc in rawGrandChildren)
            {
                if (gc.ParentObjectId.HasValue && policy.CanReadObject(user, gc, gc.ReuseGrants, now, out _))
                {
                    grandChildCounts[gc.ParentObjectId.Value] = grandChildCounts.GetValueOrDefault(gc.ParentObjectId.Value) + 1;
                }
            }
        }

        // Load authorized API contracts once so we can count per-child provided APIs and populate provided/consumed lists.
        var allAuthorizedApis = await LoadAuthorizedApisAsync(user, now, ct);
        var apiCountByProvider = allAuthorizedApis
            .GroupBy(a => a.ProviderObjectId)
            .ToDictionary(g => g.Key, g => g.Count());

        var internalChildren = authorizedChildren
            .Select(c => new ScopedInternalChildDto(
                c.Id,
                c.ObjectKey,
                c.Title,
                c.ObjectType.Key,
                c.ObjectType.Category,
                c.OwnerTeam,
                c.Classification.ToString(),
                grandChildCounts.GetValueOrDefault(c.Id),
                apiCountByProvider.GetValueOrDefault(c.Id)))
            .ToArray();

        // Internal edges: ONLY active authorized relationships whose BOTH endpoints are direct children of obj.
        var internalEdges = new List<ScopedInternalEdgeDto>();
        if (childIds.Count > 1)
        {
            var rawInternalRels = await db.CatalogRelationships.AsNoTracking()
                .Include(r => r.SourceObject).ThenInclude(o => o.ReuseGrants)
                .Include(r => r.TargetObject).ThenInclude(o => o.ReuseGrants)
                .Include(r => r.RelationshipType)
                .Where(r => r.Lifecycle == RecordLifecycle.Active
                    && childIds.Contains(r.SourceObjectId)
                    && childIds.Contains(r.TargetObjectId))
                .OrderBy(r => r.RelationshipKey)
                .ToListAsync(ct);

            foreach (var rel in rawInternalRels)
            {
                if (policy.CanReadRelationship(user, rel, rel.SourceObject.ReuseGrants, rel.TargetObject.ReuseGrants, now))
                {
                    internalEdges.Add(new ScopedInternalEdgeDto(
                        rel.Id,
                        rel.RelationshipKey,
                        rel.SourceObjectId,
                        rel.TargetObjectId,
                        rel.RelationshipType.Key,
                        rel.RelationshipType.Name,
                        rel.RelationshipType.DefaultFlowCategory,
                        rel.Protocol,
                        rel.ChannelOrPort,
                        rel.Criticality));
                }
            }
        }

        // External dependencies: active authorized relationships involving obj where counterparty is NOT a direct child.
        var rawExtRels = await db.CatalogRelationships.AsNoTracking()
            .Include(r => r.SourceObject).ThenInclude(o => o.ObjectType)
            .Include(r => r.SourceObject).ThenInclude(o => o.ReuseGrants)
            .Include(r => r.TargetObject).ThenInclude(o => o.ObjectType)
            .Include(r => r.TargetObject).ThenInclude(o => o.ReuseGrants)
            .Include(r => r.RelationshipType)
            .Where(r => r.Lifecycle == RecordLifecycle.Active && (r.SourceObjectId == obj.Id || r.TargetObjectId == obj.Id))
            .OrderBy(r => r.RelationshipKey)
            .ToListAsync(ct);

        var externalUpstream = new List<ScopedExternalDependencyDto>();
        var externalDownstream = new List<ScopedExternalDependencyDto>();
        foreach (var rel in rawExtRels)
        {
            if (!policy.CanReadRelationship(user, rel, rel.SourceObject.ReuseGrants, rel.TargetObject.ReuseGrants, now))
            {
                continue;
            }

            if (rel.TargetObjectId == obj.Id && !childIds.Contains(rel.SourceObjectId))
            {
                var cp = rel.SourceObject;
                externalUpstream.Add(new ScopedExternalDependencyDto(
                    rel.Id, rel.RelationshipKey, "upstream",
                    cp.Id, cp.ObjectKey, cp.Title, cp.ObjectType.Key, cp.ObjectType.Category,
                    rel.RelationshipType.Key, rel.RelationshipType.Name, rel.Protocol, rel.ChannelOrPort, rel.Criticality));
            }
            else if (rel.SourceObjectId == obj.Id && !childIds.Contains(rel.TargetObjectId))
            {
                var cp = rel.TargetObject;
                externalDownstream.Add(new ScopedExternalDependencyDto(
                    rel.Id, rel.RelationshipKey, "downstream",
                    cp.Id, cp.ObjectKey, cp.Title, cp.ObjectType.Key, cp.ObjectType.Category,
                    rel.RelationshipType.Key, rel.RelationshipType.Name, rel.Protocol, rel.ChannelOrPort, rel.Criticality));
            }
        }

        var providedApis = allAuthorizedApis
            .Where(a => a.ProviderObjectId == obj.Id)
            .OrderBy(a => a.ApiKey, StringComparer.Ordinal)
            .ToArray();

        var consumedApis = allAuthorizedApis
            .Where(a => a.Consumers.Any(c => c.ObjectId == obj.Id))
            .OrderBy(a => a.ApiKey, StringComparer.Ordinal)
            .ToArray();

        // Published provenance for this object from EnterpriseMapService (authorized active releases only).
        var mapOverview = await enterpriseMap.GetOverviewAsync(user, null, null, null, null, EnterpriseMapService.MaxNodeLimit, ct);
        var publishedDiagrams = mapOverview.IsSuccess
            ? mapOverview.Value!.Nodes.FirstOrDefault(n => n.ObjectId == obj.Id)?.Provenance ?? []
            : [];

        // Default-OFF sensitive projection (AC-021): never ship sensitive endpoint/notes in scoped detail.
        var summary = CatalogProjectionMapper.ToSummary(
            obj, isReusedViaGrant, revealSensitive: false, visibleParentKey,
            canInspectSensitive: policy.CanRevealSensitive(user, obj.WorkspaceId));

        return ServiceResult<ScopedObjectDetailDto>.Ok(new ScopedObjectDetailDto(
            Object: summary,
            Description: obj.Description,
            CanEdit: policy.CanEditObject(user, obj),
            ParentChain: [.. parentChain],
            InternalChildren: internalChildren,
            InternalEdges: [.. internalEdges],
            ExternalUpstream: [.. externalUpstream],
            ExternalDownstream: [.. externalDownstream],
            ProvidedApis: providedApis,
            ConsumedApis: consumedApis,
            PublishedDiagrams: publishedDiagrams));
    }

    public async Task<ServiceResult<ApiContractDto[]>> ListApisAsync(
        UserContext user, string? search, Guid? workspaceId, Guid? objectId, CancellationToken ct)
    {
        if (workspaceId.HasValue && !user.HasWorkspaceAccess(workspaceId.Value))
        {
            return ServiceResult<ApiContractDto[]>.Fail(
                403, "WORKSPACE_ACCESS_DENIED", "Caller does not have access to the requested workspace.");
        }

        var apis = await LoadAuthorizedApisAsync(user, DateTime.UtcNow, ct);
        var term = string.IsNullOrWhiteSpace(search) ? null : search.Trim();

        var filtered = apis
            .Where(a =>
                (!workspaceId.HasValue || a.WorkspaceId == workspaceId.Value)
                && (!objectId.HasValue || a.ProviderObjectId == objectId.Value || a.Consumers.Any(c => c.ObjectId == objectId.Value))
                && (term is null
                    || a.ApiKey.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || a.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || a.Protocol.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || a.EndpointPattern.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || a.OwnerTeam.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(a => a.ApiKey, StringComparer.Ordinal)
            .ToArray();

        return ServiceResult<ApiContractDto[]>.Ok(filtered);
    }

    public async Task<ServiceResult<ApiContractDto>> CreateApiContractAsync(
        UserContext user, CreateApiContractRequest request, CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Classification))
        {
            return ServiceResult<ApiContractDto>.Fail(422, "INVALID_CLASSIFICATION", "Classification is invalid.");
        }

        var apiKey = request.ApiKey?.Trim().ToUpperInvariant() ?? string.Empty;
        var name = request.Name?.Trim() ?? string.Empty;
        var protocol = request.Protocol?.Trim() ?? string.Empty;
        var version = string.IsNullOrWhiteSpace(request.ContractVersion) ? "v1.0" : request.ContractVersion.Trim();
        var endpoint = request.EndpointPattern?.Trim() ?? string.Empty;
        var authScheme = string.IsNullOrWhiteSpace(request.AuthScheme) ? "OAuth2-OIDC" : request.AuthScheme.Trim();

        if (apiKey.Length is 0 or > 64 || name.Length is 0 or > 200 || protocol.Length is 0 or > 40
            || version.Length > 32 || endpoint.Length is 0 or > 240 || authScheme.Length > 80)
        {
            return ServiceResult<ApiContractDto>.Fail(422, "INVALID_API_CONTRACT", "Provide valid API contract metadata.");
        }

        var unsafeError = SecurityInputSanitizer.ValidateFirstUnsafe(
            (apiKey, "apiKey"),
            (name, "name"),
            (protocol, "protocol"),
            (endpoint, "endpointPattern"),
            (authScheme, "authScheme"),
            (request.Description, "description"),
            (request.OwnerTeam, "ownerTeam"));
        if (unsafeError is not null)
        {
            return ServiceResult<ApiContractDto>.Fail(422, "UNSAFE_INPUT_REJECTED", unsafeError);
        }

        var now = DateTime.UtcNow;
        var provider = await db.CatalogObjects.AsNoTracking()
            .Include(o => o.Workspace)
            .Include(o => o.ReuseGrants)
            .FirstOrDefaultAsync(o => o.Id == request.ProviderObjectId && o.Lifecycle == RecordLifecycle.Active, ct);

        if (provider is null || !policy.CanReadObject(user, provider, provider.ReuseGrants, now, out _))
        {
            return ServiceResult<ApiContractDto>.Fail(404, "PROVIDER_NOT_FOUND", "Provider object not found.");
        }

        if (!policy.CanEditObject(user, provider))
        {
            return ServiceResult<ApiContractDto>.Fail(403, "API_EDIT_DENIED", "Editor access in the provider workspace is required.");
        }

        var grant = user.GetWorkspaceGrant(provider.WorkspaceId)!;
        if (grant.Clearance < request.Classification || request.Classification < provider.Classification)
        {
            return ServiceResult<ApiContractDto>.Fail(
                403, "CLEARANCE_INSUFFICIENT", "Caller clearance or provider classification does not permit this API classification.");
        }

        var id = Guid.NewGuid();
        var ownerTeam = string.IsNullOrWhiteSpace(request.OwnerTeam) ? provider.OwnerTeam : request.OwnerTeam.Trim();
        var description = (request.Description ?? string.Empty).Trim();
        var classificationText = request.Classification.ToString();

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO api_contracts (
                    id, api_key, name, protocol, contract_version, endpoint_pattern, auth_scheme,
                    description, owner_team, workspace_id, provider_object_id, classification, lifecycle,
                    created_at_utc, updated_at_utc)
                VALUES (
                    {id}, {apiKey}, {name}, {protocol}, {version}, {endpoint}, {authScheme},
                    {description}, {ownerTeam}, {provider.WorkspaceId}, {provider.Id}, {classificationText}, 'Active',
                    {now}, {now})
                """, ct);

            db.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(),
                ActorId = user.UserId,
                Action = "CREATE_API_CONTRACT",
                TargetType = "ApiContract",
                TargetId = id,
                WorkspaceId = provider.WorkspaceId,
                Outcome = "Allowed",
                DetailsRedacted = $"Created API contract {apiKey} on {provider.ObjectKey}.",
                OccurredAtUtc = now,
            });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return ServiceResult<ApiContractDto>.Fail(409, "DUPLICATE_API_KEY", $"An API contract with key '{apiKey}' already exists.");
        }

        return ServiceResult<ApiContractDto>.Created(new ApiContractDto(
            id, apiKey, name, protocol, version, endpoint, authScheme, description, ownerTeam,
            provider.WorkspaceId, provider.Workspace.Key, provider.Id, provider.ObjectKey, provider.Title,
            classificationText, []));
    }

    public async Task<ServiceResult<ApiContractDto>> LinkApiConsumerAsync(
        UserContext user, Guid apiId, LinkApiConsumerRequest request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var apiRow = (await db.Database.SqlQuery<ApiContractRow>($"""
            SELECT id AS "Id", api_key AS "ApiKey", name AS "Name", protocol AS "Protocol",
                contract_version AS "ContractVersion", endpoint_pattern AS "EndpointPattern",
                auth_scheme AS "AuthScheme", description AS "Description", owner_team AS "OwnerTeam",
                workspace_id AS "WorkspaceId", provider_object_id AS "ProviderObjectId",
                classification AS "Classification", lifecycle AS "Lifecycle"
            FROM api_contracts
            WHERE id = {apiId} AND lifecycle = 'Active'
            """).ToListAsync(ct)).SingleOrDefault();

        if (apiRow is null)
        {
            return ServiceResult<ApiContractDto>.Fail(404, "API_NOT_FOUND", "API contract not found.");
        }

        var provider = await db.CatalogObjects.AsNoTracking()
            .Include(o => o.Workspace)
            .Include(o => o.ReuseGrants)
            .FirstOrDefaultAsync(o => o.Id == apiRow.ProviderObjectId, ct);

        if (provider is null || !CanReadApiRow(user, apiRow, provider, now))
        {
            return ServiceResult<ApiContractDto>.Fail(404, "API_NOT_FOUND", "API contract not found.");
        }

        var consumer = await db.CatalogObjects.AsNoTracking()
            .Include(o => o.ReuseGrants)
            .FirstOrDefaultAsync(o => o.Id == request.ConsumerObjectId && o.Lifecycle == RecordLifecycle.Active, ct);

        if (consumer is null || !policy.CanReadObject(user, consumer, consumer.ReuseGrants, now, out _))
        {
            return ServiceResult<ApiContractDto>.Fail(404, "CONSUMER_NOT_FOUND", "Consumer object not found.");
        }

        if (consumer.Id == provider.Id)
        {
            return ServiceResult<ApiContractDto>.Fail(422, "SELF_CONSUMER_INVALID", "An object cannot consume its own API contract.");
        }

        if (!policy.CanEditObject(user, consumer) && !policy.CanEditObject(user, provider))
        {
            return ServiceResult<ApiContractDto>.Fail(403, "API_LINK_DENIED", "Editor permission on the consumer or provider workspace is required.");
        }

        if (!policy.CanUseObjectInWorkspace(user, provider, consumer.WorkspaceId, provider.ReuseGrants, now))
        {
            return ServiceResult<ApiContractDto>.Fail(403, "CROSS_WORKSPACE_API_DENIED", "Provider object is not authorized for reuse in the consumer workspace.");
        }

        var purpose = (request.UsagePurpose ?? string.Empty).Trim();
        if (purpose.Length > 240)
        {
            return ServiceResult<ApiContractDto>.Fail(422, "INVALID_USAGE_PURPOSE", "Usage purpose must be 240 characters or fewer.");
        }

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO api_contract_consumers (api_contract_id, consumer_object_id, usage_purpose, created_at_utc)
            VALUES ({apiId}, {consumer.Id}, {purpose}, {now})
            ON CONFLICT (api_contract_id, consumer_object_id) DO UPDATE SET usage_purpose = EXCLUDED.usage_purpose
            """, ct);

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "LINK_API_CONSUMER",
            TargetType = "ApiContract",
            TargetId = apiId,
            WorkspaceId = consumer.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Linked consumer {consumer.ObjectKey} to API {apiRow.ApiKey}.",
            OccurredAtUtc = now,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var updated = (await LoadAuthorizedApisAsync(user, now, ct)).Single(a => a.Id == apiId);
        return ServiceResult<ApiContractDto>.Ok(updated);
    }

    private async Task<List<ApiContractDto>> LoadAuthorizedApisAsync(UserContext user, DateTime now, CancellationToken ct)
    {
        var apiRows = await db.Database.SqlQuery<ApiContractRow>($"""
            SELECT id AS "Id", api_key AS "ApiKey", name AS "Name", protocol AS "Protocol",
                contract_version AS "ContractVersion", endpoint_pattern AS "EndpointPattern",
                auth_scheme AS "AuthScheme", description AS "Description", owner_team AS "OwnerTeam",
                workspace_id AS "WorkspaceId", provider_object_id AS "ProviderObjectId",
                classification AS "Classification", lifecycle AS "Lifecycle"
            FROM api_contracts
            WHERE lifecycle = 'Active'
            ORDER BY api_key
            """).ToListAsync(ct);

        if (apiRows.Count == 0)
        {
            return [];
        }

        var apiIds = apiRows.Select(a => a.Id).ToArray();
        var consumerRows = await db.Database.SqlQuery<ApiConsumerRow>($"""
            SELECT api_contract_id AS "ApiContractId", consumer_object_id AS "ConsumerObjectId", usage_purpose AS "UsagePurpose"
            FROM api_contract_consumers
            WHERE api_contract_id = ANY ({apiIds})
            """).ToListAsync(ct);

        var involvedObjectIds = apiRows.Select(a => a.ProviderObjectId)
            .Concat(consumerRows.Select(c => c.ConsumerObjectId))
            .Distinct()
            .ToArray();

        var objects = await db.CatalogObjects.AsNoTracking()
            .Include(o => o.Workspace)
            .Include(o => o.ReuseGrants)
            .Where(o => involvedObjectIds.Contains(o.Id))
            .ToDictionaryAsync(o => o.Id, ct);

        var consumersByApi = consumerRows.GroupBy(c => c.ApiContractId).ToDictionary(g => g.Key, g => g.ToList());
        var result = new List<ApiContractDto>();

        foreach (var api in apiRows)
        {
            if (!objects.TryGetValue(api.ProviderObjectId, out var provider)
                || !CanReadApiRow(user, api, provider, now))
            {
                continue;
            }

            var visibleConsumers = new List<ApiConsumerSummaryDto>();
            if (consumersByApi.TryGetValue(api.Id, out var rawConsumers))
            {
                foreach (var c in rawConsumers)
                {
                    if (objects.TryGetValue(c.ConsumerObjectId, out var consumerObj)
                        && consumerObj.Lifecycle == RecordLifecycle.Active
                        && policy.CanReadObject(user, consumerObj, consumerObj.ReuseGrants, now, out _))
                    {
                        visibleConsumers.Add(new ApiConsumerSummaryDto(
                            consumerObj.Id, consumerObj.ObjectKey, consumerObj.Title, c.UsagePurpose));
                    }
                }
            }

            result.Add(new ApiContractDto(
                api.Id,
                api.ApiKey,
                api.Name,
                api.Protocol,
                api.ContractVersion,
                api.EndpointPattern,
                api.AuthScheme,
                api.Description,
                api.OwnerTeam,
                api.WorkspaceId,
                provider.Workspace.Key,
                provider.Id,
                provider.ObjectKey,
                provider.Title,
                api.Classification,
                visibleConsumers.OrderBy(c => c.ObjectKey, StringComparer.Ordinal).ToArray()));
        }

        return result;
    }

    private bool CanReadApiRow(UserContext user, ApiContractRow api, CatalogObject provider, DateTime now)
    {
        if (!Enum.TryParse<DataClassification>(api.Classification, out var apiClass))
        {
            return false;
        }

        if (!policy.CanReadObject(user, provider, provider.ReuseGrants, now, out _))
        {
            return false;
        }

        var directGrant = user.GetWorkspaceGrant(api.WorkspaceId);
        if (directGrant is not null && directGrant.Clearance >= apiClass)
        {
            return true;
        }

        // Cross-workspace API visibility via active reuse grant on the provider object with sufficient clearance.
        return provider.ReuseGrants.Any(g =>
            g.IsCurrentlyEffective(now)
            && user.GetWorkspaceGrant(g.TargetWorkspaceId) is { } targetGrant
            && targetGrant.Clearance >= apiClass);
    }

    private sealed record ApiContractRow(
        Guid Id,
        string ApiKey,
        string Name,
        string Protocol,
        string ContractVersion,
        string EndpointPattern,
        string AuthScheme,
        string Description,
        string OwnerTeam,
        Guid WorkspaceId,
        Guid ProviderObjectId,
        string Classification,
        string Lifecycle);

    private sealed record ApiConsumerRow(Guid ApiContractId, Guid ConsumerObjectId, string UsagePurpose);
}
