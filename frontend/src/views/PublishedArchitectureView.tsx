import { ReactFlowProvider } from '@xyflow/react';
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { catalogApi, jiraIntegrationApi, liveStatusApi, portfolioApi, request } from '../api/client';
import type {
  BuilderZoneDto,
  DevIdentitySummary,
  JiraOverlayBadgeDto,
  LiveStatusSnapshotResponseDto,
  ObjectLiveStatusDto,
  PortfolioDomainCardDto,
} from '../api/types';
import { AppShell } from '../components/AppShell';
import { buildLiveStatusTooltip, getLiveStatusLabel } from '../graph/liveStatusHelper';
import {
  buildReturnHref,
  clearGraphReturnStates,
  readGraphReturnState,
  saveGraphReturnState,
} from '../graph/navigationState';
import { ObjectInspector } from '../graph/ObjectInspector';
import {
  type GraphEdgeInput,
  type GraphNodeInput,
  type GraphViewportHandle,
  TopologyCanvas,
} from '../graph/TopologyCanvas';
import { useLocale } from '../i18n/locales';

type BuilderNodeDto = {
  objectId: string;
  x: number;
  y: number;
  key: string;
  title: string;
  category: string;
};

type BuilderEdgeDto = {
  relationshipId: string;
  sourceId: string;
  targetId: string;
  type: string;
  category: string;
  style: 'solid' | 'dashed' | 'animated';
  protocol?: string | null;
  channelOrPort?: string | null;
};

type DiagramVersionDto = {
  version: number;
  releaseId: string | null;
  state: string;
  canApprove: boolean;
  graph: {
    nodes: BuilderNodeDto[];
    edges: BuilderEdgeDto[];
    zones?: BuilderZoneDto[];
  };
};

type DiagramMetaDto = {
  id: string;
  workspaceId: string;
  title: string;
  fourEyes: boolean;
  activeRelease: string | null;
  canEdit: boolean;
};

type ReleaseItemDto = {
  id: string;
  version: number;
  publishedAt: string;
};

export default function PublishedArchitectureView() {
  const { messages } = useLocale();
  const s = messages.shell;
  const tc = messages.common;
  const params = useMemo(() => new URLSearchParams(location.search), []);
  const restoreToken = params.get('restore') ?? '';
  const returnToToken = params.get('returnTo') ?? '';
  const initialRestored = useMemo(() => readGraphReturnState(restoreToken), [restoreToken]);
  const returnTarget = useMemo(() => readGraphReturnState(returnToToken), [returnToToken]);

  const initialDiagramId = initialRestored?.diagramId || params.get('id') || params.get('diagram') || '';
  const initialReleaseId = initialRestored?.releaseId || params.get('release') || '';
  const initialUserParam = initialRestored?.user || params.get('user') || '';

  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');
  const [error, setError] = useState('');

  useEffect(() => {
    document.title = `${s.navEnterpriseArch} — ${tc.appTitle}`;
  }, [s.navEnterpriseArch, tc.appTitle]);

  useEffect(() => {
    catalogApi
      .listDevIdentities()
      .then((items) => {
        setIdentities(items);
        const match = initialUserParam ? items.find((i) => i.userId === initialUserParam) : null;
        setUser(match?.userId ?? items[0]?.userId ?? '');
      })
      .catch((err: Error) => setError(err.message));
  }, [initialUserParam]);

  const backHref = returnTarget
    ? buildReturnHref(returnToToken, returnTarget)
    : `/?user=${encodeURIComponent(user)}`;
  const backLabel = returnTarget ? tc.back : s.backToPortfolio;

  return (
    <AppShell
      activePath="/architecture"
      breadcrumb={s.navEnterpriseArch}
      skipToId="published-diagram-main"
      skipLabel={s.navEnterpriseArch}
      identities={identities}
      user={user}
      onUserChange={(nextUser) => {
        clearGraphReturnStates();
        setUser(nextUser);
      }}
      extraTopControls={
        <a href={backHref} className="pill" data-testid="published-back-link">
          ← {backLabel}
        </a>
      }
    >
      <main id="published-diagram-main" tabIndex={-1}>
        {error && (
          <p className="banner banner-error" role="alert">
            {error}
          </p>
        )}
        {user && (
          <ReactFlowProvider key={user}>
            <PublishedDiagramWorkspace
              user={user}
              initialDiagramId={initialDiagramId}
              initialReleaseId={initialReleaseId}
              restored={initialRestored}
            />
          </ReactFlowProvider>
        )}
      </main>
    </AppShell>
  );
}

