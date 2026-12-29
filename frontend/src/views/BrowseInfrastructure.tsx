import { useEffect, useMemo, useState } from 'react';
import { catalogApi, portfolioApi } from '../api/client';
import type { CatalogObjectSummary, DevIdentitySummary, PortfolioOverviewDto } from '../api/types';
import { AppShell } from '../components/AppShell';
import { useLocale } from '../i18n/locales';

function mapObjectBrowseCategory(obj: CatalogObjectSummary): string {
  const typeKey = obj.objectTypeKey.toLowerCase();
  const cat = obj.category.toLowerCase();
  const key = obj.objectKey.toUpperCase();
  if (key.includes('BACKUP') || key.includes('-DR-') || key.includes('FAILOVER')) return 'backup_dr';
  if (key.includes('DC-')) return 'data_centers';
  if (key.includes('VAULT') || key.includes('HSM') || key.includes('GUARDRAIL')) return 'security';
  if (cat === 'auth' || key.includes('AUTH') || key.includes('IDENTITY') || key.includes('SSO'))
    return 'identity';
  if (typeKey === 'database') return 'databases';
  if (typeKey === 'gateway') return 'network';
  if (typeKey === 'queue' || cat === 'events' || typeKey === 'service') return 'integrations';
  if (typeKey === 'application') return 'applications';
  if (typeKey === 'system') return 'servers';
  return 'applications';
}

export default function BrowseInfrastructure() {
  const { messages } = useLocale();
  const s = messages.shell;
  const tc = messages.common;

  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');
  const [objects, setObjects] = useState<CatalogObjectSummary[]>([]);
  const [overview, setOverview] = useState<PortfolioOverviewDto | null>(null);
  const [selectedCategory, setSelectedCategory] = useState('');
  const [search, setSearch] = useState('');
  const [error, setError] = useState('');

  useEffect(() => {
    document.title = `${s.browseTitle} — ${tc.appTitle}`;
  }, [s.browseTitle, tc.appTitle]);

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
    Promise.all([catalogApi.listObjects(user, {}), portfolioApi.getOverview(user)])
      .then(([list, ov]) => {
        if (!active) return;
        setObjects(list);
        setOverview(ov);
      })
      .catch((err: Error) => {
        if (active) setError(err.message);
      });
    return () => {
      active = false;
    };
  }, [user]);

  const categories = useMemo(
    () => [
      { key: 'applications', label: s.catApplications },
      { key: 'network', label: s.catNetwork },
      { key: 'data_centers', label: s.catDataCenters },
      { key: 'virtualization', label: s.catVirtualization },
      { key: 'servers', label: s.catServers },
      { key: 'databases', label: s.catDatabases },
      { key: 'storage', label: s.catStorage },
      { key: 'integrations', label: s.catIntegrations },
      { key: 'security', label: s.catSecurity },
      { key: 'identity', label: s.catIdentity },
      { key: 'cloud', label: s.catCloud },
      { key: 'backup_dr', label: s.catBackupDr },
    ],
    [s],
  );

  const countMap = useMemo(() => {
    const map = new Map<string, number>();
    for (const obj of objects) {
      const cat = mapObjectBrowseCategory(obj);
      map.set(cat, (map.get(cat) ?? 0) + 1);
    }
    if (map.size === 0) {
      for (const c of overview?.browseCategories ?? []) map.set(c.categoryKey, c.count);
    }
    return map;
  }, [objects, overview]);

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase();
    return objects.filter((obj) => {
      if (selectedCategory && mapObjectBrowseCategory(obj) !== selectedCategory) return false;
      if (!q) return true;
      return (
        obj.objectKey.toLowerCase().includes(q) ||
        obj.title.toLowerCase().includes(q) ||
        obj.ownerTeam.toLowerCase().includes(q) ||
        obj.objectTypeKey.toLowerCase().includes(q)
      );
    });
  }, [objects, selectedCategory, search]);

  return (
    <AppShell
      activePath="/browse"
      breadcrumb={s.browseTitle}
      skipToId="browse-main"
      skipLabel={s.browseTitle}
      identities={identities}
      user={user}
      onUserChange={setUser}
    >
      <main id="browse-main" tabIndex={-1}>
        <section className="ash-hero">
          <div>
            <span className="eyebrow">{s.browseEyebrow}</span>
            <h1>{s.browseTitle}</h1>
            <p>{s.browseSubtitle}</p>
          </div>
          <div className="inline-row">
            <input
              type="search"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder={messages.catalog.searchPlaceholder}
              aria-label={messages.catalog.searchPlaceholder}
            />
            {selectedCategory && (
              <button type="button" onClick={() => setSelectedCategory('')}>
                {s.allCategories}
              </button>
            )}
          </div>
        </section>

        {error && (
          <p className="banner banner-error" role="alert">
            {error}
          </p>
        )}

        <section className="ash-browse-grid" aria-label={s.browseTitle} data-testid="browse-categories">
          {categories.map((cat) => (
            <button
              key={cat.key}
              type="button"
              className="ash-browse-tile"
              aria-pressed={selectedCategory === cat.key}
              onClick={() => setSelectedCategory((prev) => (prev === cat.key ? '' : cat.key))}
            >
              <span>{cat.label}</span>
              <span className="ash-badge">{countMap.get(cat.key) ?? 0}</span>
            </button>
          ))}
        </section>

        <div className="ash-table-wrap">
          <table className="ash-table">
            <thead>
              <tr>
                <th>{messages.builder.objectName}</th>
                <th>{messages.builder.objectType}</th>
                <th>{messages.builder.owner}</th>
                <th>{messages.map.workspace}</th>
                <th>{messages.builder.classification}</th>
                <th>{messages.detail.title}</th>
              </tr>
            </thead>
            <tbody>
              {filtered.map((obj) => (
                <tr key={obj.id}>
                  <td>
                    <strong>{obj.title}</strong>
                    <div className="obj-key">{obj.objectKey}</div>
                  </td>
                  <td>{obj.objectTypeKey}</td>
                  <td>{obj.ownerTeam}</td>
                  <td>{obj.workspaceKey}</td>
                  <td>
                    <span className="ash-badge">{obj.classification}</span>
                  </td>
                  <td>
                    <a
                      href={`/object-detail?id=${encodeURIComponent(obj.id)}&user=${encodeURIComponent(user)}`}
                    >
                      {messages.catalog.openDetailedView} →
                    </a>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </main>
    </AppShell>
  );
}
