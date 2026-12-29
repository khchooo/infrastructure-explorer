import { useEffect, useState } from 'react';
import { catalogApi } from '../api/client';
import type { DevIdentitySummary } from '../api/types';
import { AppShell } from '../components/AppShell';
import { useLocale } from '../i18n/locales';

const MODULES: Record<string, { milestone: string; title: string; summary: string }> = {
  'tech-debt': {
    milestone: 'M6',
    title: 'Technical Debt & Jira Assets',
    summary:
      'Read-only Jira Assets inventory mapping, Jira technical debt table (DEMO-101..108), criticality filters, remediation totals, and diagram Technical Debt layer toggle.',
  },
  bia: {
    milestone: 'M6',
    title: 'Business Impact Analysis',
    summary:
      '5-stage impact chain (Business process → Business application → Application service → Technical infrastructure → Physical infrastructure) backed by PostgreSQL.',
  },
  'as-is-to-be': {
    milestone: 'M6',
    title: 'AS-IS / TO-BE Architecture',
    summary:
      'Isolated TO-BE proposal snapshots with visual Added/Modified/Removed diff badges that never overwrite current published AS-IS facts.',
  },
  docs: {
    milestone: 'M6',
    title: 'Knowledge & Documentation',
    summary:
      'HLD, LLD, installation, configuration, maintenance, backup, and DR documentation linked to canonical objects and indexed in Ctrl+K Global Search.',
  },
  settings: {
    milestone: 'M8',
    title: 'System Settings & Administration',
    summary:
      'Corporate OIDC/SSO integration, Users & Roles, Permission Management, Integration Settings, and authorized redacted JSON export/import.',
  },
  audit: {
    milestone: 'M8',
    title: 'Audit Log & Version History',
    summary:
      'Dedicated searchable viewer over immutable PostgreSQL audit_events and historical release manifests.',
  },
  simulator: {
    milestone: 'M9',
    title: 'Isolated Disaster Simulator',
    summary:
      'Deterministic server-side failure simulation over explicit DependencyRule quorums (AND/OR/k-of-n) without inferring propagation from arrow direction.',
  },
  presentations: {
    milestone: 'M9',
    title: 'Presentation Builder',
    summary:
      'Reorderable multi-step management tour builder pinned to immutable published releases with default-OFF sensitive redaction.',
  },
};

export default function RoadmapPlaceholder() {
  const { messages } = useLocale();
  const s = messages.shell;
  const tc = messages.common;
  const params = new URLSearchParams(location.search);
  const key = params.get('module') ?? 'tech-debt';
  const info = MODULES[key] ?? MODULES['tech-debt'];

  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');

  useEffect(() => {
    document.title = `${info.title} — ${tc.appTitle}`;
  }, [info.title, tc.appTitle]);

  useEffect(() => {
    catalogApi
      .listDevIdentities()
      .then((list) => {
        setIdentities(list);
        setUser(list[0]?.userId ?? '');
      })
      .catch(() => {});
  }, []);

  return (
    <AppShell
      activePath={`/roadmap?module=${key}`}
      breadcrumb={info.title}
      skipToId="roadmap-main"
      skipLabel={info.title}
      identities={identities}
      user={user}
      onUserChange={setUser}
    >
      <main id="roadmap-main" tabIndex={-1}>
        <section className="panel" style={{ maxWidth: 760 }}>
          <span className="eyebrow">
            {info.milestone} · {s.plannedBadge}
          </span>
          <h1 style={{ marginBottom: 10 }}>{info.title}</h1>
          <p>{info.summary}</p>
          <p className="muted">{s.milestoneUpcomingCopy}</p>
          <div className="inline-row" style={{ marginTop: 16 }}>
            <a
              href="/"
              className="btn-primary"
              style={{ textDecoration: 'none', padding: '8px 14px', borderRadius: 8 }}
            >
              ← {s.navOverview}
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
            <a
              href="/enterprise-map"
              style={{
                textDecoration: 'none',
                padding: '8px 14px',
                borderRadius: 8,
                border: '1px solid var(--line)',
                background: 'var(--surface)',
              }}
            >
              {s.navEnterpriseMap}
            </a>
          </div>
        </section>
      </main>
    </AppShell>
  );
}
