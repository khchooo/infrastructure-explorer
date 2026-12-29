using System.Data;
using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InfrastructureExplorer.Infrastructure;

public sealed record SecurityPolicySettings(
    string EnvironmentName,
    bool EnableSyntheticDevAuth,
    bool OidcConfigured,
    bool OidcRequireHttpsMetadata,
    bool RequireStepUpForReveal,
    int RevealSessionTtlMinutes,
    bool AllowSensitiveExport,
    bool JiraEnabled,
    bool LiveStatusEnabled);

public sealed record AuditEventViewDto(
    Guid Id,
    string ActorId,
    string Action,
    string TargetType,
    Guid? TargetId,
    Guid? WorkspaceId,
    string? WorkspaceKey,
    string Outcome,
    string DetailsRedacted,
    string CorrelationId,
    string AuthScheme,
    DateTime OccurredAtUtc);

public sealed record AuditLogPageDto(
    int TotalMatching,
    int Limit,
    IReadOnlyList<string> AvailableActions,
    IReadOnlyList<AuditEventViewDto> Items);

public sealed record SensitiveRevealRequest(string? Reason);

public sealed record SensitiveRevealStatusDto(
    bool IsActive,
    Guid? SessionId,
    DateTime? GrantedAtUtc,
    DateTime? ExpiresAtUtc,
    int RemainingSeconds,
    bool StepUpVerified,
    bool CanRevealSensitive,
    bool RequireStepUpForReveal,
    bool HasStepUpMfa,
    bool AllowSensitiveExport,
    bool CanExportSensitive);

public sealed record ArchitectureExportRequest(
    Guid? WorkspaceId = null,
    bool IncludeSensitive = false);

public sealed record ExportedWorkspaceDto(Guid Id, string Key, string Name, string DefaultClassification);

public sealed record ExportedObjectDto(
    Guid Id,
    string ObjectKey,
    string Title,
    string ObjectTypeKey,
    string Category,
    Guid WorkspaceId,
    string WorkspaceKey,
    Guid? ParentObjectId,
    string OwnerTeam,
    string Environment,
    string Classification,
    string Lifecycle,
    int RowVersion);

public sealed record ExportedRelationshipDto(
    Guid Id,
    string RelationshipKey,
    Guid SourceObjectId,
    Guid TargetObjectId,
    string RelationshipTypeKey,
    Guid WorkspaceId,
    string Protocol,
    string ChannelOrPort,
    string Purpose,
    string Criticality,
    string Classification);

public sealed record ExportedDiagramDto(
    Guid DiagramId,
    Guid ActiveReleaseId,
    int ReleaseNumber,
    string Title,
    Guid WorkspaceId,
    string WorkspaceKey,
    DateTime PublishedAtUtc);

public sealed record SanitizedArchitectureExportDto(
    string SchemaVersion,
    DateTime ExportedAtUtc,
    string ExportedBy,
    string AuthScheme,
    string CorrelationId,
    bool Sanitized,
    bool SensitiveFieldsOmitted,
    IReadOnlyList<ExportedWorkspaceDto> Workspaces,
    IReadOnlyList<ExportedObjectDto> Objects,
    IReadOnlyList<ExportedRelationshipDto> Relationships,
    IReadOnlyList<ExportedDiagramDto> PublishedDiagrams);

public sealed record AdminReuseGrantDto(
    Guid Id,
    Guid ObjectId,
    string ObjectKey,
    string ObjectTitle,
    string SourceWorkspaceKey,
    Guid TargetWorkspaceId,
    string TargetWorkspaceKey,
    string TargetWorkspaceName,
    string GrantedBy,
    string Reason,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? ExpiresAtUtc,
    bool CanRevoke);

public sealed record RevokeReuseGrantRequest(string? Reason);

public sealed record SecurityPostureDto(
    string Environment,
    string AuthMode,
    bool OidcConfigured,
    bool OidcHttpsEnforced,
    bool DevAuthEnabled,
    bool RequireStepUpForReveal,
    int RevealSessionTtlMinutes,
    bool AllowSensitiveExport,
    bool AuditImmutabilityTriggerActive,
    bool SecurityHeadersActive,
    bool JiraIntegrationEnabled,
    bool LiveStatusEnabled,
    int AuthorizedAuditEventCount,
    int ActiveReuseGrantCount,
    IReadOnlyList<string> OpenPilotDecisions);

