import { type ReactNode, useEffect, useState } from 'react';
import { clearAccessToken } from '../api/authSession';
import { setupApi } from '../api/client';
import type { DevIdentitySummary } from '../api/types';
import { LocaleSwitcher, useLocale } from '../i18n/locales';
import { useTheme } from '../theme';
import { GlobalSearchModal } from './GlobalSearchModal';

export function AppShell({
  activePath,
  breadcrumb,
  skipToId,
  skipLabel,
  identities,
  user,
  onUserChange,
  extraTopControls,
  children,
}: {
  activePath: string;
  breadcrumb: string;
  skipToId: string;
  skipLabel: string;
  identities: DevIdentitySummary[];
  user: string;
  onUserChange: (nextUser: string) => void;
  extraTopControls?: ReactNode;
  children: ReactNode;
}) {
  const { locale, setLocale, messages } = useLocale();
  const { theme, toggleTheme } = useTheme();
  const s = messages.shell;
  const tc = messages.common;

  const [sidebarOpen, setSidebarOpen] = useState(() =>
    typeof window !== 'undefined' ? window.innerWidth > 820 : true,
  );
  const [presentMode, setPresentMode] = useState(false);
  const [searchOpen, setSearchOpen] = useState(false);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
        const tag = (event.target as HTMLElement | null)?.tagName;
        if (tag !== 'INPUT' && tag !== 'TEXTAREA' && tag !== 'SELECT') {
          event.preventDefault();
          setSearchOpen(true);
        }
      }
      if (event.key === 'Escape' && presentMode) {
        setPresentMode(false);
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [presentMode]);

  const navLink = (href: string, label: string, badge?: string) => (
    <a
      href={href}
      className="ash-nav-link"
      aria-current={activePath === href ? 'page' : undefined}
      onClick={() => {
        if (window.innerWidth <= 820) setSidebarOpen(false);
      }}
    >
      <span>{label}</span>
      {badge && <span className="ash-nav-pill">{badge}</span>}
    </a>
  );

  return (
    <div
      className={`ash-shell${sidebarOpen ? '' : ' sidebar-closed'}${presentMode ? ' present-mode' : ''}`}
      data-theme={theme}
    >
      <a className="skip-link" href={`#${skipToId}`}>
        {skipLabel}
      </a>

      <aside className="ash-side" aria-label={s.workspaceNav}>
        <div>
          <a href="/" className="ash-brand">
            <span className="ash-brandmark" aria-hidden="true">
              <svg
                width="22"
                height="22"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth="2"
              >
                <title>Infrastructure Explorer</title>
                <rect x="9" y="3" width="6" height="4" rx="1" />
                <rect x="3" y="17" width="6" height="4" rx="1" />
                <rect x="15" y="17" width="6" height="4" rx="1" />
                <path d="M12 7v5M6 17v-3a2 2 0 0 1 2-2h8a2 2 0 0 1 2 2v3" />
              </svg>
            </span>
            <span>
              <div className="ash-brand-title">{tc.appTitle}</div>
              <div className="ash-brand-sub">{s.brandSubtitle}</div>
            </span>
          </a>

          <nav className="ash-nav" aria-label={s.workspaceNav}>
            {navLink('/', s.navOverview)}

            <details open>
              <summary>{s.groupArchitecture}</summary>
              <div className="ash-nav-group-items">
                {navLink('/architecture', s.navEnterpriseArch)}
                {navLink('/enterprise-map', s.navEnterpriseMap)}
                {navLink('/dependency-explorer', s.navDependencyExplorer)}
                {navLink('/browse', s.navBrowseInfra)}
                {navLink('/object-detail', s.navScopedDetail)}
              </div>
            </details>

            <details open>
              <summary>{s.groupDesign}</summary>
              <div className="ash-nav-group-items">
                {navLink('/builder', s.navBuilder)}
                {navLink('/catalog', s.navObjectLibrary)}
                {navLink('/design-tools', s.navDesignTools)}
              </div>
            </details>

            <details open>
              <summary>{s.groupGovernance}</summary>
              <div className="ash-nav-group-items">
                {navLink('/tech-debt', s.navTechDebt)}
                {navLink('/live-status', messages.liveStatus.navLabel)}
                {navLink('/simulator', s.navSimulator)}
                {navLink('/roadmap?module=bia', s.navBia, 'OQ-19')}
                {navLink('/roadmap?module=as-is-to-be', s.navAsIsToBe, 'OQ-18')}
              </div>
            </details>

            <details>
              <summary>{s.groupKnowledge}</summary>
              <div className="ash-nav-group-items">
                <button
                  type="button"
                  className="ash-nav-link"
                  style={{ border: 0, background: 'transparent', width: '100%', textAlign: 'left' }}
                  onClick={() => setSearchOpen(true)}
                >
                  <span>{s.navGlobalSearch}</span>
                  <span className="ash-kbd">Ctrl K</span>
                </button>
                {navLink('/roadmap?module=docs', s.navDocumentation, 'OQ-15')}
              </div>
            </details>

            <details open>
              <summary>{s.groupAdmin}</summary>
              <div className="ash-nav-group-items">
                {navLink('/admin-settings', s.navSettings)}
                {navLink('/admin-audit', s.navAuditLog)}
                {navLink('/presentations', s.navPresentation)}
              </div>
            </details>
          </nav>
        </div>

        <div className="ash-side-foot">
          <strong>{s.sidebarFootTitle}</strong>
          <div>{s.sidebarFootSub}</div>
        </div>
      </aside>

      <div className="ash-main-col">
        <header className="ash-top">
          <div className="ash-top-left">
            <button
              type="button"
              aria-label={s.toggleSidebar}
              aria-expanded={sidebarOpen}
              data-testid="sidebar-toggle"
              onClick={() => setSidebarOpen((prev) => !prev)}
            >
              ☰
            </button>
            <span className="ash-crumb">{breadcrumb}</span>
          </div>

          <div className="ash-top-right">
            {identities.some((id) => id.authScheme === 'OIDC') ? (
              <span className="ash-badge ash-badge-ok ash-hide-mobile" data-testid="oidc-session-badge">
                OIDC
              </span>
            ) : identities.some((id) => id.authScheme === 'LocalAuth') ? (
              <span className="ash-badge ash-badge-ok ash-hide-mobile" data-testid="local-session-badge">
                {messages.login.localAuthBadge}
              </span>
            ) : (
              <span className="ash-badge ash-badge-warn ash-hide-mobile">{s.syntheticData}</span>
            )}
            <button type="button" data-testid="global-search-trigger" onClick={() => setSearchOpen(true)}>
              {s.searchButton} <span className="ash-kbd">Ctrl K</span>
            </button>
            <LocaleSwitcher locale={locale} onChange={setLocale} label={tc.languageLabel} />
            <button
              type="button"
              data-testid="theme-toggle"
              aria-label={theme === 'light' ? s.switchToDark : s.switchToLight}
              title={theme === 'light' ? s.switchToDark : s.switchToLight}
              onClick={toggleTheme}
            >
              {theme === 'light' ? '☾' : '☀'}
            </button>
            {extraTopControls}
            {identities.length > 0 &&
              (identities.length === 1 &&
              (identities[0].authScheme === 'OIDC' || identities[0].authScheme === 'LocalAuth') ? (
                <span className="inline-row" style={{ gap: 6 }} data-testid="oidc-principal-info">
                  <strong>{identities[0].displayName}</strong>
                  <button
                    type="button"
                    data-testid="oidc-signout-btn"
                    onClick={async () => {
                      if (identities[0].authScheme === 'LocalAuth') {
                        await setupApi.logout().catch(() => {});
                      }
                      clearAccessToken();
                      window.location.assign('/login');
                    }}
                  >
                    {messages.login.signOutBtn}
                  </button>
                </span>
              ) : (
                <label className="inline-row" style={{ gap: 6 }}>
                  <span className="muted ash-hide-mobile">{tc.identity}</span>
                  <select
                    aria-label={tc.identity}
                    data-testid="dev-identity-select"
                    value={user}
                    onChange={(e) => onUserChange(e.target.value)}
                  >
                    {identities.map((id) => (
                      <option key={id.userId} value={id.userId}>
                        {id.displayName}
                      </option>
                    ))}
                  </select>
                </label>
              ))}
            <button
              type="button"
              data-testid="present-toggle"
              aria-pressed={presentMode}
              onClick={() => setPresentMode((prev) => !prev)}
            >
              {presentMode ? s.exitPresent : s.present}
            </button>
          </div>
        </header>

        <div className="ash-content">{children}</div>
      </div>

      <GlobalSearchModal open={searchOpen} user={user} onClose={() => setSearchOpen(false)} />
    </div>
  );
}
