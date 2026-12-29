import { BaseEdge, type Edge, type EdgeProps, getSmoothStepPath } from '@xyflow/react';
import { memo } from 'react';
import type { ThemeMode } from '../theme';
import { FLOW_CATEGORIES, getFlowCategoryMeta, getFlowStrokeColor } from './flowCategories';

export interface LogicalFlowEdgeData extends Record<string, unknown> {
  category: string;
  label?: string;
  protocol?: string | null;
  style?: 'solid' | 'dashed' | 'animated';
  animated?: boolean;
  dimmed?: boolean;
  emphasized?: boolean;
  bidirectional?: boolean;
  reducedMotion?: boolean;
  simplifyAnimation?: boolean;
  theme?: ThemeMode;
  compactLabel?: boolean;
}

export type LogicalFlowEdgeType = Edge<LogicalFlowEdgeData, 'logicalFlow'>;

function hashDuration(id: string): number {
  let h = 0;
  for (let i = 0; i < id.length; i++) {
    h = (h * 31 + id.charCodeAt(i)) >>> 0;
  }
  // Deterministic 2.8s–3.3s cycle matching the live reference feel
  return Number((2.8 + (h % 6) * 0.1).toFixed(2));
}

export const FlowMarkerDefs = memo(function FlowMarkerDefs({ theme }: { theme: ThemeMode }) {
  return (
    <svg className="ash-flow-defs" width="0" height="0" aria-hidden="true">
      <defs>
        {FLOW_CATEGORIES.map((cat) => {
          const color = theme === 'dark' ? cat.darkColor : cat.lightColor;
          return (
            <marker
              key={cat.key}
              id={cat.markerId}
              viewBox="0 0 6 6"
              markerWidth="6"
              markerHeight="6"
              refX="5"
              refY="3"
              orient="auto-start-reverse"
            >
              <path d="M 0 0 L 6 3 L 0 6 z" fill={color} />
            </marker>
          );
        })}
      </defs>
    </svg>
  );
});

export const LogicalFlowEdge = memo(function LogicalFlowEdge({
  id,
  sourceX,
  sourceY,
  targetX,
  targetY,
  sourcePosition,
  targetPosition,
  selected,
  data,
}: EdgeProps<LogicalFlowEdgeType>) {
  const category = data?.category ?? 'api';
  const theme: ThemeMode = data?.theme ?? 'light';
  const styleKind = data?.style ?? 'solid';
  const dimmed = Boolean(data?.dimmed);
  const emphasized = Boolean(data?.emphasized);
  const bidirectional = Boolean(data?.bidirectional);
  const reducedMotion = Boolean(data?.reducedMotion);
  const simplifyAnimation = Boolean(data?.simplifyAnimation);

  const stroke = getFlowStrokeColor(category, theme);
  const meta = getFlowCategoryMeta(category);

  const [edgePath, labelX, labelY] = getSmoothStepPath({
    sourceX,
    sourceY,
    sourcePosition,
    targetX,
    targetY,
    targetPosition,
    borderRadius: 10,
  });

  const isAnimatedEdge = Boolean(data?.animated) && styleKind !== 'solid';
  const showParticles =
    isAnimatedEdge && !dimmed && !reducedMotion && !simplifyAnimation && Boolean(edgePath);

  const strokeWidth = selected ? 2.9 : emphasized ? 2.4 : 1.85;
  const groupOpacity = dimmed ? 0.14 : 1;
  const dashArray = styleKind === 'dashed' ? '6 5' : undefined;

  const dur = hashDuration(id);
  const offsets = [0, Number((dur / 3).toFixed(2)), Number(((dur * 2) / 3).toFixed(2))];

  const protocol = data?.protocol?.trim();
  const baseLabel = data?.label?.trim();
  const displayLabel =
    selected || emphasized
      ? protocol && baseLabel
        ? `${baseLabel} · ${protocol}`
        : protocol || baseLabel || ''
      : protocol || baseLabel || '';

  return (
    <g
      className={`ash-flow-edge${selected ? ' is-selected' : ''}${dimmed ? ' is-dimmed' : ''}`}
      opacity={groupOpacity}
      data-flow-category={category}
      data-flow-dimmed={dimmed ? 'true' : 'false'}
      data-flow-particles={showParticles ? 'on' : 'off'}
    >
      {/* Wide transparent hit target for effortless edge selection & hover */}
      <path
        d={edgePath}
        fill="none"
        stroke="transparent"
        strokeWidth={14}
        className="react-flow__edge-interaction"
      />

      {/* Base orthogonal edge path with directional arrowhead */}
      <BaseEdge
        id={id}
        path={edgePath}
        markerEnd={`url(#${meta.markerId})`}
        markerStart={bidirectional ? `url(#${meta.markerId})` : undefined}
        style={{
          stroke,
          strokeWidth,
          strokeOpacity: dimmed ? 0.7 : selected ? 1 : 0.86,
          strokeDasharray: dashArray,
        }}
      />

      {/* Subtle animated trace pulse + 3 staggered SVG animateMotion concentric particles */}
      {showParticles && (
        <>
          <path
            className="ash-edge-trace"
            d={edgePath}
            fill="none"
            stroke={stroke}
            strokeWidth={selected ? 2.6 : 2.1}
            strokeDasharray="3 21"
            opacity={0.78}
            style={{ pointerEvents: 'none' }}
          />
          {offsets.map((offset) => (
            <g
              key={`${id}-p-${offset}`}
              className="ash-flow-particle"
              data-testid="flow-particle"
              style={{ pointerEvents: 'none' }}
            >
              <circle r={selected ? 3.2 : 2.8} fill={stroke} />
              <circle r={1.15} fill="#ffffff" />
              <animateMotion path={edgePath} dur={`${dur}s`} begin={`-${offset}s`} repeatCount="indefinite" />
            </g>
          ))}
        </>
      )}

      {/* Halo-backed readable edge label */}
      {displayLabel && (!simplifyAnimation || selected || emphasized) && (
        <text
          className="ash-edge-label"
          x={labelX}
          y={labelY - 5}
          textAnchor="middle"
          paintOrder="stroke"
          strokeLinejoin="round"
        >
          {displayLabel}
        </text>
      )}
    </g>
  );
});