public sealed class AdminAuditSecurityService(
    ExplorerDbContext db,
    AuthorizationPolicyService policy,
    SecurityPolicySettings settings)
{
    public async Task<ServiceResult<AuditLogPageDto>> QueryAuditAsync(
        UserContext user,
        string? action,
        string? outcome,
        string? actorId,
        Guid? workspaceId,
        string? search,
        int? limit,
        string correlationId,
        CancellationToken ct)
    {
        if (!user.CanQueryAudit)
        {
            await AppendAuditAsync(
                user, "QUERY_AUDIT_LOG", "AuditEvent", null, workspaceId, "Denied",
                "Caller lacks Audit read or Workspace Admin permission.", correlationId, ct);
            return ServiceResult<AuditLogPageDto>.Fail(
                403, "AUDIT_ACCESS_DENIED", "Auditor or Workspace Admin permission is required to view audit logs.");
        }

        var accessibleWorkspaces = user.AccessibleWorkspaceIds;
        if (workspaceId is Guid filterWs && !accessibleWorkspaces.Contains(filterWs))
        {
            return ServiceResult<AuditLogPageDto>.Fail(
                403, "WORKSPACE_ACCESS_DENIED", "You do not have access to the requested workspace audit scope.");
        }

        var boundedLimit = Math.Clamp(limit ?? 100, 1, 200);
        var workspaceLookup = await db.Workspaces.AsNoTracking()
            .ToDictionaryAsync(w => w.Id, w => w.Key, ct);

        var query = db.AuditEvents.AsNoTracking().AsQueryable();

        // Scope audit rows to workspaces the caller can access (global system rows visible only to auditors/admins).
        if (workspaceId is Guid wsId)
        {
            query = query.Where(a => a.WorkspaceId == wsId);
        }
        else
        {
            query = query.Where(a => a.WorkspaceId == null || accessibleWorkspaces.Contains(a.WorkspaceId.Value));
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            var act = action.Trim();
            query = query.Where(a => a.Action == act);
        }

        if (!string.IsNullOrWhiteSpace(outcome))
        {
            var oc = outcome.Trim();
            query = query.Where(a => a.Outcome == oc);
        }

        if (!string.IsNullOrWhiteSpace(actorId))
        {
            var actor = actorId.Trim();
            query = query.Where(a => a.ActorId == actor);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLowerInvariant();
            query = query.Where(a =>
                a.Action.ToLower().Contains(q)
                || a.ActorId.ToLower().Contains(q)
                || a.TargetType.ToLower().Contains(q)
                || a.DetailsRedacted.ToLower().Contains(q)
                || a.CorrelationId.ToLower().Contains(q));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(a => a.OccurredAtUtc)
            .ThenByDescending(a => a.Id)
            .Take(boundedLimit)
            .ToListAsync(ct);

        var actions = await db.AuditEvents.AsNoTracking()
            .Where(a => a.WorkspaceId == null || accessibleWorkspaces.Contains(a.WorkspaceId.Value))
            .Select(a => a.Action)
            .Distinct()
            .OrderBy(a => a)
            .ToListAsync(ct);

        var dtos = items.Select(a => new AuditEventViewDto(
            a.Id,
            a.ActorId,
            a.Action,
            a.TargetType,
            a.TargetId,
            a.WorkspaceId,
            a.WorkspaceId is Guid wid && workspaceLookup.TryGetValue(wid, out var wKey) ? wKey : null,
            a.Outcome,
            a.DetailsRedacted,
            a.CorrelationId,
            a.AuthScheme,
            a.OccurredAtUtc)).ToList();

        return ServiceResult<AuditLogPageDto>.Ok(new AuditLogPageDto(total, boundedLimit, actions, dtos));
    }

    public async Task<ServiceResult<SensitiveRevealStatusDto>> GetRevealStatusAsync(
        UserContext user,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var active = await GetLatestActiveRevealSessionAsync(user.UserId, now, ct);
        return ServiceResult<SensitiveRevealStatusDto>.Ok(BuildRevealStatus(user, active, now));
    }

    public async Task<ServiceResult<SensitiveRevealStatusDto>> RequestRevealSessionAsync(
        UserContext user,
        SensitiveRevealRequest? request,
        string correlationId,
        CancellationToken ct)
    {
        var reason = string.IsNullOrWhiteSpace(request?.Reason)
            ? "Explicit authorized sensitive-detail inspection."
            : request.Reason.Trim();

        if (reason.Length > 500)
        {
            return ServiceResult<SensitiveRevealStatusDto>.Fail(422, "REASON_TOO_LONG", "Reason must be 500 characters or fewer.");
        }

        var unsafeReason = SecurityInputSanitizer.ValidateSafeText(reason, "reason");
        if (unsafeReason is not null)
        {
            return ServiceResult<SensitiveRevealStatusDto>.Fail(422, "UNSAFE_INPUT_REJECTED", unsafeReason);
        }

        if (!policy.CanRequestRevealGlobally(user))
        {
            await AppendAuditAsync(
                user, "SENSITIVE_REVEAL_DENIED", "SensitiveAccessSession", null, null, "Denied",
                "Caller lacks sensitive reveal grant or Restricted clearance.", correlationId, ct);
            return ServiceResult<SensitiveRevealStatusDto>.Fail(
                403, "SENSITIVE_REVEAL_DENIED", "Explicit sensitive-data reveal permission is required.");
        }

        if (settings.RequireStepUpForReveal && !user.HasStepUpMfa)
        {
            await AppendAuditAsync(
                user, "SENSITIVE_REVEAL_STEP_UP_REQUIRED", "SensitiveAccessSession", null, null, "Denied",
                "Step-up MFA claim required before granting sensitive reveal session.", correlationId, ct);
            return ServiceResult<SensitiveRevealStatusDto>.Fail(
                403, "STEP_UP_MFA_REQUIRED", "Step-up MFA verification is required before revealing restricted fields.");
        }

        var now = DateTime.UtcNow;
        var ttlMinutes = Math.Clamp(settings.RevealSessionTtlMinutes, 1, 60);
        var expiresAt = now.AddMinutes(ttlMinutes);
        var sessionId = Guid.NewGuid();

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE sensitive_reveal_sessions
            SET revoked_at_utc = {now}
            WHERE actor_id = {user.UserId} AND revoked_at_utc IS NULL AND expires_at_utc > {now}
            """, ct);

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO sensitive_reveal_sessions
                (id, actor_id, granted_at_utc, expires_at_utc, revoked_at_utc, reason, step_up_verified, correlation_id)
            VALUES
                ({sessionId}, {user.UserId}, {now}, {expiresAt}, NULL, {reason}, {user.HasStepUpMfa}, {correlationId})
            """, ct);

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "SENSITIVE_REVEAL_GRANTED",
            TargetType = "SensitiveAccessSession",
            TargetId = sessionId,
            WorkspaceId = null,
            Outcome = "Allowed",
            DetailsRedacted = $"Reveal session granted for {ttlMinutes}m (stepUp={user.HasStepUpMfa}); no secret values logged.",
            CorrelationId = correlationId,
            AuthScheme = user.AuthScheme,
            OccurredAtUtc = now,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var session = new RevealSessionRow(sessionId, now, expiresAt, user.HasStepUpMfa);
        return ServiceResult<SensitiveRevealStatusDto>.Ok(BuildRevealStatus(user, session, now));
    }

    public async Task<ServiceResult<SensitiveRevealStatusDto>> HideRevealSessionAsync(
        UserContext user,
        string correlationId,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var revokedCount = await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE sensitive_reveal_sessions
            SET revoked_at_utc = {now}
            WHERE actor_id = {user.UserId} AND revoked_at_utc IS NULL AND expires_at_utc > {now}
            """, ct);

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "SENSITIVE_REVEAL_REVOKED",
            TargetType = "SensitiveAccessSession",
            TargetId = null,
            WorkspaceId = null,
            Outcome = "Allowed",
            DetailsRedacted = $"Revoked {revokedCount} active sensitive reveal session(s).",
            CorrelationId = correlationId,
            AuthScheme = user.AuthScheme,
            OccurredAtUtc = now,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return ServiceResult<SensitiveRevealStatusDto>.Ok(BuildRevealStatus(user, null, now));
    }

    public async Task<ServiceResult<SanitizedArchitectureExportDto>> ExportSanitizedArchitectureAsync(
        UserContext user,
        ArchitectureExportRequest? request,
        string correlationId,
        CancellationToken ct)
    {
        var req = request ?? new ArchitectureExportRequest();

        // AC-027: Sensitive export requires an explicit separate export grant AND policy toggle (OFF by default).
        if (req.IncludeSensitive)
        {
            if (!settings.AllowSensitiveExport || !user.CanExportSensitive || !policy.CanRequestRevealGlobally(user))
            {
                await AppendAuditAsync(
                    user, "EXPORT_SENSITIVE_DENIED", "ArchitectureExport", null, req.WorkspaceId, "Denied",
                    "Sensitive export requested without explicit sensitive-export grant/policy.", correlationId, ct);
                return ServiceResult<SanitizedArchitectureExportDto>.Fail(
                    403, "SENSITIVE_EXPORT_DENIED", "Exporting restricted fields is disabled by default and requires a separate sensitive-export grant.");
            }
        }

        if (req.WorkspaceId is Guid filterWs && !user.HasWorkspaceAccess(filterWs))
        {
            await AppendAuditAsync(
                user, "EXPORT_ARCHITECTURE_JSON", "ArchitectureExport", null, filterWs, "Denied",
                "Caller lacks access to requested export workspace.", correlationId, ct);
            return ServiceResult<SanitizedArchitectureExportDto>.Fail(
                403, "WORKSPACE_ACCESS_DENIED", "You do not have access to export this workspace.");
        }

        var now = DateTime.UtcNow;
        var accessibleWorkspaceIds = req.WorkspaceId is Guid singleWs
            ? new HashSet<Guid> { singleWs }
            : user.AccessibleWorkspaceIds.ToHashSet();

        var workspaces = await db.Workspaces.AsNoTracking()
            .Where(w => accessibleWorkspaceIds.Contains(w.Id))
            .OrderBy(w => w.Key)
            .Select(w => new ExportedWorkspaceDto(w.Id, w.Key, w.Name, w.DefaultClassification.ToString()))
            .ToListAsync(ct);

        var allObjects = await db.CatalogObjects.AsNoTracking()
            .Include(o => o.ObjectType)
            .Include(o => o.Workspace)
            .Include(o => o.ReuseGrants)
            .Where(o => o.Lifecycle == RecordLifecycle.Active)
            .OrderBy(o => o.ObjectKey)
            .ToListAsync(ct);

        var authorizedObjects = new List<CatalogObject>();
        var authorizedObjectIds = new HashSet<Guid>();
        foreach (var obj in allObjects)
        {
            if (!policy.CanReadObject(user, obj, obj.ReuseGrants, now, out _))
            {
                continue;
            }
            if (req.WorkspaceId is Guid targetWs && obj.WorkspaceId != targetWs
                && !obj.ReuseGrants.Any(g => g.TargetWorkspaceId == targetWs && g.IsCurrentlyEffective(now)))
            {
                continue;
            }
            authorizedObjects.Add(obj);
            authorizedObjectIds.Add(obj.Id);
        }

        var exportedObjects = authorizedObjects
            .Select(o => new ExportedObjectDto(
                o.Id,
                o.ObjectKey,
                o.Title,
                o.ObjectType.Key,
                o.ObjectType.Category,
                o.WorkspaceId,
                o.Workspace.Key,
                o.ParentObjectId is Guid pid && authorizedObjectIds.Contains(pid) ? pid : null,
                o.OwnerTeam,
                o.Environment,
                o.Classification.ToString(),
                o.Lifecycle.ToString(),
                o.RowVersion))
            .ToList();

        var allRelationships = await db.CatalogRelationships.AsNoTracking()
            .Include(r => r.RelationshipType)
            .Include(r => r.SourceObject).ThenInclude(o => o.ReuseGrants)
            .Include(r => r.TargetObject).ThenInclude(o => o.ReuseGrants)
            .Where(r => r.Lifecycle == RecordLifecycle.Active && accessibleWorkspaceIds.Contains(r.WorkspaceId))
            .OrderBy(r => r.RelationshipKey)
            .ToListAsync(ct);

        var exportedRelationships = allRelationships
            .Where(r => authorizedObjectIds.Contains(r.SourceObjectId)
                && authorizedObjectIds.Contains(r.TargetObjectId)
                && policy.CanReadRelationship(user, r, r.SourceObject.ReuseGrants, r.TargetObject.ReuseGrants, now))
            .Select(r => new ExportedRelationshipDto(
                r.Id,
                r.RelationshipKey,
                r.SourceObjectId,
                r.TargetObjectId,
                r.RelationshipType.Key,
                r.WorkspaceId,
                r.Protocol,
                r.ChannelOrPort,
                r.Purpose,
                r.Criticality,
                r.Classification.ToString()))
            .ToList();

        var publishedDiagrams = await ReadAuthorizedPublishedDiagramsAsync(accessibleWorkspaceIds, ct);

        await AppendAuditAsync(
            user,
            "EXPORT_ARCHITECTURE_JSON",
            "ArchitectureExport",
            null,
            req.WorkspaceId,
            "Allowed",
            $"Exported sanitized JSON snapshot: workspaces={workspaces.Count}, objects={exportedObjects.Count}, relationships={exportedRelationships.Count}, publishedDiagrams={publishedDiagrams.Count}, sensitiveOmitted=true.",
            correlationId,
            ct);

        return ServiceResult<SanitizedArchitectureExportDto>.Ok(new SanitizedArchitectureExportDto(
            SchemaVersion: "1.0",
            ExportedAtUtc: now,
            ExportedBy: user.UserId,
            AuthScheme: user.AuthScheme,
            CorrelationId: correlationId,
            Sanitized: true,
            SensitiveFieldsOmitted: true,
            Workspaces: workspaces,
            Objects: exportedObjects,
            Relationships: exportedRelationships,
            PublishedDiagrams: publishedDiagrams));
    }

    public async Task<ServiceResult<IReadOnlyList<AdminReuseGrantDto>>> ListReuseGrantsAsync(
        UserContext user,
        CancellationToken ct)
    {
        if (!user.CanQueryAudit)
        {
            return ServiceResult<IReadOnlyList<AdminReuseGrantDto>>.Fail(
                403, "ADMIN_ACCESS_DENIED", "Workspace Admin or Auditor permission is required.");
        }

        var accessibleWorkspaces = user.AccessibleWorkspaceIds;
        var grants = await db.ObjectReuseGrants.AsNoTracking()
            .Include(g => g.Object).ThenInclude(o => o.Workspace)
            .Include(g => g.TargetWorkspace)
            .Where(g => accessibleWorkspaces.Contains(g.Object.WorkspaceId)
                || accessibleWorkspaces.Contains(g.TargetWorkspaceId))
            .OrderByDescending(g => g.IsActive)
            .ThenByDescending(g => g.CreatedAtUtc)
            .ToListAsync(ct);

        var rows = grants
            .Where(g => policy.CanReadObject(user, g.Object, [g], DateTime.UtcNow, out _))
            .Select(g => new AdminReuseGrantDto(
                g.Id,
                g.ObjectId,
                g.Object.ObjectKey,
                g.Object.Title,
                g.Object.Workspace.Key,
                g.TargetWorkspaceId,
                g.TargetWorkspace.Key,
                g.TargetWorkspace.Name,
                g.GrantedBy,
                g.Reason,
                g.IsActive,
                g.CreatedAtUtc,
                g.ExpiresAtUtc,
                g.IsActive && policy.CanManageReuseGrants(user, g.Object)))
            .ToList();

        return ServiceResult<IReadOnlyList<AdminReuseGrantDto>>.Ok(rows);
    }

    public async Task<ServiceResult<AdminReuseGrantDto>> RevokeReuseGrantAsync(
        UserContext user,
        Guid grantId,
        RevokeReuseGrantRequest? request,
        string correlationId,
        CancellationToken ct)
    {
        var reason = string.IsNullOrWhiteSpace(request?.Reason)
            ? "Revoked by workspace administrator."
            : request.Reason.Trim();
        var unsafeReason = SecurityInputSanitizer.ValidateSafeText(reason, "reason");
        if (unsafeReason is not null)
        {
            return ServiceResult<AdminReuseGrantDto>.Fail(422, "UNSAFE_INPUT_REJECTED", unsafeReason);
        }

        var grant = await db.ObjectReuseGrants
            .Include(g => g.Object).ThenInclude(o => o.Workspace)
            .Include(g => g.TargetWorkspace)
            .FirstOrDefaultAsync(g => g.Id == grantId, ct);

        if (grant is null)
        {
            return ServiceResult<AdminReuseGrantDto>.Fail(404, "GRANT_NOT_FOUND", "Reuse grant not found.");
        }

        if (!policy.CanManageReuseGrants(user, grant.Object))
        {
            await AppendAuditAsync(
                user, "REVOKE_REUSE_GRANT", "ObjectReuseGrant", grant.Id, grant.Object.WorkspaceId, "Denied",
                "Caller lacks home-workspace Admin role or clearance to revoke reuse grant.", correlationId, ct);
            return ServiceResult<AdminReuseGrantDto>.Fail(
                403, "REUSE_GRANT_REVOKE_DENIED", "Home-workspace Admin role and clearance are required to revoke reuse grants.");
        }

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        grant.IsActive = false;
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "REVOKE_REUSE_GRANT",
            TargetType = "ObjectReuseGrant",
            TargetId = grant.Id,
            WorkspaceId = grant.Object.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Revoked reuse grant for {grant.Object.ObjectKey} in {grant.TargetWorkspace.Key}. Reason: {reason}",
            CorrelationId = correlationId,
            AuthScheme = user.AuthScheme,
            OccurredAtUtc = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return ServiceResult<AdminReuseGrantDto>.Ok(new AdminReuseGrantDto(
            grant.Id,
            grant.ObjectId,
            grant.Object.ObjectKey,
            grant.Object.Title,
            grant.Object.Workspace.Key,
            grant.TargetWorkspaceId,
            grant.TargetWorkspace.Key,
            grant.TargetWorkspace.Name,
            grant.GrantedBy,
            grant.Reason,
            grant.IsActive,
            grant.CreatedAtUtc,
            grant.ExpiresAtUtc,
            false));
    }

    public async Task<ServiceResult<SecurityPostureDto>> GetSecurityPostureAsync(
        UserContext user,
        CancellationToken ct)
    {
        var accessibleWorkspaces = user.AccessibleWorkspaceIds;
        var auditCount = user.CanQueryAudit
            ? await db.AuditEvents.AsNoTracking()
                .CountAsync(a => a.WorkspaceId == null || accessibleWorkspaces.Contains(a.WorkspaceId.Value), ct)
            : 0;

        var activeGrantsCount = await db.ObjectReuseGrants.AsNoTracking()
            .Include(g => g.Object)
            .CountAsync(g => g.IsActive && (accessibleWorkspaces.Contains(g.Object.WorkspaceId)
                || accessibleWorkspaces.Contains(g.TargetWorkspaceId)), ct);

        var triggerActive = await IsAuditImmutabilityTriggerActiveAsync(ct);

        var authMode = settings.OidcConfigured && !settings.EnableSyntheticDevAuth
            ? "OIDC"
            : settings.OidcConfigured
                ? "OIDC + Development Synthetic Stub"
                : "Development Synthetic Stub";

        return ServiceResult<SecurityPostureDto>.Ok(new SecurityPostureDto(
            Environment: settings.EnvironmentName,
            AuthMode: authMode,
            OidcConfigured: settings.OidcConfigured,
            OidcHttpsEnforced: settings.OidcRequireHttpsMetadata,
            DevAuthEnabled: settings.EnableSyntheticDevAuth,
            RequireStepUpForReveal: settings.RequireStepUpForReveal,
            RevealSessionTtlMinutes: Math.Clamp(settings.RevealSessionTtlMinutes, 1, 60),
            AllowSensitiveExport: settings.AllowSensitiveExport,
            AuditImmutabilityTriggerActive: triggerActive,
            SecurityHeadersActive: true,
            JiraIntegrationEnabled: settings.JiraEnabled,
            LiveStatusEnabled: settings.LiveStatusEnabled,
            AuthorizedAuditEventCount: auditCount,
            ActiveReuseGrantCount: activeGrantsCount,
            OpenPilotDecisions:
            [
                "OQ-04: Corporate OIDC IdP client registration & group-to-role claims",
                "OQ-05: Bank classification labels & step-up MFA reveal policy",
                "OQ-06: Production container hosting, sizing, RPO/RTO & backup cadence",
                "OQ-10: Protected internal S3 attachment store & malware scanning hook",
                "OQ-14: Audit retention, offboarding & historical redaction policy",
                "OQ-20: Approved package allowlist & remote development data boundary",
            ]));
    }

    private async Task<List<ExportedDiagramDto>> ReadAuthorizedPublishedDiagramsAsync(
        HashSet<Guid> accessibleWorkspaceIds,
        CancellationToken ct)
    {
        var list = new List<ExportedDiagramDto>();
        if (accessibleWorkspaceIds.Count == 0)
        {
            return list;
        }

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT d.id, r.id, r.version, d.title, d.workspace_id, w."Key", r.published_at
                FROM builder_diagrams d
                INNER JOIN builder_releases r ON r.id = d.active_release
                INNER JOIN workspaces w ON w."Id" = d.workspace_id
                WHERE d.workspace_id = ANY(@ws)
                ORDER BY w."Key", d.title
                """;
            cmd.Parameters.AddWithValue("ws", accessibleWorkspaceIds.ToArray());

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(new ExportedDiagramDto(
                    reader.GetGuid(0),
                    reader.GetGuid(1),
                    reader.GetInt32(2),
                    reader.GetString(3),
                    reader.GetGuid(4),
                    reader.GetString(5),
                    reader.GetDateTime(6)));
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

    private async Task<bool> IsAuditImmutabilityTriggerActiveAsync(CancellationToken ct)
    {
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT EXISTS (
                    SELECT 1 FROM pg_trigger
                    WHERE tgname = 'trg_audit_events_immutable' AND NOT tgisinternal
                )
                """;
            var res = await cmd.ExecuteScalarAsync(ct);
            return res is bool b && b;
        }
        finally
        {
            if (shouldClose)
            {
                await conn.CloseAsync();
            }
        }
    }

    private sealed record RevealSessionRow(Guid Id, DateTime GrantedAtUtc, DateTime ExpiresAtUtc, bool StepUpVerified);

    private async Task<RevealSessionRow?> GetLatestActiveRevealSessionAsync(
        string actorId,
        DateTime utcNow,
        CancellationToken ct)
    {
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT id, granted_at_utc, expires_at_utc, step_up_verified
                FROM sensitive_reveal_sessions
                WHERE actor_id = @actor AND revoked_at_utc IS NULL AND expires_at_utc > @now
                ORDER BY expires_at_utc DESC
                LIMIT 1
                """;
            cmd.Parameters.AddWithValue("actor", actorId);
            cmd.Parameters.AddWithValue("now", utcNow);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
            {
                return null;
            }

            return new RevealSessionRow(
                reader.GetGuid(0),
                reader.GetDateTime(1),
                reader.GetDateTime(2),
                reader.GetBoolean(3));
        }
        finally
        {
            if (shouldClose)
            {
                await conn.CloseAsync();
            }
        }
    }

    private SensitiveRevealStatusDto BuildRevealStatus(
        UserContext user,
        RevealSessionRow? active,
        DateTime utcNow)
    {
        var remaining = active is null
            ? 0
            : Math.Max(0, (int)(active.ExpiresAtUtc - utcNow).TotalSeconds);

        return new SensitiveRevealStatusDto(
            IsActive: active is not null && remaining > 0,
            SessionId: active?.Id,
            GrantedAtUtc: active?.GrantedAtUtc,
            ExpiresAtUtc: active?.ExpiresAtUtc,
            RemainingSeconds: remaining,
            StepUpVerified: active?.StepUpVerified ?? false,
            CanRevealSensitive: policy.CanRequestRevealGlobally(user),
            RequireStepUpForReveal: settings.RequireStepUpForReveal,
            HasStepUpMfa: user.HasStepUpMfa,
            AllowSensitiveExport: settings.AllowSensitiveExport,
            CanExportSensitive: settings.AllowSensitiveExport && user.CanExportSensitive);
    }

    private async Task AppendAuditAsync(
        UserContext user,
        string action,
        string targetType,
        Guid? targetId,
        Guid? workspaceId,
        string outcome,
        string detailsRedacted,
        string correlationId,
        CancellationToken ct)
    {
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            WorkspaceId = workspaceId,
            Outcome = outcome,
            DetailsRedacted = detailsRedacted,
            CorrelationId = correlationId,
            AuthScheme = user.AuthScheme,
            OccurredAtUtc = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(ct);
    }
}
