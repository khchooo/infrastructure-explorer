import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import type { ReactNode } from 'react';
import { afterEach, expect, it, vi } from 'vitest';
import EnterpriseMap from './EnterpriseMap';

vi.mock('@xyflow/react', () => ({
  ReactFlow: ({
    nodes,
    edges,
    onNodesChange,
    onEdgesChange,
    children,
  }: {
    nodes: { id: string }[];
    edges: { id: string }[];
    onNodesChange?: (changes: { id: string; type: string; selected?: boolean }[]) => void;
    onEdgesChange?: (changes: { id: string; type: string; selected?: boolean }[]) => void;
    children: ReactNode;
  }) => (
    <div data-testid="emap-canvas" data-nodes={nodes.length} data-edges={edges.length}>
      {nodes.map((node) => (
        <button
          key={node.id}
          type="button"
          onClick={() => onNodesChange?.([{ id: node.id, type: 'select', selected: true }])}
        >
          Node {node.id}
        </button>
      ))}
      {edges.map((edge) => (
        <button
          key={edge.id}
          type="button"
          onClick={() => onEdgesChange?.([{ id: edge.id, type: 'select', selected: true }])}
        >
          Edge {edge.id}
        </button>
      ))}
      {children}
    </div>
  ),
  ReactFlowProvider: ({ children }: { children: ReactNode }) => children,
  Background: () => null,
  Controls: () => null,
  MiniMap: () => null,
  Handle: () => null,
  Position: { Left: 'left', Right: 'right' },
  MarkerType: { ArrowClosed: 'arrowclosed' },
  useReactFlow: () => ({
    fitView: vi.fn(),
    getViewport: () => ({ x: 10, y: 20, zoom: 1.25 }),
    setViewport: vi.fn(),
  }),
}));

afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
  sessionStorage.clear();
});

