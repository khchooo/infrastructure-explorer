import { useEffect, useState } from 'react';
import { enCatalog, type TranslationCatalog } from './translations/en';
import { hyCatalog } from './translations/hy';
import { ruCatalog } from './translations/ru';

export type Locale = 'en' | 'hy' | 'ru';

export const SUPPORTED_LOCALES: readonly { code: Locale; shortLabel: string; nativeName: string }[] = [
  { code: 'en', shortLabel: 'EN', nativeName: 'English' },
  { code: 'hy', shortLabel: 'ՀՅ', nativeName: 'Հայերեն' },
  { code: 'ru', shortLabel: 'РУ', nativeName: 'Русский' },
] as const;

export const TRANSLATIONS: Record<Locale, TranslationCatalog> = {
  en: enCatalog,
  hy: hyCatalog,
  ru: ruCatalog,
};

const STORAGE_KEY = 'ie:locale';
const LOCALE_EVENT = 'ie:locale-change';

function isLocale(value: string | null): value is Locale {
  return value === 'en' || value === 'hy' || value === 'ru';
}

export function getInitialLocale(): Locale {
  try {
    const param = new URLSearchParams(location.search).get('lang');
    if (isLocale(param)) return param;
    const stored = localStorage.getItem(STORAGE_KEY);
    if (isLocale(stored)) return stored;
  } catch {
    // Ignore storage access errors in restricted environments.
  }
  return 'en';
}

export function setActiveLocale(next: Locale) {
  try {
    localStorage.setItem(STORAGE_KEY, next);
  } catch {
    // Ignore storage access errors.
  }
  document.documentElement.lang = next;
  window.dispatchEvent(new CustomEvent<Locale>(LOCALE_EVENT, { detail: next }));
}

export function useLocale() {
  const [locale, setLocaleState] = useState<Locale>(() => getInitialLocale());

  useEffect(() => {
    document.documentElement.lang = locale;
    const onEvent = (event: Event) => {
      const next = (event as CustomEvent<Locale>).detail;
      if (isLocale(next)) setLocaleState(next);
    };
    window.addEventListener(LOCALE_EVENT, onEvent);
    return () => window.removeEventListener(LOCALE_EVENT, onEvent);
  }, [locale]);

  const changeLocale = (next: Locale) => {
    setLocaleState(next);
    setActiveLocale(next);
  };

  return {
    locale,
    setLocale: changeLocale,
    messages: TRANSLATIONS[locale],
  };
}

export function LocaleSwitcher({
  locale,
  onChange,
  label,
}: {
  locale: Locale;
  onChange: (next: Locale) => void;
  label: string;
}) {
  return (
    <fieldset className="locale-switcher" aria-label={label} data-testid="locale-switcher">
      {SUPPORTED_LOCALES.map((item) => (
        <button
          key={item.code}
          type="button"
          className="locale-btn"
          aria-pressed={locale === item.code}
          title={item.nativeName}
          data-testid={`locale-${item.code}`}
          onClick={() => onChange(item.code)}
        >
          {item.shortLabel}
        </button>
      ))}
    </fieldset>
  );
}
