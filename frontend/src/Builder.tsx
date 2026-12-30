import { ReactFlowProvider } from '@xyflow/react';
import { type FormEvent, useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { catalogApi, request } from './api/client';
import type {
  BuilderZoneDto,
  CatalogObjectSummary,
  DevIdentitySummary,
  ObjectTypeDto,
  RelationshipDto,
  RelationshipTypeDto,
  WorkspaceDto,
} from './api/types';
import { AppShell } from './components/AppShell';
import { clearGraphReturnStates, readGraphReturnState, saveGraphReturnState } from './graph/navigationState';
import { ObjectInspector } from './graph/ObjectInspector';
import {
  type GraphEdgeInput,
  type GraphNodeInput,
  type GraphViewportHandle,
  TopologyCanvas,
} from './graph/TopologyCanvas';
import { useLocale } from './i18n/locales';
import { safeUuid } from './utils/safeUuid';
import '@xyflow/react/dist/style.css';
import './builder.css';

type Style = 'solid' | 'dashed' | 'animated';
type Placement = { objectId: string; x: number; y: number; key: string; title: string; category: string };
type Link = {
  relationshipId: string;
  sourceId: string;
  targetId: string;
  type: string;
  category: string;
  style: Style;
  protocol?: string | null;
};
type Graph = { nodes: Placement[]; edges: Link[]; zones?: BuilderZoneDto[] };
type Diagram = {
  id: string;
  workspaceId: string;
  title: string;
  fourEyes: boolean;
  activeRelease: string | null;
  canEdit: boolean;
};
type Version = {
  version: number;
  graph: Graph;
  releaseId: string | null;
  state: string;
  canApprove: boolean;
};
type Release = { id: string; version: number; publishedAt: string };
type DialogKind = null | 'newDiagram' | 'createObject' | 'connect' | 'addZone' | 'versions';

const styles: Style[] = ['solid', 'dashed', 'animated'];
const empty: Graph = { nodes: [], edges: [], zones: [] };

function graphsDiffer(a: Graph, b: Graph): boolean {
  if (a.nodes.length !== b.nodes.length) return true;
  for (let i = 0; i < a.nodes.length; i++) {
    if (
      a.nodes[i].objectId !== b.nodes[i].objectId ||
      Math.round(a.nodes[i].x) !== Math.round(b.nodes[i].x) ||
      Math.round(a.nodes[i].y) !== Math.round(b.nodes[i].y)
    ) {
      return true;
    }
  }
  const az = a.zones ?? [];
  const bz = b.zones ?? [];
  if (az.length !== bz.length) return true;
  for (let i = 0; i < az.length; i++) {
    if (
      az[i].id !== bz[i].id ||
      Math.round(az[i].x) !== Math.round(bz[i].x) ||
      Math.round(az[i].y) !== Math.round(bz[i].y)
    ) {
      return true;
    }
  }
  return false;
}

export default function Builder() {
  const { messages } = useLocale();
  const t = messages.builder;
  const tc = messages.common;
  const tMap = messages.map;
  const params = useMemo(() => new URLSearchParams(location.search), []);
  const restoreToken = params.get('restore') ?? '';
  const restored = useMemo(() => readGraphReturnState(restoreToken), [restoreToken]);

  const returnTo = params.get('returnTo') ?? '';
  const initialDiagramId = restored?.diagramId || params.get('diagram') || '';
  const initialRelease = restored?.releaseId || params.get('release') || '';
  const modeParam = restored?.mode || params.get('mode') || '';
  const initialHighlightNode = restored?.selectedObjectId || params.get('highlightNode') || '';
  const initialHighlightEdge = restored?.selectedEdgeId || params.get('highlightEdge') || '';
  const initialUserParam = restored?.user || params.get('user') || '';

  // Fix M5B navigation bug: explicit Edit Diagram (?diagram=<id>&mode=draft or ?diagram=<id> without release)
  // ALWAYS opens authorized 'draft' rather than defaulting to 'published'.
  const initialView = initialRelease ? initialRelease : modeParam === 'published' ? 'published' : 'draft';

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
        const match = initialUserParam ? items.find((item) => item.userId === initialUserParam) : null;
        setUser(match?.userId ?? items[0]?.userId ?? '');
      })
      .catch((err: Error) => setError(err.message));
  }, [initialUserParam]);

  return (
    <AppShell
      activePath="/builder"
      breadcrumb={t.title}
      skipToId="builder-content"
      skipLabel={t.skipToBuilder}
      identities={identities}
      user={user}
      onUserChange={(next) => {
        clearGraphReturnStates();
        setUser(next);
      }}
      extraTopControls={
        returnTo ? (
          <a
            href={`/enterprise-map?restore=${encodeURIComponent(returnTo)}`}
            className="pill"
            data-testid="back-to-enterprise-map"
          >
            ← {tMap.backToMap}
          </a>
        ) : undefined
      }
    >
      <div className="builder">
        <section className="ash-hero">
          <div>
            <span className="eyebrow">{messages.shell.groupDesign}</span>
            <h1>{t.title}</h1>
          </div>
          <fieldset className="ash-segmented" aria-label="Operating mode">
            <button type="button" aria-pressed={true}>
              {messages.shell.modeArchitecture}
            </button>
            <button type="button" aria-pressed={false} disabled title={messages.shell.milestoneUpcomingCopy}>
              {messages.shell.modeSimulation}
            </button>
            <button type="button" aria-pressed={false} disabled title={messages.shell.milestoneUpcomingCopy}>
              {messages.shell.modeLiveStatus}
            </button>
          </fieldset>
        </section>
        {error && (
          <p className="banner banner-error" role="alert">
            {error}
          </p>
        )}
        {user && (
          <ReactFlowProvider key={user}>
            <BuilderWorkspace
              user={user}
              initialDiagramId={initialDiagramId}
              initialView={initialView}
              initialHighlightNode={initialHighlightNode}
              initialHighlightEdge={initialHighlightEdge}
              restored={restored}
            />
          </ReactFlowProvider>
        )}
      </div>
    </AppShell>
  );
}

