import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { liveStatusApi } from '../api/client';
import LiveStatusConsole from './LiveStatusConsole';

afterEach(() => {
  vi.restoreAllMocks();
});

describe('LiveStatusConsole (M7 Read-Only Monitoring Adapter)', () => {
  it('displays Operational, Unknown (stale), and Unmonitored states with zero Healthy labels and supports mapping CRUD', async () => {
    const json = (value: unknown) => new Response(JSON.stringify(value), { status: 200 });
    vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
      const path = String(input);
      if (path.endsWith('/dev/identities')) {
        return json([{ userId: 'editor-core', displayName: 'Maya Petrosyan', title: 'Lead Architect' }]);
      }
      if (path.endsWith('/integrations/live-status/health')) {
        return json({
          enabled: true,
          connectorMode: 'SyntheticFixture',
          sourceName: 'Synthetic Monitoring API (Bambuchabank)',
          defaultFreshnessTtlSeconds: 300,
          readOnly: true,
          canManageMappings: true,
          authorizedMappedObjectCount: 2,
        });
      }
      if (path.includes('/integrations/live-status/objects')) {
        return json({
          enabled: true,
          adapterAvailable: true,
          connectorMode: 'SyntheticFixture',
          sourceName: 'Synthetic Monitoring API (Bambuchabank)',
          scenarioKey: 'baseline',
          fetchedAtUtc: '2026-12-29T16:00:00Z',
          adapterError: '',
          summary: {
            operationalCount: 1,
            degradedCount: 0,
            unavailableCount: 0,
            maintenanceCount: 0,
            unknownCount: 1,
            unmonitoredCount: 1,
          },
          items: [
            {
              objectId: 'obj-1',
              objectKey: 'APP-JIRA-NODE-01',
              title: 'Jira Data Center Node 01',
              category: 'app',
              workspaceKey: 'WS-BAMBUCHA-CORE',
              normalizedStatus: 'Operational',
              isStale: false,
              mappedCheckCount: 1,
              observedAtUtc: '2026-12-29T15:59:20Z',
              fetchedAtUtc: '2026-12-29T16:00:00Z',
              freshnessTtlSeconds: 300,
              ageSeconds: 40,
              sourceName: 'Synthetic Monitoring API (Bambuchabank)',
              reason: 'HTTP readiness probe OK',
              checks: [
                {
                  mappingId: 'map-1',
                  externalCheckId: 'CHK-JIRA-NODE-01',
                  checkDisplayName: 'Jira Node 01 Check',
                  sourceName: 'Synthetic Monitoring API (Bambuchabank)',
                  normalizedStatus: 'Operational',
                  rawState: 'operational',
                  observedAtUtc: '2026-12-29T15:59:20Z',
                  fetchedAtUtc: '2026-12-29T16:00:00Z',
                  freshnessTtlSeconds: 300,
                  ageSeconds: 40,
                  isStale: false,
                  reason: 'HTTP readiness probe OK',
                },
              ],
            },
            {
              objectId: 'obj-2',
              objectKey: 'STO-JIRA-SHARED-HOME',
              title: 'Jira Shared NFS Storage',
              category: 'storage',
              workspaceKey: 'WS-BAMBUCHA-CORE',
              normalizedStatus: 'Unknown',
              isStale: true,
              mappedCheckCount: 1,
              observedAtUtc: '2026-12-29T15:40:00Z',
              fetchedAtUtc: '2026-12-29T16:00:00Z',
              freshnessTtlSeconds: 300,
              ageSeconds: 1200,
              sourceName: 'Synthetic Monitoring API (Bambuchabank)',
              reason: 'Observation expired (1200s old > 300s TTL); stale status reported as Unknown.',
              checks: [],
            },
            {
              objectId: 'obj-3',
              objectKey: 'SVC-TELEMETRY-HUB',
              title: 'Synthetic Telemetry Collector',
              category: 'monitoring',
              workspaceKey: 'WS-BAMBUCHA-CORE',
              normalizedStatus: 'Unmonitored',
              isStale: false,
              mappedCheckCount: 0,
              observedAtUtc: null,
              fetchedAtUtc: '2026-12-29T16:00:00Z',
              freshnessTtlSeconds: null,
              ageSeconds: null,
              sourceName: 'Synthetic Monitoring API (Bambuchabank)',
              reason: 'No monitoring check is mapped to this canonical object.',
              checks: [],
            },
          ],
        });
      }
      if (path.includes('/integrations/live-status/mappings')) {
        return json([
          {
            id: 'map-1',
            objectId: 'obj-1',
            objectKey: 'APP-JIRA-NODE-01',
            objectTitle: 'Jira Data Center Node 01',
            sourceName: 'Synthetic Monitoring API (Bambuchabank)',
            externalCheckId: 'CHK-JIRA-NODE-01',
            checkDisplayName: 'Jira Node 01 Check',
            freshnessTtlSeconds: 300,
            isEnabled: true,
            updatedAtUtc: '2026-12-29T12:00:00Z',
          },
        ]);
      }
      if (path.includes('/objects')) {
        return json([
          {
            id: 'obj-3',
            objectKey: 'SVC-TELEMETRY-HUB',
            title: 'Synthetic Telemetry Collector',
            category: 'monitoring',
          },
        ]);
      }
      return json([]);
    });

    const upsertSpy = vi.spyOn(liveStatusApi, 'upsertMapping').mockResolvedValue({
      id: 'map-new',
      objectId: 'obj-3',
      objectKey: 'SVC-TELEMETRY-HUB',
      objectTitle: 'Synthetic Telemetry Collector',
      sourceName: 'Synthetic Monitoring API (Bambuchabank)',
      externalCheckId: 'CHK-HUB-NEW',
      checkDisplayName: 'Telemetry Hub Check',
      freshnessTtlSeconds: 180,
      isEnabled: true,
      updatedAtUtc: '2026-12-29T16:05:00Z',
    });

    render(<LiveStatusConsole />);

    await screen.findByTestId('live-status-table');
    expect(document.body.textContent?.toLowerCase()).not.toContain('healthy');
    expect(screen.getByTestId('kpi-live-operational')).toHaveTextContent('1');
    expect(screen.getByTestId('kpi-live-unknown')).toHaveTextContent('1');
    expect(screen.getByTestId('kpi-live-unmonitored')).toHaveTextContent('1');

    // Switch to Check Mapping Registry and add a decoupled mapping
    fireEvent.click(screen.getByTestId('tab-live-mappings'));
    await screen.findByTestId('live-mappings-table');
    fireEvent.change(screen.getByTestId('mapping-check-id-input'), { target: { value: 'CHK-HUB-NEW' } });
    fireEvent.change(screen.getByTestId('mapping-check-name-input'), {
      target: { value: 'Telemetry Hub Check' },
    });
    fireEvent.change(screen.getByTestId('mapping-ttl-input'), { target: { value: '180' } });
    fireEvent.click(screen.getByTestId('save-mapping-btn'));

    await waitFor(() =>
      expect(upsertSpy).toHaveBeenCalledWith('editor-core', {
        objectId: 'obj-3',
        externalCheckId: 'CHK-HUB-NEW',
        checkDisplayName: 'Telemetry Hub Check',
        freshnessTtlSeconds: 180,
      }),
    );
    expect(screen.getByTestId('live-status-action-banner')).toBeInTheDocument();
  });
});
