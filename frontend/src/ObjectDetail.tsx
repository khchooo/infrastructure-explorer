import { ReactFlowProvider, type Viewport } from '@xyflow/react';
import { type FormEvent, useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { catalogApi, objectDetailApi } from './api/client';
import type {
  CatalogObjectSummary,
  DevIdentitySummary,
  ScopedInternalChildDto,
  ScopedInternalEdgeDto,
  ScopedObjectDetailDto,
} from './api/types';
import { AppShell } from './components/AppShell';
import { buildReturnHref, clearGraphReturnStates, readGraphReturnState } from './graph/navigationState';
import { ObjectInspector } from './graph/ObjectInspector';
import {
  type GraphEdgeInput,
  type GraphNodeInput,
  type GraphViewportHandle,
  TopologyCanvas,
} from './graph/TopologyCanvas';
import { useLocale } from './i18n/locales';
import '@xyflow/react/dist/style.css';
import './object-detail.css';

type DetailTab = 'internal' | 'dependencies' | 'apis';

type DrillSnapshot = {
  objectId: string;
  tab: DetailTab;
  selectedChildId: string;
  viewport: Viewport | null;
};

const AI_AGENT_OBJECT_ID = '22222222-2222-2222-2222-222222222204';

function computeInternalPositions(
  children: ScopedInternalChildDto[],
  edges: ScopedInternalEdgeDto[],
): Map<string, { x: number; y: number }> {
  const positions = new Map<string, { x: number; y: number }>();
  if (children.length === 0) return positions;

  const incoming = new Map<string, string[]>();
  const outgoing = new Map<string, string[]>();
  for (const c of children) {
    incoming.set(c.id, []);
    outgoing.set(c.id, []);
  }
  for (const e of edges) {
    incoming.get(e.targetObjectId)?.push(e.sourceObjectId);
    outgoing.get(e.sourceObjectId)?.push(e.targetObjectId);
  }

  const rank = new Map<string, number>();
  const roots = children.filter((c) => (incoming.get(c.id)?.length ?? 0) === 0);
  const queue: [string, number][] = (roots.length > 0 ? roots : [children[0]]).map((c) => [c.id, 0]);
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

  const buckets = new Map<number, ScopedInternalChildDto[]>();
  for (const c of children) {
    const col = rank.get(c.id) ?? 0;
    const list = buckets.get(col) ?? [];
    list.push(c);
    buckets.set(col, list);
  }
  const sortedCols = [...buckets.keys()].sort((a, b) => a - b);
  sortedCols.forEach((col, colIndex) => {
    const items = buckets.get(col) ?? [];
    items.forEach((item, rowIndex) => {
      positions.set(item.id, { x: 40 + colIndex * 360, y: 40 + rowIndex * 130 });
    });
  });
  return positions;
}

export default function ObjectDetail() {
  const { messages } = useLocale();
  const t = messages.detail;
  const tc = messages.common;
  const s = messages.shell;
  const urlParams = useMemo(() => new URLSearchParams(location.search), []);
  const initialObjectId = urlParams.get('id') ?? '';
  const initialUser = urlParams.get('user') ?? '';
  const returnMapToken = urlParams.get('returnMap') ?? '';
  const returnToken = urlParams.get('returnToken') ?? '';
  const returnFrom = urlParams.get('from') ?? '';
  const returnState = useMemo(() => readGraphReturnState(returnToken), [returnToken]);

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
        const preferred = initialUser || returnState?.user || '';
        const match = preferred ? items.find((i) => i.userId === preferred) : null;
        setUser(match?.userId ?? items[0]?.userId ?? '');
      })
      .catch((err: Error) => setError(err.message));
  }, [initialUser, returnState]);

  const externalBackHref = returnState
    ? buildReturnHref(returnToken, returnState)
    : returnMapToken
      ? `/enterprise-map?restore=${encodeURIComponent(returnMapToken)}`
      : returnFrom === 'builder'
        ? `/builder?user=${encodeURIComponent(user)}`
        : returnFrom === 'catalog'
          ? '/catalog'
          : '';

  const externalBackLabel = returnState
    ? returnState.route === '/diagram'
      ? s.backToParent
      : returnState.route === '/builder'
        ? t.backToBuilder
        : returnState.route === '/dependency-explorer'
          ? tc.back
          : t.backToMap
    : returnMapToken
      ? t.backToMap
      : returnFrom === 'builder'
        ? t.backToBuilder
        : t.backToCatalog;

  return (
    <AppShell
      activePath="/object-detail"
      breadcrumb={t.title}
      skipToId="object-detail-content"
      skipLabel={t.skipToDetail}
      identities={identities}
      user={user}
      onUserChange={(next) => {
        clearGraphReturnStates();
        setUser(next);
      }}
      extraTopControls={
        externalBackHref ? (
          <a href={externalBackHref} className="pill" data-testid="detail-external-back">
            ← {externalBackLabel}
          </a>
        ) : undefined
      }
    >
      <div className="odetail">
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
            <ObjectDetailWorkspace
              user={user}
              initialObjectId={initialObjectId}
              externalBackHref={externalBackHref}
            />
          </ReactFlowProvider>
        )}
      </div>
    </AppShell>
  );
}

