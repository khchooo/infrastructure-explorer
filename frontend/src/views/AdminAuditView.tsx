import { useCallback, useEffect, useMemo, useState } from 'react';
import { ApiClientError, adminSecurityApi, catalogApi } from '../api/client';
import type { AuditLogPageDto, DevIdentitySummary } from '../api/types';
import { AppShell } from '../components/AppShell';
import { useLocale } from '../i18n/locales';

export default function AdminAuditView() {
  const { messages } = useLocale();
  const s = messages.shell;
  const tc = messages.common;
  const ta = messages.admin;

  const params = useMemo(() => new URLSearchParams(location.search), []);
  const initialUserParam = params.get('user') ?? '';

  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');
  const [page, setPage] = useState<AuditLogPageDto | null>(null);
  const [denied, setDenied] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  const [actionFilter, setActionFilter] = useState('');
  const [outcomeFilter, setOutcomeFilter] = useState('');
  const [actorFilter, setActorFilter] = useState('');
  const [searchFilter, setSearchFilter] = useState('');

  useEffect(() => {
    document.title = `${s.navAuditLog} — ${tc.appTitle}`;
  }, [s.navAuditLog, tc.appTitle]);

  useEffect(() => {
    catalogApi
      .listDevIdentities()
      .then((list) => {
        setIdentities(list);
        const match = initialUserParam ? list.find((i) => i.userId === initialUserParam) : null;
        setUser(match?.userId ?? list[0]?.userId ?? '');
      })
      .catch(() => setIdentities([]));
  }, [initialUserParam]);

  const loadAudit = useCallback(async () => {
    if (!user) return;
    setLoading(true);
    setError(null);
    setDenied(false);
    try {
      const res = await adminSecurityApi.queryAudit(user, {
        action: actionFilter || undefined,
        outcome: outcomeFilter || undefined,
        actorId: actorFilter || undefined,
        search: searchFilter || undefined,
        limit: 100,
      });
      setPage(res);
    } catch (err) {
      if (err instanceof ApiClientError && err.status === 403) {
        setDenied(true);
        setPage(null);
      } else {
        setError((err as Error).message);
      }
    } finally {
      setLoading(false);
    }
  }, [user, actionFilter, outcomeFilter, actorFilter, searchFilter]);

  useEffect(() => {
    void loadAudit();
  }, [loadAudit]);

  return (
    <AppShell
      activePath="/admin-audit"
      breadcrumb={`${s.groupAdmin} / ${s.navAuditLog}`}
      skipToId="admin-audit-main"
      skipLabel={ta.auditTitle}
      identities={identities}
      user={user}
      onUserChange={(next) => setUser(next)}
    >
      <main
        id="admin-audit-main"
        tabIndex={-1}
        style={{ display: 'flex', flexDirection: 'column', gap: 14, minWidth: 0 }}
      >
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
            <div style={{ minWidth: 0 }}>
              <span className="eyebrow">{s.groupAdmin}</span>
              <h1 style={{ margin: '4px 0 6px' }}>{ta.auditTitle}</h1>
              <p className="muted" style={{ margin: 0, maxWidth: 780 }}>
                {ta.auditSubtitle}
              </p>
            </div>
            <div className="inline-row" style={{ gap: 8, flexWrap: 'wrap' }}>
              <button type="button" onClick={() => void loadAudit()} disabled={loading}>
                {ta.refreshBtn}
              </button>
              <a href="/admin-settings" className="ash-action-link">
                {s.navSettings}
              </a>
            </div>
          </div>
        </section>

        {error && (
          <p className="banner banner-error" role="alert">
            {error}
          </p>
        )}

        {denied ? (
          <section className="panel" role="status" data-testid="audit-access-denied">
            <h2 style={{ margin: '0 0 6px', fontSize: 16 }}>{ta.auditDeniedTitle}</h2>
            <p className="muted" style={{ margin: 0, fontSize: 14 }}>
              {ta.auditDeniedBody}
            </p>
          </section>
        ) : (
          <>
            <section
              className="panel"
              style={{
                display: 'grid',
                gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))',
                gap: 10,
                minWidth: 0,
              }}
            >
              <label style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}>
                <span>{ta.filterActionLabel}</span>
                <select
                  value={actionFilter}
                  onChange={(e) => setActionFilter(e.target.value)}
                  style={{ width: '100%', maxWidth: '100%' }}
                >
                  <option value="">{ta.allActions}</option>
                  {(page?.availableActions ?? []).map((act) => (
                    <option key={act} value={act}>
                      {act}
                    </option>
                  ))}
                </select>
              </label>

              <label style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}>
                <span>{ta.filterOutcomeLabel}</span>
                <select
                  value={outcomeFilter}
                  onChange={(e) => setOutcomeFilter(e.target.value)}
                  style={{ width: '100%', maxWidth: '100%' }}
                >
                  <option value="">{ta.allOutcomes}</option>
                  <option value="Allowed">Allowed</option>
                  <option value="Denied">Denied</option>
                  <option value="Failed">Failed</option>
                </select>
              </label>

              <label style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}>
                <span>{ta.filterActorLabel}</span>
                <input
                  type="text"
                  value={actorFilter}
                  onChange={(e) => setActorFilter(e.target.value)}
                  placeholder="admin-sec"
                  style={{ width: '100%', maxWidth: '100%' }}
                />
              </label>

              <label style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}>
                <span>{ta.filterSearchLabel}</span>
                <input
                  type="search"
                  value={searchFilter}
                  onChange={(e) => setSearchFilter(e.target.value)}
                  placeholder="Correlation ID / details"
                  style={{ width: '100%', maxWidth: '100%' }}
                />
              </label>
            </section>

            <section className="panel" style={{ minWidth: 0 }}>
              <div className="muted" style={{ marginBottom: 10, fontSize: 13 }}>
                {ta.totalAuditPrefix}: <strong>{page?.totalMatching ?? 0}</strong>
              </div>
              {!page || page.items.length === 0 ? (
                <p className="muted" style={{ margin: 0, fontSize: 14 }}>
                  {ta.noAuditRows}
                </p>
              ) : (
                <div style={{ overflowX: 'auto', maxWidth: '100%' }}>
                  <table className="ash-table" style={{ width: '100%', borderCollapse: 'collapse' }}>
                    <thead>
                      <tr>
                        <th>{ta.colTime}</th>
                        <th>{ta.colActor}</th>
                        <th>{ta.colAction}</th>
                        <th>{ta.colTarget}</th>
                        <th>{ta.colOutcome}</th>
                        <th>{ta.colDetails}</th>
                      </tr>
                    </thead>
                    <tbody>
                      {page.items.map((row) => (
                        <tr key={row.id}>
                          <td style={{ whiteSpace: 'nowrap', fontSize: 12 }}>
                            {new Date(row.occurredAtUtc).toISOString().replace('T', ' ').slice(0, 19)}Z
                          </td>
                          <td>
                            <strong>{row.actorId}</strong>
                            <div className="muted" style={{ fontSize: 11 }}>
                              {row.authScheme}
                            </div>
                          </td>
                          <td>
                            <code style={{ fontSize: 12 }}>{row.action}</code>
                          </td>
                          <td style={{ fontSize: 12 }}>
                            <div>{row.targetType}</div>
                            {row.workspaceKey && <div className="muted">{row.workspaceKey}</div>}
                          </td>
                          <td>
                            <span className="ash-badge">{row.outcome}</span>
                          </td>
                          <td style={{ fontSize: 12, overflowWrap: 'anywhere', wordBreak: 'break-word' }}>
                            <div>{row.detailsRedacted}</div>
                            {row.correlationId && (
                              <div className="muted" style={{ marginTop: 2 }}>
                                cid: <code>{row.correlationId}</code>
                              </div>
                            )}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </section>
          </>
        )}
      </main>
    </AppShell>
  );
}
