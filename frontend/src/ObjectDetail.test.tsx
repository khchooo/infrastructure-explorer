import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import type { ReactNode } from 'react';
import { afterEach, expect, it, vi } from 'vitest';
import ObjectDetail from './ObjectDetail';
import { setActiveLocale } from './i18n/locales';
import { hyCatalog } from './i18n/translations/hy';
import { ruCatalog } from './i18n/translations/ru';

vi.mock('@xyflow/react', () => ({
  ReactFlow: ({
    nodes,
    edges,
    onNodesChange,
    children,
  }: {
    nodes: { id: string; data?: { objectKey?: string; title?: string } }[];
    edges: { id: string }[];
    onNodesChange?: (changes: { id: string; type: string; selected?: boolean }[]) => void;
    children: ReactNode;
  }) => (
    <div data-testid="odetail-canvas" data-nodes={nodes.length} data-edges={edges.length}>
      {nodes.map((node) => (
        <button
          key={node.id}
          type="button"
          onClick={() => onNodesChange?.([{ id: node.id, type: 'select', selected: true }])}
        >
          {node.data?.objectKey ?? node.id}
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
    getViewport: () => ({ x: 12, y: 24, zoom: 1.1 }),
    setViewport: vi.fn(),
  }),
}));

afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
  try {
    globalThis.localStorage?.clear?.();
  } catch {
    // Ignore restricted/absent localStorage in Node 26 test runners.
  }
  setActiveLocale('en');
});

