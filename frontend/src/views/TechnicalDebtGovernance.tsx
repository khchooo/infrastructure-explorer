import { useCallback, useEffect, useMemo, useState } from 'react';
import { catalogApi, jiraIntegrationApi } from '../api/client';
import type {
  DevIdentitySummary,
  JiraAssetsResponseDto,
  JiraIntegrationStatusDto,
  JiraSyncResultDto,
  JiraTechDebtItemDto,
  JiraTechDebtResponseDto,
} from '../api/types';
import { AppShell } from '../components/AppShell';
import { useLocale } from '../i18n/locales';

type ActiveTab = 'tech-debt' | 'assets';

function formatCurrency(amount: number | null, currency: string, unknownLabel: string) {
  if (amount === null || amount === undefined) return unknownLabel;
  return `${currency} ${amount.toLocaleString(undefined, { maximumFractionDigits: 0 })}`;
}

function severityTone(severity: string): string {
  switch (severity.toLowerCase()) {
    case 'critical':
      return 'ash-sev-critical';
    case 'high':
      return 'ash-sev-high';
    case 'medium':
      return 'ash-sev-medium';
    default:
      return 'ash-sev-low';
  }
}

export default function TechnicalDebtGovernance() {
  const { messages } = useLocale();
  const s = messages.shell;
  const tc = messages.common;
  const tj = messages.jira;

  const params = useMemo(() => new URLSearchParams(location.search), []);
  const initialTab: ActiveTab = params.get('tab') === 'assets' ? 'assets' : 'tech-debt';
  const initialUserParam = params.get('user') ?? '';
  const initialObjectFilter = params.get('objectId') ?? '';

  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');
  const [tab, setTab] = useState<ActiveTab>(initialTab);
  const [status, setStatus] = useState<JiraIntegrationStatusDto | null>(null);
  const [debtData, setDebtData] = useState<JiraTechDebtResponseDto | null>(null);
  const [assetsData, setAssetsData] = useState<JiraAssetsResponseDto | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  // Debt filters
  const [severity, setSeverity] = useState('');
  const [lifecycle, setLifecycle] = useState('');
  const [category, setCategory] = useState('');
  const [search, setSearch] = useState('');
  const [includeResolved, setIncludeResolved] = useState(true);
  const [expandedId, setExpandedId] = useState('');

  // Asset filters & fixture sync controls
  const [mappingStatus, setMappingStatus] = useState('');
  const [assetSearch, setAssetSearch] = useState('');
  const [scenario, setScenario] = useState<'baseline' | 'key_rename' | 'outage'>('baseline');
  const [syncBusy, setSyncBusy] = useState(false);
  const [syncResult, setSyncResult] = useState<JiraSyncResultDto | null>(null);

  useEffect(() => {
    document.title = `${tj.title} — ${tc.appTitle}`;
  }, [tj.title, tc.appTitle]);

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
    setLoading(true);
    setError('');
    try {
      const [st, td, as] = await Promise.all([
        jiraIntegrationApi.getStatus(user),
        jiraIntegrationApi.listTechDebt(user, {
          severity: severity || undefined,
          status: lifecycle || undefined,
          category: category || undefined,
          search: search || undefined,
          objectId: initialObjectFilter || undefined,
          includeResolved,
        }),
        jiraIntegrationApi.listAssets(user, {
          status: mappingStatus || undefined,
          search: assetSearch || undefined,
          objectId: initialObjectFilter || undefined,
        }),
      ]);
      setStatus(st);
      setDebtData(td);
      setAssetsData(as);
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setLoading(false);
    }
  }, [
    user,
    severity,
    lifecycle,
    category,
    search,
    includeResolved,
    mappingStatus,
    assetSearch,
    initialObjectFilter,
  ]);

  useEffect(() => {
    void loadAll();
  }, [loadAll]);

  const runFixtureSync = async (dryRun: boolean) => {
    if (!user || syncBusy) return;
    setSyncBusy(true);
    setError('');
    try {
      const result = await jiraIntegrationApi.runSync(user, {
        target: 'all',
        dryRun,
        scenario,
      });
      setSyncResult(result);
      await loadAll();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setSyncBusy(false);
    }
  };

  const categories = useMemo(() => {
    const set = new Set<string>();
    for (const item of debtData?.items ?? []) {
      if (item.category) set.add(item.category);
    }
    return [...set].sort();
  }, [debtData]);

  const isDisabled = status !== null && !status.enabled;
  const isStale = Boolean(status?.assetsConnector.isStale || status?.techDebtConnector.isStale);
  const lastSync =
    status?.techDebtConnector.lastSuccessfulSyncAtUtc ??
    status?.assetsConnector.lastSuccessfulSyncAtUtc ??
    null;

  return (
    <AppShell
      activePath="/tech-debt"
      breadcrumb={tj.title}
      skipToId="tech-debt-main"
      skipLabel={tj.title}
      identities={identities}
      user={user}
      onUserChange={(next) => {
        setSyncResult(null);
        setExpandedId('');
        setUser(next);
      }}
    >
      <main id="tech-debt-main" tabIndex={-1} className="m6-page">
        <section className="ash-hero">
          <div
            style={{
              display: 'flex',
              justifyContent: 'space-between',
              gap: 16,
              flexWrap: 'wrap',
              alignItems: 'flex-start',
            }}
          >
            <div>
              <span className="eyebrow">{tj.eyebrow}</span>
              <h1 style={{ margin: '4px 0 6px' }}>{tj.title}</h1>
              <p className="muted" style={{ margin: 0, maxWidth: 760 }}>
                {tj.subtitle}
              </p>
            </div>
            <div className="inline-row" style={{ gap: 8, flexWrap: 'wrap' }}>
              <span className="ash-badge">{tj.readOnlyBadge}</span>
              <span className="ash-badge">{tj.fixtureBadge}</span>
              <span className="ash-badge" data-testid="jira-last-sync">
                {tj.lastSyncLabel}: {lastSync ? new Date(lastSync).toLocaleString() : tj.neverSynced}
              </span>
            </div>
          </div>
        </section>

        {isDisabled && (
          <p className="banner banner-warn" role="status" data-testid="jira-disabled-banner">
            {tj.disabledBanner}
          </p>
        )}

        {isStale && !isDisabled && (
          <p className="banner banner-warn" role="status" data-testid="jira-stale-banner">
            <strong>{tj.staleBadge}:</strong> {tj.staleBanner}
          </p>
        )}

        {error && (
          <p className="banner banner-error" role="alert">
            {error}
          </p>
        )}

        <div className="ash-tab-bar" role="tablist" aria-label={tj.title} style={{ marginBottom: 14 }}>
          <button
            type="button"
            role="tab"
            aria-selected={tab === 'tech-debt'}
            className={tab === 'tech-debt' ? 'is-active' : undefined}
            onClick={() => setTab('tech-debt')}
            data-testid="tab-tech-debt"
          >
            {tj.tabTechDebt} ({debtData?.summary.activeCount ?? 0})
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={tab === 'assets'}
            className={tab === 'assets' ? 'is-active' : undefined}
            onClick={() => setTab('assets')}
            data-testid="tab-jira-assets"
          >
            {tj.tabAssets} (
            {(assetsData?.mappedCount ?? 0) +
              (assetsData?.conflictCount ?? 0) +
              (assetsData?.unmappedCount ?? 0)}
            )
          </button>
        </div>

        {tab === 'tech-debt' && debtData && (
          <section aria-label={tj.tabTechDebt} style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
            <div className="ash-kpi-grid">
              <article className="ash-kpi-card">
                <span className="ash-kpi-label">{tj.kpiActiveDebt}</span>
                <strong className="ash-kpi-value" data-testid="kpi-active-debt">
                  {debtData.summary.activeCount}
                </strong>
                <span className="muted" style={{ fontSize: '0.78rem' }}>
                  {debtData.summary.unmappedCount} {tj.unmappedBadge.toLowerCase()}
                </span>
              </article>
              <article className="ash-kpi-card">
                <span className="ash-kpi-label">{tj.kpiCriticalHigh}</span>
                <strong className="ash-kpi-value" data-testid="kpi-critical-debt">
                  {debtData.summary.criticalCount} / {debtData.summary.highCount}
                </strong>
                <span className="muted" style={{ fontSize: '0.78rem' }}>
                  {debtData.summary.mediumCount} Med · {debtData.summary.lowCount} Low
                </span>
              </article>
              <article className="ash-kpi-card">
                <span className="ash-kpi-label">{tj.kpiOverdue}</span>
                <strong className="ash-kpi-value">{debtData.summary.overdueCount}</strong>
                <span className="muted" style={{ fontSize: '0.78rem' }}>
                  {debtData.summary.deferredOrAcceptedCount} {tj.kpiDeferred.toLowerCase()}
                </span>
              </article>
              <article className="ash-kpi-card">
                <span className="ash-kpi-label">{tj.kpiPrincipal}</span>
                <strong className="ash-kpi-value" style={{ fontSize: '1.35rem' }}>
                  {formatCurrency(
                    debtData.summary.knownPrincipalTotal,
                    debtData.summary.costCurrency,
                    tj.unknownValue,
                  )}
                </strong>
                <span className="muted" style={{ fontSize: '0.76rem' }}>
                  {debtData.summary.unknownCostCount} {tj.unknownCostNote}
                </span>
              </article>
            </div>

            <section
              className="panel"
              style={{ display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'end' }}
            >
              <label style={{ minWidth: 220, flex: '1 1 220px' }}>
                {tj.filterSearch}
                <input
                  type="search"
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  placeholder="TDM-101, SVC-AUTH-TOKEN..."
                  data-testid="debt-search-input"
                />
              </label>
              <label>
                {tj.filterSeverity}
                <select
                  value={severity}
                  onChange={(e) => setSeverity(e.target.value)}
                  data-testid="debt-severity-select"
                >
                  <option value="">{tj.allSeverities}</option>
                  <option value="Critical">Critical</option>
                  <option value="High">High</option>
                  <option value="Medium">Medium</option>
                  <option value="Low">Low</option>
                </select>
              </label>
              <label>
                {tj.filterStatus}
                <select
                  value={lifecycle}
                  onChange={(e) => setLifecycle(e.target.value)}
                  data-testid="debt-status-select"
                >
                  <option value="">{tj.allStatuses}</option>
                  <option value="Identified">Identified</option>
                  <option value="Assessment">Assessment</option>
                  <option value="Prioritized">Prioritized</option>
                  <option value="Planned">Planned</option>
                  <option value="InProgress">InProgress</option>
                  <option value="Validation">Validation</option>
                  <option value="Deferred">Deferred</option>
                  <option value="AcceptedRisk">AcceptedRisk</option>
                  <option value="Resolved">Resolved</option>
                </select>
              </label>
              <label>
                {tj.filterCategory}
                <select value={category} onChange={(e) => setCategory(e.target.value)}>
                  <option value="">{tj.allCategories}</option>
                  {categories.map((c) => (
                    <option key={c} value={c}>
                      {c}
                    </option>
                  ))}
                </select>
              </label>
              <label
                style={{
                  display: 'flex',
                  flexDirection: 'row',
                  alignItems: 'center',
                  gap: 6,
                  paddingBottom: 8,
                }}
              >
                <input
                  type="checkbox"
                  checked={includeResolved}
                  onChange={(e) => setIncludeResolved(e.target.checked)}
                />
                <span>{tj.includeResolved}</span>
              </label>
            </section>

            <section className="panel" style={{ overflowX: 'auto' }}>
              {loading && !debtData.items.length ? (
                <p className="muted">{tc.loading}</p>
              ) : debtData.items.length === 0 ? (
                <p className="muted">{tj.noDebtMatches}</p>
              ) : (
                <table className="ash-table" data-testid="tech-debt-table">
                  <thead>
                    <tr>
                      <th>{tj.colIssue}</th>
                      <th>{tj.colSummary}</th>
                      <th>{tj.colSeverity}</th>
                      <th>{tj.colLifecycle}</th>
                      <th>{tj.colProgress}</th>
                      <th>{tj.colObjects}</th>
                      <th>{tj.colOwner}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {debtData.items.map((item) => (
                      <TechDebtRow
                        key={item.id}
                        item={item}
                        user={user}
                        expanded={expandedId === item.id}
                        onToggle={() => setExpandedId((prev) => (prev === item.id ? '' : item.id))}
                      />
                    ))}
                  </tbody>
                </table>
              )}
            </section>
          </section>
        )}

        {tab === 'assets' && assetsData && (
          <section aria-label={tj.tabAssets} style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
            <div className="ash-kpi-grid">
              <article className="ash-kpi-card">
                <span className="ash-kpi-label">{tj.assetsKpiMapped}</span>
                <strong className="ash-kpi-value" data-testid="kpi-assets-mapped">
                  {assetsData.mappedCount}
                </strong>
              </article>
              <article className="ash-kpi-card">
                <span className="ash-kpi-label">{tj.assetsKpiConflicts}</span>
                <strong className="ash-kpi-value" data-testid="kpi-assets-conflicts">
                  {assetsData.conflictCount}
                </strong>
              </article>
              <article className="ash-kpi-card">
                <span className="ash-kpi-label">{tj.assetsKpiUnmapped}</span>
                <strong className="ash-kpi-value" data-testid="kpi-assets-unmapped">
                  {assetsData.unmappedCount}
                </strong>
              </article>
            </div>

            {status?.canSync && (
              <section className="panel" data-testid="jira-sync-controls">
                <h2 style={{ marginTop: 0, fontSize: '1rem' }}>{tj.syncControlsTitle}</h2>
                <div className="inline-row" style={{ gap: 10, flexWrap: 'wrap', alignItems: 'end' }}>
                  <label style={{ minWidth: 280 }}>
                    {tj.scenarioLabel}
                    <select
                      value={scenario}
                      onChange={(e) => setScenario(e.target.value as 'baseline' | 'key_rename' | 'outage')}
                      data-testid="jira-scenario-select"
                    >
                      <option value="baseline">{tj.scenarioBaseline}</option>
                      <option value="key_rename">{tj.scenarioKeyRename}</option>
                      <option value="outage">{tj.scenarioOutage}</option>
                    </select>
                  </label>
                  <button
                    type="button"
                    disabled={syncBusy}
                    onClick={() => void runFixtureSync(true)}
                    data-testid="jira-dry-run-btn"
                  >
                    {tj.dryRunBtn}
                  </button>
                  <button
                    type="button"
                    className="btn-primary"
                    disabled={syncBusy}
                    onClick={() => void runFixtureSync(false)}
                    data-testid="jira-sync-btn"
                  >
                    {tj.runSyncBtn}
                  </button>
                </div>

                {syncResult && (
                  <div style={{ marginTop: 12 }} data-testid="jira-sync-result">
                    <p
                      className={`banner ${syncResult.status === 'Stale' ? 'banner-warn' : 'banner-ok'}`}
                      role="status"
                    >
                      <strong>{syncResult.isDryRun ? tj.dryRunPreviewTitle : syncResult.status}:</strong>{' '}
                      {syncResult.message}
                    </p>
                    {syncResult.isDryRun && syncResult.previewRows.length > 0 && (
                      <div style={{ maxHeight: 220, overflowY: 'auto', marginTop: 8 }}>
                        <table className="ash-table">
                          <thead>
                            <tr>
                              <th>Kind</th>
                              <th>External ID / Key</th>
                              <th>Title</th>
                              <th>{tj.colMappingStatus}</th>
                              <th>Notes</th>
                            </tr>
                          </thead>
                          <tbody>
                            {syncResult.previewRows.map((row) => (
                              <tr key={`${row.recordKind}-${row.externalId}`}>
                                <td>{row.recordKind}</td>
                                <td className="ash-mono">
                                  {row.externalKey} <small className="muted">({row.externalId})</small>
                                </td>
                                <td>{row.displayName}</td>
                                <td>
                                  <span className="ash-badge">{row.mappingStatus}</span>
                                </td>
                                <td className="muted">{row.note || '—'}</td>
                              </tr>
                            ))}
                          </tbody>
                        </table>
                      </div>
                    )}
                  </div>
                )}
              </section>
            )}

            <section
              className="panel"
              style={{ display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'end' }}
            >
              <label style={{ minWidth: 220, flex: '1 1 220px' }}>
                {s.searchButton}
                <input
                  type="search"
                  value={assetSearch}
                  onChange={(e) => setAssetSearch(e.target.value)}
                  placeholder="AST-1001, SVC-AUTH-TOKEN..."
                  data-testid="asset-search-input"
                />
              </label>
              <label>
                {tj.filterMappingStatus}
                <select
                  value={mappingStatus}
                  onChange={(e) => setMappingStatus(e.target.value)}
                  data-testid="asset-status-select"
                >
                  <option value="">{tj.allMappingStatuses}</option>
                  <option value="Mapped">Mapped</option>
                  <option value="Conflict">Conflict</option>
                  <option value="Unmapped">Unmapped</option>
                </select>
              </label>
            </section>

            <section className="panel" style={{ overflowX: 'auto' }}>
              {assetsData.items.length === 0 ? (
                <p className="muted">{tj.noAssetMatches}</p>
              ) : (
                <table className="ash-table" data-testid="jira-assets-table">
                  <thead>
                    <tr>
                      <th>{tj.colExternalAsset}</th>
                      <th>{tj.colAssetType}</th>
                      <th>{tj.colExternalOwner}</th>
                      <th>{tj.colCanonicalObject}</th>
                      <th>{tj.colMappingStatus}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {assetsData.items.map((asset) => (
                      <tr key={asset.id} data-external-id={asset.externalAssetId}>
                        <td>
                          <strong>{asset.externalAssetKey}</strong>
                          <div className="muted" style={{ fontSize: '0.76rem' }}>
                            {asset.displayName} · <span className="ash-mono">{asset.externalAssetId}</span>
                          </div>
                        </td>
                        <td>
                          {asset.assetType}
                          <div className="muted" style={{ fontSize: '0.75rem' }}>
                            {asset.externalStatus}
                          </div>
                        </td>
                        <td>
                          <div>{asset.externalOwner || '—'}</div>
                          {asset.canonicalOwnerTeam && (
                            <div className="muted" style={{ fontSize: '0.76rem' }}>
                              Explorer: <strong>{asset.canonicalOwnerTeam}</strong>
                            </div>
                          )}
                          {asset.conflictNotes && (
                            <div className="ash-conflict-note">{asset.conflictNotes}</div>
                          )}
                        </td>
                        <td>
                          {asset.canonicalObjectId ? (
                            <a
                              href={`/object-detail?id=${encodeURIComponent(asset.canonicalObjectId)}&user=${encodeURIComponent(user)}`}
                              className="ash-crumb-chip"
                            >
                              {asset.canonicalObjectTitle} ({asset.canonicalObjectKey})
                            </a>
                          ) : (
                            <span className="muted">—</span>
                          )}
                        </td>
                        <td>
                          <span
                            className={`ash-badge${
                              asset.mappingStatus === 'Conflict'
                                ? ' ash-badge-warn'
                                : asset.mappingStatus === 'Unmapped'
                                  ? ' ash-sev-high'
                                  : ''
                            }`}
                          >
                            {asset.mappingStatus}
                          </span>
                          {asset.isStale && (
                            <span className="ash-badge ash-badge-warn" style={{ marginLeft: 4 }}>
                              {tj.staleBadge}
                            </span>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </section>

            {status && status.recentRuns.length > 0 && (
              <section className="panel" style={{ overflowX: 'auto' }}>
                <h2 style={{ marginTop: 0, fontSize: '1rem' }}>{tj.recentRunsTitle}</h2>
                <table className="ash-table">
                  <thead>
                    <tr>
                      <th>Connector</th>
                      <th>Scenario</th>
                      <th>Status</th>
                      <th>Seen / Upserted / Unmapped / Conflicts</th>
                      <th>Completed</th>
                    </tr>
                  </thead>
                  <tbody>
                    {status.recentRuns.slice(0, 6).map((run) => (
                      <tr key={run.id}>
                        <td className="ash-mono">{run.connectorKey}</td>
                        <td>
                          {run.scenarioKey}
                          {run.isDryRun ? ' (dry-run)' : ''}
                        </td>
                        <td>
                          <span className={`ash-badge${run.status === 'Failed' ? ' ash-badge-warn' : ''}`}>
                            {run.status}
                          </span>
                        </td>
                        <td>
                          {run.recordsSeen} / {run.recordsUpserted} / {run.recordsUnmapped} /{' '}
                          {run.recordsConflicted}
                        </td>
                        <td className="muted">{new Date(run.completedAtUtc).toLocaleString()}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </section>
            )}
          </section>
        )}
      </main>
    </AppShell>
  );
}

function TechDebtRow({
  item,
  user,
  expanded,
  onToggle,
}: {
  item: JiraTechDebtItemDto;
  user: string;
  expanded: boolean;
  onToggle: () => void;
}) {
  const { messages } = useLocale();
  const tj = messages.jira;

  return (
    <>
      <tr data-issue-id={item.jiraIssueId} data-issue-key={item.jiraIssueKey}>
        <td>
          <button
            type="button"
            className="ash-link-btn"
            onClick={onToggle}
            aria-expanded={expanded}
            data-testid={`expand-debt-${item.jiraIssueKey}`}
          >
            <strong>{item.jiraIssueKey}</strong>
          </button>
          <div className="muted ash-mono" style={{ fontSize: '0.72rem' }}>
            {item.jiraIssueId}
          </div>
          {item.isStale && <span className="ash-badge ash-badge-warn">{tj.staleBadge}</span>}
        </td>
        <td>
          <div style={{ fontWeight: 600 }}>{item.summary}</div>
          <div className="muted" style={{ fontSize: '0.78rem' }}>
            {item.category} · {item.classification}
            {item.isUnmapped && (
              <span className="ash-badge ash-badge-warn" style={{ marginLeft: 6 }}>
                {tj.unmappedBadge}
              </span>
            )}
          </div>
        </td>
        <td>
          <span className={`ash-badge ${severityTone(item.severity)}`}>{item.severity}</span>
        </td>
        <td>
          <span className="ash-badge">{item.lifecycleStatus}</span>
          {item.isDeferredOrAccepted && (
            <div className="muted" style={{ fontSize: '0.72rem', marginTop: 3 }}>
              {tj.deferredNotice}
            </div>
          )}
        </td>
        <td>
          {item.progressPercent === null ? (
            <span className="muted">{tj.progressNa}</span>
          ) : (
            <div style={{ minWidth: 110 }}>
              <div style={{ fontSize: '0.8rem', fontWeight: 600 }}>
                {item.completedEligibleTasks}/{item.totalEligibleTasks} · {item.progressPercent}%
              </div>
              <div className="ash-progress-track" aria-hidden="true">
                <div className="ash-progress-fill" style={{ width: `${item.progressPercent}%` }} />
              </div>
            </div>
          )}
        </td>
        <td>
          {item.linkedObjects.length === 0 ? (
            <span className="muted">{tj.unmappedBadge}</span>
          ) : (
            <div className="inline-row" style={{ gap: 6, flexWrap: 'wrap' }}>
              {item.linkedObjects.map((obj) => (
                <a
                  key={obj.objectId}
                  href={
                    obj.primaryDiagramId
                      ? `/diagram?id=${encodeURIComponent(obj.primaryDiagramId)}&release=${encodeURIComponent(obj.primaryReleaseId ?? '')}&user=${encodeURIComponent(user)}`
                      : `/object-detail?id=${encodeURIComponent(obj.objectId)}&user=${encodeURIComponent(user)}`
                  }
                  className="ash-crumb-chip"
                >
                  {obj.title} ({obj.objectKey})
                </a>
              ))}
            </div>
          )}
        </td>
        <td>
          <div>{item.ownerTeam || '—'}</div>
          <div className="muted" style={{ fontSize: '0.76rem' }}>
            {item.targetDateUtc ? new Date(item.targetDateUtc).toLocaleDateString() : '—'}
            {item.isOverdue && (
              <span className="ash-badge ash-sev-critical" style={{ marginLeft: 6 }}>
                {tj.overdueBadge}
              </span>
            )}
          </div>
        </td>
      </tr>
      {expanded && (
        <tr data-testid={`debt-detail-${item.jiraIssueKey}`}>
          <td colSpan={7} className="ash-debt-detail-cell">
            <div className="ash-debt-detail-grid">
              <div>
                <span className="eyebrow">{tj.businessImpact}</span>
                <p style={{ margin: '4px 0 10px' }}>{item.businessImpact || '—'}</p>
                <span className="eyebrow">{tj.validationEvidence}</span>
                <p className="muted" style={{ margin: '4px 0 0' }}>
                  {item.validationEvidence || '—'}
                </p>
              </div>
              <div>
                <span className="eyebrow">{tj.costBreakdown}</span>
                <dl className="ash-kv" style={{ marginTop: 6 }}>
                  <div>
                    <dt>{tj.principalLabel}</dt>
                    <dd>{formatCurrency(item.principalEstimate, item.costCurrency, tj.unknownValue)}</dd>
                  </div>
                  <div>
                    <dt>{tj.interestLabel}</dt>
                    <dd>
                      {item.recurringInterest !== null
                        ? `${formatCurrency(item.recurringInterest, item.costCurrency, tj.unknownValue)} / ${item.costPeriod}`
                        : tj.unknownValue}
                    </dd>
                  </div>
                  <div>
                    <dt>{tj.delayLabel}</dt>
                    <dd>{formatCurrency(item.costOfDelay, item.costCurrency, tj.unknownValue)}</dd>
                  </div>
                </dl>
                {item.costAssumptions && (
                  <p className="muted" style={{ fontSize: '0.78rem', marginTop: 6 }}>
                    {item.costAssumptions}
                  </p>
                )}
              </div>
              <div>
                <span className="eyebrow">{tj.remediationTasks}</span>
                {item.remediationTasks.length === 0 ? (
                  <p className="muted" style={{ marginTop: 6 }}>
                    {tj.noRemediationTasks}
                  </p>
                ) : (
                  <ul className="ash-plain-list" style={{ marginTop: 6 }}>
                    {item.remediationTasks.map((task) => (
                      <li key={task.issueId} className="ash-api-row">
                        <strong>
                          {task.issueKey}: {task.summary}
                        </strong>
                        <small>
                          {task.status}
                          {!task.eligible ? ' · Excluded from progress' : ''}
                        </small>
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            </div>
          </td>
        </tr>
      )}
    </>
  );
}
