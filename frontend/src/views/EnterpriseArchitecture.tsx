import { useEffect, useState } from 'react';
import { catalogApi, portfolioApi } from '../api/client';
import type { DevIdentitySummary, PortfolioOverviewDto } from '../api/types';
import { AppShell } from '../components/AppShell';
import { useLocale } from '../i18n/locales';

export default function EnterpriseArchitecture() {
  const { messages } = useLocale();
  const s = messages.shell;
  const tc = messages.common;

  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');
  const [overview, setOverview] = useState<PortfolioOverviewDto | null>(null);
  const [filter, setFilter] = useState('');
  const [error, setError] = useState('');

  useEffect(() => {
    document.title = `${s.navEnterpriseArch} — ${tc.appTitle}`;
  }, [s.navEnterpriseArch, tc.appTitle]);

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
    portfolioApi
      .getOverview(user)
      .then((data) => {
        if (active) setOverview(data);
      })
      .catch((err: Error) => {
        if (active) setError(err.message);
      });
    return () => {
      active = false;
    };
  }, [user]);

  const domains = (overview?.domains ?? []).filter(
    (d) =>
      !filter.trim() ||
      d.title.toLowerCase().includes(filter.trim().toLowerCase()) ||
      d.workspaceKey.toLowerCase().includes(filter.trim().toLowerCase()),
  );

  return (
    <AppShell
      activePath="/architecture"
      breadcrumb={s.navEnterpriseArch}
      skipToId="arch-main"
      skipLabel={s.navEnterpriseArch}
      identities={identities}
      user={user}
      onUserChange={setUser}
    >
      <main id="arch-main" tabIndex={-1}>
        <section className="ash-hero">
          <div>
            <span className="eyebrow">{s.groupArchitecture}</span>
            <h1>{s.navEnterpriseArch}</h1>
            <p>{s.overviewSubtitle}</p>
          </div>
          <div className="inline-row">
            <input
              type="search"
              value={filter}
              onChange={(e) => setFilter(e.target.value)}
              placeholder={messages.catalog.searchPlaceholder}
              aria-label={messages.catalog.searchPlaceholder}
            />
            <a
              href="/enterprise-map"
              className="btn-primary"
              style={{ textDecoration: 'none', padding: '8px 14px', borderRadius: 8 }}
            >
              {s.navEnterpriseMap}
            </a>
            <a
              href="/builder"
              style={{
                textDecoration: 'none',
                padding: '8px 14px',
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

        <div className="ash-domain-grid">
          {domains.map((domain) => (
            <article key={domain.diagramId} className="ash-domain-card">
              <div className="panel-header" style={{ marginBottom: 0 }}>
                <div>
                  <span className="eyebrow">{domain.workspaceName || domain.workspaceKey}</span>
                  <h3>{domain.title}</h3>
                </div>
                <span className="ash-badge">
                  {messages.builder.published} · v{domain.releaseVersion}
                </span>
              </div>

              <div className="ash-mini-topo">
                {domain.previewNodes.map((node, idx) => (
                  <span key={node.objectId} className="inline-row" style={{ gap: 6 }}>
                    <span className="ash-mini-chip">{node.title}</span>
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
                  {domain.nodeCount} {s.nodesLabel} · {domain.edgeCount} {s.edgesLabel} · {domain.zoneCount}{' '}
                  {s.zonesLabel}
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
      </main>
    </AppShell>
  );
}
