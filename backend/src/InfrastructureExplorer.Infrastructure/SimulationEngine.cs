namespace InfrastructureExplorer.Infrastructure;

public enum QuorumMode
{
    ALL,
    ANY,
    K_OF_N,
}

public enum SimulatedObjectState
{
    AssumedAvailable,
    DirectlyFailed,
    Unavailable,
    RedundancyDegraded,
    OptionalDegraded,
    Unknown,
}

public sealed record DependencyRuleInput(
    Guid RuleId,
    Guid DependentObjectId,
    string GroupName,
    bool IsOptional,
    QuorumMode QuorumMode,
    int QuorumK,
    IReadOnlyList<Guid> ProviderObjectIds,
    bool HasUnauthorizedProviders = false,
    int HiddenProviderCount = 0);

public sealed record RuleEvaluationEvidence(
    Guid RuleId,
    string GroupName,
    bool IsOptional,
    string QuorumLabel,
    int RequiredCount,
    int AvailableCount,
    int FailedOrUnavailableCount,
    int UnknownCount,
    string Outcome,
    string Reason);

public sealed record SimulationNodeEvaluation(
    Guid ObjectId,
    SimulatedObjectState State,
    IReadOnlyList<string> Reasons,
    IReadOnlyList<RuleEvaluationEvidence> Evidence);

/// <summary>
/// Pure deterministic, isolated in-memory failure simulation engine (§8.1–§8.3, AC-010, AC-017–AC-020).
/// Never infers propagation from communication arrows or containment hierarchy, never contacts real
/// infrastructure, and never mutates canonical catalog state.
/// </summary>
public static class DeterministicSimulationEngine
{
    public static int ComputeRequiredCount(QuorumMode mode, int quorumK, int providerCount) => mode switch
    {
        QuorumMode.ALL => providerCount,
        QuorumMode.ANY => 1,
        QuorumMode.K_OF_N => Math.Clamp(quorumK, 1, Math.Max(1, providerCount)),
        _ => providerCount,
    };

    /// <summary>
    /// Validates that hard (non-optional) dependency rules form an acyclic DAG (AC-019).
    /// Ordinary communication relationships may contain cycles; hard dependency rules may not.
    /// </summary>
    public static bool HasHardDependencyCycle(IEnumerable<DependencyRuleInput> rules)
    {
        var adjacency = new Dictionary<Guid, HashSet<Guid>>();
        var nodes = new HashSet<Guid>();

        foreach (var rule in rules)
        {
            if (rule.IsOptional)
            {
                continue;
            }

            nodes.Add(rule.DependentObjectId);
            if (!adjacency.TryGetValue(rule.DependentObjectId, out var deps))
            {
                deps = [];
                adjacency[rule.DependentObjectId] = deps;
            }

            foreach (var providerId in rule.ProviderObjectIds)
            {
                if (providerId == rule.DependentObjectId)
                {
                    return true;
                }
                nodes.Add(providerId);
                deps.Add(providerId);
            }
        }

        // 0 = unvisited, 1 = visiting, 2 = visited
        var state = new Dictionary<Guid, int>();

        bool Dfs(Guid node)
        {
            state[node] = 1;
            if (adjacency.TryGetValue(node, out var providers))
            {
                foreach (var next in providers)
                {
                    var s = state.GetValueOrDefault(next, 0);
                    if (s == 1)
                    {
                        return true;
                    }
                    if (s == 0 && Dfs(next))
                    {
                        return true;
                    }
                }
            }
            state[node] = 2;
            return false;
        }

        foreach (var n in nodes)
        {
            if (state.GetValueOrDefault(n, 0) == 0 && Dfs(n))
            {
                return true;
            }
        }

        return false;
    }

