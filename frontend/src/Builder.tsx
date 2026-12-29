import {
  Background,
  Controls,
  MarkerType,
  MiniMap,
  Position,
  ReactFlow,
  ReactFlowProvider,
  useReactFlow,
  type Edge,
  type Node,
  type NodeProps,
} from '@xyflow/react';
import { type FormEvent, memo, useEffect, useMemo, useRef, useState } from 'react';
import { catalogApi, request } from './api/client';
import type {
  BuilderZoneDto,
  CatalogObjectDetail,
  CatalogObjectSummary,
  DevIdentitySummary,
  ObjectTypeDto,
  RelationshipDto,
  RelationshipTypeDto,
  WorkspaceDto,
} from './api/types';
import { AppShell } from './components/AppShell';
import { useLocale } from './i18n/locales';
import { useTheme } from './theme';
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

const styles: Style[] = ['solid', 'dashed', 'animated'];
const colors: Record<string, string> = {
  access: '#0A64C8',
  api: '#0050A1',
  data: '#A15C0B',
  auth: '#6145A3',
  events: '#087B83',
};
const catGlyph: Record<string, string> = {
  access: 'GW',
  api: 'AP',
  data: 'DB',
  auth: 'ID',
  events: 'EV',
};
const empty: Graph = { nodes: [], edges: [], zones: [] };

type ZoneNodeData = { label: string; color?: string | null };

const ZoneNode = memo(function ZoneNode({ data }: NodeProps<Node<ZoneNodeData>>) {
  return (
    <div
      className="ash-zone-box"
      style={{ borderColor: data.color || 'var(--line)' }}
      data-testid="builder-zone-box"
    >
      <span className="ash-zone-label">{data.label}</span>
    </div>
  );
});

const BUILDER_NODE_TYPES = { zone: ZoneNode };

