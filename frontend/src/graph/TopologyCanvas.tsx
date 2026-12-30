import {
  Background,
  type Connection,
  Controls,
  type Edge,
  type EdgeChange,
  MiniMap,
  type Node,
  type NodeChange,
  ReactFlow,
  useReactFlow,
  type Viewport,
} from '@xyflow/react';
import {
  forwardRef,
  type ReactNode,
  useCallback,
  useEffect,
  useImperativeHandle,
  useMemo,
  useRef,
  useState,
} from 'react';
import { useLocale } from '../i18n/locales';
import { useTheme } from '../theme';
import { FlowLegend } from './FlowLegend';
import { getNodeAccentColor, normalizeFlowCategory } from './flowCategories';
import { FlowMarkerDefs, LogicalFlowEdge, type LogicalFlowEdgeData } from './LogicalFlowEdge';
import { TopologyNode, type TopologyNodeData } from './TopologyNode';
import { TopologyToolbar } from './TopologyToolbar';
import { TopologyZone, type TopologyZoneData } from './TopologyZone';
import '@xyflow/react/dist/style.css';
import './graph.css';

export interface GraphNodeInput {
  id: string;
  x: number;
  y: number;
  title: string;
  objectKey: string;
  objectTypeKey?: string;
  category: string;
  isFocused?: boolean;
  isReusedViaGrant?: boolean;
  badges?: string[];
  debtCount?: number;
  debtSeverity?: string;
  debtStale?: boolean;
  liveStatus?: string;
  liveStatusLabel?: string;
  liveStatusStale?: boolean;
  liveStatusTooltip?: string;
  simState?: string;
  simStateLabel?: string;
  simTooltip?: string;
}

export interface GraphEdgeInput {
  id: string;
  source: string;
  target: string;
  label?: string;
  protocol?: string | null;
  category: string;
  style?: 'solid' | 'dashed' | 'animated';
  bidirectional?: boolean;
}

export interface GraphZoneInput {
  id: string;
  label: string;
  x: number;
  y: number;
  width: number;
  height: number;
  color?: string | null;
}

export interface GraphViewportHandle {
  getViewport: () => Viewport;
  setViewport: (viewport: Viewport) => void;
  fitView: () => void;
  focusNode: (nodeId: string) => void;
}

interface TopologyCanvasProps {
  nodes: GraphNodeInput[];
  edges: GraphEdgeInput[];
  zones?: GraphZoneInput[];
  selectedNodeId?: string;
  selectedEdgeId?: string;
  flowFilter: string;
  onFlowFilterChange: (category: string) => void;
  findTerm: string;
  onFindTermChange: (value: string) => void;
  motion: boolean;
  onToggleMotion: () => void;
  editable?: boolean;
  busy?: boolean;
  showMiniMap?: boolean;
  showFlowLegend?: boolean;
  showToolbar?: boolean;
  compactLabels?: boolean;
  animateLabel?: string;
  canvasTestId?: string;
  canvasHeight?: string;
  onNodeSelect?: (nodeId: string) => void;
  onEdgeSelect?: (edgeId: string) => void;
  onPaneClick?: () => void;
  onNodeDragStart?: () => void;
  onNodeDragStop?: () => void;
  onNodesPositionChange?: (positions: Map<string, { x: number; y: number }>) => void;
  onConnect?: (connection: Connection) => void;
  onDropObject?: (objectId: string, point: { x: number; y: number }) => void;
  inspector?: ReactNode;
  headerExtra?: ReactNode;
}

const NODE_TYPES = { topology: TopologyNode, zone: TopologyZone };
const EDGE_TYPES = { logicalFlow: LogicalFlowEdge };
const DENSE_EDGE_THRESHOLD = 150;

