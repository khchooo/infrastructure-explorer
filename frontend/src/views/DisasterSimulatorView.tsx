import { ReactFlowProvider } from '@xyflow/react';
import { type FormEvent, useCallback, useEffect, useMemo, useState } from 'react';
import { catalogApi, request, simulationApi } from '../api/client';
import type {
  CatalogObjectSummary,
  DependencyRuleDto,
  DevIdentitySummary,
  PinnedDiagramVersionDto,
  SimulatedObjectResultDto,
  SimulationEvaluationResponseDto,
  SimulationScenarioDto,
  WorkspaceDto,
} from '../api/types';
import { AppShell } from '../components/AppShell';
import { getSimStateLabel, getSimStateToneClass } from '../graph/simulationHelper';
import { type GraphEdgeInput, type GraphNodeInput, TopologyCanvas } from '../graph/TopologyCanvas';
import { useLocale } from '../i18n/locales';

type SimTab = 'simulate' | 'rules' | 'scenarios';

type DiagramMeta = {
  id: string;
  workspaceId: string;
  title: string;
  activeRelease: string | null;
};

export default function DisasterSimulatorView() {
  const { messages } = useLocale();
  const s = messages.shell;
  const tc = messages.common;
  const ts = messages.simulation;

  const params = useMemo(() => new URLSearchParams(location.search), []);
  const initialUserParam = params.get('user') ?? '';

  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');
  const [tab, setTab] = useState<SimTab>('simulate');

  const [workspaces, setWorkspaces] = useState<WorkspaceDto[]>([]);
  const [objects, setObjects] = useState<CatalogObjectSummary[]>([]);
  const [diagrams, setDiagrams] = useState<DiagramMeta[]>([]);
  const [rules, setRules] = useState<DependencyRuleDto[]>([]);
  const [scenarios, setScenarios] = useState<SimulationScenarioDto[]>([]);

  const [selectedDiagramId, setSelectedDiagramId] = useState('');
  const [publishedGraph, setPublishedGraph] = useState<PinnedDiagramVersionDto | null>(null);
  const [failedIds, setFailedIds] = useState<string[]>([]);
  const [unknownIds, setUnknownIds] = useState<string[]>([]);
  const [evaluation, setEvaluation] = useState<SimulationEvaluationResponseDto | null>(null);
  const [flowFilter, setFlowFilter] = useState('all');
  const [findTerm, setFindTerm] = useState('');
  const [motion, setMotion] = useState(true);

  // Scenario save form
  const [scenarioName, setScenarioName] = useState('');
  const [scenarioNotes, setScenarioNotes] = useState('');

  // Rule designer form
  const [ruleDependentId, setRuleDependentId] = useState('');
  const [ruleGroupName, setRuleGroupName] = useState('');
  const [ruleQuorumMode, setRuleQuorumMode] = useState<'ALL' | 'ANY' | 'K_OF_N'>('ALL');
  const [ruleQuorumK, setRuleQuorumK] = useState(1);
  const [ruleIsOptional, setRuleIsOptional] = useState(false);
  const [ruleProviderIds, setRuleProviderIds] = useState<string[]>([]);

  const [busy, setBusy] = useState(false);
  const [banner, setBanner] = useState('');
  const [error, setError] = useState('');

  useEffect(() => {
    document.title = `${ts.title} — ${tc.appTitle}`;
  }, [ts.title, tc.appTitle]);

  useEffect(() => {
    catalogApi
      .listDevIdentities()
      .then((list) => {
        setIdentities(list);
        const match = initialUserParam ? list.find((i) => i.userId === initialUserParam) : null;
        setUser(match?.userId ?? list[0]?.userId ?? '');
      })
      .catch((err: Error) => setError(err.message));
  }, [initialUserParam]);

  const loadAll = useCallback(async () => {
    if (!user) return;
    setError('');
    try {
      const [ws, objs, diags, ruleRows, scenRows] = await Promise.all([
        catalogApi.listWorkspaces(user),
        catalogApi.listObjects(user, {}),
        request<DiagramMeta[]>('/api/v1/diagrams', user),
        simulationApi.listRules(user),
        simulationApi.listScenarios(user),
      ]);
      setWorkspaces(ws);
      setObjects(objs);
      const publishedDiags = diags.filter((d) => Boolean(d.activeRelease));
      setDiagrams(publishedDiags);
      setRules(ruleRows);
      setScenarios(scenRows);
      setSelectedDiagramId((prev) => {
        if (prev && publishedDiags.some((d) => d.id === prev)) return prev;
        const jira = publishedDiags.find((d) => d.title.includes('Jira'));
        return jira?.id ?? publishedDiags[0]?.id ?? '';
      });
    } catch (err) {
      setError((err as Error).message);
    }
  }, [user]);

  useEffect(() => {
    setEvaluation(null);
    setFailedIds([]);
    setUnknownIds([]);
    void loadAll();
  }, [loadAll]);

  useEffect(() => {
    if (!user || !selectedDiagramId) {
      setPublishedGraph(null);
      return;
    }
    request<PinnedDiagramVersionDto>(`/api/v1/diagrams/${selectedDiagramId}/published`, user)
      .then((g) => setPublishedGraph(g))
      .catch(() => setPublishedGraph(null));
  }, [user, selectedDiagramId]);

  const scopeObjects = useMemo(() => {
    if (publishedGraph && selectedDiagramId) {
      const ids = new Set(publishedGraph.graph.nodes.map((n) => n.objectId));
      return objects.filter((o) => ids.has(o.id));
    }
    return objects;
  }, [objects, publishedGraph, selectedDiagramId]);

  const evalMap = useMemo(() => {
    const map = new Map<string, SimulatedObjectResultDto>();
    for (const r of evaluation?.results ?? []) {
      map.set(r.objectId, r);
    }
    return map;
  }, [evaluation]);

  const graphNodes = useMemo<GraphNodeInput[]>(() => {
    if (!publishedGraph) return [];
    return publishedGraph.graph.nodes.map((n) => {
      const sim = evalMap.get(n.objectId);
      return {
        id: n.objectId,
        x: n.x,
        y: n.y,
        title: n.title,
        objectKey: n.key,
        category: n.category,
        simState: sim?.state,
        simStateLabel: sim ? getSimStateLabel(sim.state, messages) : undefined,
        simTooltip: sim?.reasons.join(' '),
      };
    });
  }, [publishedGraph, evalMap, messages]);

  const graphEdges = useMemo<GraphEdgeInput[]>(() => {
    if (!publishedGraph) return [];
    return publishedGraph.graph.edges.map((e) => ({
      id: e.relationshipId,
      source: e.sourceId,
      target: e.targetId,
      label: e.type,
      protocol: e.protocol,
      category: e.category,
      style: e.style,
    }));
  }, [publishedGraph]);

  const toggleFailed = (id: string) => {
    setUnknownIds((prev) => prev.filter((x) => x !== id));
    setFailedIds((prev) => (prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id]));
  };

  const toggleUnknown = (id: string) => {
    setFailedIds((prev) => prev.filter((x) => x !== id));
    setUnknownIds((prev) => (prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id]));
  };

  const runEvaluation = async (
    overrideFailed?: string[],
    overrideUnknown?: string[],
    overrideDiagramId?: string | null,
    overrideReleaseId?: string | null,
  ) => {
    if (!user) return;
    setBusy(true);
    setError('');
    setBanner('');
    try {
      const res = await simulationApi.evaluate(user, {
        failedObjectIds: overrideFailed ?? failedIds,
        unknownObjectIds: overrideUnknown ?? unknownIds,
        diagramId: overrideDiagramId !== undefined ? overrideDiagramId : selectedDiagramId || null,
        releaseId: overrideReleaseId ?? null,
      });
      setEvaluation(res);
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleReset = () => {
    setFailedIds([]);
    setUnknownIds([]);
    setEvaluation(null);
    setBanner('');
    setError('');
  };

  const handleSaveScenario = async (e: FormEvent) => {
    e.preventDefault();
    if (!user || !scenarioName.trim()) return;
    const targetDiag = diagrams.find((d) => d.id === selectedDiagramId);
    const targetWsId = targetDiag?.workspaceId ?? workspaces[0]?.id;
    if (!targetWsId) return;
    setBusy(true);
    setError('');
    setBanner('');
    try {
      await simulationApi.createScenario(user, {
        workspaceId: targetWsId,
        name: scenarioName.trim(),
        diagramId: selectedDiagramId || null,
        pinnedReleaseId: publishedGraph?.releaseId ?? null,
        failedObjectIds: failedIds,
        unknownObjectIds: unknownIds,
        assumptionsNotes: scenarioNotes.trim() || undefined,
      });
      setScenarioName('');
      setScenarioNotes('');
      setBanner(ts.scenarioSavedBanner);
      await loadAll();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleCreateRule = async (e: FormEvent) => {
    e.preventDefault();
    if (!user || !ruleDependentId || !ruleGroupName.trim() || ruleProviderIds.length === 0) return;
    setBusy(true);
    setError('');
    setBanner('');
    try {
      await simulationApi.createRule(user, {
        dependentObjectId: ruleDependentId,
        groupName: ruleGroupName.trim(),
        isOptional: ruleIsOptional,
        quorumMode: ruleQuorumMode,
        quorumK: ruleQuorumK,
        providerObjectIds: ruleProviderIds,
      });
      setRuleGroupName('');
      setRuleProviderIds([]);
      setBanner(ts.ruleCreatedBanner);
      await loadAll();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleDeleteRule = async (ruleId: string) => {
    if (!user) return;
    setBusy(true);
    setError('');
    setBanner('');
    try {
      await simulationApi.deleteRule(user, ruleId);
      setBanner(ts.ruleDeletedBanner);
      await loadAll();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleReplayScenario = async (sc: SimulationScenarioDto) => {
    setTab('simulate');
    setSelectedDiagramId(sc.diagramId ?? '');
    setFailedIds(sc.failedObjectIds);
    setUnknownIds(sc.unknownObjectIds);
    await runEvaluation(sc.failedObjectIds, sc.unknownObjectIds, sc.diagramId ?? null, sc.pinnedReleaseId);
  };

  const handleDeleteScenario = async (scenarioId: string) => {
    if (!user) return;
    setBusy(true);
    setError('');
    try {
      await simulationApi.deleteScenario(user, scenarioId);
      setBanner(ts.scenarioDeletedBanner);
      await loadAll();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const canCreateInAnyWorkspace = workspaces.some(
    (w) => w.callerRole === 'Editor' || w.callerRole === 'Admin',
  );

  return (
    <AppShell
      activePath="/simulator"
      breadcrumb={`${s.groupGovernance} / ${s.navSimulator}`}
      skipToId="simulator-main"
      skipLabel={ts.title}
      identities={identities}
      user={user}
      onUserChange={(next) => setUser(next)}
    >
      <main
        id="simulator-main"
        tabIndex={-1}
        style={{ display: 'flex', flexDirection: 'column', gap: 14, minWidth: 0 }}
      >
        <section className="ash-hero">
          <div
            style={{
              display: 'flex',
              justifyContent: 'space-between',
              gap: 16,
              flexWrap: 'wrap',
              alignItems: 'flex-start',
              width: '100%',
            }}
          >
            <div style={{ minWidth: 0 }}>
              <span className="eyebrow">{s.groupGovernance}</span>
              <h1 style={{ margin: '4px 0 6px' }}>{ts.title}</h1>
              <p className="muted" style={{ margin: 0, maxWidth: 780 }}>
                {ts.subtitle}
              </p>
            </div>
            <div className="inline-row" style={{ gap: 8, flexWrap: 'wrap' }}>
              <span className="ash-badge">{ts.isolatedBadge}</span>
              <span className="ash-badge">{ts.noCanonicalWriteBadge}</span>
            </div>
          </div>
        </section>

        <p className="banner banner-warn" role="status">
          {ts.assumptionsBanner}
        </p>

        {banner && (
          <p className="banner banner-ok" role="status" data-testid="sim-action-banner">
            {banner}
          </p>
        )}
        {error && (
          <p className="banner banner-error" role="alert" data-testid="sim-error-banner">
            {error}
          </p>
        )}

        <div className="ash-tab-bar" role="tablist" aria-label={ts.title}>
          <button
            type="button"
            role="tab"
            aria-selected={tab === 'simulate'}
            className={tab === 'simulate' ? 'is-active' : undefined}
            onClick={() => setTab('simulate')}
            data-testid="tab-sim-run"
          >
            {ts.tabSimulate}
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={tab === 'rules'}
            className={tab === 'rules' ? 'is-active' : undefined}
            onClick={() => setTab('rules')}
            data-testid="tab-sim-rules"
          >
            {ts.tabRules} ({rules.length})
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={tab === 'scenarios'}
            className={tab === 'scenarios' ? 'is-active' : undefined}
            onClick={() => setTab('scenarios')}
            data-testid="tab-sim-scenarios"
          >
            {ts.tabScenarios} ({scenarios.length})
          </button>
        </div>

        {tab === 'simulate' && (
          <>
            <section
              className="panel"
              style={{ display: 'flex', flexDirection: 'column', gap: 12, minWidth: 0 }}
            >
              <div
                style={{
                  display: 'flex',
                  flexWrap: 'wrap',
                  gap: 12,
                  alignItems: 'flex-end',
                  justifyContent: 'space-between',
                }}
              >
                <label
                  style={{
                    display: 'flex',
                    flexDirection: 'column',
                    gap: 4,
                    fontSize: 12,
                    minWidth: 0,
                    flex: '1 1 260px',
                    maxWidth: '100%',
                  }}
                >
                  <span>{ts.diagramScopeLabel}</span>
                  <select
                    value={selectedDiagramId}
                    onChange={(e) => {
                      setSelectedDiagramId(e.target.value);
                      setEvaluation(null);
                    }}
                    style={{ width: '100%', maxWidth: '100%' }}
                    data-testid="sim-diagram-select"
                  >
                    <option value="">{ts.allAuthorizedScope}</option>
                    {diagrams.map((d) => (
                      <option key={d.id} value={d.id}>
                        {d.title}
                      </option>
                    ))}
                  </select>
                </label>

                <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
                  <button
                    type="button"
                    className="btn-primary"
                    disabled={busy}
                    onClick={() => void runEvaluation()}
                    data-testid="sim-run-btn"
                  >
                    {ts.evaluateBtn}
                  </button>
                  <button type="button" disabled={busy} onClick={handleReset} data-testid="sim-reset-btn">
                    {ts.resetBtn}
                  </button>
                </div>
              </div>

              <div
                style={{
                  display: 'grid',
                  gridTemplateColumns: 'repeat(auto-fit, minmax(260px, 1fr))',
                  gap: 12,
                  minWidth: 0,
                }}
              >
                <div style={{ minWidth: 0 }}>
                  <div style={{ fontSize: 12, fontWeight: 700, marginBottom: 6 }}>{ts.selectFailedLabel}</div>
                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
                    {scopeObjects.slice(0, 14).map((o) => {
                      const active = failedIds.includes(o.id);
                      return (
                        <button
                          key={o.id}
                          type="button"
                          className={active ? 'btn-primary' : undefined}
                          onClick={() => toggleFailed(o.id)}
                          data-testid={`fail-toggle-${o.objectKey}`}
                          style={{ fontSize: 12 }}
                        >
                          {active ? '✕ ' : ''}
                          {o.objectKey}
                        </button>
                      );
                    })}
                  </div>
                </div>

                <div style={{ minWidth: 0 }}>
                  <div style={{ fontSize: 12, fontWeight: 700, marginBottom: 6 }}>
                    {ts.selectUnknownLabel}
                  </div>
                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
                    {scopeObjects.slice(0, 14).map((o) => {
                      const active = unknownIds.includes(o.id);
                      return (
                        <button
                          key={o.id}
                          type="button"
                          className={active ? 'btn-primary' : undefined}
                          onClick={() => toggleUnknown(o.id)}
                          data-testid={`unknown-toggle-${o.objectKey}`}
                          style={{ fontSize: 12 }}
                        >
                          {active ? '? ' : ''}
                          {o.objectKey}
                        </button>
                      );
                    })}
                  </div>
                </div>
              </div>
            </section>

            {evaluation && (
              <div className="ash-kpi-grid" data-testid="sim-summary-kpis">
                <article className="ash-kpi-card">
                  <span className="ash-kpi-label">{ts.stateDirectlyFailed}</span>
                  <strong className="ash-kpi-value" data-testid="kpi-sim-failed">
                    {evaluation.summary.directlyFailedCount}
                  </strong>
                </article>
                <article className="ash-kpi-card">
                  <span className="ash-kpi-label">{ts.stateUnavailable}</span>
                  <strong className="ash-kpi-value" data-testid="kpi-sim-unavailable">
                    {evaluation.summary.unavailableCount}
                  </strong>
                </article>
                <article className="ash-kpi-card">
                  <span className="ash-kpi-label">{ts.stateRedundancyDegraded}</span>
                  <strong className="ash-kpi-value" data-testid="kpi-sim-redundancy">
                    {evaluation.summary.redundancyDegradedCount}
                  </strong>
                </article>
                <article className="ash-kpi-card">
                  <span className="ash-kpi-label">{ts.stateOptionalDegraded}</span>
                  <strong className="ash-kpi-value">{evaluation.summary.optionalDegradedCount}</strong>
                </article>
                <article className="ash-kpi-card">
                  <span className="ash-kpi-label">{ts.stateUnknown}</span>
                  <strong className="ash-kpi-value" data-testid="kpi-sim-unknown">
                    {evaluation.summary.unknownCount}
                  </strong>
                </article>
                <article className="ash-kpi-card">
                  <span className="ash-kpi-label">{ts.stateAssumedAvailable}</span>
                  <strong className="ash-kpi-value">{evaluation.summary.assumedAvailableCount}</strong>
                </article>
              </div>
            )}

            {publishedGraph && selectedDiagramId && (
              <section className="panel" style={{ padding: 0, overflow: 'hidden', minWidth: 0 }}>
                <div style={{ height: 430, width: '100%' }}>
                  <ReactFlowProvider key={`${user}-${selectedDiagramId}`}>
                    <TopologyCanvas
                      nodes={graphNodes}
                      edges={graphEdges}
                      zones={publishedGraph.graph.zones ?? []}
                      flowFilter={flowFilter}
                      onFlowFilterChange={setFlowFilter}
                      findTerm={findTerm}
                      onFindTermChange={setFindTerm}
                      motion={motion}
                      onToggleMotion={() => setMotion((m) => !m)}
                      onNodeSelect={(nodeId) => {
                        if (nodeId) toggleFailed(nodeId);
                      }}
                    />
                  </ReactFlowProvider>
                </div>
              </section>
            )}

            {evaluation && (
              <section className="panel" style={{ minWidth: 0 }}>
                <div style={{ overflowX: 'auto', maxWidth: '100%' }}>
                  <table className="ash-table" style={{ width: '100%', borderCollapse: 'collapse' }}>
                    <thead>
                      <tr>
                        <th>{ts.colObject}</th>
                        <th>{ts.colSimulatedState}</th>
                        <th>{ts.colEvidence}</th>
                      </tr>
                    </thead>
                    <tbody>
                      {evaluation.results.map((r) => (
                        <tr key={r.objectId} data-testid={`sim-result-row-${r.objectKey}`}>
                          <td>
                            <strong>{r.objectKey}</strong>
                            <div className="muted" style={{ fontSize: 12 }}>
                              {r.title} ({r.workspaceKey})
                            </div>
                          </td>
                          <td>
                            <span className={`ash-sim-pill ${getSimStateToneClass(r.state)}`}>
                              {getSimStateLabel(r.state, messages)}
                            </span>
                          </td>
                          <td style={{ fontSize: 12, overflowWrap: 'anywhere' }}>
                            {r.reasons.map((line) => (
                              <div key={line}>{line}</div>
                            ))}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>

                {canCreateInAnyWorkspace && (
                  <form
                    onSubmit={handleSaveScenario}
                    style={{
                      marginTop: 14,
                      paddingTop: 12,
                      borderTop: '1px solid var(--line)',
                      display: 'grid',
                      gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))',
                      gap: 10,
                      alignItems: 'end',
                    }}
                  >
                    <label
                      style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}
                    >
                      <span>{ts.scenarioNameLabel}</span>
                      <input
                        type="text"
                        required
                        value={scenarioName}
                        onChange={(e) => setScenarioName(e.target.value)}
                        placeholder="e.g. Jira Node 01 Maintenance Drill"
                        style={{ width: '100%', maxWidth: '100%' }}
                      />
                    </label>
                    <label
                      style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}
                    >
                      <span>{ts.scenarioNotesLabel}</span>
                      <input
                        type="text"
                        value={scenarioNotes}
                        onChange={(e) => setScenarioNotes(e.target.value)}
                        placeholder="Assumed baseline notes"
                        style={{ width: '100%', maxWidth: '100%' }}
                      />
                    </label>
                    <div>
                      <button type="submit" className="btn-primary" disabled={busy}>
                        {ts.saveScenarioBtn}
                      </button>
                    </div>
                  </form>
                )}
              </section>
            )}
          </>
        )}

        {tab === 'rules' && (
          <section
            className="panel"
            style={{ display: 'flex', flexDirection: 'column', gap: 14, minWidth: 0 }}
          >
            {canCreateInAnyWorkspace && (
              <form
                onSubmit={handleCreateRule}
                style={{
                  display: 'grid',
                  gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))',
                  gap: 10,
                  paddingBottom: 14,
                  borderBottom: '1px solid var(--line)',
                  minWidth: 0,
                }}
              >
                <div style={{ gridColumn: '1 / -1', fontWeight: 700, fontSize: 14 }}>
                  {ts.createRuleTitle}
                </div>
                <label
                  style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}
                >
                  <span>{ts.dependentLabel}</span>
                  <select
                    required
                    value={ruleDependentId}
                    onChange={(e) => setRuleDependentId(e.target.value)}
                    style={{ width: '100%', maxWidth: '100%' }}
                  >
                    <option value="">—</option>
                    {objects.map((o) => (
                      <option key={o.id} value={o.id}>
                        {o.objectKey} — {o.title}
                      </option>
                    ))}
                  </select>
                </label>
                <label
                  style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}
                >
                  <span>{ts.groupNameLabel}</span>
                  <input
                    type="text"
                    required
                    value={ruleGroupName}
                    onChange={(e) => setRuleGroupName(e.target.value)}
                    placeholder="e.g. Primary Database Quorum"
                    style={{ width: '100%', maxWidth: '100%' }}
                  />
                </label>
                <label
                  style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}
                >
                  <span>{ts.quorumModeLabel}</span>
                  <select
                    value={ruleQuorumMode}
                    onChange={(e) => setRuleQuorumMode(e.target.value as 'ALL' | 'ANY' | 'K_OF_N')}
                    style={{ width: '100%', maxWidth: '100%' }}
                  >
                    <option value="ALL">ALL</option>
                    <option value="ANY">ANY (1-of-N)</option>
                    <option value="K_OF_N">K_OF_N</option>
                  </select>
                </label>
                {ruleQuorumMode === 'K_OF_N' && (
                  <label
                    style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}
                  >
                    <span>{ts.quorumKLabel}</span>
                    <input
                      type="number"
                      min={1}
                      value={ruleQuorumK}
                      onChange={(e) => setRuleQuorumK(Number(e.target.value) || 1)}
                      style={{ width: '100%', maxWidth: '100%' }}
                    />
                  </label>
                )}
                <label
                  style={{
                    display: 'flex',
                    flexDirection: 'column',
                    gap: 4,
                    fontSize: 12,
                    minWidth: 0,
                    gridColumn: '1 / -1',
                  }}
                >
                  <span>{ts.providersLabel}</span>
                  <select
                    multiple
                    size={4}
                    value={ruleProviderIds}
                    onChange={(e) =>
                      setRuleProviderIds(Array.from(e.target.selectedOptions).map((opt) => opt.value))
                    }
                    style={{ width: '100%', maxWidth: '100%' }}
                  >
                    {objects
                      .filter((o) => o.id !== ruleDependentId)
                      .map((o) => (
                        <option key={o.id} value={o.id}>
                          {o.objectKey} — {o.title}
                        </option>
                      ))}
                  </select>
                </label>
                <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13 }}>
                  <input
                    type="checkbox"
                    checked={ruleIsOptional}
                    onChange={(e) => setRuleIsOptional(e.target.checked)}
                  />
                  <span>{ts.optionalLabel}</span>
                </label>
                <div>
                  <button type="submit" className="btn-primary" disabled={busy}>
                    {ts.createRuleBtn}
                  </button>
                </div>
              </form>
            )}

            {rules.length === 0 ? (
              <p className="muted" style={{ margin: 0 }}>
                {ts.noRules}
              </p>
            ) : (
              <div style={{ overflowX: 'auto', maxWidth: '100%' }}>
                <table className="ash-table" style={{ width: '100%', borderCollapse: 'collapse' }}>
                  <thead>
                    <tr>
                      <th>{ts.dependentLabel}</th>
                      <th>{ts.groupNameLabel}</th>
                      <th>{ts.quorumModeLabel}</th>
                      <th>{ts.providersLabel}</th>
                      <th>{messages.liveStatus.colActions}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {rules.map((r) => (
                      <tr key={r.id}>
                        <td>
                          <strong>{r.dependentObjectKey}</strong>
                          <div className="muted" style={{ fontSize: 12 }}>
                            {r.dependentObjectTitle}
                          </div>
                        </td>
                        <td>
                          <div>{r.groupName}</div>
                          <span className="ash-badge">{r.isOptional ? ts.optionalTag : ts.requiredTag}</span>
                        </td>
                        <td>
                          <code>
                            {r.quorumMode} ({r.quorumK})
                          </code>
                        </td>
                        <td style={{ fontSize: 12 }}>
                          {r.providers.map((p) => p.objectKey).join(', ')}
                          {r.hasRestrictedProviders && (
                            <div className="muted">{ts.restrictedProvidersNote}</div>
                          )}
                        </td>
                        <td>
                          {r.canEdit ? (
                            <button type="button" disabled={busy} onClick={() => handleDeleteRule(r.id)}>
                              {ts.deleteBtn}
                            </button>
                          ) : (
                            <span className="muted">—</span>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        )}

        {tab === 'scenarios' && (
          <section className="panel" style={{ minWidth: 0 }}>
            {scenarios.length === 0 ? (
              <p className="muted" style={{ margin: 0 }}>
                {ts.noScenarios}
              </p>
            ) : (
              <div
                style={{
                  display: 'grid',
                  gridTemplateColumns: 'repeat(auto-fit, minmax(280px, 1fr))',
                  gap: 12,
                }}
              >
                {scenarios.map((sc) => (
                  <article
                    key={sc.id}
                    className="ash-kpi-card"
                    style={{ gap: 8 }}
                    data-testid={`scenario-card-${sc.id}`}
                  >
                    <div style={{ fontWeight: 700, fontSize: 14 }}>{sc.name}</div>
                    {sc.description && (
                      <div className="muted" style={{ fontSize: 12 }}>
                        {sc.description}
                      </div>
                    )}
                    <div style={{ fontSize: 12 }}>
                      {sc.diagramTitle
                        ? `${sc.diagramTitle} · v${sc.pinnedReleaseVersion ?? 1}`
                        : ts.allAuthorizedScope}
                    </div>
                    <div className="muted" style={{ fontSize: 12 }}>
                      Failed: {sc.failedObjectIds.length} · Unknown: {sc.unknownObjectIds.length} ·{' '}
                      {sc.workspaceKey}
                    </div>
                    <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginTop: 4 }}>
                      <button
                        type="button"
                        className="btn-primary"
                        disabled={busy}
                        onClick={() => void handleReplayScenario(sc)}
                      >
                        {ts.replayBtn}
                      </button>
                      {sc.canDelete && (
                        <button
                          type="button"
                          disabled={busy}
                          onClick={() => void handleDeleteScenario(sc.id)}
                        >
                          {ts.deleteBtn}
                        </button>
                      )}
                    </div>
                  </article>
                ))}
              </div>
            )}
          </section>
        )}
      </main>
    </AppShell>
  );
}
