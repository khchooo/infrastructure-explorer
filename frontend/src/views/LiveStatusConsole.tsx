import { type FormEvent, useCallback, useEffect, useMemo, useState } from 'react';
import { catalogApi, liveStatusApi } from '../api/client';
import type {
  CatalogObjectSummary,
  DevIdentitySummary,
  LiveStatusAdapterHealthDto,
  LiveStatusSnapshotResponseDto,
  MonitoringCheckMappingDto,
} from '../api/types';
import { AppShell } from '../components/AppShell';
import { getLiveStatusLabel, getLiveStatusToneClass } from '../graph/liveStatusHelper';
import { useLocale } from '../i18n/locales';

type ConsoleTab = 'snapshot' | 'mappings';

export default function LiveStatusConsole() {
  const { messages } = useLocale();
  const tc = messages.common;
  const tl = messages.liveStatus;

  const params = useMemo(() => new URLSearchParams(location.search), []);
  const initialUserParam = params.get('user') ?? '';

  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');
  const [tab, setTab] = useState<ConsoleTab>('snapshot');
  const [scenario, setScenario] = useState<'baseline' | 'all_stale' | 'outage'>('baseline');
  const [statusFilter, setStatusFilter] = useState('');
  const [health, setHealth] = useState<LiveStatusAdapterHealthDto | null>(null);
  const [snapshot, setSnapshot] = useState<LiveStatusSnapshotResponseDto | null>(null);
  const [mappings, setMappings] = useState<MonitoringCheckMappingDto[]>([]);
  const [objects, setObjects] = useState<CatalogObjectSummary[]>([]);
  const [loading, setLoading] = useState(false);
  const [busy, setBusy] = useState(false);
  const [banner, setBanner] = useState('');
  const [error, setError] = useState('');

  // Mapping form state
  const [selectedObjId, setSelectedObjId] = useState('');
  const [externalCheckId, setExternalCheckId] = useState('');
  const [checkDisplayName, setCheckDisplayName] = useState('');
  const [ttlSeconds, setTtlSeconds] = useState(300);

  useEffect(() => {
    document.title = `${tl.title} — ${tc.appTitle}`;
  }, [tl.title, tc.appTitle]);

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
      const [h, snap, maps, objs] = await Promise.all([
        liveStatusApi.getHealth(user),
        liveStatusApi.getSnapshot(user, { scenario }),
        liveStatusApi.listMappings(user),
        catalogApi.listObjects(user, {}),
      ]);
      setHealth(h);
      setSnapshot(snap);
      setMappings(maps);
      setObjects(objs);
      setSelectedObjId((prev) => prev || objs[0]?.id || '');
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setLoading(false);
    }
  }, [user, scenario]);

  useEffect(() => {
    void loadAll();
  }, [loadAll]);

  const handleSaveMapping = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!user || !selectedObjId || !externalCheckId.trim() || !checkDisplayName.trim()) return;
    setBusy(true);
    setError('');
    setBanner('');
    try {
      await liveStatusApi.upsertMapping(user, {
        objectId: selectedObjId,
        externalCheckId: externalCheckId.trim(),
        checkDisplayName: checkDisplayName.trim(),
        freshnessTtlSeconds: Number(ttlSeconds) || 300,
      });
      setExternalCheckId('');
      setCheckDisplayName('');
      setBanner(tl.mappingSavedBanner);
      await loadAll();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleRemoveMapping = async (mappingId: string) => {
    if (!user || busy) return;
    setBusy(true);
    setError('');
    setBanner('');
    try {
      await liveStatusApi.deleteMapping(user, mappingId);
      setBanner(tl.mappingRemovedBanner);
      await loadAll();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const visibleItems = useMemo(() => {
    const items = snapshot?.items ?? [];
    if (!statusFilter) return items;
    return items.filter((item) => item.normalizedStatus === statusFilter);
  }, [snapshot, statusFilter]);

  const isDisabled = health !== null && !health.enabled;
  const isOutage = Boolean(snapshot?.enabled && !snapshot.adapterAvailable);

  return (
    <AppShell
      activePath="/live-status"
      breadcrumb={tl.navLabel}
      skipToId="live-status-main"
      skipLabel={tl.title}
      identities={identities}
      user={user}
      onUserChange={(next) => {
        setBanner('');
        setSelectedObjId('');
        setUser(next);
      }}
    >
      <main id="live-status-main" tabIndex={-1}>
        <section className="ash-hero">
          <div
            style={{
              display: 'flex',
              justifyContent: 'space-between',
              gap: 16,
              flexWrap: 'wrap',
              alignItems: 'flex-start',
              width: '100%',
            }}
          >
            <div>
              <span className="eyebrow">{tl.eyebrow}</span>
              <h1 style={{ margin: '4px 0 6px' }}>{tl.title}</h1>
              <p className="muted" style={{ margin: 0, maxWidth: 760 }}>
                {tl.subtitle}
              </p>
            </div>
            <div className="inline-row" style={{ gap: 8, flexWrap: 'wrap' }}>
              <span className="ash-badge">{tl.readOnlyBadge}</span>
              <span className="ash-badge">{tl.fixtureBadge}</span>
              <span className="ash-badge">{tl.architectureDefaultNote}</span>
            </div>
          </div>
        </section>

        {isDisabled && (
          <p className="banner banner-warn" role="status" data-testid="live-status-disabled-banner">
            {tl.disabledBanner}
          </p>
        )}

        {isOutage && (
          <p className="banner banner-warn" role="status" data-testid="live-status-outage-banner">
            <strong>{tl.statusUnknown}:</strong> {tl.outageBanner}
          </p>
        )}

        {banner && (
          <p className="banner banner-ok" role="status" data-testid="live-status-action-banner">
            {banner}
          </p>
        )}

        {error && (
          <p className="banner banner-error" role="alert">
            {error}
          </p>
        )}

        <div className="ash-tab-bar" role="tablist" aria-label={tl.title} style={{ marginBottom: 14 }}>
          <button
            type="button"
            role="tab"
            aria-selected={tab === 'snapshot'}
            className={tab === 'snapshot' ? 'is-active' : undefined}
            onClick={() => setTab('snapshot')}
            data-testid="tab-live-snapshot"
          >
            {tl.tabSnapshot} ({snapshot?.items.length ?? 0})
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={tab === 'mappings'}
            className={tab === 'mappings' ? 'is-active' : undefined}
            onClick={() => setTab('mappings')}
            data-testid="tab-live-mappings"
          >
            {tl.tabMappings} ({mappings.length})
          </button>
        </div>

        {tab === 'snapshot' && snapshot && (
          <section aria-label={tl.tabSnapshot} style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
            <div className="ash-kpi-grid">
              <article className="ash-kpi-card">
                <span className="ash-kpi-label">{tl.statusOperational}</span>
                <strong className="ash-kpi-value" data-testid="kpi-live-operational">
                  {snapshot.summary.operationalCount}
                </strong>
                <span className="muted" style={{ fontSize: '0.78rem' }}>
                  {snapshot.summary.maintenanceCount} {tl.statusMaintenance}
                </span>
              </article>
              <article className="ash-kpi-card">
                <span className="ash-kpi-label">
                  {tl.statusDegraded} / {tl.statusUnavailable}
                </span>
                <strong className="ash-kpi-value" data-testid="kpi-live-degraded">
                  {snapshot.summary.degradedCount} / {snapshot.summary.unavailableCount}
                </strong>
              </article>
              <article className="ash-kpi-card">
                <span className="ash-kpi-label">{tl.statusUnknown}</span>
                <strong className="ash-kpi-value" data-testid="kpi-live-unknown">
                  {snapshot.summary.unknownCount}
                </strong>
                <span className="muted" style={{ fontSize: '0.78rem' }}>
                  Stale / unreachable TTL
                </span>
              </article>
              <article className="ash-kpi-card">
                <span className="ash-kpi-label">{tl.statusUnmonitored}</span>
                <strong className="ash-kpi-value" data-testid="kpi-live-unmonitored">
                  {snapshot.summary.unmonitoredCount}
                </strong>
                <span className="muted" style={{ fontSize: '0.78rem' }}>
                  {tl.fetchedAtLabel}: {new Date(snapshot.fetchedAtUtc).toLocaleTimeString()}
                </span>
              </article>
            </div>

            <section
              className="panel"
              style={{ display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'end', maxWidth: '100%' }}
            >
              <label style={{ minWidth: 0, flex: '1 1 220px', maxWidth: '100%' }}>
                {tl.scenarioLabel}
                <select
                  value={scenario}
                  onChange={(e) => setScenario(e.target.value as 'baseline' | 'all_stale' | 'outage')}
                  style={{ width: '100%', maxWidth: '100%' }}
                  data-testid="live-scenario-select"
                >
                  <option value="baseline">{tl.scenarioBaseline}</option>
                  <option value="all_stale">{tl.scenarioAllStale}</option>
                  <option value="outage">{tl.scenarioOutage}</option>
                </select>
              </label>
              <label style={{ minWidth: 0, maxWidth: '100%' }}>
                {tl.filterStatusLabel}
                <select
                  value={statusFilter}
                  onChange={(e) => setStatusFilter(e.target.value)}
                  style={{ maxWidth: '100%' }}
                  data-testid="live-status-filter"
                >
                  <option value="">{tl.allStatuses}</option>
                  <option value="Operational">{tl.statusOperational}</option>
                  <option value="Degraded">{tl.statusDegraded}</option>
                  <option value="Unavailable">{tl.statusUnavailable}</option>
                  <option value="Maintenance">{tl.statusMaintenance}</option>
                  <option value="Unknown">{tl.statusUnknown}</option>
                  <option value="Unmonitored">{tl.statusUnmonitored}</option>
                </select>
              </label>
              <button type="button" onClick={() => void loadAll()} disabled={loading}>
                {tl.refreshBtn}
              </button>
            </section>

            <section className="panel" style={{ overflowX: 'auto', maxWidth: '100%', minWidth: 0 }}>
              {loading && !snapshot.items.length ? (
                <p className="muted">{tc.loading}</p>
              ) : (
                <table className="ash-table" data-testid="live-status-table">
                  <thead>
                    <tr>
                      <th>{tl.colObject}</th>
                      <th>{tl.colStatus}</th>
                      <th>{tl.colObserved}</th>
                      <th>{tl.colChecks}</th>
                      <th>{tl.colReason}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {visibleItems.map((item) => (
                      <tr
                        key={item.objectId}
                        data-object-key={item.objectKey}
                        data-live-status={item.normalizedStatus}
                      >
                        <td>
                          <a
                            href={`/object-detail?id=${encodeURIComponent(item.objectId)}&user=${encodeURIComponent(user)}`}
                            className="ash-crumb-chip"
                          >
                            {item.title} ({item.objectKey})
                          </a>
                          <div className="muted" style={{ fontSize: '0.75rem', marginTop: 2 }}>
                            {item.workspaceKey}
                          </div>
                        </td>
                        <td>
                          <span className={`ash-badge ${getLiveStatusToneClass(item.normalizedStatus)}`}>
                            {getLiveStatusLabel(item.normalizedStatus, tl)}
                          </span>
                        </td>
                        <td>
                          <div>
                            {item.observedAtUtc ? new Date(item.observedAtUtc).toLocaleTimeString() : '—'}
                          </div>
                          {item.ageSeconds !== null && item.freshnessTtlSeconds !== null && (
                            <div className="muted" style={{ fontSize: '0.75rem' }}>
                              {item.ageSeconds}s / {item.freshnessTtlSeconds}s TTL
                            </div>
                          )}
                        </td>
                        <td>
                          {item.checks.length === 0 ? (
                            <span className="muted">0</span>
                          ) : (
                            <div className="ash-mono" style={{ fontSize: '0.76rem' }}>
                              {item.checks.map((c) => c.externalCheckId).join(', ')}
                            </div>
                          )}
                        </td>
                        <td className="muted">{item.reason}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </section>
          </section>
        )}

        {tab === 'mappings' && (
          <section aria-label={tl.tabMappings} style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
            {health?.canManageMappings && (
              <section className="panel" data-testid="live-mapping-form-panel">
                <h2 style={{ marginTop: 0, fontSize: '1rem' }}>{tl.addMappingTitle}</h2>
                <form
                  onSubmit={(e) => void handleSaveMapping(e)}
                  style={{ display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'end' }}
                >
                  <label style={{ minWidth: 220, flex: '1 1 220px' }}>
                    {tl.selectObjectLabel}
                    <select
                      value={selectedObjId}
                      onChange={(e) => setSelectedObjId(e.target.value)}
                      data-testid="mapping-object-select"
                    >
                      {objects.map((o) => (
                        <option key={o.id} value={o.id}>
                          {o.title} ({o.objectKey})
                        </option>
                      ))}
                    </select>
                  </label>
                  <label>
                    {tl.externalCheckIdLabel}
                    <input
                      type="text"
                      required
                      value={externalCheckId}
                      onChange={(e) => setExternalCheckId(e.target.value)}
                      placeholder="CHK-SYNTH-NEW"
                      data-testid="mapping-check-id-input"
                    />
                  </label>
                  <label style={{ minWidth: 200, flex: '1 1 200px' }}>
                    {tl.checkDisplayNameLabel}
                    <input
                      type="text"
                      required
                      value={checkDisplayName}
                      onChange={(e) => setCheckDisplayName(e.target.value)}
                      placeholder="Synthetic API Check"
                      data-testid="mapping-check-name-input"
                    />
                  </label>
                  <label style={{ width: 140 }}>
                    {tl.ttlSecondsLabel}
                    <input
                      type="number"
                      min={1}
                      max={86400}
                      value={ttlSeconds}
                      onChange={(e) => setTtlSeconds(Number(e.target.value))}
                      data-testid="mapping-ttl-input"
                    />
                  </label>
                  <button
                    type="submit"
                    className="btn-primary"
                    disabled={busy}
                    data-testid="save-mapping-btn"
                  >
                    {tl.saveMappingBtn}
                  </button>
                </form>
              </section>
            )}

            <section className="panel" style={{ overflowX: 'auto' }}>
              {mappings.length === 0 ? (
                <p className="muted">{tl.noMappings}</p>
              ) : (
                <table className="ash-table" data-testid="live-mappings-table">
                  <thead>
                    <tr>
                      <th>{tl.colObject}</th>
                      <th>{tl.colExternalCheck}</th>
                      <th>{tl.ttlLabel}</th>
                      <th>{tl.colActions}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {mappings.map((m) => (
                      <tr key={m.id} data-check-id={m.externalCheckId}>
                        <td>
                          <strong>{m.objectTitle}</strong>
                          <div className="muted ash-mono" style={{ fontSize: '0.74rem' }}>
                            {m.objectKey}
                          </div>
                        </td>
                        <td>
                          <div className="ash-mono" style={{ fontWeight: 600 }}>
                            {m.externalCheckId}
                          </div>
                          <div className="muted" style={{ fontSize: '0.78rem' }}>
                            {m.checkDisplayName} · {m.sourceName}
                          </div>
                        </td>
                        <td>{m.freshnessTtlSeconds}s</td>
                        <td>
                          {health?.canManageMappings ? (
                            <button
                              type="button"
                              disabled={busy}
                              onClick={() => void handleRemoveMapping(m.id)}
                              data-testid={`remove-mapping-${m.externalCheckId}`}
                            >
                              {tl.removeMappingBtn}
                            </button>
                          ) : (
                            <span className="muted">—</span>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </section>
          </section>
        )}
      </main>
    </AppShell>
  );
}