it('renders scoped direct children only, drills down recursively with Back state restore, shows External Dependencies and APIs, and switches EN/HY/RU live', async () => {
  vi.stubGlobal('matchMedia', () => ({
    matches: true,
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
  }));

  const aiAgentId = '22222222-2222-2222-2222-222222222204';
  const orchId = '22222222-2222-2222-2222-222222222212';
  const gwId = '22222222-2222-2222-2222-222222222211';
  const routerId = '22222222-2222-2222-2222-222222222217';

  const aiDetail = {
    object: {
      id: aiAgentId,
      objectKey: 'APP-AI-AGENT',
      title: 'Enterprise AI Agent Gateway',
      objectTypeId: 't-app',
      objectTypeKey: 'Application',
      objectTypeName: 'Application',
      category: 'api',
      workspaceId: 'ws-core',
      workspaceKey: 'WS-BAMBUCHA-CORE',
      parentObjectId: null,
      ownerTeam: 'AI Platform Team',
      lifecycleStatus: 'Active',
      classification: 'Internal',
      isReusedViaGrant: false,
      rowVersion: 1,
    },
    description: 'Synthetic Enterprise AI Agent product.',
    attributes: {},
    canEdit: true,
    parentChain: [],
    internalChildren: [
      {
        id: gwId,
        objectKey: 'GW-AI-API',
        title: 'AI Agent API Gateway',
        objectTypeKey: 'Gateway',
        category: 'access',
        classification: 'Internal',
        ownerTeam: 'AI Platform Team',
        directChildCount: 0,
        providedApiCount: 1,
      },
      {
        id: orchId,
        objectKey: 'SVC-AI-ORCHESTRATOR',
        title: 'AI Workflow Orchestrator',
        objectTypeKey: 'Service',
        category: 'api',
        classification: 'Internal',
        ownerTeam: 'AI Platform Team',
        directChildCount: 1,
        providedApiCount: 0,
      },
    ],
    internalEdges: [
      {
        relationshipId: 'rel-ai-1',
        relationshipKey: 'REL-AI-001',
        sourceObjectId: gwId,
        targetObjectId: orchId,
        relationshipTypeKey: 'CALLS_API',
        relationshipTypeName: 'Calls API',
        category: 'api',
        protocol: 'gRPC',
        criticality: 'High',
      },
    ],
    externalUpstream: [
      {
        relationshipId: 'rel-ext-up',
        relationshipKey: 'REL-AI-009',
        counterpartyId: 'obj-banking',
        counterpartyKey: 'APP-DIGITAL-BANKING',
        counterpartyTitle: 'Bambucha Digital Banking',
        counterpartyCategory: 'api',
        relationshipTypeKey: 'CALLS_API',
        relationshipTypeName: 'Calls API',
        protocol: 'HTTPS',
        criticality: 'High',
        direction: 'upstream',
      },
    ],
    externalDownstream: [
      {
        relationshipId: 'rel-ext-down',
        relationshipKey: 'REL-004',
        counterpartyId: 'obj-auth',
        counterpartyKey: 'SVC-AUTH-TOKEN',
        counterpartyTitle: 'Identity Token Service',
        counterpartyCategory: 'auth',
        relationshipTypeKey: 'AUTHENTICATES_VIA',
        relationshipTypeName: 'Authenticates Via',
        protocol: 'OIDC',
        criticality: 'Critical',
        direction: 'downstream',
      },
    ],
    providedApis: [
      {
        id: 'api-ai-1',
        apiKey: 'API-AI-ASSISTANT',
        name: 'Enterprise AI Assistant Chat API',
        protocol: 'REST',
        contractVersion: 'v1.0',
        endpointPattern: '/api/v1/ai/assistant/chat',
        authScheme: 'OIDC Bearer',
        description: 'Synthetic chat endpoint.',
        ownerTeam: 'AI Platform Team',
        classification: 'Internal',
        providerObjectId: aiAgentId,
        providerObjectKey: 'APP-AI-AGENT',
        providerObjectTitle: 'Enterprise AI Agent Gateway',
        consumers: [
          {
            objectId: 'obj-banking',
            objectKey: 'APP-DIGITAL-BANKING',
            title: 'Bambucha Digital Banking',
            usagePurpose: 'Digital banking assistant chat',
          },
        ],
      },
    ],
    consumedApis: [
      {
        id: 'api-oidc-1',
        apiKey: 'API-OIDC-TOKEN',
        name: 'OIDC Token Introspection API',
        protocol: 'OIDC',
        contractVersion: 'v2.0',
        endpointPattern: '/oauth2/v2/introspect',
        authScheme: 'mTLS',
        description: 'Synthetic OIDC introspection.',
        ownerTeam: 'Identity Platform Team',
        classification: 'Internal',
        providerObjectId: 'obj-auth',
        providerObjectKey: 'SVC-AUTH-TOKEN',
        providerObjectTitle: 'Identity Token Service',
        consumers: [],
      },
    ],
    publishedDiagrams: [],
    sensitiveFieldsRedacted: false,
    sensitiveDetails: null,
  };

  const orchDetail = {
    ...aiDetail,
    object: {
      ...aiDetail.object,
      id: orchId,
      objectKey: 'SVC-AI-ORCHESTRATOR',
      title: 'AI Workflow Orchestrator',
      parentObjectId: aiAgentId,
    },
    parentChain: [{ id: aiAgentId, objectKey: 'APP-AI-AGENT', title: 'Enterprise AI Agent Gateway' }],
    internalChildren: [
      {
        id: routerId,
        objectKey: 'SVC-AI-TOOL-ROUTER',
        title: 'AI Tool Invocation Router',
        objectTypeKey: 'Service',
        category: 'api',
        classification: 'Internal',
        ownerTeam: 'AI Platform Team',
        directChildCount: 0,
        providedApiCount: 0,
      },
    ],
    internalEdges: [],
    externalUpstream: [],
    externalDownstream: [],
    providedApis: [],
    consumedApis: [],
  };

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
        return ok([
          {
            userId: 'editor-core',
            displayName: 'Core Architect',
            title: 'Core Architect',
            maxClassification: 'Restricted',
            canRevealSensitive: true,
            workspaceScopes: ['WS-BAMBUCHA-CORE:Editor'],
          },
        ]);
      }
      if (url.includes('/api/v1/objects?') || url.endsWith('/api/v1/objects')) {
        return ok([aiDetail.object, orchDetail.object]);
      }
      if (url.includes(`/api/v1/objects/${aiAgentId}/scoped-detail`)) {
        return ok(aiDetail);
      }
      if (url.includes(`/api/v1/objects/${orchId}/scoped-detail`)) {
        return ok(orchDetail);
      }
      return new Response(JSON.stringify({ detail: `Unhandled ${url}` }), { status: 404 });
    }),
  );

  render(<ObjectDetail />);

  // Initial scoped internal view shows only direct children of APP-AI-AGENT.
  await waitFor(() => expect(screen.getByTestId('odetail-canvas').getAttribute('data-nodes')).toBe('2'));
  expect(screen.queryByText('SVC-AI-TOOL-ROUTER')).toBeNull();
  expect(screen.queryByText('APP-DIGITAL-BANKING')).toBeNull();

  // Switch to External Dependencies tab (separate from internal diagram).
  fireEvent.click(screen.getByTestId('tab-dependencies'));
  expect(screen.getByText('Bambucha Digital Banking')).toBeTruthy();
  expect(screen.getByText('Identity Token Service')).toBeTruthy();

  // Switch to APIs tab and verify provided + consumed APIs.
  fireEvent.click(screen.getByTestId('tab-apis'));
  expect(screen.getByTestId('provided-api-API-AI-ASSISTANT')).toBeTruthy();
  expect(screen.getByTestId('consumed-api-API-OIDC-TOKEN')).toBeTruthy();

  // Return to Internal Services, select SVC-AI-ORCHESTRATOR, and drill down recursively.
  fireEvent.click(screen.getByTestId('tab-internal'));
  fireEvent.click(screen.getByText('SVC-AI-ORCHESTRATOR'));
  fireEvent.click(screen.getByTestId('drill-into-child-btn'));

  await waitFor(() => expect(screen.getByText('SVC-AI-TOOL-ROUTER')).toBeTruthy());
  expect(screen.getByTestId('drill-back-btn')).toBeTruthy();

  // Drill back restores APP-AI-AGENT.
  fireEvent.click(screen.getByTestId('drill-back-btn'));
  await waitFor(() => expect(screen.getByTestId('odetail-canvas').getAttribute('data-nodes')).toBe('2'));

  // Switch language live: EN -> HY (Armenian) -> RU (Russian).
  fireEvent.click(screen.getByTestId('locale-hy'));
  expect(screen.getByRole('heading', { level: 1 }).textContent).toBe(hyCatalog.detail.title);

  fireEvent.click(screen.getByTestId('locale-ru'));
  expect(screen.getByRole('heading', { level: 1 }).textContent).toBe(ruCatalog.detail.title);
});
