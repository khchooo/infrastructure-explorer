import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import type { ReactNode } from 'react';
import { afterEach, expect, it, vi } from 'vitest';
import Builder from './Builder';

vi.mock('@xyflow/react', () => ({
  ReactFlow: ({ nodes, children }: { nodes: { id: string }[]; children: ReactNode }) => (
    <div data-testid="canvas" data-count={nodes.length}>
      {children}
    </div>
  ),
  ReactFlowProvider: ({ children }: { children: ReactNode }) => children,
  Background: () => null,
  Controls: () => null,
  MiniMap: () => null,
  MarkerType: { ArrowClosed: 'arrowclosed' },
  useReactFlow: () => ({ screenToFlowPosition: vi.fn(), fitView: vi.fn() }),
}));

afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

it('adds a canonical reference with the keyboard-accessible control and saves only placement data', async () => {
  vi.stubGlobal('matchMedia', () => ({
    matches: true,
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
  }));
  const object = {
    id: 'synthetic-object',
    objectKey: 'SVC-SYNTHETIC',
    title: 'Synthetic service',
    category: 'api',
  };
  const empty = { version: 1, state: 'Draft', graph: { nodes: [], edges: [] }, canApprove: false };
  const json = (value: unknown) => new Response(JSON.stringify(value), { status: 200 });
  const fetch = vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, options) => {
    const path = String(input);
    if (path.endsWith('/dev/identities'))
      return json([{ userId: 'editor-core', displayName: 'Synthetic editor' }]);
    if (path.endsWith('/workspaces'))
      return json([{ id: 'synthetic-workspace', name: 'Synthetic workspace', callerRole: 'Editor' }]);
    if (path.includes('/objects/')) return json({ object, description: 'Synthetic catalog details' });
    if (path.includes('/objects')) return json([object]);
    if (path.endsWith('/diagrams'))
      return json([
        {
          id: 'synthetic-diagram',
          workspaceId: 'synthetic-workspace',
          title: 'Synthetic diagram',
          canEdit: true,
        },
      ]);
    if (path.endsWith('/draft')) {
      return options?.method === 'PUT'
        ? json({
            ...empty,
            version: 2,
            graph: {
              nodes: [
                {
                  objectId: object.id,
                  x: 40,
                  y: 50,
                  key: object.objectKey,
                  title: object.title,
                  category: object.category,
                },
              ],
              edges: [],
            },
          })
        : json(empty);
    }
    return json([]);
  });

  render(<Builder />);
  await screen.findByRole('option', { name: 'Synthetic diagram' });
  fireEvent.change(screen.getByLabelText('Diagram', { selector: 'select' }), {
    target: { value: 'synthetic-diagram' },
  });
  const place = await screen.findByRole('button', { name: 'Add to diagram Synthetic service' });
  fireEvent.click(place);
  expect(screen.getByRole('button', { name: 'Animate logical flows' })).toHaveAttribute(
    'aria-pressed',
    'false',
  );
  expect(screen.getByTestId('canvas')).toHaveAttribute('data-count', '1');
  fireEvent.click(screen.getByRole('button', { name: 'Save draft' }));
  await waitFor(() => expect(screen.getByRole('status')).toHaveTextContent('Draft saved.'));
  const write = fetch.mock.calls.find(([, options]) => options?.method === 'PUT');
  expect(JSON.parse(String(write?.[1]?.body))).toEqual({
    version: 1,
    draft: { placements: [{ objectId: object.id, x: 40, y: 50 }], links: [] },
  });
});
