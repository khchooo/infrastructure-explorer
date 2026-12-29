import type { Viewport } from '@xyflow/react';

export interface GraphReturnState {
  route: '/diagram' | '/builder' | '/enterprise-map' | '/dependency-explorer' | '/object-detail';
  user: string;
  diagramId?: string;
  releaseId?: string;
  selectedObjectId?: string;
  selectedEdgeId?: string;
  viewport?: Viewport | null;
  flowFilter?: string;
  findTerm?: string;
  inspectorOpen?: boolean;
  mode?: string;
  focusObjectId?: string;
  direction?: 'both' | 'upstream' | 'downstream';
  depth?: number;
  relationshipType?: string;
}

const NAV_STATE_PREFIX = 'ie:nav-state:';

export function saveGraphReturnState(state: GraphReturnState): string {
  const token =
    typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function'
      ? crypto.randomUUID().slice(0, 12)
      : String(Date.now());
  try {
    sessionStorage.setItem(`${NAV_STATE_PREFIX}${token}`, JSON.stringify(state));
  } catch {
    // Ignore storage unavailability in restricted contexts.
  }
  return token;
}

export function readGraphReturnState(token: string | null | undefined): GraphReturnState | null {
  if (!token) return null;
  try {
    const raw = sessionStorage.getItem(`${NAV_STATE_PREFIX}${token}`);
    if (!raw) return null;
    return JSON.parse(raw) as GraphReturnState;
  } catch {
    return null;
  }
}

export function clearGraphReturnStates(): void {
  try {
    for (let i = sessionStorage.length - 1; i >= 0; i--) {
      const key = sessionStorage.key(i);
      if (key?.startsWith(NAV_STATE_PREFIX)) {
        sessionStorage.removeItem(key);
      }
    }
  } catch {
    // Ignore storage unavailability in restricted contexts.
  }
}

export function buildReturnHref(token: string, state: GraphReturnState): string {
  const qs = new URLSearchParams();
  qs.set('restore', token);
  if (state.user) qs.set('user', state.user);
  if (state.diagramId) {
    qs.set(state.route === '/diagram' ? 'id' : 'diagram', state.diagramId);
  }
  if (state.releaseId) qs.set('release', state.releaseId);
  if (state.mode) qs.set('mode', state.mode);
  if (state.focusObjectId) qs.set('focus', state.focusObjectId);
  return `${state.route}?${qs.toString()}`;
}
