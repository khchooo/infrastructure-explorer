import { render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import App from './App';

describe('M2 Object Catalog UI', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('renders Architecture Mode with sensitive toggle OFF by default and no Healthy status badges', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
      const url = typeof input === 'string' ? input : input.toString();
      if (url.includes('/api/v1/dev/identities')) {
        return new Response(
          JSON.stringify([
            {
              userId: 'editor-core',
              displayName: 'Maya Petrosyan',
              title: 'Core Platform Editor (Synthetic)',
              canRevealSensitive: true,
              workspaceGrants: [
                {
                  workspaceId: '11111111-1111-1111-1111-111111111101',
                  workspaceKey: 'WS-BAMBUCHA-CORE',
                  role: 'Editor',
                  clearance: 'Restricted',
                },
              ],
            },
          ]),
          { status: 200 },
        );
      }
      if (url.includes('/api/v1/workspaces')) {
        return new Response(
          JSON.stringify([
            {
              id: '11111111-1111-1111-1111-111111111101',
              key: 'WS-BAMBUCHA-CORE',
              name: 'Bambuchabank Core Platform',
              description: 'Core workspace',
              defaultClassification: 'Internal',
              callerRole: 'Editor',
              callerClearance: 'Restricted',
            },
          ]),
          { status: 200 },
        );
      }
      if (url.includes('/api/v1/object-types')) {
        return new Response(
          JSON.stringify([
            {
              id: 't1',
              key: 'Service',
              name: 'Service',
              category: 'auth',
              allowedParentTypeKeys: ['System'],
              schemaVersion: 1,
            },
          ]),
          { status: 200 },
        );
      }
      if (url.includes('/api/v1/relationship-types')) {
        return new Response(
          JSON.stringify([
            {
              id: 'r1',
              key: 'DEPENDS_ON',
              name: 'Depends On',
              allowedSourceTypeKeys: ['Application'],
              allowedTargetTypeKeys: ['Service'],
              defaultFlowCategory: 'api',
              isDirected: true,
            },
          ]),
          { status: 200 },
        );
      }
      if (url.includes('/api/v1/objects/22222222-2222-2222-2222-222222222202')) {
        return new Response(
          JSON.stringify({
            object: {
              id: '22222222-2222-2222-2222-222222222202',
              objectKey: 'SVC-AUTH-TOKEN',
              title: 'Identity Token Service',
              objectTypeKey: 'Service',
              objectTypeName: 'Service',
              category: 'auth',
              workspaceId: '11111111-1111-1111-1111-111111111101',
              workspaceKey: 'WS-BAMBUCHA-CORE',
              workspaceName: 'Bambuchabank Core Platform',
              parentObjectId: null,
              parentObjectKey: null,
              ownerTeam: 'Identity Platform Team',
              environment: 'Synthetic',
              classification: 'Internal',
              lifecycle: 'Active',
              isReusedViaGrant: false,
              hasSensitiveFields: true,
              sensitiveFieldsRevealed: false,
              sensitiveEndpoint: null,
              sensitiveNotes: null,
              rowVersion: 1,
              updatedAtUtc: '2026-12-22T12:00:00Z',
            },
            description: 'Reusable OIDC token service',
            attributesJson: '{}',
            canEdit: true,
            canManageReuseGrants: false,
            directChildren: [],
            outgoingRelationships: [],
            incomingRelationships: [],
            reuseGrants: [],
          }),
          { status: 200 },
        );
      }
      if (url.includes('/api/v1/objects')) {
        return new Response(
          JSON.stringify([
            {
              id: '22222222-2222-2222-2222-222222222202',
              objectKey: 'SVC-AUTH-TOKEN',
              title: 'Identity Token Service',
              objectTypeKey: 'Service',
              objectTypeName: 'Service',
              category: 'auth',
              workspaceId: '11111111-1111-1111-1111-111111111101',
              workspaceKey: 'WS-BAMBUCHA-CORE',
              workspaceName: 'Bambuchabank Core Platform',
              parentObjectId: null,
              parentObjectKey: null,
              ownerTeam: 'Identity Platform Team',
              environment: 'Synthetic',
              classification: 'Internal',
              lifecycle: 'Active',
              isReusedViaGrant: false,
              hasSensitiveFields: true,
              sensitiveFieldsRevealed: false,
              sensitiveEndpoint: null,
              sensitiveNotes: null,
              rowVersion: 1,
              updatedAtUtc: '2026-12-22T12:00:00Z',
            },
          ]),
          { status: 200 },
        );
      }
      return new Response('Not found', { status: 404 });
    });

    render(<App />);

    await waitFor(() => {
      expect(screen.getByTestId('object-card-SVC-AUTH-TOKEN')).toBeInTheDocument();
    });

    expect(screen.getByTestId('sensitive-toggle')).toHaveTextContent('Sensitive details: Hidden (OFF)');
    expect(screen.getByRole('button', { name: /sensitive details/i })).toHaveAttribute(
      'aria-pressed',
      'false',
    );
    const skipLink = screen.getByRole('link', { name: 'Skip to catalog' });
    expect(skipLink).toHaveAttribute('href', '#catalog-content');
    expect(screen.getByRole('main')).toHaveAttribute('id', 'catalog-content');
    expect(screen.getByRole('searchbox', { name: 'Search the object catalog' })).toBeInTheDocument();
    expect(await screen.findByTestId('sensitive-panel')).toHaveTextContent(
      'Sensitive Fields Redacted (Toggle OFF)',
    );
    expect(screen.queryByText(/healthy/i)).not.toBeInTheDocument();
    expect(fetchMock).toHaveBeenCalled();
  });
});