function BuilderWorkspace({
  user,
  initialDiagramId = '',
  initialView = 'draft',
  initialHighlightNode = '',
  initialHighlightEdge = '',
  restored = null,
}: {
  user: string;
  initialDiagramId?: string;
  initialView?: string;
  initialHighlightNode?: string;
  initialHighlightEdge?: string;
  restored?: ReturnType<typeof readGraphReturnState>;
}) {
  const { messages } = useLocale();
  const t = messages.builder;
  const s = messages.shell;

  const [workspaces, setWorkspaces] = useState<WorkspaceDto[]>([]);
  const [types, setTypes] = useState<ObjectTypeDto[]>([]);
  const [relationshipTypes, setRelationshipTypes] = useState<RelationshipTypeDto[]>([]);
  const [objects, setObjects] = useState<CatalogObjectSummary[]>([]);
  const [diagrams, setDiagrams] = useState<Diagram[]>([]);
  const [id, setId] = useState(initialDiagramId);
  const [view, setView] = useState(initialView);
  const [previewMode, setPreviewMode] = useState(false);
  const [version, setVersion] = useState<Version | null>(null);
  const [history, setHistory] = useState<Release[]>([]);
  const [graph, setGraph] = useState<Graph>(empty);
  const [past, setPast] = useState<Graph[]>([]);
  const [future, setFuture] = useState<Graph[]>([]);
  const [error, setError] = useState('');
  const [status, setStatus] = useState('');
  const [busy, setBusy] = useState(false);
  const [dirty, setDirty] = useState(false);
  const [search, setSearch] = useState('');
  const [findTerm, setFindTerm] = useState(restored?.findTerm ?? '');
  const [flowFilter, setFlowFilter] = useState<string>(restored?.flowFilter ?? '');
  const [newZoneLabel, setNewZoneLabel] = useState('');
  const [selectedId, setSelectedId] = useState('');
  const [inspectorOpen, setInspectorOpen] = useState(false);
  const [selectedEdge, setSelectedEdge] = useState('');
  const [used, setUsed] = useState<Diagram[] | null>(null);
  const [source, setSource] = useState('');
  const [target, setTarget] = useState('');
  const [connectRelType, setConnectRelType] = useState('');
  const [dialog, setDialog] = useState<DialogKind>(null);
  const [reuseOpen, setReuseOpen] = useState(true);
  const [motion, setMotion] = useState(
    () => !(typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches),
  );

  const publishKey = useRef<string | null>(null);
  const pendingHighlight = useRef({
    node: initialHighlightNode,
    edge: initialHighlightEdge,
    inspectorOpen: Boolean(restored?.inspectorOpen && initialHighlightNode),
    viewport: restored?.viewport ?? null,
  });
  const graphRef = useRef<Graph>(graph);
  graphRef.current = graph;
  const dragStartGraphRef = useRef<Graph | null>(null);
  const canvasRef = useRef<GraphViewportHandle>(null);
  const returnFocusRef = useRef<HTMLElement>(null);

  const selected = graph.nodes.find((item) => item.objectId === selectedId);
  const edge = graph.edges.find((item) => item.relationshipId === selectedEdge);
  const diagram = diagrams.find((item) => item.id === id);
  const workspaceId = diagram?.workspaceId;
  const canEditDraft = Boolean(diagram?.canEdit && view === 'draft' && version);
  const editable = canEditDraft && !previewMode;
  const base = `/api/v1/diagrams/${id}`;
  const reloadDiagrams = () => request<Diagram[]>('/api/v1/diagrams', user);

  const objectById = useMemo(() => new Map(objects.map((o) => [o.id, o])), [objects]);
  const sourceTypeKey = objectById.get(source)?.objectTypeKey ?? '';
  const targetTypeKey = objectById.get(target)?.objectTypeKey ?? '';

  const compatibleRelationshipTypes = useMemo(() => {
    if (!sourceTypeKey || !targetTypeKey) return relationshipTypes;
    const srcLower = sourceTypeKey.toLowerCase();
    const tgtLower = targetTypeKey.toLowerCase();
    return relationshipTypes.filter(
      (rt) =>
        (rt.allowedSourceTypeKeys ?? []).some((k) => k.toLowerCase() === srcLower) &&
        (rt.allowedTargetTypeKeys ?? []).some((k) => k.toLowerCase() === tgtLower),
    );
  }, [relationshipTypes, sourceTypeKey, targetTypeKey]);

  useEffect(() => {
    if (compatibleRelationshipTypes.length === 0) {
      setConnectRelType('');
      return;
    }
    if (!compatibleRelationshipTypes.some((rt) => rt.key === connectRelType)) {
      setConnectRelType(compatibleRelationshipTypes[0].key);
    }
  }, [compatibleRelationshipTypes, connectRelType]);

  // Warn on unsaved changes before navigating away
  useEffect(() => {
    if (!dirty) return;
    const onBeforeUnload = (e: BeforeUnloadEvent) => {
      e.preventDefault();
    };
    window.addEventListener('beforeunload', onBeforeUnload);
    return () => window.removeEventListener('beforeunload', onBeforeUnload);
  }, [dirty]);

  // If caller lacks edit permission on the selected diagram, fall back from draft to published
  useEffect(() => {
    if (diagram && !diagram.canEdit && view === 'draft') {
      setView('published');
    }
  }, [diagram, view]);

  useEffect(() => {
    if (!workspaceId) return;
    let active = true;
    catalogApi
      .listObjects(user, { workspaceId })
      .then((catalog) => {
        if (active) setObjects(catalog);
      })
      .catch((err: Error) => {
        if (active) setError(err.message);
      });
    return () => {
      active = false;
    };
  }, [user, workspaceId]);

  useEffect(() => {
    let active = true;
    Promise.all([
      catalogApi.listWorkspaces(user),
      catalogApi.listObjectTypes(user),
      catalogApi.listRelationshipTypes(user),
      catalogApi.listObjects(user, {}),
      request<Diagram[]>('/api/v1/diagrams', user),
    ])
      .then(([ws, objectTypes, relTypes, catalog, list]) => {
        if (!active) return;
        setWorkspaces(ws);
        setTypes(objectTypes);
        setRelationshipTypes(relTypes);
        setObjects(catalog);
        setDiagrams(list);
      })
      .catch((err: Error) => {
        if (active) setError(err.message);
      });
    return () => {
      active = false;
    };
  }, [user]);

  useEffect(() => {
    if (typeof matchMedia !== 'function') return;
    const media = matchMedia('(prefers-reduced-motion: reduce)');
    const onMotion = () => setMotion(!media.matches);
    media.addEventListener('change', onMotion);
    return () => media.removeEventListener('change', onMotion);
  }, []);

  useEffect(() => {
    if (!id) return;
    let active = true;
    const path = view === 'draft' || view === 'published' ? view : `releases/${view}`;
    setVersion(null);
    setGraph(empty);
    setPast([]);
    setFuture([]);
    setSelectedId('');
    setInspectorOpen(false);
    setSelectedEdge('');
    setUsed(null);
    setDirty(false);
    publishKey.current = null;
    Promise.all([request<Version>(`${base}/${path}`, user), request<Release[]>(`${base}/releases`, user)])
      .then(([next, releases]) => {
        if (!active) return;
        setVersion(next);
        setGraph({ ...next.graph, zones: next.graph.zones ?? [] });
        setHistory(releases);
        const hl = pendingHighlight.current;
        if (hl.node && next.graph.nodes.some((n) => n.objectId === hl.node)) {
          setSelectedId(hl.node);
          if (hl.inspectorOpen) setInspectorOpen(true);
        }
        if (hl.edge && next.graph.edges.some((e) => e.relationshipId === hl.edge)) {
          setSelectedEdge(hl.edge);
        }
        if (hl.viewport) {
          const vp = hl.viewport;
          requestAnimationFrame(() => canvasRef.current?.setViewport(vp));
        }
        pendingHighlight.current = { node: '', edge: '', inspectorOpen: false, viewport: null };
      })
      .catch((err: Error) => {
        if (active) setError(err.message);
      });
    return () => {
      active = false;
    };
  }, [base, id, user, view]);

  const graphNodes = useMemo<GraphNodeInput[]>(
    () =>
      graph.nodes.map((n) => ({
        id: n.objectId,
        x: n.x,
        y: n.y,
        title: n.title,
        objectKey: n.key,
        category: n.category,
      })),
    [graph.nodes],
  );

  const graphEdges = useMemo<GraphEdgeInput[]>(
    () =>
      graph.edges.map((e) => ({
        id: e.relationshipId,
        source: e.sourceId,
        target: e.targetId,
        label: e.type,
        protocol: e.protocol,
        category: e.category,
        style: e.style,
      })),
    [graph.edges],
  );

  async function run(operation: () => Promise<void>) {
    setBusy(true);
    setError('');
    setStatus('');
    try {
      await operation();
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setBusy(false);
    }
  }

  const change = useCallback((next: Graph) => {
    setPast((prev) => [...prev.slice(-24), graphRef.current]);
    setFuture([]);
    setGraph(next);
    setDirty(true);
    publishKey.current = null;
  }, []);

  const undo = useCallback(() => {
    if (!editable) return;
    setPast((prev) => {
      if (prev.length === 0) return prev;
      const previous = prev[prev.length - 1];
      setFuture((f) => [graphRef.current, ...f.slice(0, 24)]);
      setGraph(previous);
      setDirty(true);
      publishKey.current = null;
      return prev.slice(0, -1);
    });
  }, [editable]);

  const redo = useCallback(() => {
    if (!editable) return;
    setFuture((prev) => {
      if (prev.length === 0) return prev;
      const next = prev[0];
      setPast((p) => [...p.slice(-24), graphRef.current]);
      setGraph(next);
      setDirty(true);
      publishKey.current = null;
      return prev.slice(1);
    });
  }, [editable]);

  // Fixed Drag Undo/Redo: 1 completed drag operation = 1 Undo history entry!
  const handleNodeDragStart = useCallback(() => {
    if (!editable) return;
    dragStartGraphRef.current = graphRef.current;
  }, [editable]);

  const handlePositionsChange = useCallback(
    (positions: Map<string, { x: number; y: number }>) => {
      if (!editable) return;
      setGraph((current) => ({
        ...current,
        nodes: current.nodes.map((item) => {
          const pos = positions.get(item.objectId);
          return pos ? { ...item, x: pos.x, y: pos.y } : item;
        }),
        zones: (current.zones ?? []).map((z) => {
          const pos = positions.get(`zone:${z.id}`);
          return pos ? { ...z, x: pos.x, y: pos.y } : z;
        }),
      }));
      setDirty(true);
      publishKey.current = null;
    },
    [editable],
  );

  const handleNodeDragStop = useCallback(() => {
    if (!editable || !dragStartGraphRef.current) return;
    const before = dragStartGraphRef.current;
    dragStartGraphRef.current = null;
    if (graphsDiffer(before, graphRef.current)) {
      setPast((prev) => [...prev.slice(-24), before]);
      setFuture([]);
      setDirty(true);
      publishKey.current = null;
    }
  }, [editable]);

  function add(
    object: CatalogObjectSummary,
    x = 40 + (graph.nodes.length % 4) * 240,
    y = 40 + Math.floor(graph.nodes.length / 4) * 120,
  ) {
    if (!editable || graph.nodes.some((node) => node.objectId === object.id)) return;
    change({
      ...graph,
      nodes: [
        ...graph.nodes,
        {
          objectId: object.id,
          x,
          y,
          key: object.objectKey,
          title: object.title,
          category: object.category,
        },
      ],
    });
    setSelectedId(object.id);
    setInspectorOpen(true);
    setUsed(null);
  }

  function addZone(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const label = newZoneLabel.trim();
    if (!editable || !label) return;
    const existingCount = graph.zones?.length ?? 0;
    const zone: BuilderZoneDto = {
      id: `z-${safeUuid().slice(0, 8)}`,
      label: label.toUpperCase(),
      x: 40 + (existingCount % 3) * 320,
      y: 40 + Math.floor(existingCount / 3) * 240,
      width: 300,
      height: 220,
      color: '#0A64C8',
    };
    change({ ...graph, zones: [...(graph.zones ?? []), zone] });
    setNewZoneLabel('');
    setDialog(null);
  }

  function choose(nextId: string, nextView: string) {
    if (dirty && !confirm(t.discard)) return;
    if (nextId === id && nextView === view) return;
    setHistory([]);
    setVersion(null);
    setGraph(empty);
    setPast([]);
    setFuture([]);
    setError('');
    setPreviewMode(false);
    setId(nextId);
    setView(nextView);
  }

  async function createDiagram(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (dirty && !confirm(t.discard)) return;
    const form = event.currentTarget;
    const data = new FormData(form);
    await run(async () => {
      const newId = await request<string>('/api/v1/diagrams', user, {
        method: 'POST',
        body: JSON.stringify({
          workspaceId: data.get('workspace'),
          title: data.get('title'),
          fourEyes: data.get('policy') === 'review',
        }),
      });
      setDiagrams(await reloadDiagrams());
      setId(newId);
      setView('draft');
      setDialog(null);
      form.reset();
    });
  }

  async function createObject(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!diagram) return;
    const form = event.currentTarget;
    const data = new FormData(form);
    await run(async () => {
      const result = await catalogApi.createObject(user, {
        objectKey: String(data.get('key')),
        title: String(data.get('title')),
        objectTypeKey: String(data.get('type')),
        workspaceId: diagram.workspaceId,
        parentObjectId: null,
        classification: 'Internal',
        description: String(data.get('description') ?? ''),
        ownerTeam: String(data.get('ownerTeam') ?? ''),
        environment: 'Synthetic',
      });
      add(result.object);
      setObjects((previous) => [...previous, result.object]);
      setDialog(null);
      form.reset();
    });
  }

  async function connect(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!diagram || !source || !target || source === target) return;
    const data = new FormData(event.currentTarget);
    const relationshipType = String(data.get('type'));
    const protocol = String(data.get('protocol') ?? '').trim();
    const style = (styles.find((st) => st === data.get('style')) ?? 'animated') as Style;
    await run(async () => {
      const existing = await request<RelationshipDto[]>(
        `/api/v1/relationships?workspaceId=${diagram.workspaceId}&objectId=${source}`,
        user,
      );
      const relationship =
        existing.find(
          (r) =>
            r.sourceObjectId === source &&
            r.targetObjectId === target &&
            r.relationshipTypeKey === relationshipType,
        ) ??
        (await catalogApi.createRelationship(user, {
          relationshipKey: `LINK-${safeUuid()}`,
          relationshipTypeKey: relationshipType,
          sourceObjectId: source,
          targetObjectId: target,
          workspaceId: diagram.workspaceId,
          protocol,
          channelOrPort: '',
          purpose: '',
          criticality: 'Standard',
          classification: 'Internal',
        }));
      if (graph.edges.some((item) => item.relationshipId === relationship.id)) {
        setSelectedEdge(relationship.id);
        setDialog(null);
        return;
      }
      change({
        ...graph,
        edges: [
          ...graph.edges,
          {
            relationshipId: relationship.id,
            sourceId: source,
            targetId: target,
            type: relationship.relationshipTypeName,
            category: relationship.flowCategory,
            style,
            protocol: relationship.protocol || protocol || null,
          },
        ],
      });
      setSelectedEdge(relationship.id);
      setDialog(null);
    });
  }

  async function save() {
    if (!version) return;
    await run(async () => {
      const draftPayload: {
        placements: { objectId: string; x: number; y: number }[];
        links: { relationshipId: string; style: Style }[];
        zones?: BuilderZoneDto[];
      } = {
        placements: graph.nodes.map(({ objectId, x, y }) => ({ objectId, x, y })),
        links: graph.edges.map(({ relationshipId, style }) => ({ relationshipId, style })),
      };
      if ((graph.zones?.length ?? 0) > 0) {
        draftPayload.zones = graph.zones;
      }
      const result = await request<Version>(`${base}/draft`, user, {
        method: 'PUT',
        body: JSON.stringify({
          version: version.version,
          draft: draftPayload,
        }),
      });
      setVersion(result);
      setGraph({ ...result.graph, zones: result.graph.zones ?? [] });
      setDirty(false);
      setStatus(t.saved);
      publishKey.current = null;
    });
  }

  async function transition(action: 'submit' | 'approve' | 'publish') {
    if (!version || dirty) return;
    await run(async () => {
      if (action === 'publish') publishKey.current ??= safeUuid();
      const result = await request<Version>(`${base}/${action}`, user, {
        method: 'POST',
        headers:
          action === 'publish' && publishKey.current ? { 'Idempotency-Key': publishKey.current } : undefined,
        body: JSON.stringify({
          version: version.version,
        }),
      });
      if (action === 'publish') {
        setView(result.releaseId ?? 'published');
        setDiagrams(await reloadDiagrams());
      } else {
        setVersion(await request<Version>(`${base}/draft`, user));
      }
      setStatus(`${result.state} · ${t.release} ${result.version}`);
    });
  }

  // Zone-respecting ELK Auto-Arrange (preserves manual layout unless explicitly triggered)
  async function autoLayout() {
    await run(async () => {
      const { default: ELK } = await import('elkjs/lib/elk.bundled.js');
      const elk = new ELK();
      const currentZones = graph.zones ?? [];

      if (currentZones.length > 0) {
        // Assign each node to its containing zone (or nearest zone) and arrange cleanly inside zones
        const zoneBuckets = new Map<string, Placement[]>();
        for (const z of currentZones) zoneBuckets.set(z.id, []);
        const unassigned: Placement[] = [];

        for (const node of graph.nodes) {
          const cx = node.x + 107;
          const cy = node.y + 38;
          const inside = currentZones.find(
            (z) => cx >= z.x && cx <= z.x + z.width && cy >= z.y && cy <= z.y + z.height,
          );
          if (inside) {
            zoneBuckets.get(inside.id)?.push(node);
          } else {
            unassigned.push(node);
          }
        }

        const nextNodes = new Map<string, { x: number; y: number }>();
        const nextZones: BuilderZoneDto[] = [];
        let cursorX = 30;
        const sortedZones = [...currentZones].sort((a, b) => a.x - b.x || a.y - b.y);

        for (const z of sortedZones) {
          const members = zoneBuckets.get(z.id) ?? [];
          if (members.length === 0) {
            nextZones.push({ ...z, x: cursorX });
            cursorX += z.width + 50;
            continue;
          }
          const memberSet = new Set(members.map((m) => m.objectId));
          const subLayout = await elk.layout({
            id: z.id,
            layoutOptions: {
              'elk.algorithm': 'layered',
              'elk.direction': 'DOWN',
              'elk.spacing.nodeNode': '36',
              'elk.layered.spacing.nodeNodeBetweenLayers': '64',
            },
            children: members.map((m) => ({ id: m.objectId, width: 214, height: 78 })),
            edges: graph.edges
              .filter((e) => memberSet.has(e.sourceId) && memberSet.has(e.targetId))
              .map((e) => ({ id: e.relationshipId, sources: [e.sourceId], targets: [e.targetId] })),
          });
          const padX = 28;
          const padTop = 48;
          const padBottom = 26;
          let maxRight = 214;
          let maxBottom = 78;
          for (const child of subLayout.children ?? []) {
            const lx = child.x ?? 0;
            const ly = child.y ?? 0;
            nextNodes.set(child.id, { x: cursorX + padX + lx, y: 40 + padTop + ly });
            maxRight = Math.max(maxRight, lx + 214);
            maxBottom = Math.max(maxBottom, ly + 78);
          }
          const newW = Math.max(270, maxRight + padX * 2);
          const newH = Math.max(180, maxBottom + padTop + padBottom);
          nextZones.push({ ...z, x: cursorX, y: 40, width: newW, height: newH });
          cursorX += newW + 52;
        }

        unassigned.forEach((node, idx) => {
          nextNodes.set(node.objectId, { x: cursorX + 20, y: 60 + idx * 116 });
        });

        change({
          ...graph,
          nodes: graph.nodes.map((item) => {
            const pos = nextNodes.get(item.objectId);
            return pos ? { ...item, x: pos.x, y: pos.y } : item;
          }),
          zones: nextZones,
        });
      } else {
        const layout = await elk.layout({
          id: 'diagram',
          layoutOptions: {
            'elk.algorithm': 'layered',
            'elk.direction': 'RIGHT',
            'elk.spacing.nodeNode': '48',
            'elk.layered.spacing.nodeNodeBetweenLayers': '130',
          },
          children: graph.nodes.map((node) => ({ id: node.objectId, width: 214, height: 78 })),
          edges: graph.edges.map((item) => ({
            id: item.relationshipId,
            sources: [item.sourceId],
            targets: [item.targetId],
          })),
        });
        change({
          ...graph,
          nodes: graph.nodes.map((item) => {
            const position = layout.children?.find((child) => child.id === item.objectId);
            return { ...item, x: position?.x ?? item.x, y: position?.y ?? item.y };
          }),
        });
      }
      requestAnimationFrame(() => canvasRef.current?.fitView());
    });
  }

  const openDetailedViewWithReturn = useCallback(
    (objectId: string) => {
      const token = saveGraphReturnState({
        route: '/builder',
        user,
        diagramId: id,
        releaseId: view !== 'draft' && view !== 'published' ? view : undefined,
        mode: view === 'draft' ? 'draft' : 'published',
        selectedObjectId: selectedId || objectId,
        selectedEdgeId: selectedEdge,
        viewport: canvasRef.current?.getViewport() ?? null,
        flowFilter,
        findTerm,
        inspectorOpen: true,
      });
      location.assign(
        `/object-detail?id=${encodeURIComponent(objectId)}&user=${encodeURIComponent(user)}&returnToken=${encodeURIComponent(token)}`,
      );
    },
    [user, id, view, selectedId, selectedEdge, flowFilter, findTerm],
  );

  const candidates = objects.filter((item) => {
    const matches = `${item.objectKey} ${item.title}`.toLowerCase().includes(search.toLowerCase());
    return matches && !graph.nodes.some((node) => node.objectId === item.id);
  });

  const canCreateDiagram = workspaces.some((w) => w.callerRole !== 'Viewer');

  return (
    <main id="builder-content" ref={returnFocusRef} tabIndex={-1}>
      {/* Compact Top Workspace Bar (no always-visible clutter forms!) */}
      <section
        className="panel builder-toolbar"
        style={{ justifyContent: 'space-between' }}
        aria-label={t.diagram}
      >
        <div className="builder-toolbar">
          <label>
            {t.diagram}
            <select
              value={id}
              disabled={busy}
              data-testid="builder-diagram-select"
              onChange={(event) => {
                const choice = diagrams.find((item) => item.id === event.target.value);
                choose(event.target.value, choice?.canEdit ? 'draft' : 'published');
              }}
            >
              <option value="">{t.select}</option>
              {diagrams.map((item) => (
                <option key={item.id} value={item.id}>
                  {item.title}
                </option>
              ))}
            </select>
          </label>
          {id && (
            <label>
              {t.history}
              <select
                value={view}
                disabled={busy}
                data-testid="builder-view-select"
                onChange={(event) => choose(id, event.target.value)}
              >
                {diagram?.canEdit && <option value="draft">{t.draft}</option>}
                <option value="published" disabled={!diagram?.activeRelease}>
                  {t.published}
                </option>
                {history.map((release) => (
                  <option key={release.id} value={release.id}>
                    {t.release} {release.version}
                  </option>
                ))}
              </select>
            </label>
          )}
          {version && (
            <label>
              {t.details}
              <select
                aria-label={t.details}
                value={selectedId}
                onChange={(event) => {
                  const next = event.target.value;
                  setSelectedId(next);
                  setInspectorOpen(Boolean(next));
                  setUsed(null);
                }}
              >
                <option value="">{t.details}</option>
                {graph.nodes.map((item) => (
                  <option key={item.objectId} value={item.objectId}>
                    {item.title}
                  </option>
                ))}
              </select>
            </label>
          )}
        </div>

        <div className="inline-row">
          {canCreateDiagram && (
            <button type="button" onClick={() => setDialog('newDiagram')} data-testid="open-new-diagram-btn">
              + {s.newDiagram}
            </button>
          )}
          {id && history.length > 0 && (
            <button type="button" onClick={() => setDialog('versions')} data-testid="open-versions-btn">
              {s.previousVersions} ({history.length})
            </button>
          )}
          {canEditDraft && (
            <button
              type="button"
              aria-pressed={previewMode}
              onClick={() => setPreviewMode((prev) => !prev)}
              data-testid="builder-preview-toggle"
            >
              {previewMode ? s.editMode : s.previewMode}
            </button>
          )}
        </div>
      </section>

      {error && (
        <p className="banner banner-error" role="alert" style={{ marginTop: 10 }}>
          {error}
        </p>
      )}
      {status && (
        <p className="banner banner-ok" role="status" style={{ marginTop: 10 }}>
          {status}
        </p>
      )}
      {!id && <p style={{ marginTop: 12 }}>{t.firstDiagram}</p>}

      {version && (
        <div style={{ marginTop: 12, display: 'flex', flexDirection: 'column', gap: 10 }}>
          {/* Action & Lifecycle Bar */}
          <section className="panel builder-toolbar" style={{ justifyContent: 'space-between' }}>
            <div className="inline-row">
              <span className="ash-badge" data-testid="builder-state-badge">
                {
                  { Draft: t.draft, InReview: t.inReview, Approved: t.approved, Published: t.published }[
                    version.state
                  ]
                }{' '}
                · v{version.version}
              </span>
              {dirty && (
                <span role="status" className="ash-badge ash-badge-warn" data-testid="builder-dirty-badge">
                  {t.lastEdit}
                </span>
              )}
              {editable && (
                <>
                  <button
                    type="button"
                    aria-expanded={reuseOpen}
                    onClick={() => setReuseOpen((prev) => !prev)}
                    data-testid="toggle-reuse-palette"
                  >
                    {s.reuseStripTitle}
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      setError('');
                      setDialog('createObject');
                    }}
                    data-testid="open-create-obj-btn"
                  >
                    + {t.createObject}
                  </button>
                  <button
                    type="button"
                    disabled={graph.nodes.length < 2}
                    onClick={() => {
                      setError('');
                      const validSource = graph.nodes.some((n) => n.objectId === source)
                        ? source
                        : selectedId && graph.nodes.some((n) => n.objectId === selectedId)
                          ? selectedId
                          : (graph.nodes[0]?.objectId ?? '');
                      const validTarget =
                        graph.nodes.some((n) => n.objectId === target) && target !== validSource
                          ? target
                          : (graph.nodes.find((n) => n.objectId !== validSource)?.objectId ?? '');
                      setSource(validSource);
                      setTarget(validTarget);
                      setDialog('connect');
                    }}
                    data-testid="open-connect-btn"
                  >
                    {s.connectionForm}
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      setError('');
                      setDialog('addZone');
                    }}
                    data-testid="open-add-zone-btn"
                  >
                    + {s.addZone}
                  </button>
                </>
              )}
            </div>

            <div className="inline-row">
              {editable && (
                <>
                  <button
                    type="button"
                    disabled={past.length === 0 || busy}
                    onClick={undo}
                    data-testid="undo-btn"
                  >
                    ↶ {s.undo}
                  </button>
                  <button
                    type="button"
                    disabled={future.length === 0 || busy}
                    onClick={redo}
                    data-testid="redo-btn"
                  >
                    ↷ {s.redo}
                  </button>
                  <button
                    type="button"
                    disabled={busy || !graph.nodes.length}
                    onClick={autoLayout}
                    data-testid="auto-layout-btn"
                  >
                    {t.layout}
                  </button>
                  <button
                    type="button"
                    className="btn-primary"
                    disabled={!dirty || busy}
                    onClick={save}
                    data-testid="save-draft-btn"
                  >
                    {t.save}
                  </button>
                  {diagram?.fourEyes && version.state === 'Draft' && (
                    <button type="button" disabled={busy || dirty} onClick={() => transition('submit')}>
                      {t.submit}
                    </button>
                  )}
                  {version.canApprove && (
                    <button type="button" disabled={busy || dirty} onClick={() => transition('approve')}>
                      {t.approve}
                    </button>
                  )}
                  {(!diagram?.fourEyes || version.state === 'Approved') && (
                    <button
                      type="button"
                      disabled={busy || dirty}
                      onClick={() => transition('publish')}
                      data-testid="publish-release-btn"
                    >
                      {t.publish}
                    </button>
                  )}
                </>
              )}
            </div>
          </section>

          {/* Collapsible Reuse Objects Strip (compact horizontal shelf, never shrinks canvas vertically!) */}
          {editable && reuseOpen && (
            <section className="panel" aria-label={s.reuseStripTitle} data-testid="reuse-palette">
              <div className="inline-row" style={{ justifyContent: 'space-between', marginBottom: 8 }}>
                <strong>{s.reuseStripTitle}</strong>
                <input
                  type="search"
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  placeholder={t.search}
                  aria-label={t.search}
                  style={{ width: 240 }}
                />
              </div>
              <div className="builder-reuse-strip">
                {candidates.map((item) => (
                  <button
                    key={item.id}
                    type="button"
                    draggable
                    disabled={busy}
                    onDragStart={(event) => {
                      event.dataTransfer.setData('application/x-explorer-object', item.id);
                      event.dataTransfer.effectAllowed = 'copy';
                    }}
                    onClick={() => add(item)}
                    aria-label={`${t.add} ${item.title}`}
                    data-testid={`reuse-obj-${item.objectKey}`}
                  >
                    <strong>{item.title}</strong>{' '}
                    <span className="obj-key" style={{ fontSize: '0.72rem' }}>
                      {item.objectKey}
                    </span>
                  </button>
                ))}
                {candidates.length === 0 && <span className="muted">{t.none}</span>}
              </div>
            </section>
          )}

          {/* Full-Width Shared Topology Canvas with Slide-Over ObjectInspector */}
          <TopologyCanvas
            ref={canvasRef}
            nodes={graphNodes}
            edges={graphEdges}
            zones={graph.zones ?? []}
            selectedNodeId={selectedId}
            selectedEdgeId={selectedEdge}
            flowFilter={flowFilter}
            onFlowFilterChange={setFlowFilter}
            findTerm={findTerm}
            onFindTermChange={setFindTerm}
            motion={motion}
            onToggleMotion={() => setMotion((prev) => !prev)}
            animateLabel={t.animate}
            editable={editable}
            busy={busy}
            canvasTestId="builder-topology-stage"
            onNodeSelect={(nodeId) => {
              setSelectedId(nodeId);
              setInspectorOpen(true);
              setUsed(null);
            }}
            onEdgeSelect={(edgeId) => {
              setSelectedEdge(edgeId);
              if (selectedId) setInspectorOpen(true);
            }}
            onNodeDragStart={handleNodeDragStart}
            onNodeDragStop={handleNodeDragStop}
            onNodesPositionChange={handlePositionsChange}
            onConnect={(connection) => {
              setError('');
              setSource(connection.source);
              setTarget(connection.target);
              setDialog('connect');
            }}
            onDropObject={(objId, point) => {
              const item = objects.find((candidate) => candidate.id === objId);
              if (item) add(item, point.x, point.y);
            }}
            inspector={
              <ObjectInspector
                open={inspectorOpen}
                user={user}
                objectId={selectedId}
                fallbackTitle={selected?.title}
                fallbackKey={selected?.key}
                fallbackCategory={selected?.category}
                onClose={() => setInspectorOpen(false)}
                onOpenDetailedView={openDetailedViewWithReturn}
                onOpenSourceDiagram={(nextDiagramId, nextReleaseId) => choose(nextDiagramId, nextReleaseId)}
                returnFocusRef={returnFocusRef}
                extraSections={
                  <>
                    {selected && (
                      <details className="ash-accordion">
                        <summary>{t.whereUsed}</summary>
                        <div className="ash-acc-content">
                          <button
                            type="button"
                            onClick={() =>
                              run(async () => {
                                const ids = await request<string[]>(
                                  `/api/v1/objects/${selected.objectId}/where-used`,
                                  user,
                                );
                                setUsed(diagrams.filter((item) => ids.includes(item.id)));
                              })
                            }
                          >
                            {t.whereUsed}
                          </button>
                          {used &&
                            (used.length ? (
                              <ul className="ash-plain-list">
                                {used.map((item) => (
                                  <li key={item.id}>
                                    <button
                                      type="button"
                                      className="ash-dep-pill"
                                      onClick={() => choose(item.id, item.canEdit ? 'draft' : 'published')}
                                    >
                                      {item.title}
                                    </button>
                                  </li>
                                ))}
                              </ul>
                            ) : (
                              <p className="muted">{t.none}</p>
                            ))}
                        </div>
                      </details>
                    )}

                    {editable && selected && (
                      <details className="ash-accordion" open>
                        <summary>
                          {t.positionX} / {t.positionY}
                        </summary>
                        <div className="ash-acc-content">
                          <div className="ash-dialog-grid-2">
                            {(['x', 'y'] as const).map((axis) => (
                              <label key={axis}>
                                {axis === 'x' ? t.positionX : t.positionY}
                                <input
                                  type="number"
                                  value={Math.round(selected[axis])}
                                  onChange={(event) => {
                                    const coordinate = event.target.valueAsNumber;
                                    if (Number.isFinite(coordinate))
                                      change({
                                        ...graph,
                                        nodes: graph.nodes.map((item) =>
                                          item === selected ? { ...item, [axis]: coordinate } : item,
                                        ),
                                      });
                                  }}
                                />
                              </label>
                            ))}
                          </div>
                          <button
                            type="button"
                            onClick={() => {
                              change({
                                ...graph,
                                nodes: graph.nodes.filter((item) => item !== selected),
                                edges: graph.edges.filter(
                                  (item) =>
                                    item.sourceId !== selected.objectId &&
                                    item.targetId !== selected.objectId,
                                ),
                              });
                              setSelectedId('');
                              setInspectorOpen(false);
                            }}
                          >
                            {t.remove}
                          </button>
                        </div>
                      </details>
                    )}

                    {editable && graph.edges.length > 0 && (
                      <details className="ash-accordion" open={Boolean(edge)}>
                        <summary>{t.selectedEdge}</summary>
                        <div className="ash-acc-content">
                          <label>
                            {t.selectedEdge}
                            <select
                              value={selectedEdge}
                              onChange={(event) => setSelectedEdge(event.target.value)}
                            >
                              <option value="">{t.selectedEdge}</option>
                              {graph.edges.map((item) => (
                                <option key={item.relationshipId} value={item.relationshipId}>
                                  {item.type} ·{' '}
                                  {graph.nodes.find((node) => node.objectId === item.sourceId)?.key} →{' '}
                                  {graph.nodes.find((node) => node.objectId === item.targetId)?.key}
                                </option>
                              ))}
                            </select>
                          </label>
                          {edge && (
                            <>
                              <label>
                                {t.flowStyle}
                                <select
                                  value={edge.style}
                                  onChange={(event) => {
                                    const nextStyle = styles.find((value) => value === event.target.value);
                                    if (nextStyle)
                                      change({
                                        ...graph,
                                        edges: graph.edges.map((item) =>
                                          item === edge ? { ...item, style: nextStyle } : item,
                                        ),
                                      });
                                  }}
                                >
                                  {styles.map((style) => (
                                    <option key={style} value={style}>
                                      {t[style]}
                                    </option>
                                  ))}
                                </select>
                              </label>
                              <button
                                type="button"
                                onClick={() =>
                                  change({ ...graph, edges: graph.edges.filter((item) => item !== edge) })
                                }
                              >
                                {t.removeEdge}
                              </button>
                            </>
                          )}
                        </div>
                      </details>
                    )}
                  </>
                }
              />
            }
          />
        </div>
      )}

      {/* Context-Sensitive Modal Dialogs */}
      {dialog && (
        <div
          className="ash-modal-backdrop"
          role="dialog"
          aria-modal="true"
          data-testid={`builder-dialog-${dialog}`}
          onClick={(e) => {
            if (e.target === e.currentTarget) setDialog(null);
          }}
          onKeyDown={(e) => {
            if (e.key === 'Escape') setDialog(null);
          }}
        >
          <div className="ash-modal">
            <div className="panel-header">
              <h2>
                {dialog === 'newDiagram'
                  ? t.createDiagram
                  : dialog === 'createObject'
                    ? t.createObject
                    : dialog === 'connect'
                      ? t.connect
                      : dialog === 'addZone'
                        ? s.addZone
                        : s.previousVersions}
              </h2>
              <button type="button" onClick={() => setDialog(null)}>
                {s.close}
              </button>
            </div>
            {error && (
              <p className="banner banner-error" role="alert" style={{ marginTop: 10, marginBottom: 0 }}>
                {error}
              </p>
            )}

            {dialog === 'newDiagram' && (
              <form onSubmit={createDiagram} className="ash-dialog-form">
                <label>
                  {t.diagramTitle}
                  <input name="title" required maxLength={200} />
                </label>
                <label>
                  {t.workspace}
                  <select name="workspace">
                    {workspaces
                      .filter((workspace) => workspace.callerRole !== 'Viewer')
                      .map((workspace) => (
                        <option key={workspace.id} value={workspace.id}>
                          {workspace.name}
                        </option>
                      ))}
                  </select>
                </label>
                <label>
                  {t.policy}
                  <select name="policy">
                    <option value="direct">{t.direct}</option>
                    <option value="review">{t.review}</option>
                  </select>
                </label>
                <button type="submit" className="btn-primary" disabled={busy}>
                  {t.createDiagram}
                </button>
              </form>
            )}

            {dialog === 'createObject' && (
              <form onSubmit={createObject} className="ash-dialog-form">
                <div className="ash-dialog-grid-2">
                  <label>
                    {t.objectKey}
                    <input name="key" required maxLength={64} placeholder="SVC-SYNTH-01" />
                  </label>
                  <label>
                    {t.objectType}
                    <select name="type">
                      {types.map((type) => (
                        <option key={type.id} value={type.key}>
                          {type.name}
                        </option>
                      ))}
                    </select>
                  </label>
                </div>
                <label>
                  {t.objectName}
                  <input name="title" required maxLength={200} />
                </label>
                <label>
                  {t.owner}
                  <input name="ownerTeam" maxLength={120} />
                </label>
                <button type="submit" className="btn-primary" disabled={busy}>
                  {t.createObject}
                </button>
              </form>
            )}

            {dialog === 'connect' && (
              <form onSubmit={connect} className="ash-dialog-form">
                <div className="ash-dialog-grid-2">
                  <label>
                    {t.source}
                    <select
                      required
                      value={source}
                      onChange={(e) => {
                        setError('');
                        setSource(e.target.value);
                      }}
                    >
                      <option value="">{t.source}</option>
                      {graph.nodes.map((item) => {
                        const typeKey = objectById.get(item.objectId)?.objectTypeKey;
                        return (
                          <option key={item.objectId} value={item.objectId}>
                            {typeKey ? `${item.title} (${typeKey})` : item.title}
                          </option>
                        );
                      })}
                    </select>
                  </label>
                  <label>
                    {t.target}
                    <select
                      required
                      value={target}
                      onChange={(e) => {
                        setError('');
                        setTarget(e.target.value);
                      }}
                    >
                      <option value="">{t.target}</option>
                      {graph.nodes.map((item) => {
                        const typeKey = objectById.get(item.objectId)?.objectTypeKey;
                        return (
                          <option key={item.objectId} value={item.objectId}>
                            {typeKey ? `${item.title} (${typeKey})` : item.title}
                          </option>
                        );
                      })}
                    </select>
                  </label>
                </div>
                <div className="inline-row" style={{ justifyContent: 'space-between' }}>
                  {sourceTypeKey && targetTypeKey ? (
                    <span className="muted" style={{ fontSize: '0.78rem' }} data-testid="connect-types-hint">
                      {t.compatibleTypesHint}: <strong>{sourceTypeKey}</strong> →{' '}
                      <strong>{targetTypeKey}</strong> ({compatibleRelationshipTypes.length})
                    </span>
                  ) : (
                    <span />
                  )}
                  <button
                    type="button"
                    disabled={!source || !target}
                    data-testid="swap-connect-direction-btn"
                    onClick={() => {
                      setError('');
                      setSource(target);
                      setTarget(source);
                    }}
                  >
                    ⇄ {t.swapDirection}
                  </button>
                </div>
                {source && target && source !== target && compatibleRelationshipTypes.length === 0 && (
                  <p
                    className="banner banner-error"
                    role="status"
                    style={{ margin: 0 }}
                    data-testid="no-compatible-rel-hint"
                  >
                    {t.noCompatibleRelationships}
                  </p>
                )}
                <div className="ash-dialog-grid-2">
                  <label>
                    {t.relationshipType}
                    <select
                      name="type"
                      required
                      value={connectRelType}
                      disabled={compatibleRelationshipTypes.length === 0}
                      onChange={(e) => {
                        setError('');
                        setConnectRelType(e.target.value);
                      }}
                    >
                      {compatibleRelationshipTypes.map((item) => (
                        <option key={item.id} value={item.key}>
                          {item.name}
                        </option>
                      ))}
                    </select>
                  </label>
                  <label>
                    {t.flowStyle}
                    <select name="style" defaultValue="animated">
                      {styles.map((style) => (
                        <option key={style} value={style}>
                          {t[style]}
                        </option>
                      ))}
                    </select>
                  </label>
                </div>
                <label>
                  {messages.map.protocol}
                  <input name="protocol" placeholder="HTTPS / gRPC / PostgreSQL-TLS" />
                </label>
                <button
                  type="submit"
                  className="btn-primary"
                  disabled={busy || !source || !target || source === target || !connectRelType}
                  data-testid="submit-connect-btn"
                >
                  {t.connect}
                </button>
              </form>
            )}

            {dialog === 'addZone' && (
              <form onSubmit={addZone} className="ash-dialog-form">
                <label>
                  {s.zoneName}
                  <input
                    value={newZoneLabel}
                    onChange={(e) => setNewZoneLabel(e.target.value)}
                    placeholder="SERVICE LAYER"
                    maxLength={120}
                    required
                  />
                </label>
                <button type="submit" className="btn-primary" disabled={busy} data-testid="add-zone-btn">
                  + {s.addZone}
                </button>
                {(graph.zones?.length ?? 0) > 0 && (
                  <ul className="ash-plain-list" style={{ marginTop: 8 }}>
                    {(graph.zones ?? []).map((z) => (
                      <li key={z.id} className="rel-item">
                        <span>{z.label}</span>
                        <button
                          type="button"
                          onClick={() =>
                            change({
                              ...graph,
                              zones: (graph.zones ?? []).filter((item) => item.id !== z.id),
                            })
                          }
                        >
                          ×
                        </button>
                      </li>
                    ))}
                  </ul>
                )}
              </form>
            )}

            {dialog === 'versions' && (
              <div className="ash-table-wrap" style={{ marginTop: 12 }}>
                <table className="ash-table">
                  <thead>
                    <tr>
                      <th>{t.release}</th>
                      <th>{messages.map.publishedAt}</th>
                      <th>{s.openTopology}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {history.map((rel) => (
                      <tr key={rel.id}>
                        <td>
                          <strong>v{rel.version}</strong>
                        </td>
                        <td>{new Date(rel.publishedAt).toISOString().slice(0, 10)}</td>
                        <td>
                          <button
                            type="button"
                            onClick={() => {
                              choose(id, rel.id);
                              setDialog(null);
                            }}
                          >
                            {s.openTopology}
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      )}
    </main>
  );
}
