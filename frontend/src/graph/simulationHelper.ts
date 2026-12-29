import type { TranslationCatalog } from '../i18n/translations/en';

export function getSimStateLabel(state: string | undefined, messages: TranslationCatalog): string {
  const ts = messages.simulation;
  switch (state) {
    case 'DirectlyFailed':
      return ts.stateDirectlyFailed;
    case 'Unavailable':
      return ts.stateUnavailable;
    case 'RedundancyDegraded':
      return ts.stateRedundancyDegraded;
    case 'OptionalDegraded':
      return ts.stateOptionalDegraded;
    case 'Unknown':
      return ts.stateUnknown;
    default:
      return ts.stateAssumedAvailable;
  }
}

export function getSimStateToneClass(state: string | undefined): string {
  switch (state) {
    case 'DirectlyFailed':
      return 'ash-sim-directlyfailed';
    case 'Unavailable':
      return 'ash-sim-unavailable';
    case 'RedundancyDegraded':
      return 'ash-sim-redundancydegraded';
    case 'OptionalDegraded':
      return 'ash-sim-optionaldegraded';
    case 'Unknown':
      return 'ash-sim-unknown';
    default:
      return 'ash-sim-assumedavailable';
  }
}