function ObjectDetailWorkspace({
  user,
  initialObjectId,
  externalBackHref,
}: {
  user: string;
  initialObjectId: string;
  externalBackHref: string;
}) {
  const { messages } = useLocale();
  const t = messages.detail;
  const s = messages.shell;

  const [catalogObjects, setCatalogObjects] = useState<CatalogObjectSummary[]>([]);
  const [objectId, setObjectId] = useState(initialObjectId);
  const [detail, setDetail] = useState<ScopedObjectDetailDto | null>(null);
  const [tab, setTab] = useState<DetailTab>('internal');
  const [selectedChildId, setSelectedChildId] = useState('');
  const [inspectorOpen, setInspectorOpen] = useState(false);
  const [flowFilter, setFlowFilter] = useState('');
  const [findTerm, setFindTerm] = useState('');
  const [drillStack, setDrillStack] = useState<DrillSnapshot[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [status, setStatus] = useState('');
  const [motion, setMotion] = useState(
    () => !(typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches),
  );

  const pendingRestore = useRef<DrillSnapshot | null>(null);
  const canvasRef = useRef<GraphViewportHandle>(null);
  const returnFocusRef = useRef<HTMLElement>(null);

  useEffect(() => {
    const media = matchMedia('(prefers-reduced-motion: reduce)');
    const onChange = () => setMotion(!media.matches);
    media.addEventListener('change', onChange);
    return () => media.removeEventListener('change', onChange);
  }, []);

  // Load authorized catalog list for object selector and API consumer linking.
  useEffect(() => {
    let active = true;
    catalogApi
      .listObjects(user, {})
      .then((list) => {
        if (!active) return;
        setCatalogObjects(list);
        setObjectId((current) => {
          if (current && list.some((o) => o.id === current)) return current;
          const aiAgent = list.find((o) => o.id === AI_AGENT_OBJECT_ID || o.objectKey === 'APP-AI-AGENT');
          return aiAgent?.id ?? list[0]?.id ?? '';
        });
      })
      .catch((err: Error) => {
        if (active) setError(err.message);
      });
    return () => {
      active = false;
    };
  }, [user]);

  const loadDetail = useCallback(
    async (targetId: string) => {
      if (!targetId) return;
      setBusy(true);
      setError('');
      try {
        const res = await objectDetailApi.getScopedDetail(user, targetId);
        setDetail(res);
        const restored = pendingRestore.current;
        if (restored && restored.objectId === targetId) {
          pendingRestore.current = null;
          setTab(restored.tab);
          setSelectedChildId(
            res.internalChildren.some((c) => c.id === restored.selectedChildId)
              ? restored.selectedChildId
              : '',
          );
          if (restored.viewport) {
            const vp = restored.viewport;
            requestAnimationFrame(() => {
              canvasRef.current?.setViewport(vp);
            });
          }
        } else {
          setSelectedChildId(res.internalChildren[0]?.id ?? '');
          setInspectorOpen(false);
          requestAnimationFrame(() => {
            if (res.internalChildren.length > 0) {
              canvasRef.current?.fitView();
            }
          });
        }
      } catch (err) {
        setDetail(null);
        setError(err instanceof Error ? err.message : String(err));
      } finally {
        setBusy(false);
      }
    },
    [user],
  );

  useEffect(() => {
    void loadDetail(objectId);
  }, [objectId, loadDetail]);

  const drillInto = useCallback(
    (nextObjectId: string) => {
      if (!nextObjectId || nextObjectId === objectId) return;
      const snapshot: DrillSnapshot = {
        objectId,
        tab,
        selectedChildId,
        viewport: tab === 'internal' ? (canvasRef.current?.getViewport() ?? null) : null,
      };
      setDrillStack((prev) => [...prev, snapshot]);
      setTab('internal');
      setStatus('');
      setInspectorOpen(false);
      setObjectId(nextObjectId);
    },
    [objectId, tab, selectedChildId],
  );

  const drillBack = useCallback(() => {
    setDrillStack((prev) => {
      if (prev.length === 0) return prev;
      const last = prev[prev.length - 1];
      pendingRestore.current = last;
      setStatus('');
      setInspectorOpen(false);
      setObjectId(last.objectId);
      return prev.slice(0, -1);
    });
  }, []);

  const positions = useMemo(
    () => (detail ? computeInternalPositions(detail.internalChildren, detail.internalEdges) : new Map()),
    [detail],
  );

  const graphNodes = useMemo<GraphNodeInput[]>(
    () =>
      (detail?.internalChildren ?? []).map((child) => {
        const pos = positions.get(child.id) ?? { x: 40, y: 40 };
        const badges: string[] = [];
        if (child.directChildCount > 0) {
          badges.push(
            `${child.directChildCount} ${child.directChildCount === 1 ? t.subServiceSingle : t.subServices}`,
          );
        }
        if (child.providedApiCount > 0) {
          badges.push(
            `${child.providedApiCount} ${child.providedApiCount === 1 ? t.apiCountSingle : t.apisCount}`,
          );
        }
        return {
          id: child.id,
          x: pos.x,
          y: pos.y,
          title: child.title,
          objectKey: child.objectKey,
          objectTypeKey: child.objectTypeKey,
          category: child.category,
          badges,
        };
      }),
    [detail?.internalChildren, positions, t.subServiceSingle, t.subServices, t.apiCountSingle, t.apisCount],
  );

  const graphEdges = useMemo<GraphEdgeInput[]>(
    () =>
      (detail?.internalEdges ?? []).map((edge) => ({
        id: edge.relationshipId,
        source: edge.sourceObjectId,
        target: edge.targetObjectId,
        label: edge.relationshipTypeName,
        protocol: edge.protocol,
        category: edge.category,
        style: 'animated' as const,
      })),
    [detail?.internalEdges],
  );

  const selectedChild = useMemo(
    () => detail?.internalChildren.find((c) => c.id === selectedChildId) ?? null,
    [detail?.internalChildren, selectedChildId],
  );

  async function handleRegisterApi(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!detail) return;
    const form = event.currentTarget;
    const data = new FormData(form);
    setBusy(true);
    setError('');
    setStatus('');
    try {
      await objectDetailApi.createApi(user, {
        apiKey: String(data.get('apiKey')),
        name: String(data.get('name')),
        protocol: String(data.get('protocol')),
        contractVersion: String(data.get('contractVersion')),
        endpointPattern: String(data.get('endpointPattern')),
        authScheme: String(data.get('authScheme')),
        description: String(data.get('description') ?? ''),
        ownerTeam: String(data.get('ownerTeam') ?? detail.object.ownerTeam),
        providerObjectId: detail.object.id,
        classification: String(data.get('classification') || 'Internal') as
          | 'Internal'
          | 'Restricted'
          | 'HighlyRestricted',
      });
      form.reset();
      setStatus(t.apiCreated);
      await loadDetail(detail.object.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setBusy(false);
    }
  }

  async function handleLinkConsumer(apiId: string, event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!detail) return;
    const form = event.currentTarget;
    const data = new FormData(form);
    const consumerId = String(data.get('consumerObjectId'));
    const usagePurpose = String(data.get('usagePurpose') ?? '');
    if (!consumerId) return;
    setBusy(true);
    setError('');
    setStatus('');
    try {
      await objectDetailApi.linkConsumer(user, apiId, consumerId, usagePurpose);
      form.reset();
      setStatus(t.consumerLinked);
      await loadDetail(detail.object.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setBusy(false);
    }
  }

  const aiReferenceAvailable = catalogObjects.some((o) => o.id === AI_AGENT_OBJECT_ID);
  const directParent =
    detail && detail.parentChain.length > 0 ? detail.parentChain[detail.parentChain.length - 1] : null;

  return (
    <main id="object-detail-content" ref={returnFocusRef} tabIndex={-1}>
      <section className="panel" aria-label={t.selectObject}>
        <div className="odetail-toolbar">
          <div className="inline-row">
            {drillStack.length > 0 ? (
              <button type="button" className="btn-primary" data-testid="drill-back-btn" onClick={drillBack}>
                ← {s.backToParent} ({drillStack.length})
              </button>
            ) : directParent ? (
              <button
                type="button"
                className="btn-primary"
                data-testid="back-to-parent-btn"
                onClick={() => setObjectId(directParent.id)}
              >
                ← {s.backToParent}
              </button>
            ) : externalBackHref ? (
              <a
                href={externalBackHref}
                className="btn-primary ash-btn-link"
                data-testid="back-to-parent-btn"
              >
                ← {s.backToParent}
              </a>
            ) : null}
            <label>
              {t.selectObject}
              <select
                aria-label={t.selectObject}
                value={objectId}
                disabled={busy}
                onChange={(e) => {
                  setDrillStack([]);
                  setStatus('');
                  setObjectId(e.target.value);
                }}
              >
                {catalogObjects.map((o) => (
                  <option key={o.id} value={o.id}>
                    {o.title} ({o.objectKey})
                  </option>
                ))}
              </select>
            </label>
          </div>

          <div className="inline-row">
            {aiReferenceAvailable && objectId !== AI_AGENT_OBJECT_ID && (
              <button type="button" onClick={() => drillInto(AI_AGENT_OBJECT_ID)} title={t.aiReferenceHint}>
                {t.openAiReference}
              </button>
            )}
            <button type="button" aria-pressed={motion} onClick={() => setMotion((prev) => !prev)}>
              {t.animate}
            </button>
          </div>
        </div>

        {detail && (
          <nav aria-label={t.breadcrumbsLabel}>
            <ol className="odetail-breadcrumbs" data-testid="detail-breadcrumbs">
              {detail.parentChain.map((crumb) => (
                <li key={crumb.id} className="inline-row">
                  <button type="button" onClick={() => drillInto(crumb.id)}>
                    {crumb.title} ({crumb.objectKey})
                  </button>
                  <span aria-hidden="true">›</span>
                </li>
              ))}
              <li>
                <strong>
                  {detail.object.title} ({detail.object.objectKey})
                </strong>
              </li>
            </ol>
          </nav>
        )}

        <div className="odetail-tabs" role="tablist" aria-label={t.title}>
          <button
            type="button"
            role="tab"
            className="odetail-tab"
            aria-selected={tab === 'internal'}
            data-testid="tab-internal"
            onClick={() => setTab('internal')}
          >
            {t.tabInternal} ({detail?.internalChildren.length ?? 0})
          </button>
          <button
            type="button"
            role="tab"
            className="odetail-tab"
            aria-selected={tab === 'dependencies'}
            data-testid="tab-dependencies"
            onClick={() => setTab('dependencies')}
          >
            {t.tabDependencies} (
            {(detail?.externalUpstream.length ?? 0) + (detail?.externalDownstream.length ?? 0)})
          </button>
          <button
            type="button"
            role="tab"
            className="odetail-tab"
            aria-selected={tab === 'apis'}
            data-testid="tab-apis"
            onClick={() => setTab('apis')}
          >
            {t.tabApis} ({(detail?.providedApis.length ?? 0) + (detail?.consumedApis.length ?? 0)})
          </button>
        </div>
      </section>

      {error && (
        <p className="banner banner-error" role="alert" style={{ marginTop: 12 }}>
          {error}
        </p>
      )}
      {status && (
        <p className="banner banner-ok" role="status" style={{ marginTop: 12 }}>
          {status}
        </p>
      )}

      {detail && (
        <div className="odetail-grid">
          <section className="panel" aria-label={detail.object.title}>
            {tab === 'internal' && (
              <div data-testid="panel-internal">
                <p className="muted" style={{ margin: '0 0 10px' }}>
                  {t.internalLegend}
                </p>
                {detail.internalChildren.length === 0 ? (
                  <p className="muted" role="status" style={{ marginTop: 14 }}>
                    {t.noInternalChildren}
                  </p>
                ) : (
                  <TopologyCanvas
                    ref={canvasRef}
                    nodes={graphNodes}
                    edges={graphEdges}
                    selectedNodeId={selectedChildId}
                    flowFilter={flowFilter}
                    onFlowFilterChange={setFlowFilter}
                    findTerm={findTerm}
                    onFindTermChange={setFindTerm}
                    motion={motion}
                    onToggleMotion={() => setMotion((prev) => !prev)}
                    canvasTestId="odetail-stage"
                    onNodeSelect={(id) => {
                      setSelectedChildId(id);
                      setInspectorOpen(true);
                    }}
                    inspector={
                      <ObjectInspector
                        open={inspectorOpen}
                        user={user}
                        objectId={selectedChildId}
                        fallbackTitle={selectedChild?.title}
                        fallbackKey={selectedChild?.objectKey}
                        fallbackCategory={selectedChild?.category}
                        onClose={() => setInspectorOpen(false)}
                        onOpenDetailedView={drillInto}
                        returnFocusRef={returnFocusRef}
                      />
                    }
                  />
                )}
              </div>
            )}

            {tab === 'dependencies' && (
              <div className="odetail-split" data-testid="panel-dependencies">
                <div>
                  <h2 style={{ marginTop: 0, fontSize: '1rem' }}>{t.externalUpstreamHeading}</h2>
                  {detail.externalUpstream.length === 0 ? (
                    <p className="muted">{t.noExternalUpstream}</p>
                  ) : (
                    <ul className="odetail-list">
                      {detail.externalUpstream.map((dep) => (
                        <li key={dep.relationshipId} className="odetail-card">
                          <strong>{dep.counterpartyTitle}</strong>
                          <small className="obj-key">
                            {dep.counterpartyKey} · {dep.relationshipTypeName} ({dep.protocol || '—'})
                          </small>
                          <div className="inline-row">
                            <button type="button" onClick={() => drillInto(dep.counterpartyId)}>
                              {t.drillDown}
                            </button>
                          </div>
                        </li>
                      ))}
                    </ul>
                  )}
                </div>

                <div>
                  <h2 style={{ marginTop: 0, fontSize: '1rem' }}>{t.externalDownstreamHeading}</h2>
                  {detail.externalDownstream.length === 0 ? (
                    <p className="muted">{t.noExternalDownstream}</p>
                  ) : (
                    <ul className="odetail-list">
                      {detail.externalDownstream.map((dep) => (
                        <li key={dep.relationshipId} className="odetail-card">
                          <strong>{dep.counterpartyTitle}</strong>
                          <small className="obj-key">
                            {dep.counterpartyKey} · {dep.relationshipTypeName} ({dep.protocol || '—'})
                          </small>
                          <div className="inline-row">
                            <button type="button" onClick={() => drillInto(dep.counterpartyId)}>
                              {t.drillDown}
                            </button>
                          </div>
                        </li>
                      ))}
                    </ul>
                  )}
                </div>
              </div>
            )}

            {tab === 'apis' && (
              <div data-testid="panel-apis">
                <div className="odetail-split">
                  <div>
                    <h2 style={{ marginTop: 0, fontSize: '1rem' }}>{t.providedApisHeading}</h2>
                    {detail.providedApis.length === 0 ? (
                      <p className="muted">{t.noProvidedApis}</p>
                    ) : (
                      <ul className="odetail-list">
                        {detail.providedApis.map((api) => (
                          <li
                            key={api.id}
                            className="odetail-card"
                            data-testid={`provided-api-${api.apiKey}`}
                          >
                            <strong>{api.name}</strong>
                            <small className="obj-key">
                              {api.apiKey} · {api.protocol} · {api.contractVersion}
                            </small>
                            <small className="muted">
                              {api.endpointPattern} · {api.authScheme} · {api.classification}
                            </small>
                            {api.description && (
                              <p className="muted" style={{ margin: 0 }}>
                                {api.description}
                              </p>
                            )}
                            <small className="muted">{t.consumersLabel}:</small>
                            {api.consumers.length === 0 ? (
                              <small className="muted">{t.noConsumers}</small>
                            ) : (
                              <ul className="odetail-list">
                                {api.consumers.map((c) => (
                                  <li key={c.objectId} className="inline-row">
                                    <button type="button" onClick={() => drillInto(c.objectId)}>
                                      {c.title} ({c.objectKey})
                                    </button>
                                    {c.usagePurpose && <small className="muted">— {c.usagePurpose}</small>}
                                  </li>
                                ))}
                              </ul>
                            )}
                            {detail.canEdit && (
                              <details>
                                <summary>{t.linkConsumerHeading}</summary>
                                <form
                                  className="odetail-form"
                                  onSubmit={(e) => void handleLinkConsumer(api.id, e)}
                                >
                                  <label>
                                    {t.consumerObject}
                                    <select name="consumerObjectId" required>
                                      {catalogObjects
                                        .filter((o) => o.id !== detail.object.id)
                                        .map((o) => (
                                          <option key={o.id} value={o.id}>
                                            {o.title} ({o.objectKey})
                                          </option>
                                        ))}
                                    </select>
                                  </label>
                                  <label>
                                    {t.usagePurpose}
                                    <input name="usagePurpose" maxLength={240} />
                                  </label>
                                  <button type="submit" disabled={busy}>
                                    {t.linkConsumerButton}
                                  </button>
                                </form>
                              </details>
                            )}
                          </li>
                        ))}
                      </ul>
                    )}
                  </div>

                  <div>
                    <h2 style={{ marginTop: 0, fontSize: '1rem' }}>{t.consumedApisHeading}</h2>
                    {detail.consumedApis.length === 0 ? (
                      <p className="muted">{t.noConsumedApis}</p>
                    ) : (
                      <ul className="odetail-list">
                        {detail.consumedApis.map((api) => (
                          <li
                            key={api.id}
                            className="odetail-card"
                            data-testid={`consumed-api-${api.apiKey}`}
                          >
                            <strong>{api.name}</strong>
                            <small className="obj-key">
                              {api.apiKey} · {api.protocol} · {api.contractVersion}
                            </small>
                            <small className="muted">
                              {api.endpointPattern} · {api.authScheme}
                            </small>
                            <div className="inline-row">
                              <small className="muted">{t.providerLabel}:</small>
                              <button type="button" onClick={() => drillInto(api.providerObjectId)}>
                                {api.providerObjectTitle} ({api.providerObjectKey})
                              </button>
                            </div>
                          </li>
                        ))}
                      </ul>
                    )}
                  </div>
                </div>

                {detail.canEdit && (
                  <details style={{ marginTop: 14 }}>
                    <summary>{t.registerApiHeading}</summary>
                    <form className="odetail-form" onSubmit={(e) => void handleRegisterApi(e)}>
                      <label>
                        {t.apiKey}
                        <input name="apiKey" required maxLength={64} placeholder="API-EXAMPLE-01" />
                      </label>
                      <label>
                        {t.apiName}
                        <input name="name" required maxLength={200} />
                      </label>
                      <label>
                        {t.protocol}
                        <select name="protocol" defaultValue="REST-HTTPS">
                          <option value="REST-HTTPS">REST-HTTPS</option>
                          <option value="gRPC">gRPC</option>
                          <option value="OIDC-HTTPS">OIDC-HTTPS</option>
                          <option value="GraphQL">GraphQL</option>
                          <option value="Async-Event">Async-Event</option>
                        </select>
                      </label>
                      <label>
                        {t.contractVersion}
                        <input name="contractVersion" defaultValue="v1.0" required maxLength={32} />
                      </label>
                      <label>
                        {t.endpointPattern}
                        <input
                          name="endpointPattern"
                          required
                          maxLength={240}
                          placeholder="/api/v1/resource"
                        />
                      </label>
                      <label>
                        {t.authScheme}
                        <input name="authScheme" defaultValue="OAuth2-OIDC" required maxLength={80} />
                      </label>
                      <label>
                        {t.ownerTeam}
                        <input name="ownerTeam" defaultValue={detail.object.ownerTeam} maxLength={120} />
                      </label>
                      <label>
                        {t.classification}
                        <select name="classification" defaultValue={detail.object.classification}>
                          <option value="Internal">Internal</option>
                          <option value="Restricted">Restricted</option>
                          <option value="HighlyRestricted">HighlyRestricted</option>
                        </select>
                      </label>
                      <label>
                        {t.description}
                        <textarea name="description" rows={2} />
                      </label>
                      <button type="submit" className="btn-primary" disabled={busy}>
                        {t.registerApiButton}
                      </button>
                    </form>
                  </details>
                )}
              </div>
            )}
          </section>

          <aside className="panel odetail-sidebar" aria-label={detail.object.objectKey}>
            <div>
              <strong>{detail.object.title}</strong>
              <small className="obj-key">{detail.object.objectKey}</small>
              {detail.description && <p className="muted">{detail.description}</p>}
              <dl>
                <dt>{messages.map.objectType}</dt>
                <dd>{detail.object.objectTypeName}</dd>
                <dt>{messages.map.workspace}</dt>
                <dd>{detail.object.workspaceKey}</dd>
                <dt>{t.ownerTeam}</dt>
                <dd>{detail.object.ownerTeam}</dd>
                <dt>{t.classification}</dt>
                <dd>{detail.object.classification}</dd>
              </dl>
              <a
                href={`/dependency-explorer?focus=${encodeURIComponent(detail.object.id)}&user=${encodeURIComponent(user)}`}
                className="pill"
                style={{ display: 'inline-block', marginTop: 8 }}
              >
                {t.openInExplorer}
              </a>
            </div>

            {tab === 'internal' && selectedChild && (
              <section className="odetail-card" data-testid="selected-child-panel">
                <strong>{selectedChild.title}</strong>
                <small className="obj-key">
                  {selectedChild.objectKey} · {selectedChild.objectTypeKey} · {selectedChild.classification}
                </small>
                <small className="muted">{selectedChild.ownerTeam}</small>
                <button
                  type="button"
                  className="btn-primary"
                  data-testid="drill-into-child-btn"
                  onClick={() => drillInto(selectedChild.id)}
                >
                  {t.drillDown} →
                </button>
              </section>
            )}

            <div>
              <h3 style={{ margin: '0 0 6px', fontSize: '0.92rem' }}>{t.publishedSourcesHeading}</h3>
              {detail.publishedDiagrams.length === 0 ? (
                <p className="muted" style={{ margin: 0 }}>
                  {t.noPublishedSources}
                </p>
              ) : (
                <ul className="odetail-list">
                  {detail.publishedDiagrams.map((prov) => (
                    <li key={`${prov.diagramId}-${prov.releaseId}`} className="odetail-card">
                      <strong>{prov.diagramTitle}</strong>
                      <small className="muted">
                        {prov.workspaceKey} · {messages.map.release} {prov.releaseVersion}
                      </small>
                      <a
                        href={`/diagram?id=${encodeURIComponent(prov.diagramId)}&release=${encodeURIComponent(prov.releaseId)}&user=${encodeURIComponent(user)}`}
                      >
                        {t.openSourceRelease}
                      </a>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          </aside>
        </div>
      )}
    </main>
  );
}
