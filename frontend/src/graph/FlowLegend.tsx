import { memo } from 'react';
import { useLocale } from '../i18n/locales';
import { useTheme } from '../theme';
import { FLOW_CATEGORIES, type FlowCategoryKey, getFlowStrokeColor } from './flowCategories';

interface FlowLegendProps {
  availableCategories?: string[];
  categoryCounts?: Record<string, number>;
  activeCategory: string;
  onSelectCategory: (category: string) => void;
}

export const FlowLegend = memo(function FlowLegend({
  availableCategories,
  categoryCounts,
  activeCategory,
  onSelectCategory,
}: FlowLegendProps) {
  const { messages } = useLocale();
  const { theme } = useTheme();
  const s = messages.shell;

  const labelFor = (key: FlowCategoryKey): string => {
    switch (key) {
      case 'access':
        return s.flowAccess;
      case 'api':
        return s.flowApi;
      case 'data':
        return s.flowData;
      case 'storage':
        return s.flowStorage;
      case 'auth':
        return s.flowAuth;
      case 'backup':
        return s.flowBackup;
      case 'monitoring':
        return s.flowMonitoring;
      case 'events':
        return s.flowEvents;
      case 'replication':
        return s.flowReplication;
    }
  };

  const visibleCategories =
    availableCategories && availableCategories.length > 0
      ? FLOW_CATEGORIES.filter((cat) => availableCategories.includes(cat.key))
      : FLOW_CATEGORIES.slice(0, 5);

  return (
    <fieldset className="ash-flow-chips" aria-label={s.trafficFlows} data-testid="flow-legend">
      {visibleCategories.map((cat) => {
        const isSelected = activeCategory === cat.key;
        const isDimmed = Boolean(activeCategory) && !isSelected;
        const count = categoryCounts?.[cat.key];
        const color = getFlowStrokeColor(cat.key, theme);
        return (
          <button
            key={cat.key}
            type="button"
            className={`ash-flow-chip${isDimmed ? ' is-dimmed' : ''}`}
            data-testid={`flow-chip-${cat.key}`}
            aria-pressed={isSelected || !activeCategory}
            onClick={() => onSelectCategory(isSelected ? '' : cat.key)}
          >
            <span className="ash-flow-swatch" style={{ background: color }} aria-hidden="true" />
            <span>{labelFor(cat.key)}</span>
            {typeof count === 'number' && <span className="ash-flow-count">{count}</span>}
          </button>
        );
      })}
      {activeCategory && (
        <button
          type="button"
          className="ash-flow-chip ash-flow-reset"
          data-testid="flow-show-all"
          onClick={() => onSelectCategory('')}
        >
          {s.showAllFlows}
        </button>
      )}
    </fieldset>
  );
});