it('renders published Enterprise Map, switches to Dependency Explorer, expands/collapses branches, and shows relationship provenance', async () => {
  vi.stubGlobal('matchMedia', () => ({
    matches: true,
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
  }));

  const authNode = {
    objectId: 'obj-auth',
    objectKey: 'SVC-AUTH-TOKEN',
    title: 'Identity Token Service',
    objectTypeKey: 'Service',
    category: 'auth',
    workspaceId: 'ws-core',
    workspaceKey: 'WS-BAMBUCHA-CORE',
    ownerTeam: 'Identity Platform Team',
    classification: 'Internal',
    isReusedAcrossDiagrams: true,
    isReusedViaGrant: true,
    publishedDiagramCount: 2,
    upstreamCount: 2,
    downstreamCount: 0,
    hasMoreUpstream: false,
    hasMoreDownstream: false,
    provenance: [
      {
        diagramId: 'diag-ch',
        diagramTitle: 'Digital Channels Architecture',
        workspaceId: 'ws-core',
        workspaceKey: 'WS-BAMBUCHA-CORE',
        releaseId: 'rel-ch-1',
        releaseVersion: 1,
      },
      {
        diagramId: 'diag-ai',
        diagramTitle: 'Enterprise AI Agent Architecture',
        workspaceId: 'ws-core',
        workspaceKey: 'WS-BAMBUCHA-CORE',
        releaseId: 'rel-ai-1',
        releaseVersion: 1,
      },
    ],
  };

  const bankingNode = {
    objectId: 'obj-banking',
    objectKey: 'APP-DIGITAL-BANKING',
    title: 'Bambucha Digital Banking',
    objectTypeKey: 'Application',
    category: 'api',
    workspaceId: 'ws-core',
    workspaceKey: 'WS-BAMBUCHA-CORE',
    ownerTeam: 'Digital Channels Team',
    classification: 'Internal',
    isReusedAcrossDiagrams: false,
    isReusedViaGrant: false,
    publishedDiagramCount: 1,
    upstreamCount: 0,
    downstreamCount: 2,
    hasMoreUpstream: false,
    hasMoreDownstream: true,
    provenance: [
      {
        diagramId: 'diag-ch',
        diagramTitle: 'Digital Channels Architecture',
        workspaceId: 'ws-core',
        workspaceKey: 'WS-BAMBUCHA-CORE',
        releaseId: 'rel-ch-1',
        releaseVersion: 1,
      },
    ],
  };

  const ledgerNode = {
    objectId: 'obj-ledger',
    objectKey: 'DB-LEDGER-CORE',
    title: 'Core Ledger PostgreSQL Cluster',
    objectTypeKey: 'Database',
    category: 'data',
    workspaceId: 'ws-core',
    workspaceKey: 'WS-BAMBUCHA-CORE',
    ownerTeam: 'Core Data Engineering',
    classification: 'Restricted',
    isReusedAcrossDiagrams: false,
    isReusedViaGrant: false,
    publishedDiagramCount: 1,
    upstreamCount: 1,
    downstreamCount: 0,
    hasMoreUpstream: false,
    hasMoreDownstream: false,
    provenance: [
      {
        diagramId: 'diag-ledger',
        diagramTitle: 'Core Ledger Data Architecture',
        workspaceId: 'ws-core',
        workspaceKey: 'WS-BAMBUCHA-CORE',
        releaseId: 'rel-ledger-1',
        releaseVersion: 1,
      },
    ],
  };

  const relCh = {
    relationshipId: 'rel-001',
    relationshipKey: 'REL-001',
    sourceObjectId: 'obj-banking',
    targetObjectId: 'obj-auth',
    relationshipTypeKey: 'DEPENDS_ON',
    relationshipTypeName: 'Depends On',
    category: 'api',
    protocol: 'OIDC-HTTPS',
    channelOrPort: '443',
    criticality: 'High',
    style: 'animated',
    provenance: [
      {
        diagramId: 'diag-ch',
        diagramTitle: 'Digital Channels Architecture',
        workspaceId: 'ws-core',
        workspaceKey: 'WS-BAMBUCHA-CORE',
        releaseId: 'rel-ch-1',
        releaseVersion: 1,
        publishedAtUtc: '2026-12-22T12:00:00Z',
      },
    ],
  };

  const relLedger = {
    relationshipId: 'rel-004',
    relationshipKey: 'REL-004',
    sourceObjectId: 'obj-banking',
    targetObjectId: 'obj-ledger',
    relationshipTypeKey: 'READS_WRITES',
    relationshipTypeName: 'Reads / Writes',
    category: 'data',
    protocol: 'PostgreSQL-TLS',
    channelOrPort: '5432',
    criticality: 'Critical',
    style: 'solid',
    provenance: [
      {
        diagramId: 'diag-ledger',
        diagramTitle: 'Core Ledger Data Architecture',
        workspaceId: 'ws-core',
        workspaceKey: 'WS-BAMBUCHA-CORE',
        releaseId: 'rel-ledger-1',
        releaseVersion: 1,
        publishedAtUtc: '2026-12-22T12:00:00Z',
      },
    ],
  };

  const json = (value: unknown) => new Response(JSON.stringify(value), { status: 200 });
  vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
    const url = String(input);
    if (url.endsWith('/dev/identities')) {
      return json([{ userId: 'editor-core', displayName: 'Maya Petrosyan' }]);
    }
    if (url.endsWith('/workspaces')) {
      return json([{ id: 'ws-core', name: 'Bambuchabank Core Platform', callerRole: 'Editor' }]);
    }
    if (url.endsWith('/relationship-types')) {
      return json([{ id: 'rt-1', key: 'DEPENDS_ON', name: 'Depends On' }]);
    }
    if (url.includes('/enterprise-map/dependencies/obj-banking')) {
      return json({
        mode: 'ArchitectureMode',
        nodes: [{ ...bankingNode, hasMoreDownstream: false }, ledgerNode],
        edges: [relLedger],
        truncated: false,
        appliedBounds: { maxNodes: 100, maxDepth: 1, direction: 'downstream' },
      });
    }
    if (url.includes('/enterprise-map/dependencies/obj-auth')) {
      return json({
        mode: 'ArchitectureMode',
        nodes: [authNode, bankingNode],
        edges: [relCh],
        truncated: false,
        appliedBounds: { maxNodes: 100, maxDepth: 1, direction: 'upstream' },
      });
    }
    if (url.includes('/enterprise-map')) {
      return json({
        mode: 'ArchitectureMode',
        nodes: [authNode, bankingNode],
        edges: [relCh],
        truncated: false,
        appliedBounds: { maxNodes: 150, maxDepth: 0, direction: 'both' },
      });
    }
    return json([]);
  });

  render(<EnterpriseMap />);

  // Skip link, main landmark, Architecture Mode, reduced motion, and zero Healthy badges.
  expect(screen.getByRole('link', { name: 'Skip to enterprise map' })).toHaveAttribute(
    'href',
    '#enterprise-map-content',
  );
  expect(await screen.findByTestId('emap-canvas')).toHaveAttribute('data-nodes', '2');
  expect(screen.getByRole('main')).toHaveAttribute('id', 'enterprise-map-content');
  expect(screen.getByRole('button', { name: 'Animate logical flows' })).toHaveAttribute(
    'aria-pressed',
    'false',
  );
  expect(screen.queryByText(/healthy/i)).not.toBeInTheDocument();

  // Select edge via keyboard/select change and verify provenance inspector displays source diagram and release.
  fireEvent.click(screen.getByRole('button', { name: 'Edge rel-001' }));
  const edgePanel = await screen.findByTestId('emap-edge-inspector');
  expect(edgePanel).toHaveTextContent('Digital Channels Architecture');
  expect(edgePanel).toHaveTextContent('Release 1');
  expect(edgePanel).toHaveTextContent('OIDC-HTTPS');

  // Select canonical node and enter Dependency Explorer.
  fireEvent.click(screen.getByRole('button', { name: 'Node obj-auth' }));
  expect(await screen.findByTestId('emap-node-inspector')).toHaveTextContent('SVC-AUTH-TOKEN');
  fireEvent.click(screen.getByRole('button', { name: 'Explore dependencies' }));
  expect(await screen.findByTestId('dependency-explorer-bar')).toHaveTextContent('Identity Token Service');

  // Select Bambucha Digital Banking and expand downstream branch -> adds DB-LEDGER-CORE, then collapse removes it.
  fireEvent.click(screen.getByRole('button', { name: 'Node obj-banking' }));
  fireEvent.click(await screen.findByRole('button', { name: '+ Expand downstream' }));
  await waitFor(() => expect(screen.getByTestId('emap-canvas')).toHaveAttribute('data-nodes', '3'));
  fireEvent.click(await screen.findByRole('button', { name: '− Collapse branch' }));
  await waitFor(() => expect(screen.getByTestId('emap-canvas')).toHaveAttribute('data-nodes', '2'));
});
