import { describe, expect, it, vi } from 'vitest';
import { safeUuid } from './safeUuid';

const UUID_V4_RE = /^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

describe('safeUuid', () => {
  it('generates valid RFC 4122 v4 UUIDs in secure contexts', () => {
    const a = safeUuid();
    const b = safeUuid();
    expect(a).toMatch(UUID_V4_RE);
    expect(b).toMatch(UUID_V4_RE);
    expect(a).not.toBe(b);
  });

  it('falls back cleanly when crypto.randomUUID is unavailable (plain HTTP LAN)', () => {
    const origCrypto = globalThis.crypto;
    vi.stubGlobal('crypto', {
      getRandomValues: (arr: Uint8Array<ArrayBuffer>) => origCrypto.getRandomValues(arr),
    });
    try {
      const a = safeUuid();
      const b = safeUuid();
      expect(a).toMatch(UUID_V4_RE);
      expect(b).toMatch(UUID_V4_RE);
      expect(a).not.toBe(b);
    } finally {
      vi.unstubAllGlobals();
    }
  });
});
