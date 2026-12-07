import { createContext, useContext, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';

export type ThemeMode = 'claro' | 'oscuro' | 'contraste' | 'auto';
export type ResolvedTheme = 'claro' | 'oscuro' | 'contraste';

interface ThemeContextValue {
  mode: ThemeMode;
  resolvedMode: ResolvedTheme;
  setMode: (mode: ThemeMode) => void;
  resetTheme: () => void;
}

const STORAGE_KEY = 'vrc-g4-theme-mode';
const ThemeContext = createContext<ThemeContextValue | null>(null);

function getSystemTheme(): 'claro' | 'oscuro' {
  if (typeof window === 'undefined' || !window.matchMedia) {
    return 'claro';
  }
  return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'oscuro' : 'claro';
}

function readStoredMode(): ThemeMode {
  try {
    const saved = localStorage.getItem(STORAGE_KEY);
    if (saved === 'claro' || saved === 'oscuro' || saved === 'contraste' || saved === 'auto') {
      return saved;
    }
  } catch {
    // Storage no disponible
  }
  return 'claro';
}

export function ThemeProvider({ children }: { children: ReactNode }) {
  const [mode, setModeState] = useState<ThemeMode>(readStoredMode);
  const [systemTheme, setSystemTheme] = useState<'claro' | 'oscuro'>(getSystemTheme);

  useEffect(() => {
    if (typeof window === 'undefined' || !window.matchMedia) return;
    const mq = window.matchMedia('(prefers-color-scheme: dark)');
    const onChange = (event: MediaQueryListEvent) => {
      setSystemTheme(event.matches ? 'oscuro' : 'claro');
    };
    mq.addEventListener('change', onChange);
    return () => mq.removeEventListener('change', onChange);
  }, []);

  const resolvedMode: ResolvedTheme = mode === 'auto' ? systemTheme : mode;

  useEffect(() => {
    document.documentElement.dataset.modo = resolvedMode;
    try {
      localStorage.setItem(STORAGE_KEY, mode);
    } catch {
      // Storage no disponible
    }
  }, [mode, resolvedMode]);

  const value = useMemo<ThemeContextValue>(
    () => ({
      mode,
      resolvedMode,
      setMode: (nextMode) => setModeState(nextMode),
      resetTheme: () => setModeState('claro')
    }),
    [mode, resolvedMode]
  );

  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>;
}

// eslint-disable-next-line react-refresh/only-export-components
export function useTheme(): ThemeContextValue {
  const ctx = useContext(ThemeContext);
  if (!ctx) {
    throw new Error('useTheme debe usarse dentro de ThemeProvider.');
  }
  return ctx;
}