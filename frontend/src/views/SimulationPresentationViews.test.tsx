import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import DisasterSimulatorView from './DisasterSimulatorView';
import PresentationBuilderView from './PresentationBuilderView';

describe('M9 Isolated Failure Simulation and Pinned Presentation views', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('evaluates isolated quorum failure, renders Redundancy Degraded with zero Healthy labels, and resets cleanly', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = typeof input === 'string' ? input : input.toString();
      if (url.includes('/api/v1/dev/identities')) {
        return new Response(
          JSON.stringify([
            {
              userId: 'editor-core',
              displayName: 'Maya Petrosyan',
              title: 'Core Platform Editor',
              canRevealSensitive: true,
              workspaceGrants: [],
            },
          ]),
          { status: 200 },
        );
      }
      if (url.includes('/api/v1/workspaces')) {
        return new Response(
          JSON.stringify([
            {
              id: 'w1',
              key: 'WS-BAMBUCHA-CORE',
              name: 'Core',
              description: '',
              defaultClassification: 'Internal',
              callerRole: 'Editor',
              callerClearance: 'Restricted',
            },
          ]),
          { status: 200 },
        );
      }
      if (url.includes('/api/v1/objects')) {
        return new Response(
          JSON.stringify([
            {
              id: 'n1',
              objectKey: 'APP-JIRA-NODE-01',
              title: 'Jira Node 01',
              objectTypeKey: 'Application',
              objectTypeName: 'Application',
              category: 'application',
              workspaceId: 'w1',
              workspaceKey: 'WS-BAMBUCHA-CORE',
              workspaceName: 'Core',
              parentObjectId: null,
              parentObjectKey: null,
              ownerTeam: 'Eng',
              environment: 'Synthetic',
              classification: 'Internal',
              lifecycle: 'Active',
              isReusedViaGrant: false,
              hasSensitiveFields: false,
              sensitiveFieldsRevealed: false,
              sensitiveEndpoint: null,
              sensitiveNotes: null,
              rowVersion: 1,
              updatedAtUtc: '2026-12-29T20:00:00Z',
            },
            {
              id: 'gw1',
              objectKey: 'GW-ENG-PROXY',
              title: 'Engineering Nginx Proxy',
              objectTypeKey: 'Gateway',
              objectTypeName: 'Gateway',
              category: 'network',
              workspaceId: 'w1',
              workspaceKey: 'WS-BAMBUCHA-CORE',
              workspaceName: 'Core',
              parentObjectId: null,
              parentObjectKey: null,
              ownerTeam: 'Eng',
              environment: 'Synthetic',
              classification: 'Internal',
              lifecycle: 'Active',
              isReusedViaGrant: false,
              hasSensitiveFields: false,
              sensitiveFieldsRevealed: false,
              sensitiveEndpoint: null,
              sensitiveNotes: null,
              rowVersion: 1,
              updatedAtUtc: '2026-12-29T20:00:00Z',
            },
          ]),
          { status: 200 },
        );
      }
      if (url.endsWith('/api/v1/diagrams')) {
        return new Response(JSON.stringify([]), { status: 200 });
      }
      if (url.includes('/api/v1/dependency-rules')) {
        return new Response(JSON.stringify([]), { status: 200 });
      }
      if (url.includes('/api/v1/scenarios')) {
        return new Response(JSON.stringify([]), { status: 200 });
      }
      if (url.includes('/api/v1/simulations/evaluate') && init?.method === 'POST') {
        return new Response(
          JSON.stringify({
            mode: 'IsolatedSimulation',
            isolatedFromRealSystems: true,
            mutatesCanonicalState: false,
            assumptionsNotice: 'Hypothetical isolated simulation.',
            evaluatedAtUtc: '2026-12-29T20:10:00Z',
            diagramId: null,
            releaseId: null,
            summary: {
              assumedAvailableCount: 0,
              directlyFailedCount: 1,
              unavailableCount: 0,
              redundancyDegradedCount: 1,
              optionalDegradedCount: 0,
              unknownCount: 0,
            },
            results: [
              {
                objectId: 'n1',
                objectKey: 'APP-JIRA-NODE-01',
                title: 'Jira Node 01',
                category: 'application',
                workspaceKey: 'WS-BAMBUCHA-CORE',
                state: 'DirectlyFailed',
                isAssumedBaseline: false,
                reasons: ['Directly marked as failed in this hypothetical scenario.'],
                evidence: [],
              },
              {
                objectId: 'gw1',
                objectKey: 'GW-ENG-PROXY',
                title: 'Engineering Nginx Proxy',
                category: 'network',
                workspaceKey: 'WS-BAMBUCHA-CORE',
                state: 'RedundancyDegraded',
                isAssumedBaseline: false,
                reasons: ['Required rule Jira Cluster met with 1 available, redundancy degraded.'],
                evidence: [],
              },
            ],
          }),
          { status: 200 },
        );
      }
      return new Response('[]', { status: 200 });
    });
    vi.stubGlobal('fetch', fetchMock);

    render(<DisasterSimulatorView />);

    await waitFor(() => {
      expect(screen.getByTestId('fail-toggle-APP-JIRA-NODE-01')).toBeTruthy();
    });
    expect(document.body.textContent).not.toMatch(/\bHealthy\b/i);

    fireEvent.click(screen.getByTestId('fail-toggle-APP-JIRA-NODE-01'));
    fireEvent.click(screen.getByTestId('sim-run-btn'));

    await waitFor(() => {
      expect(screen.getByTestId('sim-result-row-GW-ENG-PROXY').textContent).toContain('Redundancy Degraded');
    });
    expect(screen.getByTestId('kpi-sim-redundancy').textContent).toBe('1');
    expect(document.body.textContent).not.toMatch(/\bHealthy\b/i);

    fireEvent.click(screen.getByTestId('sim-reset-btn'));
    await waitFor(() => {
      expect(screen.queryByTestId('sim-summary-kpis')).toBeNull();
    });
  });

  it('plays back a pinned presentation deck with Sensitive Mode Forced OFF (AC-034) and exits cleanly', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
      const url = typeof input === 'string' ? input : input.toString();
      if (url.includes('/api/v1/dev/identities')) {
        return new Response(
          JSON.stringify([
            {
              userId: 'viewer-core',
              displayName: 'Elena Smirnova',
              title: 'Core Viewer',
              canRevealSensitive: false,
              workspaceGrants: [],
            },
          ]),
          { status: 200 },
        );
      }
      if (url.includes('/api/v1/workspaces')) {
        return new Response(
          JSON.stringify([
            {
              id: 'w1',
              key: 'WS-BAMBUCHA-CORE',
              name: 'Core',
              description: '',
              defaultClassification: 'Internal',
              callerRole: 'Viewer',
              callerClearance: 'Internal',
            },
          ]),
          { status: 200 },
        );
      }
      if (url.includes('/api/v1/presentations/deck-1/playback')) {
        return new Response(
          JSON.stringify({
            presentationId: 'deck-1',
            title: 'Executive Walkthrough',
            description: 'Pinned v2 deck',
            workspaceKey: 'WS-BAMBUCHA-CORE',
            sensitiveModeForcedOff: true,
            slides: [
              {
                slide: {
                  id: 's1',
                  slideOrder: 1,
                  title: 'Jira Baseline (v2)',
                  speakerNotes: 'Pinned immutable release notes.',
                  diagramId: 'd1',
                  diagramTitle: 'Jira DC',
                  pinnedReleaseId: 'r2',
                  pinnedReleaseVersion: 2,
                  pinnedPublishedAtUtc: '2026-12-29T18:00:00Z',
                  scenarioId: null,
                  scenarioName: null,
                  highlightObjectId: null,
                },
                sensitiveModeForcedOff: true,
                pinnedReleaseGraph: null,
                simulationOverlay: null,
              },
            ],
          }),
          { status: 200 },
        );
      }
      if (url.endsWith('/api/v1/presentations')) {
        return new Response(
          JSON.stringify([
            {
              id: 'deck-1',
              workspaceId: 'w1',
              workspaceKey: 'WS-BAMBUCHA-CORE',
              title: 'Executive Walkthrough',
              description: 'Pinned v2 deck',
              isPublished: true,
              createdBy: 'system-seed',
              updatedAtUtc: '2026-12-29T18:00:00Z',
              canEdit: false,
              slides: [
                {
                  id: 's1',
                  slideOrder: 1,
                  title: 'Jira Baseline (v2)',
                  speakerNotes: 'Pinned immutable release notes.',
                  diagramId: 'd1',
                  diagramTitle: 'Jira DC',
                  pinnedReleaseId: 'r2',
                  pinnedReleaseVersion: 2,
                  pinnedPublishedAtUtc: '2026-12-29T18:00:00Z',
                  scenarioId: null,
                  scenarioName: null,
                  highlightObjectId: null,
                },
              ],
            },
          ]),
          { status: 200 },
        );
      }
      return new Response('[]', { status: 200 });
    });
    vi.stubGlobal('fetch', fetchMock);

    render(<PresentationBuilderView />);

    await waitFor(() => {
      expect(screen.getByTestId('play-deck-deck-1')).toBeTruthy();
    });

    fireEvent.click(screen.getByTestId('play-deck-deck-1'));
    await waitFor(() => {
      expect(screen.getByTestId('presentation-fullscreen-player')).toBeTruthy();
    });
    expect(screen.getByTestId('player-pinned-version').textContent).toContain('Pinned · v2');
    expect(screen.getByTestId('player-sensitive-off').textContent).toContain('Sensitive Mode Forced OFF');

    fireEvent.click(screen.getByTestId('player-exit-btn'));
    await waitFor(() => {
      expect(screen.queryByTestId('presentation-fullscreen-player')).toBeNull();
    });
  });
});
