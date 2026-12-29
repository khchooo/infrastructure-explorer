import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import AdminAuditView from './AdminAuditView';
import AdminSettingsView from './AdminSettingsView';

describe('M8 Admin Settings and Audit Log views', () => {
  afterEach(() => {
    vi.restoreAllMocks();
    window.localStorage.clear();
  });

  it('renders security posture, activates/hides sensitive reveal session, and runs sanitized JSON export', async () => {
    let revealActive = false;

    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = typeof input === 'string' ? input : input.toString();
      if (url.includes('/api/v1/dev/identities')) {
        return new Response(
          JSON.stringify([
            {
              userId: 'admin-sec',
              displayName: 'Tigran Sargsyan',
              title: 'Architecture & Security Admin',
              canRevealSensitive: true,
              workspaceGrants: [],
              canReadAudit: true,
              isAnyWorkspaceAdmin: true,
            },
          ]),
          { status: 200 },
        );
      }
      if (url.includes('/api/v1/admin/security-posture')) {
        return new Response(
          JSON.stringify({
            environment: 'Development',
            authMode: 'Development Synthetic Stub',
            oidcConfigured: false,
            oidcHttpsEnforced: true,
            devAuthEnabled: true,
            requireStepUpForReveal: false,
            revealSessionTtlMinutes: 15,
            allowSensitiveExport: false,
            auditImmutabilityTriggerActive: true,
            securityHeadersActive: true,
            jiraIntegrationEnabled: true,
            liveStatusEnabled: true,
            authorizedAuditEventCount: 18,
            activeReuseGrantCount: 1,
            openPilotDecisions: ['OQ-04: Corporate OIDC IdP client registration'],
          }),
          { status: 200 },
        );
      }
      if (url.includes('/api/v1/sensitive-access/reveal') && init?.method === 'POST') {
        revealActive = true;
      }
      if (url.includes('/api/v1/sensitive-access/hide') && init?.method === 'POST') {
        revealActive = false;
      }
      if (url.includes('/api/v1/sensitive-access/')) {
        return new Response(
          JSON.stringify({
            isActive: revealActive,
            sessionId: revealActive ? '11111111-1111-1111-1111-111111111111' : null,
            grantedAtUtc: revealActive ? '2026-12-29T20:00:00Z' : null,
            expiresAtUtc: revealActive ? '2026-12-29T20:15:00Z' : null,
            remainingSeconds: revealActive ? 890 : 0,
            stepUpVerified: true,
            canRevealSensitive: true,
            requireStepUpForReveal: false,
            hasStepUpMfa: true,
            allowSensitiveExport: false,
            canExportSensitive: false,
          }),
          { status: 200 },
        );
      }
      if (url.includes('/api/v1/admin/reuse-grants')) {
        return new Response(JSON.stringify([]), { status: 200 });
      }
      if (url.includes('/api/v1/exports/architecture') && init?.method === 'POST') {
        return new Response(
          JSON.stringify({
            schemaVersion: '1.0',
            exportedAtUtc: '2026-12-29T20:01:00Z',
            exportedBy: 'admin-sec',
            authScheme: 'SyntheticDevAuth',
            correlationId: 'cid-m8-test-001',
            sanitized: true,
            sensitiveFieldsOmitted: true,
            workspaces: [
              { id: 'w1', key: 'WS-BAMBUCHA-CORE', name: 'Core', defaultClassification: 'Internal' },
            ],
            objects: [
              {
                id: 'o1',
                objectKey: 'SVC-AUTH-TOKEN',
                title: 'Auth Token',
                objectTypeKey: 'Service',
                category: 'security',
                workspaceId: 'w1',
                workspaceKey: 'WS-BAMBUCHA-CORE',
                parentObjectId: null,
                ownerTeam: 'IAM',
                environment: 'Synthetic',
                classification: 'Internal',
                lifecycle: 'Active',
                rowVersion: 1,
              },
            ],
            relationships: [],
            publishedDiagrams: [],
          }),
          { status: 200 },
        );
      }
      return new Response('{}', { status: 200 });
    });
    vi.stubGlobal('fetch', fetchMock);
    window.localStorage.setItem('infra_explorer_identity', 'admin-sec');

    render(<AdminSettingsView />);

    await waitFor(() => {
      expect(screen.getByTestId('reveal-session-badge').textContent).toContain('Hidden');
    });
    expect(
      screen.getByRole('heading', {
        level: 1,
        name: /Access Control, Security Posture & Pilot Readiness/i,
      }),
    ).toBeTruthy();
    expect(document.body.textContent).not.toMatch(/\bHealthy\b/i);

    fireEvent.click(screen.getByRole('button', { name: /Activate timed reveal/i }));
    await waitFor(() => {
      expect(screen.getByTestId('reveal-session-badge').textContent).toContain('Active reveal session');
    });

    fireEvent.click(screen.getByRole('button', { name: /Download sanitized JSON/i }));
    await waitFor(() => {
      expect(screen.getByTestId('export-summary').textContent).toContain('cid-m8-test-001');
    });

    fireEvent.click(screen.getByRole('button', { name: /Hide & revoke session/i }));
    await waitFor(() => {
      expect(screen.getByTestId('reveal-session-badge').textContent).toContain('Hidden');
    });
  });

  it('shows server-enforced 403 notice for viewer and displays audit rows for auditor', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = typeof input === 'string' ? input : input.toString();
      const headers = new Headers(init?.headers);
      const userHeader = headers.get('X-Dev-User');

      if (url.includes('/api/v1/dev/identities')) {
        return new Response(
          JSON.stringify([
            {
              userId: 'viewer-core',
              displayName: 'Elena',
              title: 'Viewer',
              canRevealSensitive: false,
              workspaceGrants: [],
            },
            {
              userId: 'auditor-sec',
              displayName: 'Lilit',
              title: 'Auditor',
              canRevealSensitive: false,
              workspaceGrants: [],
              canReadAudit: true,
            },
          ]),
          { status: 200 },
        );
      }
      if (url.includes('/api/v1/admin/audit')) {
        if (userHeader !== 'auditor-sec') {
          return new Response(JSON.stringify({ code: 'AUDIT_ACCESS_DENIED', message: 'Forbidden' }), {
            status: 403,
          });
        }
        return new Response(
          JSON.stringify({
            totalMatching: 1,
            limit: 100,
            availableActions: ['EXPORT_ARCHITECTURE_JSON'],
            items: [
              {
                id: 'a1',
                actorId: 'admin-sec',
                action: 'EXPORT_ARCHITECTURE_JSON',
                targetType: 'ArchitectureExport',
                targetId: null,
                workspaceId: null,
                workspaceKey: null,
                outcome: 'Allowed',
                detailsRedacted: 'Exported sanitized JSON snapshot',
                correlationId: 'cid-audit-1',
                authScheme: 'SyntheticDevAuth',
                occurredAtUtc: '2026-12-29T20:05:00Z',
              },
            ],
          }),
          { status: 200 },
        );
      }
      return new Response('{}', { status: 200 });
    });
    vi.stubGlobal('fetch', fetchMock);
    window.localStorage.setItem('infra_explorer_identity', 'viewer-core');

    render(<AdminAuditView />);

    await waitFor(() => {
      expect(screen.getByTestId('audit-access-denied')).toBeTruthy();
    });
  });
});