function PublishedDiagramWorkspace({
  user,
  initialDiagramId,
  initialReleaseId,
  restored,
}: {
  user: string;
  initialDiagramId: string;
  initialReleaseId: string;
  restored: ReturnType<typeof readGraphReturnState>;
}) {
  const { messages } = useLocale();
  const s = messages.shell;
  const tb = messages.builder;
  const tm = messages.map;

  const [diagrams, setDiagrams] = useState<DiagramMetaDto[]>([]);
  const [domainMeta, setDomainMeta] = useState<PortfolioDomainCardDto | null>(null);
  const [diagramId, setDiagramId] = useState(initialDiagramId);
  const [releaseId, setReleaseId] = useState(initialReleaseId);
  const [releases, setReleases] = useState<ReleaseItemDto[]>([]);
  const [version, setVersion] = useState<DiagramVersionDto | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const [selectedNodeId, setSelectedNodeId] = useState(restored?.selectedObjectId ?? '');
  const [selectedEdgeId, setSelectedEdgeId] = useState(restored?.selectedEdgeId ?? '');
  const [inspectorOpen, setInspectorOpen] = useState(
    Boolean(restored?.inspectorOpen && restored?.selectedObjectId),
  );
  const [flowFilter, setFlowFilter] = useState(restored?.flowFilter ?? '');
  const [findTerm, setFindTerm] = useState(restored?.findTerm ?? '');
  const [motion, setMotion] = useState(
    () => !(typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches),
  );
  const [debtOverlayOn, setDebtOverlayOn] = useState(false);
  const [debtOverlayStale, setDebtOverlayStale] = useState(false);
  const [debtBadges, setDebtBadges] = useState<Map<string, JiraOverlayBadgeDto>>(() => new Map());
  const [liveStatusOn, setLiveStatusOn] = useState(false);
  const [liveScenario, setLiveScenario] = useState<'baseline' | 'all_stale' | 'outage'>('baseline');
  const [liveSnapshot, setLiveSnapshot] = useState<LiveStatusSnapshotResponseDto | null>(null);
  const [liveByObject, setLiveByObject] = useState<Map<string, ObjectLiveStatusDto>>(() => new Map());

  const canvasRef = useRef<GraphViewportHandle>(null);
  const returnFocusRef = useRef<HTMLDivElement>(null);
  const pendingViewportRef = useRef(restored?.viewport ?? null);

  // Load authorized diagrams & portfolio metadata
  useEffect(() => {
    let active = true;
    Promise.all([request<DiagramMetaDto[]>('/api/v1/diagrams', user), portfolioApi.getOverview(user)])
      .then(([list, overview]) => {
        if (!active) return;
        const publishedOnly = list.filter((d) => Boolean(d.activeRelease));
        setDiagrams(publishedOnly);
        const targetId =
          diagramId && publishedOnly.some((d) => d.id === diagramId)
            ? diagramId
            : (publishedOnly[0]?.id ?? '');
        if (targetId !== diagramId) {
          setDiagramId(targetId);
          setReleaseId('');
        }
        const meta = overview.domains.find((d) => d.diagramId === targetId) ?? null;
        setDomainMeta(meta);
      })
      .catch((err: Error) => {
        if (active) setError(err.message);
      });
    return () => {
      active = false;
    };
  }, [user, diagramId]);

  // Load exact published release (strictly read-only published endpoint!)
  useEffect(() => {
    if (!diagramId) return;
    let active = true;
    setLoading(true);
    setError('');
    const endpoint = releaseId
      ? `/api/v1/diagrams/${diagramId}/releases/${releaseId}`
      : `/api/v1/diagrams/${diagramId}/published`;
    Promise.all([
      request<DiagramVersionDto>(endpoint, user),
      request<ReleaseItemDto[]>(`/api/v1/diagrams/${diagramId}/releases`, user),
    ])
      .then(([ver, hist]) => {
        if (!active) return;
        setVersion(ver);
        setReleases(hist);
        if (ver.releaseId && !releaseId) {
          setReleaseId(ver.releaseId);
        }
        // Recheck authorization on restored selection: clear if object is not in authorized release
        setSelectedNodeId((prev) => {
          if (prev && ver.graph.nodes.some((n) => n.objectId === prev)) return prev;
          setInspectorOpen(false);
          return '';
        });
        const vp = pendingViewportRef.current;
        if (vp) {
          pendingViewportRef.current = null;
          requestAnimationFrame(() => canvasRef.current?.setViewport(vp));
        }
      })
      .catch((err: Error) => {
        if (active) {
          setVersion(null);
          setError(err.message);
        }
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [diagramId, releaseId, user]);

  // Fetch optional Technical Debt diagram overlay strictly when toggled ON (GOV-TD-003)
  useEffect(() => {
    if (!debtOverlayOn || !user || !version?.graph.nodes.length) {
      setDebtBadges(new Map());
      setDebtOverlayStale(false);
      return;
    }
    let active = true;
    const objectIds = version.graph.nodes.map((n) => n.objectId);
    jiraIntegrationApi
      .getOverlay(user, objectIds)
      .then((res) => {
        if (!active) return;
        if (!res.enabled) {
          setDebtBadges(new Map());
          setDebtOverlayStale(false);
          return;
        }
        setDebtOverlayStale(res.isStale);
        setDebtBadges(new Map(res.badges.map((b) => [b.objectId, b])));
      })
      .catch(() => {
        if (active) {
          setDebtBadges(new Map());
          setDebtOverlayStale(false);
        }
      });
    return () => {
      active = false;
    };
  }, [debtOverlayOn, user, version]);

  // Fetch optional Live Status overlay strictly when user opts in (OFF by default, AC-016)
  const refreshLiveStatus = useCallback(() => {
    if (!liveStatusOn || !user || !version?.graph.nodes.length) {
      setLiveSnapshot(null);
      setLiveByObject(new Map());
      return () => {};
    }
    let active = true;
    const objectIds = version.graph.nodes.map((n) => n.objectId);
    liveStatusApi
      .getSnapshot(user, { objectIds, scenario: liveScenario })
      .then((res) => {
        if (!active) return;
        setLiveSnapshot(res);
        setLiveByObject(new Map(res.items.map((item) => [item.objectId, item])));
      })
      .catch(() => {
        if (active) {
          setLiveSnapshot(null);
          setLiveByObject(new Map());
        }
      });
    return () => {
      active = false;
    };
  }, [liveStatusOn, liveScenario, user, version]);

  useEffect(() => refreshLiveStatus(), [refreshLiveStatus]);

  const currentDiagram = diagrams.find((d) => d.id === diagramId) ?? null;
  const tl = messages.liveStatus;

  const graphNodes = useMemo<GraphNodeInput[]>(
    () =>
      (version?.graph.nodes ?? []).map((n) => {
        const badge = debtOverlayOn ? debtBadges.get(n.objectId) : undefined;
        const live = liveStatusOn && liveSnapshot?.enabled ? liveByObject.get(n.objectId) : undefined;
        return {
          id: n.objectId,
          x: n.x,
          y: n.y,
          title: n.title,
          objectKey: n.key,
          category: n.category,
          debtCount: badge?.activeDebtCount,
          debtSeverity: badge?.highestSeverity,
          debtStale: badge?.isStale,
          liveStatus: live?.normalizedStatus,
          liveStatusLabel: live ? getLiveStatusLabel(live.normalizedStatus, tl) : undefined,
          liveStatusStale: live?.isStale,
          liveStatusTooltip: live ? buildLiveStatusTooltip(live, tl) : undefined,
        };
      }),
    [version, debtOverlayOn, debtBadges, liveStatusOn, liveSnapshot?.enabled, liveByObject, tl],
  );

  const graphEdges = useMemo<GraphEdgeInput[]>(
    () =>
      (version?.graph.edges ?? []).map((e) => ({
        id: e.relationshipId,
        source: e.sourceId,
        target: e.targetId,
        label: e.type,
        protocol: e.protocol,
        category: e.category,
        style: e.style,
      })),
    [version],
  );

  const selectedNode = useMemo(
    () => graphNodes.find((n) => n.id === selectedNodeId) ?? null,
    [graphNodes, selectedNodeId],
  );

  const buildCurrentReturnToken = useCallback(
    () =>
      saveGraphReturnState({
        route: '/diagram',
        user,
        diagramId,
        releaseId: version?.releaseId ?? releaseId,
        selectedObjectId: selectedNodeId,
        selectedEdgeId,
        viewport: canvasRef.current?.getViewport() ?? null,
        flowFilter,
        findTerm,
        inspectorOpen,
        mode: 'published',
      }),
    [
      user,
      diagramId,
      version?.releaseId,
      releaseId,
      selectedNodeId,
      selectedEdgeId,
      flowFilter,
      findTerm,
      inspectorOpen,
    ],
  );

  const handleOpenDetailedView = useCallback(
    (objectId: string) => {
      const token = buildCurrentReturnToken();
      location.assign(
        `/object-detail?id=${encodeURIComponent(objectId)}&user=${encodeURIComponent(user)}&returnToken=${encodeURIComponent(token)}`,
      );
    },
    [buildCurrentReturnToken, user],
  );

  const handleExploreDependencies = useCallback(
    (objectId: string) => {
      const token = buildCurrentReturnToken();
      location.assign(
        `/dependency-explorer?focus=${encodeURIComponent(objectId)}&user=${encodeURIComponent(user)}&returnToken=${encodeURIComponent(token)}`,
      );
    },
    [buildCurrentReturnToken, user],
  );

  const handleOpenSourceDiagram = useCallback((nextDiagramId: string, nextReleaseId: string) => {
    setDiagramId(nextDiagramId);
    setReleaseId(nextReleaseId);
    setInspectorOpen(false);
  }, []);

  return (
    <div ref={returnFocusRef} tabIndex={-1} data-testid="published-architecture-view">
      <section className="ash-hero">
        <div>
          <span className="eyebrow">
            {s.publishedViewEyebrow}
            {domainMeta?.workspaceKey ? ` · ${domainMeta.workspaceKey}` : ''}
          </span>
          <h1 data-testid="published-diagram-title">{currentDiagram?.title ?? s.navEnterpriseArch}</h1>
          {domainMeta?.description && <p>{domainMeta.description}</p>}
          <div className="ash-meta-strip">
            {version && (
              <span className="ash-badge ash-badge-ok" data-testid="published-release-badge">
                {tb.published} · v{version.version}
              </span>
            )}
            <span className="ash-badge">
              {graphNodes.length} {s.nodesLabel} · {graphEdges.length} {s.edgesLabel}
            </span>
            {domainMeta?.rto && (
              <span className="ash-badge" data-testid="published-rto-badge">
                {s.rtoLabel} {domainMeta.rto}
              </span>
            )}
            {releases.length > 1 && (
              <select
                aria-label={tb.history}
                data-testid="published-release-select"
                value={releaseId}
                onChange={(e) => setReleaseId(e.target.value)}
              >
                {releases.map((r) => (
                  <option key={r.id} value={r.id}>
                    {tm.release} v{r.version} ({new Date(r.publishedAt).toISOString().slice(0, 10)})
                  </option>
                ))}
              </select>
            )}
          </div>
        </div>

        <div className="inline-row">
          <fieldset className="ash-segmented" aria-label="Operating mode">
            <button
              type="button"
              aria-pressed={!liveStatusOn}
              onClick={() => setLiveStatusOn(false)}
              data-testid="mode-architecture-btn"
            >
              {s.modeArchitecture}
            </button>
            <button type="button" aria-pressed={false} disabled title={s.milestoneUpcomingCopy}>
              {s.modeSimulation}
            </button>
            <button
              type="button"
              aria-pressed={liveStatusOn}
              onClick={() => setLiveStatusOn(true)}
              data-testid="mode-live-status-btn"
            >
              {s.modeLiveStatus}
            </button>
          </fieldset>

          <button
            type="button"
            aria-pressed={debtOverlayOn}
            className={debtOverlayOn ? 'btn-primary' : undefined}
            onClick={() => setDebtOverlayOn((prev) => !prev)}
            data-testid="debt-overlay-toggle"
          >
            {debtOverlayOn && debtOverlayStale
              ? messages.jira.debtOverlayStale
              : messages.jira.debtOverlayToggle}
          </button>

          {selectedNodeId && !inspectorOpen && (
            <button type="button" onClick={() => setInspectorOpen(true)} data-testid="reopen-inspector-btn">
              {s.openDetails}
            </button>
          )}

          {currentDiagram?.canEdit && (
            <a
              href={`/builder?diagram=${encodeURIComponent(currentDiagram.id)}&mode=draft&user=${encodeURIComponent(user)}`}
              className="btn-primary ash-btn-link"
              data-testid="published-edit-diagram-btn"
            >
              {s.editDiagram}
            </a>
          )}
        </div>
      </section>

      {liveStatusOn && liveSnapshot && (
        <section
          className={`banner ${!liveSnapshot.enabled || !liveSnapshot.adapterAvailable ? 'banner-warn' : 'banner-ok'}`}
          role="status"
          style={{
            display: 'flex',
            justifyContent: 'space-between',
            alignItems: 'center',
            flexWrap: 'wrap',
            gap: 10,
            marginBottom: 12,
          }}
          data-testid="live-status-overlay-banner"
        >
          <div>
            <strong>
              {!liveSnapshot.enabled
                ? tl.disabledBanner
                : !liveSnapshot.adapterAvailable
                  ? tl.outageBanner
                  : tl.activeOverlayBanner}
            </strong>
            <div style={{ fontSize: '0.78rem', marginTop: 2 }}>
              {liveSnapshot.sourceName} · {tl.fetchedAtLabel}:{' '}
              {new Date(liveSnapshot.fetchedAtUtc).toLocaleTimeString()}
            </div>
          </div>
          {liveSnapshot.enabled && (
            <div className="inline-row" style={{ gap: 8 }}>
              <select
                aria-label={tl.scenarioLabel}
                value={liveScenario}
                onChange={(e) => setLiveScenario(e.target.value as 'baseline' | 'all_stale' | 'outage')}
                data-testid="diagram-live-scenario-select"
              >
                <option value="baseline">{tl.scenarioBaseline}</option>
                <option value="all_stale">{tl.scenarioAllStale}</option>
                <option value="outage">{tl.scenarioOutage}</option>
              </select>
              <button
                type="button"
                onClick={() => refreshLiveStatus()}
                data-testid="diagram-live-refresh-btn"
              >
                {tl.refreshBtn}
              </button>
            </div>
          )}
        </section>
      )}

      {error && (
        <p className="banner banner-error" role="alert">
          {error}
        </p>
      )}
      {loading && !version && <p className="muted">{messages.common.loading}</p>}

      {version && (
        <TopologyCanvas
          ref={canvasRef}
          nodes={graphNodes}
          edges={graphEdges}
          zones={version.graph.zones ?? []}
          selectedNodeId={selectedNodeId}
          selectedEdgeId={selectedEdgeId}
          flowFilter={flowFilter}
          onFlowFilterChange={setFlowFilter}
          findTerm={findTerm}
          onFindTermChange={setFindTerm}
          motion={motion}
          onToggleMotion={() => setMotion((prev) => !prev)}
          canvasTestId="published-topology-canvas"
          onNodeSelect={(nodeId) => {
            setSelectedNodeId(nodeId);
            setSelectedEdgeId('');
            setInspectorOpen(true);
          }}
          onEdgeSelect={(edgeId) => {
            setSelectedEdgeId(edgeId);
          }}
          inspector={
            <ObjectInspector
              open={inspectorOpen}
              user={user}
              objectId={selectedNodeId}
              fallbackTitle={selectedNode?.title}
              fallbackKey={selectedNode?.objectKey}
              fallbackCategory={selectedNode?.category}
              onClose={() => setInspectorOpen(false)}
              onOpenDetailedView={handleOpenDetailedView}
              onExploreDependencies={handleExploreDependencies}
              onOpenSourceDiagram={handleOpenSourceDiagram}
              onSelectObject={(nextId) => {
                if (graphNodes.some((n) => n.id === nextId)) {
                  setSelectedNodeId(nextId);
                  canvasRef.current?.focusNode(nextId);
                } else {
                  handleOpenDetailedView(nextId);
                }
              }}
              returnFocusRef={returnFocusRef}
            />
          }
        />
      )}
    </div>
  );
}
