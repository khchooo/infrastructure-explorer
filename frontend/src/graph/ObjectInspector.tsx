import { type ReactNode, useEffect, useRef, useState } from 'react';
import { jiraIntegrationApi, liveStatusApi, objectDetailApi } from '../api/client';
import type { JiraObjectSummaryDto, ObjectLiveStatusDto, ScopedObjectDetailDto } from '../api/types';
import { useLocale } from '../i18n/locales';
import { getLiveStatusLabel, getLiveStatusToneClass } from './liveStatusHelper';
import { TopologyIcon } from './TopologyIcons';

export interface ObjectInspectorProps {
  open: boolean;
  user: string;
  objectId: string;
  fallbackTitle?: string;
  fallbackKey?: string;
  fallbackCategory?: string;
  onClose: () => void;
  onOpenDetailedView?: (objectId: string) => void;
  onExploreDependencies?: (objectId: string) => void;
  onOpenSourceDiagram?: (diagramId: string, releaseId: string) => void;
  onSelectObject?: (objectId: string) => void;
  extraSections?: ReactNode;
  returnFocusRef?: React.RefObject<HTMLElement | null>;
}

export function ObjectInspector({
  open,
  user,
  objectId,
  fallbackTitle,
  fallbackKey,
  fallbackCategory,
  onClose,
  onOpenDetailedView,
  onExploreDependencies,
  onOpenSourceDiagram,
  onSelectObject,
  extraSections,
  returnFocusRef,
}: ObjectInspectorProps) {
  const { messages } = useLocale();
  const s = messages.shell;
  const t = messages.detail;
  const tm = messages.map;
  const tj = messages.jira;
  const tl = messages.liveStatus;

  const [detail, setDetail] = useState<ScopedObjectDetailDto | null>(null);
  const [jiraSummary, setJiraSummary] = useState<JiraObjectSummaryDto | null>(null);
  const [liveStatus, setLiveStatus] = useState<ObjectLiveStatusDto | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const closeBtnRef = useRef<HTMLButtonElement>(null);
  const wasOpenRef = useRef(false);

  // Restore focus when drawer transitions from open -> closed
  useEffect(() => {
    if (open && !wasOpenRef.current) {
      requestAnimationFrame(() => closeBtnRef.current?.focus());
    } else if (!open && wasOpenRef.current) {
      requestAnimationFrame(() => returnFocusRef?.current?.focus());
    }
    wasOpenRef.current = open;
  }, [open, returnFocusRef]);

  // Escape closes drawer without clearing selection or resetting viewport
  useEffect(() => {
    if (!open) return;
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.stopPropagation();
        onClose();
      }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [open, onClose]);

  useEffect(() => {
    if (!open || !user || !objectId) {
      return;
    }
    let active = true;
    setLoading(true);
    setError('');
    setJiraSummary(null);
    setLiveStatus(null);
    objectDetailApi
      .getScopedDetail(user, objectId)
      .then((data) => {
        if (active) setDetail(data);
      })
      .catch((err: Error) => {
        if (active) {
          setDetail(null);
          setError(err.message);
        }
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    jiraIntegrationApi
      .getObjectSummary(user, objectId)
      .then((summary) => {
        if (active && Array.isArray(summary?.techDebtItems) && Array.isArray(summary?.assets)) {
          setJiraSummary(summary);
        }
      })
      .catch(() => {
        if (active) setJiraSummary(null);
      });

    liveStatusApi
      .getObjectStatus(user, objectId)
      .then((ls) => {
        if (active && typeof ls?.normalizedStatus === 'string' && Array.isArray(ls?.checks)) {
          setLiveStatus(ls);
        }
      })
      .catch(() => {
        if (active) setLiveStatus(null);
      });

    return () => {
      active = false;
    };
  }, [open, user, objectId]);

  if (!open || !objectId) return null;

  const matched = detail?.object?.id === objectId ? detail : null;
  const parentChain = matched?.parentChain ?? [];
  const internalChildren = matched?.internalChildren ?? [];
  const externalUpstream = matched?.externalUpstream ?? [];
  const externalDownstream = matched?.externalDownstream ?? [];
  const providedApis = matched?.providedApis ?? [];
  const consumedApis = matched?.consumedApis ?? [];
  const publishedDiagrams = matched?.publishedDiagrams ?? [];
  const title = matched?.object.title ?? fallbackTitle ?? objectId;
  const objectKey = matched?.object.objectKey ?? fallbackKey ?? '';
  const objectType = matched?.object.objectTypeName ?? matched?.object.objectTypeKey ?? '';
  const category = matched?.object.category ?? fallbackCategory ?? 'api';
  const totalDeps = externalUpstream.length + externalDownstream.length;
  const totalApis = providedApis.length + consumedApis.length;

  return (
    <aside
      className="ash-inspector-overlay"
      aria-label={s.objectDetailsDrawer}
      data-testid="object-inspector-drawer"
    >
      <div className="ash-inspector-head">
        <div className="ash-inspector-title-row">
          <span className="ash-inspector-icon" aria-hidden="true">
            <TopologyIcon
              category={category}
              objectTypeKey={matched?.object.objectTypeKey}
              objectKey={objectKey}
              size={18}
            />
          </span>
          <div style={{ minWidth: 0 }}>
            <span className="eyebrow">{objectType || category}</span>
            <h2>{title}</h2>
            {objectKey && <small className="obj-key">{objectKey}</small>}
          </div>
        </div>
        <button
          ref={closeBtnRef}
          type="button"
          className="ash-inspector-close"
          onClick={onClose}
          aria-label={s.close}
          data-testid="inspector-close-btn"
        >
          ✕
        </button>
      </div>

      <div className="ash-inspector-actions">
        {onOpenDetailedView ? (
          <button
            type="button"
            className="btn-primary"
            onClick={() => onOpenDetailedView(objectId)}
            data-testid="inspector-detailed-view"
          >
            {t.drillDown}
          </button>
        ) : (
          <a
            href={`/object-detail?id=${encodeURIComponent(objectId)}&user=${encodeURIComponent(user)}`}
            className="btn-primary ash-btn-link"
            data-testid="inspector-detailed-view"
          >
            {t.drillDown}
          </a>
        )}
        {onExploreDependencies ? (
          <button
            type="button"
            onClick={() => onExploreDependencies(objectId)}
            data-testid="inspector-explore-deps"
          >
            {tm.exploreDependencies}
          </button>
        ) : (
          <a
            href={`/dependency-explorer?focus=${encodeURIComponent(objectId)}&user=${encodeURIComponent(user)}`}
            className="ash-btn-link"
            data-testid="inspector-explore-deps"
          >
            {tm.exploreDependencies}
          </a>
        )}
        {matched?.canEdit && (
          <a
            href={`/catalog?selected=${encodeURIComponent(objectId)}&user=${encodeURIComponent(user)}`}
            className="ash-btn-link"
            data-testid="inspector-edit-object"
          >
            {s.editObject}
          </a>
        )}
      </div>

      <div className="ash-inspector-body">
        {loading && !matched && <p className="muted">{messages.common.loading}</p>}
        {error && (
          <p className="banner banner-error" role="alert">
            {error}
          </p>
        )}

        {matched && (
          <>
            <details className="ash-accordion" open>
              <summary>{s.inspectorOverview}</summary>
              <div className="ash-acc-content">
                {matched.description && <p className="muted">{matched.description}</p>}
                <dl className="ash-kv">
                  <div>
                    <dt>{tm.owner}</dt>
                    <dd>{matched.object.ownerTeam || '—'}</dd>
                  </div>
                  <div>
                    <dt>{tm.classification}</dt>
                    <dd>{matched.object.classification}</dd>
                  </div>
                  <div>
                    <dt>{tm.workspace}</dt>
                    <dd>{matched.object.workspaceKey}</dd>
                  </div>
                  <div>
                    <dt>{s.canonicalId}</dt>
                    <dd className="ash-mono">{matched.object.id}</dd>
                  </div>
                </dl>
                {parentChain.length > 0 && (
                  <div className="ash-parent-chain">
                    <span className="eyebrow">{s.parentHierarchy}</span>
                    <div className="inline-row">
                      {parentChain.map((crumb, i) => (
                        <span key={crumb.id} className="inline-row" style={{ gap: 4 }}>
                          {i > 0 && <span aria-hidden="true">→</span>}
                          <a
                            href={`/object-detail?id=${encodeURIComponent(crumb.id)}&user=${encodeURIComponent(user)}`}
                            className="ash-crumb-chip"
                          >
                            {crumb.title}
                          </a>
                        </span>
                      ))}
                    </div>
                  </div>
                )}
              </div>
            </details>

            <details className="ash-accordion" open={internalChildren.length > 0}>
              <summary>
                {t.tabInternal} ({internalChildren.length})
              </summary>
              <div className="ash-acc-content">
                {internalChildren.length === 0 ? (
                  <p className="muted">{s.noDirectChildrenShort}</p>
                ) : (
                  <ul className="ash-plain-list">
                    {internalChildren.map((child) => (
                      <li key={child.id}>
                        <button
                          type="button"
                          className="ash-dep-pill"
                          onClick={() =>
                            onOpenDetailedView
                              ? onOpenDetailedView(child.id)
                              : location.assign(
                                  `/object-detail?id=${encodeURIComponent(child.id)}&user=${encodeURIComponent(user)}`,
                                )
                          }
                        >
                          <strong>{child.title}</strong>
                          <small>
                            {child.objectTypeKey} · {child.objectKey}
                            {child.directChildCount > 0
                              ? ` · ${child.directChildCount} ${t.subServices}`
                              : ''}
                          </small>
                        </button>
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            </details>

            <details className="ash-accordion" open={totalDeps > 0}>
              <summary>
                {s.inspectorDependencies} ({totalDeps})
              </summary>
              <div className="ash-acc-content">
                {totalDeps === 0 ? (
                  <p className="muted">{messages.catalog.noRelationships}</p>
                ) : (
                  <>
                    {externalUpstream.length > 0 && (
                      <div>
                        <span className="eyebrow">
                          {tm.upstream} ({externalUpstream.length})
                        </span>
                        <ul className="ash-plain-list">
                          {externalUpstream.map((dep) => (
                            <li key={dep.relationshipId}>
                              <button
                                type="button"
                                className="ash-dep-pill"
                                onClick={() =>
                                  onSelectObject
                                    ? onSelectObject(dep.counterpartyId)
                                    : location.assign(
                                        `/object-detail?id=${encodeURIComponent(dep.counterpartyId)}&user=${encodeURIComponent(user)}`,
                                      )
                                }
                              >
                                <strong>{dep.counterpartyTitle}</strong>
                                <small>
                                  {dep.relationshipTypeName}
                                  {dep.protocol ? ` · ${dep.protocol}` : ''}
                                </small>
                              </button>
                            </li>
                          ))}
                        </ul>
                      </div>
                    )}
                    {externalDownstream.length > 0 && (
                      <div style={{ marginTop: externalUpstream.length > 0 ? 10 : 0 }}>
                        <span className="eyebrow">
                          {tm.downstream} ({externalDownstream.length})
                        </span>
                        <ul className="ash-plain-list">
                          {externalDownstream.map((dep) => (
                            <li key={dep.relationshipId}>
                              <button
                                type="button"
                                className="ash-dep-pill"
                                onClick={() =>
                                  onSelectObject
                                    ? onSelectObject(dep.counterpartyId)
                                    : location.assign(
                                        `/object-detail?id=${encodeURIComponent(dep.counterpartyId)}&user=${encodeURIComponent(user)}`,
                                      )
                                }
                              >
                                <strong>{dep.counterpartyTitle}</strong>
                                <small>
                                  {dep.relationshipTypeName}
                                  {dep.protocol ? ` · ${dep.protocol}` : ''}
                                </small>
                              </button>
                            </li>
                          ))}
                        </ul>
                      </div>
                    )}
                  </>
                )}
              </div>
            </details>

            <details className="ash-accordion">
              <summary>
                {t.tabApis} ({totalApis})
              </summary>
              <div className="ash-acc-content">
                {totalApis === 0 ? (
                  <p className="muted">{t.noProvidedApis}</p>
                ) : (
                  <ul className="ash-plain-list">
                    {providedApis.map((api) => (
                      <li key={api.id} className="ash-api-row">
                        <strong>{api.name}</strong>
                        <small>
                          {s.apiProvidedBadge} · {api.protocol} · {api.endpointPattern}
                        </small>
                      </li>
                    ))}
                    {consumedApis.map((api) => (
                      <li key={api.id} className="ash-api-row">
                        <strong>{api.name}</strong>
                        <small>
                          {s.apiConsumedBadge} · {api.protocol} · {api.providerObjectKey}
                        </small>
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            </details>

            <details className="ash-accordion" open={publishedDiagrams.length > 0}>
              <summary>
                {messages.builder.whereUsed} ({publishedDiagrams.length})
              </summary>
              <div className="ash-acc-content">
                {publishedDiagrams.length === 0 ? (
                  <p className="muted">{t.noPublishedSources}</p>
                ) : (
                  <ul className="ash-plain-list">
                    {publishedDiagrams.map((src) => (
                      <li key={`${src.diagramId}-${src.releaseId}`}>
                        <button
                          type="button"
                          className="ash-dep-pill"
                          onClick={() =>
                            onOpenSourceDiagram
                              ? onOpenSourceDiagram(src.diagramId, src.releaseId)
                              : location.assign(
                                  `/diagram?id=${encodeURIComponent(src.diagramId)}&release=${encodeURIComponent(src.releaseId)}&user=${encodeURIComponent(user)}`,
                                )
                          }
                        >
                          <strong>{src.diagramTitle}</strong>
                          <small>
                            {tm.release} {src.releaseVersion} · {src.workspaceKey}
                          </small>
                        </button>
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            </details>
          </>
        )}

        {jiraSummary && (
          <>
            <details
              className="ash-accordion"
              open={jiraSummary.techDebtItems.length > 0}
              data-testid="inspector-tech-debt"
            >
              <summary>
                {tj.inspectorTechDebt} ({jiraSummary.techDebtItems.length})
              </summary>
              <div className="ash-acc-content">
                {!jiraSummary.enabled ? (
                  <p className="muted">{tj.disabledBanner}</p>
                ) : jiraSummary.techDebtItems.length === 0 ? (
                  <p className="muted">{tj.noObjectDebt}</p>
                ) : (
                  <ul className="ash-plain-list">
                    {jiraSummary.techDebtItems.map((debt) => (
                      <li key={debt.id} className="ash-api-row">
                        <div className="inline-row" style={{ justifyContent: 'space-between', gap: 6 }}>
                          <strong>{debt.jiraIssueKey}</strong>
                          <span className={`ash-badge ash-sev-${debt.severity.toLowerCase()}`}>
                            {debt.severity}
                          </span>
                        </div>
                        <div style={{ fontSize: '0.82rem', marginTop: 2 }}>{debt.summary}</div>
                        <small>
                          {debt.lifecycleStatus}
                          {debt.progressPercent !== null
                            ? ` · ${debt.progressPercent}%`
                            : ` · ${tj.progressNa}`}
                          {debt.isStale ? ` · ${tj.staleBadge}` : ''}
                        </small>
                      </li>
                    ))}
                  </ul>
                )}
                {jiraSummary.enabled && (
                  <a
                    href={`/tech-debt?objectId=${encodeURIComponent(objectId)}&user=${encodeURIComponent(user)}`}
                    className="ash-crumb-chip"
                    style={{ display: 'inline-block', marginTop: 8 }}
                  >
                    {tj.openTechDebtRegister} →
                  </a>
                )}
              </div>
            </details>

            <details
              className="ash-accordion"
              open={jiraSummary.assets.length > 0}
              data-testid="inspector-jira-assets"
            >
              <summary>
                {tj.inspectorJiraAssets} ({jiraSummary.assets.length})
              </summary>
              <div className="ash-acc-content">
                {!jiraSummary.enabled ? (
                  <p className="muted">{tj.disabledBanner}</p>
                ) : jiraSummary.assets.length === 0 ? (
                  <p className="muted">{tj.noObjectAssets}</p>
                ) : (
                  <ul className="ash-plain-list">
                    {jiraSummary.assets.map((asset) => (
                      <li key={asset.id} className="ash-api-row">
                        <div className="inline-row" style={{ justifyContent: 'space-between', gap: 6 }}>
                          <strong>{asset.externalAssetKey}</strong>
                          <span
                            className={`ash-badge${asset.mappingStatus === 'Conflict' ? ' ash-badge-warn' : ''}`}
                          >
                            {asset.mappingStatus}
                          </span>
                        </div>
                        <small>
                          {asset.assetType} · {asset.externalOwner}
                          {asset.isStale ? ` · ${tj.staleBadge}` : ''}
                        </small>
                        {asset.conflictNotes && (
                          <div className="ash-conflict-note">{asset.conflictNotes}</div>
                        )}
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            </details>
          </>
        )}

        {liveStatus && (
          <details className="ash-accordion" open data-testid="inspector-live-status">
            <summary>{tl.inspectorSection}</summary>
            <div className="ash-acc-content">
              <div
                className="inline-row"
                style={{ justifyContent: 'space-between', gap: 6, marginBottom: 6 }}
              >
                <span className={`ash-badge ${getLiveStatusToneClass(liveStatus.normalizedStatus)}`}>
                  {getLiveStatusLabel(liveStatus.normalizedStatus, tl)}
                </span>
                {liveStatus.ageSeconds !== null && liveStatus.freshnessTtlSeconds !== null && (
                  <small className="muted">
                    {liveStatus.ageSeconds}s / {liveStatus.freshnessTtlSeconds}s TTL
                  </small>
                )}
              </div>
              {liveStatus.reason && (
                <p className="muted" style={{ margin: '4px 0 6px' }}>
                  {liveStatus.reason}
                </p>
              )}
              <dl className="ash-kv">
                <div>
                  <dt>{tl.observedAtLabel}</dt>
                  <dd>
                    {liveStatus.observedAtUtc ? new Date(liveStatus.observedAtUtc).toLocaleTimeString() : '—'}
                  </dd>
                </div>
                <div>
                  <dt>{tl.fetchedAtLabel}</dt>
                  <dd>{new Date(liveStatus.fetchedAtUtc).toLocaleTimeString()}</dd>
                </div>
              </dl>
              {liveStatus.checks.length > 0 && (
                <ul className="ash-plain-list" style={{ marginTop: 8 }}>
                  {liveStatus.checks.map((chk) => (
                    <li key={chk.mappingId} className="ash-api-row">
                      <strong>{chk.checkDisplayName}</strong>
                      <small>
                        {chk.externalCheckId} · {getLiveStatusLabel(chk.normalizedStatus, tl)}
                      </small>
                    </li>
                  ))}
                </ul>
              )}
              <a
                href={`/live-status?user=${encodeURIComponent(user)}`}
                className="ash-crumb-chip"
                style={{ display: 'inline-block', marginTop: 8 }}
              >
                {tl.openConsoleLink} →
              </a>
            </div>
          </details>
        )}

        {extraSections}

        <details className="ash-accordion">
          <summary>{s.scheduledCapabilities}</summary>
          <div className="ash-acc-content">
            <ul className="ash-scheduled-list">
              <li>
                <span>{s.navDocumentation}</span>
                <span className="ash-nav-pill">OQ-15</span>
              </li>
              <li>
                <span>{s.navBia}</span>
                <span className="ash-nav-pill">OQ-19</span>
              </li>
              <li>
                <span>{s.modeSimulation}</span>
                <span className="ash-nav-pill">M9</span>
              </li>
            </ul>
          </div>
        </details>
      </div>
    </aside>
  );
}
