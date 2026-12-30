import {
  Background,
  Controls,
  Handle,
  MiniMap,
  Position,
  ReactFlow,
  ReactFlowProvider,
  useReactFlow,
  type Edge,
  type Node,
  type NodeProps,
  type Viewport,
} from '@xyflow/react';
import { memo, useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { catalogApi, enterpriseMapApi } from './api/client';
import type {
  DevIdentitySummary,
  EnterpriseDomainMapDto,
  EnterpriseMapEdgeDto,
  EnterpriseMapNodeDto,
  EnterpriseMapSearchHitDto,
  RelationshipTypeDto,
  WorkspaceDto,
} from './api/types';
import { AppShell } from './components/AppShell';
import { DomainMapBoard } from './graph/DomainMapBoard';
import { normalizeFlowCategory } from './graph/flowCategories';
import { FlowMarkerDefs, LogicalFlowEdge } from './graph/LogicalFlowEdge';
import { saveGraphReturnState } from './graph/navigationState';
import { TopologyIcon } from './graph/TopologyIcons';
import { useLocale } from './i18n/locales';
import { safeUuid } from './utils/safeUuid';
import { useTheme } from './theme';
import '@xyflow/react/dist/style.css';
import './graph/graph.css';
import './enterprise-map.css';

type Direction = 'both' | 'upstream' | 'downstream';
type MapMode = 'overview' | 'dependencies';

type EnterpriseNodeData = {
  title: string;
  objectKey: string;
  category: string;
  publishedDiagramCount: number;
  isReusedViaGrant: boolean;
  isFocused: boolean;
  upstreamCount: number;
  downstreamCount: number;
  diagramLabel: string;
  focusLabel: string;
  reusedViaGrantLabel: string;
};

type SavedMapState = {
  user: string;
  mode: MapMode;
  focusObjectId: string;
  direction: Direction;
  depth: number;
  selectedNodeId: string;
  selectedEdgeId: string;
  search: string;
  workspaceId: string;
  categories: string[];
  relationshipType: string;
  viewport: Viewport | null;
};

const RETURN_STORAGE_PREFIX = 'ie:map-return:';

const COLORS: Record<string, string> = {
  access: '#0A64C8',
  api: '#0050A1',
  data: '#A15C0B',
  auth: '#6145A3',
  events: '#087B83',
};

const EnterpriseNode = memo(function EnterpriseNode({ data }: NodeProps<Node<EnterpriseNodeData>>) {
  const borderColor = COLORS[data.category] ?? '#0A64C8';
  return (
    <div className={`emap-node${data.isFocused ? ' emap-node-focused' : ''}`} style={{ borderColor }}>
      <Handle type="target" position={Position.Left} />
      <div className="inline-row" style={{ gap: 7, alignItems: 'center' }}>
        <TopologyIcon category={data.category} objectKey={data.objectKey} size={15} />
        <span className="emap-node-title">{data.title}</span>
      </div>
      <span className="emap-node-key">{data.objectKey}</span>
      <div className="emap-node-meta">
        {data.isFocused && <span className="emap-node-badge emap-node-badge-focus">{data.focusLabel}</span>}
        <span className="emap-node-badge">
          {data.publishedDiagramCount} {data.diagramLabel}
        </span>
        {data.isReusedViaGrant && (
          <span className="emap-node-badge emap-node-badge-grant">{data.reusedViaGrantLabel}</span>
        )}
        <span className="emap-node-badge">
          ↑{data.upstreamCount} · ↓{data.downstreamCount}
        </span>
      </div>
      <Handle type="source" position={Position.Right} />
    </div>
  );
});

const NODE_TYPES = { enterprise: EnterpriseNode };
const EDGE_TYPES = { logicalFlow: LogicalFlowEdge };

function computeLayeredPositions(
  nodes: EnterpriseMapNodeDto[],
  edges: EnterpriseMapEdgeDto[],
  focusObjectId: string,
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
  if (focusObjectId && incoming.has(focusObjectId)) {
    rank.set(focusObjectId, 0);
    const upQueue: [string, number][] = [[focusObjectId, 0]];
    while (upQueue.length > 0) {
      const current = upQueue.shift();
      if (!current) break;
      const [id, r] = current;
      for (const prev of incoming.get(id) ?? []) {
        if (!rank.has(prev)) {
          rank.set(prev, r - 1);
          upQueue.push([prev, r - 1]);
        }
      }
    }
    const downQueue: [string, number][] = [[focusObjectId, 0]];
    while (downQueue.length > 0) {
      const current = downQueue.shift();
      if (!current) break;
      const [id, r] = current;
      for (const next of outgoing.get(id) ?? []) {
        if (!rank.has(next)) {
          rank.set(next, r + 1);
          downQueue.push([next, r + 1]);
        }
      }
    }
  } else {
    const roots = nodes.filter((n) => (incoming.get(n.objectId)?.length ?? 0) === 0);
    const queue: [string, number][] = (roots.length > 0 ? roots : [nodes[0]]).map((n) => [n.objectId, 0]);
    for (const [id, r] of queue) rank.set(id, r);
    while (queue.length > 0) {
      const current = queue.shift();
      if (!current) break;
      const [id, r] = current;
      for (const next of outgoing.get(id) ?? []) {
        if (!rank.has(next)) {
          rank.set(next, r + 1);
          queue.push([next, r + 1]);
        }
      }
    }
  }

  const buckets = new Map<number, EnterpriseMapNodeDto[]>();
  for (const n of nodes) {
    const col = rank.get(n.objectId) ?? 0;
    const list = buckets.get(col) ?? [];
    list.push(n);
    buckets.set(col, list);
  }
  const sortedCols = [...buckets.keys()].sort((a, b) => a - b);
  sortedCols.forEach((col, colIndex) => {
    const items = buckets.get(col) ?? [];
    items.forEach((item, rowIndex) => {
      positions.set(item.objectId, { x: 40 + colIndex * 430, y: 40 + rowIndex * 145 });
    });
  });
  return positions;
}

function readRestoredState(): SavedMapState | null {
  const params = new URLSearchParams(location.search);
  const token = params.get('restore');
  if (!token) return null;
  try {
    const raw = sessionStorage.getItem(`${RETURN_STORAGE_PREFIX}${token}`);
    if (!raw) return null;
    return JSON.parse(raw) as SavedMapState;
  } catch {
    return null;
  }
}

function clearSavedReturnStates() {
  try {
    for (let i = sessionStorage.length - 1; i >= 0; i--) {
      const key = sessionStorage.key(i);
      if (key?.startsWith(RETURN_STORAGE_PREFIX)) {
        sessionStorage.removeItem(key);
      }
    }
  } catch {
    // Ignore storage unavailability in restricted contexts.
  }
}

export default function EnterpriseMap() {
  const { messages } = useLocale();
  const t = messages.map;
  const tc = messages.common;
  const [restored, setRestored] = useState<SavedMapState | null>(() => readRestoredState());
  const urlParams = useMemo(() => new URLSearchParams(location.search), []);
  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');
  const [error, setError] = useState('');

  useEffect(() => {
    document.title = `${t.title} — ${tc.appTitle}`;
  }, [t.title, tc.appTitle]);

  useEffect(() => {
    catalogApi
      .listDevIdentities()
      .then((items) => {
        setIdentities(items);
        const preferred = restored?.user || urlParams.get('user') || '';
        const match = items.find((item) => item.userId === preferred);
        setUser(match?.userId ?? items[0]?.userId ?? '');
      })
      .catch((err: Error) => setError(err.message));
  }, [restored, urlParams]);

  return (
    <AppShell
      activePath="/enterprise-map"
      breadcrumb={t.title}
      skipToId="enterprise-map-content"
      skipLabel={t.skipToMap}
      identities={identities}
      user={user}
      onUserChange={(nextUser) => {
        clearSavedReturnStates();
        setRestored(null);
        if (location.search) {
          history.replaceState(null, '', '/enterprise-map');
        }
        setUser(nextUser);
      }}
    >
      <div className="emap">
        <section className="ash-hero">
          <div>
            <span className="eyebrow">{t.architecturePill}</span>
            <h1>{t.title}</h1>
          </div>
        </section>
        {error && (
          <p className="banner banner-error" role="alert">
            {error}
          </p>
        )}
        {user && (
          <ReactFlowProvider key={user}>
            <EnterpriseMapWorkspace
              user={user}
              initialRestore={restored && restored.user === user ? restored : null}
            />
          </ReactFlowProvider>
        )}
      </div>
    </AppShell>
  );
}

function EnterpriseMapWorkspace({
  user,
  initialRestore,
}: {
  user: string;
  initialRestore: SavedMapState | null;
}) {
  const { messages } = useLocale();
  const { theme } = useTheme();
  const t = messages.map;
  const categoryList = useMemo(
    () =>
      [
        { key: 'access', label: t.catAccess },
        { key: 'api', label: t.catApi },
        { key: 'data', label: t.catData },
        { key: 'auth', label: t.catAuth },
        { key: 'events', label: t.catEvents },
      ] as const,
    [t.catAccess, t.catApi, t.catData, t.catAuth, t.catEvents],
  );
  const urlParams = useMemo(() => new URLSearchParams(location.search), []);
  const initialFocus = initialRestore?.focusObjectId ?? urlParams.get('focus') ?? '';
  const initialMode: MapMode = initialRestore?.mode ?? (initialFocus ? 'dependencies' : 'overview');

  const [workspaces, setWorkspaces] = useState<WorkspaceDto[]>([]);
  const [relationshipTypes, setRelationshipTypes] = useState<RelationshipTypeDto[]>([]);
  const [domainMap, setDomainMap] = useState<EnterpriseDomainMapDto | null>(null);
  const explicitGraphMode = Boolean(
    initialRestore ||
      initialFocus ||
      urlParams.get('mode') === 'dependencies' ||
      urlParams.get('view') === 'graph',
  );
  const [viewMode, setViewMode] = useState<'domains' | 'graph'>('graph');
  const [mode, setMode] = useState<MapMode>(initialMode);
  const [focusObjectId, setFocusObjectId] = useState<string>(initialFocus);
  const [direction, setDirection] = useState<Direction>(
    initialRestore?.direction ?? ((urlParams.get('direction') as Direction | null) || 'both'),
  );
  const [depth, setDepth] = useState<number>(initialRestore?.depth ?? 1);
  const [search, setSearch] = useState<string>(initialRestore?.search ?? '');
  const [searchHits, setSearchHits] = useState<EnterpriseMapSearchHitDto[]>([]);
  const [searchOpen, setSearchOpen] = useState(false);
  const [workspaceId, setWorkspaceId] = useState<string>(initialRestore?.workspaceId ?? '');
  const [categories, setCategories] = useState<string[]>(initialRestore?.categories ?? []);
  const [relationshipType, setRelationshipType] = useState<string>(initialRestore?.relationshipType ?? '');

  const [mapNodes, setMapNodes] = useState<EnterpriseMapNodeDto[]>([]);
  const [mapEdges, setMapEdges] = useState<EnterpriseMapEdgeDto[]>([]);
  const [positions, setPositions] = useState<Map<string, { x: number; y: number }>>(() => new Map());
  const [truncated, setTruncated] = useState(false);
  const [branchChildren, setBranchChildren] = useState<Record<string, string[]>>({});
  const [selectedNodeId, setSelectedNodeId] = useState<string>(initialRestore?.selectedNodeId ?? '');
  const [selectedEdgeId, setSelectedEdgeId] = useState<string>(initialRestore?.selectedEdgeId ?? '');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [motion, setMotion] = useState(() => !matchMedia('(prefers-reduced-motion: reduce)').matches);

  const searchRef = useRef<HTMLInputElement>(null);
  const pendingViewport = useRef<Viewport | null>(initialRestore?.viewport ?? null);
  const { fitView, getViewport, setViewport } = useReactFlow();
  const flowRef = useRef({ fitView, setViewport });
  flowRef.current = { fitView, setViewport };

  // Keyboard Ctrl+K / Cmd+K focuses published search.
  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault();
        searchRef.current?.focus();
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, []);

  useEffect(() => {
    const media = matchMedia('(prefers-reduced-motion: reduce)');
    const onChange = () => setMotion(!media.matches);
    media.addEventListener('change', onChange);
    return () => media.removeEventListener('change', onChange);
  }, []);

  useEffect(() => {
    let active = true;
    Promise.all([
      catalogApi.listWorkspaces(user),
      catalogApi.listRelationshipTypes(user),
      enterpriseMapApi.getDomainMap(user).catch(() => null),
    ])
      .then(([ws, rels, dm]) => {
        if (!active) return;
        setWorkspaces(ws);
        setRelationshipTypes(rels);
        if (dm && Array.isArray(dm.domains) && dm.domains.length > 0) {
          setDomainMap(dm);
          if (!explicitGraphMode) {
            setViewMode('domains');
          }
        } else {
          setDomainMap(null);
          setViewMode('graph');
        }
      })
      .catch((err: Error) => {
        if (active) setError(err.message);
      });
    return () => {
      active = false;
    };
  }, [user, explicitGraphMode]);

  // Fetch published search suggestions when typing in search box.
  useEffect(() => {
    if (!search.trim()) {
      setSearchHits([]);
      return;
    }
    let active = true;
    enterpriseMapApi
      .search(user, { q: search, workspaceId: workspaceId || undefined, categories })
      .then((hits) => {
        if (active) setSearchHits(hits);
      })
      .catch(() => {
        if (active) setSearchHits([]);
      });
    return () => {
      active = false;
    };
  }, [user, search, workspaceId, categories]);

  // Load Enterprise Map overview or Dependency Explorer graph strictly from published backend endpoints.
  useEffect(() => {
    let active = true;
    setBusy(true);
    setError('');
    setBranchChildren({});

    const loader =
      mode === 'dependencies' && focusObjectId
        ? enterpriseMapApi.getDependencies(user, focusObjectId, {
            direction,
            depth,
            categories,
            relationshipType: relationshipType || undefined,
          })
        : enterpriseMapApi.getOverview(user, {
            search: search.trim() || undefined,
            workspaceId: workspaceId || undefined,
            categories,
            relationshipType: relationshipType || undefined,
          });

    loader
      .then((res) => {
        if (!active) return;
        setMapNodes(res.nodes);
        setMapEdges(res.edges);
        setTruncated(res.truncated);
        setPositions(
          computeLayeredPositions(res.nodes, res.edges, mode === 'dependencies' ? focusObjectId : ''),
        );
        setSelectedNodeId((prev) =>
          prev && res.nodes.some((n) => n.objectId === prev)
            ? prev
            : mode === 'dependencies' && focusObjectId
              ? focusObjectId
              : '',
        );
        setSelectedEdgeId((prev) => (prev && res.edges.some((e) => e.relationshipId === prev) ? prev : ''));

        requestAnimationFrame(() => {
          if (pendingViewport.current) {
            const vp = pendingViewport.current;
            pendingViewport.current = null;
            void flowRef.current.setViewport(vp);
          } else if (res.nodes.length > 0) {
            void flowRef.current.fitView({ padding: 0.18 });
          }
        });
      })
      .catch((err: Error) => {
        if (!active) return;
        setError(err.message);
        setMapNodes([]);
        setMapEdges([]);
      })
      .finally(() => {
        if (active) setBusy(false);
      });

    return () => {
      active = false;
    };
  }, [user, mode, focusObjectId, direction, depth, search, workspaceId, categories, relationshipType]);

  const selectedNode = useMemo(
    () => mapNodes.find((n) => n.objectId === selectedNodeId) ?? null,
    [mapNodes, selectedNodeId],
  );
  const selectedEdge = useMemo(
    () => mapEdges.find((e) => e.relationshipId === selectedEdgeId) ?? null,
    [mapEdges, selectedEdgeId],
  );
  const focusNode = useMemo(
    () => mapNodes.find((n) => n.objectId === focusObjectId) ?? null,
    [mapNodes, focusObjectId],
  );

  // Build React Flow nodes cleanly so selection changes do not re-create unchanged node data.
  const baseNodes = useMemo(
    () =>
      mapNodes.map((n) => ({
        id: n.objectId,
        type: 'enterprise' as const,
        position: positions.get(n.objectId) ?? { x: 40, y: 40 },
        ariaLabel: `${n.title}, ${n.objectKey}`,
        data: {
          title: n.title,
          objectKey: n.objectKey,
          category: n.category,
          publishedDiagramCount: n.publishedDiagramCount,
          isReusedViaGrant: n.isReusedViaGrant,
          isFocused: mode === 'dependencies' && n.objectId === focusObjectId,
          upstreamCount: n.upstreamCount,
          downstreamCount: n.downstreamCount,
          diagramLabel: n.publishedDiagramCount === 1 ? t.diagramCountSingle : t.diagramsCount,
          focusLabel: t.focusBadge,
          reusedViaGrantLabel: t.reusedViaGrant,
        },
      })),
    [
      mapNodes,
      positions,
      mode,
      focusObjectId,
      t.diagramCountSingle,
      t.diagramsCount,
      t.focusBadge,
      t.reusedViaGrant,
    ],
  );

  const flowNodes: Node<EnterpriseNodeData>[] = useMemo(
    () =>
      baseNodes.map((n) => (n.id === selectedNodeId ? { ...n, selected: true } : { ...n, selected: false })),
    [baseNodes, selectedNodeId],
  );

  const flowEdges: Edge[] = useMemo(
    () =>
      mapEdges.map((e) => ({
        id: e.relationshipId,
        type: 'logicalFlow',
        source: e.sourceObjectId,
        target: e.targetObjectId,
        selected: e.relationshipId === selectedEdgeId,
        data: {
          category: normalizeFlowCategory(e.category, e.relationshipTypeName, e.protocol),
          label: e.relationshipTypeName,
          protocol: e.protocol,
          style: e.style,
          animated: motion,
          theme,
        },
      })),
    [mapEdges, motion, selectedEdgeId, theme],
  );

  const toggleCategory = useCallback((cat: string) => {
    setCategories((prev) => (prev.includes(cat) ? prev.filter((item) => item !== cat) : [...prev, cat]));
  }, []);

  const openDependencyExplorer = useCallback((objectId: string) => {
    setMode('dependencies');
    setFocusObjectId(objectId);
    setSelectedNodeId(objectId);
    setSelectedEdgeId('');
    setSearchOpen(false);
  }, []);

  const expandBranch = useCallback(
    async (branchNodeId: string, branchDir: 'upstream' | 'downstream') => {
      setBusy(true);
      setError('');
      try {
        const currentIds = mapNodes.map((n) => n.objectId);
        const res = await enterpriseMapApi.getDependencies(user, branchNodeId, {
          direction: branchDir,
          depth: 1,
          categories,
          relationshipType: relationshipType || undefined,
          excludeObjectIds: currentIds,
        });
        const existingSet = new Set(currentIds);
        const newlyAddedIds = res.nodes.filter((n) => !existingSet.has(n.objectId)).map((n) => n.objectId);

        const mergedNodesMap = new Map<string, EnterpriseMapNodeDto>();
        for (const n of mapNodes) mergedNodesMap.set(n.objectId, n);
        for (const n of res.nodes) {
          const prev = mergedNodesMap.get(n.objectId);
          mergedNodesMap.set(
            n.objectId,
            prev
              ? {
                  ...n,
                  hasMoreUpstream: prev.hasMoreUpstream && n.hasMoreUpstream,
                  hasMoreDownstream: prev.hasMoreDownstream && n.hasMoreDownstream,
                }
              : n,
          );
        }
        const mergedEdgesMap = new Map<string, EnterpriseMapEdgeDto>();
        for (const e of mapEdges) mergedEdgesMap.set(e.relationshipId, e);
        for (const e of res.edges) mergedEdgesMap.set(e.relationshipId, e);

        const nextNodes = [...mergedNodesMap.values()];
        const nextEdges = [...mergedEdgesMap.values()];
        setMapNodes(nextNodes);
        setMapEdges(nextEdges);
        setPositions(
          computeLayeredPositions(nextNodes, nextEdges, mode === 'dependencies' ? focusObjectId : ''),
        );

        if (newlyAddedIds.length > 0) {
          setBranchChildren((prev) => ({
            ...prev,
            [branchNodeId]: [...new Set([...(prev[branchNodeId] ?? []), ...newlyAddedIds])],
          }));
        }
      } catch (err) {
        setError(err instanceof Error ? err.message : String(err));
      } finally {
        setBusy(false);
      }
    },
    [user, mapNodes, mapEdges, categories, relationshipType, mode, focusObjectId],
  );

  const collapseBranch = useCallback(
    (branchNodeId: string) => {
      const added = branchChildren[branchNodeId];
      if (!added || added.length === 0) return;

      const remainingBranches = { ...branchChildren };
      delete remainingBranches[branchNodeId];
      const stillReferenced = new Set(Object.values(remainingBranches).flat());
      const toRemove = new Set(added.filter((id) => id !== focusObjectId && !stillReferenced.has(id)));
      if (toRemove.size === 0) return;

      const nextNodes = mapNodes
        .filter((n) => !toRemove.has(n.objectId))
        .map((n) =>
          n.objectId === branchNodeId
            ? {
                ...n,
                hasMoreUpstream: n.upstreamCount > 0 ? true : n.hasMoreUpstream,
                hasMoreDownstream: n.downstreamCount > 0 ? true : n.hasMoreDownstream,
              }
            : n,
        );
      const keptIds = new Set(nextNodes.map((n) => n.objectId));
      const nextEdges = mapEdges.filter(
        (e) => keptIds.has(e.sourceObjectId) && keptIds.has(e.targetObjectId),
      );
      setBranchChildren(remainingBranches);
      setMapNodes(nextNodes);
      setMapEdges(nextEdges);
      setPositions(
        computeLayeredPositions(nextNodes, nextEdges, mode === 'dependencies' ? focusObjectId : ''),
      );
      if (toRemove.has(selectedNodeId)) {
        setSelectedNodeId(branchNodeId);
      }
    },
    [branchChildren, focusObjectId, mapNodes, mapEdges, mode, selectedNodeId],
  );

  const runElkLayout = useCallback(async () => {
    if (mapNodes.length === 0) return;
    setBusy(true);
    setError('');
    try {
      const { default: ELK } = await import('elkjs/lib/elk.bundled.js');
      const layout = await new ELK().layout({
        id: 'enterprise-map',
        layoutOptions: {
          'elk.algorithm': 'layered',
          'elk.direction': 'RIGHT',
          'elk.spacing.nodeNode': '48',
          'elk.layered.spacing.nodeNodeBetweenLayers': '220',
        },
        children: mapNodes.map((n) => ({ id: n.objectId, width: 210, height: 84 })),
        edges: mapEdges.map((e) => ({
          id: e.relationshipId,
          sources: [e.sourceObjectId],
          targets: [e.targetObjectId],
        })),
      });
      const nextPos = new Map<string, { x: number; y: number }>();
      for (const child of layout.children ?? []) {
        nextPos.set(child.id, { x: child.x ?? 40, y: child.y ?? 40 });
      }
      setPositions(nextPos);
      requestAnimationFrame(() => {
        void fitView({ padding: 0.18 });
      });
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setBusy(false);
    }
  }, [mapNodes, mapEdges, fitView]);

  const navigateToPublishedSource = useCallback(
    (diagramId: string, releaseId: string, highlight: { nodeId?: string; edgeId?: string }) => {
      const token = saveGraphReturnState({
        route: '/enterprise-map',
        user,
        mode,
        focusObjectId,
        direction,
        depth,
        selectedObjectId: selectedNodeId,
        selectedEdgeId,
        viewport: getViewport(),
      });
      const qs = new URLSearchParams({
        id: diagramId,
        release: releaseId,
        returnTo: token,
        user,
      });
      if (highlight.nodeId) qs.set('highlightNode', highlight.nodeId);
      if (highlight.edgeId) qs.set('highlightEdge', highlight.edgeId);
      location.assign(`/diagram?${qs.toString()}`);
    },
    [user, mode, focusObjectId, direction, depth, selectedNodeId, selectedEdgeId, getViewport],
  );

  const navigateToObjectDetail = useCallback(
    (objectId: string) => {
      const token = safeUuid().slice(0, 8);
      const snapshot: SavedMapState = {
        user,
        mode,
        focusObjectId,
        direction,
        depth,
        selectedNodeId,
        selectedEdgeId,
        search,
        workspaceId,
        categories,
        relationshipType,
        viewport: getViewport(),
      };
      try {
        sessionStorage.setItem(`${RETURN_STORAGE_PREFIX}${token}`, JSON.stringify(snapshot));
      } catch {
        // Proceed with URL params if sessionStorage is unavailable.
      }
      const qs = new URLSearchParams({
        id: objectId,
        user,
        returnMap: token,
      });
      location.assign(`/object-detail?${qs.toString()}`);
    },
    [
      user,
      mode,
      focusObjectId,
      direction,
      depth,
      selectedNodeId,
      selectedEdgeId,
      search,
      workspaceId,
      categories,
      relationshipType,
      getViewport,
    ],
  );

  const selectedBranchExpanded = Boolean(
    selectedNode && (branchChildren[selectedNode.objectId]?.length ?? 0) > 0,
  );

  const s = messages.shell;

  return (
    <main id="enterprise-map-content">
      {domainMap && domainMap.domains.length > 0 && (
        <div className="inline-row" style={{ marginBottom: 14, justifyContent: 'space-between' }}>
          <fieldset className="ash-segmented" aria-label={t.title}>
            <button
              type="button"
              aria-pressed={viewMode === 'domains'}
              data-testid="emap-tab-domains"
              onClick={() => setViewMode('domains')}
            >
              {s.domainMapTab}
            </button>
            <button
              type="button"
              aria-pressed={viewMode === 'graph'}
              data-testid="emap-tab-graph"
              onClick={() => setViewMode('graph')}
            >
              {s.fullGraphTab}
            </button>
          </fieldset>
          <a href={`/dependency-explorer?user=${encodeURIComponent(user)}`} className="ash-btn-link">
            {t.explorerTitle} →
          </a>
        </div>
      )}

      {viewMode === 'domains' && domainMap ? (
        <DomainMapBoard
          domainMap={domainMap}
          user={user}
          onExploreDependencies={(objectId) =>
            location.assign(
              `/dependency-explorer?focus=${encodeURIComponent(objectId)}&user=${encodeURIComponent(user)}`,
            )
          }
        />
      ) : (
        <>
          <section className="panel" aria-label={t.title}>
            <div className="emap-toolbar">
              <div className="emap-search-wrap">
                <label>
                  {t.searchLabel}
                  <input
                    ref={searchRef}
                    type="search"
                    data-testid="emap-search"
                    placeholder={t.searchPlaceholder}
                    value={search}
                    onFocus={() => setSearchOpen(true)}
                    onBlur={() => setTimeout(() => setSearchOpen(false), 180)}
                    onChange={(event) => {
                      setSearch(event.target.value);
                      setSearchOpen(true);
                    }}
                  />
                </label>
                {searchOpen && search.trim().length > 0 && (
                  <ul className="emap-search-results" aria-label={t.searchLabel}>
                    {searchHits.length === 0 ? (
                      <li className="muted">{t.noSearchResults}</li>
                    ) : (
                      searchHits.map((hit) => (
                        <li key={hit.objectId}>
                          <button
                            type="button"
                            onMouseDown={(event) => event.preventDefault()}
                            onClick={() => openDependencyExplorer(hit.objectId)}
                          >
                            <span>
                              <strong>{hit.title}</strong> <small>{hit.objectKey}</small>
                            </span>
                            <span className="badge">
                              {hit.publishedDiagramCount}{' '}
                              {hit.publishedDiagramCount === 1 ? t.diagramCountSingle : t.diagramsCount}
                            </span>
                          </button>
                        </li>
                      ))
                    )}
                  </ul>
                )}
              </div>

              <label>
                {t.workspace}
                <select
                  aria-label={t.workspace}
                  value={workspaceId}
                  disabled={busy}
                  onChange={(event) => setWorkspaceId(event.target.value)}
                >
                  <option value="">{t.workspaceAll}</option>
                  {workspaces.map((ws) => (
                    <option key={ws.id} value={ws.id}>
                      {ws.name}
                    </option>
                  ))}
                </select>
              </label>

              <label>
                {t.relationshipType}
                <select
                  aria-label={t.relationshipType}
                  value={relationshipType}
                  disabled={busy}
                  onChange={(event) => setRelationshipType(event.target.value)}
                >
                  <option value="">{t.relationshipAll}</option>
                  {relationshipTypes.map((rt) => (
                    <option key={rt.id} value={rt.key}>
                      {rt.name}
                    </option>
                  ))}
                </select>
              </label>

              <button
                type="button"
                disabled={busy || mapNodes.length === 0}
                onClick={() => void runElkLayout()}
              >
                {t.autoLayout}
              </button>

              <button type="button" aria-pressed={motion} onClick={() => setMotion((prev) => !prev)}>
                {t.animate}
              </button>
            </div>

            <div className="emap-toolbar" style={{ marginTop: 10 }}>
              <fieldset className="emap-chips" aria-label={t.categoriesLabel}>
                {categoryList.map((cat) => (
                  <button
                    key={cat.key}
                    type="button"
                    className="emap-chip"
                    aria-pressed={categories.includes(cat.key)}
                    onClick={() => toggleCategory(cat.key)}
                  >
                    {cat.label}
                  </button>
                ))}
              </fieldset>
              <p className="muted" style={{ margin: 0 }}>
                {t.legend}
              </p>
            </div>

            {mode === 'dependencies' && focusObjectId && (
              <div className="emap-explorer-bar" data-testid="dependency-explorer-bar">
                <div>
                  <strong>
                    {t.explorerTitle}:{' '}
                    {focusNode ? `${focusNode.title} (${focusNode.objectKey})` : focusObjectId}
                  </strong>
                </div>
                <div className="emap-toolbar">
                  <fieldset className="emap-chips" aria-label={t.directionLabel}>
                    {(
                      [
                        ['both', t.directionBoth],
                        ['upstream', t.directionUpstream],
                        ['downstream', t.directionDownstream],
                      ] as const
                    ).map(([value, label]) => (
                      <button
                        key={value}
                        type="button"
                        className="emap-chip"
                        aria-pressed={direction === value}
                        disabled={busy}
                        onClick={() => setDirection(value)}
                      >
                        {label}
                      </button>
                    ))}
                  </fieldset>
                  <label>
                    {t.depthLabel}
                    <select
                      aria-label={t.depthLabel}
                      value={depth}
                      disabled={busy}
                      onChange={(event) => setDepth(Number(event.target.value))}
                    >
                      {[1, 2, 3, 4].map((d) => (
                        <option key={d} value={d}>
                          {d} {d === 1 ? t.hop : t.hops}
                        </option>
                      ))}
                    </select>
                  </label>
                  <button
                    type="button"
                    onClick={() => {
                      setMode('overview');
                      setFocusObjectId('');
                      setBranchChildren({});
                    }}
                  >
                    {t.fullOverview}
                  </button>
                </div>
              </div>
            )}
          </section>

          {error && (
            <p className="banner banner-error" role="alert" style={{ marginTop: 12 }}>
              {error}
            </p>
          )}
          {truncated && (
            <p className="banner" role="status" style={{ marginTop: 12 }}>
              {t.truncatedNotice}
            </p>
          )}

          <div className="emap-grid">
            <section className="panel" aria-label={mode === 'dependencies' ? t.explorerTitle : t.title}>
              {mapNodes.length === 0 && !busy ? (
                <p className="muted" role="status">
                  {t.emptyState}
                </p>
              ) : (
                <div className="emap-canvas ash-graph-canvas">
                  <FlowMarkerDefs theme={theme} />
                  <ReactFlow
                    nodes={flowNodes}
                    edges={flowEdges}
                    nodeTypes={NODE_TYPES}
                    edgeTypes={EDGE_TYPES}
                    colorMode={theme}
                    fitView
                    onlyRenderVisibleElements
                    nodesDraggable={false}
                    nodesConnectable={false}
                    deleteKeyCode={null}
                    onNodeClick={(_, node) => {
                      setSelectedNodeId(node.id);
                      setSelectedEdgeId('');
                    }}
                    onEdgeClick={(_, edgeItem) => {
                      setSelectedEdgeId(edgeItem.id);
                      setSelectedNodeId('');
                    }}
                    onNodesChange={(changes) => {
                      const sel = changes.find((c) => c.type === 'select' && c.selected);
                      if (sel && sel.type === 'select' && sel.id !== selectedNodeId) {
                        setSelectedNodeId(sel.id);
                        setSelectedEdgeId('');
                      }
                    }}
                    onEdgesChange={(changes) => {
                      const sel = changes.find((c) => c.type === 'select' && c.selected);
                      if (sel && sel.type === 'select' && sel.id !== selectedEdgeId) {
                        setSelectedEdgeId(sel.id);
                        setSelectedNodeId('');
                      }
                    }}
                  >
                    <Background gap={20} />
                    <Controls showInteractive={false} />
                    <MiniMap pannable zoomable />
                  </ReactFlow>
                </div>
              )}
            </section>

            <aside className="panel emap-sidebar" aria-label="Provenance inspector">
              <label>
                {t.selectedObject}
                <select
                  aria-label={t.selectedObject}
                  value={selectedNodeId}
                  onChange={(event) => {
                    setSelectedNodeId(event.target.value);
                    if (event.target.value) setSelectedEdgeId('');
                  }}
                >
                  <option value="">{t.selectObjectPrompt}</option>
                  {mapNodes.map((n) => (
                    <option key={n.objectId} value={n.objectId}>
                      {n.title} ({n.objectKey})
                    </option>
                  ))}
                </select>
              </label>

              {mapEdges.length > 0 && (
                <label>
                  {t.selectedRelationship}
                  <select
                    aria-label={t.selectedRelationship}
                    value={selectedEdgeId}
                    onChange={(event) => {
                      setSelectedEdgeId(event.target.value);
                      if (event.target.value) setSelectedNodeId('');
                    }}
                  >
                    <option value="">{t.selectRelationshipPrompt}</option>
                    {mapEdges.map((e) => {
                      const src =
                        mapNodes.find((n) => n.objectId === e.sourceObjectId)?.objectKey ?? e.sourceObjectId;
                      const tgt =
                        mapNodes.find((n) => n.objectId === e.targetObjectId)?.objectKey ?? e.targetObjectId;
                      return (
                        <option key={e.relationshipId} value={e.relationshipId}>
                          {e.relationshipTypeName} · {src} → {tgt}
                        </option>
                      );
                    })}
                  </select>
                </label>
              )}

              {selectedNode && (
                <section aria-label={selectedNode.title} data-testid="emap-node-inspector">
                  <strong>{selectedNode.title}</strong>
                  <small className="obj-key">{selectedNode.objectKey}</small>
                  <dl style={{ marginTop: 8 }}>
                    <dt>{t.objectType}</dt>
                    <dd>{selectedNode.objectTypeKey}</dd>
                    <dt>{t.workspace}</dt>
                    <dd>{selectedNode.workspaceKey}</dd>
                    <dt>{t.owner}</dt>
                    <dd>{selectedNode.ownerTeam}</dd>
                    <dt>{t.classification}</dt>
                    <dd>{selectedNode.classification}</dd>
                    <dt>
                      {t.upstream} / {t.downstream}
                    </dt>
                    <dd>
                      ↑ {selectedNode.upstreamCount} · ↓ {selectedNode.downstreamCount}
                    </dd>
                  </dl>

                  <div className="emap-actions" style={{ marginTop: 10 }}>
                    <button
                      type="button"
                      className="btn-primary"
                      disabled={busy}
                      onClick={() => openDependencyExplorer(selectedNode.objectId)}
                    >
                      {t.exploreDependencies}
                    </button>
                    <button
                      type="button"
                      data-testid="emap-open-detail"
                      disabled={busy}
                      onClick={() => navigateToObjectDetail(selectedNode.objectId)}
                    >
                      {t.openDetailedView}
                    </button>
                    {selectedNode.hasMoreUpstream && (
                      <button
                        type="button"
                        disabled={busy}
                        onClick={() => void expandBranch(selectedNode.objectId, 'upstream')}
                      >
                        + {t.expandUpstream}
                      </button>
                    )}
                    {selectedNode.hasMoreDownstream && (
                      <button
                        type="button"
                        disabled={busy}
                        onClick={() => void expandBranch(selectedNode.objectId, 'downstream')}
                      >
                        + {t.expandDownstream}
                      </button>
                    )}
                    {selectedBranchExpanded && (
                      <button
                        type="button"
                        disabled={busy}
                        onClick={() => collapseBranch(selectedNode.objectId)}
                      >
                        − {t.collapseBranch}
                      </button>
                    )}
                  </div>

                  <h3 style={{ marginTop: 14, marginBottom: 4, fontSize: '0.92rem' }}>
                    {t.provenanceHeading}
                  </h3>
                  <ul className="emap-provenance-list">
                    {selectedNode.provenance.map((prov) => (
                      <li key={`${prov.diagramId}-${prov.releaseId}`} className="emap-provenance-item">
                        <strong>{prov.diagramTitle}</strong>
                        <small className="muted">
                          {prov.workspaceKey} · {t.release} {prov.releaseVersion}
                        </small>
                        <button
                          type="button"
                          onClick={() =>
                            navigateToPublishedSource(prov.diagramId, prov.releaseId, {
                              nodeId: selectedNode.objectId,
                            })
                          }
                        >
                          {t.openSourceDiagram}
                        </button>
                      </li>
                    ))}
                  </ul>
                </section>
              )}

              {selectedEdge && (
                <section aria-label={selectedEdge.relationshipKey} data-testid="emap-edge-inspector">
                  <strong>{selectedEdge.relationshipTypeName}</strong>
                  <small className="obj-key">
                    {mapNodes.find((n) => n.objectId === selectedEdge.sourceObjectId)?.objectKey ??
                      selectedEdge.sourceObjectId}{' '}
                    →{' '}
                    {mapNodes.find((n) => n.objectId === selectedEdge.targetObjectId)?.objectKey ??
                      selectedEdge.targetObjectId}
                  </small>
                  <dl style={{ marginTop: 8 }}>
                    <dt>{t.protocol}</dt>
                    <dd>{selectedEdge.protocol || '—'}</dd>
                    <dt>{t.port}</dt>
                    <dd>{selectedEdge.channelOrPort || '—'}</dd>
                    <dt>{t.criticality}</dt>
                    <dd>{selectedEdge.criticality}</dd>
                  </dl>

                  <h3 style={{ marginTop: 14, marginBottom: 4, fontSize: '0.92rem' }}>
                    {t.edgeProvenanceHeading}
                  </h3>
                  <ul className="emap-provenance-list">
                    {selectedEdge.provenance.map((prov) => (
                      <li key={`${prov.diagramId}-${prov.releaseId}`} className="emap-provenance-item">
                        <strong>{prov.diagramTitle}</strong>
                        <small className="muted">
                          {prov.workspaceKey} · {t.release} {prov.releaseVersion} · {t.publishedAt}{' '}
                          {new Date(prov.publishedAtUtc).toISOString().slice(0, 10)}
                        </small>
                        <button
                          type="button"
                          onClick={() =>
                            navigateToPublishedSource(prov.diagramId, prov.releaseId, {
                              edgeId: selectedEdge.relationshipId,
                            })
                          }
                        >
                          {t.openSourceDiagram}
                        </button>
                      </li>
                    ))}
                  </ul>
                </section>
              )}
            </aside>
          </div>
        </>
      )}
    </main>
  );
}
