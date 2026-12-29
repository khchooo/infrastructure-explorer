using System.Data;
using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InfrastructureExplorer.Infrastructure;

public sealed class LiveStatusService(
    ExplorerDbContext db,
    AuthorizationPolicyService policy,
    LiveStatusOptions options,
    ILiveStatusMonitoringAdapter adapter)
{
    private static readonly HashSet<string> ValidScenarios = new(StringComparer.OrdinalIgnoreCase)
    {
        "baseline",
        "all_stale",
        "outage",
    };

    public static async Task SeedBaselineMappingsAsync(
        ExplorerDbContext db,
        LiveStatusOptions? customOptions = null,
        CancellationToken ct = default)
    {
        var opts = customOptions ?? new LiveStatusOptions();
        var existingCount = await db.Database
            .SqlQueryRaw<int>("SELECT COUNT(*)::int AS \"Value\" FROM monitoring_check_mappings")
            .SingleAsync(ct);
        if (existingCount > 0)
        {
            return;
        }

        var now = new DateTime(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);
        var source = string.IsNullOrWhiteSpace(opts.SourceName)
            ? "Synthetic Monitoring API (Bambuchabank)"
            : opts.SourceName;

        // Deliberately leave SVC-TELEMETRY-HUB and other objects unmapped to demonstrate Unmonitored honestly!
        var seedMappings = new (Guid ObjectId, string CheckId, string DisplayName, int TtlSeconds)[]
        {
            (SyntheticSeedData.ObjGwEngProxyId, "CHK-ENG-PROXY-HTTP", "Synthetic Nginx Proxy HTTP Readiness", 300),
            (SyntheticSeedData.ObjAppJiraNode1Id, "CHK-JIRA-NODE-01", "Jira Data Center Node 01 HTTP Health API", 300),
            (SyntheticSeedData.ObjAppJiraNode2Id, "CHK-JIRA-NODE-02", "Jira Data Center Node 02 Index Queue API", 300),
            (SyntheticSeedData.ObjDbJiraSharedId, "CHK-JIRA-PG-PRIMARY", "Jira Shared PostgreSQL Replication Check", 300),
            (M5cExpandedPortfolioSeed.ObjStoJiraNfsId, "CHK-JIRA-NFS-MOUNT", "Jira Shared NFS Mount Heartbeat", 300),
            (SyntheticSeedData.ObjSvcAuthTokenId, "CHK-AUTH-OIDC-JWKS", "Identity Token Service OIDC JWKS Check", 300),
            (SyntheticSeedData.ObjDbBackupVaultId, "CHK-BACKUP-VAULT", "Immutable Backup Vault Availability API", 300),
            (SyntheticSeedData.ObjAppDigitalBankingId, "CHK-DIGITAL-WEB", "Digital Banking Web Edge Synthetic Check", 300),
            (SyntheticSeedData.ObjAppAiAgentId, "CHK-AI-GATEWAY", "Enterprise AI Agent Gateway Inference Check", 300),
            (SyntheticSeedData.ObjDbLedgerCoreId, "CHK-LEDGER-CORE-DB", "Core Ledger Cluster Availability Check", 300),
            (SyntheticSeedData.ObjAppPaymentSwitchId, "CHK-PAY-SWITCH-ISO", "Payment Switch ISO-20022 Standby Link Check", 300),
        };

        var existingObjectIds = await db.CatalogObjects
            .AsNoTracking()
            .Select(o => o.Id)
            .ToHashSetAsync(ct);

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            foreach (var m in seedMappings)
            {
                if (!existingObjectIds.Contains(m.ObjectId))
                {
                    continue;
                }

                await using var cmd = new NpgsqlCommand(
                    """
                    INSERT INTO monitoring_check_mappings (
                        id, object_id, source_name, external_check_id, check_display_name,
                        freshness_ttl_seconds, is_enabled, created_by, created_at_utc, updated_at_utc)
                    VALUES (
                        @id, @objId, @source, @checkId, @display,
                        @ttl, true, 'system-seed', @now, @now)
                    ON CONFLICT (object_id, source_name, external_check_id) DO NOTHING
                    """,
                    conn);
                cmd.Parameters.AddWithValue("id", Guid.NewGuid());
                cmd.Parameters.AddWithValue("objId", m.ObjectId);
                cmd.Parameters.AddWithValue("source", source);
                cmd.Parameters.AddWithValue("checkId", m.CheckId);
                cmd.Parameters.AddWithValue("display", m.DisplayName);
                cmd.Parameters.AddWithValue("ttl", m.TtlSeconds);
                cmd.Parameters.AddWithValue("now", now);
                await cmd.ExecuteNonQueryAsync(ct);
            }
        }
        finally
        {
            if (shouldClose)
            {
                await conn.CloseAsync();
            }
        }
    }

    public async Task<ServiceResult<LiveStatusAdapterHealthDto>> GetHealthAsync(UserContext user, CancellationToken ct)
    {
        var canManage = user.WorkspaceGrants.Any(g => g.Role >= WorkspaceRole.Editor);
        var readable = await LoadReadableObjectsAsync(user, null, ct);
        var mappings = await LoadMappingsAsync(readable.Keys.ToHashSet(), ct);
        var mappedObjectCount = mappings.Where(m => m.IsEnabled).Select(m => m.ObjectId).Distinct().Count();

        return ServiceResult<LiveStatusAdapterHealthDto>.Ok(new LiveStatusAdapterHealthDto(
            options.Enabled,
            options.ConnectorMode,
            options.SourceName,
            options.DefaultFreshnessTtlSeconds,
            ReadOnly: true,
            CanManageMappings: options.Enabled && canManage,
            AuthorizedMappedObjectCount: options.Enabled ? mappedObjectCount : 0));
    }

    public async Task<ServiceResult<LiveStatusSnapshotResponseDto>> GetSnapshotAsync(
        UserContext user,
        Guid[]? objectIds,
        string? scenario,
        CancellationToken ct)
    {
        var mode = string.IsNullOrWhiteSpace(scenario) ? "baseline" : scenario.Trim().ToLowerInvariant();
        if (!ValidScenarios.Contains(mode))
        {
            return ServiceResult<LiveStatusSnapshotResponseDto>.Fail(
                422,
                "INVALID_LIVE_STATUS_SCENARIO",
                "Scenario must be baseline, all_stale, or outage.");
        }

        var now = DateTime.UtcNow;
        if (!options.Enabled)
        {
            return ServiceResult<LiveStatusSnapshotResponseDto>.Ok(new LiveStatusSnapshotResponseDto(
                Enabled: false,
                AdapterAvailable: false,
                options.ConnectorMode,
                options.SourceName,
                mode,
                now,
                "Live Status adapter is disabled in configuration. Architecture Mode remains fully operational.",
                new LiveStatusSummaryDto(0, 0, 0, 0, 0, 0),
                []));
        }

        var filterSet = objectIds is { Length: > 0 } ? new HashSet<Guid>(objectIds) : null;
        var readable = await LoadReadableObjectsAsync(user, filterSet, ct);
        var mappings = await LoadMappingsAsync(readable.Keys.ToHashSet(), ct);
        var enabledMappingsByObj = mappings
            .Where(m => m.IsEnabled)
            .GroupBy(m => m.ObjectId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var checkIds = enabledMappingsByObj.Values
            .SelectMany(list => list.Select(m => m.ExternalCheckId))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var batch = checkIds.Count > 0
            ? await adapter.FetchChecksAsync(checkIds, mode, ct)
            : new MonitoringAdapterBatchResult(
                options.SourceName,
                now,
                IsAvailable: !options.SimulateOutage && mode != "outage",
                ErrorMessage: (options.SimulateOutage || mode == "outage")
                    ? "Synthetic monitoring API adapter simulated HTTP 503 timeout."
                    : string.Empty,
                ObservationsByCheckId: new Dictionary<string, MonitoringCheckObservation>(StringComparer.OrdinalIgnoreCase));

        var items = new List<ObjectLiveStatusDto>();
        foreach (var obj in readable.Values.OrderBy(o => o.ObjectKey, StringComparer.OrdinalIgnoreCase))
        {
            var objMappings = enabledMappingsByObj.GetValueOrDefault(obj.Id) ?? [];
            items.Add(EvaluateObject(obj, objMappings, batch));
        }

        var summary = new LiveStatusSummaryDto(
            OperationalCount: items.Count(i => i.NormalizedStatus == nameof(NormalizedLiveStatus.Operational)),
            DegradedCount: items.Count(i => i.NormalizedStatus == nameof(NormalizedLiveStatus.Degraded)),
            UnavailableCount: items.Count(i => i.NormalizedStatus == nameof(NormalizedLiveStatus.Unavailable)),
            MaintenanceCount: items.Count(i => i.NormalizedStatus == nameof(NormalizedLiveStatus.Maintenance)),
            UnknownCount: items.Count(i => i.NormalizedStatus == nameof(NormalizedLiveStatus.Unknown)),
            UnmonitoredCount: items.Count(i => i.NormalizedStatus == nameof(NormalizedLiveStatus.Unmonitored)));

        return ServiceResult<LiveStatusSnapshotResponseDto>.Ok(new LiveStatusSnapshotResponseDto(
            Enabled: true,
            AdapterAvailable: batch.IsAvailable,
            options.ConnectorMode,
            batch.SourceName,
            mode,
            batch.FetchedAtUtc,
            batch.ErrorMessage,
            summary,
            items));
    }

    public async Task<ServiceResult<ObjectLiveStatusDto>> GetObjectStatusAsync(
        UserContext user,
        Guid objectId,
        string? scenario,
        CancellationToken ct)
    {
        var mode = string.IsNullOrWhiteSpace(scenario) ? "baseline" : scenario.Trim().ToLowerInvariant();
        if (!ValidScenarios.Contains(mode))
        {
            return ServiceResult<ObjectLiveStatusDto>.Fail(
                422,
                "INVALID_LIVE_STATUS_SCENARIO",
                "Scenario must be baseline, all_stale, or outage.");
        }

        var readable = await LoadReadableObjectsAsync(user, new HashSet<Guid> { objectId }, ct);
        if (!readable.TryGetValue(objectId, out var obj))
        {
            return ServiceResult<ObjectLiveStatusDto>.Fail(
                404,
                "OBJECT_NOT_FOUND",
                "Object was not found or access is denied.");
        }

        var now = DateTime.UtcNow;
        if (!options.Enabled)
        {
            return ServiceResult<ObjectLiveStatusDto>.Ok(new ObjectLiveStatusDto(
                obj.Id,
                obj.ObjectKey,
                obj.Title,
                obj.ObjectType.Category,
                obj.Workspace.Key,
                nameof(NormalizedLiveStatus.Unmonitored),
                IsStale: false,
                MappedCheckCount: 0,
                ObservedAtUtc: null,
                FetchedAtUtc: now,
                FreshnessTtlSeconds: null,
                AgeSeconds: null,
                SourceName: options.SourceName,
                Reason: "Live Status adapter is disabled in configuration.",
                Checks: []));
        }

        var mappings = (await LoadMappingsAsync(new HashSet<Guid> { objectId }, ct))
            .Where(m => m.IsEnabled)
            .ToList();

        var checkIds = mappings.Select(m => m.ExternalCheckId).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var batch = checkIds.Count > 0
            ? await adapter.FetchChecksAsync(checkIds, mode, ct)
            : new MonitoringAdapterBatchResult(
                options.SourceName,
                now,
                IsAvailable: !options.SimulateOutage && mode != "outage",
                ErrorMessage: string.Empty,
                ObservationsByCheckId: new Dictionary<string, MonitoringCheckObservation>(StringComparer.OrdinalIgnoreCase));

        return ServiceResult<ObjectLiveStatusDto>.Ok(EvaluateObject(obj, mappings, batch));
    }

    public async Task<ServiceResult<IReadOnlyList<MonitoringCheckMappingDto>>> ListAuthorizedMappingsAsync(
        UserContext user,
        Guid? objectId,
        CancellationToken ct)
    {
        var filterSet = objectId.HasValue ? new HashSet<Guid> { objectId.Value } : null;
        var readable = await LoadReadableObjectsAsync(user, filterSet, ct);
        var rows = await LoadMappingsAsync(readable.Keys.ToHashSet(), ct);

        var result = rows
            .Select(r =>
            {
                var obj = readable[r.ObjectId];
                return new MonitoringCheckMappingDto(
                    r.Id,
                    r.ObjectId,
                    obj.ObjectKey,
                    obj.Title,
                    r.SourceName,
                    r.ExternalCheckId,
                    r.CheckDisplayName,
                    r.FreshnessTtlSeconds,
                    r.IsEnabled,
                    r.UpdatedAtUtc);
            })
            .OrderBy(m => m.ObjectKey, StringComparer.OrdinalIgnoreCase)
            .ThenBy(m => m.ExternalCheckId, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return ServiceResult<IReadOnlyList<MonitoringCheckMappingDto>>.Ok(result);
    }

    public async Task<ServiceResult<MonitoringCheckMappingDto>> UpsertMappingAsync(
        UserContext user,
        UpsertMonitoringMappingRequest request,
        CancellationToken ct)
    {
        if (!options.Enabled)
        {
            return ServiceResult<MonitoringCheckMappingDto>.Fail(
                503,
                "LIVE_STATUS_DISABLED",
                "Live Status adapter is disabled in configuration.");
        }

        if (request.ObjectId == Guid.Empty || string.IsNullOrWhiteSpace(request.ExternalCheckId) || string.IsNullOrWhiteSpace(request.CheckDisplayName))
        {
            return ServiceResult<MonitoringCheckMappingDto>.Fail(
                422,
                "INVALID_MONITORING_MAPPING",
                "ObjectId, ExternalCheckId, and CheckDisplayName are required.");
        }

        if (request.FreshnessTtlSeconds <= 0 || request.FreshnessTtlSeconds > 86400)
        {
            return ServiceResult<MonitoringCheckMappingDto>.Fail(
                422,
                "INVALID_FRESHNESS_TTL",
                "FreshnessTtlSeconds must be between 1 and 86400 seconds.");
        }

        var readable = await LoadReadableObjectsAsync(user, new HashSet<Guid> { request.ObjectId }, ct);
        if (!readable.TryGetValue(request.ObjectId, out var obj))
        {
            return ServiceResult<MonitoringCheckMappingDto>.Fail(404, "OBJECT_NOT_FOUND", "Object was not found or access is denied.");
        }

        if (!policy.CanEditObject(user, obj))
        {
            return ServiceResult<MonitoringCheckMappingDto>.Fail(
                403,
                "MONITORING_MAPPING_FORBIDDEN",
                "Only home-workspace Editors or Admins can manage monitoring check mappings for this object.");
        }

        var sourceName = string.IsNullOrWhiteSpace(request.SourceName) ? options.SourceName : request.SourceName.Trim();
        var checkId = request.ExternalCheckId.Trim();
        var displayName = request.CheckDisplayName.Trim();
        var now = DateTime.UtcNow;

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        Guid mappingId;

        await using (var cmd = new NpgsqlCommand(
            """
            INSERT INTO monitoring_check_mappings (
                id, object_id, source_name, external_check_id, check_display_name,
                freshness_ttl_seconds, is_enabled, created_by, created_at_utc, updated_at_utc)
            VALUES (
                @id, @objId, @source, @checkId, @display,
                @ttl, true, @actor, @now, @now)
            ON CONFLICT (object_id, source_name, external_check_id) DO UPDATE SET
                check_display_name = EXCLUDED.check_display_name,
                freshness_ttl_seconds = EXCLUDED.freshness_ttl_seconds,
                is_enabled = true,
                updated_at_utc = EXCLUDED.updated_at_utc
            RETURNING id
            """,
            conn))
        {
            cmd.Parameters.AddWithValue("id", Guid.NewGuid());
            cmd.Parameters.AddWithValue("objId", obj.Id);
            cmd.Parameters.AddWithValue("source", sourceName);
            cmd.Parameters.AddWithValue("checkId", checkId);
            cmd.Parameters.AddWithValue("display", displayName);
            cmd.Parameters.AddWithValue("ttl", request.FreshnessTtlSeconds);
            cmd.Parameters.AddWithValue("actor", user.UserId);
            cmd.Parameters.AddWithValue("now", now);
            mappingId = (Guid)(await cmd.ExecuteScalarAsync(ct))!;
        }

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "UPSERT_MONITORING_MAPPING",
            TargetType = "MonitoringCheckMapping",
            TargetId = obj.Id,
            WorkspaceId = obj.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"object={obj.ObjectKey};checkId={checkId};ttl={request.FreshnessTtlSeconds}",
            OccurredAtUtc = now,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return ServiceResult<MonitoringCheckMappingDto>.Ok(new MonitoringCheckMappingDto(
            mappingId,
            obj.Id,
            obj.ObjectKey,
            obj.Title,
            sourceName,
            checkId,
            displayName,
            request.FreshnessTtlSeconds,
            true,
            now));
    }

    public async Task<ServiceResult<bool>> DeleteMappingAsync(UserContext user, Guid mappingId, CancellationToken ct)
    {
        if (!options.Enabled)
        {
            return ServiceResult<bool>.Fail(503, "LIVE_STATUS_DISABLED", "Live Status adapter is disabled in configuration.");
        }

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        Guid? objectId = null;
        string checkId = string.Empty;
        try
        {
            await using var findCmd = new NpgsqlCommand(
                "SELECT object_id, external_check_id FROM monitoring_check_mappings WHERE id = @id",
                conn);
            findCmd.Parameters.AddWithValue("id", mappingId);
            await using var reader = await findCmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                objectId = reader.GetGuid(0);
                checkId = reader.GetString(1);
            }
        }
        finally
        {
            if (shouldClose)
            {
                await conn.CloseAsync();
            }
        }

        if (!objectId.HasValue)
        {
            return ServiceResult<bool>.Fail(404, "MAPPING_NOT_FOUND", "Monitoring check mapping was not found.");
        }

        var readable = await LoadReadableObjectsAsync(user, new HashSet<Guid> { objectId.Value }, ct);
        if (!readable.TryGetValue(objectId.Value, out var obj))
        {
            return ServiceResult<bool>.Fail(404, "MAPPING_NOT_FOUND", "Monitoring check mapping was not found.");
        }

        if (!policy.CanEditObject(user, obj))
        {
            return ServiceResult<bool>.Fail(
                403,
                "MONITORING_MAPPING_FORBIDDEN",
                "Only home-workspace Editors or Admins can remove monitoring check mappings for this object.");
        }

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var txConn = (NpgsqlConnection)db.Database.GetDbConnection();
        await using (var delCmd = new NpgsqlCommand("DELETE FROM monitoring_check_mappings WHERE id = @id", txConn))
        {
            delCmd.Parameters.AddWithValue("id", mappingId);
            await delCmd.ExecuteNonQueryAsync(ct);
        }

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "DELETE_MONITORING_MAPPING",
            TargetType = "MonitoringCheckMapping",
            TargetId = obj.Id,
            WorkspaceId = obj.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"object={obj.ObjectKey};checkId={checkId}",
            OccurredAtUtc = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return ServiceResult<bool>.Ok(true);
    }

    private static ObjectLiveStatusDto EvaluateObject(
        CatalogObject obj,
        IReadOnlyList<MappingRow> mappings,
        MonitoringAdapterBatchResult batch)
    {
        if (mappings.Count == 0)
        {
            return new ObjectLiveStatusDto(
                obj.Id,
                obj.ObjectKey,
                obj.Title,
                obj.ObjectType.Category,
                obj.Workspace.Key,
                nameof(NormalizedLiveStatus.Unmonitored),
                IsStale: false,
                MappedCheckCount: 0,
                ObservedAtUtc: null,
                FetchedAtUtc: batch.FetchedAtUtc,
                FreshnessTtlSeconds: null,
                AgeSeconds: null,
                SourceName: batch.SourceName,
                Reason: "No monitoring check is mapped to this canonical object.",
                Checks: []);
        }

        var checkEvals = new List<LiveStatusCheckEvaluationDto>(mappings.Count);
        var statuses = new List<NormalizedLiveStatus>(mappings.Count);

        foreach (var m in mappings)
        {
            batch.ObservationsByCheckId.TryGetValue(m.ExternalCheckId, out var obs);
            var (status, isStale, ageSeconds, reason) = LiveStatusNormalizer.EvaluateObservation(
                obs,
                batch.IsAvailable,
                batch.ErrorMessage,
                batch.FetchedAtUtc,
                m.FreshnessTtlSeconds);

            statuses.Add(status);
            checkEvals.Add(new LiveStatusCheckEvaluationDto(
                m.Id,
                m.ExternalCheckId,
                m.CheckDisplayName,
                m.SourceName,
                status.ToString(),
                obs?.RawState ?? string.Empty,
                obs?.ObservedAtUtc,
                batch.FetchedAtUtc,
                m.FreshnessTtlSeconds,
                ageSeconds,
                isStale,
                reason));
        }

        var aggregated = LiveStatusNormalizer.Aggregate(statuses);
        var dominant = checkEvals.FirstOrDefault(c => c.NormalizedStatus == aggregated.ToString()) ?? checkEvals[0];
        var anyStale = checkEvals.Any(c => c.IsStale);
        var latestObserved = checkEvals
            .Where(c => c.ObservedAtUtc.HasValue)
            .Select(c => c.ObservedAtUtc!.Value)
            .OrderByDescending(d => d)
            .Cast<DateTime?>()
            .FirstOrDefault();

        return new ObjectLiveStatusDto(
            obj.Id,
            obj.ObjectKey,
            obj.Title,
            obj.ObjectType.Category,
            obj.Workspace.Key,
            aggregated.ToString(),
            IsStale: anyStale,
            MappedCheckCount: mappings.Count,
            ObservedAtUtc: latestObserved,
            FetchedAtUtc: batch.FetchedAtUtc,
            FreshnessTtlSeconds: dominant.FreshnessTtlSeconds,
            AgeSeconds: dominant.AgeSeconds,
            SourceName: dominant.SourceName,
            Reason: dominant.Reason,
            Checks: checkEvals);
    }

    private sealed record MappingRow(
        Guid Id,
        Guid ObjectId,
        string SourceName,
        string ExternalCheckId,
        string CheckDisplayName,
        int FreshnessTtlSeconds,
        bool IsEnabled,
        DateTime UpdatedAtUtc);

    private async Task<Dictionary<Guid, CatalogObject>> LoadReadableObjectsAsync(
        UserContext user,
        HashSet<Guid>? filterIds,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var query = db.CatalogObjects
            .AsNoTracking()
            .Include(o => o.ObjectType)
            .Include(o => o.Workspace)
            .Where(o => o.Lifecycle == RecordLifecycle.Active);

        if (filterIds is not null)
        {
            query = query.Where(o => filterIds.Contains(o.Id));
        }

        var candidates = await query.ToListAsync(ct);
        var grants = await db.ObjectReuseGrants
            .AsNoTracking()
            .Where(g => g.IsActive)
            .ToListAsync(ct);
        var grantsByObject = grants.GroupBy(g => g.ObjectId).ToDictionary(g => g.Key, g => g.ToList());

        var readable = new Dictionary<Guid, CatalogObject>();
        foreach (var obj in candidates)
        {
            var objGrants = grantsByObject.GetValueOrDefault(obj.Id) ?? [];
            if (policy.CanReadObject(user, obj, objGrants, now, out _))
            {
                readable[obj.Id] = obj;
            }
        }

        return readable;
    }

    private async Task<List<MappingRow>> LoadMappingsAsync(HashSet<Guid> allowedObjectIds, CancellationToken ct)
    {
        if (allowedObjectIds.Count == 0)
        {
            return [];
        }

        var list = new List<MappingRow>();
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
                SELECT id, object_id, source_name, external_check_id, check_display_name,
                       freshness_ttl_seconds, is_enabled, updated_at_utc
                FROM monitoring_check_mappings
                WHERE object_id = ANY(@ids)
                """,
                conn);
            cmd.Parameters.AddWithValue("ids", allowedObjectIds.ToArray());
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(new MappingRow(
                    reader.GetGuid(0),
                    reader.GetGuid(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetInt32(5),
                    reader.GetBoolean(6),
                    reader.GetDateTime(7)));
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
}
