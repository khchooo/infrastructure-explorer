import { lazy, StrictMode, Suspense } from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import { builderText } from './i18n/builder';
import { enterpriseMapText } from './i18n/enterpriseMap';
import './styles.css';

const Builder = lazy(() => import('./Builder'));
const EnterpriseMap = lazy(() => import('./EnterpriseMap'));
const root = document.getElementById('root');
if (!root) {
  throw new Error('Catalog root element is missing.');
}

createRoot(root).render(
  <StrictMode>
    {location.pathname === '/builder' ? (
      <Suspense fallback={<p role="status">{builderText.loading}</p>}>
        <Builder />
      </Suspense>
    ) : location.pathname === '/enterprise-map' ? (
      <Suspense fallback={<p role="status">{enterpriseMapText.loading}</p>}>
        <EnterpriseMap />
      </Suspense>
    ) : (
      <App />
    )}
  </StrictMode>,
);
