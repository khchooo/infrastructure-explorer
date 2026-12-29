using System.Data;
using System.Text.Json;
using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InfrastructureExplorer.Infrastructure;

public sealed class JiraIntegrationService(
    ExplorerDbContext db,
    AuthorizationPolicyService policy,
    JiraIntegrationOptions options,
    IJiraFixtureConnector connector)
{
    public const string AssetsConnectorKey = "jira_assets";
    public const string TechDebtConnectorKey = "jira_tech_debt";

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static readonly Dictionary<string, int> SeverityRank = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Critical"] = 4,
        ["High"] = 3,
        ["Medium"] = 2,
        ["Low"] = 1,
    };

    private static readonly HashSet<string> ValidScenarios = new(StringComparer.OrdinalIgnoreCase)
    {
        "baseline",
        "key_rename",
        "outage",
    };

    public static async Task SeedBaselineFixturesAsync(
        ExplorerDbContext db,
        JiraIntegrationOptions? customOptions = null,
        CancellationToken ct = default)
    {
        var opts = customOptions ?? new JiraIntegrationOptions();
        if (!opts.Enabled)
        {
            return;
        }

        // Only auto-seed baseline on fresh DB or when no sync runs exist yet, keeping --seed 100% idempotent.
        var existingRuns = await db.Database
            .SqlQueryRaw<int>("SELECT COUNT(*)::int AS \"Value\" FROM external_sync_runs")
            .SingleAsync(ct);
        if (existingRuns > 0)
        {
            return;
        }

        var svc = new JiraIntegrationService(
            db,
            new AuthorizationPolicyService(),
            opts,
            new SyntheticJiraFixtureConnector(opts));

        var systemActor = new UserContext(
            "system-seed",
            "Synthetic Seed",
            "Seeder",
            false,
            [
                new WorkspaceGrant(SyntheticSeedData.WsCoreId, "WS-BAMBUCHA-CORE", WorkspaceRole.Admin, DataClassification.HighlyRestricted),
                new WorkspaceGrant(SyntheticSeedData.WsPaymentsId, "WS-BAMBUCHA-PAYMENTS", WorkspaceRole.Admin, DataClassification.HighlyRestricted),
                new WorkspaceGrant(SyntheticSeedData.WsSecurityId, "WS-BAMBUCHA-SECURITY", WorkspaceRole.Admin, DataClassification.HighlyRestricted),
            ]);

        await svc.RunSyncAsync(systemActor, new JiraSyncRequest("all", false, "baseline"), ct);
    }

    public async Task<ServiceResult<JiraIntegrationStatusDto>> GetStatusAsync(UserContext user, CancellationToken ct)
    {
        var canSync = user.WorkspaceGrants.Any(g => g.Role >= WorkspaceRole.Editor);
        var runs = await LoadRecentRunsAsync(10, ct);
        var assetsHealth = BuildConnectorHealth(AssetsConnectorKey, runs);
        var debtHealth = BuildConnectorHealth(TechDebtConnectorKey, runs);

        return ServiceResult<JiraIntegrationStatusDto>.Ok(new JiraIntegrationStatusDto(
            options.Enabled,
            options.ConnectorMode,
            options.InstanceId,
            options.ProjectKey,
            options.IssueType,
            ReadOnly: true,
            CanSync: options.Enabled && canSync,
            assetsHealth,
            debtHealth,
            canSync ? runs : []));
    }

    public async Task<ServiceResult<JiraAssetsResponseDto>> ListAssetsAsync(
        UserContext user,
        string? mappingStatus,
        string? search,
        Guid? objectId,
        CancellationToken ct)
    {
        var runs = await LoadRecentRunsAsync(20, ct);
        var health = BuildConnectorHealth(AssetsConnectorKey, runs);
        if (!options.Enabled)
        {
            return ServiceResult<JiraAssetsResponseDto>.Ok(new JiraAssetsResponseDto(
                false, health, 0, 0, 0, []));
        }

        var auth = await LoadAuthorizationContextAsync(user, ct);
        var rows = await LoadAssetRowsAsync(objectId, ct);

        var authorized = new List<JiraAssetMappingDto>();
        foreach (var row in rows)
        {
            if (!CanReadAssetRow(user, row, auth, out var canonicalObj))
            {
                continue;
            }

            authorized.Add(ToAssetDto(row, canonicalObj));
        }

        var mappedCount = authorized.Count(a => string.Equals(a.MappingStatus, "Mapped", StringComparison.OrdinalIgnoreCase));
        var unmappedCount = authorized.Count(a => string.Equals(a.MappingStatus, "Unmapped", StringComparison.OrdinalIgnoreCase));
        var conflictCount = authorized.Count(a => string.Equals(a.MappingStatus, "Conflict", StringComparison.OrdinalIgnoreCase));

        IEnumerable<JiraAssetMappingDto> filtered = authorized;
        if (!string.IsNullOrWhiteSpace(mappingStatus))
        {
            filtered = filtered.Where(a => string.Equals(a.MappingStatus, mappingStatus.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var needle = search.Trim();
            filtered = filtered.Where(a =>
                a.ExternalAssetKey.Contains(needle, StringComparison.OrdinalIgnoreCase)
                || a.ExternalAssetId.Contains(needle, StringComparison.OrdinalIgnoreCase)
                || a.DisplayName.Contains(needle, StringComparison.OrdinalIgnoreCase)
                || a.ExternalOwner.Contains(needle, StringComparison.OrdinalIgnoreCase)
                || (a.CanonicalObjectKey?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false)
                || (a.CanonicalObjectTitle?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var ordered = filtered
            .OrderBy(a => a.MappingStatus == "Conflict" ? 0 : a.MappingStatus == "Unmapped" ? 1 : 2)
            .ThenBy(a => a.ExternalAssetKey, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return ServiceResult<JiraAssetsResponseDto>.Ok(new JiraAssetsResponseDto(
            true, health, mappedCount, unmappedCount, conflictCount, ordered));
    }

    public async Task<ServiceResult<JiraTechDebtResponseDto>> ListTechDebtAsync(
        UserContext user,
        string? severity,
        string? status,
        string? category,
        string? search,
        Guid? objectId,
        bool includeResolved,
        CancellationToken ct)
    {
        var runs = await LoadRecentRunsAsync(20, ct);
        var health = BuildConnectorHealth(TechDebtConnectorKey, runs);
        if (!options.Enabled)
        {
            return ServiceResult<JiraTechDebtResponseDto>.Ok(new JiraTechDebtResponseDto(
                false,
                health,
                new JiraTechDebtSummaryDto(0, 0, 0, 0, 0, 0, 0, 0, 0, 0m, 0m, 0, "USD"),
                []));
        }

        var auth = await LoadAuthorizationContextAsync(user, ct);
        var rows = await LoadDebtRowsAsync(objectId, ct);
        var now = DateTime.UtcNow;

        // Deduplicate by debt item ID strictly post-authorization (GOV-TD-002, GOV-TD-009)
        var authorized = new List<JiraTechDebtItemDto>();
        foreach (var row in rows)
        {
            if (TryProjectDebtItem(user, row, auth, now, out var dto))
            {
                authorized.Add(dto);
            }
        }

        var summary = ComputeDebtSummary(authorized);

        IEnumerable<JiraTechDebtItemDto> filtered = authorized;
        if (!includeResolved)
        {
            filtered = filtered.Where(d => d.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(severity))
        {
            filtered = filtered.Where(d => string.Equals(d.Severity, severity.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            filtered = filtered.Where(d => string.Equals(d.LifecycleStatus, status.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            filtered = filtered.Where(d => string.Equals(d.Category, category.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var needle = search.Trim();
            filtered = filtered.Where(d =>
                d.JiraIssueKey.Contains(needle, StringComparison.OrdinalIgnoreCase)
                || d.JiraIssueId.Contains(needle, StringComparison.OrdinalIgnoreCase)
                || d.Summary.Contains(needle, StringComparison.OrdinalIgnoreCase)
                || d.OwnerTeam.Contains(needle, StringComparison.OrdinalIgnoreCase)
                || d.Category.Contains(needle, StringComparison.OrdinalIgnoreCase)
                || d.LinkedObjects.Any(o =>
                    o.ObjectKey.Contains(needle, StringComparison.OrdinalIgnoreCase)
                    || o.Title.Contains(needle, StringComparison.OrdinalIgnoreCase)));
        }

        var ordered = filtered
            .OrderByDescending(d => d.IsActive)
            .ThenByDescending(d => SeverityRank.GetValueOrDefault(d.Severity, 0))
            .ThenBy(d => d.JiraIssueKey, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return ServiceResult<JiraTechDebtResponseDto>.Ok(new JiraTechDebtResponseDto(
            true, health, summary, ordered));
    }

    public async Task<ServiceResult<JiraObjectSummaryDto>> GetObjectSummaryAsync(
        UserContext user,
        Guid objectId,
        CancellationToken ct)
    {
        var runs = await LoadRecentRunsAsync(20, ct);
        var assetsHealth = BuildConnectorHealth(AssetsConnectorKey, runs);
        var debtHealth = BuildConnectorHealth(TechDebtConnectorKey, runs);
        var lastSync = MaxDate(assetsHealth.LastSuccessfulSyncAtUtc, debtHealth.LastSuccessfulSyncAtUtc);
        var isStale = assetsHealth.IsStale || debtHealth.IsStale;

        if (!options.Enabled)
        {
            return ServiceResult<JiraObjectSummaryDto>.Ok(new JiraObjectSummaryDto(
                false, false, null, [], []));
        }

        var auth = await LoadAuthorizationContextAsync(user, ct);
        if (!auth.ReadableObjects.ContainsKey(objectId))
        {
            return ServiceResult<JiraObjectSummaryDto>.Fail(404, "OBJECT_NOT_FOUND", "Object was not found or access is denied.");
        }

        var assetRows = await LoadAssetRowsAsync(objectId, ct);
        var assets = new List<JiraAssetMappingDto>();
        foreach (var row in assetRows)
        {
            if (CanReadAssetRow(user, row, auth, out var canonicalObj))
            {
                assets.Add(ToAssetDto(row, canonicalObj));
            }
        }

        var debtRows = await LoadDebtRowsAsync(objectId, ct);
        var now = DateTime.UtcNow;
        var debts = new List<JiraTechDebtItemDto>();
        foreach (var row in debtRows)
        {
            if (TryProjectDebtItem(user, row, auth, now, out var dto))
            {
                debts.Add(dto);
            }
        }

        return ServiceResult<JiraObjectSummaryDto>.Ok(new JiraObjectSummaryDto(
            true,
            isStale,
            lastSync,
            assets.OrderBy(a => a.ExternalAssetKey, StringComparer.OrdinalIgnoreCase).ToList(),
            debts.OrderByDescending(d => d.IsActive)
                .ThenByDescending(d => SeverityRank.GetValueOrDefault(d.Severity, 0))
                .ThenBy(d => d.JiraIssueKey, StringComparer.OrdinalIgnoreCase)
                .ToList()));
    }

    public async Task<ServiceResult<JiraOverlayResponseDto>> GetDiagramOverlayAsync(
        UserContext user,
        Guid[]? objectIds,
        CancellationToken ct)
    {
        var runs = await LoadRecentRunsAsync(20, ct);
        var debtHealth = BuildConnectorHealth(TechDebtConnectorKey, runs);
        if (!options.Enabled)
        {
            return ServiceResult<JiraOverlayResponseDto>.Ok(new JiraOverlayResponseDto(
                false, false, null, []));
        }

        var auth = await LoadAuthorizationContextAsync(user, ct);
        var requestedSet = objectIds is { Length: > 0 } ? new HashSet<Guid>(objectIds) : null;
        var rows = await LoadDebtRowsAsync(null, ct);
        var now = DateTime.UtcNow;

        var perObject = new Dictionary<Guid, (HashSet<Guid> DebtIds, int BestRank, string BestSeverity, bool Stale)>();
        foreach (var row in rows)
        {
            if (!TryProjectDebtItem(user, row, auth, now, out var dto) || !dto.IsActive)
            {
                continue;
            }

            var rank = SeverityRank.GetValueOrDefault(dto.Severity, 1);
            foreach (var link in dto.LinkedObjects)
            {
                if (requestedSet is not null && !requestedSet.Contains(link.ObjectId))
                {
                    continue;
                }

                if (!perObject.TryGetValue(link.ObjectId, out var acc))
                {
                    acc = (new HashSet<Guid>(), rank, dto.Severity, dto.IsStale);
                }

                acc.DebtIds.Add(dto.Id);
                if (rank > acc.BestRank)
                {
                    acc = (acc.DebtIds, rank, dto.Severity, acc.Stale || dto.IsStale);
                }
                else if (dto.IsStale && !acc.Stale)
                {
                    acc = (acc.DebtIds, acc.BestRank, acc.BestSeverity, true);
                }

                perObject[link.ObjectId] = acc;
            }
        }

        var badges = perObject
            .Select(kvp => new JiraOverlayBadgeDto(
                kvp.Key,
                kvp.Value.DebtIds.Count,
                kvp.Value.BestSeverity,
                kvp.Value.Stale || debtHealth.IsStale))
            .OrderByDescending(b => SeverityRank.GetValueOrDefault(b.HighestSeverity, 0))
            .ThenByDescending(b => b.ActiveDebtCount)
            .ToList();

        return ServiceResult<JiraOverlayResponseDto>.Ok(new JiraOverlayResponseDto(
            true,
            debtHealth.IsStale,
            debtHealth.LastSuccessfulSyncAtUtc,
            badges));
    }

    public async Task<ServiceResult<JiraSyncResultDto>> RunSyncAsync(
        UserContext user,
        JiraSyncRequest request,
        CancellationToken ct)
    {
        var canSync = user.WorkspaceGrants.Any(g => g.Role >= WorkspaceRole.Editor);
        if (!canSync)
        {
            return ServiceResult<JiraSyncResultDto>.Fail(
                403,
                "JIRA_SYNC_FORBIDDEN",
                "Only workspace Editors or Admins can run read-only Jira fixture dry-runs or syncs.");
        }

        if (!options.Enabled)
        {
            return ServiceResult<JiraSyncResultDto>.Fail(
                503,
                "JIRA_INTEGRATION_DISABLED",
                "Jira Assets & Technical Debt integration is disabled in configuration. Core architecture views remain unaffected.");
        }

        var target = string.IsNullOrWhiteSpace(request.Target) ? "all" : request.Target.Trim().ToLowerInvariant();
        if (target is not ("all" or "assets" or "tech_debt"))
        {
            return ServiceResult<JiraSyncResultDto>.Fail(422, "INVALID_SYNC_TARGET", "Sync target must be all, assets, or tech_debt.");
        }

        var scenario = string.IsNullOrWhiteSpace(request.Scenario) ? "baseline" : request.Scenario.Trim().ToLowerInvariant();
        if (!ValidScenarios.Contains(scenario))
        {
            return ServiceResult<JiraSyncResultDto>.Fail(422, "INVALID_SYNC_SCENARIO", "Scenario must be baseline, key_rename, or outage.");
        }

        var startedAt = DateTime.UtcNow;
        var previewRows = new List<JiraSyncPreviewRowDto>();
        int assetsSeen = 0, assetsUpserted = 0, assetsUnmapped = 0, assetsConflicted = 0;
        int debtSeen = 0, debtUpserted = 0, debtUnmapped = 0;
        var errors = new List<string>();

        // Index active canonical objects by ObjectKey for read-only mapping (never mutates catalog_objects!)
        var catalogByKey = await db.CatalogObjects
            .AsNoTracking()
            .Where(o => o.Lifecycle == RecordLifecycle.Active)
            .ToDictionaryAsync(o => o.ObjectKey, StringComparer.OrdinalIgnoreCase, ct);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();

        if (target is "all" or "assets")
        {
            try
            {
                var externalAssets = await connector.FetchAssetsAsync(scenario, ct);
                assetsSeen = externalAssets.Count;

                foreach (var ext in externalAssets)
                {
                    CatalogObject? matched = null;
                    if (!string.IsNullOrWhiteSpace(ext.TargetObjectKey))
                    {
                        catalogByKey.TryGetValue(ext.TargetObjectKey, out matched);
                    }

                    string status;
                    string conflictNotes = string.Empty;
                    Guid? workspaceId = ext.WorkspaceId;

                    if (matched is null)
                    {
                        status = "Unmapped";
                        assetsUnmapped++;
                        conflictNotes = $"External target key '{ext.TargetObjectKey ?? "(none)"}' does not match an active canonical object.";
                    }
                    else
                    {
                        workspaceId = matched.WorkspaceId;
                        if (!string.IsNullOrWhiteSpace(ext.ExternalOwner)
                            && !string.IsNullOrWhiteSpace(matched.OwnerTeam)
                            && !string.Equals(ext.ExternalOwner.Trim(), matched.OwnerTeam.Trim(), StringComparison.OrdinalIgnoreCase))
                        {
                            status = "Conflict";
                            assetsConflicted++;
                            conflictNotes =
                                $"External owner '{ext.ExternalOwner}' differs from authoritative Explorer owner '{matched.OwnerTeam}'. Explorer canonical facts were preserved unchanged.";
                        }
                        else
                        {
                            status = "Mapped";
                        }
                    }

                    previewRows.Add(new JiraSyncPreviewRowDto(
                        "JiraAsset",
                        ext.ExternalAssetId,
                        ext.ExternalAssetKey,
                        ext.DisplayName,
                        request.DryRun ? "WouldUpsert" : "Upserted",
                        status,
                        conflictNotes));

                    if (!request.DryRun)
                    {
                        await UpsertAssetAsync(conn, ext, matched, workspaceId, status, conflictNotes, startedAt, ct);
                        assetsUpserted++;
                    }
                }

                await InsertSyncRunAsync(
                    conn,
                    AssetsConnectorKey,
                    options.InstanceId,
                    scenario,
                    request.DryRun,
                    assetsConflicted > 0 || assetsUnmapped > 0 ? "PartialFailure" : "Succeeded",
                    assetsSeen,
                    assetsUpserted,
                    assetsUnmapped,
                    assetsConflicted,
                    string.Empty,
                    startedAt,
                    DateTime.UtcNow,
                    user.UserId,
                    ct);
            }
            catch (JiraConnectorOutageException ex)
            {
                errors.Add(ex.Message);
                if (!request.DryRun)
                {
                    await MarkConnectorRecordsStaleAsync(conn, AssetsConnectorKey, options.InstanceId, ct);
                }

                await InsertSyncRunAsync(
                    conn,
                    AssetsConnectorKey,
                    options.InstanceId,
                    scenario,
                    request.DryRun,
                    "Failed",
                    0,
                    0,
                    0,
                    0,
                    ex.Message,
                    startedAt,
                    DateTime.UtcNow,
                    user.UserId,
                    ct);
            }
        }

        if (target is "all" or "tech_debt")
        {
            try
            {
                var externalDebt = await connector.FetchTechDebtAsync(scenario, ct);
                debtSeen = externalDebt.Count;

                foreach (var ext in externalDebt)
                {
                    var matchedObjects = new List<CatalogObject>();
                    var missingKeys = new List<string>();
                    foreach (var key in ext.TargetObjectKeys)
                    {
                        if (catalogByKey.TryGetValue(key, out var obj))
                        {
                            matchedObjects.Add(obj);
                        }
                        else
                        {
                            missingKeys.Add(key);
                        }
                    }

                    var isUnmapped = matchedObjects.Count == 0;
                    if (isUnmapped)
                    {
                        debtUnmapped++;
                    }

                    var note = isUnmapped
                        ? $"Unmapped target object key(s): {string.Join(", ", missingKeys)}."
                        : missingKeys.Count > 0
                            ? $"Partially mapped ({matchedObjects.Count} linked; missing: {string.Join(", ", missingKeys)})."
                            : $"Linked to {matchedObjects.Count} canonical object(s).";

                    previewRows.Add(new JiraSyncPreviewRowDto(
                        "TechnicalDebt",
                        ext.JiraIssueId,
                        ext.JiraIssueKey,
                        ext.Summary,
                        request.DryRun ? "WouldUpsert" : "Upserted",
                        isUnmapped ? "Unmapped" : "Mapped",
                        note));

                    if (!request.DryRun)
                    {
                        await UpsertDebtItemAsync(conn, ext, matchedObjects, isUnmapped, startedAt, ct);
                        debtUpserted++;
                    }
                }

                await InsertSyncRunAsync(
                    conn,
                    TechDebtConnectorKey,
                    options.InstanceId,
                    scenario,
                    request.DryRun,
                    debtUnmapped > 0 ? "PartialFailure" : "Succeeded",
                    debtSeen,
                    debtUpserted,
                    debtUnmapped,
                    0,
                    string.Empty,
                    startedAt,
                    DateTime.UtcNow,
                    user.UserId,
                    ct);
            }
            catch (JiraConnectorOutageException ex)
            {
                errors.Add(ex.Message);
                if (!request.DryRun)
                {
                    await MarkConnectorRecordsStaleAsync(conn, TechDebtConnectorKey, options.InstanceId, ct);
                }

                await InsertSyncRunAsync(
                    conn,
                    TechDebtConnectorKey,
                    options.InstanceId,
                    scenario,
                    request.DryRun,
                    "Failed",
                    0,
                    0,
                    0,
                    0,
                    ex.Message,
                    startedAt,
                    DateTime.UtcNow,
                    user.UserId,
                    ct);
            }
        }

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = request.DryRun ? "DRY_RUN_JIRA_SYNC" : "SYNC_JIRA_INTEGRATION",
            TargetType = "ExternalIntegration",
            Outcome = errors.Count == 0 ? "Allowed" : "Degraded",
            DetailsRedacted = $"target={target};scenario={scenario};dryRun={request.DryRun};assets={assetsUpserted}/{assetsSeen};debt={debtUpserted}/{debtSeen};errors={errors.Count}",
            OccurredAtUtc = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var overallStatus = errors.Count > 0
            ? "Stale"
            : (assetsUnmapped + assetsConflicted + debtUnmapped) > 0
                ? "PartialFailure"
                : "Succeeded";

        var message = errors.Count > 0
            ? string.Join(" ", errors)
            : request.DryRun
                ? $"Dry-run validated {assetsSeen} Jira Assets and {debtSeen} Technical Debt records ({assetsConflicted} conflicts, {assetsUnmapped + debtUnmapped} unmapped). No database changes were written."
                : $"Read-only fixture sync completed ({assetsUpserted} assets, {debtUpserted} debt items upserted; {assetsConflicted} owner conflicts flagged without mutating Explorer).";

        return ServiceResult<JiraSyncResultDto>.Ok(new JiraSyncResultDto(
            true,
            request.DryRun,
            scenario,
            overallStatus,
            message,
            assetsSeen,
            assetsUpserted,
            assetsUnmapped,
            assetsConflicted,
            debtSeen,
            debtUpserted,
            debtUnmapped,
            previewRows));
    }

    private sealed record AuthContext(
        Dictionary<Guid, CatalogObject> ReadableObjects,
        Dictionary<Guid, DataClassification> EffectiveClearanceByObject,
        Dictionary<Guid, (Guid DiagramId, Guid ReleaseId)> PrimaryPublishedSourceByObject);

    private async Task<AuthContext> LoadAuthorizationContextAsync(UserContext user, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var allObjects = await db.CatalogObjects
            .AsNoTracking()
            .Include(o => o.ObjectType)
            .Include(o => o.Workspace)
            .Where(o => o.Lifecycle == RecordLifecycle.Active)
            .ToListAsync(ct);

        var grants = await db.ObjectReuseGrants
            .AsNoTracking()
            .Where(g => g.IsActive)
            .ToListAsync(ct);

        var grantsByObject = grants
            .GroupBy(g => g.ObjectId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var readable = new Dictionary<Guid, CatalogObject>();
        var clearanceByObject = new Dictionary<Guid, DataClassification>();

        foreach (var obj in allObjects)
        {
            var objGrants = grantsByObject.GetValueOrDefault(obj.Id) ?? [];
            if (!policy.CanReadObject(user, obj, objGrants, now, out _))
            {
                continue;
            }

            readable[obj.Id] = obj;

            var maxClearance = DataClassification.Internal;
            var direct = user.GetWorkspaceGrant(obj.WorkspaceId);
            if (direct is not null && direct.Clearance >= maxClearance)
            {
                maxClearance = direct.Clearance;
            }

            foreach (var g in objGrants)
            {
                if (!g.IsCurrentlyEffective(now))
                {
                    continue;
                }

                var targetGrant = user.GetWorkspaceGrant(g.TargetWorkspaceId);
                if (targetGrant is not null && targetGrant.Clearance > maxClearance)
                {
                    maxClearance = targetGrant.Clearance;
                }
            }

            clearanceByObject[obj.Id] = maxClearance;
        }

        // Load primary published source diagram/release per readable object for direct navigation
        var primarySource = new Dictionary<Guid, (Guid DiagramId, Guid ReleaseId)>();
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            await using var cmd = new NpgsqlCommand(
                """
                SELECT object_id, diagram_id, release_id, workspace_id, snapshot_classification
                FROM published_diagram_nodes
                ORDER BY release_version DESC, diagram_id ASC
                """,
                conn);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var objId = reader.GetGuid(0);
                if (primarySource.ContainsKey(objId) || !readable.ContainsKey(objId))
                {
                    continue;
                }

                var diagId = reader.GetGuid(1);
                var relId = reader.GetGuid(2);
                var wsId = reader.GetGuid(3);
                var cls = (DataClassification)reader.GetInt32(4);
                var wsGrant = user.GetWorkspaceGrant(wsId);
                if (wsGrant is null || wsGrant.Clearance < cls)
                {
                    continue;
                }

                primarySource[objId] = (diagId, relId);
            }
        }
        finally
        {
            if (shouldClose)
            {
                await conn.CloseAsync();
            }
        }

        return new AuthContext(readable, clearanceByObject, primarySource);
    }

    private sealed record AssetRow(
        Guid Id,
        string JiraInstanceId,
        string ExternalAssetId,
        string ExternalAssetKey,
        string AssetType,
        string DisplayName,
        string ExternalOwner,
        string ExternalStatus,
        string ExternalAttributesJson,
        Guid? CanonicalObjectId,
        Guid? WorkspaceId,
        string MappingStatus,
        string ConflictNotes,
        DataClassification Classification,
        DateTime SourceUpdatedAtUtc,
        DateTime LastSyncedAtUtc,
        bool IsStale);

    private sealed record DebtRow(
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
        string BusinessImpact,
        string OwnerTeam,
        DataClassification Classification,
        Guid? WorkspaceId,
        DateTime? TargetDateUtc,
        DateTime? ReviewDateUtc,
        string ValidationEvidence,
        string RemediationTasksJson,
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
        List<Guid> LinkedObjectIds);

    private static bool CanReadAssetRow(
        UserContext user,
        AssetRow row,
        AuthContext auth,
        out CatalogObject? canonicalObject)
    {
        canonicalObject = null;
        if (row.CanonicalObjectId.HasValue)
        {
            if (!auth.ReadableObjects.TryGetValue(row.CanonicalObjectId.Value, out canonicalObject))
            {
                return false;
            }

            var clearance = auth.EffectiveClearanceByObject.GetValueOrDefault(row.CanonicalObjectId.Value, DataClassification.Internal);
            return clearance >= row.Classification;
        }

        // Unmapped asset: requires workspace grant & sufficient clearance (fail closed if workspace unknown)
        if (!row.WorkspaceId.HasValue)
        {
            return false;
        }

        var wsGrant = user.GetWorkspaceGrant(row.WorkspaceId.Value);
        return wsGrant is not null && wsGrant.Clearance >= row.Classification;
    }

    private static JiraAssetMappingDto ToAssetDto(AssetRow row, CatalogObject? canonical)
    {
        Dictionary<string, string> attrs;
        try
        {
            attrs = JsonSerializer.Deserialize<Dictionary<string, string>>(row.ExternalAttributesJson, WebJson) ?? [];
        }
        catch (JsonException)
        {
            attrs = [];
        }

        return new JiraAssetMappingDto(
            row.Id,
            row.JiraInstanceId,
            row.ExternalAssetId,
            row.ExternalAssetKey,
            row.AssetType,
            row.DisplayName,
            row.ExternalOwner,
            row.ExternalStatus,
            canonical?.Id,
            canonical?.ObjectKey,
            canonical?.Title,
            canonical?.OwnerTeam,
            row.MappingStatus,
            row.ConflictNotes,
            row.Classification.ToString(),
            row.SourceUpdatedAtUtc,
            row.LastSyncedAtUtc,
            row.IsStale,
            attrs);
    }

    private static bool TryProjectDebtItem(
        UserContext user,
        DebtRow row,
        AuthContext auth,
        DateTime now,
        out JiraTechDebtItemDto dto)
    {
        dto = null!;

        // Determine authorized linked objects for this caller (GOV-TD-002, GOV-TD-009)
        var visibleObjects = new List<JiraLinkedObjectRefDto>();
        var maxClearanceForLinks = (DataClassification?)null;

        foreach (var objId in row.LinkedObjectIds)
        {
            if (!auth.ReadableObjects.TryGetValue(objId, out var obj))
            {
                continue;
            }

            var objClearance = auth.EffectiveClearanceByObject.GetValueOrDefault(objId, DataClassification.Internal);
            if (objClearance < row.Classification)
            {
                continue;
            }

            if (!maxClearanceForLinks.HasValue || objClearance > maxClearanceForLinks.Value)
            {
                maxClearanceForLinks = objClearance;
            }

            var src = auth.PrimaryPublishedSourceByObject.TryGetValue(objId, out var pair)
                ? pair
                : ((Guid DiagramId, Guid ReleaseId)?)null;

            visibleObjects.Add(new JiraLinkedObjectRefDto(
                obj.Id,
                obj.ObjectKey,
                obj.Title,
                obj.ObjectType.Category,
                obj.Workspace.Key,
                src?.DiagramId,
                src?.ReleaseId));
        }

        // Fail-closed issue visibility check (GOV-TD-009):
        // - If the debt item is linked to canonical objects, caller MUST be authorized for at least one linked object with clearance >= issue classification.
        // - If the debt item is unmapped, caller MUST have a workspace grant on the issue's workspace with clearance >= issue classification.
        DataClassification effectiveClearance;
        if (row.LinkedObjectIds.Count > 0)
        {
            if (visibleObjects.Count == 0 || !maxClearanceForLinks.HasValue)
            {
                return false;
            }

            effectiveClearance = maxClearanceForLinks.Value;
        }
        else
        {
            if (!row.WorkspaceId.HasValue)
            {
                return false;
            }

            var wsGrant = user.GetWorkspaceGrant(row.WorkspaceId.Value);
            if (wsGrant is null || wsGrant.Clearance < row.Classification)
            {
                return false;
            }

            effectiveClearance = wsGrant.Clearance;
        }

        // Parse & filter remediation tasks by caller authorization BEFORE computing progress (GOV-TD-006, GOV-TD-009)
        List<ExternalJiraRemediationTask> rawTasks;
        try
        {
            rawTasks = JsonSerializer.Deserialize<List<ExternalJiraRemediationTask>>(row.RemediationTasksJson, WebJson) ?? [];
        }
        catch (JsonException)
        {
            rawTasks = [];
        }

        var visibleTasks = rawTasks
            .Where(t => t.Classification <= effectiveClearance)
            .Select(t => new JiraRemediationTaskDto(
                t.IssueId,
                t.IssueKey,
                t.Summary,
                t.Status,
                t.Eligible,
                t.Classification.ToString()))
            .ToList();

        var eligibleTasks = visibleTasks.Where(t => t.Eligible).ToList();
        var completedEligible = eligibleTasks.Count(t =>
            string.Equals(t.Status, "Done", StringComparison.OrdinalIgnoreCase)
            || string.Equals(t.Status, "Completed", StringComparison.OrdinalIgnoreCase)
            || string.Equals(t.Status, "Resolved", StringComparison.OrdinalIgnoreCase));
        int? progressPercent = eligibleTasks.Count == 0
            ? null
            : (int)Math.Round(completedEligible * 100.0 / eligibleTasks.Count, MidpointRounding.AwayFromZero);

        // Lifecycle rules (GOV-TD-005): Deferred / AcceptedRisk is NOT Resolved!
        var isResolved = string.Equals(row.LifecycleStatus, "Resolved", StringComparison.OrdinalIgnoreCase);
        var isDeferredOrAccepted = string.Equals(row.LifecycleStatus, "Deferred", StringComparison.OrdinalIgnoreCase)
            || string.Equals(row.LifecycleStatus, "AcceptedRisk", StringComparison.OrdinalIgnoreCase);
        var isActive = !isResolved;
        var isOverdue = isActive && row.TargetDateUtc.HasValue && row.TargetDateUtc.Value < now;

        dto = new JiraTechDebtItemDto(
            row.Id,
            row.JiraInstanceId,
            row.JiraIssueId,
            row.JiraIssueKey,
            row.JiraProjectKey,
            row.IssueType,
            row.Summary,
            row.Category,
            row.Severity,
            row.LifecycleStatus,
            isActive,
            isOverdue,
            isDeferredOrAccepted,
            row.BusinessImpact,
            row.OwnerTeam,
            row.Classification.ToString(),
            row.TargetDateUtc,
            row.ReviewDateUtc,
            row.ValidationEvidence,
            completedEligible,
            eligibleTasks.Count,
            progressPercent,
            visibleTasks,
            row.PrincipalEstimate,
            row.RecurringInterest,
            row.CostOfDelay,
            row.CostCurrency,
            row.CostPeriod,
            row.CostAssumptions,
            row.IsUnmapped,
            row.SourceCreatedAtUtc,
            row.SourceUpdatedAtUtc,
            row.LastSyncedAtUtc,
            row.IsStale,
            visibleObjects.OrderBy(o => o.ObjectKey, StringComparer.OrdinalIgnoreCase).ToList());

        return true;
    }

    private static JiraTechDebtSummaryDto ComputeDebtSummary(IReadOnlyList<JiraTechDebtItemDto> items)
    {
        var active = items.Where(i => i.IsActive).ToList();
        var knownPrincipal = active.Where(i => i.PrincipalEstimate.HasValue).Sum(i => i.PrincipalEstimate!.Value);
        var knownInterest = active.Where(i => i.RecurringInterest.HasValue).Sum(i => i.RecurringInterest!.Value);
        var unknownCostCount = active.Count(i => !i.PrincipalEstimate.HasValue);

        return new JiraTechDebtSummaryDto(
            ActiveCount: active.Count,
            CriticalCount: active.Count(i => string.Equals(i.Severity, "Critical", StringComparison.OrdinalIgnoreCase)),
            HighCount: active.Count(i => string.Equals(i.Severity, "High", StringComparison.OrdinalIgnoreCase)),
            MediumCount: active.Count(i => string.Equals(i.Severity, "Medium", StringComparison.OrdinalIgnoreCase)),
            LowCount: active.Count(i => string.Equals(i.Severity, "Low", StringComparison.OrdinalIgnoreCase)),
            OverdueCount: active.Count(i => i.IsOverdue),
            DeferredOrAcceptedCount: active.Count(i => i.IsDeferredOrAccepted),
            ResolvedCount: items.Count(i => !i.IsActive),
            UnmappedCount: items.Count(i => i.IsUnmapped),
            KnownPrincipalTotal: knownPrincipal,
            KnownRecurringInterestTotal: knownInterest,
            UnknownCostCount: unknownCostCount,
            CostCurrency: items.FirstOrDefault()?.CostCurrency ?? "USD");
    }

    private JiraConnectorHealthDto BuildConnectorHealth(string connectorKey, IReadOnlyList<JiraSyncRunSummaryDto> runs)
    {
        if (!options.Enabled)
        {
            return new JiraConnectorHealthDto(
                connectorKey, false, options.ConnectorMode, options.InstanceId, "Disabled", false, null, null, string.Empty);
        }

        var nonDryRuns = runs
            .Where(r => string.Equals(r.ConnectorKey, connectorKey, StringComparison.OrdinalIgnoreCase) && !r.IsDryRun)
            .OrderByDescending(r => r.CompletedAtUtc)
            .ToList();

        var latest = nonDryRuns.FirstOrDefault();
        var lastSuccess = nonDryRuns.FirstOrDefault(r =>
            string.Equals(r.Status, "Succeeded", StringComparison.OrdinalIgnoreCase)
            || string.Equals(r.Status, "PartialFailure", StringComparison.OrdinalIgnoreCase));

        if (latest is null)
        {
            return new JiraConnectorHealthDto(
                connectorKey, true, options.ConnectorMode, options.InstanceId, "NotSynced", false, null, null, string.Empty);
        }

        var isStale = string.Equals(latest.Status, "Failed", StringComparison.OrdinalIgnoreCase);
        var status = isStale ? "Stale" : latest.Status;

        return new JiraConnectorHealthDto(
            connectorKey,
            true,
            options.ConnectorMode,
            options.InstanceId,
            status,
            isStale,
            lastSuccess?.CompletedAtUtc,
            latest.CompletedAtUtc,
            latest.ErrorSummary);
    }

    private async Task<List<JiraSyncRunSummaryDto>> LoadRecentRunsAsync(int limit, CancellationToken ct)
    {
        var list = new List<JiraSyncRunSummaryDto>();
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            await using var cmd = new NpgsqlCommand(
                """
                SELECT id, connector_key, instance_id, scenario_key, is_dry_run, status,
                       records_seen, records_upserted, records_unmapped, records_conflicted,
                       error_summary, started_at_utc, completed_at_utc, triggered_by
                FROM external_sync_runs
                ORDER BY completed_at_utc DESC
                LIMIT @limit
                """,
                conn);
            cmd.Parameters.AddWithValue("limit", limit);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(new JiraSyncRunSummaryDto(
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetBoolean(4),
                    reader.GetString(5),
                    reader.GetInt32(6),
                    reader.GetInt32(7),
                    reader.GetInt32(8),
                    reader.GetInt32(9),
                    reader.GetString(10),
                    reader.GetDateTime(11),
                    reader.GetDateTime(12),
                    reader.GetString(13)));
            }
        }
        finally
        {
            if (shouldClose)
            {
                await conn.CloseAsync();
            }
        }

        return list;
    }

    private async Task<List<AssetRow>> LoadAssetRowsAsync(Guid? objectId, CancellationToken ct)
    {
        var list = new List<AssetRow>();
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            var sql = objectId.HasValue
                ? """
                  SELECT id, jira_instance_id, external_asset_id, external_asset_key, asset_type,
                         display_name, external_owner, external_status, external_attributes_json::text,
                         canonical_object_id, workspace_id, mapping_status, conflict_notes,
                         classification, source_updated_at_utc, last_synced_at_utc, is_stale
                  FROM jira_asset_mappings
                  WHERE canonical_object_id = @objectId
                  """
                : """
                  SELECT id, jira_instance_id, external_asset_id, external_asset_key, asset_type,
                         display_name, external_owner, external_status, external_attributes_json::text,
                         canonical_object_id, workspace_id, mapping_status, conflict_notes,
                         classification, source_updated_at_utc, last_synced_at_utc, is_stale
                  FROM jira_asset_mappings
                  """;

            await using var cmd = new NpgsqlCommand(sql, conn);
            if (objectId.HasValue)
            {
                cmd.Parameters.AddWithValue("objectId", objectId.Value);
            }

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var cls = Enum.TryParse<DataClassification>(reader.GetString(13), true, out var parsed)
                    ? parsed
                    : DataClassification.HighlyRestricted; // Fail closed on unrecognized classification

                list.Add(new AssetRow(
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.GetString(6),
                    reader.GetString(7),
                    reader.GetString(8),
                    reader.IsDBNull(9) ? null : reader.GetGuid(9),
                    reader.IsDBNull(10) ? null : reader.GetGuid(10),
                    reader.GetString(11),
                    reader.GetString(12),
                    cls,
                    reader.GetDateTime(14),
                    reader.GetDateTime(15),
                    reader.GetBoolean(16)));
            }
        }
        finally
        {
            if (shouldClose)
            {
                await conn.CloseAsync();
            }
        }

        return list;
    }

    private async Task<List<DebtRow>> LoadDebtRowsAsync(Guid? objectId, CancellationToken ct)
    {
        var itemsById = new Dictionary<Guid, DebtRow>();
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            var sql = objectId.HasValue
                ? """
                  SELECT d.id, d.jira_instance_id, d.jira_issue_id, d.jira_issue_key, d.jira_project_key,
                         d.issue_type, d.summary, d.category, d.severity, d.lifecycle_status,
                         d.business_impact, d.owner_team, d.classification, d.workspace_id,
                         d.target_date_utc, d.review_date_utc, d.validation_evidence, d.remediation_tasks_json::text,
                         d.principal_estimate, d.recurring_interest, d.cost_of_delay,
                         d.cost_currency, d.cost_period, d.cost_assumptions, d.is_unmapped,
                         d.source_created_at_utc, d.source_updated_at_utc, d.last_synced_at_utc, d.is_stale
                  FROM jira_tech_debt_items d
                  WHERE EXISTS (
                      SELECT 1 FROM jira_tech_debt_object_links l
                      WHERE l.debt_item_id = d.id AND l.object_id = @objectId
                  )
                  """
                : """
                  SELECT d.id, d.jira_instance_id, d.jira_issue_id, d.jira_issue_key, d.jira_project_key,
                         d.issue_type, d.summary, d.category, d.severity, d.lifecycle_status,
                         d.business_impact, d.owner_team, d.classification, d.workspace_id,
                         d.target_date_utc, d.review_date_utc, d.validation_evidence, d.remediation_tasks_json::text,
                         d.principal_estimate, d.recurring_interest, d.cost_of_delay,
                         d.cost_currency, d.cost_period, d.cost_assumptions, d.is_unmapped,
                         d.source_created_at_utc, d.source_updated_at_utc, d.last_synced_at_utc, d.is_stale
                  FROM jira_tech_debt_items d
                  """;

            await using (var cmd = new NpgsqlCommand(sql, conn))
            {
                if (objectId.HasValue)
                {
                    cmd.Parameters.AddWithValue("objectId", objectId.Value);
                }

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    var cls = Enum.TryParse<DataClassification>(reader.GetString(12), true, out var parsed)
                        ? parsed
                        : DataClassification.HighlyRestricted;

                    var row = new DebtRow(
                        reader.GetGuid(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.GetString(3),
                        reader.GetString(4),
                        reader.GetString(5),
                        reader.GetString(6),
                        reader.GetString(7),
                        reader.GetString(8),
                        reader.GetString(9),
                        reader.GetString(10),
                        reader.GetString(11),
                        cls,
                        reader.IsDBNull(13) ? null : reader.GetGuid(13),
                        reader.IsDBNull(14) ? null : reader.GetDateTime(14),
                        reader.IsDBNull(15) ? null : reader.GetDateTime(15),
                        reader.GetString(16),
                        reader.GetString(17),
                        reader.IsDBNull(18) ? null : reader.GetDecimal(18),
                        reader.IsDBNull(19) ? null : reader.GetDecimal(19),
                        reader.IsDBNull(20) ? null : reader.GetDecimal(20),
                        reader.GetString(21),
                        reader.GetString(22),
                        reader.GetString(23),
                        reader.GetBoolean(24),
                        reader.GetDateTime(25),
                        reader.GetDateTime(26),
                        reader.GetDateTime(27),
                        reader.GetBoolean(28),
                        []);
                    itemsById[row.Id] = row;
                }
            }

            if (itemsById.Count > 0)
            {
                await using var linkCmd = new NpgsqlCommand(
                    "SELECT debt_item_id, object_id FROM jira_tech_debt_object_links",
                    conn);
                await using var linkReader = await linkCmd.ExecuteReaderAsync(ct);
                while (await linkReader.ReadAsync(ct))
                {
                    var debtId = linkReader.GetGuid(0);
                    var objId = linkReader.GetGuid(1);
                    if (itemsById.TryGetValue(debtId, out var debtRow))
                    {
                        debtRow.LinkedObjectIds.Add(objId);
                    }
                }
            }
        }
        finally
        {
            if (shouldClose)
            {
                await conn.CloseAsync();
            }
        }

        return itemsById.Values.ToList();
    }

    private async Task UpsertAssetAsync(
        NpgsqlConnection conn,
        ExternalJiraAssetRecord ext,
        CatalogObject? matched,
        Guid? workspaceId,
        string mappingStatus,
        string conflictNotes,
        DateTime syncedAtUtc,
        CancellationToken ct)
    {
        var attrsJson = JsonSerializer.Serialize(ext.ExternalAttributes, WebJson);
        await using var cmd = new NpgsqlCommand(
            """
            INSERT INTO jira_asset_mappings (
                id, jira_instance_id, external_asset_id, external_asset_key, asset_type,
                display_name, external_owner, external_status, external_attributes_json,
                canonical_object_id, workspace_id, mapping_status, conflict_notes,
                classification, source_updated_at_utc, last_synced_at_utc, is_stale)
            VALUES (
                @id, @inst, @extId, @extKey, @assetType,
                @displayName, @extOwner, @extStatus, CAST(@attrs AS jsonb),
                @objId, @wsId, @mapStatus, @conflictNotes,
                @cls, @srcUpdated, @syncedAt, false)
            ON CONFLICT (jira_instance_id, external_asset_id) DO UPDATE SET
                external_asset_key = EXCLUDED.external_asset_key,
                asset_type = EXCLUDED.asset_type,
                display_name = EXCLUDED.display_name,
                external_owner = EXCLUDED.external_owner,
                external_status = EXCLUDED.external_status,
                external_attributes_json = EXCLUDED.external_attributes_json,
                canonical_object_id = EXCLUDED.canonical_object_id,
                workspace_id = EXCLUDED.workspace_id,
                mapping_status = EXCLUDED.mapping_status,
                conflict_notes = EXCLUDED.conflict_notes,
                classification = EXCLUDED.classification,
                source_updated_at_utc = EXCLUDED.source_updated_at_utc,
                last_synced_at_utc = EXCLUDED.last_synced_at_utc,
                is_stale = false
            """,
            conn);
        cmd.Parameters.AddWithValue("id", Guid.NewGuid());
        cmd.Parameters.AddWithValue("inst", options.InstanceId);
        cmd.Parameters.AddWithValue("extId", ext.ExternalAssetId);
        cmd.Parameters.AddWithValue("extKey", ext.ExternalAssetKey);
        cmd.Parameters.AddWithValue("assetType", ext.AssetType);
        cmd.Parameters.AddWithValue("displayName", ext.DisplayName);
        cmd.Parameters.AddWithValue("extOwner", ext.ExternalOwner);
        cmd.Parameters.AddWithValue("extStatus", ext.ExternalStatus);
        cmd.Parameters.AddWithValue("attrs", attrsJson);
        cmd.Parameters.AddWithValue("objId", (object?)matched?.Id ?? DBNull.Value);
        cmd.Parameters.AddWithValue("wsId", (object?)workspaceId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("mapStatus", mappingStatus);
        cmd.Parameters.AddWithValue("conflictNotes", conflictNotes);
        cmd.Parameters.AddWithValue("cls", ext.Classification.ToString());
        cmd.Parameters.AddWithValue("srcUpdated", ext.SourceUpdatedAtUtc);
        cmd.Parameters.AddWithValue("syncedAt", syncedAtUtc);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private async Task UpsertDebtItemAsync(
        NpgsqlConnection conn,
        ExternalJiraDebtRecord ext,
        IReadOnlyList<CatalogObject> matchedObjects,
        bool isUnmapped,
        DateTime syncedAtUtc,
        CancellationToken ct)
    {
        var tasksJson = JsonSerializer.Serialize(ext.RemediationTasks, WebJson);
        Guid debtItemId;

        await using (var cmd = new NpgsqlCommand(
            """
            INSERT INTO jira_tech_debt_items (
                id, jira_instance_id, jira_issue_id, jira_issue_key, jira_project_key,
                issue_type, summary, category, severity, lifecycle_status,
                business_impact, owner_team, classification, workspace_id,
                target_date_utc, review_date_utc, validation_evidence, remediation_tasks_json,
                principal_estimate, recurring_interest, cost_of_delay,
                cost_currency, cost_period, cost_assumptions, is_unmapped,
                source_created_at_utc, source_updated_at_utc, last_synced_at_utc, is_stale)
            VALUES (
                @id, @inst, @issueId, @issueKey, @projKey,
                @issueType, @summary, @category, @severity, @lifecycle,
                @impact, @owner, @cls, @wsId,
                @targetDate, @reviewDate, @evidence, CAST(@tasks AS jsonb),
                @principal, @interest, @delay,
                @currency, @period, @assumptions, @unmapped,
                @srcCreated, @srcUpdated, @syncedAt, false)
            ON CONFLICT (jira_instance_id, jira_issue_id) DO UPDATE SET
                jira_issue_key = EXCLUDED.jira_issue_key,
                jira_project_key = EXCLUDED.jira_project_key,
                issue_type = EXCLUDED.issue_type,
                summary = EXCLUDED.summary,
                category = EXCLUDED.category,
                severity = EXCLUDED.severity,
                lifecycle_status = EXCLUDED.lifecycle_status,
                business_impact = EXCLUDED.business_impact,
                owner_team = EXCLUDED.owner_team,
                classification = EXCLUDED.classification,
                workspace_id = EXCLUDED.workspace_id,
                target_date_utc = EXCLUDED.target_date_utc,
                review_date_utc = EXCLUDED.review_date_utc,
                validation_evidence = EXCLUDED.validation_evidence,
                remediation_tasks_json = EXCLUDED.remediation_tasks_json,
                principal_estimate = EXCLUDED.principal_estimate,
                recurring_interest = EXCLUDED.recurring_interest,
                cost_of_delay = EXCLUDED.cost_of_delay,
                cost_currency = EXCLUDED.cost_currency,
                cost_period = EXCLUDED.cost_period,
                cost_assumptions = EXCLUDED.cost_assumptions,
                is_unmapped = EXCLUDED.is_unmapped,
                source_updated_at_utc = EXCLUDED.source_updated_at_utc,
                last_synced_at_utc = EXCLUDED.last_synced_at_utc,
                is_stale = false
            RETURNING id
            """,
            conn))
        {
            cmd.Parameters.AddWithValue("id", Guid.NewGuid());
            cmd.Parameters.AddWithValue("inst", options.InstanceId);
            cmd.Parameters.AddWithValue("issueId", ext.JiraIssueId);
            cmd.Parameters.AddWithValue("issueKey", ext.JiraIssueKey);
            cmd.Parameters.AddWithValue("projKey", ext.JiraProjectKey);
            cmd.Parameters.AddWithValue("issueType", ext.IssueType);
            cmd.Parameters.AddWithValue("summary", ext.Summary);
            cmd.Parameters.AddWithValue("category", ext.Category);
            cmd.Parameters.AddWithValue("severity", ext.Severity);
            cmd.Parameters.AddWithValue("lifecycle", ext.LifecycleStatus);
            cmd.Parameters.AddWithValue("impact", ext.BusinessImpact);
            cmd.Parameters.AddWithValue("owner", ext.OwnerTeam);
            cmd.Parameters.AddWithValue("cls", ext.Classification.ToString());
            cmd.Parameters.AddWithValue("wsId", (object?)ext.WorkspaceId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("targetDate", (object?)ext.TargetDateUtc ?? DBNull.Value);
            cmd.Parameters.AddWithValue("reviewDate", (object?)ext.ReviewDateUtc ?? DBNull.Value);
            cmd.Parameters.AddWithValue("evidence", ext.ValidationEvidence);
            cmd.Parameters.AddWithValue("tasks", tasksJson);
            cmd.Parameters.AddWithValue("principal", (object?)ext.PrincipalEstimate ?? DBNull.Value);
            cmd.Parameters.AddWithValue("interest", (object?)ext.RecurringInterest ?? DBNull.Value);
            cmd.Parameters.AddWithValue("delay", (object?)ext.CostOfDelay ?? DBNull.Value);
            cmd.Parameters.AddWithValue("currency", ext.CostCurrency);
            cmd.Parameters.AddWithValue("period", ext.CostPeriod);
            cmd.Parameters.AddWithValue("assumptions", ext.CostAssumptions);
            cmd.Parameters.AddWithValue("unmapped", isUnmapped);
            cmd.Parameters.AddWithValue("srcCreated", ext.SourceCreatedAtUtc);
            cmd.Parameters.AddWithValue("srcUpdated", ext.SourceUpdatedAtUtc);
            cmd.Parameters.AddWithValue("syncedAt", syncedAtUtc);
            debtItemId = (Guid)(await cmd.ExecuteScalarAsync(ct))!;
        }

        // Replace object links for this debt item atomically inside the transaction
        await using (var delCmd = new NpgsqlCommand(
            "DELETE FROM jira_tech_debt_object_links WHERE debt_item_id = @debtId",
            conn))
        {
            delCmd.Parameters.AddWithValue("debtId", debtItemId);
            await delCmd.ExecuteNonQueryAsync(ct);
        }

        foreach (var obj in matchedObjects)
        {
            await using var insLink = new NpgsqlCommand(
                """
                INSERT INTO jira_tech_debt_object_links (debt_item_id, object_id, created_at_utc)
                VALUES (@debtId, @objId, @now)
                ON CONFLICT (debt_item_id, object_id) DO NOTHING
                """,
                conn);
            insLink.Parameters.AddWithValue("debtId", debtItemId);
            insLink.Parameters.AddWithValue("objId", obj.Id);
            insLink.Parameters.AddWithValue("now", syncedAtUtc);
            await insLink.ExecuteNonQueryAsync(ct);
        }
    }

    private static async Task MarkConnectorRecordsStaleAsync(
        NpgsqlConnection conn,
        string connectorKey,
        string instanceId,
        CancellationToken ct)
    {
        // GOV-TD-008: Preserve last known state marked stale — NEVER delete assets or mark debt resolved!
        var sql = connectorKey == AssetsConnectorKey
            ? "UPDATE jira_asset_mappings SET is_stale = true WHERE jira_instance_id = @inst"
            : "UPDATE jira_tech_debt_items SET is_stale = true WHERE jira_instance_id = @inst";

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("inst", instanceId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task InsertSyncRunAsync(
        NpgsqlConnection conn,
        string connectorKey,
        string instanceId,
        string scenarioKey,
        bool isDryRun,
        string status,
        int seen,
        int upserted,
        int unmapped,
        int conflicted,
        string errorSummary,
        DateTime startedAtUtc,
        DateTime completedAtUtc,
        string triggeredBy,
        CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(
            """
            INSERT INTO external_sync_runs (
                id, connector_key, instance_id, scenario_key, is_dry_run, status,
                records_seen, records_upserted, records_unmapped, records_conflicted,
                error_summary, started_at_utc, completed_at_utc, triggered_by)
            VALUES (
                @id, @connKey, @inst, @scenario, @dryRun, @status,
                @seen, @upserted, @unmapped, @conflicted,
                @err, @started, @completed, @actor)
            """,
            conn);
        cmd.Parameters.AddWithValue("id", Guid.NewGuid());
        cmd.Parameters.AddWithValue("connKey", connectorKey);
        cmd.Parameters.AddWithValue("inst", instanceId);
        cmd.Parameters.AddWithValue("scenario", scenarioKey);
        cmd.Parameters.AddWithValue("dryRun", isDryRun);
        cmd.Parameters.AddWithValue("status", status);
        cmd.Parameters.AddWithValue("seen", seen);
        cmd.Parameters.AddWithValue("upserted", upserted);
        cmd.Parameters.AddWithValue("unmapped", unmapped);
        cmd.Parameters.AddWithValue("conflicted", conflicted);
        cmd.Parameters.AddWithValue("err", errorSummary);
        cmd.Parameters.AddWithValue("started", startedAtUtc);
        cmd.Parameters.AddWithValue("completed", completedAtUtc);
        cmd.Parameters.AddWithValue("actor", triggeredBy);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static DateTime? MaxDate(DateTime? a, DateTime? b)
    {
        if (!a.HasValue) return b;
        if (!b.HasValue) return a;
        return a.Value >= b.Value ? a : b;
    }
}
