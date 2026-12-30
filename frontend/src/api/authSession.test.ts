import { afterEach, describe, expect, it, vi } from 'vitest';
import { clearAccessToken, getAccessToken, setAccessToken } from './authSession';
import { catalogApi, request } from './client';

describe('production frontend Bearer/OIDC auth client', () => {
  afterEach(() => {
    clearAccessToken();
    vi.restoreAllMocks();
  });

  it('sends Authorization Bearer token and omits X-Dev-User when production token is set', async () => {
    setAccessToken('eyJ.synthetic.jwt');
    const fetchMock = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValue(new Response(JSON.stringify({ ok: true }), { status: 200 }));

    await request('/api/v1/workspaces', 'editor-core');

    const [, init] = fetchMock.mock.calls[0];
    const headers = init?.headers as Record<string, string>;
    expect(headers.Authorization).toBe('Bearer eyJ.synthetic.jwt');
    expect(headers['X-Dev-User']).toBeUndefined();
  });

  it('clears stale Bearer token on HTTP 401', async () => {
    setAccessToken('eyJ.expired.jwt');
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify({ code: 'OIDC_TOKEN_INVALID', message: 'Expired' }), { status: 401 }),
    );

    await expect(request('/api/v1/workspaces', null)).rejects.toThrow('Expired');
    expect(getAccessToken()).toBeNull();
  });

  it('falls back to /api/v1/me when /api/v1/dev/identities returns 404 (production OIDC mode)', async () => {
    vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
      const path = String(input);
      if (path === '/api/v1/dev/identities') {
        return new Response(JSON.stringify({ code: 'NOT_FOUND', message: 'Disabled' }), { status: 404 });
      }
      if (path === '/api/v1/me') {
        return new Response(
          JSON.stringify({
            userId: 'oidc-alice',
            displayName: 'Alice OIDC',
            title: 'Architect',
            canRevealSensitive: false,
            workspaceGrants: [],
            authScheme: 'OIDC',
          }),
          { status: 200 },
        );
      }
      return new Response('{}', { status: 404 });
    });

    const identities = await catalogApi.listDevIdentities();
    expect(identities).toHaveLength(1);
    expect(identities[0].userId).toBe('oidc-alice');
    expect(identities[0].authScheme).toBe('OIDC');
  });
});
