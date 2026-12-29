import { fireEvent, render, screen } from '@testing-library/react';
import { Position } from '@xyflow/react';
import { expect, it, vi } from 'vitest';
import { DomainMapBoard } from './DomainMapBoard';
import { FlowLegend } from './FlowLegend';
import { LogicalFlowEdge, type LogicalFlowEdgeType } from './LogicalFlowEdge';

vi.mock('@xyflow/react', async () => {
  const actual = await vi.importActual<typeof import('@xyflow/react')>('@xyflow/react');
  return {
    ...actual,
    BaseEdge: ({ id, path, style }: { id: string; path: string; style?: React.CSSProperties }) => (
      <path data-testid={`base-edge-${id}`} d={path} style={style} />
    ),
    getSmoothStepPath: () => ['M 0 0 H 100 V 50 H 200', 100, 25, 0, 0] as const,
  };
});

function renderEdge(overrides: Partial<NonNullable<LogicalFlowEdgeType['data']>> = {}) {
  return render(
    <svg aria-hidden="true">
      <LogicalFlowEdge
        id="e-1"
        source="a"
        target="b"
        sourceX={0}
        sourceY={0}
        targetX={200}
        targetY={50}
        sourcePosition={Position.Right}
        targetPosition={Position.Left}
        selected={false}
        data={{
          category: 'api',
          label: 'Calls API',
          protocol: 'HTTPS',
          style: 'animated',
          animated: true,
          dimmed: false,
          emphasized: false,
          reducedMotion: false,
          simplifyAnimation: false,
          theme: 'light',
          ...overrides,
        }}
      />
    </svg>,
  );
}

it('renders 3 moving SVG animateMotion particles on animated edges and dims without deleting on traffic filter', () => {
  const { container, rerender } = renderEdge();
  expect(container.querySelectorAll('[data-testid="flow-particle"]')).toHaveLength(3);
  expect(container.querySelectorAll('animateMotion')).toHaveLength(3);
  expect(container.querySelector('.ash-edge-trace')).toBeTruthy();
  expect(container.querySelector('[data-flow-dimmed="false"]')).toHaveAttribute('opacity', '1');

  // Dimmed edge MUST stay in DOM at reduced opacity with particles paused
  rerender(
    <svg aria-hidden="true">
      <LogicalFlowEdge
        id="e-1"
        source="a"
        target="b"
        sourceX={0}
        sourceY={0}
        targetX={200}
        targetY={50}
        sourcePosition={Position.Right}
        targetPosition={Position.Left}
        selected={false}
        data={{
          category: 'api',
          label: 'Calls API',
          protocol: 'HTTPS',
          style: 'animated',
          animated: true,
          dimmed: true,
          reducedMotion: false,
          simplifyAnimation: false,
          theme: 'light',
        }}
      />
    </svg>,
  );
  expect(screen.getByTestId('base-edge-e-1')).toBeInTheDocument();
  expect(container.querySelector('[data-flow-dimmed="true"]')).toHaveAttribute('opacity', '0.14');
  expect(container.querySelectorAll('[data-testid="flow-particle"]')).toHaveLength(0);

  // Reduced motion pauses particles cleanly
  rerender(
    <svg aria-hidden="true">
      <LogicalFlowEdge
        id="e-1"
        source="a"
        target="b"
        sourceX={0}
        sourceY={0}
        targetX={200}
        targetY={50}
        sourcePosition={Position.Right}
        targetPosition={Position.Left}
        selected={false}
        data={{
          category: 'api',
          label: 'Calls API',
          protocol: 'HTTPS',
          style: 'animated',
          animated: true,
          dimmed: false,
          reducedMotion: true,
          simplifyAnimation: false,
          theme: 'light',
        }}
      />
    </svg>,
  );
  expect(container.querySelectorAll('[data-testid="flow-particle"]')).toHaveLength(0);
});

