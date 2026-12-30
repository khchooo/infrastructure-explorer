export interface AuthConfigDto {
  authMode: 'OIDC' | 'SyntheticDevAuth';
  syntheticDevAuthEnabled: boolean;
  oidcConfigured: boolean;
  oidcAuthority: string | null;
  oidcAudience: string | null;
}

const TOKEN_STORAGE_KEY = 'ie:oidc-access-token';
let inMemoryToken: string | null = null;

function readStorage(): string | null {
  try {
    if (typeof sessionStorage !== 'undefined') {
      return sessionStorage.getItem(TOKEN_STORAGE_KEY);
    }
  } catch {
    // Ignore restricted storage environments.
  }
  return null;
}

export function getAccessToken(): string | null {
  if (inMemoryToken) return inMemoryToken;
  const stored = readStorage();
  if (stored) {
    inMemoryToken = stored;
    return stored;
  }
  return null;
}

export function setAccessToken(token: string): void {
  const cleaned = token.trim();
  if (!cleaned) {
    clearAccessToken();
    return;
  }
  inMemoryToken = cleaned;
  try {
    if (typeof sessionStorage !== 'undefined') {
      sessionStorage.setItem(TOKEN_STORAGE_KEY, cleaned);
    }
  } catch {
    // Ignore restricted storage environments.
  }
}

export function clearAccessToken(): void {
  inMemoryToken = null;
  try {
    if (typeof sessionStorage !== 'undefined') {
      sessionStorage.removeItem(TOKEN_STORAGE_KEY);
    }
  } catch {
    // Ignore restricted storage environments.
  }
}
