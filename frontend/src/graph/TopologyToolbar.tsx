import { memo } from 'react';
import { useLocale } from '../i18n/locales';

interface TopologyToolbarProps {
  findTerm: string;
  onFindChange: (value: string) => void;
  matchCount: number;
  activeMatchIndex: number;
  onNextMatch: () => void;
  motion: boolean;
  onToggleMotion: () => void;
  onZoomIn: () => void;
  onZoomOut: () => void;
  onFitView: () => void;
  animateLabel?: string;
}

export const TopologyToolbar = memo(function TopologyToolbar({
  findTerm,
  onFindChange,
  matchCount,
  activeMatchIndex,
  onNextMatch,
  motion,
  onToggleMotion,
  onZoomIn,
  onZoomOut,
  onFitView,
  animateLabel,
}: TopologyToolbarProps) {
  const { messages } = useLocale();
  const s = messages.shell;
  const trimmed = findTerm.trim();

  return (
    <div className="ash-topo-tools" data-testid="topology-toolbar">
      <div className="ash-find-box">
        <input
          type="search"
          value={findTerm}
          onChange={(e) => onFindChange(e.target.value)}
          onKeyDown={(e) => {
            if (e.key === 'Enter' && matchCount > 0) {
              e.preventDefault();
              onNextMatch();
            }
          }}
          placeholder={s.findOnDiagram}
          aria-label={s.findOnDiagram}
          data-testid="find-on-diagram"
        />
        {trimmed && (
          <button
            type="button"
            className="ash-find-step"
            disabled={matchCount === 0}
            onClick={onNextMatch}
            title={s.locateNextMatch}
            data-testid="find-next-match"
          >
            {matchCount > 0 ? `${activeMatchIndex + 1}/${matchCount}` : '0'}
          </button>
        )}
      </div>
      <div className="ash-zoom-group">
        <button type="button" onClick={onZoomOut} aria-label={s.zoomOut} title={s.zoomOut}>
          −
        </button>
        <button type="button" onClick={onZoomIn} aria-label={s.zoomIn} title={s.zoomIn}>
          +
        </button>
        <button type="button" onClick={onFitView} aria-label={s.fitView} title={s.fitView}>
          {s.fitView}
        </button>
      </div>
      <button
        type="button"
        aria-pressed={motion}
        onClick={onToggleMotion}
        data-testid="flow-motion-toggle"
        className={motion ? 'ash-flow-active-btn' : ''}
      >
        {animateLabel ?? (motion ? s.flowOn : s.flowOff)}
      </button>
    </div>
  );
});
