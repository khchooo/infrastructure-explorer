import type { ThemeMode } from '../theme';

export type FlowCategoryKey =
  'access' | 'api' | 'data' | 'storage' | 'auth' | 'backup' | 'monitoring' | 'events' | 'replication';

export interface FlowCategoryMeta {
  key: FlowCategoryKey;
  lightColor: string;
  darkColor: string;
  markerId: string;
}

export const FLOW_CATEGORIES: readonly FlowCategoryMeta[] = [
  { key: 'access', lightColor: '#0A64C8', darkColor: '#60A5FA', markerId: 'ash-arr-access' },
  { key: 'api', lightColor: '#0050A1', darkColor: '#7DD3FC', markerId: 'ash-arr-api' },
  { key: 'data', lightColor: '#A15C0B', darkColor: '#FBBF24', markerId: 'ash-arr-data' },
  { key: 'storage', lightColor: '#0F766E', darkColor: '#2DD4BF', markerId: 'ash-arr-storage' },
  { key: 'auth', lightColor: '#6145A3', darkColor: '#C084FC', markerId: 'ash-arr-auth' },
  { key: 'backup', lightColor: '#B45309', darkColor: '#FDBA74', markerId: 'ash-arr-backup' },
  { key: 'monitoring', lightColor: '#475569', darkColor: '#94A3B8', markerId: 'ash-arr-monitoring' },
  { key: 'events', lightColor: '#894D86', darkColor: '#E879F9', markerId: 'ash-arr-events' },
  { key: 'replication', lightColor: '#1D4ED8', darkColor: '#93C5FD', markerId: 'ash-arr-replication' },
] as const;

const FLOW_MAP = new Map<string, FlowCategoryMeta>(FLOW_CATEGORIES.map((c) => [c.key, c]));

export function normalizeFlowCategory(
  rawCategory?: string | null,
  rawType?: string | null,
  rawProtocol?: string | null,
): FlowCategoryKey {
  const cat = (rawCategory ?? '').trim().toLowerCase();
  if (FLOW_MAP.has(cat)) return cat as FlowCategoryKey;

  const type = (rawType ?? '').trim().toLowerCase();
  const proto = (rawProtocol ?? '').trim().toLowerCase();
  if (type.includes('backup') || type.includes('backs up') || proto.includes('s3')) return 'backup';
  if (type.includes('replicat') || proto.includes('fc-ip')) return 'replication';
  if (type.includes('storage') || type.includes('file') || proto.includes('nfs') || proto.includes('nvme'))
    return 'storage';
  if (type.includes('telemetry') || type.includes('monitor') || proto.includes('otlp')) return 'monitoring';
  if (type.includes('auth') || proto.includes('oidc') || proto.includes('ldap')) return 'auth';
  if (type.includes('route') || type.includes('ingress') || type.includes('network')) return 'access';
  if (type.includes('event') || type.includes('publish') || proto.includes('amqp') || proto.includes('kafka'))
    return 'events';
  if (type.includes('read') || type.includes('write') || proto.includes('postgres') || proto.includes('sql'))
    return 'data';
  return 'api';
}

export function getFlowCategoryMeta(category: string): FlowCategoryMeta {
  return FLOW_MAP.get(category) ?? FLOW_CATEGORIES[1];
}

export function getFlowStrokeColor(category: string, theme: ThemeMode): string {
  const meta = getFlowCategoryMeta(category);
  return theme === 'dark' ? meta.darkColor : meta.lightColor;
}

export function getNodeAccentColor(category: string, theme: ThemeMode): string {
  return getFlowStrokeColor(normalizeFlowCategory(category), theme);
}
