import { ReactFlowProvider } from '@xyflow/react';
import { type FormEvent, useCallback, useEffect, useMemo, useState } from 'react';
import { catalogApi, request, simulationApi } from '../api/client';
import type {
  DevIdentitySummary,
  PresentationDeckDto,
  PresentationPlaybackDto,
  SimulatedObjectResultDto,
  SimulationScenarioDto,
  WorkspaceDto,
} from '../api/types';
import { AppShell } from '../components/AppShell';
import { getSimStateLabel } from '../graph/simulationHelper';
import { type GraphEdgeInput, type GraphNodeInput, TopologyCanvas } from '../graph/TopologyCanvas';
import { useLocale } from '../i18n/locales';

type DiagramMeta = {
  id: string;
  workspaceId: string;
  title: string;
  activeRelease: string | null;
};

type ReleaseMeta = {
  id: string;
  version: number;
  publishedAt: string;
};

export default function PresentationBuilderView() {
  const { messages } = useLocale();
  const s = messages.shell;
  const tc = messages.common;
  const tp = messages.presentations;

  const params = useMemo(() => new URLSearchParams(location.search), []);
  const initialUserParam = params.get('user') ?? '';

  const [identities, setIdentities] = useState<DevIdentitySummary[]>([]);
  const [user, setUser] = useState('');
  const [workspaces, setWorkspaces] = useState<WorkspaceDto[]>([]);
  const [diagrams, setDiagrams] = useState<DiagramMeta[]>([]);
  const [scenarios, setScenarios] = useState<SimulationScenarioDto[]>([]);
  const [decks, setDecks] = useState<PresentationDeckDto[]>([]);
  const [selectedDeckId, setSelectedDeckId] = useState('');

  // Create deck form
  const [deckTitle, setDeckTitle] = useState('');
  const [deckDesc, setDeckDesc] = useState('');
  const [deckWorkspaceId, setDeckWorkspaceId] = useState('');

  // Add pinned slide form
  const [slideTitle, setSlideTitle] = useState('');
  const [speakerNotes, setSpeakerNotes] = useState('');
  const [slideDiagramId, setSlideDiagramId] = useState('');
  const [slideReleases, setSlideReleases] = useState<ReleaseMeta[]>([]);
  const [slideReleaseId, setSlideReleaseId] = useState('');
  const [slideScenarioId, setSlideScenarioId] = useState('');

  // Fullscreen pinned playback state (AC-034)
  const [playback, setPlayback] = useState<PresentationPlaybackDto | null>(null);
  const [slideIndex, setSlideIndex] = useState(0);
  const [flowFilter, setFlowFilter] = useState('all');
  const [findTerm, setFindTerm] = useState('');
  const [motion, setMotion] = useState(true);

  const [busy, setBusy] = useState(false);
  const [banner, setBanner] = useState('');
  const [error, setError] = useState('');

  useEffect(() => {
    document.title = `${tp.title} — ${tc.appTitle}`;
  }, [tp.title, tc.appTitle]);

  useEffect(() => {
    catalogApi
      .listDevIdentities()
      .then((list) => {
        setIdentities(list);
        const match = initialUserParam ? list.find((i) => i.userId === initialUserParam) : null;
        setUser(match?.userId ?? list[0]?.userId ?? '');
      })
      .catch((err: Error) => setError(err.message));
  }, [initialUserParam]);

  const loadAll = useCallback(async () => {
    if (!user) return;
    setError('');
    try {
      const [ws, diags, scens, deckRows] = await Promise.all([
        catalogApi.listWorkspaces(user),
        request<DiagramMeta[]>('/api/v1/diagrams', user),
        simulationApi.listScenarios(user),
        simulationApi.listPresentations(user),
      ]);
      setWorkspaces(ws);
      const editableWs = ws.find((w) => w.callerRole === 'Editor' || w.callerRole === 'Admin');
      setDeckWorkspaceId((prev) => prev || editableWs?.id || ws[0]?.id || '');

      const publishedDiags = diags.filter((d) => Boolean(d.activeRelease));
      setDiagrams(publishedDiags);
      setSlideDiagramId((prev) => prev || publishedDiags[0]?.id || '');
      setScenarios(scens);
      setDecks(deckRows);
      setSelectedDeckId((prev) =>
        prev && deckRows.some((d) => d.id === prev) ? prev : (deckRows[0]?.id ?? ''),
      );
    } catch (err) {
      setError((err as Error).message);
    }
  }, [user]);

  useEffect(() => {
    setPlayback(null);
    void loadAll();
  }, [loadAll]);

  useEffect(() => {
    if (!user || !slideDiagramId) {
      setSlideReleases([]);
      setSlideReleaseId('');
      return;
    }
    request<ReleaseMeta[]>(`/api/v1/diagrams/${slideDiagramId}/releases`, user)
      .then((rels) => {
        setSlideReleases(rels);
        setSlideReleaseId(rels[0]?.id ?? '');
      })
      .catch(() => {
        setSlideReleases([]);
        setSlideReleaseId('');
      });
  }, [user, slideDiagramId]);

  useEffect(() => {
    if (!playback) return;
    const onKey = (ev: KeyboardEvent) => {
      if (ev.key === 'Escape') {
        setPlayback(null);
      } else if (ev.key === 'ArrowRight') {
        setSlideIndex((idx) => Math.min(playback.slides.length - 1, idx + 1));
      } else if (ev.key === 'ArrowLeft') {
        setSlideIndex((idx) => Math.max(0, idx - 1));
      }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [playback]);

  const activeDeck = decks.find((d) => d.id === selectedDeckId) ?? null;
  const canCreateDeck = workspaces.some((w) => w.callerRole === 'Editor' || w.callerRole === 'Admin');

  const handleCreateDeck = async (e: FormEvent) => {
    e.preventDefault();
    if (!user || !deckTitle.trim() || !deckWorkspaceId) return;
    setBusy(true);
    setError('');
    setBanner('');
    try {
      const created = await simulationApi.createPresentation(user, {
        workspaceId: deckWorkspaceId,
        title: deckTitle.trim(),
        description: deckDesc.trim() || undefined,
      });
      setDeckTitle('');
      setDeckDesc('');
      setSelectedDeckId(created.id);
      setBanner(tp.deckCreatedBanner);
      await loadAll();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleAddSlide = async (e: FormEvent) => {
    e.preventDefault();
    if (!user || !activeDeck || !slideTitle.trim() || !slideDiagramId || !slideReleaseId) return;
    setBusy(true);
    setError('');
    setBanner('');
    try {
      await simulationApi.addSlide(user, activeDeck.id, {
        title: slideTitle.trim(),
        speakerNotes: speakerNotes.trim() || undefined,
        diagramId: slideDiagramId,
        pinnedReleaseId: slideReleaseId,
        scenarioId: slideScenarioId || null,
      });
      setSlideTitle('');
      setSpeakerNotes('');
      setSlideScenarioId('');
      setBanner(tp.slideAddedBanner);
      await loadAll();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const handleStartPlayback = async (deckId: string) => {
    if (!user) return;
    setBusy(true);
    setError('');
    try {
      const pb = await simulationApi.getPlayback(user, deckId);
      setSlideIndex(0);
      setFlowFilter('all');
      setPlayback(pb);
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  // Fullscreen Pinned Presentation Player (AC-034)
  if (playback) {
    const currentSlide = playback.slides[slideIndex] ?? null;
    const simByObj = new Map<string, SimulatedObjectResultDto>();
    for (const r of currentSlide?.simulationOverlay?.results ?? []) {
      simByObj.set(r.objectId, r);
    }

    const slideNodes: GraphNodeInput[] = (currentSlide?.pinnedReleaseGraph?.graph.nodes ?? []).map((n) => {
      const sim = simByObj.get(n.objectId);
      return {
        id: n.objectId,
        x: n.x,
        y: n.y,
        title: n.title,
        objectKey: n.key,
        category: n.category,
        isFocused: currentSlide?.slide.highlightObjectId === n.objectId,
        simState: sim?.state,
        simStateLabel: sim ? getSimStateLabel(sim.state, messages) : undefined,
        simTooltip: sim?.reasons.join(' '),
      };
    });

    const slideEdges: GraphEdgeInput[] = (currentSlide?.pinnedReleaseGraph?.graph.edges ?? []).map((e) => ({
      id: e.relationshipId,
      source: e.sourceId,
      target: e.targetId,
      label: e.type,
      protocol: e.protocol,
      category: e.category,
      style: e.style,
    }));

    return (
      <div
        style={{
          minHeight: '100vh',
          display: 'flex',
          flexDirection: 'column',
          background: 'var(--bg)',
          color: 'var(--ink)',
          padding: 16,
          gap: 12,
        }}
        data-testid="presentation-fullscreen-player"
      >
        <header
          className="panel"
          style={{
            display: 'flex',
            justifyContent: 'space-between',
            alignItems: 'center',
            gap: 12,
            flexWrap: 'wrap',
          }}
        >
          <div style={{ minWidth: 0 }}>
            <div className="muted" style={{ fontSize: 12 }}>
              {playback.title} · {tp.slideOf} {slideIndex + 1} / {Math.max(1, playback.slides.length)}
            </div>
            <h1 style={{ margin: '2px 0 0', fontSize: 20 }}>{currentSlide?.slide.title ?? tp.noSlides}</h1>
          </div>
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center' }}>
            {currentSlide && (
              <span className="ash-badge" data-testid="player-pinned-version">
                Pinned · v{currentSlide.slide.pinnedReleaseVersion}
              </span>
            )}
            <span className="ash-badge" data-testid="player-sensitive-off">
              {tp.sensitiveOffBadge}
            </span>
            <button
              type="button"
              disabled={slideIndex <= 0}
              onClick={() => setSlideIndex((i) => Math.max(0, i - 1))}
              data-testid="player-prev-btn"
            >
              ← {tp.prevSlideBtn}
            </button>
            <button
              type="button"
              disabled={slideIndex >= playback.slides.length - 1}
              onClick={() => setSlideIndex((i) => Math.min(playback.slides.length - 1, i + 1))}
              data-testid="player-next-btn"
            >
              {tp.nextSlideBtn} →
            </button>
            <button
              type="button"
              className="btn-primary"
              onClick={() => setPlayback(null)}
              data-testid="player-exit-btn"
            >
              {tp.exitPresentBtn}
            </button>
          </div>
        </header>

        {currentSlide?.simulationOverlay && (
          <p className="banner banner-warn" role="status" style={{ margin: 0 }}>
            {currentSlide.simulationOverlay.assumptionsNotice}
          </p>
        )}

        <div className="panel" style={{ padding: 0, flex: '1 1 480px', minHeight: 460, overflow: 'hidden' }}>
          {currentSlide?.pinnedReleaseGraph ? (
            <ReactFlowProvider key={currentSlide.slide.id}>
              <TopologyCanvas
                nodes={slideNodes}
                edges={slideEdges}
                zones={currentSlide.pinnedReleaseGraph.graph.zones ?? []}
                flowFilter={flowFilter}
                onFlowFilterChange={setFlowFilter}
                findTerm={findTerm}
                onFindTermChange={setFindTerm}
                motion={motion}
                onToggleMotion={() => setMotion((m) => !m)}
              />
            </ReactFlowProvider>
          ) : (
            <p className="muted" style={{ padding: 20 }}>
              {tp.noSlides}
            </p>
          )}
        </div>

        {currentSlide?.slide.speakerNotes && (
          <footer className="panel" style={{ fontSize: 13 }}>
            <strong>{tp.speakerNotesLabel}:</strong> {currentSlide.slide.speakerNotes}
          </footer>
        )}
      </div>
    );
  }

  return (
    <AppShell
      activePath="/presentations"
      breadcrumb={`${s.groupAdmin} / ${s.navPresentation}`}
      skipToId="presentations-main"
      skipLabel={tp.title}
      identities={identities}
      user={user}
      onUserChange={(next) => setUser(next)}
    >
      <main
        id="presentations-main"
        tabIndex={-1}
        style={{ display: 'flex', flexDirection: 'column', gap: 14, minWidth: 0 }}
      >
        <section className="ash-hero">
          <div
            style={{
              display: 'flex',
              justifyContent: 'space-between',
              gap: 16,
              flexWrap: 'wrap',
              alignItems: 'flex-start',
              width: '100%',
            }}
          >
            <div style={{ minWidth: 0 }}>
              <span className="eyebrow">{s.groupAdmin}</span>
              <h1 style={{ margin: '4px 0 6px' }}>{tp.title}</h1>
              <p className="muted" style={{ margin: 0, maxWidth: 780 }}>
                {tp.subtitle}
              </p>
            </div>
            <div className="inline-row" style={{ gap: 8, flexWrap: 'wrap' }}>
              <span className="ash-badge">{tp.pinnedBadge}</span>
              <span className="ash-badge">{tp.sensitiveOffBadge}</span>
            </div>
          </div>
        </section>

        {banner && (
          <p className="banner banner-ok" role="status">
            {banner}
          </p>
        )}
        {error && (
          <p className="banner banner-error" role="alert">
            {error}
          </p>
        )}

        <div
          style={{
            display: 'grid',
            gridTemplateColumns: 'repeat(auto-fit, minmax(290px, 1fr))',
            gap: 14,
            minWidth: 0,
          }}
        >
          <section
            className="panel"
            style={{ display: 'flex', flexDirection: 'column', gap: 10, minWidth: 0 }}
          >
            <h2 style={{ margin: 0, fontSize: 16 }}>{s.navPresentation}</h2>
            {decks.length === 0 ? (
              <p className="muted" style={{ margin: 0 }}>
                {tp.noDecks}
              </p>
            ) : (
              decks.map((d) => (
                <article
                  key={d.id}
                  className="ash-kpi-card"
                  style={{
                    gap: 6,
                    borderColor: d.id === selectedDeckId ? 'var(--brand)' : undefined,
                  }}
                  data-testid={`deck-card-${d.id}`}
                >
                  <div style={{ fontWeight: 700, fontSize: 14 }}>{d.title}</div>
                  {d.description && (
                    <div className="muted" style={{ fontSize: 12 }}>
                      {d.description}
                    </div>
                  )}
                  <div className="muted" style={{ fontSize: 12 }}>
                    {d.workspaceKey} · {d.slides.length} slide(s)
                  </div>
                  <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginTop: 4 }}>
                    <button
                      type="button"
                      className="btn-primary"
                      disabled={busy || d.slides.length === 0}
                      onClick={() => void handleStartPlayback(d.id)}
                      data-testid={`play-deck-${d.id}`}
                    >
                      {tp.startPresentBtn}
                    </button>
                    <button type="button" onClick={() => setSelectedDeckId(d.id)}>
                      {d.slides.length} slides
                    </button>
                  </div>
                </article>
              ))
            )}
          </section>

          {canCreateDeck && (
            <section
              className="panel"
              style={{ display: 'flex', flexDirection: 'column', gap: 10, minWidth: 0 }}
            >
              <h2 style={{ margin: 0, fontSize: 16 }}>{tp.createDeckTitle}</h2>
              <form onSubmit={handleCreateDeck} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
                <label style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12 }}>
                  <span>{tp.workspaceLabel}</span>
                  <select
                    value={deckWorkspaceId}
                    onChange={(e) => setDeckWorkspaceId(e.target.value)}
                    style={{ width: '100%', maxWidth: '100%' }}
                  >
                    {workspaces
                      .filter((w) => w.callerRole === 'Editor' || w.callerRole === 'Admin')
                      .map((w) => (
                        <option key={w.id} value={w.id}>
                          {w.key} — {w.name}
                        </option>
                      ))}
                  </select>
                </label>
                <label style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12 }}>
                  <span>{tp.deckTitleLabel}</span>
                  <input
                    type="text"
                    required
                    value={deckTitle}
                    onChange={(e) => setDeckTitle(e.target.value)}
                    placeholder="e.g. Q1 Board Architecture Review"
                    style={{ width: '100%', maxWidth: '100%' }}
                  />
                </label>
                <label style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12 }}>
                  <span>{tp.deckDescLabel}</span>
                  <input
                    type="text"
                    value={deckDesc}
                    onChange={(e) => setDeckDesc(e.target.value)}
                    style={{ width: '100%', maxWidth: '100%' }}
                  />
                </label>
                <div>
                  <button type="submit" className="btn-primary" disabled={busy}>
                    {tp.createDeckBtn}
                  </button>
                </div>
              </form>
            </section>
          )}
        </div>

        {activeDeck && (
          <section
            className="panel"
            style={{ display: 'flex', flexDirection: 'column', gap: 12, minWidth: 0 }}
          >
            <h2 style={{ margin: 0, fontSize: 16 }}>
              {activeDeck.title} ({activeDeck.slides.length})
            </h2>
            {activeDeck.slides.length === 0 ? (
              <p className="muted" style={{ margin: 0 }}>
                {tp.noSlides}
              </p>
            ) : (
              <div style={{ overflowX: 'auto', maxWidth: '100%' }}>
                <table className="ash-table" style={{ width: '100%', borderCollapse: 'collapse' }}>
                  <thead>
                    <tr>
                      <th>#</th>
                      <th>{tp.slideTitleLabel}</th>
                      <th>{tp.diagramLabel}</th>
                      <th>{tp.releaseLabel}</th>
                      <th>{tp.optionalScenarioLabel}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {activeDeck.slides.map((sl) => (
                      <tr key={sl.id}>
                        <td>{sl.slideOrder}</td>
                        <td>
                          <strong>{sl.title}</strong>
                          {sl.speakerNotes && (
                            <div className="muted" style={{ fontSize: 12 }}>
                              {sl.speakerNotes}
                            </div>
                          )}
                        </td>
                        <td>{sl.diagramTitle}</td>
                        <td>
                          <span className="ash-badge">Pinned · v{sl.pinnedReleaseVersion}</span>
                        </td>
                        <td>{sl.scenarioName ?? tp.noScenarioOption}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}

            {activeDeck.canEdit && (
              <form
                onSubmit={handleAddSlide}
                style={{
                  paddingTop: 12,
                  borderTop: '1px solid var(--line)',
                  display: 'grid',
                  gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))',
                  gap: 10,
                  alignItems: 'end',
                }}
              >
                <div style={{ gridColumn: '1 / -1', fontWeight: 700, fontSize: 14 }}>{tp.addSlideTitle}</div>
                <label
                  style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}
                >
                  <span>{tp.slideTitleLabel}</span>
                  <input
                    type="text"
                    required
                    value={slideTitle}
                    onChange={(e) => setSlideTitle(e.target.value)}
                    style={{ width: '100%', maxWidth: '100%' }}
                  />
                </label>
                <label
                  style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}
                >
                  <span>{tp.diagramLabel}</span>
                  <select
                    value={slideDiagramId}
                    onChange={(e) => setSlideDiagramId(e.target.value)}
                    style={{ width: '100%', maxWidth: '100%' }}
                  >
                    {diagrams.map((d) => (
                      <option key={d.id} value={d.id}>
                        {d.title}
                      </option>
                    ))}
                  </select>
                </label>
                <label
                  style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}
                >
                  <span>{tp.releaseLabel}</span>
                  <select
                    value={slideReleaseId}
                    onChange={(e) => setSlideReleaseId(e.target.value)}
                    style={{ width: '100%', maxWidth: '100%' }}
                  >
                    {slideReleases.map((r) => (
                      <option key={r.id} value={r.id}>
                        v{r.version} ({new Date(r.publishedAt).toISOString().slice(0, 10)})
                      </option>
                    ))}
                  </select>
                </label>
                <label
                  style={{ display: 'flex', flexDirection: 'column', gap: 4, fontSize: 12, minWidth: 0 }}
                >
                  <span>{tp.optionalScenarioLabel}</span>
                  <select
                    value={slideScenarioId}
                    onChange={(e) => setSlideScenarioId(e.target.value)}
                    style={{ width: '100%', maxWidth: '100%' }}
                  >
                    <option value="">{tp.noScenarioOption}</option>
                    {scenarios.map((sc) => (
                      <option key={sc.id} value={sc.id}>
                        {sc.name}
                      </option>
                    ))}
                  </select>
                </label>
                <label
                  style={{
                    display: 'flex',
                    flexDirection: 'column',
                    gap: 4,
                    fontSize: 12,
                    minWidth: 0,
                    gridColumn: '1 / -1',
                  }}
                >
                  <span>{tp.speakerNotesLabel}</span>
                  <input
                    type="text"
                    value={speakerNotes}
                    onChange={(e) => setSpeakerNotes(e.target.value)}
                    style={{ width: '100%', maxWidth: '100%' }}
                  />
                </label>
                <div>
                  <button type="submit" className="btn-primary" disabled={busy || !slideReleaseId}>
                    {tp.addSlideBtn}
                  </button>
                </div>
              </form>
            )}
          </section>
        )}
      </main>
    </AppShell>
  );
}