export const TopologyCanvas = forwardRef<GraphViewportHandle, TopologyCanvasProps>(function TopologyCanvas(
  {
    nodes: nodeInputs,
    edges: edgeInputs,
    zones = [],
    selectedNodeId = '',
    selectedEdgeId = '',
    flowFilter,
    onFlowFilterChange,
    findTerm,
    onFindTermChange,
    motion,
    onToggleMotion,
    editable = false,
    busy = false,
    showMiniMap = true,
    showFlowLegend = true,
    showToolbar = true,
    compactLabels = false,
    animateLabel,
    canvasTestId = 'topology-canvas',
    canvasHeight,
    onNodeSelect,
    onEdgeSelect,
    onPaneClick,
    onNodeDragStart,
    onNodeDragStop,
    onNodesPositionChange,
    onConnect,
    onDropObject,
    inspector,
    headerExtra,
  },
  ref,
) {
  const { messages } = useLocale();
  const { theme } = useTheme();
  const s = messages.shell;
  const rf = useReactFlow();
  const rfRef = useRef(rf);
  rfRef.current = rf;

  const [reducedMotion, setReducedMotion] = useState(
    () => typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches,
  );
  const [matchIndex, setMatchIndex] = useState(0);

  useEffect(() => {
    if (typeof matchMedia !== 'function') return;
    const media = matchMedia('(prefers-reduced-motion: reduce)');
    const onChange = () => setReducedMotion(media.matches);
    media.addEventListener('change', onChange);
    return () => media.removeEventListener('change', onChange);
  }, []);

  const focusNode = useCallback(
    (nodeId: string) => {
      const target = nodeInputs.find((n) => n.id === nodeId);
      if (!target) return;
      const instance = rfRef.current;
      if (typeof instance.setCenter === 'function') {
        void instance.setCenter(target.x + 104, target.y + 42, { zoom: 1.05, duration: 220 });
      }
    },
    [nodeInputs],
  );

  useImperativeHandle(
    ref,
    () => ({
      getViewport: () =>
        typeof rfRef.current.getViewport === 'function'
          ? rfRef.current.getViewport()
          : { x: 0, y: 0, zoom: 1 },
      setViewport: (vp: Viewport) => {
        if (typeof rfRef.current.setViewport === 'function') {
          void rfRef.current.setViewport(vp);
        }
      },
      fitView: () => {
        if (typeof rfRef.current.fitView === 'function') {
          void rfRef.current.fitView({ padding: 0.14 });
        }
      },
      focusNode,
    }),
    [focusNode],
  );

  // Find-on-diagram matching & locate
  const matchedNodeIds = useMemo(() => {
    const q = findTerm.trim().toLowerCase();
    if (!q) return [] as string[];
    return nodeInputs
      .filter(
        (n) =>
          n.title.toLowerCase().includes(q) ||
          n.objectKey.toLowerCase().includes(q) ||
          (n.objectTypeKey ?? '').toLowerCase().includes(q),
      )
      .map((n) => n.id);
  }, [nodeInputs, findTerm]);

  const matchedSet = useMemo(() => new Set(matchedNodeIds), [matchedNodeIds]);

  useEffect(() => {
    setMatchIndex(0);
    if (matchedNodeIds.length > 0) {
      focusNode(matchedNodeIds[0]);
    }
  }, [matchedNodeIds, focusNode]);

  const handleNextMatch = useCallback(() => {
    if (matchedNodeIds.length === 0) return;
    const next = (matchIndex + 1) % matchedNodeIds.length;
    setMatchIndex(next);
    const id = matchedNodeIds[next];
    focusNode(id);
    onNodeSelect?.(id);
  }, [matchedNodeIds, matchIndex, focusNode, onNodeSelect]);

  // Compute available flow categories & counts from authorized graph edges
  const { availableCategories, categoryCounts } = useMemo(() => {
    const counts: Record<string, number> = {};
    for (const e of edgeInputs) {
      const cat = normalizeFlowCategory(e.category, e.label, e.protocol);
      counts[cat] = (counts[cat] ?? 0) + 1;
    }
    return { availableCategories: Object.keys(counts), categoryCounts: counts };
  }, [edgeInputs]);

  // High-performance memoized base nodes (decoupled from selectedNodeId to avoid re-rendering 500 nodes on selection!)
  const baseNodes = useMemo<Node[]>(() => {
    const hasFind = findTerm.trim().length > 0;
    const zoneNodes: Node<TopologyZoneData>[] = zones.map((z) => ({
      id: `zone:${z.id}`,
      type: 'zone',
      position: { x: z.x, y: z.y },
      width: z.width,
      height: z.height,
      initialWidth: z.width,
      initialHeight: z.height,
      style: { width: z.width, height: z.height, zIndex: -1, pointerEvents: editable ? 'auto' : 'none' },
      draggable: editable && !busy,
      selectable: false,
      data: { label: z.label, color: z.color },
    }));

    const objectNodes: Node<TopologyNodeData>[] = nodeInputs.map((n) => ({
      id: n.id,
      type: 'topology',
      position: { x: n.x, y: n.y },
      initialWidth: 214,
      initialHeight: 82,
      ariaLabel: `${n.title}, ${n.objectKey}`,
      data: {
        title: n.title,
        objectKey: n.objectKey,
        objectTypeKey: n.objectTypeKey,
        category: n.category,
        modeLabel: s.logicalMode,
        isFocused: n.isFocused,
        isReusedViaGrant: n.isReusedViaGrant,
        badges: n.badges,
        debtCount: n.debtCount,
        debtSeverity: n.debtSeverity,
        debtStale: n.debtStale,
        debtLabel: messages.jira.debtBadgeShort,
        liveStatus: n.liveStatus,
        liveStatusLabel: n.liveStatusLabel,
        liveStatusStale: n.liveStatusStale,
        liveStatusTooltip: n.liveStatusTooltip,
        simState: n.simState,
        simStateLabel: n.simStateLabel,
        simTooltip: n.simTooltip,
        findState: !hasFind ? 'none' : matchedSet.has(n.id) ? 'match' : 'dimmed',
        theme,
      },
    }));

    return [...zoneNodes, ...objectNodes];
  }, [
    zones,
    nodeInputs,
    findTerm,
    matchedSet,
    editable,
    busy,
    s.logicalMode,
    messages.jira.debtBadgeShort,
    theme,
  ]);

  // Preserve object references for untouched nodes so React.memo skips all 499 untouched nodes on selection!
  const nodesCacheRef = useRef<Node[]>([]);
  const rfNodes = useMemo<Node[]>(() => {
    const prevById = new Map(nodesCacheRef.current.map((n) => [n.id, n]));
    const next = baseNodes.map((node) => {
      const isSelected = Boolean(selectedNodeId) && node.id === selectedNodeId;
      const prev = prevById.get(node.id);
      if (
        prev &&
        prev.data === node.data &&
        prev.position.x === node.position.x &&
        prev.position.y === node.position.y &&
        prev.draggable === node.draggable &&
        Boolean(prev.selected) === isSelected
      ) {
        return prev;
      }
      return isSelected ? { ...node, selected: true } : { ...node, selected: false };
    });
    nodesCacheRef.current = next;
    return next;
  }, [baseNodes, selectedNodeId]);

  const simplifyAnimation = edgeInputs.length > DENSE_EDGE_THRESHOLD;

  const baseEdges = useMemo<Edge<LogicalFlowEdgeData>[]>(() => {
    return edgeInputs.map((e) => {
      const normalized = normalizeFlowCategory(e.category, e.label, e.protocol);
      const dimmed = Boolean(flowFilter) && normalized !== flowFilter;
      const emphasized = Boolean(flowFilter) && normalized === flowFilter;
      return {
        id: e.id,
        type: 'logicalFlow',
        source: e.source,
        target: e.target,
        data: {
          category: normalized,
          label: e.label,
          protocol: e.protocol,
          style: e.style ?? 'animated',
          animated: motion,
          dimmed,
          emphasized,
          bidirectional: e.bidirectional,
          reducedMotion,
          simplifyAnimation,
          theme,
          compactLabel: compactLabels,
        },
      };
    });
  }, [edgeInputs, flowFilter, motion, reducedMotion, simplifyAnimation, theme, compactLabels]);

  const edgesCacheRef = useRef<Edge[]>([]);
  const rfEdges = useMemo<Edge[]>(() => {
    const prevById = new Map(edgesCacheRef.current.map((e) => [e.id, e]));
    const next = baseEdges.map((edge) => {
      const isSelected = Boolean(selectedEdgeId) && edge.id === selectedEdgeId;
      const prev = prevById.get(edge.id);
      if (prev && prev.data === edge.data && Boolean(prev.selected) === isSelected) {
        return prev;
      }
      return isSelected ? { ...edge, selected: true } : { ...edge, selected: false };
    });
    edgesCacheRef.current = next;
    return next;
  }, [baseEdges, selectedEdgeId]);

  const handleNodesChange = useCallback(
    (changes: NodeChange[]) => {
      const sel = changes.find((c) => c.type === 'select' && c.selected && !c.id.startsWith('zone:'));
      if (sel && sel.type === 'select') {
        onNodeSelect?.(sel.id);
      }
      if (editable && onNodesPositionChange) {
        const positions = new Map<string, { x: number; y: number }>();
        for (const c of changes) {
          if (c.type === 'position' && c.position) {
            positions.set(c.id, c.position);
          }
        }
        if (positions.size > 0) {
          onNodesPositionChange(positions);
        }
      }
    },
    [editable, onNodeSelect, onNodesPositionChange],
  );

  const handleEdgesChange = useCallback(
    (changes: EdgeChange[]) => {
      const sel = changes.find((c) => c.type === 'select' && c.selected);
      if (sel && sel.type === 'select') {
        onEdgeSelect?.(sel.id);
      }
    },
    [onEdgeSelect],
  );

  return (
    <div className="ash-topo-stage">
      {(showFlowLegend || showToolbar || headerExtra) && (
        <div className="ash-topo-bar">
          {showFlowLegend && (
            <FlowLegend
              availableCategories={availableCategories}
              categoryCounts={categoryCounts}
              activeCategory={flowFilter}
              onSelectCategory={onFlowFilterChange}
            />
          )}
          <div className="ash-topo-bar-right">
            {headerExtra}
            {showToolbar && (
              <TopologyToolbar
                findTerm={findTerm}
                onFindChange={onFindTermChange}
                matchCount={matchedNodeIds.length}
                activeMatchIndex={matchIndex}
                onNextMatch={handleNextMatch}
                motion={motion}
                onToggleMotion={onToggleMotion}
                onZoomIn={() => {
                  if (typeof rfRef.current.zoomIn === 'function') void rfRef.current.zoomIn();
                }}
                onZoomOut={() => {
                  if (typeof rfRef.current.zoomOut === 'function') void rfRef.current.zoomOut();
                }}
                onFitView={() => {
                  if (typeof rfRef.current.fitView === 'function')
                    void rfRef.current.fitView({ padding: 0.14 });
                }}
                animateLabel={animateLabel}
              />
            )}
          </div>
        </div>
      )}

      {simplifyAnimation && motion && (
        <div className="ash-dense-note" role="status">
          {s.denseGraphNotice}
        </div>
      )}

      <div
        className="ash-graph-canvas ash-topo-canvas-wrap"
        style={canvasHeight ? { height: canvasHeight } : undefined}
        data-testid={canvasTestId}
        data-nodes={nodeInputs.length}
        data-edges={edgeInputs.length}
      >
        <FlowMarkerDefs theme={theme} />
        <ReactFlow
          nodes={rfNodes}
          edges={rfEdges}
          nodeTypes={NODE_TYPES}
          edgeTypes={EDGE_TYPES}
          colorMode={theme}
          fitView
          fitViewOptions={{ padding: 0.14 }}
          minZoom={0.15}
          snapToGrid={editable}
          snapGrid={[20, 20]}
          onlyRenderVisibleElements
          nodesDraggable={editable && !busy}
          nodesConnectable={editable && !busy}
          deleteKeyCode={null}
          onNodeClick={(_, node) => {
            if (!node.id.startsWith('zone:')) {
              onNodeSelect?.(node.id);
            }
          }}
          onEdgeClick={(_, edge) => {
            onEdgeSelect?.(edge.id);
          }}
          onPaneClick={onPaneClick}
          onNodeDragStart={() => onNodeDragStart?.()}
          onNodeDragStop={() => onNodeDragStop?.()}
          onNodesChange={handleNodesChange}
          onEdgesChange={handleEdgesChange}
          onConnect={(connection) => {
            if (connection.source.startsWith('zone:') || connection.target.startsWith('zone:')) return;
            onConnect?.(connection);
          }}
          onDragOver={(event) => {
            if (editable && onDropObject) event.preventDefault();
          }}
          onDrop={(event) => {
            if (!editable || !onDropObject) return;
            event.preventDefault();
            const objId = event.dataTransfer.getData('application/x-explorer-object');
            if (!objId) return;
            const point =
              typeof rfRef.current.screenToFlowPosition === 'function'
                ? rfRef.current.screenToFlowPosition({ x: event.clientX, y: event.clientY })
                : { x: 80, y: 80 };
            onDropObject(objId, point);
          }}
        >
          <Background gap={20} size={1.1} />
          <Controls showInteractive={false} />
          {showMiniMap && (
            <MiniMap
              pannable
              zoomable
              nodeBorderRadius={6}
              nodeStrokeWidth={2}
              nodeColor={(node) => {
                if (node.type === 'zone') {
                  return theme === 'dark' ? 'rgba(143, 194, 255, 0.14)' : 'rgba(10, 100, 200, 0.10)';
                }
                const category = typeof node.data?.category === 'string' ? node.data.category : 'api';
                return getNodeAccentColor(category, theme);
              }}
              nodeStrokeColor={(node) => {
                if (node.type === 'zone') {
                  return theme === 'dark' ? '#43546d' : '#94a3b8';
                }
                return theme === 'dark' ? '#192a43' : '#ffffff';
              }}
              maskColor={theme === 'dark' ? 'rgba(13, 21, 38, 0.56)' : 'rgba(226, 232, 240, 0.52)'}
              maskStrokeColor={theme === 'dark' ? '#8fc2ff' : '#0a64c8'}
              maskStrokeWidth={1.5}
            />
          )}
        </ReactFlow>
        {inspector}
      </div>
    </div>
  );
});
