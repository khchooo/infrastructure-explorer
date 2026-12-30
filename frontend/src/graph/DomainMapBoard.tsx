import { useMemo, useState } from 'react';
import type { EnterpriseDomainMapDto } from '../api/types';
import { useLocale } from '../i18n/locales';
import { useTheme } from '../theme';
import { getNodeAccentColor } from './flowCategories';
import { TopologyIcon } from './TopologyIcons';

interface DomainMapBoardProps {
  domainMap: EnterpriseDomainMapDto;
  user: string;
  onExploreDependencies: (objectId: string) => void;
}

const CARD_HEIGHT = 96;
const CARD_GAP = 14;
const HEADER_OFFSET = 34;
const LEFT_X = 16;
const CARD_WIDTH = 296;
const RIGHT_X = 496;
const BOARD_WIDTH = RIGHT_X + CARD_WIDTH + 16;

export function DomainMapBoard({ domainMap, user, onExploreDependencies }: DomainMapBoardProps) {
  const { messages } = useLocale();
  const { theme } = useTheme();
  const s = messages.shell;
  const tm = messages.map;

  const [selectedDomainId, setSelectedDomainId] = useState('');
  const [selectedSharedId, setSelectedSharedId] = useState('');

  const domains = domainMap.domains;
  const sharedObjects = domainMap.sharedObjects;

  const domainY = useMemo(() => {
    const map = new Map<string, number>();
    domains.forEach((d, idx) => {
      map.set(d.diagramId, HEADER_OFFSET + idx * (CARD_HEIGHT + CARD_GAP));
    });
    return map;
  }, [domains]);

  const sharedY = useMemo(() => {
    const map = new Map<string, number>();
    sharedObjects.forEach((o, idx) => {
      map.set(o.objectId, HEADER_OFFSET + idx * (CARD_HEIGHT + CARD_GAP));
    });
    return map;
  }, [sharedObjects]);

  const boardHeight = Math.max(
    HEADER_OFFSET + Math.max(domains.length, sharedObjects.length, 1) * (CARD_HEIGHT + CARD_GAP) + 12,
    240,
  );

  const activeMemberships = useMemo(() => {
    return domainMap.memberships.filter((m) => {
      if (selectedDomainId && m.diagramId !== selectedDomainId) return false;
      if (selectedSharedId && m.objectId !== selectedSharedId) return false;
      return true;
    });
  }, [domainMap.memberships, selectedDomainId, selectedSharedId]);

  const activeDomainIds = useMemo(
    () => new Set(activeMemberships.map((m) => m.diagramId)),
    [activeMemberships],
  );
  const activeSharedIds = useMemo(
    () => new Set(activeMemberships.map((m) => m.objectId)),
    [activeMemberships],
  );

  const selectedDomain = domains.find((d) => d.diagramId === selectedDomainId) ?? null;
  const selectedShared = sharedObjects.find((o) => o.objectId === selectedSharedId) ?? null;
  const hasFilter = Boolean(selectedDomainId || selectedSharedId);

  return (
    <div data-testid="enterprise-domain-map">
      <section className="ash-kpi-grid" style={{ gridTemplateColumns: 'repeat(3, minmax(0, 1fr))' }}>
        <div className="ash-stat">
          <div className="ash-stat-label">{s.kpiPublishedDiagrams}</div>
          <div className="ash-stat-value" data-testid="emap-kpi-diagrams">
            {domainMap.publishedDiagramCount}
          </div>
          <div className="ash-stat-sub">{s.modeArchitecture}</div>
        </div>
        <div className="ash-stat">
          <div className="ash-stat-label">{s.kpiCanonicalObjects}</div>
          <div className="ash-stat-value" data-testid="emap-kpi-canonical">
            {domainMap.canonicalObjectCount}
          </div>
          <div className="ash-stat-sub">{s.syntheticData}</div>
        </div>
        <div className="ash-stat">
          <div className="ash-stat-label">{s.sharedObjectsLabel}</div>
          <div className="ash-stat-value" data-testid="emap-kpi-shared">
            {domainMap.sharedObjectCount}
          </div>
          <div className="ash-stat-sub">{s.domainMapTab}</div>
        </div>
      </section>

      <div className="panel" style={{ marginBottom: 16 }}>
        <div className="panel-header" style={{ marginBottom: 10 }}>
          <div>
            <h2>{s.domainMapTab}</h2>
            <p className="muted" style={{ margin: '4px 0 0', fontSize: '0.84rem' }}>
              {s.membershipLegend}
            </p>
          </div>
          {hasFilter && (
            <button
              type="button"
              data-testid="domain-map-reset"
              onClick={() => {
                setSelectedDomainId('');
                setSelectedSharedId('');
              }}
            >
              {s.showAllDomains}
            </button>
          )}
        </div>

        <div className="ash-domain-board-wrap">
          <div className="ash-domain-board" style={{ width: BOARD_WIDTH, height: boardHeight }}>
            <span className="ash-domain-col-title" style={{ left: LEFT_X }}>
              {s.domainsHeading} ({domains.length})
            </span>
            <span className="ash-domain-col-title" style={{ left: RIGHT_X }}>
              {s.sharedObjectsLabel} ({sharedObjects.length})
            </span>

            {/* Undirected dashed membership curves (distinct from directed infrastructure edges!) */}
            <svg
              className="ash-domain-board-svg"
              width={BOARD_WIDTH}
              height={boardHeight}
              viewBox={`0 0 ${BOARD_WIDTH} ${boardHeight}`}
              aria-hidden="true"
            >
              {domainMap.memberships.map((m) => {
                const y1 = (domainY.get(m.diagramId) ?? 0) + CARD_HEIGHT / 2;
                const y2 = (sharedY.get(m.objectId) ?? 0) + CARD_HEIGHT / 2;
                const x1 = LEFT_X + CARD_WIDTH;
                const x2 = RIGHT_X;
                const cx = (x1 + x2) / 2;
                const highlighted =
                  (!selectedDomainId && !selectedSharedId) ||
                  ((selectedDomainId ? m.diagramId === selectedDomainId : true) &&
                    (selectedSharedId ? m.objectId === selectedSharedId : true));
                return (
                  <path
                    key={`${m.diagramId}-${m.objectId}`}
                    d={`M ${x1} ${y1} C ${cx} ${y1}, ${cx} ${y2}, ${x2} ${y2}`}
                    fill="none"
                    stroke={highlighted ? 'var(--primary)' : 'var(--line)'}
                    strokeWidth={highlighted && hasFilter ? 2.4 : 1.6}
                    strokeDasharray="6 4"
                    opacity={highlighted ? 0.85 : 0.16}
                    data-membership="true"
                  />
                );
              })}
            </svg>

            {domains.map((d) => {
              const top = domainY.get(d.diagramId) ?? HEADER_OFFSET;
              const pressed = selectedDomainId === d.diagramId;
              const dimmed = hasFilter && !pressed && !(selectedSharedId && activeDomainIds.has(d.diagramId));
              return (
                <button
                  key={d.diagramId}
                  type="button"
                  title={d.title}
                  className={`ash-board-card${dimmed ? ' is-dimmed' : ''}`}
                  style={{ left: LEFT_X, top, height: CARD_HEIGHT }}
                  aria-pressed={pressed}
                  data-testid={`domain-board-card-${d.diagramId}`}
                  onClick={() => {
                    setSelectedSharedId('');
                    setSelectedDomainId((prev) => (prev === d.diagramId ? '' : d.diagramId));
                  }}
                >
                  <strong>{d.title}</strong>
                  <small>
                    {d.objectCount} {s.nodesLabel} · {d.sharedObjectCount}{' '}
                    {s.sharedObjectsLabel.toLowerCase()} · v{d.releaseVersion}
                  </small>
                </button>
              );
            })}

            {sharedObjects.map((obj) => {
              const top = sharedY.get(obj.objectId) ?? HEADER_OFFSET;
              const pressed = selectedSharedId === obj.objectId;
              const dimmed =
                hasFilter && !pressed && !(selectedDomainId && activeSharedIds.has(obj.objectId));
              const accent = getNodeAccentColor(obj.category, theme);
              return (
                <button
                  key={obj.objectId}
                  type="button"
                  title={obj.title}
                  className={`ash-board-card${dimmed ? ' is-dimmed' : ''}`}
                  style={{
                    left: RIGHT_X,
                    top,
                    height: CARD_HEIGHT,
                    borderLeftWidth: 4,
                    borderLeftColor: accent,
                  }}
                  aria-pressed={pressed}
                  data-testid={`shared-object-card-${obj.objectKey}`}
                  onClick={() => {
                    setSelectedDomainId('');
                    setSelectedSharedId((prev) => (prev === obj.objectId ? '' : obj.objectId));
                  }}
                >
                  <span className="ash-board-card-head">
                    <span className="ash-board-card-icon">
                      <TopologyIcon
                        category={obj.category}
                        objectTypeKey={obj.objectTypeKey}
                        objectKey={obj.objectKey}
                        size={15}
                      />
                    </span>
                    <strong>{obj.title}</strong>
                  </span>
                  <small>
                    {obj.objectKey} · {obj.publishedDiagramCount}{' '}
                    {obj.publishedDiagramCount === 1 ? tm.diagramCountSingle : tm.diagramsCount}
                  </small>
                </button>
              );
            })}
          </div>
        </div>

        {selectedDomain && (
          <section
            className="panel"
            style={{ marginTop: 14, background: 'var(--panel2)' }}
            data-testid="selected-domain-detail"
          >
            <div className="panel-header">
              <div>
                <span className="eyebrow">{selectedDomain.workspaceKey}</span>
                <h3>{selectedDomain.title}</h3>
              </div>
              <a
                href={`/diagram?id=${encodeURIComponent(selectedDomain.diagramId)}&release=${encodeURIComponent(selectedDomain.releaseId)}&user=${encodeURIComponent(user)}`}
                className="btn-primary ash-btn-link"
              >
                {s.openTopology} →
              </a>
            </div>
            <div className="inline-row" style={{ flexWrap: 'wrap', marginTop: 10 }}>
              {selectedDomain.objects.map((member) => (
                <button
                  key={member.objectId}
                  type="button"
                  className={member.isShared ? 'ash-badge' : 'ash-crumb-chip'}
                  onClick={() => onExploreDependencies(member.objectId)}
                >
                  {member.title} ({member.objectKey})
                </button>
              ))}
            </div>
          </section>
        )}

        {selectedShared && (
          <section
            className="panel"
            style={{ marginTop: 14, background: 'var(--panel2)' }}
            data-testid="selected-shared-detail"
          >
            <div className="panel-header">
              <div>
                <span className="eyebrow">
                  {selectedShared.objectTypeKey} · {selectedShared.objectKey}
                </span>
                <h3>{selectedShared.title}</h3>
                <small className="muted">
                  {selectedShared.ownerTeam} · {selectedShared.classification}
                  {selectedShared.isReusedViaGrant ? ` · ${tm.reusedViaGrant}` : ''}
                </small>
              </div>
              <div className="inline-row">
                <button
                  type="button"
                  className="btn-primary"
                  data-testid="shared-explore-deps-btn"
                  onClick={() => onExploreDependencies(selectedShared.objectId)}
                >
                  {tm.exploreDependencies}
                </button>
                <a
                  href={`/object-detail?id=${encodeURIComponent(selectedShared.objectId)}&user=${encodeURIComponent(user)}`}
                  className="ash-btn-link"
                >
                  {tm.openDetailedView}
                </a>
              </div>
            </div>
            <div className="inline-row" style={{ flexWrap: 'wrap', marginTop: 10 }}>
              {selectedShared.domains.map((prov) => (
                <a
                  key={`${prov.diagramId}-${prov.releaseId}`}
                  href={`/diagram?id=${encodeURIComponent(prov.diagramId)}&release=${encodeURIComponent(prov.releaseId)}&user=${encodeURIComponent(user)}`}
                  className="ash-badge"
                  style={{ textDecoration: 'none' }}
                >
                  {prov.diagramTitle} · v{prov.releaseVersion}
                </a>
              ))}
            </div>
          </section>
        )}
      </div>

      <section className="panel" aria-label={s.sharedObjectsInventory}>
        <div className="panel-header" style={{ marginBottom: 10 }}>
          <h2>
            {s.sharedObjectsInventory} ({sharedObjects.length})
          </h2>
        </div>
        {sharedObjects.length === 0 ? (
          <p className="muted">{tm.emptyState}</p>
        ) : (
          <div className="ash-table-wrap">
            <table className="ash-table" data-testid="shared-objects-table">
              <thead>
                <tr>
                  <th>{messages.builder.objectName}</th>
                  <th>{tm.objectType}</th>
                  <th>{tm.owner}</th>
                  <th>{s.domainsHeading}</th>
                  <th>{tm.explorerTitle}</th>
                </tr>
              </thead>
              <tbody>
                {sharedObjects.map((obj) => (
                  <tr key={obj.objectId}>
                    <td>
                      <strong>{obj.title}</strong>
                      <div className="obj-key">{obj.objectKey}</div>
                    </td>
                    <td>{obj.objectTypeKey}</td>
                    <td>{obj.ownerTeam}</td>
                    <td>
                      <div className="inline-row" style={{ flexWrap: 'wrap' }}>
                        {obj.domains.map((d) => (
                          <a
                            key={`${d.diagramId}-${d.releaseId}`}
                            href={`/diagram?id=${encodeURIComponent(d.diagramId)}&release=${encodeURIComponent(d.releaseId)}&user=${encodeURIComponent(user)}`}
                            className="ash-crumb-chip"
                          >
                            {d.diagramTitle}
                          </a>
                        ))}
                      </div>
                    </td>
                    <td>
                      <button
                        type="button"
                        onClick={() => onExploreDependencies(obj.objectId)}
                        data-testid={`shared-row-explore-${obj.objectKey}`}
                      >
                        {tm.exploreDependencies} →
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
