using System.Data;
using System.Text.Json;
using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InfrastructureExplorer.Infrastructure;

public sealed record DependencyRuleProviderRefDto(
    Guid ObjectId,
    string ObjectKey,
    string Title,
    string Category);

public sealed record DependencyRuleDto(
    Guid Id,
    Guid WorkspaceId,
    string WorkspaceKey,
    Guid DependentObjectId,
    string DependentObjectKey,
    string DependentObjectTitle,
    string GroupName,
    bool IsOptional,
    string QuorumMode,
    int QuorumK,
    IReadOnlyList<DependencyRuleProviderRefDto> Providers,
    bool HasRestrictedProviders,
    string Description,
    string OwnerTeam,
    int Version,
    string CreatedBy,
    DateTime UpdatedAtUtc,
    bool CanEdit);

public sealed record CreateDependencyRuleRequest(
    Guid DependentObjectId,
    string GroupName,
    bool IsOptional,
    string QuorumMode,
    int QuorumK,
    IReadOnlyList<Guid> ProviderObjectIds,
    string? Description,
    string? OwnerTeam);

public sealed record EvaluateSimulationRequest(
    IReadOnlyList<Guid>? FailedObjectIds = null,
    IReadOnlyList<Guid>? UnknownObjectIds = null,
    Guid? DiagramId = null,
    Guid? ReleaseId = null,
    Guid? WorkspaceId = null);

public sealed record SimulatedObjectResultDto(
    Guid ObjectId,
    string ObjectKey,
    string Title,
    string Category,
    string WorkspaceKey,
    string State,
    bool IsAssumedBaseline,
    IReadOnlyList<string> Reasons,
    IReadOnlyList<RuleEvaluationEvidence> Evidence);

public sealed record SimulationSummaryDto(
    int AssumedAvailableCount,
    int DirectlyFailedCount,
    int UnavailableCount,
    int RedundancyDegradedCount,
    int OptionalDegradedCount,
    int UnknownCount);

public sealed record SimulationEvaluationResponseDto(
    string Mode,
    bool IsolatedFromRealSystems,
    bool MutatesCanonicalState,
    string AssumptionsNotice,
    DateTime EvaluatedAtUtc,
    Guid? DiagramId,
    Guid? ReleaseId,
    SimulationSummaryDto Summary,
    IReadOnlyList<SimulatedObjectResultDto> Results);

public sealed record SimulationScenarioDto(
    Guid Id,
    Guid WorkspaceId,
    string WorkspaceKey,
    string Name,
    string Description,
    Guid? DiagramId,
    string? DiagramTitle,
    Guid? PinnedReleaseId,
    int? PinnedReleaseVersion,
    IReadOnlyList<Guid> FailedObjectIds,
    IReadOnlyList<Guid> UnknownObjectIds,
    string AssumptionsNotes,
    string CreatedBy,
    DateTime UpdatedAtUtc,
    bool CanDelete);

public sealed record CreateSimulationScenarioRequest(
    Guid WorkspaceId,
    string Name,
    string? Description,
    Guid? DiagramId,
    Guid? PinnedReleaseId,
    IReadOnlyList<Guid>? FailedObjectIds,
    IReadOnlyList<Guid>? UnknownObjectIds,
    string? AssumptionsNotes);

public sealed record PresentationSlideDto(
    Guid Id,
    int SlideOrder,
    string Title,
    string SpeakerNotes,
    Guid DiagramId,
    string DiagramTitle,
    Guid PinnedReleaseId,
    int PinnedReleaseVersion,
    DateTime PinnedPublishedAtUtc,
    Guid? ScenarioId,
    string? ScenarioName,
    Guid? HighlightObjectId);

public sealed record PresentationDeckDto(
    Guid Id,
    Guid WorkspaceId,
    string WorkspaceKey,
    string Title,
    string Description,
    bool IsPublished,
    string CreatedBy,
    DateTime UpdatedAtUtc,
    bool CanEdit,
    IReadOnlyList<PresentationSlideDto> Slides);

public sealed record CreatePresentationRequest(
    Guid WorkspaceId,
    string Title,
    string? Description,
    bool IsPublished = true);

public sealed record AddPresentationSlideRequest(
    string Title,
    string? SpeakerNotes,
    Guid DiagramId,
    Guid PinnedReleaseId,
    Guid? ScenarioId = null,
    Guid? HighlightObjectId = null);

public sealed record PresentationSlidePlaybackDto(
    PresentationSlideDto Slide,
    bool SensitiveModeForcedOff,
    DiagramVersion? PinnedReleaseGraph,
    SimulationEvaluationResponseDto? SimulationOverlay);

public sealed record PresentationPlaybackDto(
    Guid PresentationId,
    string Title,
    string Description,
    string WorkspaceKey,
    bool SensitiveModeForcedOff,
    IReadOnlyList<PresentationSlidePlaybackDto> Slides);

