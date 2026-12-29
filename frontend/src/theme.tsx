import { useEffect, useState } from 'react';

export type ThemeMode = 'light' | 'dark';

const STORAGE_KEY = 'ie:theme';
const THEME_EVENT = 'ie:theme-changed';

export function getInitialTheme(): ThemeMode {
  try {
    const stored = globalThis.localStorage?.getItem(STORAGE_KEY);
    if (stored === 'light' || stored === 'dark') return stored;
  } catch {
    // Ignore storage unavailability in restricted contexts.
  }
  return 'light';
}

export function applyTheme(mode: ThemeMode) {
  if (typeof document !== 'undefined') {
    document.documentElement.dataset.theme = mode;
  }
  try {
    globalThis.localStorage?.setItem(STORAGE_KEY, mode);
  } catch {
    // Ignore storage unavailability in restricted contexts.
  }
  if (typeof window !== 'undefined') {
    window.dispatchEvent(new CustomEvent(THEME_EVENT, { detail: mode }));
  }
}

export function useTheme() {
  const [theme, setThemeState] = useState<ThemeMode>(() => {
    const initial = getInitialTheme();
    if (typeof document !== 'undefined') {
      document.documentElement.dataset.theme = initial;
    }
    return initial;
  });

  useEffect(() => {
    document.documentElement.dataset.theme = theme;
  }, [theme]);

  useEffect(() => {
    const onChanged = (event: Event) => {
      const next = (event as CustomEvent<ThemeMode>).detail;
      if (next === 'light' || next === 'dark') setThemeState(next);
    };
    window.addEventListener(THEME_EVENT, onChanged);
    return () => window.removeEventListener(THEME_EVENT, onChanged);
  }, []);

  const toggleTheme = () => {
    const next: ThemeMode = theme === 'light' ? 'dark' : 'light';
    setThemeState(next);
    applyTheme(next);
  };

  const setTheme = (next: ThemeMode) => {
    setThemeState(next);
    applyTheme(next);
  };

  return { theme, setTheme, toggleTheme };
}
