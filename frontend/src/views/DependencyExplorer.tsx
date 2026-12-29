import { ReactFlowProvider } from '@xyflow/react';
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { catalogApi, enterpriseMapApi } from '../api/client';
import type {
  DevIdentitySummary,
  EnterpriseMapEdgeDto,
  EnterpriseMapNodeDto,
  RelationshipTypeDto,
} from '../api/types';
import { AppShell } from '../components/AppShell';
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

type Direction = 'both' | 'upstream' | 'downstream';

function layoutDependencyNodes(
  nodes: EnterpriseMapNodeDto[],
  edges: EnterpriseMapEdgeDto[],
  focusId: string,
): Map<string, { x: number; y: number }> {
  const positions = new Map<string, { x: number; y: number }>();
  if (nodes.length === 0) return positions;

  const incoming = new Map<string, string[]>();
  const outgoing = new Map<string, string[]>();
  for (const n of nodes) {
    incoming.set(n.objectId, []);
    outgoing.set(n.objectId, []);
  }
  for (const e of edges) {
    incoming.get(e.targetObjectId)?.push(e.sourceObjectId);
    outgoing.get(e.sourceObjectId)?.push(e.targetObjectId);
  }

  const rank = new Map<string, number>();
  if (focusId && incoming.has(focusId)) {
    rank.set(focusId, 0);
    const upQ: [string, number][] = [[focusId, 0]];
    while (upQ.length > 0) {
      const next = upQ.shift();
      if (!next) break;
      const [id, r] = next;
      for (const prev of incoming.get(id) ?? []) {
        if (!rank.has(prev)) {
          rank.set(prev, r - 1);
          upQ.push([prev, r - 1]);
        }
      }
    }
    const downQ: [string, number][] = [[focusId, 0]];
    while (downQ.length > 0) {
      const next = downQ.shift();
      if (!next) break;
      const [id, r] = next;
      for (const tgt of outgoing.get(id) ?? []) {
        if (!rank.has(tgt)) {
          rank.set(tgt, r + 1);
          downQ.push([tgt, r + 1]);
        }
      }
    }
  }

  const cols = new Map<number, EnterpriseMapNodeDto[]>();
  for (const n of nodes) {
    const c = rank.get(n.objectId) ?? 0;
    const arr = cols.get(c) ?? [];
    arr.push(n);
    cols.set(c, arr);
  }

  const sorted = [...cols.keys()].sort((a, b) => a - b);
  sorted.forEach((col, colIdx) => {
    const list = cols.get(col) ?? [];
    list.forEach((item, rowIdx) => {
      positions.set(item.objectId, { x: 40 + colIdx * 360, y: 40 + rowIdx * 124 });
    });
  });

  return positions;
}

export default function DependencyExplorer() {
  const { messages } = useLocale();
  const tm = messages.map;
  const tc = messages.common;
  const params = useMemo(() => new URLSearchParams(location.search), []);
  const restoreToken = params.get('restore') ?? '';
  const returnToken = params.get('returnToken') ?? '';
  const restored = useMemo(() => readGraphReturnState(restoreToken), [restoreToken]);
  const returnTarget = useMemo(() => readGraphReturnState(returnToken), [returnToken]);

  const initialFocus = restored?.focusObjectId || params.get('focus') || '';
  const initialUserParam = restored?.user || params.get('user') || '';

  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');
  const [error, setError] = useState('');

  useEffect(() => {
    document.title = `${tm.explorerTitle} — ${tc.appTitle}`;
  }, [tm.explorerTitle, tc.appTitle]);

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

  return (
    <AppShell
      activePath="/dependency-explorer"
      breadcrumb={tm.explorerTitle}
      skipToId="dependency-explorer-main"
      skipLabel={tm.explorerTitle}
      identities={identities}
      user={user}
      onUserChange={(next) => {
        clearGraphReturnStates();
        setUser(next);
      }}
      extraTopControls={
        returnTarget ? (
          <a href={buildReturnHref(returnToken, returnTarget)} className="pill" data-testid="dep-back-link">
            ← {tc.back}
          </a>
        ) : (
          <a href={`/enterprise-map?user=${encodeURIComponent(user)}`} className="pill">
            ← {tm.title}
          </a>
        )
      }
    >
      <main id="dependency-explorer-main" tabIndex={-1}>
        {error && (
          <p className="banner banner-error" role="alert">
            {error}
          </p>
        )}
        {user && (
          <ReactFlowProvider key={user}>
            <DependencyExplorerWorkspace user={user} initialFocus={initialFocus} restored={restored} />
          </ReactFlowProvider>
        )}
      </main>
    </AppShell>
  );
}