public sealed class SimulationPresentationService(
    ExplorerDbContext db,
    AuthorizationPolicyService policy,
    BuilderService builderService)
{
    public static readonly Guid RuleJiraProxyNodesId = Guid.Parse("99000000-0000-0000-0000-000000000001");
    public static readonly Guid RuleJiraProxyStorageId = Guid.Parse("99000000-0000-0000-0000-000000000002");
    public static readonly Guid RuleJiraProxyTelemetryId = Guid.Parse("99000000-0000-0000-0000-000000000003");
    public static readonly Guid RuleJiraNode01RuntimeId = Guid.Parse("99000000-0000-0000-0000-000000000004");
    public static readonly Guid RuleJiraNode01DataId = Guid.Parse("99000000-0000-0000-0000-000000000005");
    public static readonly Guid RuleJiraNode02DataId = Guid.Parse("99000000-0000-0000-0000-000000000006");
    public static readonly Guid RuleDigitalBankingAuthId = Guid.Parse("99000000-0000-0000-0000-000000000007");
    public static readonly Guid RuleAiAgentAuthId = Guid.Parse("99000000-0000-0000-0000-000000000008");

    public static readonly Guid ScenarioJiraNode01Id = Guid.Parse("99100000-0000-0000-0000-000000000001");
    public static readonly Guid ScenarioSharedAuthOutageId = Guid.Parse("99100000-0000-0000-0000-000000000002");

    public static readonly Guid PresentationExecDeckId = Guid.Parse("99200000-0000-0000-0000-000000000001");
    public static readonly Guid SlideJiraBaselineId = Guid.Parse("99210000-0000-0000-0000-000000000001");
    public static readonly Guid SlideJiraFailoverId = Guid.Parse("99210000-0000-0000-0000-000000000002");
    public static readonly Guid SlideAiAgentPinnedId = Guid.Parse("99210000-0000-0000-0000-000000000003");

    private static readonly Guid ObjGwEngProxyId = Guid.Parse("22222222-2222-2222-2222-222222222227");
    private static readonly Guid ObjJiraNode01Id = Guid.Parse("22222222-2222-2222-2222-222222222228");
    private static readonly Guid ObjJiraNode02Id = Guid.Parse("22222222-2222-2222-2222-222222222229");
    private static readonly Guid ObjDbJiraSharedId = Guid.Parse("22222222-2222-2222-2222-22222222222a");
    private static readonly Guid ObjSvcTelemetryHubId = Guid.Parse("22222222-2222-2222-2222-222222222230");
    private static readonly Guid ObjStoJiraNfsId = Guid.Parse("22222222-2222-2222-2222-222222222231");
    private static readonly Guid ObjSvcJiraTomcatId = Guid.Parse("22222222-2222-2222-2222-222222222232");
    private static readonly Guid ObjAppJiraCoreId = Guid.Parse("22222222-2222-2222-2222-222222222233");

    private static readonly Guid DiaChannelsId = Guid.Parse("55555555-5555-5555-5555-555555555501");
    private static readonly Guid RelChannelsV2Id = Guid.Parse("66666666-6666-6666-6666-666666666701");
    private static readonly Guid DiaAiAgentId = Guid.Parse("55555555-5555-5555-5555-555555555502");
    private static readonly Guid RelAiAgentV2Id = Guid.Parse("66666666-6666-6666-6666-666666666702");
    private static readonly Guid DiaJiraDcId = Guid.Parse("55555555-5555-5555-5555-555555555507");
    private static readonly Guid RelJiraV2Id = Guid.Parse("66666666-6666-6666-6666-666666666707");

    public static async Task SeedBaselineM9Async(ExplorerDbContext db, CancellationToken ct = default)
    {
        var existingObjIds = await db.CatalogObjects.AsNoTracking().Select(o => o.Id).ToHashSetAsync(ct);
        if (!existingObjIds.Contains(ObjGwEngProxyId) || !existingObjIds.Contains(ObjJiraNode01Id)
            || !existingObjIds.Contains(ObjJiraNode02Id) || !existingObjIds.Contains(ObjDbJiraSharedId)
            || !existingObjIds.Contains(ObjStoJiraNfsId) || !existingObjIds.Contains(ObjSvcTelemetryHubId))
        {
            return;
        }

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            var baselineRules = new[]
            {
                (RuleJiraProxyNodesId, SyntheticSeedData.WsCoreId, ObjGwEngProxyId, "Jira Application Cluster Redundancy (1-of-2)", false, "ANY", 1, new[] { ObjJiraNode01Id, ObjJiraNode02Id }, "At least one active Jira Data Center application node must serve Nginx traffic (§8.3 synthetic example).", "Engineering Tools Team"),
                (RuleJiraProxyStorageId, SyntheticSeedData.WsCoreId, ObjGwEngProxyId, "Jira Shared PostgreSQL & NFS Persistence", false, "ALL", 2, new[] { ObjDbJiraSharedId, ObjStoJiraNfsId }, "Both Shared PostgreSQL and Shared NFS Home are required for Jira Data Center availability.", "Engineering Tools Team"),
                (RuleJiraProxyTelemetryId, SyntheticSeedData.WsCoreId, ObjGwEngProxyId, "Optional Telemetry Export", true, "ALL", 1, new[] { ObjSvcTelemetryHubId }, "Optional synthetic telemetry collection; failure degrades observability without taking Jira offline.", "Platform Observability"),
                (RuleJiraNode01RuntimeId, SyntheticSeedData.WsCoreId, ObjJiraNode01Id, "Node 01 Runtime & Core Application", false, "ALL", 2, new[] { ObjSvcJiraTomcatId, ObjAppJiraCoreId }, "Jira Node 01 requires both Apache Tomcat Runtime and Jira Application Core.", "Engineering Tools Team"),
                (RuleJiraNode01DataId, SyntheticSeedData.WsCoreId, ObjJiraNode01Id, "Node 01 Shared Data & Storage", false, "ALL", 2, new[] { ObjDbJiraSharedId, ObjStoJiraNfsId }, "Jira Node 01 requires Shared PostgreSQL and Shared NFS Home.", "Engineering Tools Team"),
                (RuleJiraNode02DataId, SyntheticSeedData.WsCoreId, ObjJiraNode02Id, "Node 02 Shared Data & Storage", false, "ALL", 2, new[] { ObjDbJiraSharedId, ObjStoJiraNfsId }, "Jira Node 02 requires Shared PostgreSQL and Shared NFS Home.", "Engineering Tools Team"),
                (RuleDigitalBankingAuthId, SyntheticSeedData.WsCoreId, SyntheticSeedData.ObjAppDigitalBankingId, "Digital Banking OIDC Authentication", false, "ALL", 1, new[] { SyntheticSeedData.ObjSvcAuthTokenId }, "Bambucha Digital Banking requires canonical Identity Token Service for login sessions.", "Digital Channels Team"),
                (RuleAiAgentAuthId, SyntheticSeedData.WsCoreId, SyntheticSeedData.ObjAppAiAgentId, "Enterprise AI Agent OIDC Authentication", false, "ALL", 1, new[] { SyntheticSeedData.ObjSvcAuthTokenId }, "Enterprise AI Agent Gateway requires canonical Identity Token Service for authorized sessions.", "AI Platform Team"),
            };

            foreach (var r in baselineRules)
            {
                if (!existingObjIds.Contains(r.Item3) || r.Item8.Any(pid => !existingObjIds.Contains(pid)))
                {
                    continue;
                }

                await using var cmd = conn.CreateCommand();
                cmd.CommandText = """
                    INSERT INTO dependency_rules
                        (id, workspace_id, dependent_object_id, group_name, is_optional, quorum_mode, quorum_k, provider_object_ids, description, owner_team, created_by)
                    VALUES
                        (@id, @ws, @dep, @name, @opt, @mode, @k, @providers, @desc, @owner, 'system-seed')
                    ON CONFLICT (id) DO NOTHING
                    """;
                cmd.Parameters.AddWithValue("id", r.Item1);
                cmd.Parameters.AddWithValue("ws", r.Item2);
                cmd.Parameters.AddWithValue("dep", r.Item3);
                cmd.Parameters.AddWithValue("name", r.Item4);
                cmd.Parameters.AddWithValue("opt", r.Item5);
                cmd.Parameters.AddWithValue("mode", r.Item6);
                cmd.Parameters.AddWithValue("k", r.Item7);
                cmd.Parameters.AddWithValue("providers", r.Item8);
                cmd.Parameters.AddWithValue("desc", r.Item9);
                cmd.Parameters.AddWithValue("owner", r.Item10);
                await cmd.ExecuteNonQueryAsync(ct);
            }

            // Verify pinned v2 releases exist before seeding scenarios & presentations
            var relExists = await ReleaseExistsAsync(conn, RelJiraV2Id, ct)
                && await ReleaseExistsAsync(conn, RelChannelsV2Id, ct)
                && await ReleaseExistsAsync(conn, RelAiAgentV2Id, ct);

            if (!relExists)
            {
                return;
            }

            await UpsertSeedScenarioAsync(
                conn,
                ScenarioJiraNode01Id,
                SyntheticSeedData.WsCoreId,
                "Jira Node 01 Failover — Redundancy Degraded",
                "Demonstrates two-node quorum resilience: failing Jira Node 01 alone keeps Nginx Proxy available with Redundancy Degraded (§8.3).",
                DiaJiraDcId,
                RelJiraV2Id,
                [ObjJiraNode01Id],
                [],
                "Assumed baseline: Jira Node 02, PostgreSQL, and Shared NFS remain available. Synthetic model only.",
                ct);

            await UpsertSeedScenarioAsync(
                conn,
                ScenarioSharedAuthOutageId,
                SyntheticSeedData.WsCoreId,
                "Shared Identity Token Service Outage — Cross-Domain Impact",
                "Demonstrates cross-view canonical identity propagation (AC-018): failing SVC-AUTH-TOKEN impacts both Digital Banking and Enterprise AI Agent.",
                DiaChannelsId,
                RelChannelsV2Id,
                [SyntheticSeedData.ObjSvcAuthTokenId],
                [],
                "Assumed baseline: canonical SVC-AUTH-TOKEN unavailable across all authorized domains.",
                ct);

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = """
                    INSERT INTO presentations (id, workspace_id, title, description, is_published, created_by)
                    VALUES (@id, @ws, @title, @desc, true, 'system-seed')
                    ON CONFLICT (id) DO NOTHING
                    """;
                cmd.Parameters.AddWithValue("id", PresentationExecDeckId);
                cmd.Parameters.AddWithValue("ws", SyntheticSeedData.WsCoreId);
                cmd.Parameters.AddWithValue("title", "Executive Architecture Walkthrough (Pinned v2)");
                cmd.Parameters.AddWithValue("desc", "Management deck pinned to immutable v2 releases with isolated failover simulation and sensitive mode forced OFF (AC-034).");
                await cmd.ExecuteNonQueryAsync(ct);
            }

            await UpsertSeedSlideAsync(
                conn, SlideJiraBaselineId, PresentationExecDeckId, 1,
                "Jira Data Center — Architecture Baseline (v2)",
                "Walkthrough of published Jira Data Center architecture in default Architecture Mode (logical flows, zero live telemetry assumptions).",
                DiaJiraDcId, RelJiraV2Id, null, ObjGwEngProxyId, null, ct);

            var seededRules = await ReadActiveRulesOnConnectionAsync(conn, ct);
            var seededRulesJson = JsonSerializer.Serialize(seededRules);
            await UpsertSeedSlideAsync(
                conn, SlideJiraFailoverId, PresentationExecDeckId, 2,
                "Jira Node 01 Failover — Quorum Resilience",
                "Isolated hypothetical simulation showing Jira Node 01 failed while Node 02 satisfies the 1-of-2 quorum (Redundancy Degraded).",
                DiaJiraDcId, RelJiraV2Id, ScenarioJiraNode01Id, ObjJiraNode01Id, seededRulesJson, ct);

            await UpsertSeedSlideAsync(
                conn, SlideAiAgentPinnedId, PresentationExecDeckId, 3,
                "Enterprise AI Agent — Pinned Release (v2)",
                "Synthetic Enterprise AI Agent reference topology pinned to immutable release v2.",
                DiaAiAgentId, RelAiAgentV2Id, null, SyntheticSeedData.ObjAppAiAgentId, null, ct);
        }
        finally
        {
            if (shouldClose)
            {
                await conn.CloseAsync();
            }
        }
    }

    public async Task<ServiceResult<IReadOnlyList<DependencyRuleDto>>> ListDependencyRulesAsync(
        UserContext user,
        Guid? objectId,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var authorizedObjects = await LoadAuthorizedObjectsAsync(user, now, ct);
        var rawRules = await ReadActiveRulesAsync(ct);
        var workspaces = await db.Workspaces.AsNoTracking().ToDictionaryAsync(w => w.Id, w => w.Key, ct);

        var result = new List<DependencyRuleDto>();
        foreach (var r in rawRules)
        {
            if (!user.HasWorkspaceAccess(r.WorkspaceId))
            {
                continue;
            }
            if (!authorizedObjects.TryGetValue(r.DependentObjectId, out var depObj))
            {
                continue;
            }
            if (objectId is Guid filterObj && r.DependentObjectId != filterObj && !r.ProviderObjectIds.Contains(filterObj))
            {
                continue;
            }

            var visibleProviders = new List<DependencyRuleProviderRefDto>();
            var hasHiddenProviders = false;
            foreach (var pid in r.ProviderObjectIds)
            {
                if (authorizedObjects.TryGetValue(pid, out var pObj))
                {
                    visibleProviders.Add(new DependencyRuleProviderRefDto(
                        pObj.Id, pObj.ObjectKey, pObj.Title, pObj.ObjectType.Category));
                }
                else
                {
                    // Never disclose hidden provider IDs or names (AC-024)
                    hasHiddenProviders = true;
                }
            }

            var canEdit = policy.CanEditObject(user, depObj) && user.HasWorkspaceAccess(r.WorkspaceId, WorkspaceRole.Editor);
            result.Add(new DependencyRuleDto(
                r.Id,
                r.WorkspaceId,
                workspaces.GetValueOrDefault(r.WorkspaceId, string.Empty),
                depObj.Id,
                depObj.ObjectKey,
                depObj.Title,
                r.GroupName,
                r.IsOptional,
                r.QuorumMode.ToString(),
                r.QuorumK,
                visibleProviders,
                hasHiddenProviders,
                r.Description,
                r.OwnerTeam,
                r.Version,
                r.CreatedBy,
                r.UpdatedAtUtc,
                canEdit));
        }

        return ServiceResult<IReadOnlyList<DependencyRuleDto>>.Ok(result);
    }

    public async Task<ServiceResult<DependencyRuleDto>> CreateDependencyRuleAsync(
        UserContext user,
        CreateDependencyRuleRequest request,
        string correlationId,
        CancellationToken ct)
    {
        var groupName = request.GroupName?.Trim() ?? string.Empty;
        var description = request.Description?.Trim() ?? string.Empty;
        var ownerTeam = request.OwnerTeam?.Trim() ?? string.Empty;

        if (groupName.Length is 0 or > 160 || description.Length > 1000 || ownerTeam.Length > 160)
        {
            return ServiceResult<DependencyRuleDto>.Fail(422, "RULE_VALIDATION_ERROR", "Provide a valid group name (1–160 chars).");
        }

        var unsafeInput = SecurityInputSanitizer.ValidateFirstUnsafe(
            (groupName, "groupName"), (description, "description"), (ownerTeam, "ownerTeam"));
        if (unsafeInput is not null)
        {
            return ServiceResult<DependencyRuleDto>.Fail(422, "UNSAFE_INPUT_REJECTED", unsafeInput);
        }

        if (!Enum.TryParse<QuorumMode>(request.QuorumMode?.Trim(), ignoreCase: true, out var mode))
        {
            return ServiceResult<DependencyRuleDto>.Fail(422, "INVALID_QUORUM_MODE", "QuorumMode must be ALL, ANY, or K_OF_N.");
        }

        var distinctProviders = (request.ProviderObjectIds ?? []).Where(g => g != Guid.Empty).Distinct().ToList();
        if (distinctProviders.Count == 0)
        {
            return ServiceResult<DependencyRuleDto>.Fail(422, "PROVIDERS_REQUIRED", "Select at least one distinct provider object.");
        }

        if (distinctProviders.Contains(request.DependentObjectId))
        {
            return ServiceResult<DependencyRuleDto>.Fail(422, "SELF_DEPENDENCY_FORBIDDEN", "An object cannot depend on itself.");
        }

        var quorumK = mode switch
        {
            QuorumMode.ALL => distinctProviders.Count,
            QuorumMode.ANY => 1,
            QuorumMode.K_OF_N => request.QuorumK,
            _ => distinctProviders.Count,
        };
        if (quorumK < 1 || quorumK > distinctProviders.Count)
        {
            return ServiceResult<DependencyRuleDto>.Fail(422, "INVALID_QUORUM_K", "Quorum K must be between 1 and the number of distinct providers.");
        }

        var now = DateTime.UtcNow;
        var authorizedObjects = await LoadAuthorizedObjectsAsync(user, now, ct);
        if (!authorizedObjects.TryGetValue(request.DependentObjectId, out var depObj))
        {
            return ServiceResult<DependencyRuleDto>.Fail(404, "DEPENDENT_NOT_FOUND", "Dependent object is unavailable.");
        }

        if (!policy.CanEditObject(user, depObj))
        {
            return ServiceResult<DependencyRuleDto>.Fail(403, "RULE_EDIT_DENIED", "Editor access to the dependent object's workspace is required.");
        }

        var providerDtos = new List<DependencyRuleProviderRefDto>();
        foreach (var pid in distinctProviders)
        {
            if (!authorizedObjects.TryGetValue(pid, out var pObj))
            {
                return ServiceResult<DependencyRuleDto>.Fail(422, "PROVIDER_UNAVAILABLE", "All provider objects must exist and be authorized.");
            }
            providerDtos.Add(new DependencyRuleProviderRefDto(pObj.Id, pObj.ObjectKey, pObj.Title, pObj.ObjectType.Category));
        }

        // AC-019: Serialize hard-dependency cycle validation under a PostgreSQL transaction-scoped advisory lock
        // so concurrent rule creations cannot race past cycle detection.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        await using (var lockCmd = conn.CreateCommand())
        {
            lockCmd.CommandText = "SELECT pg_advisory_xact_lock(9090019)";
            await lockCmd.ExecuteNonQueryAsync(ct);
        }

        var existingRules = await ReadActiveRulesOnConnectionAsync(conn, ct);
        var candidateId = Guid.NewGuid();
        var allHardCandidateInputs = existingRules
            .Select(r => new DependencyRuleInput(r.Id, r.DependentObjectId, r.GroupName, r.IsOptional, r.QuorumMode, r.QuorumK, r.ProviderObjectIds))
            .Append(new DependencyRuleInput(candidateId, depObj.Id, groupName, request.IsOptional, mode, quorumK, distinctProviders))
            .ToList();

        if (!request.IsOptional && DeterministicSimulationEngine.HasHardDependencyCycle(allHardCandidateInputs))
        {
            await tx.RollbackAsync(ct);
            return ServiceResult<DependencyRuleDto>.Fail(
                422,
                "DEPENDENCY_RULE_CYCLE",
                "Cyclic hard dependency rules are rejected (AC-019). Ordinary communication relationships may contain cycles, but hard dependency rules must remain acyclic.");
        }

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                INSERT INTO dependency_rules
                    (id, workspace_id, dependent_object_id, group_name, is_optional, quorum_mode, quorum_k, provider_object_ids, description, owner_team, created_by, created_at_utc, updated_at_utc)
                VALUES
                    (@id, @ws, @dep, @name, @opt, @mode, @k, @providers, @desc, @owner, @actor, @now, @now)
                """;
            cmd.Parameters.AddWithValue("id", candidateId);
            cmd.Parameters.AddWithValue("ws", depObj.WorkspaceId);
            cmd.Parameters.AddWithValue("dep", depObj.Id);
            cmd.Parameters.AddWithValue("name", groupName);
            cmd.Parameters.AddWithValue("opt", request.IsOptional);
            cmd.Parameters.AddWithValue("mode", mode.ToString());
            cmd.Parameters.AddWithValue("k", quorumK);
            cmd.Parameters.AddWithValue("providers", distinctProviders.ToArray());
            cmd.Parameters.AddWithValue("desc", description);
            cmd.Parameters.AddWithValue("owner", string.IsNullOrWhiteSpace(ownerTeam) ? depObj.OwnerTeam : ownerTeam);
            cmd.Parameters.AddWithValue("actor", user.UserId);
            cmd.Parameters.AddWithValue("now", now);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "CREATE_DEPENDENCY_RULE",
            TargetType = "DependencyRule",
            TargetId = candidateId,
            WorkspaceId = depObj.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Created {(request.IsOptional ? "optional" : "hard")} {mode}({quorumK}/{distinctProviders.Count}) rule '{groupName}' on {depObj.ObjectKey}.",
            CorrelationId = correlationId,
            AuthScheme = user.AuthScheme,
            OccurredAtUtc = now,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return ServiceResult<DependencyRuleDto>.Created(new DependencyRuleDto(
            candidateId,
            depObj.WorkspaceId,
            depObj.Workspace.Key,
            depObj.Id,
            depObj.ObjectKey,
            depObj.Title,
            groupName,
            request.IsOptional,
            mode.ToString(),
            quorumK,
            providerDtos,
            false,
            description,
            string.IsNullOrWhiteSpace(ownerTeam) ? depObj.OwnerTeam : ownerTeam,
            1,
            user.UserId,
            now,
            true));
    }

    public async Task<ServiceResult<bool>> DeleteDependencyRuleAsync(
        UserContext user,
        Guid ruleId,
        string correlationId,
        CancellationToken ct)
    {
        var rules = await ReadActiveRulesAsync(ct);
        var existing = rules.FirstOrDefault(r => r.Id == ruleId);
        if (existing is null)
        {
            return ServiceResult<bool>.Fail(404, "RULE_NOT_FOUND", "Dependency rule not found.");
        }

        var now = DateTime.UtcNow;
        var authorizedObjects = await LoadAuthorizedObjectsAsync(user, now, ct);
        if (!authorizedObjects.TryGetValue(existing.DependentObjectId, out var depObj)
            || !policy.CanEditObject(user, depObj))
        {
            return ServiceResult<bool>.Fail(403, "RULE_DELETE_DENIED", "Editor access to the dependent object's workspace is required.");
        }

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM dependency_rules WHERE id = {ruleId}", ct);

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "DELETE_DEPENDENCY_RULE",
            TargetType = "DependencyRule",
            TargetId = ruleId,
            WorkspaceId = existing.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Deleted dependency rule '{existing.GroupName}' on {depObj.ObjectKey}.",
            CorrelationId = correlationId,
            AuthScheme = user.AuthScheme,
            OccurredAtUtc = now,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ServiceResult<bool>.Ok(true);
    }

    public Task<ServiceResult<SimulationEvaluationResponseDto>> EvaluateSimulationAsync(
        UserContext user,
        EvaluateSimulationRequest? request,
        CancellationToken ct) =>
        EvaluateSimulationInternalAsync(user, request, pinnedRulesOverride: null, ct);

    private async Task<ServiceResult<SimulationEvaluationResponseDto>> EvaluateSimulationInternalAsync(
        UserContext user,
        EvaluateSimulationRequest? request,
        IReadOnlyList<RawRuleRow>? pinnedRulesOverride,
        CancellationToken ct)
    {
        var req = request ?? new EvaluateSimulationRequest();
        var now = DateTime.UtcNow;
        var authorizedObjects = await LoadAuthorizedObjectsAsync(user, now, ct);

        if (req.WorkspaceId is Guid filterWs && !user.HasWorkspaceAccess(filterWs))
        {
            return ServiceResult<SimulationEvaluationResponseDto>.Fail(403, "WORKSPACE_ACCESS_DENIED", "You do not have access to this workspace.");
        }

        HashSet<Guid>? diagramObjectScope = null;
        Guid? resolvedReleaseId = req.ReleaseId;
        if (req.DiagramId is Guid diagId)
        {
            var release = await builderService.ReadReleaseAsync(user, diagId, req.ReleaseId, ct);
            if (release is null)
            {
                return ServiceResult<SimulationEvaluationResponseDto>.Fail(404, "DIAGRAM_RELEASE_NOT_FOUND", "Published diagram release is unavailable.");
            }
            resolvedReleaseId = release.ReleaseId;
            diagramObjectScope = release.Graph.Nodes.Select(n => n.ObjectId).ToHashSet();
        }

        // Only authorized objects may be included in failure/unknown inputs (AC-024)
        var failedSet = (req.FailedObjectIds ?? []).Where(authorizedObjects.ContainsKey).ToHashSet();
        var unknownSet = (req.UnknownObjectIds ?? []).Where(id => authorizedObjects.ContainsKey(id) && !failedSet.Contains(id)).ToHashSet();

        // Load rules scoped to caller's authorized objects; unauthorized providers become hidden Unknowns (never disclosed!)
        var rawRules = pinnedRulesOverride ?? await ReadActiveRulesAsync(ct);
        var engineRules = new List<DependencyRuleInput>();
        foreach (var r in rawRules)
        {
            if (!user.HasWorkspaceAccess(r.WorkspaceId) || !authorizedObjects.ContainsKey(r.DependentObjectId))
            {
                continue;
            }

            var visibleProviders = new List<Guid>();
            var hiddenProviderCount = 0;
            foreach (var pid in r.ProviderObjectIds)
            {
                if (authorizedObjects.ContainsKey(pid))
                {
                    visibleProviders.Add(pid);
                }
                else
                {
                    hiddenProviderCount++;
                }
            }

            engineRules.Add(new DependencyRuleInput(
                r.Id,
                r.DependentObjectId,
                r.GroupName,
                r.IsOptional,
                r.QuorumMode,
                r.QuorumK,
                visibleProviders,
                HasUnauthorizedProviders: hiddenProviderCount > 0,
                HiddenProviderCount: hiddenProviderCount));
        }

        var evalScopeIds = authorizedObjects.Values
            .Where(o => req.WorkspaceId is not Guid ws || o.WorkspaceId == ws)
            .Select(o => o.Id)
            .ToHashSet();

        var keyLookup = authorizedObjects.ToDictionary(kv => kv.Key, kv => kv.Value.ObjectKey);
        var evaluated = DeterministicSimulationEngine.Evaluate(evalScopeIds, engineRules, failedSet, unknownSet, keyLookup);

        var outputIds = diagramObjectScope is not null
            ? diagramObjectScope.Where(authorizedObjects.ContainsKey).ToHashSet()
            : evalScopeIds;

        var rows = new List<SimulatedObjectResultDto>();
        int assumed = 0, direct = 0, unavail = 0, redDeg = 0, optDeg = 0, unk = 0;

        foreach (var objId in outputIds.OrderBy(id => authorizedObjects[id].ObjectKey, StringComparer.Ordinal))
        {
            var obj = authorizedObjects[objId];
            var ev = evaluated.TryGetValue(objId, out var found)
                ? found
                : new SimulationNodeEvaluation(objId, SimulatedObjectState.AssumedAvailable, ["Assumed baseline (no explicit failing dependency rules)."], []);

            switch (ev.State)
            {
                case SimulatedObjectState.AssumedAvailable: assumed++; break;
                case SimulatedObjectState.DirectlyFailed: direct++; break;
                case SimulatedObjectState.Unavailable: unavail++; break;
                case SimulatedObjectState.RedundancyDegraded: redDeg++; break;
                case SimulatedObjectState.OptionalDegraded: optDeg++; break;
                case SimulatedObjectState.Unknown: unk++; break;
            }

            rows.Add(new SimulatedObjectResultDto(
                obj.Id,
                obj.ObjectKey,
                obj.Title,
                obj.ObjectType.Category,
                obj.Workspace.Key,
                ev.State.ToString(),
                ev.State == SimulatedObjectState.AssumedAvailable,
                ev.Reasons,
                ev.Evidence));
        }

        return ServiceResult<SimulationEvaluationResponseDto>.Ok(new SimulationEvaluationResponseDto(
            Mode: "IsolatedSimulation",
            IsolatedFromRealSystems: true,
            MutatesCanonicalState: false,
            AssumptionsNotice: "Hypothetical isolated simulation over explicit DependencyRules (assumed baseline). Does not contact real systems, modify canonical data, or guarantee runtime failover.",
            EvaluatedAtUtc: now,
            DiagramId: req.DiagramId,
            ReleaseId: resolvedReleaseId,
            Summary: new SimulationSummaryDto(assumed, direct, unavail, redDeg, optDeg, unk),
            Results: rows));
    }

    public async Task<ServiceResult<IReadOnlyList<SimulationScenarioDto>>> ListScenariosAsync(
        UserContext user,
        CancellationToken ct)
    {
        var accessibleWorkspaces = user.AccessibleWorkspaceIds.ToArray();
        if (accessibleWorkspaces.Length == 0)
        {
            return ServiceResult<IReadOnlyList<SimulationScenarioDto>>.Ok([]);
        }

        var now = DateTime.UtcNow;
        var authorizedObjects = await LoadAuthorizedObjectsAsync(user, now, ct);
        var authorizedDiagramIds = (await builderService.ListAsync(user, ct)).Select(d => d.Id).ToHashSet();
        var list = new List<SimulationScenarioDto>();

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT s.id, s.workspace_id, w."Key", s.name, s.description,
                       s.diagram_id, d.title, s.pinned_release_id, r.version,
                       s.failed_object_ids, s.unknown_object_ids, s.assumptions_notes,
                       s.created_by, s.updated_at_utc
                FROM simulation_scenarios s
                INNER JOIN workspaces w ON w."Id" = s.workspace_id
                LEFT JOIN builder_diagrams d ON d.id = s.diagram_id
                LEFT JOIN builder_releases r ON r.id = s.pinned_release_id
                WHERE s.workspace_id = ANY(@ws)
                ORDER BY s.updated_at_utc DESC, s.name
                """;
            cmd.Parameters.AddWithValue("ws", accessibleWorkspaces);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var wsId = reader.GetGuid(1);
                Guid? diagId = reader.IsDBNull(5) ? null : reader.GetGuid(5);
                if (diagId is Guid dId && !authorizedDiagramIds.Contains(dId))
                {
                    // Never disclose scenarios scoped to diagrams the caller cannot access (AC-024)
                    continue;
                }

                var rawFailed = (Guid[])reader.GetValue(9);
                var rawUnknown = (Guid[])reader.GetValue(10);
                if (rawFailed.Any(id => !authorizedObjects.ContainsKey(id))
                    || rawUnknown.Any(id => !authorizedObjects.ContainsKey(id)))
                {
                    // Never expose scenario metadata (name/description/notes) that targets restricted/unauthorized objects
                    continue;
                }

                list.Add(new SimulationScenarioDto(
                    reader.GetGuid(0),
                    wsId,
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    diagId,
                    reader.IsDBNull(6) ? null : reader.GetString(6),
                    reader.IsDBNull(7) ? null : reader.GetGuid(7),
                    reader.IsDBNull(8) ? null : reader.GetInt32(8),
                    rawFailed,
                    rawUnknown,
                    reader.GetString(11),
                    reader.GetString(12),
                    reader.GetDateTime(13),
                    user.HasWorkspaceAccess(wsId, WorkspaceRole.Editor)));
            }
        }
        finally
        {
            if (shouldClose) await conn.CloseAsync();
        }

        return ServiceResult<IReadOnlyList<SimulationScenarioDto>>.Ok(list);
    }

    public async Task<ServiceResult<SimulationScenarioDto>> CreateScenarioAsync(
        UserContext user,
        CreateSimulationScenarioRequest request,
        string correlationId,
        CancellationToken ct)
    {
        if (!user.HasWorkspaceAccess(request.WorkspaceId, WorkspaceRole.Editor))
        {
            return ServiceResult<SimulationScenarioDto>.Fail(403, "SCENARIO_EDIT_DENIED", "Editor access in the target workspace is required to save scenarios.");
        }

        var name = request.Name?.Trim() ?? string.Empty;
        var desc = request.Description?.Trim() ?? string.Empty;
        var notes = request.AssumptionsNotes?.Trim() ?? string.Empty;
        if (name.Length is 0 or > 200 || desc.Length > 1000 || notes.Length > 2000)
        {
            return ServiceResult<SimulationScenarioDto>.Fail(422, "SCENARIO_VALIDATION_ERROR", "Provide a valid scenario name (1–200 chars).");
        }

        var unsafeInput = SecurityInputSanitizer.ValidateFirstUnsafe(
            (name, "name"), (desc, "description"), (notes, "assumptionsNotes"));
        if (unsafeInput is not null)
        {
            return ServiceResult<SimulationScenarioDto>.Fail(422, "UNSAFE_INPUT_REJECTED", unsafeInput);
        }

        var now = DateTime.UtcNow;
        var authorizedObjects = await LoadAuthorizedObjectsAsync(user, now, ct);
        var failedIds = (request.FailedObjectIds ?? []).Where(authorizedObjects.ContainsKey).Distinct().ToArray();
        var unknownIds = (request.UnknownObjectIds ?? []).Where(id => authorizedObjects.ContainsKey(id) && !failedIds.Contains(id)).Distinct().ToArray();

        Guid? pinnedReleaseId = request.PinnedReleaseId;
        int? pinnedVersion = null;
        string? diagramTitle = null;
        if (request.DiagramId is Guid diagId)
        {
            var rel = await builderService.ReadReleaseAsync(user, diagId, request.PinnedReleaseId, ct);
            if (rel is null || rel.ReleaseId is null)
            {
                return ServiceResult<SimulationScenarioDto>.Fail(422, "PINNED_RELEASE_INVALID", "Scenario must reference an authorized published release.");
            }
            pinnedReleaseId = rel.ReleaseId;
            pinnedVersion = rel.Version;
            var meta = (await builderService.ListAsync(user, ct)).FirstOrDefault(d => d.Id == diagId);
            diagramTitle = meta?.Title;
        }

        var ws = await db.Workspaces.AsNoTracking().FirstOrDefaultAsync(w => w.Id == request.WorkspaceId, ct);
        if (ws is null)
        {
            return ServiceResult<SimulationScenarioDto>.Fail(404, "WORKSPACE_NOT_FOUND", "Workspace not found.");
        }

        var id = Guid.NewGuid();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                INSERT INTO simulation_scenarios
                    (id, workspace_id, name, description, diagram_id, pinned_release_id, failed_object_ids, unknown_object_ids, assumptions_notes, created_by, created_at_utc, updated_at_utc)
                VALUES
                    (@id, @ws, @name, @desc, @diag, @rel, @failed, @unknown, @notes, @actor, @now, @now)
                """;
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("ws", request.WorkspaceId);
            cmd.Parameters.AddWithValue("name", name);
            cmd.Parameters.AddWithValue("desc", desc);
            cmd.Parameters.AddWithValue("diag", (object?)request.DiagramId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("rel", (object?)pinnedReleaseId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("failed", failedIds);
            cmd.Parameters.AddWithValue("unknown", unknownIds);
            cmd.Parameters.AddWithValue("notes", notes);
            cmd.Parameters.AddWithValue("actor", user.UserId);
            cmd.Parameters.AddWithValue("now", now);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "CREATE_SIMULATION_SCENARIO",
            TargetType = "SimulationScenario",
            TargetId = id,
            WorkspaceId = request.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Saved isolated failure simulation scenario '{name}' (failed={failedIds.Length}, unknown={unknownIds.Length}).",
            CorrelationId = correlationId,
            AuthScheme = user.AuthScheme,
            OccurredAtUtc = now,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return ServiceResult<SimulationScenarioDto>.Created(new SimulationScenarioDto(
            id, request.WorkspaceId, ws.Key, name, desc, request.DiagramId, diagramTitle,
            pinnedReleaseId, pinnedVersion, failedIds, unknownIds, notes, user.UserId, now, true));
    }

    public async Task<ServiceResult<bool>> DeleteScenarioAsync(
        UserContext user,
        Guid scenarioId,
        string correlationId,
        CancellationToken ct)
    {
        var all = await ListScenariosAsync(user, ct);
        var match = all.Value?.FirstOrDefault(s => s.Id == scenarioId);
        if (match is null)
        {
            return ServiceResult<bool>.Fail(404, "SCENARIO_NOT_FOUND", "Simulation scenario not found.");
        }
        if (!match.CanDelete)
        {
            return ServiceResult<bool>.Fail(403, "SCENARIO_DELETE_DENIED", "Editor access is required to delete scenarios.");
        }

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM simulation_scenarios WHERE id = {scenarioId}", ct);
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "DELETE_SIMULATION_SCENARIO",
            TargetType = "SimulationScenario",
            TargetId = scenarioId,
            WorkspaceId = match.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Deleted simulation scenario '{match.Name}'.",
            CorrelationId = correlationId,
            AuthScheme = user.AuthScheme,
            OccurredAtUtc = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ServiceResult<bool>.Ok(true);
    }

    public async Task<ServiceResult<IReadOnlyList<PresentationDeckDto>>> ListPresentationsAsync(
        UserContext user,
        CancellationToken ct)
    {
        var accessibleWorkspaces = user.AccessibleWorkspaceIds.ToArray();
        if (accessibleWorkspaces.Length == 0)
        {
            return ServiceResult<IReadOnlyList<PresentationDeckDto>>.Ok([]);
        }

        var now = DateTime.UtcNow;
        var authorizedObjects = await LoadAuthorizedObjectsAsync(user, now, ct);
        var authorizedDiagramIds = (await builderService.ListAsync(user, ct)).Select(d => d.Id).ToHashSet();
        var authorizedScenarioMap = (await ListScenariosAsync(user, ct)).Value?.ToDictionary(s => s.Id) ?? [];

        var decks = new List<(Guid Id, Guid WsId, string WsKey, string Title, string Desc, bool IsPub, string CreatedBy, DateTime Updated)>();
        var slidesByDeck = new Dictionary<Guid, List<PresentationSlideDto>>();

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = """
                    SELECT p.id, p.workspace_id, w."Key", p.title, p.description, p.is_published, p.created_by, p.updated_at_utc
                    FROM presentations p
                    INNER JOIN workspaces w ON w."Id" = p.workspace_id
                    WHERE p.workspace_id = ANY(@ws)
                    ORDER BY p.updated_at_utc DESC, p.title
                    """;
                cmd.Parameters.AddWithValue("ws", accessibleWorkspaces);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    var wsId = reader.GetGuid(1);
                    var isPub = reader.GetBoolean(5);
                    if (!isPub && !user.HasWorkspaceAccess(wsId, WorkspaceRole.Editor))
                    {
                        // Never expose unpublished draft presentation metadata to non-editors (AC-024)
                        continue;
                    }
                    decks.Add((
                        reader.GetGuid(0), wsId, reader.GetString(2),
                        reader.GetString(3), reader.GetString(4), isPub,
                        reader.GetString(6), reader.GetDateTime(7)));
                }
            }

            if (decks.Count > 0)
            {
                var deckIds = decks.Select(d => d.Id).ToArray();
                await using var slideCmd = conn.CreateCommand();
                slideCmd.CommandText = """
                    SELECT s.id, s.presentation_id, s.slide_order, s.title, s.speaker_notes,
                           s.diagram_id, d.title, d.workspace_id,
                           s.pinned_release_id, r.version, r.published_at,
                           s.scenario_id, s.highlight_object_id
                    FROM presentation_slides s
                    INNER JOIN builder_diagrams d ON d.id = s.diagram_id
                    INNER JOIN builder_releases r ON r.id = s.pinned_release_id
                    WHERE s.presentation_id = ANY(@decks)
                    ORDER BY s.presentation_id, s.slide_order
                    """;
                slideCmd.Parameters.AddWithValue("decks", deckIds);
                await using var reader = await slideCmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    var diagId = reader.GetGuid(5);
                    var diagWsId = reader.GetGuid(7);
                    if (!user.HasWorkspaceAccess(diagWsId) || !authorizedDiagramIds.Contains(diagId))
                    {
                        continue;
                    }

                    Guid? rawScenarioId = reader.IsDBNull(11) ? null : reader.GetGuid(11);
                    Guid? safeScenarioId = null;
                    string? safeScenarioName = null;
                    if (rawScenarioId is Guid scId && authorizedScenarioMap.TryGetValue(scId, out var sc))
                    {
                        safeScenarioId = sc.Id;
                        safeScenarioName = sc.Name;
                    }

                    Guid? rawHighlightId = reader.IsDBNull(12) ? null : reader.GetGuid(12);
                    Guid? safeHighlightId = rawHighlightId is Guid hlId && authorizedObjects.ContainsKey(hlId)
                        ? hlId
                        : null;

                    var deckId = reader.GetGuid(1);
                    if (!slidesByDeck.TryGetValue(deckId, out var list))
                    {
                        list = [];
                        slidesByDeck[deckId] = list;
                    }
                    list.Add(new PresentationSlideDto(
                        reader.GetGuid(0),
                        reader.GetInt32(2),
                        reader.GetString(3),
                        reader.GetString(4),
                        diagId,
                        reader.GetString(6),
                        reader.GetGuid(8),
                        reader.GetInt32(9),
                        reader.GetDateTime(10),
                        safeScenarioId,
                        safeScenarioName,
                        safeHighlightId));
                }
            }
        }
        finally
        {
            if (shouldClose) await conn.CloseAsync();
        }

        var result = decks.Select(d => new PresentationDeckDto(
            d.Id,
            d.WsId,
            d.WsKey,
            d.Title,
            d.Desc,
            d.IsPub,
            d.CreatedBy,
            d.Updated,
            user.HasWorkspaceAccess(d.WsId, WorkspaceRole.Editor),
            slidesByDeck.GetValueOrDefault(d.Id, []))).ToList();

        return ServiceResult<IReadOnlyList<PresentationDeckDto>>.Ok(result);
    }

    public async Task<ServiceResult<PresentationDeckDto>> CreatePresentationAsync(
        UserContext user,
        CreatePresentationRequest request,
        string correlationId,
        CancellationToken ct)
    {
        if (!user.HasWorkspaceAccess(request.WorkspaceId, WorkspaceRole.Editor))
        {
            return ServiceResult<PresentationDeckDto>.Fail(403, "PRESENTATION_EDIT_DENIED", "Editor access in the target workspace is required.");
        }

        var title = request.Title?.Trim() ?? string.Empty;
        var desc = request.Description?.Trim() ?? string.Empty;
        if (title.Length is 0 or > 200 || desc.Length > 1000)
        {
            return ServiceResult<PresentationDeckDto>.Fail(422, "PRESENTATION_VALIDATION_ERROR", "Provide a valid presentation title (1–200 chars).");
        }

        var unsafeInput = SecurityInputSanitizer.ValidateFirstUnsafe((title, "title"), (desc, "description"));
        if (unsafeInput is not null)
        {
            return ServiceResult<PresentationDeckDto>.Fail(422, "UNSAFE_INPUT_REJECTED", unsafeInput);
        }

        var ws = await db.Workspaces.AsNoTracking().FirstOrDefaultAsync(w => w.Id == request.WorkspaceId, ct);
        if (ws is null)
        {
            return ServiceResult<PresentationDeckDto>.Fail(404, "WORKSPACE_NOT_FOUND", "Workspace not found.");
        }

        var id = Guid.NewGuid();
        var now = DateTime.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO presentations (id, workspace_id, title, description, is_published, created_by, created_at_utc, updated_at_utc)
            VALUES ({id}, {request.WorkspaceId}, {title}, {desc}, {request.IsPublished}, {user.UserId}, {now}, {now})
            """, ct);

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "CREATE_PRESENTATION",
            TargetType = "Presentation",
            TargetId = id,
            WorkspaceId = request.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Created presentation deck '{title}'.",
            CorrelationId = correlationId,
            AuthScheme = user.AuthScheme,
            OccurredAtUtc = now,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return ServiceResult<PresentationDeckDto>.Created(new PresentationDeckDto(
            id, request.WorkspaceId, ws.Key, title, desc, request.IsPublished, user.UserId, now, true, []));
    }

    public async Task<ServiceResult<PresentationSlideDto>> AddPresentationSlideAsync(
        UserContext user,
        Guid presentationId,
        AddPresentationSlideRequest request,
        string correlationId,
        CancellationToken ct)
    {
        var decks = await ListPresentationsAsync(user, ct);
        var deck = decks.Value?.FirstOrDefault(d => d.Id == presentationId);
        if (deck is null)
        {
            return ServiceResult<PresentationSlideDto>.Fail(404, "PRESENTATION_NOT_FOUND", "Presentation deck not found.");
        }
        if (!deck.CanEdit)
        {
            return ServiceResult<PresentationSlideDto>.Fail(403, "PRESENTATION_EDIT_DENIED", "Editor access is required to modify presentation slides.");
        }

        var title = request.Title?.Trim() ?? string.Empty;
        var notes = request.SpeakerNotes?.Trim() ?? string.Empty;
        if (title.Length is 0 or > 200 || notes.Length > 2000)
        {
            return ServiceResult<PresentationSlideDto>.Fail(422, "SLIDE_VALIDATION_ERROR", "Provide a valid slide title (1–200 chars).");
        }
        var unsafeInput = SecurityInputSanitizer.ValidateFirstUnsafe((title, "title"), (notes, "speakerNotes"));
        if (unsafeInput is not null)
        {
            return ServiceResult<PresentationSlideDto>.Fail(422, "UNSAFE_INPUT_REJECTED", unsafeInput);
        }

        // Verify pinned release exists and is authorized (AC-034)
        var release = await builderService.ReadReleaseAsync(user, request.DiagramId, request.PinnedReleaseId, ct);
        if (release is null || release.ReleaseId is null)
        {
            return ServiceResult<PresentationSlideDto>.Fail(422, "PINNED_RELEASE_INVALID", "Slides must pin an authorized immutable published release.");
        }

        var now = DateTime.UtcNow;
        if (request.HighlightObjectId is Guid hlId)
        {
            var authorizedObjects = await LoadAuthorizedObjectsAsync(user, now, ct);
            var inRelease = release.Graph.Nodes.Any(n => n.ObjectId == hlId);
            if (!authorizedObjects.ContainsKey(hlId) || !inRelease)
            {
                return ServiceResult<PresentationSlideDto>.Fail(
                    422,
                    "INVALID_HIGHLIGHT_OBJECT",
                    "Highlight object must exist, be authorized, and belong to the pinned diagram release.");
            }
        }

        string? scenarioName = null;
        string? pinnedRulesJson = null;
        if (request.ScenarioId is Guid scId)
        {
            var scenarios = await ListScenariosAsync(user, ct);
            var sc = scenarios.Value?.FirstOrDefault(s => s.Id == scId);
            if (sc is null)
            {
                return ServiceResult<PresentationSlideDto>.Fail(422, "SCENARIO_NOT_FOUND", "Referenced simulation scenario is unavailable.");
            }
            scenarioName = sc.Name;
            // Pin active dependency rules at slide creation time so subsequent rule edits cannot mutate saved presentation results
            var activeRulesSnapshot = await ReadActiveRulesAsync(ct);
            pinnedRulesJson = JsonSerializer.Serialize(activeRulesSnapshot);
        }

        var nextOrder = deck.Slides.Count == 0 ? 1 : deck.Slides.Max(s => s.SlideOrder) + 1;
        var slideId = Guid.NewGuid();

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO presentation_slides
                (id, presentation_id, slide_order, title, speaker_notes, diagram_id, pinned_release_id, scenario_id, highlight_object_id, pinned_rules_snapshot_json, created_at_utc)
            VALUES
                ({slideId}, {presentationId}, {nextOrder}, {title}, {notes}, {request.DiagramId}, {release.ReleaseId.Value}, {request.ScenarioId}, {request.HighlightObjectId}, {pinnedRulesJson}::jsonb, {now})
            """, ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE presentations SET updated_at_utc = {now} WHERE id = {presentationId}", ct);

        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorId = user.UserId,
            Action = "ADD_PRESENTATION_SLIDE",
            TargetType = "PresentationSlide",
            TargetId = slideId,
            WorkspaceId = deck.WorkspaceId,
            Outcome = "Allowed",
            DetailsRedacted = $"Added slide #{nextOrder} '{title}' pinned to release v{release.Version}.",
            CorrelationId = correlationId,
            AuthScheme = user.AuthScheme,
            OccurredAtUtc = now,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var diagMeta = (await builderService.ListAsync(user, ct)).FirstOrDefault(d => d.Id == request.DiagramId);
        return ServiceResult<PresentationSlideDto>.Created(new PresentationSlideDto(
            slideId, nextOrder, title, notes, request.DiagramId, diagMeta?.Title ?? string.Empty,
            release.ReleaseId.Value, release.Version, now, request.ScenarioId, scenarioName, request.HighlightObjectId));
    }

    public async Task<ServiceResult<PresentationPlaybackDto>> GetPresentationPlaybackAsync(
        UserContext user,
        Guid presentationId,
        CancellationToken ct)
    {
        var decks = await ListPresentationsAsync(user, ct);
        var deck = decks.Value?.FirstOrDefault(d => d.Id == presentationId);
        if (deck is null)
        {
            return ServiceResult<PresentationPlaybackDto>.Fail(404, "PRESENTATION_NOT_FOUND", "Presentation deck not found.");
        }

        var scenarios = (await ListScenariosAsync(user, ct)).Value?.ToDictionary(s => s.Id) ?? [];
        var pinnedSnapshotsBySlide = await ReadSlidePinnedRulesAsync(deck.Id, ct);
        var playbackSlides = new List<PresentationSlidePlaybackDto>();

        foreach (var slide in deck.Slides)
        {
            // AC-034: Resolve exact pinned release under CURRENT server-side authorization; sensitive mode strictly OFF
            var pinnedGraph = await builderService.ReadReleaseAsync(user, slide.DiagramId, slide.PinnedReleaseId, ct);
            if (pinnedGraph is null)
            {
                continue;
            }

            SimulationEvaluationResponseDto? simOverlay = null;
            if (slide.ScenarioId is Guid scId && scenarios.TryGetValue(scId, out var sc))
            {
                pinnedSnapshotsBySlide.TryGetValue(slide.Id, out var pinnedRules);
                var eval = await EvaluateSimulationInternalAsync(
                    user,
                    new EvaluateSimulationRequest(
                        FailedObjectIds: sc.FailedObjectIds,
                        UnknownObjectIds: sc.UnknownObjectIds,
                        DiagramId: slide.DiagramId,
                        ReleaseId: slide.PinnedReleaseId),
                    pinnedRulesOverride: pinnedRules,
                    ct);
                if (eval.IsSuccess)
                {
                    simOverlay = eval.Value;
                }
            }

            playbackSlides.Add(new PresentationSlidePlaybackDto(
                slide,
                SensitiveModeForcedOff: true,
                pinnedGraph,
                simOverlay));
        }

        return ServiceResult<PresentationPlaybackDto>.Ok(new PresentationPlaybackDto(
            deck.Id,
            deck.Title,
            deck.Description,
            deck.WorkspaceKey,
            SensitiveModeForcedOff: true,
            playbackSlides));
    }

    private sealed record RawRuleRow(
        Guid Id,
        Guid WorkspaceId,
        Guid DependentObjectId,
        string GroupName,
        bool IsOptional,
        QuorumMode QuorumMode,
        int QuorumK,
        Guid[] ProviderObjectIds,
        string Description,
        string OwnerTeam,
        int Version,
        string CreatedBy,
        DateTime UpdatedAtUtc);

    private async Task<Dictionary<Guid, IReadOnlyList<RawRuleRow>>> ReadSlidePinnedRulesAsync(
        Guid presentationId,
        CancellationToken ct)
    {
        var map = new Dictionary<Guid, IReadOnlyList<RawRuleRow>>();
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT id, pinned_rules_snapshot_json::text
                FROM presentation_slides
                WHERE presentation_id = @deck AND pinned_rules_snapshot_json IS NOT NULL
                """;
            cmd.Parameters.AddWithValue("deck", presentationId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var slideId = reader.GetGuid(0);
                var json = reader.GetString(1);
                var parsed = JsonSerializer.Deserialize<List<RawRuleRow>>(json);
                if (parsed is not null)
                {
                    map[slideId] = parsed;
                }
            }
        }
        finally
        {
            if (shouldClose) await conn.CloseAsync();
        }

        return map;
    }

    private async Task<List<RawRuleRow>> ReadActiveRulesAsync(CancellationToken ct)
    {
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);

        try
        {
            return await ReadActiveRulesOnConnectionAsync(conn, ct);
        }
        finally
        {
            if (shouldClose) await conn.CloseAsync();
        }
    }

    private static async Task<List<RawRuleRow>> ReadActiveRulesOnConnectionAsync(
        NpgsqlConnection conn,
        CancellationToken ct)
    {
        var list = new List<RawRuleRow>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, workspace_id, dependent_object_id, group_name, is_optional,
                   quorum_mode, quorum_k, provider_object_ids, description, owner_team,
                   version, created_by, updated_at_utc
            FROM dependency_rules
            WHERE is_active = true
            ORDER BY group_name, id
            """;
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var modeStr = reader.GetString(5);
            var mode = Enum.TryParse<QuorumMode>(modeStr, true, out var parsed) ? parsed : QuorumMode.ALL;
            list.Add(new RawRuleRow(
                reader.GetGuid(0),
                reader.GetGuid(1),
                reader.GetGuid(2),
                reader.GetString(3),
                reader.GetBoolean(4),
                mode,
                reader.GetInt32(6),
                (Guid[])reader.GetValue(7),
                reader.GetString(8),
                reader.GetString(9),
                reader.GetInt32(10),
                reader.GetString(11),
                reader.GetDateTime(12)));
        }
        return list;
    }

    private async Task<Dictionary<Guid, CatalogObject>> LoadAuthorizedObjectsAsync(
        UserContext user,
        DateTime utcNow,
        CancellationToken ct)
    {
        var all = await db.CatalogObjects.AsNoTracking()
            .Include(o => o.ObjectType)
            .Include(o => o.Workspace)
            .Include(o => o.ReuseGrants)
            .Where(o => o.Lifecycle == RecordLifecycle.Active)
            .ToListAsync(ct);

        var dict = new Dictionary<Guid, CatalogObject>();
        foreach (var obj in all)
        {
            if (policy.CanReadObject(user, obj, obj.ReuseGrants, utcNow, out _))
            {
                dict[obj.Id] = obj;
            }
        }
        return dict;
    }

    private static async Task<bool> ReleaseExistsAsync(NpgsqlConnection conn, Guid releaseId, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT EXISTS (SELECT 1 FROM builder_releases WHERE id = @id)";
        cmd.Parameters.AddWithValue("id", releaseId);
        return await cmd.ExecuteScalarAsync(ct) is true;
    }

    private static async Task UpsertSeedScenarioAsync(
        NpgsqlConnection conn,
        Guid id,
        Guid workspaceId,
        string name,
        string description,
        Guid diagramId,
        Guid releaseId,
        Guid[] failedIds,
        Guid[] unknownIds,
        string notes,
        CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO simulation_scenarios
                (id, workspace_id, name, description, diagram_id, pinned_release_id, failed_object_ids, unknown_object_ids, assumptions_notes, created_by)
            VALUES
                (@id, @ws, @name, @desc, @diag, @rel, @failed, @unknown, @notes, 'system-seed')
            ON CONFLICT (id) DO NOTHING
            """;
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("ws", workspaceId);
        cmd.Parameters.AddWithValue("name", name);
        cmd.Parameters.AddWithValue("desc", description);
        cmd.Parameters.AddWithValue("diag", diagramId);
        cmd.Parameters.AddWithValue("rel", releaseId);
        cmd.Parameters.AddWithValue("failed", failedIds);
        cmd.Parameters.AddWithValue("unknown", unknownIds);
        cmd.Parameters.AddWithValue("notes", notes);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task UpsertSeedSlideAsync(
        NpgsqlConnection conn,
        Guid id,
        Guid presentationId,
        int order,
        string title,
        string notes,
        Guid diagramId,
        Guid releaseId,
        Guid? scenarioId,
        Guid? highlightId,
        string? pinnedRulesJson,
        CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO presentation_slides
                (id, presentation_id, slide_order, title, speaker_notes, diagram_id, pinned_release_id, scenario_id, highlight_object_id, pinned_rules_snapshot_json)
            VALUES
                (@id, @deck, @ord, @title, @notes, @diag, @rel, @scen, @hl, CAST(@rules AS jsonb))
            ON CONFLICT (id) DO UPDATE
            SET pinned_rules_snapshot_json = COALESCE(presentation_slides.pinned_rules_snapshot_json, EXCLUDED.pinned_rules_snapshot_json)
            """;
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("deck", presentationId);
        cmd.Parameters.AddWithValue("ord", order);
        cmd.Parameters.AddWithValue("title", title);
        cmd.Parameters.AddWithValue("notes", notes);
        cmd.Parameters.AddWithValue("diag", diagramId);
        cmd.Parameters.AddWithValue("rel", releaseId);
        cmd.Parameters.AddWithValue("scen", (object?)scenarioId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("hl", (object?)highlightId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("rules", (object?)pinnedRulesJson ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
