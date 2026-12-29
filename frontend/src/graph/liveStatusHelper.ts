import type { ObjectLiveStatusDto } from '../api/types';
import type { TranslationCatalog } from '../i18n/translations/en';

export function getLiveStatusLabel(status: string, tl: TranslationCatalog['liveStatus']): string {
  switch (status.toLowerCase()) {
    case 'operational':
      return tl.statusOperational;
    case 'degraded':
      return tl.statusDegraded;
    case 'unavailable':
      return tl.statusUnavailable;
    case 'maintenance':
      return tl.statusMaintenance;
    case 'unknown':
      return tl.statusUnknown;
    default:
      return tl.statusUnmonitored;
  }
}

export function getLiveStatusToneClass(status: string): string {
  switch (status.toLowerCase()) {
    case 'operational':
      return 'ash-live-operational';
    case 'degraded':
      return 'ash-live-degraded';
    case 'unavailable':
      return 'ash-live-unavailable';
    case 'maintenance':
      return 'ash-live-maintenance';
    case 'unknown':
      return 'ash-live-unknown';
    default:
      return 'ash-live-unmonitored';
  }
}

export function buildLiveStatusTooltip(
  item: ObjectLiveStatusDto,
  tl: TranslationCatalog['liveStatus'],
): string {
  const parts = [`${getLiveStatusLabel(item.normalizedStatus, tl)} (${item.sourceName})`];
  if (item.observedAtUtc) {
    parts.push(`${tl.observedAtLabel}: ${new Date(item.observedAtUtc).toLocaleTimeString()}`);
  }
  if (item.ageSeconds !== null && item.freshnessTtlSeconds !== null) {
    parts.push(`${item.ageSeconds}s / ${item.freshnessTtlSeconds}s TTL`);
  }
  if (item.reason) {
    parts.push(item.reason);
  }
  return parts.join(' · ');
}