it('toggles traffic flow focus and Show all in FlowLegend', () => {
  const onSelect = vi.fn();
  render(
    <FlowLegend
      availableCategories={['access', 'data', 'auth']}
      categoryCounts={{ access: 2, data: 3, auth: 1 }}
      activeCategory="data"
      onSelectCategory={onSelect}
    />,
  );
  expect(screen.getByTestId('flow-chip-data')).toHaveAttribute('aria-pressed', 'true');
  fireEvent.click(screen.getByTestId('flow-show-all'));
  expect(onSelect).toHaveBeenCalledWith('');
});

it('renders Enterprise Map Domain-to-Shared-Object board with dashed membership curves and explores shared object', () => {
  const onExplore = vi.fn();
  const { container } = render(
    <DomainMapBoard
      user="editor-core"
      onExploreDependencies={onExplore}
      domainMap={{
        mode: 'ArchitectureMode',
        publishedDiagramCount: 2,
        canonicalObjectCount: 5,
        sharedObjectCount: 1,
        domains: [
          {
            diagramId: 'd-1',
            title: 'Jira Data Center',
            workspaceId: 'w-1',
            workspaceKey: 'WS-CORE',
            releaseId: 'r-1',
            releaseVersion: 2,
            publishedAtUtc: '2026-12-29T10:00:00Z',
            objectCount: 3,
            relationshipCount: 2,
            sharedObjectCount: 1,
            objects: [
              {
                objectId: 'o-auth',
                objectKey: 'SVC-AUTH-TOKEN',
                title: 'Identity Token Service',
                objectTypeKey: 'Service',
                category: 'auth',
                isShared: true,
              },
            ],
          },
          {
            diagramId: 'd-2',
            title: 'Enterprise AI Agent',
            workspaceId: 'w-1',
            workspaceKey: 'WS-CORE',
            releaseId: 'r-2',
            releaseVersion: 2,
            publishedAtUtc: '2026-12-29T10:00:00Z',
            objectCount: 3,
            relationshipCount: 2,
            sharedObjectCount: 1,
            objects: [
              {
                objectId: 'o-auth',
                objectKey: 'SVC-AUTH-TOKEN',
                title: 'Identity Token Service',
                objectTypeKey: 'Service',
                category: 'auth',
                isShared: true,
              },
            ],
          },
        ],
        sharedObjects: [
          {
            objectId: 'o-auth',
            objectKey: 'SVC-AUTH-TOKEN',
            title: 'Identity Token Service',
            objectTypeKey: 'Service',
            category: 'auth',
            workspaceId: 'w-1',
            workspaceKey: 'WS-CORE',
            ownerTeam: 'Identity Platform Team',
            classification: 'Internal',
            isReusedViaGrant: true,
            publishedDiagramCount: 2,
            domains: [
              {
                diagramId: 'd-1',
                diagramTitle: 'Jira Data Center',
                workspaceId: 'w-1',
                workspaceKey: 'WS-CORE',
                releaseId: 'r-1',
                releaseVersion: 2,
              },
              {
                diagramId: 'd-2',
                diagramTitle: 'Enterprise AI Agent',
                workspaceId: 'w-1',
                workspaceKey: 'WS-CORE',
                releaseId: 'r-2',
                releaseVersion: 2,
              },
            ],
          },
        ],
        memberships: [
          { diagramId: 'd-1', objectId: 'o-auth' },
          { diagramId: 'd-2', objectId: 'o-auth' },
        ],
      }}
    />,
  );

  expect(container.querySelectorAll('path[data-membership="true"]')).toHaveLength(2);
  fireEvent.click(screen.getByTestId('shared-object-card-SVC-AUTH-TOKEN'));
  expect(screen.getByTestId('selected-shared-detail')).toHaveTextContent('Identity Platform Team');
  fireEvent.click(screen.getByTestId('shared-explore-deps-btn'));
  expect(onExplore).toHaveBeenCalledWith('o-auth');
});
