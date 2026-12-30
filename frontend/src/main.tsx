import { lazy, StrictMode, Suspense, useEffect, useState } from 'react';
import { createRoot } from 'react-dom/client';
import { type AuthConfigDto, getAccessToken } from './api/authSession';
import { catalogApi } from './api/client';
import { getInitialLocale, TRANSLATIONS } from './i18n/locales';
import { applyTheme, getInitialTheme } from './theme';
import './styles.css';

const Overview = lazy(() => import('./views/Overview'));
const EnterpriseArchitecture = lazy(() => import('./views/EnterpriseArchitecture'));
const PublishedArchitectureView = lazy(() => import('./views/PublishedArchitectureView'));
const DependencyExplorer = lazy(() => import('./views/DependencyExplorer'));
const BrowseInfrastructure = lazy(() => import('./views/BrowseInfrastructure'));
const DesignTools = lazy(() => import('./views/DesignTools'));
const TechnicalDebtGovernance = lazy(() => import('./views/TechnicalDebtGovernance'));
const LiveStatusConsole = lazy(() => import('./views/LiveStatusConsole'));
const AdminSettingsView = lazy(() => import('./views/AdminSettingsView'));
const AdminAuditView = lazy(() => import('./views/AdminAuditView'));
const DisasterSimulatorView = lazy(() => import('./views/DisasterSimulatorView'));
const PresentationBuilderView = lazy(() => import('./views/PresentationBuilderView'));
const RoadmapPlaceholder = lazy(() => import('./views/RoadmapPlaceholder'));
const SetupWizardView = lazy(() => import('./views/SetupWizardView'));
const LoginView = lazy(() => import('./views/LoginView'));
const App = lazy(() => import('./App'));
const Builder = lazy(() => import('./Builder'));
const EnterpriseMap = lazy(() => import('./EnterpriseMap'));
const ObjectDetail = lazy(() => import('./ObjectDetail'));

applyTheme(getInitialTheme());

const root = document.getElementById('root');
if (!root) {
  throw new Error('Root element is missing.');
}

const initialMessages = TRANSLATIONS[getInitialLocale()];

function renderRoute(path: string, authConfig: AuthConfigDto | null) {
  if (path === '/setup') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <SetupWizardView />
      </Suspense>
    );
  }
  if (path === '/login') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <LoginView authConfig={authConfig} />
      </Suspense>
    );
  }
  if (path === '/diagram') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <PublishedArchitectureView />
      </Suspense>
    );
  }
  if (path === '/dependency-explorer') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.map.loading}</p>}>
        <DependencyExplorer />
      </Suspense>
    );
  }
  if (path === '/builder') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.builder.loading}</p>}>
        <Builder />
      </Suspense>
    );
  }
  if (path === '/enterprise-map') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.map.loading}</p>}>
        <EnterpriseMap />
      </Suspense>
    );
  }
  if (path === '/object-detail') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.detail.loading}</p>}>
        <ObjectDetail />
      </Suspense>
    );
  }
  if (path === '/catalog') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <App />
      </Suspense>
    );
  }
  if (path === '/architecture') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <EnterpriseArchitecture />
      </Suspense>
    );
  }
  if (path === '/browse') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <BrowseInfrastructure />
      </Suspense>
    );
  }
  if (path === '/design-tools') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <DesignTools />
      </Suspense>
    );
  }
  if (path === '/tech-debt') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <TechnicalDebtGovernance />
      </Suspense>
    );
  }
  if (path === '/live-status') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <LiveStatusConsole />
      </Suspense>
    );
  }
  if (path === '/admin-settings') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <AdminSettingsView />
      </Suspense>
    );
  }
  if (path === '/admin-audit') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <AdminAuditView />
      </Suspense>
    );
  }
  if (path === '/simulator') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <DisasterSimulatorView />
      </Suspense>
    );
  }
  if (path === '/presentations') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <PresentationBuilderView />
      </Suspense>
    );
  }
  if (path === '/roadmap') {
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <RoadmapPlaceholder />
      </Suspense>
    );
  }
  return (
    <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
      <Overview />
    </Suspense>
  );
}

function BootstrapGate() {
  const [authConfig, setAuthConfig] = useState<AuthConfigDto | null>(null);
  const [checked, setChecked] = useState(false);
  const path = location.pathname;

  useEffect(() => {
    let active = true;
    catalogApi
      .getAuthConfig()
      .then((cfg) => {
        if (!active) return;
        setAuthConfig(cfg);
      })
      .catch(() => {
        // Fall back to direct route rendering if auth config cannot be reached.
      })
      .finally(() => {
        if (active) setChecked(true);
      });
    return () => {
      active = false;
    };
  }, []);

  if (!checked) {
    return <p role="status">{initialMessages.common.loading}</p>;
  }

  if (authConfig?.setupRequired) {
    if (path !== '/setup') {
      window.history.replaceState(null, '', '/setup');
    }
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <SetupWizardView />
      </Suspense>
    );
  }

  if (
    path !== '/setup' &&
    path !== '/login' &&
    authConfig &&
    !authConfig.syntheticDevAuthEnabled &&
    !getAccessToken()
  ) {
    window.history.replaceState(null, '', '/login');
    return (
      <Suspense fallback={<p role="status">{initialMessages.common.loading}</p>}>
        <LoginView authConfig={authConfig} />
      </Suspense>
    );
  }

  return renderRoute(path, authConfig);
}

createRoot(root).render(
  <StrictMode>
    <BootstrapGate />
  </StrictMode>,
);
