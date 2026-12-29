import type { Node, NodeProps } from '@xyflow/react';
import { memo } from 'react';

export interface TopologyZoneData extends Record<string, unknown> {
  label: string;
  color?: string | null;
}

export type TopologyZoneType = Node<TopologyZoneData, 'zone'>;

export const TopologyZone = memo(function TopologyZone({ data }: NodeProps<TopologyZoneType>) {
  return (
    <div
      className="ash-zone-box"
      style={{ borderColor: data.color || 'var(--line)' }}
      data-testid="builder-zone-box"
    >
      <span className="ash-zone-label">{data.label}</span>
    </div>
  );
});