    public static IReadOnlyDictionary<Guid, SimulationNodeEvaluation> Evaluate(
        IReadOnlyCollection<Guid> scopeObjectIds,
        IReadOnlyList<DependencyRuleInput> authorizedRules,
        IReadOnlySet<Guid> failedObjectIds,
        IReadOnlySet<Guid> unknownObjectIds,
        IReadOnlyDictionary<Guid, string>? objectKeyLookup = null)
    {
        var allIds = new HashSet<Guid>(scopeObjectIds);
        foreach (var r in authorizedRules)
        {
            allIds.Add(r.DependentObjectId);
            foreach (var pid in r.ProviderObjectIds)
            {
                allIds.Add(pid);
            }
        }

        var rulesByDependent = authorizedRules
            .GroupBy(r => r.DependentObjectId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Topological ordering of providers before dependents for hard rules (fallback stable sort if optional cycle exists)
        var evalOrder = ComputeEvaluationOrder(allIds, authorizedRules);
        var results = new Dictionary<Guid, SimulationNodeEvaluation>();

        string Label(Guid id) =>
            objectKeyLookup is not null && objectKeyLookup.TryGetValue(id, out var k)
                ? k
                : id.ToString("N")[..8];

        // Multi-pass convergence (handles optional dependency chains deterministically within <= N+1 passes, capped at 12)
        var maxPasses = Math.Clamp(authorizedRules.Any(r => r.IsOptional) ? 6 : 1, 1, 12);
        for (var pass = 0; pass < maxPasses; pass++)
        {
            var changed = false;
            foreach (var objId in evalOrder)
            {
                var nextEval = EvaluateSingleObject(
                    objId,
                    rulesByDependent.GetValueOrDefault(objId),
                    failedObjectIds,
                    unknownObjectIds,
                    results,
                    Label);

                if (!results.TryGetValue(objId, out var prev) || prev.State != nextEval.State)
                {
                    changed = true;
                }
                results[objId] = nextEval;
            }

            if (!changed)
            {
                break;
            }
        }

        return results;
    }

    private static SimulationNodeEvaluation EvaluateSingleObject(
        Guid objId,
        List<DependencyRuleInput>? rules,
        IReadOnlySet<Guid> failedObjectIds,
        IReadOnlySet<Guid> unknownObjectIds,
        Dictionary<Guid, SimulationNodeEvaluation> currentStates,
        Func<Guid, string> labelFn)
    {
        if (failedObjectIds.Contains(objId))
        {
            return new SimulationNodeEvaluation(
                objId,
                SimulatedObjectState.DirectlyFailed,
                ["Directly marked as failed in this hypothetical scenario."],
                []);
        }

        if (unknownObjectIds.Contains(objId))
        {
            return new SimulationNodeEvaluation(
                objId,
                SimulatedObjectState.Unknown,
                ["Explicitly marked as Unknown in this scenario (Unknown is never assumed available)."],
                []);
        }

        if (rules is null || rules.Count == 0)
        {
            return new SimulationNodeEvaluation(
                objId,
                SimulatedObjectState.AssumedAvailable,
                ["Assumed baseline (no explicit failing dependency rules)."],
                []);
        }

        var evidences = new List<RuleEvaluationEvidence>();
        var reasons = new List<string>();
        var anyRequiredUnavailable = false;
        var anyRequiredUnknown = false;
        var anyRequiredRedundancyDegraded = false;
        var anyOptionalDegraded = false;

        foreach (var rule in rules)
        {
            var hiddenCount = rule.HiddenProviderCount > 0
                ? rule.HiddenProviderCount
                : rule.HasUnauthorizedProviders ? 1 : 0;
            var hasRestricted = hiddenCount > 0;
            var totalProviderCount = rule.ProviderObjectIds.Count + hiddenCount;
            var required = ComputeRequiredCount(rule.QuorumMode, rule.QuorumK, Math.Max(1, totalProviderCount));
            var quorumLabel = hasRestricted
                ? $"{rule.QuorumMode} (restricted)"
                : rule.QuorumMode switch
                {
                    QuorumMode.ALL => $"ALL ({required}/{rule.ProviderObjectIds.Count})",
                    QuorumMode.ANY => $"ANY (1/{rule.ProviderObjectIds.Count})",
                    QuorumMode.K_OF_N => $"{required}-of-{rule.ProviderObjectIds.Count}",
                    _ => rule.QuorumMode.ToString(),
                };

            var available = 0;
            var failedOrUnavailable = 0;
            var visibleUnknown = 0;
            var impactedLabels = new List<string>();

            foreach (var pid in rule.ProviderObjectIds)
            {
                var pState = currentStates.TryGetValue(pid, out var evaluated)
                    ? evaluated.State
                    : failedObjectIds.Contains(pid)
                        ? SimulatedObjectState.DirectlyFailed
                        : unknownObjectIds.Contains(pid)
                            ? SimulatedObjectState.Unknown
                            : SimulatedObjectState.AssumedAvailable;

                switch (pState)
                {
                    case SimulatedObjectState.AssumedAvailable:
                    case SimulatedObjectState.RedundancyDegraded:
                    case SimulatedObjectState.OptionalDegraded:
                        available++;
                        break;
                    case SimulatedObjectState.DirectlyFailed:
                    case SimulatedObjectState.Unavailable:
                        failedOrUnavailable++;
                        impactedLabels.Add($"{labelFn(pid)} ({pState})");
                        break;
                    case SimulatedObjectState.Unknown:
                        visibleUnknown++;
                        impactedLabels.Add($"{labelFn(pid)} (Unknown)");
                        break;
                }
            }

            var totalUnknown = visibleUnknown + hiddenCount;
            if (hasRestricted)
            {
                impactedLabels.Add("restricted/unassessed provider");
            }

            // Redact exact hidden provider count in returned evidence so unauthorized callers cannot infer hidden topology counts (AC-024)
            var reportedRequired = hasRestricted ? Math.Min(required, rule.ProviderObjectIds.Count) : required;
            var reportedUnknown = hasRestricted ? visibleUnknown + 1 : totalUnknown;

            string outcome;
            string reason;

            if (available >= required)
            {
                if (failedOrUnavailable > 0 || totalUnknown > 0)
                {
                    if (rule.IsOptional)
                    {
                        anyOptionalDegraded = true;
                        outcome = "OptionalDegraded";
                        reason = $"Optional rule '{rule.GroupName}' partially impacted ({string.Join(", ", impactedLabels)}).";
                    }
                    else
                    {
                        anyRequiredRedundancyDegraded = true;
                        outcome = "RedundancyDegraded";
                        reason = $"Required rule '{rule.GroupName}' ({quorumLabel}) met with {available} available, but redundancy degraded by: {string.Join(", ", impactedLabels)}.";
                    }
                    reasons.Add(reason);
                }
                else
                {
                    outcome = "Satisfied";
                    reason = $"Rule '{rule.GroupName}' ({quorumLabel}) satisfied ({available} available).";
                }
            }
            else if (available + totalUnknown >= required && totalUnknown > 0)
            {
                // Cannot prove quorum met without unknown/hidden providers -> Unknown (AC-020: Unknown is not healthy!)
                if (rule.IsOptional)
                {
                    anyOptionalDegraded = true;
                    outcome = "OptionalDegraded";
                    reason = $"Optional rule '{rule.GroupName}' has unassessed/unknown provider(s): {string.Join(", ", impactedLabels)}.";
                }
                else
                {
                    anyRequiredUnknown = true;
                    outcome = "Unknown";
                    reason = hasRestricted
                        ? $"Required rule '{rule.GroupName}' ({quorumLabel}) cannot be proven met because one or more restricted dependencies cannot be assessed."
                        : $"Required rule '{rule.GroupName}' ({quorumLabel}) cannot be proven met ({available} available, {totalUnknown} unknown): impact cannot be fully assessed.";
                }
                reasons.Add(reason);
            }
            else
            {
                // Even if all unknown/hidden providers were available, quorum still cannot be satisfied
                if (rule.IsOptional)
                {
                    anyOptionalDegraded = true;
                    outcome = "OptionalDegraded";
                    reason = $"Optional capability '{rule.GroupName}' degraded ({string.Join(", ", impactedLabels)}).";
                }
                else
                {
                    anyRequiredUnavailable = true;
                    outcome = "Unavailable";
                    reason = hasRestricted
                        ? $"Required rule '{rule.GroupName}' ({quorumLabel}) failed: insufficient available providers ({string.Join(", ", impactedLabels)})."
                        : $"Required rule '{rule.GroupName}' ({quorumLabel}) failed ({available} available < {required} required): {string.Join(", ", impactedLabels)}.";
                }
                reasons.Add(reason);
            }

            evidences.Add(new RuleEvaluationEvidence(
                rule.RuleId,
                rule.GroupName,
                rule.IsOptional,
                quorumLabel,
                reportedRequired,
                available,
                failedOrUnavailable,
                reportedUnknown,
                outcome,
                reason));
        }

        // Strict precedence (§8.2): Unavailable > Unknown > RedundancyDegraded > OptionalDegraded > AssumedAvailable
        var finalState = anyRequiredUnavailable
            ? SimulatedObjectState.Unavailable
            : anyRequiredUnknown
                ? SimulatedObjectState.Unknown
                : anyRequiredRedundancyDegraded
                    ? SimulatedObjectState.RedundancyDegraded
                    : anyOptionalDegraded
                        ? SimulatedObjectState.OptionalDegraded
                        : SimulatedObjectState.AssumedAvailable;

        if (reasons.Count == 0)
        {
            reasons.Add("Assumed baseline (all explicit dependency rules satisfied).");
        }

        return new SimulationNodeEvaluation(objId, finalState, reasons, evidences);
    }

    private static List<Guid> ComputeEvaluationOrder(
        HashSet<Guid> allIds,
        IReadOnlyList<DependencyRuleInput> rules)
    {
        // Edge direction for evaluation: provider -> dependent (evaluate providers first!)
        var inDegree = allIds.ToDictionary(id => id, _ => 0);
        var dependentsByProvider = allIds.ToDictionary(id => id, _ => new HashSet<Guid>());

        foreach (var rule in rules)
        {
            if (rule.IsOptional)
            {
                continue;
            }
            foreach (var pid in rule.ProviderObjectIds)
            {
                if (pid == rule.DependentObjectId)
                {
                    continue;
                }
                if (dependentsByProvider[pid].Add(rule.DependentObjectId))
                {
                    inDegree[rule.DependentObjectId]++;
                }
            }
        }

        var queue = new Queue<Guid>(inDegree.Where(kv => kv.Value == 0).Select(kv => kv.Key).OrderBy(g => g));
        var order = new List<Guid>(allIds.Count);
        var visited = new HashSet<Guid>();

        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            if (!visited.Add(cur))
            {
                continue;
            }
            order.Add(cur);
            foreach (var dep in dependentsByProvider[cur].OrderBy(g => g))
            {
                inDegree[dep]--;
                if (inDegree[dep] == 0)
                {
                    queue.Enqueue(dep);
                }
            }
        }

        // Append any remaining nodes deterministically
        foreach (var id in allIds.OrderBy(g => g))
        {
            if (visited.Add(id))
            {
                order.Add(id);
            }
        }

        return order;
    }
}
