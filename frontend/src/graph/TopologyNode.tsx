import { Handle, type Node, type NodeProps, Position } from '@xyflow/react';
import { memo } from 'react';
import type { ThemeMode } from '../theme';
import { getNodeAccentColor } from './flowCategories';
import { TopologyIcon } from './TopologyIcons';

export interface TopologyNodeData extends Record<string, unknown> {
  title: string;
  objectKey: string;
  objectTypeKey?: string;
  category: string;
  modeLabel?: string;
  isFocused?: boolean;
  isReusedViaGrant?: boolean;
  findState?: 'none' | 'match' | 'dimmed';
  badges?: string[];
  debtCount?: number;
  debtSeverity?: string;
  debtStale?: boolean;
  debtLabel?: string;
  liveStatus?: string;
  liveStatusLabel?: string;
  liveStatusStale?: boolean;
  liveStatusTooltip?: string;
  simState?: string;
  simStateLabel?: string;
  simTooltip?: string;
  theme?: ThemeMode;
}

export type TopologyNodeType = Node<TopologyNodeData, 'topology'>;

export const TopologyNode = memo(function TopologyNode({ data, selected }: NodeProps<TopologyNodeType>) {
  const theme: ThemeMode = data.theme ?? 'light';
  const accent = getNodeAccentColor(data.category, theme);
  const findState = data.findState ?? 'none';
  const debtTone = data.debtSeverity ? `ash-sev-${data.debtSeverity.toLowerCase()}` : 'ash-sev-medium';
  const liveTone = data.liveStatus ? `ash-live-${data.liveStatus.toLowerCase()}` : '';
  const simTone = data.simState ? `ash-sim-${data.simState.toLowerCase()}` : '';
  const isSimFailed = data.simState === 'DirectlyFailed' || data.simState === 'Unavailable';
  const isSimDegraded =
    data.simState === 'RedundancyDegraded' ||
    data.simState === 'OptionalDegraded' ||
    data.simState === 'Unknown';

  return (
    <div
      className={`ash-topo-node${selected ? ' is-selected' : ''}${data.isFocused ? ' is-focused' : ''}${findState === 'match' ? ' is-find-match' : ''}${findState === 'dimmed' ? ' is-find-dimmed' : ''}${isSimFailed ? ' is-sim-failed' : ''}${isSimDegraded ? ' is-sim-degraded' : ''}`}
      style={{ borderColor: selected || isSimFailed || isSimDegraded ? undefined : `${accent}88` }}
      data-object-key={data.objectKey}
      data-category={data.category}
      data-sim-state={data.simState ?? undefined}
    >
      <Handle type="target" position={Position.Left} className="ash-topo-handle" />
      <span
        className="ash-node-icon"
        style={{ background: `${accent}1A`, color: accent, border: `1px solid ${accent}44` }}
      >
        <TopologyIcon
          category={data.category}
          objectTypeKey={data.objectTypeKey}
          objectKey={data.objectKey}
          size={16}
        />
      </span>
      <span className="ash-node-body">
        <span className="ash-node-title">{data.title}</span>
        <span className="ash-node-sub">
          {data.objectTypeKey ? `${data.objectTypeKey} · ${data.objectKey}` : data.objectKey}
        </span>
        <span className="ash-node-foot">
          {data.modeLabel && <span className="ash-node-mode">{data.modeLabel}</span>}
          {data.simState ? (
            <span
              className={`ash-sim-pill ${simTone}`}
              data-testid={`sim-state-badge-${data.objectKey}`}
              data-sim-state={data.simState}
              title={data.simTooltip ?? data.simStateLabel ?? data.simState}
            >
              {data.simStateLabel ?? data.simState}
            </span>
          ) : null}
          {data.liveStatus ? (
            <span
              className={`ash-live-pill ${liveTone}`}
              data-testid={`live-status-badge-${data.objectKey}`}
              data-live-status={data.liveStatus}
              title={data.liveStatusTooltip ?? data.liveStatus}
            >
              {data.liveStatusLabel ?? data.liveStatus}
              {data.liveStatusStale ? ' · !' : ''}
            </span>
          ) : null}
          {data.debtCount && data.debtCount > 0 ? (
            <span
              className={`ash-debt-pill ${debtTone}`}
              data-testid={`debt-overlay-badge-${data.objectKey}`}
              title={`${data.debtCount} ${data.debtLabel ?? 'debt'} · ${data.debtSeverity ?? ''}${data.debtStale ? ' (Stale)' : ''}`}
            >
              {data.debtCount} {data.debtLabel ?? 'debt'} · {data.debtSeverity}
              {data.debtStale ? ' *' : ''}
            </span>
          ) : null}
          {data.badges && data.badges.length > 0 && (
            <span className="ash-node-badges">
              {data.badges.map((badge) => (
                <span key={badge} className="ash-node-pill">
                  {badge}
                </span>
              ))}
            </span>
          )}
        </span>
      </span>
      <Handle type="source" position={Position.Right} className="ash-topo-handle" />
    </div>
  );
});
