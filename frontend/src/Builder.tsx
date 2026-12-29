import {
  Background,
  Controls,
  MarkerType,
  MiniMap,
  ReactFlow,
  ReactFlowProvider,
  useReactFlow,
  type Node,
  type Edge,
} from '@xyflow/react';
import { type FormEvent, useEffect, useMemo, useRef, useState } from 'react';
import { catalogApi, request } from './api/client';
import type {
  CatalogObjectSummary,
  CatalogObjectDetail,
  DevIdentitySummary,
  ObjectTypeDto,
  RelationshipDto,
  RelationshipTypeDto,
  WorkspaceDto,
} from './api/types';
import { LocaleSwitcher, useLocale } from './i18n/locales';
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
type Graph = { nodes: Placement[]; edges: Link[] };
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
  access: '#7daeff',
  api: '#45e7ff',
  data: '#4ee7b5',
  auth: '#bc96ff',
  events: '#ff82d9',
};
const empty: Graph = { nodes: [], edges: [] };

export default function Builder() {
  const { locale, setLocale, messages } = useLocale();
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
    <div className="app-shell builder">
      <a className="skip-link" href="#builder-content">
        {t.skipToBuilder}
      </a>
      <header className="topbar">
        <div>
          <nav className="inline-row" aria-label={tc.navPrimary}>
            <a href="/">{t.catalog}</a>
            <a href="/enterprise-map">{tMap.title}</a>
            <a href="/object-detail">{tc.objectDetail}</a>
            {returnTo && (
              <a
                href={`/enterprise-map?restore=${encodeURIComponent(returnTo)}`}
                className="pill"
                data-testid="back-to-enterprise-map"
              >
                ← {tMap.backToMap}
              </a>
            )}
          </nav>
          <h1>{t.title}</h1>
        </div>
        <div className="topbar-controls">
          <LocaleSwitcher locale={locale} onChange={setLocale} label={tc.languageLabel} />
          <span className="pill">{t.synthetic}</span>
          <label>
            {t.identity}{' '}
            <select value={user} onChange={(event) => setUser(event.target.value)}>
              {identities.map((item) => (
                <option key={item.userId} value={item.userId}>
                  {item.displayName}
                </option>
              ))}
            </select>
          </label>
        </div>
      </header>
      {error && <p role="alert">{error}</p>}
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
  const t = messages.builder;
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
  const [error, setError] = useState('');
  const [status, setStatus] = useState('');
  const [busy, setBusy] = useState(false);
  const [dirty, setDirty] = useState(false);
  const [search, setSearch] = useState('');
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
    const change = () => setMotion(!media.matches);
    media.addEventListener('change', change);
    return () => media.removeEventListener('change', change);
  }, []);

  useEffect(() => {
    if (!id) return;
    let active = true;
    const path = view === 'draft' || view === 'published' ? view : `releases/${view}`;
    setVersion(null);
    setGraph(empty);
    setSelectedId('');
    setSelectedEdge('');
    setUsed(null);
    setDirty(false);
    publishKey.current = null;
    Promise.all([request<Version>(`${base}/${path}`, user), request<Release[]>(`${base}/releases`, user)])
      .then(([next, releases]) => {
        if (!active) return;
        setVersion(next);
        setGraph(next.graph);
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

  const nodes: Node[] = useMemo(
    () =>
      graph.nodes.map((n) => ({
        id: n.objectId,
        data: {
          label: (
            <>
              <strong>{n.title}</strong>
              <small>{n.key}</small>
            </>
          ),
        },
        position: { x: n.x, y: n.y },
        selected: n.objectId === selectedId,
        style: { borderColor: colors[n.category] ?? '#7daeff' },
        ariaLabel: `${n.title}, ${n.key}`,
      })),
    [graph.nodes, selectedId],
  );
  const edges: Edge[] = useMemo(
    () =>
      graph.edges.map((e) => ({
        id: e.relationshipId,
        source: e.sourceId,
        target: e.targetId,
        label: e.type,
        selected: e.relationshipId === selectedEdge,
        animated: motion && e.style === 'animated',
        markerEnd: { type: MarkerType.ArrowClosed, color: colors[e.category] ?? '#7daeff' },
        style: {
          stroke: colors[e.category] ?? '#7daeff',
          strokeWidth: 2,
          strokeDasharray: e.style === 'dashed' ? '7 5' : undefined,
        },
      })),
    [graph.edges, motion, selectedEdge],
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
  function choose(nextId: string, nextView: string) {
    if (dirty && !confirm(t.discard)) return;
    if (nextId === id && nextView === view) return;
    setHistory([]);
    setVersion(null);
    setGraph(empty);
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
      const result = await request<Version>(`${base}/draft`, user, {
        method: 'PUT',
        body: JSON.stringify({
          version: version.version,
          draft: {
            placements: graph.nodes.map(({ objectId, x, y }) => ({ objectId, x, y })),
            links: graph.edges.map(({ relationshipId, style }) => ({ relationshipId, style })),
          },
        }),
      });
      setVersion(result);
      setGraph(result.graph);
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
        children: graph.nodes.map((node) => ({ id: node.objectId, width: 175, height: 64 })),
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
        <p className="banner banner-error" role="alert">
          {error}
        </p>
      )}
      {status && (
        <p className="banner banner-ok" role="status">
          {status}
        </p>
      )}
      {!id && <p>{t.firstDiagram}</p>}
      {version && (
        <div className="builder-grid">
          {editable && (
            <aside className="panel builder-sidebar">
              <h2>{t.catalog}</h2>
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
                      <small>{item.objectKey}</small>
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
            </aside>
          )}
          <section className="panel builder-center" aria-label={t.title}>
            <div className="builder-toolbar">
              <strong>
                {
                  { Draft: t.draft, InReview: t.inReview, Approved: t.approved, Published: t.published }[
                    version.state
                  ]
                }{' '}
                · {version.version}
              </strong>
              {dirty && <span role="status">{t.lastEdit}</span>}
              {editable && (
                <>
                  <button type="button" disabled={!dirty || busy} onClick={save}>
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
            <div className="builder-toolbar">
              <p className="muted">{t.legend}</p>
              <button type="button" aria-pressed={motion} onClick={() => setMotion(!motion)}>
                {t.animate}
              </button>
            </div>
            <div className="builder-canvas">
              <ReactFlow
                nodes={nodes}
                edges={edges}
                colorMode="dark"
                fitView
                snapToGrid
                snapGrid={[20, 20]}
                onlyRenderVisibleElements
                nodesDraggable={editable && !busy}
                nodesConnectable={editable && !busy}
                deleteKeyCode={null}
                onNodeClick={(_, node) => {
                  setSelectedId(node.id);
                  setUsed(null);
                }}
                onEdgeClick={(_, item) => setSelectedEdge(item.id)}
                onNodesChange={(changes) => {
                  const selectedNode = changes.find((item) => item.type === 'select' && item.selected);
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
          <aside className="panel builder-sidebar">
            <h2>{t.details}</h2>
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
                <strong>{selected.title}</strong>
                <small>{selected.key}</small>
                {selectedDetails?.object.id === selected.objectId && (
                  <section aria-label={t.catalogDetails}>
                    <p className="muted">{selectedDetails.description}</p>
                    <dl>
                      <dt>{t.classification}</dt>
                      <dd>{selectedDetails.object.classification}</dd>
                      <dt>{t.owner}</dt>
                      <dd>{selectedDetails.object.ownerTeam}</dd>
                    </dl>
                  </section>
                )}
                {editable && (
                  <>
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
                  </>
                )}
                <a
                  href={`/object-detail?id=${encodeURIComponent(selected.objectId)}&user=${encodeURIComponent(user)}&from=builder`}
                  className="pill"
                  data-testid="builder-open-detail"
                >
                  {t.openDetailedView}
                </a>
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
                    <ul>
                      {used.map((item) => (
                        <li key={item.id}>
                          <button
                            type="button"
                            onClick={() => choose(item.id, item.canEdit ? 'draft' : 'published')}
                          >
                            {item.title}
                          </button>
                        </li>
                      ))}
                    </ul>
                  ) : (
                    <p>{t.none}</p>
                  ))}
              </>
            )}
            {editable && graph.edges.length > 0 && (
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
            )}
            {editable && edge && (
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
                  onClick={() => change({ ...graph, edges: graph.edges.filter((item) => item !== edge) })}
                >
                  {t.removeEdge}
                </button>
              </>
            )}
          </aside>
        </div>
      )}
    </main>
  );
}
