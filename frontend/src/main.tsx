import { lazy, StrictMode, Suspense } from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import { getInitialLocale, TRANSLATIONS } from './i18n/locales';
import './styles.css';

const Builder = lazy(() => import('./Builder'));
const EnterpriseMap = lazy(() => import('./EnterpriseMap'));
const ObjectDetail = lazy(() => import('./ObjectDetail'));
const root = document.getElementById('root');
if (!root) {
  throw new Error('Catalog root element is missing.');
}

const initialMessages = TRANSLATIONS[getInitialLocale()];

createRoot(root).render(
  <StrictMode>
    {location.pathname === '/builder' ? (
      <Suspense fallback={<p role="status">{initialMessages.builder.loading}</p>}>
        <Builder />
      </Suspense>
    ) : location.pathname === '/enterprise-map' ? (
      <Suspense fallback={<p role="status">{initialMessages.map.loading}</p>}>
        <EnterpriseMap />
      </Suspense>
    ) : location.pathname === '/object-detail' ? (
      <Suspense fallback={<p role="status">{initialMessages.detail.loading}</p>}>
        <ObjectDetail />
      </Suspense>
    ) : (
      <App />
    )}
  </StrictMode>,
);
