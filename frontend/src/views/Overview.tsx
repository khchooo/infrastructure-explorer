import { useEffect, useState } from 'react';
import { catalogApi, portfolioApi } from '../api/client';
import type { DevIdentitySummary, PortfolioOverviewDto } from '../api/types';
import { AppShell } from '../components/AppShell';
import { useLocale } from '../i18n/locales';

const CATEGORY_BORDER: Record<string, string> = {
  access: 'var(--nc-access)',
  auth: 'var(--nc-auth)',
  api: 'var(--nc-api)',
  events: 'var(--nc-events)',
  data: 'var(--nc-data)',
};

export default function Overview() {
  const { messages } = useLocale();
  const s = messages.shell;
  const tc = messages.common;

  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');
  const [overview, setOverview] = useState<PortfolioOverviewDto | null>(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    document.title = `${s.overviewTitle} — ${tc.appTitle}`;
  }, [s.overviewTitle, tc.appTitle]);

  useEffect(() => {
    catalogApi
      .listDevIdentities()
      .then((list) => {
        setIdentities(list);
        setUser(list[0]?.userId ?? '');
      })
      .catch((err: Error) => setError(err.message));
  }, []);

  useEffect(() => {
    if (!user) return;
    let active = true;
    setLoading(true);
    setError('');
    portfolioApi
      .getOverview(user)
      .then((data) => {
        if (active) setOverview(data);
      })
      .catch((err: Error) => {
        if (active) setError(err.message);
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [user]);

  return (
    <AppShell
      activePath="/"
      breadcrumb={s.overviewTitle}
      skipToId="overview-main"
      skipLabel={s.navOverview}
      identities={identities}
      user={user}
      onUserChange={setUser}
    >
      <main id="overview-main" tabIndex={-1}>
        <section className="ash-hero">
          <div>
            <span className="eyebrow">{s.overviewEyebrow}</span>
            <h1>{s.overviewTitle}</h1>
            <p>{s.overviewSubtitle}</p>
          </div>
          <div className="inline-row">
            <a
              href="/architecture"
              className="btn-primary"
              style={{ textDecoration: 'none', padding: '9px 14px', borderRadius: 8 }}
            >
              {s.openArchitecture}
            </a>
            <a
              href="/enterprise-map"
              style={{
                textDecoration: 'none',
                padding: '9px 14px',
                borderRadius: 8,
                border: '1px solid var(--line)',
                background: 'var(--surface)',
              }}
            >
              {s.navEnterpriseMap}
            </a>
            <a
              href="/builder"
              style={{
                textDecoration: 'none',
                padding: '9px 14px',
                borderRadius: 8,
                border: '1px solid var(--line)',
                background: 'var(--surface)',
              }}
            >
              {s.navBuilder}
            </a>
          </div>
        </section>

        {error && (
          <p className="banner banner-error" role="alert">
            {error}
          </p>
        )}

        <section className="ash-kpi-grid" aria-label="Portfolio summary">
          <div className="ash-stat">
            <div className="ash-stat-label">{s.kpiPublishedDiagrams}</div>
            <div className="ash-stat-value" data-testid="kpi-published-diagrams">
              {overview?.publishedDiagramCount ?? '—'}
            </div>
            <div className="ash-stat-sub">{s.modeArchitecture}</div>
          </div>
          <div className="ash-stat">
            <div className="ash-stat-label">{s.kpiCanonicalObjects}</div>
            <div className="ash-stat-value" data-testid="kpi-canonical-objects">
              {overview?.canonicalObjectCount ?? '—'}
            </div>
            <div className="ash-stat-sub">{s.syntheticData}</div>
          </div>
          <div className="ash-stat">
            <div className="ash-stat-label">{s.kpiApiContracts}</div>
            <div className="ash-stat-value" data-testid="kpi-api-contracts">
              {overview?.apiContractCount ?? '—'}
            </div>
            <div className="ash-stat-sub">{messages.detail.tabApis}</div>
          </div>
          <div className="ash-stat">
            <div className="ash-stat-label">{s.kpiOwnershipTeams}</div>
            <div className="ash-stat-value" data-testid="kpi-ownership-teams">
              {overview?.ownershipTeamCount ?? '—'}
            </div>
            <div className="ash-stat-sub">{s.groupArchitecture}</div>
          </div>
        </section>

        <section aria-label={s.domainsHeading}>
          <div className="panel-header" style={{ marginBottom: 12 }}>
            <h2>
              {s.domainsHeading} ({overview?.domains.length ?? 0})
            </h2>
            <a href="/browse">{s.navBrowseInfra} →</a>
          </div>

          {loading ? (
            <p className="muted">{tc.loading}</p>
          ) : (
            <div className="ash-domain-grid" data-testid="portfolio-domain-grid">
              {(overview?.domains ?? []).map((domain) => (
                <article
                  key={domain.diagramId}
                  className="ash-domain-card"
                  data-testid={`domain-card-${domain.diagramId}`}
                >
                  <div className="panel-header" style={{ marginBottom: 0 }}>
                    <div>
                      <span className="eyebrow">{domain.workspaceKey}</span>
                      <h3>{domain.title}</h3>
                    </div>
                    <span className="ash-badge">
                      {messages.map.release} {domain.releaseVersion}
                    </span>
                  </div>

                  <div className="ash-mini-topo">
                    {domain.previewNodes.map((node, idx) => (
                      <span key={node.objectId} className="inline-row" style={{ gap: 6 }}>
                        <span
                          className="ash-mini-chip"
                          style={{ borderLeftColor: CATEGORY_BORDER[node.category] ?? 'var(--primary)' }}
                        >
                          {node.title}
                        </span>
                        {idx < domain.previewNodes.length - 1 && (
                          <span className="ash-mini-arrow" aria-hidden="true">
                            →
                          </span>
                        )}
                      </span>
                    ))}
                  </div>

                  <div className="inline-row" style={{ justifyContent: 'space-between' }}>
                    <small className="muted">
                      {domain.nodeCount} {s.nodesLabel} · {domain.edgeCount} {s.edgesLabel} ·{' '}
                      {domain.zoneCount} {s.zonesLabel}
                      {domain.rto ? ` · ${s.rtoLabel} ${domain.rto}` : ''}
                    </small>
                    <div className="inline-row">
                      <a
                        href={`/diagram?id=${encodeURIComponent(domain.diagramId)}&release=${encodeURIComponent(domain.releaseId)}&user=${encodeURIComponent(user)}`}
                        className="btn-primary"
                        style={{
                          textDecoration: 'none',
                          padding: '6px 10px',
                          borderRadius: 7,
                          fontSize: '0.82rem',
                        }}
                      >
                        {s.openTopology}
                      </a>
                      {domain.canEdit && (
                        <a
                          href={`/builder?diagram=${encodeURIComponent(domain.diagramId)}&mode=draft&user=${encodeURIComponent(user)}`}
                          style={{
                            textDecoration: 'none',
                            padding: '6px 10px',
                            borderRadius: 7,
                            fontSize: '0.82rem',
                            border: '1px solid var(--line)',
                            background: 'var(--surface)',
                          }}
                        >
                          {s.editDiagram}
                        </a>
                      )}
                    </div>
                  </div>
                </article>
              ))}
            </div>
          )}
        </section>

        <div className="ash-domain-grid" style={{ marginTop: 20 }}>
          <section className="panel">
            <h2>{s.assuranceHeading}</h2>
            <p className="muted" style={{ marginTop: 8 }}>
              {s.assuranceCopy}
            </p>
            <div className="inline-row" style={{ marginTop: 12 }}>
              <a
                href="/object-detail?id=22222222-2222-2222-2222-222222222204"
                className="ash-badge"
                style={{ textDecoration: 'none' }}
              >
                {messages.detail.openAiReference} →
              </a>
              <a href="/design-tools" className="ash-badge" style={{ textDecoration: 'none' }}>
                {s.navDesignTools} →
              </a>
            </div>
          </section>

          <section className="panel">
            <h2>{s.recentChangesHeading}</h2>
            {!overview || overview.recentChanges.length === 0 ? (
              <p className="muted" style={{ marginTop: 8 }}>
                {s.noRecentChanges}
              </p>
            ) : (
              <ul className="odetail-list" style={{ marginTop: 10 }}>
                {overview.recentChanges.slice(0, 5).map((ev) => (
                  <li key={ev.id} className="rel-item">
                    <span>
                      <strong>{ev.action}</strong> · {ev.targetType} ({ev.actorId})
                    </span>
                    <small className="muted">{new Date(ev.occurredAtUtc).toISOString().slice(0, 10)}</small>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>
      </main>
    </AppShell>
  );
}
