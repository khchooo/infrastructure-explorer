import { useEffect, useRef, useState } from 'react';
import { portfolioApi } from '../api/client';
import type { GlobalSearchResultDto } from '../api/types';
import { useLocale } from '../i18n/locales';

export function GlobalSearchModal({
  open,
  user,
  onClose,
}: {
  open: boolean;
  user: string;
  onClose: () => void;
}) {
  const { messages } = useLocale();
  const s = messages.shell;
  const [query, setQuery] = useState('');
  const [results, setResults] = useState<GlobalSearchResultDto | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    if (!open) return;
    requestAnimationFrame(() => inputRef.current?.focus());
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') onClose();
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [open, onClose]);

  useEffect(() => {
    if (!open || !user) return;
    let active = true;
    const timer = setTimeout(() => {
      setLoading(true);
      setError('');
      portfolioApi
        .globalSearch(user, query, 12)
        .then((res) => {
          if (active) setResults(res);
        })
        .catch((err: Error) => {
          if (active) setError(err.message);
        })
        .finally(() => {
          if (active) setLoading(false);
        });
    }, 120);
    return () => {
      active = false;
      clearTimeout(timer);
    };
  }, [open, user, query]);

  if (!open) return null;

  const hasAny =
    (results?.objects.length ?? 0) > 0 ||
    (results?.diagrams.length ?? 0) > 0 ||
    (results?.apis.length ?? 0) > 0;

  return (
    <div
      className="ash-modal-backdrop"
      role="dialog"
      aria-modal="true"
      aria-label={s.navGlobalSearch}
      data-testid="global-search-modal"
      onClick={(e) => {
        if (e.target === e.currentTarget) onClose();
      }}
      onKeyDown={(e) => {
        if (e.key === 'Escape') onClose();
      }}
    >
      <div className="ash-modal">
        <div className="inline-row" style={{ justifyContent: 'space-between' }}>
          <input
            ref={inputRef}
            type="search"
            style={{ flex: 1 }}
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            placeholder={s.globalSearchPlaceholder}
            aria-label={s.globalSearchPlaceholder}
            data-testid="global-search-input"
          />
          <button type="button" onClick={onClose}>
            {s.close}
          </button>
        </div>

        {error && (
          <p className="banner banner-error" role="alert" style={{ marginTop: 10 }}>
            {error}
          </p>
        )}

        {loading && (
          <p className="muted" style={{ marginTop: 12 }}>
            {messages.common.loading}
          </p>
        )}

        {!loading && results && !hasAny && (
          <p className="muted" style={{ marginTop: 12 }}>
            {s.globalSearchEmpty}
          </p>
        )}

        {results && results.objects.length > 0 && (
          <section className="ash-search-group" aria-label={s.globalSearchObjects}>
            <span className="eyebrow">
              {s.globalSearchObjects} ({results.objects.length})
            </span>
            {results.objects.map((obj) => (
              <button
                key={obj.id}
                type="button"
                className="ash-search-item"
                onClick={() => {
                  onClose();
                  location.assign(
                    `/object-detail?id=${encodeURIComponent(obj.id)}&user=${encodeURIComponent(user)}`,
                  );
                }}
              >
                <span>
                  <strong>{obj.title}</strong> <small className="obj-key">{obj.objectKey}</small>
                </span>
                <span className="ash-nav-pill">
                  {obj.objectTypeKey} · {obj.workspaceKey}
                </span>
              </button>
            ))}
          </section>
        )}

        {results && results.diagrams.length > 0 && (
          <section className="ash-search-group" aria-label={s.globalSearchDiagrams}>
            <span className="eyebrow">
              {s.globalSearchDiagrams} ({results.diagrams.length})
            </span>
            {results.diagrams.map((d) => (
              <button
                key={d.id}
                type="button"
                className="ash-search-item"
                onClick={() => {
                  onClose();
                  if (d.activeRelease) {
                    location.assign(
                      `/diagram?id=${encodeURIComponent(d.id)}&release=${encodeURIComponent(d.activeRelease)}&user=${encodeURIComponent(user)}`,
                    );
                  } else {
                    location.assign(
                      `/builder?diagram=${encodeURIComponent(d.id)}&mode=draft&user=${encodeURIComponent(user)}`,
                    );
                  }
                }}
              >
                <strong>{d.title}</strong>
                <span className="ash-nav-pill">{d.workspaceKey}</span>
              </button>
            ))}
          </section>
        )}

        {results && results.apis.length > 0 && (
          <section className="ash-search-group" aria-label={s.globalSearchApis}>
            <span className="eyebrow">
              {s.globalSearchApis} ({results.apis.length})
            </span>
            {results.apis.map((api) => (
              <button
                key={api.id}
                type="button"
                className="ash-search-item"
                onClick={() => {
                  onClose();
                  location.assign(
                    `/object-detail?id=${encodeURIComponent(api.providerObjectId)}&user=${encodeURIComponent(user)}`,
                  );
                }}
              >
                <span>
                  <strong>{api.name}</strong> <small className="obj-key">{api.apiKey}</small>
                </span>
                <span className="ash-nav-pill">
                  {api.protocol} · {api.providerObjectKey}
                </span>
              </button>
            ))}
          </section>
        )}
      </div>
    </div>
  );
}