export default function Builder() {
  const { messages } = useLocale();
  const t = messages.builder;
  const tc = messages.common;
  const tMap = messages.map;
  const params = useMemo(() => new URLSearchParams(location.search), []);
  const returnTo = params.get('returnTo') ?? '';
  const initialDiagramId = params.get('diagram') ?? '';
  const initialRelease = params.get('release') ?? '';
  const initialHighlightNode = params.get('highlightNode') ?? '';
  const initialHighlightEdge = params.get('highlightEdge') ?? '';
  const initialUserParam = params.get('user') ?? '';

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
      onUserChange={setUser}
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
              initialView={initialRelease || (initialDiagramId ? 'published' : 'draft')}
              initialHighlightNode={initialHighlightNode}
              initialHighlightEdge={initialHighlightEdge}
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
}: {
  user: string;
  initialDiagramId?: string;
  initialView?: string;
  initialHighlightNode?: string;
  initialHighlightEdge?: string;
}) {
  const { messages } = useLocale();
  const { theme } = useTheme();
  const t = messages.builder;
  const s = messages.shell;
  const [workspaces, setWorkspaces] = useState<WorkspaceDto[]>([]);
  const [types, setTypes] = useState<ObjectTypeDto[]>([]);
  const [relationshipTypes, setRelationshipTypes] = useState<RelationshipTypeDto[]>([]);
  const [objects, setObjects] = useState<CatalogObjectSummary[]>([]);
  const [diagrams, setDiagrams] = useState<Diagram[]>([]);
  const [id, setId] = useState(initialDiagramId);
  const [view, setView] = useState(initialView);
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
  const [findTerm, setFindTerm] = useState('');
  const [flowFilter, setFlowFilter] = useState<string>('');
  const [newZoneLabel, setNewZoneLabel] = useState('');
  const [selectedId, setSelectedId] = useState('');
  const [selectedDetails, setSelectedDetails] = useState<CatalogObjectDetail | null>(null);
  const [selectedEdge, setSelectedEdge] = useState('');
  const [used, setUsed] = useState<Diagram[] | null>(null);
  const [source, setSource] = useState('');
  const [target, setTarget] = useState('');
  const [motion, setMotion] = useState(() => !matchMedia('(prefers-reduced-motion: reduce)').matches);
  const publishKey = useRef<string | null>(null);
  const pendingHighlight = useRef({ node: initialHighlightNode, edge: initialHighlightEdge });
  const { screenToFlowPosition, fitView } = useReactFlow();

  const selected = graph.nodes.find((item) => item.objectId === selectedId);
  const edge = graph.edges.find((item) => item.relationshipId === selectedEdge);
  const diagram = diagrams.find((item) => item.id === id);
  const workspaceId = diagram?.workspaceId;
  const editable = Boolean(diagram?.canEdit && view === 'draft' && version);
  const base = `/api/v1/diagrams/${id}`;
  const reloadDiagrams = () => request<Diagram[]>('/api/v1/diagrams', user);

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
    setSelectedDetails(null);
    if (!selectedId) return;
    let active = true;
    catalogApi
      .getObjectDetail(user, selectedId, false)
      .then((detail) => {
        if (active) setSelectedDetails(detail);
      })
      .catch((err: Error) => {
        if (active) setError(err.message);
      });
    return () => {
      active = false;
    };
  }, [user, selectedId]);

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
        }
        if (hl.edge && next.graph.edges.some((e) => e.relationshipId === hl.edge)) {
          setSelectedEdge(hl.edge);
        }
        pendingHighlight.current = { node: '', edge: '' };
      })
      .catch((err: Error) => {
        if (active) setError(err.message);
      });
    return () => {
      active = false;
    };
  }, [base, id, user, view]);

  const nodes: Node[] = useMemo(() => {
    const q = findTerm.trim().toLowerCase();
    const zoneNodes: Node[] = (graph.zones ?? []).map((z) => ({
      id: `zone:${z.id}`,
      type: 'zone',
      position: { x: z.x, y: z.y },
      style: { width: z.width, height: z.height, zIndex: -1, pointerEvents: editable ? 'auto' : 'none' },
      draggable: editable && !busy,
      selectable: false,
      data: { label: z.label, color: z.color },
    }));

    const objectNodes: Node[] = graph.nodes.map((n) => {
      const accent = colors[n.category] ?? '#0A64C8';
      const matchesFind = !q || n.title.toLowerCase().includes(q) || n.key.toLowerCase().includes(q);
      return {
        id: n.objectId,
        data: {
          label: (
            <div className="ash-topo-node" style={{ borderColor: accent, opacity: matchesFind ? 1 : 0.35 }}>
              <span
                className="ash-node-icon"
                style={{ background: `${accent}18`, color: accent, border: `1px solid ${accent}44` }}
                aria-hidden="true"
              >
                {catGlyph[n.category] ?? 'ND'}
              </span>
              <span className="ash-node-body">
                <span className="ash-node-title">{n.title}</span>
                <span className="ash-node-sub">{n.key}</span>
                <span className="ash-node-mode">{s.logicalMode}</span>
              </span>
            </div>
          ),
        },
        position: { x: n.x, y: n.y },
        sourcePosition: Position.Right,
        targetPosition: Position.Left,
        selected: n.objectId === selectedId,
        style: {
          border: 'none',
          background: 'transparent',
          padding: 0,
          width: 'auto',
          boxShadow: 'none',
        },
        ariaLabel: `${n.title}, ${n.key}`,
      };
    });

    return [...zoneNodes, ...objectNodes];
  }, [graph.zones, graph.nodes, selectedId, findTerm, editable, busy, s.logicalMode]);

  const edges: Edge[] = useMemo(
    () =>
      graph.edges
        .filter((e) => !flowFilter || e.category === flowFilter)
        .map((e) => {
          const stroke = colors[e.category] ?? '#0A64C8';
          return {
            id: e.relationshipId,
            type: 'smoothstep',
            source: e.sourceId,
            target: e.targetId,
            label: e.type,
            selected: e.relationshipId === selectedEdge,
            animated: motion && e.style === 'animated',
            markerEnd: { type: MarkerType.ArrowClosed, color: stroke },
            style: {
              stroke,
              strokeWidth: e.relationshipId === selectedEdge ? 3 : 2,
              strokeDasharray: e.style === 'dashed' ? '7 5' : undefined,
            },
          };
        }),
    [graph.edges, flowFilter, motion, selectedEdge],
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

  function change(next: Graph) {
    setPast((prev) => [...prev.slice(-24), graph]);
    setFuture([]);
    setGraph(next);
    setDirty(true);
    publishKey.current = null;
  }

  function undo() {
    if (past.length === 0 || !editable) return;
    const previous = past[past.length - 1];
    setPast((prev) => prev.slice(0, -1));
    setFuture((prev) => [graph, ...prev.slice(0, 24)]);
    setGraph(previous);
    setDirty(true);
    publishKey.current = null;
  }

  function redo() {
    if (future.length === 0 || !editable) return;
    const next = future[0];
    setFuture((prev) => prev.slice(1));
    setPast((prev) => [...prev.slice(-24), graph]);
    setGraph(next);
    setDirty(true);
    publishKey.current = null;
  }

  function add(
    object: CatalogObjectSummary,
    x = 40 + (graph.nodes.length % 4) * 230,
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
    setUsed(null);
  }

  function addZone(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const label = newZoneLabel.trim();
    if (!editable || !label) return;
    const existingCount = graph.zones?.length ?? 0;
    const zone: BuilderZoneDto = {
      id: `z-${crypto.randomUUID().slice(0, 8)}`,
      label: label.toUpperCase(),
      x: 40 + (existingCount % 3) * 320,
      y: 40 + Math.floor(existingCount / 3) * 240,
      width: 300,
      height: 210,
      color: '#0A64C8',
    };
    change({ ...graph, zones: [...(graph.zones ?? []), zone] });
    setNewZoneLabel('');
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
        description: '',
        ownerTeam: '',
        environment: 'Synthetic',
      });
      add(result.object);
      setObjects((previous) => [...previous, result.object]);
      form.reset();
    });
  }

  async function connect(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!diagram || !source || !target || source === target) return;
    const data = new FormData(event.currentTarget);
    const relationshipType = String(data.get('type'));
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
          relationshipKey: `LINK-${crypto.randomUUID()}`,
          relationshipTypeKey: relationshipType,
          sourceObjectId: source,
          targetObjectId: target,
          workspaceId: diagram.workspaceId,
          protocol: '',
          channelOrPort: '',
          purpose: '',
          criticality: 'Standard',
          classification: 'Internal',
        }));
      if (graph.edges.some((item) => item.relationshipId === relationship.id)) return;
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
            style: 'solid',
          },
        ],
      });
      setSelectedEdge(relationship.id);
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
      if (action === 'publish') publishKey.current ??= crypto.randomUUID();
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

  async function autoLayout() {
    await run(async () => {
      const { default: ELK } = await import('elkjs/lib/elk.bundled.js');
      const layout = await new ELK().layout({
        id: 'diagram',
        layoutOptions: {
          'elk.algorithm': 'layered',
          'elk.direction': 'RIGHT',
          'elk.spacing.nodeNode': '48',
          'elk.layered.spacing.nodeNodeBetweenLayers': '110',
        },
        children: graph.nodes.map((node) => ({ id: node.objectId, width: 210, height: 80 })),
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
      requestAnimationFrame(() => {
        void fitView();
      });
    });
  }

  const candidates = objects.filter((item) => {
    const matches = `${item.objectKey} ${item.title}`.toLowerCase().includes(search.toLowerCase());
    return matches && !graph.nodes.some((node) => node.objectId === item.id);
  });

  const flowChips = [
    { key: 'access', label: s.flowAccess, color: colors.access },
    { key: 'auth', label: s.flowAuth, color: colors.auth },
    { key: 'api', label: s.flowApi, color: colors.api },
    { key: 'events', label: s.flowEvents, color: colors.events },
    { key: 'data', label: s.flowData, color: colors.data },
  ];

  return (
    <main id="builder-content">
      <section className="panel builder-toolbar" aria-label={t.diagram}>
        <label>
          {t.diagram}
          <select
            value={id}
            disabled={busy}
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
            <select value={view} disabled={busy} onChange={(event) => choose(id, event.target.value)}>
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
        {workspaces.some((workspace) => workspace.callerRole !== 'Viewer') && (
          <form onSubmit={createDiagram} className="builder-toolbar">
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
            <button type="submit" disabled={busy}>
              {t.createDiagram}
            </button>
          </form>
        )}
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
        <div className={`builder-grid${editable ? ' with-palette' : ''}`}>
          {editable && (
            <aside className="panel builder-sidebar">
              <h2>{s.reuseStripTitle}</h2>
              <label>
                {t.search}
                <input type="search" value={search} onChange={(e) => setSearch(e.target.value)} />
              </label>
              <ul className="builder-catalog">
                {candidates.map((item) => (
                  <li key={item.id}>
                    <button
                      type="button"
                      draggable
                      disabled={busy}
                      onDragStart={(event) => {
                        event.dataTransfer.setData('application/x-explorer-object', item.id);
                        event.dataTransfer.effectAllowed = 'copy';
                      }}
                      onClick={() => add(item)}
                      aria-label={`${t.add} ${item.title}`}
                    >
                      <strong>{item.title}</strong>
                      <small className="obj-key">{item.objectKey}</small>
                    </button>
                  </li>
                ))}
              </ul>
              <details>
                <summary>{t.createObject}</summary>
                <form onSubmit={createObject}>
                  <label>
                    {t.objectKey}
                    <input name="key" required maxLength={64} />
                  </label>
                  <label>
                    {t.objectName}
                    <input name="title" required maxLength={200} />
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
                  <button type="submit" disabled={busy}>
                    {t.createObject}
                  </button>
                </form>
              </details>
              <details>
                <summary>{s.addZone}</summary>
                <form onSubmit={addZone}>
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
                  <button type="submit" disabled={busy} data-testid="add-zone-btn">
                    + {s.addZone}
                  </button>
                </form>
                {(graph.zones?.length ?? 0) > 0 && (
                  <ul className="odetail-list">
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
              </details>
            </aside>
          )}
          <section className="panel" aria-label={t.title}>
            <div className="builder-toolbar" style={{ justifyContent: 'space-between' }}>
              <div className="inline-row">
                <span className="ash-badge">
                  {
                    { Draft: t.draft, InReview: t.inReview, Approved: t.approved, Published: t.published }[
                      version.state
                    ]
                  }{' '}
                  · {version.version}
                </span>
                {dirty && (
                  <span role="status" className="ash-badge ash-badge-warn">
                    {t.lastEdit}
                  </span>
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
                    <button type="button" className="btn-primary" disabled={!dirty || busy} onClick={save}>
                      {t.save}
                    </button>
                    <button type="button" disabled={busy || !graph.nodes.length} onClick={autoLayout}>
                      {t.layout}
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
                      <button type="button" disabled={busy || dirty} onClick={() => transition('publish')}>
                        {t.publish}
                      </button>
                    )}
                  </>
                )}
              </div>
            </div>

            <div className="builder-toolbar" style={{ marginTop: 10, justifyContent: 'space-between' }}>
              <fieldset className="ash-flow-chips" aria-label={s.trafficFlows}>
                {flowChips.map((chip) => (
                  <button
                    key={chip.key}
                    type="button"
                    className="ash-flow-chip"
                    aria-pressed={flowFilter === chip.key}
                    onClick={() => setFlowFilter((prev) => (prev === chip.key ? '' : chip.key))}
                  >
                    <span className="ash-flow-swatch" style={{ background: chip.color }} aria-hidden="true" />
                    {chip.label}
                  </button>
                ))}
                {flowFilter && (
                  <button type="button" className="ash-flow-chip" onClick={() => setFlowFilter('')}>
                    {s.showAllFlows}
                  </button>
                )}
              </fieldset>

              <div className="inline-row">
                <input
                  type="search"
                  value={findTerm}
                  onChange={(e) => setFindTerm(e.target.value)}
                  placeholder={s.findOnDiagram}
                  aria-label={s.findOnDiagram}
                  style={{ width: 170 }}
                />
                <button type="button" aria-pressed={motion} onClick={() => setMotion(!motion)}>
                  {t.animate}
                </button>
              </div>
            </div>

            <div className="builder-canvas ash-graph-canvas">
              <ReactFlow
                nodes={nodes}
                edges={edges}
                nodeTypes={BUILDER_NODE_TYPES}
                colorMode={theme}
                fitView
                snapToGrid
                snapGrid={[20, 20]}
                onlyRenderVisibleElements
                nodesDraggable={editable && !busy}
                nodesConnectable={editable && !busy}
                deleteKeyCode={null}
                onNodeClick={(_, node) => {
                  if (node.id.startsWith('zone:')) return;
                  setSelectedId(node.id);
                  setUsed(null);
                }}
                onEdgeClick={(_, item) => setSelectedEdge(item.id)}
                onNodesChange={(changes) => {
                  const selectedNode = changes.find(
                    (item) => item.type === 'select' && item.selected && !item.id.startsWith('zone:'),
                  );
                  if (selectedNode && selectedNode.type === 'select' && selectedNode.id !== selectedId) {
                    setSelectedId(selectedNode.id);
                    setUsed(null);
                  }
                  if (editable && changes.some((item) => item.type === 'position' && item.position)) {
                    const positions = new Map(
                      changes.flatMap((item) =>
                        item.type === 'position' && item.position ? [[item.id, item.position] as const] : [],
                      ),
                    );
                    change({
                      ...graph,
                      nodes: graph.nodes.map((item) => ({ ...item, ...positions.get(item.objectId) })),
                      zones: (graph.zones ?? []).map((z) => {
                        const pos = positions.get(`zone:${z.id}`);
                        return pos ? { ...z, x: pos.x, y: pos.y } : z;
                      }),
                    });
                  }
                }}
                onEdgesChange={(changes) => {
                  const nextEdge = changes.find((item) => item.type === 'select' && item.selected);
                  if (nextEdge && nextEdge.type === 'select' && nextEdge.id !== selectedEdge) {
                    setSelectedEdge(nextEdge.id);
                  }
                }}
                onConnect={(connection) => {
                  if (connection.source.startsWith('zone:') || connection.target.startsWith('zone:')) return;
                  setSource(connection.source);
                  setTarget(connection.target);
                }}
                onDragOver={(event) => {
                  if (editable) event.preventDefault();
                }}
                onDrop={(event) => {
                  event.preventDefault();
                  const item = objects.find(
                    (candidate) =>
                      candidate.id === event.dataTransfer.getData('application/x-explorer-object'),
                  );
                  if (item) {
                    const point = screenToFlowPosition({ x: event.clientX, y: event.clientY });
                    add(item, point.x, point.y);
                  }
                }}
              >
                <Background gap={20} />
                <Controls showInteractive={false} />
                <MiniMap pannable zoomable />
              </ReactFlow>
            </div>
            {editable && (
              <form className="builder-toolbar" onSubmit={connect}>
                <label>
                  {t.source}
                  <select required value={source} onChange={(event) => setSource(event.target.value)}>
                    <option value="">{t.source}</option>
                    {graph.nodes.map((item) => (
                      <option key={item.objectId} value={item.objectId}>
                        {item.title}
                      </option>
                    ))}
                  </select>
                </label>
                <label>
                  {t.target}
                  <select required value={target} onChange={(event) => setTarget(event.target.value)}>
                    <option value="">{t.target}</option>
                    {graph.nodes.map((item) => (
                      <option key={item.objectId} value={item.objectId}>
                        {item.title}
                      </option>
                    ))}
                  </select>
                </label>
                <label>
                  {t.relationshipType}
                  <select name="type">
                    {relationshipTypes.map((item) => (
                      <option key={item.id} value={item.key}>
                        {item.name}
                      </option>
                    ))}
                  </select>
                </label>
                <button type="submit" disabled={busy || !source || !target || source === target}>
                  {t.connect}
                </button>
              </form>
            )}
          </section>
          <aside className="ash-drawer builder-sidebar" aria-label={s.objectDetailsDrawer}>
            <h2>{s.objectDetailsDrawer}</h2>
            <label>
              {t.details}
              <select
                value={selectedId}
                onChange={(event) => {
                  setSelectedId(event.target.value);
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
            {selected && (
              <>
                <div>
                  <span className="eyebrow">{selected.category}</span>
                  <strong>{selected.title}</strong>
                  <small className="obj-key">{selected.key}</small>
                </div>

                <div className="inline-row">
                  <a
                    href={`/object-detail?id=${encodeURIComponent(selected.objectId)}&user=${encodeURIComponent(user)}&from=builder`}
                    className="btn-primary"
                    style={{
                      textDecoration: 'none',
                      padding: '7px 12px',
                      borderRadius: 8,
                      fontSize: '0.82rem',
                    }}
                    data-testid="builder-open-detail"
                  >
                    {t.openDetailedView}
                  </a>
                  <a
                    href={`/enterprise-map?focus=${encodeURIComponent(selected.objectId)}&user=${encodeURIComponent(user)}`}
                    style={{
                      textDecoration: 'none',
                      padding: '7px 10px',
                      borderRadius: 8,
                      fontSize: '0.82rem',
                      border: '1px solid var(--line)',
                    }}
                  >
                    {messages.map.exploreDependencies}
                  </a>
                </div>

                {selectedDetails?.object.id === selected.objectId && (
                  <details className="ash-accordion" open>
                    <summary>{t.catalogDetails}</summary>
                    <section aria-label={t.catalogDetails} style={{ marginTop: 8 }}>
                      <p className="muted" style={{ marginTop: 0 }}>
                        {selectedDetails.description}
                      </p>
                      <dl>
                        <dt>{t.classification}</dt>
                        <dd>{selectedDetails.object.classification}</dd>
                        <dt>{t.owner}</dt>
                        <dd>{selectedDetails.object.ownerTeam}</dd>
                      </dl>
                    </section>
                  </details>
                )}

                <details className="ash-accordion" open>
                  <summary>
                    {t.whereUsed} {used ? `(${used.length})` : ''}
                  </summary>
                  <div style={{ marginTop: 8 }}>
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
                        <ul className="odetail-list">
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

                {editable && (
                  <details className="ash-accordion" open>
                    <summary>
                      {t.positionX} / {t.positionY}
                    </summary>
                    <div style={{ display: 'grid', gap: 8, marginTop: 8 }}>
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
                      <button
                        type="button"
                        onClick={() => {
                          change({
                            ...graph,
                            nodes: graph.nodes.filter((item) => item !== selected),
                            edges: graph.edges.filter(
                              (item) =>
                                item.sourceId !== selected.objectId && item.targetId !== selected.objectId,
                            ),
                          });
                          setSelectedId('');
                        }}
                      >
                        {t.remove}
                      </button>
                    </div>
                  </details>
                )}
              </>
            )}
            {editable && graph.edges.length > 0 && (
              <details className="ash-accordion" open>
                <summary>{t.selectedEdge}</summary>
                <div style={{ display: 'grid', gap: 8, marginTop: 8 }}>
                  <label>
                    {t.selectedEdge}
                    <select value={selectedEdge} onChange={(event) => setSelectedEdge(event.target.value)}>
                      <option value="">{t.selectedEdge}</option>
                      {graph.edges.map((item) => (
                        <option key={item.relationshipId} value={item.relationshipId}>
                          {item.type} · {graph.nodes.find((node) => node.objectId === item.sourceId)?.key} →{' '}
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
                            const style = styles.find((value) => value === event.target.value);
                            if (style)
                              change({
                                ...graph,
                                edges: graph.edges.map((item) => (item === edge ? { ...item, style } : item)),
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
          </aside>
        </div>
      )}
    </main>
  );
}
