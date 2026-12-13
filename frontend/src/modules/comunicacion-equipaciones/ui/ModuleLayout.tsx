import { useEffect, useState } from 'react';
import type { ReactNode } from 'react';
import { NavLink, useNavigate } from 'react-router-dom';
import { useTheme } from '../../../shared/providers/ThemeProvider';
import type { ThemeMode } from '../../../shared/providers/ThemeProvider';
import { ProtoIcon } from '../../../shared/design-system/Icons';
import type { ProtoIconName } from '../../../shared/design-system/Icons';
import { AVISOS_SYNC_EVENT, apiClient, getReadAvisoIds } from '../api/apiClient';
import type { Aviso, DemoProfile } from '../api/apiClient';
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

const MOBILE_NAV_ITEMS: Array<{ to: string; label: string; icon: ProtoIconName }> = [
  { to: '/inicio', label: 'Inicio', icon: 'home' },
  { to: '/calendario', label: 'Calendario', icon: 'calendar' },
  { to: '/cuotas', label: 'Cuotas', icon: 'card' },
  { to: '/noticias', label: es.nav.noticias, icon: 'news' },
  { to: '/perfil', label: 'Perfil', icon: 'user' }
];

const PC_NAV_ITEMS: Array<{ to: string; label: string; icon: ProtoIconName }> = [
  { to: '/inicio', label: 'Inicio', icon: 'home' },
  { to: '/equipos', label: 'Equipos', icon: 'users' },
  { to: '/equipaciones', label: es.nav.equipaciones, icon: 'shirt' },
  { to: '/avisos', label: 'Comunicación', icon: 'megaphone' },
  { to: '/socios', label: 'Socios y patrocinadores', icon: 'card' },
  { to: '/tienda', label: 'Tienda y stock', icon: 'bag' },
  { to: '/operaciones', label: 'Operaciones y facturación', icon: 'receipt' },
  { to: '/instalaciones', label: 'Instalaciones', icon: 'pin' },
  { to: '/admin', label: 'Administración', icon: 'settings' }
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
  const navigate = useNavigate();
  const [sheetOpen, setSheetOpen] = useState(false);
  const [demoOpen, setDemoOpen] = useState(false);
  const [avisos, setAvisos] = useState<Aviso[]>([]);
  const [readIds, setReadIds] = useState<string[]>(() => getReadAvisoIds(profile));

  useEffect(() => {
    let active = true;
    async function loadAvisos() {
      if (profile === 'public') {
        if (active) {
          setAvisos([]);
          setReadIds([]);
        }
        return;
      }
      if (active) {
        setReadIds(getReadAvisoIds(profile));
      }
      try {
        const res = await apiClient.listAvisos(true);
        if (active) setAvisos(res.items);
      } catch {
        if (active) setAvisos([]);
      }
    }
    void loadAvisos();

    const onSync = () => {
      if (!active) return;
      setReadIds(getReadAvisoIds(profile));
      void loadAvisos();
    };
    window.addEventListener(AVISOS_SYNC_EVENT, onSync);
    return () => {
      active = false;
      window.removeEventListener(AVISOS_SYNC_EVENT, onSync);
    };
  }, [profile]);

  const unreadCount = avisos.filter((a) => !readIds.includes(a.id)).length;
  const isMobileOnlyProfile = profile === 'public' || profile === 'player' || profile === 'tutor';
  const effectiveView: ViewportMode = view === 'pc' && isMobileOnlyProfile ? 'movil' : view;

  return (
    <>
      {!demoOpen ? (
        <button
          type="button"
          className="demo-toggle"
          data-testid="demo-toggle"
          aria-expanded="false"
          aria-controls="g4-demo-bar"
          aria-label="Demo: abrir controles de demostración"
          onClick={() => setDemoOpen(true)}
        >
          <span aria-hidden="true">⚙️</span>
          <span>Demo</span>
        </button>
      ) : (
      <div id="g4-demo-bar" className="demo" role="region" aria-label={es.demo.tag}>
        <span className="tag">{es.demo.tag}</span>

        <div className="seg" role="radiogroup" aria-label={es.demo.viewLabel}>
          <label>
            <input
              type="radio"
              name="g4-vista"
              value="movil"
              checked={effectiveView === 'movil'}
              onChange={() => onViewChange('movil')}
            />
            <span>{es.demo.viewMobile}</span>
          </label>
          <label>
            <input
              type="radio"
              name="g4-vista"
              value="pc"
              checked={effectiveView === 'pc'}
              onChange={() => {
                onViewChange('pc');
                if (isMobileOnlyProfile) {
                  onProfileChange('club_admin');
                }
              }}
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
            onChange={(e) => {
              const nextProfile = e.target.value as DemoProfile;
              onProfileChange(nextProfile);
              if (nextProfile === 'public' || nextProfile === 'player' || nextProfile === 'tutor') {
                onViewChange('movil');
              }
            }}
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

        <button
          type="button"
          className="btn btn--outline btn--sm"
          aria-label="Cerrar controles de demostración"
          onClick={() => setDemoOpen(false)}
        >
          ✕ Cerrar
        </button>
      </div>
      )}

      {effectiveView === 'movil' ? (
        <div className="stage-m">
          <div className="phone">
            <header className="m-head">
              <span className="logo" aria-hidden="true">CR</span>
              <div className="tt">
                <h1>{title}</h1>
                <div className="sub">{subtitle ?? es.club.name}</div>
              </div>
              <button
                type="button"
                className="icon-btn"
                onClick={() => setSheetOpen(true)}
                aria-label={`Notificaciones${unreadCount > 0 ? `, ${unreadCount} disponibles` : ''}`}
              >
                <ProtoIcon name="bell" />
                {unreadCount > 0 && (
                  <span className="dotn" aria-hidden="true">
                    {unreadCount}
                  </span>
                )}
              </button>
            </header>

            <main id="g4-main-content" className="m-main" tabIndex={-1}>
              {children}
            </main>

            <nav className="m-nav" aria-label={es.nav.mainLabel}>
              {MOBILE_NAV_ITEMS.map((item) => (
                <NavLink key={item.to} to={item.to} className="m-nav-link">
                  <span className="ico">
                    <ProtoIcon name={item.icon} />
                  </span>
                  <span>{item.label}</span>
                </NavLink>
              ))}
            </nav>

            {sheetOpen && (
              <div
                className="scrim"
                role="presentation"
                onClick={(e) => {
                  if (e.target === e.currentTarget) setSheetOpen(false);
                }}
              >
                <div className="sheet" role="dialog" aria-modal="true" aria-label="Notificaciones">
                  <div className="sheet-h">
                    <h2>Notificaciones</h2>
                    <button
                      type="button"
                      className="icon-btn"
                      onClick={() => setSheetOpen(false)}
                      aria-label="Cerrar notificaciones"
                    >
                      <ProtoIcon name="x" />
                    </button>
                  </div>

                  {profile === 'public' ? (
                    <div className="alert alert--info" role="status">
                      <ProtoIcon name="info" />
                      <div className="tx">
                        <strong>Sin notificaciones</strong>
                        <span>Inicia sesión con un perfil del club para ver tus avisos personalizados.</span>
                      </div>
                    </div>
                  ) : avisos.length === 0 ? (
                    <div className="alert alert--info" role="status">
                      <ProtoIcon name="info" />
                      <div className="tx">
                        <strong>Sin notificaciones</strong>
                        <span>Cuando el club publique avisos para ti, los verás aquí.</span>
                      </div>
                    </div>
                  ) : (
                    <div className="stack">
                      {avisos.map((av) => (
                        <button
                          key={av.id}
                          type="button"
                          className="li"
                          onClick={() => {
                            setSheetOpen(false);
                            navigate('/avisos');
                          }}
                        >
                          <span className="avatar" aria-hidden="true">
                            <ProtoIcon name="megaphone" />
                          </span>
                          <span className="tx">
                            <span className="t">{av.titulo}</span>
                            <span className="m">
                              {new Date(av.creadoEn).toLocaleDateString('es-ES', {
                                day: '2-digit',
                                month: 'short'
                              })}{' '}
                              · {av.mensaje}
                            </span>
                          </span>
                          <ProtoIcon name="next" />
                        </button>
                      ))}
                    </div>
                  )}

                  <button
                    type="button"
                    className="btn btn--outline btn--block"
                    onClick={() => {
                      setSheetOpen(false);
                      navigate('/avisos');
                    }}
                  >
                    Abrir centro de avisos
                  </button>
                </div>
              </div>
            )}
          </div>
        </div>
      ) : (
        <div className="pc">
          <aside className="side" aria-label={es.nav.desktopMenuLabel}>
            <div className="brandrow">
              <span className="logo" aria-hidden="true">CR</span>
              <div>
                <b>{es.club.name}</b>
                <span>Gestión del club</span>
              </div>
            </div>

            {PC_NAV_ITEMS.map((item) => (
              <NavLink key={item.to} to={item.to} className="nav">
                <ProtoIcon name={item.icon} />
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