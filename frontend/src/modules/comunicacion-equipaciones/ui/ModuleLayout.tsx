import type { ReactNode } from 'react';
import { NavLink } from 'react-router-dom';
import { useTheme } from '../../../shared/providers/ThemeProvider';
import type { ThemeMode } from '../../../shared/providers/ThemeProvider';
import type { DemoProfile } from '../api/apiClient';
import es from '../i18n/es.json';

export type ViewportMode = 'movil' | 'pc';

export interface ModuleLayoutProps {
  title: string;
  subtitle?: string;
  view: ViewportMode;
  onViewChange: (view: ViewportMode) => void;
  profile: DemoProfile;
  onProfileChange: (profile: DemoProfile) => void;
  children: ReactNode;
}

const THEME_MODES: ThemeMode[] = ['claro', 'oscuro', 'contraste', 'auto'];
const PROFILES: DemoProfile[] = [
  'public',
  'player',
  'tutor',
  'coach',
  'kit_staff',
  'communications_staff',
  'club_admin'
];

const NAV_ITEMS = [
  { to: '/noticias', label: es.nav.noticias, short: 'N' },
  { to: '/quiero-unirme', label: es.nav.unirme, short: '+' },
  { to: '/avisos', label: es.nav.avisos, short: 'A' },
  { to: '/equipaciones', label: es.nav.equipaciones, short: 'E' }
];

export function ModuleLayout({
  title,
  subtitle,
  view,
  onViewChange,
  profile,
  onProfileChange,
  children
}: ModuleLayoutProps) {
  const { mode, resolvedMode, setMode, resetTheme } = useTheme();

  return (
    <>
      <div className="demo" role="region" aria-label={es.demo.tag}>
        <span className="tag">{es.demo.tag}</span>

        <div className="seg" role="radiogroup" aria-label={es.demo.viewLabel}>
          <label>
            <input
              type="radio"
              name="g4-vista"
              value="movil"
              checked={view === 'movil'}
              onChange={() => onViewChange('movil')}
            />
            <span>{es.demo.viewMobile}</span>
          </label>
          <label>
            <input
              type="radio"
              name="g4-vista"
              value="pc"
              checked={view === 'pc'}
              onChange={() => onViewChange('pc')}
            />
            <span>{es.demo.viewDesktop}</span>
          </label>
        </div>

        <div className="field">
          <label htmlFor="g4-profile-select">{es.demo.profileLabel}</label>
          <select
            id="g4-profile-select"
            className="input"
            value={profile}
            onChange={(e) => onProfileChange(e.target.value as DemoProfile)}
          >
            {PROFILES.map((p) => (
              <option key={p} value={p}>
                {es.demo.profiles[p]}
              </option>
            ))}
          </select>
        </div>

        <div className="field">
          <label htmlFor="g4-theme-select">{es.demo.themeLabel}</label>
          <select
            id="g4-theme-select"
            className="input"
            value={mode}
            onChange={(e) => setMode(e.target.value as ThemeMode)}
          >
            {THEME_MODES.map((m) => (
              <option key={m} value={m}>
                {es.themes[m]}
              </option>
            ))}
          </select>
        </div>

        <button type="button" className="btn btn--outline btn--sm" onClick={resetTheme}>
          {es.demo.resetTheme}
        </button>

        <span className="hint">
          {es.demo.hint} ({es.themes[mode]}
          {mode === 'auto' ? ` → ${es.themes[resolvedMode]}` : ''})
        </span>
      </div>

      {view === 'movil' ? (
        <div className="stage-m">
          <div className="phone">
            <header className="m-head">
              <span className="logo" aria-hidden="true">VR</span>
              <div className="tt">
                <h1>{title}</h1>
                <div className="sub">{subtitle ?? es.club.name}</div>
              </div>
            </header>

            <main id="g4-main-content" className="m-main" tabIndex={-1}>
              {children}
            </main>

            <nav className="m-nav" aria-label={es.nav.mainLabel}>
              {NAV_ITEMS.map((item) => (
                <NavLink key={item.to} to={item.to} className="m-nav-link">
                  <span className="ico" aria-hidden="true">{item.short}</span>
                  <span>{item.label}</span>
                </NavLink>
              ))}
            </nav>
          </div>
        </div>
      ) : (
        <div className="pc">
          <aside className="side" aria-label={es.nav.desktopMenuLabel}>
            <div className="brandrow">
              <span className="logo" aria-hidden="true">VR</span>
              <div>
                <b>{es.club.name}</b>
                <span>{es.club.moduleTitle}</span>
              </div>
            </div>

            {NAV_ITEMS.map((item) => (
              <NavLink key={item.to} to={item.to} className="nav">
                <span>{item.label}</span>
              </NavLink>
            ))}

            <div className="foot">
              {es.demo.profileLabel}:<br />
              <b>{es.demo.profiles[profile]}</b>
            </div>
          </aside>

          <div className="pc-main">
            <div className="topbar">
              <div className="crumb">
                <span className="muted">{es.club.moduleTitle}</span> › <b>{title}</b>
              </div>
              <span className="badge badge--info">{es.demo.profiles[profile]}</span>
            </div>

            <main id="g4-main-content" className="pc-content" tabIndex={-1}>
              <div className="ptitle">
                <h1>{title}</h1>
                {subtitle && <p>{subtitle}</p>}
              </div>
              {children}
            </main>
          </div>
        </div>
      )}
    </>
  );
}