import { useCallback, useEffect, useMemo, useState } from 'react';
import { ApiClientError, adminSecurityApi, catalogApi } from '../api/client';
import type {
  AdminReuseGrantDto,
  DevIdentitySummary,
  SanitizedArchitectureExportDto,
  SecurityPostureDto,
  SensitiveRevealStatusDto,
} from '../api/types';
import { AdminAuthUsersPanel } from '../components/AdminAuthUsersPanel';
import { AppShell } from '../components/AppShell';
import { useLocale } from '../i18n/locales';

export default function AdminSettingsView() {
  const { messages } = useLocale();
  const s = messages.shell;
  const tc = messages.common;
  const ta = messages.admin;
  const tAuth = messages.authAdmin;

  const params = useMemo(() => new URLSearchParams(location.search), []);
  const initialUserParam = params.get('user') ?? '';

  const [activeTab, setActiveTab] = useState<'posture' | 'users' | 'ldap'>('posture');
  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');
  const [posture, setPosture] = useState<SecurityPostureDto | null>(null);
  const [revealStatus, setRevealStatus] = useState<SensitiveRevealStatusDto | null>(null);
  const [grants, setGrants] = useState<AdminReuseGrantDto[]>([]);
  const [grantsDenied, setGrantsDenied] = useState(false);
  const [revealReason, setRevealReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [lastExportSummary, setLastExportSummary] = useState<SanitizedArchitectureExportDto | null>(null);

  useEffect(() => {
    document.title = `${s.navSettings} — ${tc.appTitle}`;
  }, [s.navSettings, tc.appTitle]);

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

  const loadAll = useCallback(async () => {
    if (!user) return;
    setError(null);
    setGrantsDenied(false);
    try {
      const [p, r] = await Promise.all([
        adminSecurityApi.getSecurityPosture(user),
        adminSecurityApi.getRevealStatus(user),
      ]);
      setPosture(p);
      setRevealStatus(r);
    } catch (err) {
      setError((err as Error).message);
    }

    try {
      const grantRows = await adminSecurityApi.listReuseGrants(user);
      setGrants(grantRows);
    } catch (err) {
      if (err instanceof ApiClientError && err.status === 403) {
        setGrantsDenied(true);
        setGrants([]);
      }
    }
  }, [user]);

  useEffect(() => {
    setLastExportSummary(null);
    setNotice(null);
    void loadAll();
  }, [loadAll]);

  const handleActivateReveal = async () => {
    if (!user) return;
    setBusy(true);
    setError(null);
    setNotice(null);
    try {
      const next = await adminSecurityApi.requestReveal(user, revealReason.trim() || undefined);
      setRevealStatus(next);
      setRevealReason('');
      await loadAll();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleHideReveal = async () => {
    if (!user) return;
    setBusy(true);
    setError(null);
    setNotice(null);
    try {
      const next = await adminSecurityApi.hideReveal(user);
      setRevealStatus(next);
      await loadAll();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleSanitizedExport = async () => {
    if (!user) return;
    setBusy(true);
    setError(null);
    setNotice(null);
    try {
      const payload = await adminSecurityApi.exportSanitizedArchitecture(user);
      setLastExportSummary(payload);
      setNotice(ta.exportCompletedBanner);
      if (typeof window !== 'undefined' && typeof URL.createObjectURL === 'function') {
        const blob = new Blob([JSON.stringify(payload, null, 2)], { type: 'application/json' });
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = `infrastructure-explorer-sanitized-${payload.correlationId || 'export'}.json`;
        document.body.appendChild(link);
        link.click();
        link.remove();
        URL.revokeObjectURL(url);
      }
      await loadAll();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleRevokeGrant = async (grantId: string) => {
    if (!user) return;
    setBusy(true);
    setError(null);
    setNotice(null);
    try {
      await adminSecurityApi.revokeReuseGrant(user, grantId, 'Revoked via Administration console.');
      setNotice(ta.grantRevokedBanner);
      await loadAll();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <AppShell
      activePath="/admin-settings"
      breadcrumb={`${s.groupAdmin} / ${s.navSettings}`}
      skipToId="admin-settings-main"
      skipLabel={ta.settingsTitle}
      identities={identities}
      user={user}
      onUserChange={(next) => setUser(next)}
    >
      <main
        id="admin-settings-main"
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
              <h1 style={{ margin: '4px 0 6px' }}>{ta.settingsTitle}</h1>
              <p className="muted" style={{ margin: 0, maxWidth: 780 }}>
                {ta.settingsSubtitle}
              </p>
            </div>
            <div className="inline-row" style={{ gap: 8, flexWrap: 'wrap' }}>
              <span className="ash-badge">{ta.disabledDefaultBadge}</span>
              <a href="/admin-audit" className="ash-action-link">
                {s.navAuditLog}
              </a>
            </div>
          </div>
        </section>

        <nav
          className="inline-row"
          aria-label="Administration Sections"
          style={{ gap: 8 }}
          data-testid="admin-tabs"
        >
          <button
            type="button"
            className={activeTab === 'posture' ? 'btn-primary' : 'btn-secondary'}
            aria-pressed={activeTab === 'posture'}
            onClick={() => setActiveTab('posture')}
            data-testid="admin-tab-posture"
          >
            {tAuth.tabPosture}
          </button>
          <button
            type="button"
            className={activeTab === 'users' ? 'btn-primary' : 'btn-secondary'}
            aria-pressed={activeTab === 'users'}
            onClick={() => setActiveTab('users')}
            data-testid="admin-tab-users"
          >
            {tAuth.tabUsersRoles}
          </button>
          <button
            type="button"
            className={activeTab === 'ldap' ? 'btn-primary' : 'btn-secondary'}
            aria-pressed={activeTab === 'ldap'}
            onClick={() => setActiveTab('ldap')}
            data-testid="admin-tab-ldap"
          >
            {tAuth.tabAuthLdap}
          </button>
        </nav>

        {activeTab !== 'posture' ? (
          <AdminAuthUsersPanel user={user} mode={activeTab} />
        ) : (
          <>
            {error && (
              <p className="banner banner-error" role="alert">
                {error}
              </p>
            )}
            {notice && (
              <p className="banner banner-ok" role="status">
                {notice}
              </p>
            )}

            {posture && (
              <section className="panel" style={{ minWidth: 0 }}>
                <h2 style={{ margin: '0 0 12px', fontSize: 16 }}>{ta.postureCardTitle}</h2>
                <div className="ash-kpi-grid">
                  <article className="ash-kpi-card">
                    <span className="ash-kpi-label">{ta.authModeLabel}</span>
                    <strong style={{ fontSize: 15, marginTop: 4 }}>{posture.authMode}</strong>
                    <span className="muted" style={{ fontSize: 12, marginTop: 4 }}>
                      Env: {posture.environment}
                    </span>
                  </article>
                  <article className="ash-kpi-card">
                    <span className="ash-kpi-label">{ta.oidcLabel}</span>
                    <strong style={{ fontSize: 15, marginTop: 4 }}>
                      {posture.oidcConfigured ? ta.activeBadge : ta.inactiveBadge}
                    </strong>
                    <span className="muted" style={{ fontSize: 12, marginTop: 4 }}>
                      HTTPS metadata: {posture.oidcHttpsEnforced ? ta.enabledBadge : ta.inactiveBadge}
                    </span>
                  </article>
                  <article className="ash-kpi-card">
                    <span className="ash-kpi-label">{ta.auditTriggerLabel}</span>
                    <strong style={{ fontSize: 15, marginTop: 4 }}>
                      {posture.auditImmutabilityTriggerActive ? ta.activeBadge : ta.inactiveBadge}
                    </strong>
                    <span className="muted" style={{ fontSize: 12, marginTop: 4 }}>
                      {ta.securityHeadersLabel}: {ta.activeBadge}
                    </span>
                  </article>
                  <article className="ash-kpi-card">
                    <span className="ash-kpi-label">{ta.sensitiveExportPolicyLabel}</span>
                    <strong style={{ fontSize: 15, marginTop: 4 }}>
                      {posture.allowSensitiveExport ? ta.enabledBadge : ta.disabledDefaultBadge}
                    </strong>
                    <span className="muted" style={{ fontSize: 12, marginTop: 4 }}>
                      {ta.revealPolicyLabel}:{' '}
                      {posture.requireStepUpForReveal ? ta.stepUpRequired : ta.stepUpOptional} (
                      {posture.revealSessionTtlMinutes}m)
                    </span>
                  </article>
                </div>
              </section>
            )}

            <div
              style={{
                display: 'grid',
                gridTemplateColumns: 'repeat(auto-fit, minmax(280px, 1fr))',
                gap: 14,
                minWidth: 0,
              }}
            >
              <section className="panel" style={{ minWidth: 0 }}>
                <h2 style={{ margin: '0 0 8px', fontSize: 16 }}>{ta.revealSessionTitle}</h2>
                {revealStatus && (
                  <>
                    <div
                      style={{
                        display: 'flex',
                        flexWrap: 'wrap',
                        gap: 8,
                        alignItems: 'center',
                        marginBottom: 12,
                      }}
                    >
                      <span className="ash-badge" data-testid="reveal-session-badge">
                        {revealStatus.isActive ? ta.revealStatusActive : ta.revealStatusOff}
                      </span>
                      {revealStatus.isActive && (
                        <span className="muted" style={{ fontSize: 12 }}>
                          {ta.revealRemainingLabel}: {Math.ceil(revealStatus.remainingSeconds / 60)}m (
                          {revealStatus.remainingSeconds}s)
                        </span>
                      )}
                    </div>

                    {revealStatus.canRevealSensitive ? (
                      <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
                        {!revealStatus.isActive ? (
                          <>
                            <label style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 13 }}>
                              <span>{ta.revealReasonLabel}</span>
                              <input
                                type="text"
                                value={revealReason}
                                onChange={(e) => setRevealReason(e.target.value)}
                                placeholder={ta.revealReasonPlaceholder}
                                style={{ width: '100%', maxWidth: '100%' }}
                              />
                            </label>
                            <div>
                              <button
                                type="button"
                                className="btn-primary"
                                disabled={busy}
                                onClick={handleActivateReveal}
                              >
                                {ta.revealActivateBtn}
                              </button>
                            </div>
                          </>
                        ) : (
                          <div>
                            <button type="button" disabled={busy} onClick={handleHideReveal}>
                              {ta.revealHideBtn}
                            </button>
                          </div>
                        )}
                      </div>
                    ) : (
                      <p className="muted" style={{ fontSize: 13, margin: 0 }}>
                        {ta.revealNotAuthorized}
                      </p>
                    )}
                  </>
                )}
              </section>

              <section className="panel" style={{ minWidth: 0 }}>
                <h2 style={{ margin: '0 0 8px', fontSize: 16 }}>{ta.sanitizedExportTitle}</h2>
                <p className="muted" style={{ fontSize: 13, marginTop: 0, marginBottom: 12 }}>
                  {ta.sanitizedExportBody}
                </p>
                <button type="button" className="btn-primary" disabled={busy} onClick={handleSanitizedExport}>
                  {ta.exportSanitizedBtn}
                </button>
                {lastExportSummary && (
                  <div
                    style={{
                      marginTop: 12,
                      padding: 10,
                      borderRadius: 8,
                      border: '1px solid var(--ash-border)',
                      fontSize: 12,
                    }}
                    data-testid="export-summary"
                  >
                    <div>
                      Schema <strong>v{lastExportSummary.schemaVersion}</strong> · Objects:{' '}
                      <strong>{lastExportSummary.objects.length}</strong> · Relationships:{' '}
                      <strong>{lastExportSummary.relationships.length}</strong> · Published diagrams:{' '}
                      <strong>{lastExportSummary.publishedDiagrams.length}</strong>
                    </div>
                    <div className="muted" style={{ marginTop: 4 }}>
                      Sanitized: {String(lastExportSummary.sanitized)} · Sensitive omitted:{' '}
                      {String(lastExportSummary.sensitiveFieldsOmitted)} · Correlation:{' '}
                      <code>{lastExportSummary.correlationId}</code>
                    </div>
                  </div>
                )}
              </section>
            </div>

            <section className="panel" style={{ minWidth: 0 }}>
              <h2 style={{ margin: '0 0 10px', fontSize: 16 }}>{ta.reuseGrantsTitle}</h2>
              {grantsDenied ? (
                <p className="muted" style={{ fontSize: 13, margin: 0 }}>
                  {ta.auditDeniedBody}
                </p>
              ) : grants.length === 0 ? (
                <p className="muted" style={{ fontSize: 13, margin: 0 }}>
                  {ta.reuseGrantsEmpty}
                </p>
              ) : (
                <div style={{ overflowX: 'auto', maxWidth: '100%' }}>
                  <table className="ash-table" style={{ width: '100%', borderCollapse: 'collapse' }}>
                    <thead>
                      <tr>
                        <th>{ta.colGrantObject}</th>
                        <th>{ta.colGrantTarget}</th>
                        <th>{ta.colGrantBy}</th>
                        <th>{ta.colGrantState}</th>
                        <th>{messages.liveStatus.colActions}</th>
                      </tr>
                    </thead>
                    <tbody>
                      {grants.map((g) => (
                        <tr key={g.id}>
                          <td>
                            <strong>{g.objectKey}</strong>
                            <div className="muted" style={{ fontSize: 12 }}>
                              {g.objectTitle} ({g.sourceWorkspaceKey})
                            </div>
                          </td>
                          <td>
                            <strong>{g.targetWorkspaceKey}</strong>
                            <div className="muted" style={{ fontSize: 12 }}>
                              {g.targetWorkspaceName}
                            </div>
                          </td>
                          <td>
                            <div>{g.grantedBy}</div>
                            <div className="muted" style={{ fontSize: 12 }}>
                              {g.reason}
                            </div>
                          </td>
                          <td>
                            <span className="ash-badge">{g.isActive ? ta.activeBadge : ta.revokedBadge}</span>
                          </td>
                          <td>
                            {g.canRevoke ? (
                              <button type="button" disabled={busy} onClick={() => handleRevokeGrant(g.id)}>
                                {ta.revokeGrantBtn}
                              </button>
                            ) : (
                              <span className="muted" style={{ fontSize: 12 }}>
                                —
                              </span>
                            )}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </section>

            {posture && (
              <section className="panel" style={{ minWidth: 0 }}>
                <h2 style={{ margin: '0 0 8px', fontSize: 16 }}>{ta.pendingDecisionsTitle}</h2>
                <ul style={{ margin: 0, paddingLeft: 20, fontSize: 13, lineHeight: 1.7 }}>
                  {posture.openPilotDecisions.map((item) => (
                    <li key={item}>{item}</li>
                  ))}
                </ul>
              </section>
            )}
          </>
        )}
      </main>
    </AppShell>
  );
}