function DependencyExplorerWorkspace({
  user,
  initialFocus,
  restored,
}: {
  user: string;
  initialFocus: string;
  restored: ReturnType<typeof readGraphReturnState>;
}) {
  const { messages } = useLocale();
  const s = messages.shell;
  const tm = messages.map;

  const [publishedOptions, setPublishedOptions] = useState<EnterpriseMapNodeDto[]>([]);
  const [relTypes, setRelTypes] = useState<RelationshipTypeDto[]>([]);
  const [focusId, setFocusId] = useState(initialFocus);
  const [direction, setDirection] = useState<Direction>(restored?.direction ?? 'both');
  const [depth, setDepth] = useState<number>(restored?.depth ?? 1);
  const [relType, setRelType] = useState<string>(restored?.relationshipType ?? '');

  const [nodes, setNodes] = useState<EnterpriseMapNodeDto[]>([]);
  const [edges, setEdges] = useState<EnterpriseMapEdgeDto[]>([]);
  const [expandedBranches, setExpandedBranches] = useState<Record<string, string[]>>({});
  const [truncated, setTruncated] = useState(false);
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

  const canvasRef = useRef<GraphViewportHandle>(null);
  const returnFocusRef = useRef<HTMLDivElement>(null);
  const pendingViewportRef = useRef(restored?.viewport ?? null);

  // Load authorized published objects for focus selector & relationship types
  useEffect(() => {
    let active = true;
    Promise.all([enterpriseMapApi.getOverview(user, { limit: 200 }), catalogApi.listRelationshipTypes(user)])
      .then(([overview, types]) => {
        if (!active) return;
        setPublishedOptions(overview.nodes);
        setRelTypes(types);
        setFocusId((current) => {
          if (current && overview.nodes.some((n) => n.objectId === current)) return current;
          const shared = overview.nodes.find((n) => n.objectKey === 'SVC-AUTH-TOKEN');
          return shared?.objectId ?? overview.nodes[0]?.objectId ?? '';
        });
      })
      .catch((err: Error) => {
        if (active) setError(err.message);
      });
    return () => {
      active = false;
    };
  }, [user]);

  // Load server-authorized bounded dependency subgraph
  useEffect(() => {
    if (!focusId) return;
    let active = true;
    setLoading(true);
    setError('');
    setExpandedBranches({});
    enterpriseMapApi
      .getDependencies(user, focusId, {
        direction,
        depth,
        relationshipType: relType || undefined,
      })
      .then((res) => {
        if (!active) return;
        setNodes(res.nodes);
        setEdges(res.edges);
        setTruncated(res.truncated);
        setSelectedNodeId((prev) => (prev && res.nodes.some((n) => n.objectId === prev) ? prev : focusId));
        const vp = pendingViewportRef.current;
        if (vp) {
          pendingViewportRef.current = null;
          requestAnimationFrame(() => canvasRef.current?.setViewport(vp));
        }
      })
      .catch((err: Error) => {
        if (active) {
          setNodes([]);
          setEdges([]);
          setError(err.message);
        }
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [user, focusId, direction, depth, relType]);

  const handleExpandBranch = useCallback(
    async (branchRootId: string, branchDirection: 'upstream' | 'downstream') => {
      setError('');
      try {
        const res = await enterpriseMapApi.getDependencies(user, branchRootId, {
          direction: branchDirection,
          depth: 1,
          relationshipType: relType || undefined,
          excludeObjectIds: nodes.map((n) => n.objectId),
        });
        const existingIds = new Set(nodes.map((n) => n.objectId));
        const addedIds: string[] = [];
        const mergedNodes = [...nodes];
        for (const incomingNode of res.nodes) {
          if (!existingIds.has(incomingNode.objectId)) {
            mergedNodes.push(incomingNode);
            addedIds.push(incomingNode.objectId);
          } else {
            const idx = mergedNodes.findIndex((n) => n.objectId === incomingNode.objectId);
            if (idx >= 0) mergedNodes[idx] = incomingNode;
          }
        }
        const edgeMap = new Map(edges.map((e) => [e.relationshipId, e]));
        for (const e of res.edges) edgeMap.set(e.relationshipId, e);
        setNodes(mergedNodes);
        setEdges([...edgeMap.values()]);
        if (addedIds.length > 0) {
          setExpandedBranches((prev) => ({
            ...prev,
            [branchRootId]: [...(prev[branchRootId] ?? []), ...addedIds],
          }));
        }
      } catch (err) {
        setError(err instanceof Error ? err.message : String(err));
      }
    },
    [user, relType, nodes, edges],
  );

  const handleCollapseBranch = useCallback(
    (branchRootId: string) => {
      const toRemove = new Set(expandedBranches[branchRootId] ?? []);
      if (toRemove.size === 0) return;
      toRemove.delete(focusId);
      setNodes((prev) => prev.filter((n) => !toRemove.has(n.objectId)));
      setEdges((prev) =>
        prev.filter((e) => !toRemove.has(e.sourceObjectId) && !toRemove.has(e.targetObjectId)),
      );
      setExpandedBranches((prev) => {
        const next = { ...prev };
        delete next[branchRootId];
        return next;
      });
    },
    [expandedBranches, focusId],
  );

  const positions = useMemo(() => layoutDependencyNodes(nodes, edges, focusId), [nodes, edges, focusId]);

  const graphNodes = useMemo<GraphNodeInput[]>(
    () =>
      nodes.map((n) => {
        const pos = positions.get(n.objectId) ?? { x: 40, y: 40 };
        const badges: string[] = [];
        if (n.objectId === focusId) badges.push(tm.focusBadge);
        badges.push(
          `${n.publishedDiagramCount} ${n.publishedDiagramCount === 1 ? tm.diagramCountSingle : tm.diagramsCount}`,
        );
        if (n.isReusedViaGrant) badges.push(tm.reusedViaGrant);
        badges.push(`↑${n.upstreamCount} · ↓${n.downstreamCount}`);
        return {
          id: n.objectId,
          x: pos.x,
          y: pos.y,
          title: n.title,
          objectKey: n.objectKey,
          objectTypeKey: n.objectTypeKey,
          category: n.category,
          isFocused: n.objectId === focusId,
          isReusedViaGrant: n.isReusedViaGrant,
          badges,
        };
      }),
    [nodes, positions, focusId, tm],
  );

  const graphEdges = useMemo<GraphEdgeInput[]>(
    () =>
      edges.map((e) => ({
        id: e.relationshipId,
        source: e.sourceObjectId,
        target: e.targetObjectId,
        label: e.relationshipTypeName,
        protocol: e.protocol,
        category: e.category,
        style: e.style,
      })),
    [edges],
  );

  const distinctSourceDiagrams = useMemo(() => {
    const map = new Map<string, string>();
    for (const e of edges) {
      for (const p of e.provenance) map.set(p.diagramId, p.diagramTitle);
    }
    return map.size;
  }, [edges]);

  const nodeById = useMemo(() => new Map(nodes.map((n) => [n.objectId, n])), [nodes]);
  const selectedDto = nodeById.get(selectedNodeId) ?? null;

  const buildReturnToken = useCallback(
    () =>
      saveGraphReturnState({
        route: '/dependency-explorer',
        user,
        focusObjectId: focusId,
        direction,
        depth,
        relationshipType: relType,
        selectedObjectId: selectedNodeId,
        selectedEdgeId,
        viewport: canvasRef.current?.getViewport() ?? null,
        flowFilter,
        findTerm,
        inspectorOpen,
      }),
    [
      user,
      focusId,
      direction,
      depth,
      relType,
      selectedNodeId,
      selectedEdgeId,
      flowFilter,
      findTerm,
      inspectorOpen,
    ],
  );

  const openPublishedSource = useCallback(
    (diagramId: string, releaseId: string) => {
      const token = buildReturnToken();
      location.assign(
        `/diagram?id=${encodeURIComponent(diagramId)}&release=${encodeURIComponent(releaseId)}&user=${encodeURIComponent(user)}&returnTo=${encodeURIComponent(token)}`,
      );
    },
    [buildReturnToken, user],
  );

  const openDetailedView = useCallback(
    (objectId: string) => {
      const token = buildReturnToken();
      location.assign(
        `/object-detail?id=${encodeURIComponent(objectId)}&user=${encodeURIComponent(user)}&returnToken=${encodeURIComponent(token)}`,
      );
    },
    [buildReturnToken, user],
  );

  return (
    <div ref={returnFocusRef} tabIndex={-1} data-testid="dependency-explorer-view">
      <section className="ash-hero">
        <div>
          <span className="eyebrow">{tm.architecturePill}</span>
          <h1>{tm.explorerTitle}</h1>
        </div>
        <div className="inline-row">
          <label className="inline-row" style={{ gap: 6 }}>
            <span className="muted">{tm.focusBadge}</span>
            <select
              aria-label={tm.focusBadge}
              data-testid="dep-focus-select"
              value={focusId}
              onChange={(e) => setFocusId(e.target.value)}
            >
              {publishedOptions.map((opt) => (
                <option key={opt.objectId} value={opt.objectId}>
                  {opt.title} ({opt.objectKey})
                </option>
              ))}
            </select>
          </label>

          <fieldset className="ash-segmented" aria-label={tm.directionLabel}>
            {(['both', 'upstream', 'downstream'] as const).map((dir) => (
              <button
                key={dir}
                type="button"
                aria-pressed={direction === dir}
                data-testid={`dep-dir-${dir}`}
                onClick={() => setDirection(dir)}
              >
                {dir === 'both'
                  ? tm.directionBoth
                  : dir === 'upstream'
                    ? tm.directionUpstream
                    : tm.directionDownstream}
              </button>
            ))}
          </fieldset>

          <select
            aria-label={tm.relationshipType}
            data-testid="dep-reltype-select"
            value={relType}
            onChange={(e) => setRelType(e.target.value)}
          >
            <option value="">{tm.relationshipAll}</option>
            {relTypes.map((rt) => (
              <option key={rt.id} value={rt.key}>
                {rt.name}
              </option>
            ))}
          </select>

          <select
            aria-label={tm.depthLabel}
            data-testid="dep-depth-select"
            value={depth}
            onChange={(e) => setDepth(Number(e.target.value))}
          >
            {[1, 2, 3, 4].map((d) => (
              <option key={d} value={d}>
                {d} {d === 1 ? tm.hop : tm.hops}
              </option>
            ))}
          </select>
        </div>
      </section>

      {error && (
        <p className="banner banner-error" role="alert">
          {error}
        </p>
      )}
      {truncated && (
        <p className="banner banner-ok" role="status">
          {tm.truncatedNotice}
        </p>
      )}

      <section className="ash-kpi-grid" style={{ gridTemplateColumns: 'repeat(3, minmax(0, 1fr))' }}>
        <div className="ash-stat">
          <div className="ash-stat-label">{s.connectedInView}</div>
          <div className="ash-stat-value" data-testid="dep-kpi-nodes">
            {nodes.length}
          </div>
        </div>
        <div className="ash-stat">
          <div className="ash-stat-label">{s.relationshipsInView}</div>
          <div className="ash-stat-value" data-testid="dep-kpi-edges">
            {edges.length}
          </div>
        </div>
        <div className="ash-stat">
          <div className="ash-stat-label">{s.sourceDiagramsCount}</div>
          <div className="ash-stat-value" data-testid="dep-kpi-sources">
            {distinctSourceDiagrams}
          </div>
        </div>
      </section>

      {loading && nodes.length === 0 ? (
        <p className="muted">{messages.common.loading}</p>
      ) : (
        <TopologyCanvas
          ref={canvasRef}
          nodes={graphNodes}
          edges={graphEdges}
          selectedNodeId={selectedNodeId}
          selectedEdgeId={selectedEdgeId}
          flowFilter={flowFilter}
          onFlowFilterChange={setFlowFilter}
          findTerm={findTerm}
          onFindTermChange={setFindTerm}
          motion={motion}
          onToggleMotion={() => setMotion((prev) => !prev)}
          canvasTestId="dependency-explorer-canvas"
          onNodeSelect={(id) => {
            setSelectedNodeId(id);
            setSelectedEdgeId('');
            setInspectorOpen(true);
          }}
          onEdgeSelect={(id) => setSelectedEdgeId(id)}
          headerExtra={
            selectedDto ? (
              <div className="inline-row">
                {selectedDto.hasMoreUpstream && (
                  <button
                    type="button"
                    data-testid="dep-expand-upstream"
                    onClick={() => void handleExpandBranch(selectedDto.objectId, 'upstream')}
                  >
                    + {tm.expandUpstream}
                  </button>
                )}
                {selectedDto.hasMoreDownstream && (
                  <button
                    type="button"
                    data-testid="dep-expand-downstream"
                    onClick={() => void handleExpandBranch(selectedDto.objectId, 'downstream')}
                  >
                    + {tm.expandDownstream}
                  </button>
                )}
                {(expandedBranches[selectedDto.objectId]?.length ?? 0) > 0 && (
                  <button
                    type="button"
                    data-testid="dep-collapse-branch"
                    onClick={() => handleCollapseBranch(selectedDto.objectId)}
                  >
                    − {tm.collapseBranch}
                  </button>
                )}
                {selectedDto.objectId !== focusId && (
                  <button type="button" onClick={() => setFocusId(selectedDto.objectId)}>
                    {tm.exploreDependencies}
                  </button>
                )}
              </div>
            ) : undefined
          }
          inspector={
            <ObjectInspector
              open={inspectorOpen}
              user={user}
              objectId={selectedNodeId}
              fallbackTitle={selectedDto?.title}
              fallbackKey={selectedDto?.objectKey}
              fallbackCategory={selectedDto?.category}
              onClose={() => setInspectorOpen(false)}
              onOpenDetailedView={openDetailedView}
              onExploreDependencies={(id) => setFocusId(id)}
              onOpenSourceDiagram={openPublishedSource}
              returnFocusRef={returnFocusRef}
            />
          }
        />
      )}

      <section className="panel" style={{ marginTop: 16 }} aria-label={s.relationshipsSourcesTable}>
        <div className="panel-header" style={{ marginBottom: 10 }}>
          <h2>
            {s.relationshipsSourcesTable} ({edges.length})
          </h2>
        </div>
        <div className="ash-table-wrap">
          <table className="ash-table" data-testid="dep-provenance-table">
            <thead>
              <tr>
                <th>{s.fromColumn}</th>
                <th>{s.relationshipColumn}</th>
                <th>{s.toColumn}</th>
                <th>{s.sourceDiagramsColumn}</th>
              </tr>
            </thead>
            <tbody>
              {edges.map((edge) => {
                const src = nodeById.get(edge.sourceObjectId);
                const tgt = nodeById.get(edge.targetObjectId);
                return (
                  <tr key={edge.relationshipId}>
                    <td>
                      <button
                        type="button"
                        className="ash-crumb-chip"
                        onClick={() => setFocusId(edge.sourceObjectId)}
                      >
                        {src?.title ?? edge.sourceObjectId}
                      </button>
                    </td>
                    <td>
                      <strong>{edge.relationshipTypeName}</strong>
                      {edge.protocol && <div className="obj-key">{edge.protocol}</div>}
                    </td>
                    <td>
                      <button
                        type="button"
                        className="ash-crumb-chip"
                        onClick={() => setFocusId(edge.targetObjectId)}
                      >
                        {tgt?.title ?? edge.targetObjectId}
                      </button>
                    </td>
                    <td>
                      <div className="inline-row">
                        {edge.provenance.map((prov) => (
                          <button
                            key={`${prov.diagramId}-${prov.releaseId}`}
                            type="button"
                            className="ash-badge"
                            data-testid={`prov-source-${prov.diagramId}`}
                            onClick={() => openPublishedSource(prov.diagramId, prov.releaseId)}
                          >
                            {prov.diagramTitle} · v{prov.releaseVersion}
                          </button>
                        ))}
                      </div>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
