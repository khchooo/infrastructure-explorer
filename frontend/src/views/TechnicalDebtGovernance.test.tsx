import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { jiraIntegrationApi } from '../api/client';
import TechnicalDebtGovernance from './TechnicalDebtGovernance';

afterEach(() => {
  vi.restoreAllMocks();
});

describe('TechnicalDebtGovernance (M6 Read-Only Jira Assets & Technical Debt)', () => {
  it('renders authorized debt register, progress rules, stale banner, and dry-run asset validation', async () => {
    const json = (value: unknown) => new Response(JSON.stringify(value), { status: 200 });
    vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
      const path = String(input);
      if (path.endsWith('/dev/identities')) {
        return json([{ userId: 'editor-core', displayName: 'Maya Petrosyan', title: 'Lead Architect' }]);
      }
      if (path.endsWith('/integrations/jira/status')) {
        return json({
          enabled: true,
          connectorMode: 'SyntheticFixture',
          instanceId: 'jira-bambucha-synth',
          projectKey: 'TDM',
          issueType: 'Technical Debt',
          readOnly: true,
          canSync: true,
          assetsConnector: {
            connectorKey: 'jira_assets',
            enabled: true,
            connectorMode: 'SyntheticFixture',
            instanceId: 'jira-bambucha-synth',
            status: 'Stale',
            isStale: true,
            lastSuccessfulSyncAtUtc: '2026-12-29T10:00:00Z',
            lastAttemptAtUtc: '2026-12-29T11:00:00Z',
            lastError: 'Simulated timeout',
          },
          techDebtConnector: {
            connectorKey: 'jira_tech_debt',
            enabled: true,
            connectorMode: 'SyntheticFixture',
            instanceId: 'jira-bambucha-synth',
            status: 'Stale',
            isStale: true,
            lastSuccessfulSyncAtUtc: '2026-12-29T10:00:00Z',
            lastAttemptAtUtc: '2026-12-29T11:00:00Z',
            lastError: 'Simulated timeout',
          },
          recentRuns: [],
        });
      }
      if (path.includes('/integrations/jira/tech-debt')) {
        return json({
          enabled: true,
          health: { isStale: true, status: 'Stale' },
          summary: {
            activeCount: 2,
            criticalCount: 1,
            highCount: 1,
            mediumCount: 0,
            lowCount: 0,
            overdueCount: 1,
            deferredOrAcceptedCount: 0,
            resolvedCount: 0,
            unmappedCount: 0,
            knownPrincipalTotal: 42000,
            knownRecurringInterestTotal: 3500,
            unknownCostCount: 1,
            costCurrency: 'USD',
          },
          items: [
            {
              id: 'debt-1',
              jiraInstanceId: 'jira-bambucha-synth',
              jiraIssueId: 'JI-10101',
              jiraIssueKey: 'TDM-101',
              jiraProjectKey: 'TDM',
              issueType: 'Technical Debt',
              summary: 'Rotate legacy RSA-2048 signing keys',
              category: 'Security & Cryptography',
              severity: 'Critical',
              lifecycleStatus: 'InProgress',
              isActive: true,
              isOverdue: true,
              isDeferredOrAccepted: false,
              businessImpact: 'Shared identity provider exposure',
              ownerTeam: 'Identity Platform Team',
              classification: 'Internal',
              targetDateUtc: '2026-12-15T00:00:00Z',
              reviewDateUtc: null,
              validationEvidence: 'Pending staging check',
              completedEligibleTasks: 2,
              totalEligibleTasks: 5,
              progressPercent: 40,
              remediationTasks: [
                {
                  issueId: 'JI-20101',
                  issueKey: 'REM-101',
                  summary: 'Dual JWKS',
                  status: 'Done',
                  eligible: true,
                  classification: 'Internal',
                },
              ],
              principalEstimate: 42000,
              recurringInterest: 3500,
              costOfDelay: 8000,
              costCurrency: 'USD',
              costPeriod: 'Monthly',
              costAssumptions: 'Synthetic estimate',
              isUnmapped: false,
              sourceCreatedAtUtc: '2026-09-15T09:00:00Z',
              sourceUpdatedAtUtc: '2026-12-28T14:30:00Z',
              lastSyncedAtUtc: '2026-12-29T10:00:00Z',
              isStale: true,
              linkedObjects: [
                {
                  objectId: 'obj-1',
                  objectKey: 'SVC-AUTH-TOKEN',
                  title: 'Identity Token Service',
                  category: 'auth',
                  workspaceKey: 'WS-BAMBUCHA-CORE',
                  primaryDiagramId: 'diag-1',
                  primaryReleaseId: 'rel-1',
                },
              ],
            },
            {
              id: 'debt-2',
              jiraInstanceId: 'jira-bambucha-synth',
              jiraIssueId: 'JI-10103',
              jiraIssueKey: 'TDM-103',
              jiraProjectKey: 'TDM',
              issueType: 'Technical Debt',
              summary: 'Upgrade connection pooler',
              category: 'Data & Storage',
              severity: 'High',
              lifecycleStatus: 'Prioritized',
              isActive: true,
              isOverdue: false,
              isDeferredOrAccepted: false,
              businessImpact: 'Limits scaling',
              ownerTeam: 'Database Platform Team',
              classification: 'Internal',
              targetDateUtc: null,
              reviewDateUtc: null,
              validationEvidence: '',
              completedEligibleTasks: 0,
              totalEligibleTasks: 0,
              progressPercent: null,
              remediationTasks: [],
              principalEstimate: null,
              recurringInterest: null,
              costOfDelay: null,
              costCurrency: 'USD',
              costPeriod: 'Monthly',
              costAssumptions: 'Pending sizing',
              isUnmapped: false,
              sourceCreatedAtUtc: '2026-09-15T09:00:00Z',
              sourceUpdatedAtUtc: '2026-12-28T14:30:00Z',
              lastSyncedAtUtc: '2026-12-29T10:00:00Z',
              isStale: true,
              linkedObjects: [],
            },
          ],
        });
      }
      if (path.includes('/integrations/jira/assets')) {
        return json({
          enabled: true,
          health: { isStale: true, status: 'Stale' },
          mappedCount: 1,
          unmappedCount: 1,
          conflictCount: 1,
          items: [
            {
              id: 'ast-1',
              jiraInstanceId: 'jira-bambucha-synth',
              externalAssetId: 'JA-10003',
              externalAssetKey: 'AST-1003',
              assetType: 'Security Service',
              displayName: 'Identity Token Service (CMDB)',
              externalOwner: 'Legacy IAM Operations',
              externalStatus: 'In Production (Synthetic)',
              canonicalObjectId: 'obj-1',
              canonicalObjectKey: 'SVC-AUTH-TOKEN',
              canonicalObjectTitle: 'Identity Token Service',
              canonicalOwnerTeam: 'Identity Platform Team',
              mappingStatus: 'Conflict',
              conflictNotes: 'Explorer canonical facts were preserved unchanged.',
              classification: 'Internal',
              sourceUpdatedAtUtc: '2026-12-28T14:30:00Z',
              lastSyncedAtUtc: '2026-12-29T10:00:00Z',
              isStale: true,
              externalAttributes: {},
            },
          ],
        });
      }
      return json([]);
    });

    const syncSpy = vi.spyOn(jiraIntegrationApi, 'runSync').mockResolvedValue({
      enabled: true,
      isDryRun: true,
      scenarioKey: 'baseline',
      status: 'PartialFailure',
      message:
        'Dry-run validated 10 Jira Assets and 9 Technical Debt records. No database changes were written.',
      assetsSeen: 10,
      assetsUpserted: 0,
      assetsUnmapped: 1,
      assetsConflicted: 1,
      debtSeen: 9,
      debtUpserted: 0,
      debtUnmapped: 1,
      previewRows: [
        {
          recordKind: 'JiraAsset',
          externalId: 'JA-10003',
          externalKey: 'AST-1003',
          displayName: 'Identity Token Service (CMDB)',
          action: 'WouldUpsert',
          mappingStatus: 'Conflict',
          note: 'Explorer canonical facts were preserved unchanged.',
        },
      ],
    });

    render(<TechnicalDebtGovernance />);

    await screen.findByTestId('tech-debt-table');
    expect(screen.getByTestId('jira-stale-banner')).toBeInTheDocument();
    expect(screen.getByText('TDM-101')).toBeInTheDocument();
    expect(screen.getByText('2/5 · 40%')).toBeInTheDocument();
    expect(screen.getByText('N/A')).toBeInTheDocument();

    // Expand TDM-101 to inspect cost breakdown & remediation tasks
    fireEvent.click(screen.getByTestId('expand-debt-TDM-101'));
    expect(screen.getByTestId('debt-detail-TDM-101')).toBeInTheDocument();
    expect(screen.getByText(/REM-101: Dual JWKS/)).toBeInTheDocument();

    // Switch to Jira Assets tab & trigger dry-run validation
    fireEvent.click(screen.getByTestId('tab-jira-assets'));
    await screen.findByTestId('jira-assets-table');
    expect(screen.getByText('AST-1003')).toBeInTheDocument();
    expect(screen.getByText(/Explorer canonical facts were preserved unchanged/)).toBeInTheDocument();

    fireEvent.click(screen.getByTestId('jira-dry-run-btn'));
    await waitFor(() =>
      expect(syncSpy).toHaveBeenCalledWith('editor-core', {
        target: 'all',
        dryRun: true,
        scenario: 'baseline',
      }),
    );
    expect(screen.getByTestId('jira-sync-result')).toHaveTextContent('No database changes were written');
  });
});
