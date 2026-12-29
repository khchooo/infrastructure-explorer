import { type FormEvent, useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { ApiClientError, catalogApi } from './api/client';
import type {
  CatalogObjectDetail,
  CatalogObjectSummary,
  DevIdentitySummary,
  ObjectTypeDto,
  RelationshipTypeDto,
  WorkspaceDto,
} from './api/types';
import { LocaleSwitcher, useLocale } from './i18n/locales';

const CLASSIFICATION_OPTIONS = ['Internal', 'Restricted', 'HighlyRestricted'] as const;

export default function App() {
  const { locale, setLocale, messages } = useLocale();
  const en = messages.catalog;
  const tc = messages.common;
  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [activeUserId, setActiveUserId] = useState<string>('');
  const [workspaces, setWorkspaces] = useState<WorkspaceDto[]>([]);
  const [objectTypes, setObjectTypes] = useState<ObjectTypeDto[]>([]);
  const [relationshipTypes, setRelationshipTypes] = useState<RelationshipTypeDto[]>([]);

  const [objects, setObjects] = useState<CatalogObjectSummary[]>([]);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [detail, setDetail] = useState<CatalogObjectDetail | null>(null);

  const [search, setSearch] = useState('');
  const [workspaceFilter, setWorkspaceFilter] = useState('');
  const [typeFilter, setTypeFilter] = useState('');
  // Sensitive toggle is strictly OFF by default (AC-021 / OQ-05).
  const [revealSensitive, setRevealSensitive] = useState(false);

  const [errorBanner, setErrorBanner] = useState<string | null>(null);
  const [statusBanner, setStatusBanner] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  const [showCreateObject, setShowCreateObject] = useState(false);
  const [showCreateRel, setShowCreateRel] = useState(false);

  // Create object form state
  const [newObjKey, setNewObjKey] = useState('');
  const [newObjTitle, setNewObjTitle] = useState('');
  const [newObjDesc, setNewObjDesc] = useState('');
  const [newObjAttributes, setNewObjAttributes] = useState('');
  const [newObjType, setNewObjType] = useState('Service');
  const [newObjWs, setNewObjWs] = useState('');
  const [newObjParent, setNewObjParent] = useState('');
  const [newObjOwner, setNewObjOwner] = useState('Platform Team');
  const [newObjClass, setNewObjClass] = useState<(typeof CLASSIFICATION_OPTIONS)[number]>('Internal');

  // Move parent form state
  const [moveParentId, setMoveParentId] = useState('');

  // Create relationship form state
  const [newRelKey, setNewRelKey] = useState('');
  const [newRelSource, setNewRelSource] = useState('');
  const [newRelTarget, setNewRelTarget] = useState('');
  const [newRelType, setNewRelType] = useState('DEPENDS_ON');
  const [newRelWs, setNewRelWs] = useState('');
  const [newRelProtocol, setNewRelProtocol] = useState('HTTPS');
  const [newRelPurpose, setNewRelPurpose] = useState('');

  // Reuse grant form state
  const [grantTargetWs, setGrantTargetWs] = useState('');
  const [grantReason, setGrantReason] = useState('');

  const searchInputRef = useRef<HTMLInputElement>(null);
  const objectRequest = useRef(0);
  const detailRequest = useRef(0);
  const currentIdentity = useRef('');

  // Keyboard shortcut Ctrl+K / Cmd+K focuses catalog search.
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault();
        searchInputRef.current?.focus();
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, []);

  // Load synthetic dev identities once.
  useEffect(() => {
    let active = true;
    catalogApi
      .listDevIdentities()
      .then((list) => {
        if (!active) return;
        setIdentities(list);
        if (list.length > 0) {
          currentIdentity.current = list[0].userId;
          setActiveUserId(list[0].userId);
        }
      })
      .catch((err) => {
        if (!active) return;
        setErrorBanner(
          `Failed to load synthetic dev identities: ${err instanceof Error ? err.message : String(err)}`,
        );
      });
    return () => {
      active = false;
    };
  }, []);

  const editableWorkspaces = useMemo(
    () => workspaces.filter((w) => w.callerRole === 'Editor' || w.callerRole === 'Admin'),
    [workspaces],
  );

  // Load metadata when active synthetic user changes (always resets sensitive toggle and transient state).
  useEffect(() => {
    if (!activeUserId) return;
    let active = true;
    setRevealSensitive(false);
    setWorkspaceFilter('');
    setObjects([]);
    setWorkspaces([]);
    setDetail(null);
    setSelectedId(null);
    setShowCreateObject(false);
    setShowCreateRel(false);
    setErrorBanner(null);
    setStatusBanner(null);

    Promise.all([
      catalogApi.listWorkspaces(activeUserId),
      catalogApi.listObjectTypes(activeUserId),
      catalogApi.listRelationshipTypes(activeUserId),
    ])
      .then(([wsList, oTypes, rTypes]) => {
        if (!active) return;
        setWorkspaces(wsList);
        setObjectTypes(oTypes);
        setRelationshipTypes(rTypes);
        const firstEditable = wsList.find((w) => w.callerRole === 'Editor' || w.callerRole === 'Admin');
        setNewObjWs(firstEditable?.id ?? '');
        setNewRelWs(firstEditable?.id ?? '');
      })
      .catch((err) => {
        if (!active) return;
        setErrorBanner(err instanceof Error ? err.message : String(err));
      });

    return () => {
      active = false;
    };
  }, [activeUserId]);

  const loadObjects = useCallback(async () => {
    if (!activeUserId || activeUserId !== currentIdentity.current) return;
    const request = ++objectRequest.current;
    setLoading(true);
    try {
      const list = await catalogApi.listObjects(activeUserId, {
        search,
        workspaceId: workspaceFilter || undefined,
        type: typeFilter || undefined,
        revealSensitive,
      });
      if (request !== objectRequest.current) return;
      setObjects(list);
      setSelectedId((prev) => {
        if (prev && list.some((item) => item.id === prev)) return prev;
        return list.length > 0 ? list[0].id : null;
      });
    } catch (err) {
      if (request !== objectRequest.current) return;
      if (
        revealSensitive &&
        err instanceof ApiClientError &&
        (err.code === 'SENSITIVE_REVEAL_DENIED' || err.status === 403)
      ) {
        setRevealSensitive(false);
      }
      setErrorBanner(err instanceof Error ? err.message : String(err));
    } finally {
      if (request === objectRequest.current) setLoading(false);
    }
  }, [activeUserId, search, workspaceFilter, typeFilter, revealSensitive]);

  useEffect(() => {
    void loadObjects();
  }, [loadObjects]);

  const loadDetail = useCallback(async () => {
    if (activeUserId !== currentIdentity.current) return;
    const request = ++detailRequest.current;
    if (!activeUserId || !selectedId) {
      setDetail(null);
      return;
    }
    try {
      const data = await catalogApi.getObjectDetail(activeUserId, selectedId, revealSensitive);
      if (request !== detailRequest.current) return;
      setDetail(data);
      setMoveParentId(data.object.parentObjectId ?? '');
    } catch (err) {
      if (request !== detailRequest.current) return;
      if (
        revealSensitive &&
        err instanceof ApiClientError &&
        (err.code === 'SENSITIVE_REVEAL_DENIED' || err.status === 403)
      ) {
        setRevealSensitive(false);
        setErrorBanner(err.message);
      } else {
        setDetail(null);
        setErrorBanner(err instanceof Error ? err.message : String(err));
      }
    }
  }, [activeUserId, selectedId, revealSensitive]);

  useEffect(() => {
    void loadDetail();
  }, [loadDetail]);

  const handleToggleSensitive = () => {
    ++objectRequest.current;
    ++detailRequest.current;
    setDetail(null);
    setObjects([]);
    setErrorBanner(null);
    setStatusBanner(null);
    setRevealSensitive((prev) => !prev);
  };

  const handleCreateObject = async (e: FormEvent) => {
    e.preventDefault();
    setErrorBanner(null);
    setStatusBanner(null);
    try {
      const created = await catalogApi.createObject(activeUserId, {
        objectKey: newObjKey,
        title: newObjTitle,
        description: newObjDesc,
        objectTypeKey: newObjType,
        workspaceId: newObjWs,
        parentObjectId: newObjParent || null,
        ownerTeam: newObjOwner,
        environment: 'Synthetic',
        classification: newObjClass,
        attributesJson: newObjAttributes || undefined,
      });
      if (activeUserId !== currentIdentity.current) return;
      setStatusBanner(
        `Created canonical object ${created.object.objectKey} (${created.object.id.slice(0, 8)}…).`,
      );
      setNewObjKey('');
      setNewObjTitle('');
      setNewObjDesc('');
      setNewObjAttributes('');
      setNewObjParent('');
      setShowCreateObject(false);
      setSelectedId(created.object.id);
      await loadObjects();
    } catch (err) {
      setErrorBanner(err instanceof Error ? err.message : String(err));
    }
  };

  const handleMoveParent = async (e: FormEvent) => {
    e.preventDefault();
    if (!detail) return;
    setErrorBanner(null);
    setStatusBanner(null);
    try {
      const updated = await catalogApi.moveObject(
        activeUserId,
        detail.object.id,
        moveParentId || null,
        detail.object.rowVersion,
      );
      if (activeUserId !== currentIdentity.current) return;
      setDetail(updated);
      setStatusBanner(`Moved ${updated.object.objectKey} under ${updated.object.parentObjectKey ?? 'ROOT'}.`);
      await loadObjects();
    } catch (err) {
      setErrorBanner(err instanceof Error ? err.message : String(err));
    }
  };

  const handleCreateRelationship = async (e: FormEvent) => {
    e.preventDefault();
    setErrorBanner(null);
    setStatusBanner(null);
    try {
      const created = await catalogApi.createRelationship(activeUserId, {
        relationshipKey: newRelKey,
        sourceObjectId: newRelSource,
        targetObjectId: newRelTarget,
        relationshipTypeKey: newRelType,
        workspaceId: newRelWs,
        protocol: newRelProtocol,
        channelOrPort: '443',
        purpose: newRelPurpose,
        criticality: 'Standard',
        classification: 'Internal',
      });
      setStatusBanner(
        `Created relationship ${created.relationshipKey}: ${created.sourceObjectKey} → ${created.targetObjectKey}.`,
      );
      setNewRelKey('');
      setNewRelPurpose('');
      setShowCreateRel(false);
      await loadDetail();
    } catch (err) {
      setErrorBanner(err instanceof Error ? err.message : String(err));
    }
  };

  const handleCreateReuseGrant = async (e: FormEvent) => {
    e.preventDefault();
    if (!detail || !grantTargetWs) return;
    setErrorBanner(null);
    setStatusBanner(null);
    try {
      const grant = await catalogApi.createReuseGrant(
        activeUserId,
        detail.object.id,
        grantTargetWs,
        grantReason || 'Explicit M2 catalog reuse grant',
      );
      setStatusBanner(`Granted reuse of ${grant.objectKey} to ${grant.targetWorkspaceKey}.`);
      setGrantReason('');
      await loadDetail();
    } catch (err) {
      setErrorBanner(err instanceof Error ? err.message : String(err));
    }
  };

  const activeIdentity = identities.find((i) => i.userId === activeUserId);

  return (
    <div className="app-shell">
      <a className="skip-link" href="#catalog-content">
        {en.skipToCatalog}
      </a>
      <header className="topbar">
        <nav className="inline-row" aria-label={tc.navPrimary}>
          <a href="/builder">{messages.builder.title}</a>
          <a href="/enterprise-map">{messages.map.title}</a>
          <a href="/object-detail">{tc.objectDetail}</a>
        </nav>
        <div className="brand">
          <h1>{en.appTitle}</h1>
          <small>{en.appSubtitle}</small>
        </div>

        <div className="topbar-controls">
          <LocaleSwitcher locale={locale} onChange={setLocale} label={tc.languageLabel} />
          <span className="pill">{en.architectureModePill}</span>
          <span className="pill pill-warn">{en.syntheticBadge}</span>

          <label className="inline-row" aria-label={en.devIdentityLabel}>
            <span className="muted">{en.devIdentityLabel}:</span>
            <select
              data-testid="dev-identity-select"
              value={activeUserId}
              onChange={(e) => {
                ++objectRequest.current;
                ++detailRequest.current;
                setRevealSensitive(false);
                setObjects([]);
                setDetail(null);
                setSelectedId(null);
                currentIdentity.current = e.target.value;
                setActiveUserId(e.target.value);
              }}
            >
              {identities.map((id) => (
                <option key={id.userId} value={id.userId}>
                  {id.displayName} ({id.userId})
                </option>
              ))}
            </select>
          </label>

          <button
            type="button"
            data-testid="sensitive-toggle"
            aria-pressed={revealSensitive}
            className={revealSensitive ? 'btn-sensitive-on' : ''}
            onClick={handleToggleSensitive}
          >
            {revealSensitive ? en.sensitiveToggleOn : en.sensitiveToggleOff}
          </button>
        </div>
      </header>

      {errorBanner && (
        <div role="alert" data-testid="error-banner" className="banner banner-error">
          {errorBanner}
        </div>
      )}
      {statusBanner && (
        <div role="status" data-testid="status-banner" className="banner banner-ok">
          {statusBanner}
        </div>
      )}

      <section className="toolbar">
        <input
          ref={searchInputRef}
          type="search"
          data-testid="catalog-search"
          aria-label={en.searchLabel}
          title={en.searchHint}
          placeholder={en.searchPlaceholder}
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />

        <select
          aria-label="Workspace filter"
          data-testid="workspace-filter"
          value={workspaceFilter}
          onChange={(e) => setWorkspaceFilter(e.target.value)}
        >
          <option value="">{en.workspaceAll}</option>
          {workspaces.map((ws) => (
            <option key={ws.id} value={ws.id}>
              {ws.key} ({ws.callerRole} · {ws.callerClearance})
            </option>
          ))}
        </select>

        <select
          aria-label="Object type filter"
          data-testid="type-filter"
          value={typeFilter}
          onChange={(e) => setTypeFilter(e.target.value)}
        >
          <option value="">{en.typeAll}</option>
          {objectTypes.map((t) => (
            <option key={t.id} value={t.key}>
              {t.name}
            </option>
          ))}
        </select>

        {editableWorkspaces.length > 0 && (
          <>
            <button
              type="button"
              className="btn-primary"
              data-testid="open-create-object"
              onClick={() => {
                setShowCreateObject((v) => !v);
                setShowCreateRel(false);
              }}
            >
              {en.newObjectButton}
            </button>
            <button
              type="button"
              data-testid="open-create-rel"
              onClick={() => {
                setShowCreateRel((v) => !v);
                setShowCreateObject(false);
              }}
            >
              {en.newRelationshipButton}
            </button>
          </>
        )}
      </section>

      {showCreateObject && editableWorkspaces.length > 0 && (
        <section className="panel" style={{ marginBottom: 16 }}>
          <div className="panel-header">
            <h2>Create Canonical Object</h2>
            <button type="button" onClick={() => setShowCreateObject(false)}>
              {en.cancelButton}
            </button>
          </div>
          <form onSubmit={handleCreateObject} className="form-grid">
            <label>
              Object Key
              <input
                required
                value={newObjKey}
                onChange={(e) => setNewObjKey(e.target.value)}
                placeholder="SVC-EXAMPLE-01"
              />
            </label>
            <label>
              Title
              <input
                required
                value={newObjTitle}
                onChange={(e) => setNewObjTitle(e.target.value)}
                placeholder="Synthetic Example Service"
              />
            </label>
            <label>
              Object Type
              <select
                value={newObjType}
                onChange={(e) => {
                  setNewObjType(e.target.value);
                  setNewObjAttributes('');
                }}
              >
                {objectTypes.map((t) => (
                  <option key={t.id} value={t.key}>
                    {t.name}
                  </option>
                ))}
              </select>
            </label>
            {objectTypes.find(
              (type) =>
                type.key === newObjType && type.attributeSchemaJson && type.attributeSchemaJson !== '{}',
            ) && (
              <label className="full">
                {en.objectAttributes}
                <textarea
                  value={newObjAttributes}
                  onChange={(e) => setNewObjAttributes(e.target.value)}
                  rows={3}
                />
              </label>
            )}
            <label>
              Workspace
              <select value={newObjWs} onChange={(e) => setNewObjWs(e.target.value)}>
                {editableWorkspaces.map((w) => (
                  <option key={w.id} value={w.id}>
                    {w.key} — {w.name}
                  </option>
                ))}
              </select>
            </label>
            <label>
              Canonical Parent (optional)
              <select value={newObjParent} onChange={(e) => setNewObjParent(e.target.value)}>
                <option value="">None (Root object)</option>
                {objects
                  .filter((o) => o.workspaceId === newObjWs)
                  .map((o) => (
                    <option key={o.id} value={o.id}>
                      {o.objectKey} — {o.title}
                    </option>
                  ))}
              </select>
            </label>
            <label>
              Classification
              <select
                value={newObjClass}
                onChange={(e) => setNewObjClass(e.target.value as (typeof CLASSIFICATION_OPTIONS)[number])}
              >
                {CLASSIFICATION_OPTIONS.map((c) => (
                  <option key={c} value={c}>
                    {c}
                  </option>
                ))}
              </select>
            </label>
            <label>
              Owner Team
              <input value={newObjOwner} onChange={(e) => setNewObjOwner(e.target.value)} />
            </label>
            <label className="full">
              Description
              <textarea rows={2} value={newObjDesc} onChange={(e) => setNewObjDesc(e.target.value)} />
            </label>
            <div className="full">
              <button type="submit" className="btn-primary">
                Create Object
              </button>
            </div>
          </form>
        </section>
      )}

      {showCreateRel && editableWorkspaces.length > 0 && (
        <section className="panel" style={{ marginBottom: 16 }}>
          <div className="panel-header">
            <h2>Create Typed Directional Relationship</h2>
            <button type="button" onClick={() => setShowCreateRel(false)}>
              {en.cancelButton}
            </button>
          </div>
          <form onSubmit={handleCreateRelationship} className="form-grid">
            <label>
              Relationship Key
              <input
                required
                value={newRelKey}
                onChange={(e) => setNewRelKey(e.target.value)}
                placeholder="REL-010"
              />
            </label>
            <label>
              Relationship Type
              <select value={newRelType} onChange={(e) => setNewRelType(e.target.value)}>
                {relationshipTypes.map((rt) => (
                  <option key={rt.id} value={rt.key}>
                    {rt.key} ({rt.name})
                  </option>
                ))}
              </select>
            </label>
            <label>
              Source Object
              <select required value={newRelSource} onChange={(e) => setNewRelSource(e.target.value)}>
                <option value="">Select source…</option>
                {objects.map((o) => (
                  <option key={o.id} value={o.id}>
                    {o.objectKey} ({o.objectTypeKey} · {o.workspaceKey})
                  </option>
                ))}
              </select>
            </label>
            <label>
              Target Object
              <select required value={newRelTarget} onChange={(e) => setNewRelTarget(e.target.value)}>
                <option value="">Select target…</option>
                {objects.map((o) => (
                  <option key={o.id} value={o.id}>
                    {o.objectKey} ({o.objectTypeKey} · {o.workspaceKey})
                  </option>
                ))}
              </select>
            </label>
            <label>
              Owning Workspace
              <select value={newRelWs} onChange={(e) => setNewRelWs(e.target.value)}>
                {editableWorkspaces.map((w) => (
                  <option key={w.id} value={w.id}>
                    {w.key}
                  </option>
                ))}
              </select>
            </label>
            <label>
              Protocol
              <input value={newRelProtocol} onChange={(e) => setNewRelProtocol(e.target.value)} />
            </label>
            <label className="full">
              Purpose
              <input
                value={newRelPurpose}
                onChange={(e) => setNewRelPurpose(e.target.value)}
                placeholder="Logical interaction purpose"
              />
            </label>
            <div className="full">
              <button type="submit" className="btn-primary">
                Create Relationship
              </button>
            </div>
          </form>
        </section>
      )}

      <main className="main-grid" id="catalog-content" tabIndex={-1}>
        <section className="panel" aria-label={en.objectsHeading}>
          <div className="panel-header">
            <h2>
              {en.objectsHeading} ({objects.length})
            </h2>
            {activeIdentity && <span className="muted">{activeIdentity.title}</span>}
          </div>

          {loading ? (
            <p className="muted">Loading authorized catalog objects…</p>
          ) : objects.length === 0 ? (
            <p className="muted">No authorized objects match the current filter.</p>
          ) : (
            <div className="object-list" data-testid="object-list">
              {objects.map((obj) => (
                <button
                  key={obj.id}
                  type="button"
                  data-testid={`object-card-${obj.objectKey}`}
                  className={`object-card cat-${obj.category} ${selectedId === obj.id ? 'selected' : ''}`}
                  onClick={() => setSelectedId(obj.id)}
                >
                  <div className="card-top">
                    <span className="obj-key">{obj.objectKey}</span>
                    <span className="muted">{obj.id.slice(0, 8)}…</span>
                  </div>
                  <div className="card-title">{obj.title}</div>
                  <div className="badge-row">
                    <span className="badge">{obj.objectTypeKey}</span>
                    <span className="badge">{obj.workspaceKey}</span>
                    <span
                      className={`badge ${
                        obj.classification === 'HighlyRestricted'
                          ? 'badge-highly'
                          : obj.classification === 'Restricted'
                            ? 'badge-restricted'
                            : ''
                      }`}
                    >
                      {obj.classification}
                    </span>
                    {obj.isReusedViaGrant && <span className="badge badge-reused">{en.reusedBadge}</span>}
                  </div>
                </button>
              ))}
            </div>
          )}
        </section>

        <section className="panel" aria-label="Object Details" data-testid="object-detail-panel">
          {!detail ? (
            <div>
              <h2>{en.detailEmptyTitle}</h2>
              <p className="muted">{en.detailEmptyCopy}</p>
            </div>
          ) : (
            <div>
              <div className="panel-header">
                <div>
                  <span className="obj-key">{detail.object.objectKey}</span>
                  <h2 style={{ marginTop: 4 }}>{detail.object.title}</h2>
                </div>
                <div className="inline-row">
                  <a
                    href={`/object-detail?id=${encodeURIComponent(detail.object.id)}&user=${encodeURIComponent(activeUserId)}&from=catalog`}
                    className="pill"
                    data-testid="catalog-open-detail"
                  >
                    {en.openDetailedView}
                  </a>
                  <span className="badge">{detail.object.objectTypeName}</span>
                </div>
              </div>

              <p className="muted">{detail.description}</p>

              {editableWorkspaces.length > 0 && (
                <details className="section-block" key={detail.object.id}>
                  <summary>{en.cloneHeading}</summary>
                  <p className="muted">{en.cloneDescription}</p>
                  <form
                    className="form-grid"
                    onSubmit={async (event) => {
                      event.preventDefault();
                      const form = new FormData(event.currentTarget);
                      try {
                        const clone = await catalogApi.cloneObject(activeUserId, detail.object.id, {
                          objectKey: String(form.get('objectKey')),
                          title: String(form.get('title')),
                          workspaceId: String(form.get('workspaceId')),
                        });
                        if (activeUserId !== currentIdentity.current) return;
                        setErrorBanner(null);
                        setStatusBanner(`${en.cloneCreated} ${clone.object.objectKey}`);
                        setSelectedId(clone.object.id);
                        await loadObjects();
                      } catch (err) {
                        setErrorBanner(err instanceof Error ? err.message : String(err));
                      }
                    }}
                  >
                    <label>
                      {en.cloneKey}
                      <input name="objectKey" maxLength={64} required />
                    </label>
                    <label>
                      {en.cloneTitle}
                      <input name="title" maxLength={200} required />
                    </label>
                    <label>
                      {en.cloneWorkspace}
                      <select name="workspaceId" required>
                        {editableWorkspaces.map((workspace) => (
                          <option key={workspace.id} value={workspace.id}>
                            {workspace.name}
                          </option>
                        ))}
                      </select>
                    </label>
                    <button type="submit">{en.cloneHeading}</button>
                  </form>
                </details>
              )}

              <dl className="kv-grid">
                <div className="kv-item">
                  <dt>Canonical UUID</dt>
                  <dd>{detail.object.id}</dd>
                </div>
                <div className="kv-item">
                  <dt>Home Workspace</dt>
                  <dd>{detail.object.workspaceKey}</dd>
                </div>
                <div className="kv-item">
                  <dt>Canonical Parent</dt>
                  <dd>{detail.object.parentObjectKey ?? 'Root (none)'}</dd>
                </div>
                <div className="kv-item">
                  <dt>Owner Team</dt>
                  <dd>{detail.object.ownerTeam}</dd>
                </div>
                <div className="kv-item">
                  <dt>Classification</dt>
                  <dd>{detail.object.classification}</dd>
                </div>
                <div className="kv-item">
                  <dt>Row Version</dt>
                  <dd>v{detail.object.rowVersion}</dd>
                </div>
              </dl>

              {detail.object.hasSensitiveFields && (
                <div className="sensitive-box" data-testid="sensitive-panel">
                  <strong>
                    {detail.object.sensitiveFieldsRevealed
                      ? 'Sensitive Fields (Authorized Reveal)'
                      : 'Sensitive Fields Redacted (Toggle OFF)'}
                  </strong>
                  {detail.object.sensitiveFieldsRevealed ? (
                    <div style={{ marginTop: 6 }}>
                      {detail.object.sensitiveEndpoint && (
                        <div>
                          Endpoint: <code>{detail.object.sensitiveEndpoint}</code>
                        </div>
                      )}
                      {detail.object.sensitiveNotes && (
                        <div style={{ marginTop: 4 }}>{detail.object.sensitiveNotes}</div>
                      )}
                    </div>
                  ) : (
                    <p className="muted" style={{ margin: '6px 0 0' }}>
                      Restricted values are omitted by the server when sensitive mode is OFF.
                    </p>
                  )}
                </div>
              )}

              <div className="section-block">
                <h3>
                  {en.directChildrenHeading} ({detail.directChildren.length})
                </h3>
                {detail.directChildren.length === 0 ? (
                  <p className="muted">{en.noChildren}</p>
                ) : (
                  detail.directChildren.map((child) => (
                    <div key={child.id} className="child-item">
                      <span>
                        <strong className="obj-key">{child.objectKey}</strong> — {child.title}
                      </span>
                      <button type="button" onClick={() => setSelectedId(child.id)}>
                        Inspect
                      </button>
                    </div>
                  ))
                )}

                {detail.canEdit && (
                  <form onSubmit={handleMoveParent} className="inline-row" style={{ marginTop: 10 }}>
                    <label className="muted" htmlFor="move-parent-select">
                      {en.moveParentLabel}:
                    </label>
                    <select
                      id="move-parent-select"
                      value={moveParentId}
                      onChange={(e) => setMoveParentId(e.target.value)}
                    >
                      <option value="">None (Root)</option>
                      {objects
                        .filter(
                          (o) => o.workspaceId === detail.object.workspaceId && o.id !== detail.object.id,
                        )
                        .map((o) => (
                          <option key={o.id} value={o.id}>
                            {o.objectKey} ({o.objectTypeKey})
                          </option>
                        ))}
                    </select>
                    <button type="submit">{en.moveParentButton}</button>
                  </form>
                )}
              </div>

              <div className="section-block">
                <h3>
                  {en.outgoingHeading} ({detail.outgoingRelationships.length})
                </h3>
                {detail.outgoingRelationships.length === 0 ? (
                  <p className="muted">{en.noRelationships}</p>
                ) : (
                  detail.outgoingRelationships.map((rel) => (
                    <div key={rel.id} className="rel-item">
                      <div>
                        <span className="obj-key">{rel.relationshipKey}</span>{' '}
                        <strong>{rel.relationshipTypeKey}</strong> →{' '}
                        <button type="button" onClick={() => setSelectedId(rel.targetObjectId)}>
                          {rel.targetObjectKey}
                        </button>
                        <div className="muted">
                          {rel.protocol} · {rel.purpose}
                        </div>
                      </div>
                      <span className="badge">{rel.workspaceKey}</span>
                    </div>
                  ))
                )}
              </div>

              <div className="section-block">
                <h3>
                  {en.incomingHeading} ({detail.incomingRelationships.length})
                </h3>
                {detail.incomingRelationships.length === 0 ? (
                  <p className="muted">{en.noRelationships}</p>
                ) : (
                  detail.incomingRelationships.map((rel) => (
                    <div key={rel.id} className="rel-item">
                      <div>
                        <span className="obj-key">{rel.relationshipKey}</span>{' '}
                        <button type="button" onClick={() => setSelectedId(rel.sourceObjectId)}>
                          {rel.sourceObjectKey}
                        </button>{' '}
                        <strong>{rel.relationshipTypeKey}</strong> → {rel.targetObjectKey}
                        <div className="muted">
                          {rel.protocol} · {rel.purpose}
                        </div>
                      </div>
                      <span className="badge">{rel.workspaceKey}</span>
                    </div>
                  ))
                )}
              </div>

              <div className="section-block">
                <h3>
                  {en.reuseGrantsHeading} ({detail.reuseGrants.length})
                </h3>
                {detail.reuseGrants.length === 0 ? (
                  <p className="muted">{en.noReuseGrants}</p>
                ) : (
                  detail.reuseGrants.map((grant) => (
                    <div key={grant.id} className="rel-item">
                      <div>
                        <strong>{grant.targetWorkspaceKey}</strong> ({grant.targetWorkspaceName})
                        <div className="muted">{grant.reason}</div>
                      </div>
                      <span className="badge badge-reused">Granted by {grant.grantedBy}</span>
                    </div>
                  ))
                )}

                {detail.canManageReuseGrants && (
                  <form onSubmit={handleCreateReuseGrant} className="inline-row" style={{ marginTop: 10 }}>
                    <select
                      aria-label="Grant target workspace"
                      value={grantTargetWs}
                      onChange={(e) => setGrantTargetWs(e.target.value)}
                    >
                      <option value="">Select workspace…</option>
                      {workspaces
                        .filter((w) => w.id !== detail.object.workspaceId)
                        .map((w) => (
                          <option key={w.id} value={w.id}>
                            {w.key}
                          </option>
                        ))}
                    </select>
                    <input
                      placeholder="Reuse justification"
                      value={grantReason}
                      onChange={(e) => setGrantReason(e.target.value)}
                    />
                    <button type="submit">{en.grantReuseButton}</button>
                  </form>
                )}
              </div>
            </div>
          )}
        </section>
      </main>
    </div>
  );
}
