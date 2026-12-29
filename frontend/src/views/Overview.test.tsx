import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, expect, it, vi } from 'vitest';
import { setActiveLocale } from '../i18n/locales';
import { applyTheme } from '../theme';
import Overview from './Overview';

afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
  try {
    globalThis.localStorage?.clear?.();
  } catch {
    // Ignore restricted/absent localStorage in Node 26 test runners.
  }
  setActiveLocale('en');
  applyTheme('light');
});

it('renders ASH Light default theme, portfolio KPIs, domain cards, toggles Dark theme, and runs Global Search modal', async () => {
  vi.stubGlobal(
    'fetch',
    vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      const ok = (body: unknown) =>
        new Response(JSON.stringify(body), {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        });
      if (url.includes('/api/v1/dev/identities')) {
        return ok([{ userId: 'editor-core', displayName: 'Maya Petrosyan' }]);
      }
      if (url.includes('/api/v1/portfolio/overview')) {
        return ok({
          publishedDiagramCount: 7,
          canonicalObjectCount: 25,
          apiContractCount: 6,
          ownershipTeamCount: 8,
          domains: [
            {
              diagramId: 'diag-jira',
              title: 'Jira Data Center (DIA-JIRA-DC-01)',
              workspaceId: 'ws-core',
              workspaceKey: 'WS-BAMBUCHA-CORE',
              workspaceName: 'Bambuchabank Core Platform',
              releaseId: 'rel-1',
              releaseVersion: 1,
              publishedAtUtc: '2026-12-22T12:00:00Z',
              nodeCount: 5,
              edgeCount: 5,
              zoneCount: 3,
              canEdit: true,
              previewNodes: [
                {
                  objectId: 'n1',
                  objectKey: 'GW-ENG-PROXY',
                  title: 'Engineering Nginx Proxy',
                  category: 'access',
                },
                {
                  objectId: 'n2',
                  objectKey: 'APP-JIRA-NODE-01',
                  title: 'Jira Data Center Node 01',
                  category: 'api',
                },
              ],
            },
          ],
          browseCategories: [{ categoryKey: 'applications', count: 5 }],
          recentChanges: [],
        });
      }
      if (url.includes('/api/v1/search')) {
        return ok({
          objects: [
            {
              id: 'obj-ai',
              objectKey: 'APP-AI-AGENT',
              title: 'Enterprise AI Agent Gateway',
              objectTypeKey: 'Application',
              category: 'api',
              workspaceKey: 'WS-BAMBUCHA-CORE',
              ownerTeam: 'AI Platform Team',
            },
          ],
          diagrams: [],
          apis: [],
        });
      }
      return new Response(JSON.stringify({ detail: `Unhandled ${url}` }), { status: 404 });
    }),
  );

  render(<Overview />);

  // ASH Light is default per approved DEC-03 update
  expect(document.documentElement.dataset.theme).toBe('light');

  await waitFor(() => expect(screen.getByTestId('kpi-published-diagrams').textContent).toBe('7'));
  expect(screen.getByTestId('kpi-canonical-objects').textContent).toBe('25');
  expect(screen.getByText('Jira Data Center (DIA-JIRA-DC-01)')).toBeTruthy();

  // Toggle ASH Dark theme and back
  fireEvent.click(screen.getByTestId('theme-toggle'));
  expect(document.documentElement.dataset.theme).toBe('dark');
  fireEvent.click(screen.getByTestId('theme-toggle'));
  expect(document.documentElement.dataset.theme).toBe('light');

  // Open Global Search modal and verify live server-authorized hit
  fireEvent.click(screen.getByTestId('global-search-trigger'));
  expect(screen.getByTestId('global-search-modal')).toBeTruthy();
  await waitFor(() => expect(screen.getByText('Enterprise AI Agent Gateway')).toBeTruthy());
});
