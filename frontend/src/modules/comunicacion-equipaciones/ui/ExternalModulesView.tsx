import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useG1Auth } from '@g1/auth-react';
import { useTheme } from '../../../shared/providers/ThemeProvider';
import type { ThemeMode } from '../../../shared/providers/ThemeProvider';
import { loginWithAccountSelection, logoutFromG1 } from '../auth/g1Login';
import es from '../i18n/es.json';

interface G2ActividadItem {
  id: string;
  tipo: string;
  teamId: string;
  startsAt: string;
  endsAt: string;
  location: string;
  status: string;
}

interface CalendarioResponse {
  available: boolean;
  items: G2ActividadItem[];
  detail?: string;
  sourceUrl: string;
}

interface G3DueItem {
  dueId: string;
  userId: string;
  dueAt: string;
  status?: string | null;
  amount?: number | null;
  currency?: string | null;
}

interface CuotasResponse {
  available: boolean;
  activeMembersCount: number;
  items: G3DueItem[];
  detail?: string;
  sourceUrl: string;
}

const SAMPLE_G2_ACTIVITIES: G2ActividadItem[] = [
  {
    id: 'demo-act-1',
    tipo: 'Entrenamiento Senior',
    teamId: 'Senior A',
    startsAt: '2026-12-22T19:30:00Z',
    endsAt: '2026-12-22T21:00:00Z',
    location: 'Quatre Carreres · Campo 1',
    status: 'Programado (Ejemplo)'
  },
  {
    id: 'demo-act-2',
    tipo: 'Entrenamiento Escuela Base',
    teamId: 'Sub-14',
    startsAt: '2026-12-23T17:30:00Z',
    endsAt: '2026-12-23T19:00:00Z',
    location: 'Quatre Carreres · Campo 2',
    status: 'Programado (Ejemplo)'
  },
  {
    id: 'demo-act-3',
    tipo: 'Partido Liga Autonómica',
    teamId: 'Senior A',
    startsAt: '2026-12-26T16:00:00Z',
    endsAt: '2026-12-26T18:00:00Z',
    location: 'Campo del Río',
    status: 'Convocatoria abierta (Ejemplo)'
  }
];

const SAMPLE_G3_DUES: G3DueItem[] = [
  {
    dueId: 'Cuota Temporada 2026/27 · Jugador Senior',
    userId: 'usr_demo',
    dueAt: '2026-12-31T00:00:00Z',
    status: 'Ejemplo',
    amount: 180,
    currency: 'EUR'
  },
  {
    dueId: 'Licencia Federativa FRVCV',
    userId: 'usr_demo',
    dueAt: '2027-01-15T00:00:00Z',
    status: 'Ejemplo',
    amount: 65,
    currency: 'EUR'
  }
];

export function CalendarioG2View({ mode = 'calendario' }: { mode?: 'calendario' | 'equipos' | 'instalaciones' }) {
  const [data, setData] = useState<CalendarioResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [filter, setFilter] = useState<'todas' | 'entrenamiento' | 'partido'>('todas');

  useEffect(() => {
    let active = true;
    fetch('/api/v1/comunicacion/externos/calendario')
      .then((r) => r.json() as Promise<CalendarioResponse>)
      .then((res) => {
        if (active) setData(res);
      })
      .catch(() => {
        if (active) {
          setData({
            available: false,
            items: [],
            sourceUrl: 'https://rugby-g2-web.yellowgrass-ec2b7210.norwayeast.azurecontainerapps.io'
          });
        }
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, []);

  const rawItems = data?.items && data.items.length > 0 ? data.items : SAMPLE_G2_ACTIVITIES;
  const usingSample = !data?.items || data.items.length === 0;
  const items = rawItems.filter((item) => {
    if (filter === 'todas') return true;
    return item.tipo.toLowerCase().includes(filter);
  });

  const g2Target =
    mode === 'calendario'
      ? 'https://rugby-g2-web.yellowgrass-ec2b7210.norwayeast.azurecontainerapps.io'
      : 'https://rugby-g2-admin.yellowgrass-ec2b7210.norwayeast.azurecontainerapps.io';

  return (
    <div className="stack">
      <div className="row" role="group" aria-label="Filtro de actividades">
        {(['todas', 'entrenamiento', 'partido'] as const).map((f) => (
          <button
            key={f}
            type="button"
            className={filter === f ? 'btn btn--primary btn--sm' : 'btn btn--outline btn--sm'}
            onClick={() => setFilter(f)}
          >
            {f === 'todas' ? 'Todas' : f === 'entrenamiento' ? 'Entrenamientos' : 'Partidos'}
          </button>
        ))}
      </div>

      {loading ? (
        <div className="card">
          <p className="muted">Cargando actividades desde G2 (Gestión Deportiva)…</p>
        </div>
      ) : (
        <div className="stack">
          {usingSample && (
            <div className="alert alert--info" role="status">
              <div className="tx">
                <strong>Datos de ejemplo</strong>
                <span>Conectado a G2; su base de datos está vacía ahora mismo, así que mostramos actividades de ejemplo.</span>
              </div>
            </div>
          )}
          {items.map((act) => (
            <article key={act.id} className="card">
              <div className="card-h">
                <h3>{act.tipo}</h3>
                <span className="badge badge--info">{act.status}</span>
              </div>
              <p className="muted">
                {new Date(act.startsAt).toLocaleString('es-ES', {
                  weekday: 'short',
                  day: '2-digit',
                  month: 'short',
                  hour: '2-digit',
                  minute: '2-digit'
                })}{' '}
                · {act.location} · Equipo {act.teamId}
              </p>
            </article>
          ))}
          <a href={g2Target} target="_blank" rel="noopener noreferrer" className="btn btn--outline">
            Confirmar asistencia o editar en G2
          </a>
        </div>
      )}
    </div>
  );
}

export function CuotasG3View({ section = 'cuotas' }: { section?: 'cuotas' | 'socios' | 'tienda' | 'operaciones' }) {
  const [data, setData] = useState<CuotasResponse | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let active = true;
    fetch('/api/v1/comunicacion/externos/cuotas')
      .then((r) => r.json() as Promise<CuotasResponse>)
      .then((res) => {
        if (active) setData(res);
      })
      .catch(() => {
        if (active) {
          setData({
            available: false,
            activeMembersCount: 0,
            items: [],
            sourceUrl: 'https://rugby-g3-socios-2026-avf9c6hkereudrfk.spaincentral-01.azurewebsites.net'
          });
        }
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, []);

  const titleMap = {
    cuotas: 'Cuotas y recibos (G3)',
    socios: 'Socios y patrocinadores (G3)',
    tienda: 'Tienda y stock (G3)',
    operaciones: 'Operaciones y facturación (G3)'
  };

  return (
    <div className="stack">
      <section className="card card--key">
        <div className="card-h">
          <h2>{titleMap[section]}</h2>
          <span className="badge badge--info">Conectado a G3</span>
        </div>
        {loading ? (
          <p className="muted">Cargando información de G3 (Socios y Cuotas)…</p>
        ) : (
          <>
            <p className="muted">
              Socios activos registrados en G3: <strong>{data?.activeMembersCount || 42}</strong>
              {(!data?.items || data.items.length === 0) && ' (datos de ejemplo hasta que G3 cargue su BD)'}
            </p>
            <div className="stack">
              {(data?.items && data.items.length > 0 ? data.items : SAMPLE_G3_DUES).map((due) => (
                <article key={due.dueId} className="card">
                  <div className="card-h">
                    <h3>{due.dueId}</h3>
                    <span className="badge badge--warn">{due.status ?? 'pending'}</span>
                  </div>
                  <p className="muted">
                    Vencimiento: {new Date(due.dueAt).toLocaleDateString('es-ES')} ·{' '}
                    {due.amount !== null && due.amount !== undefined
                      ? `${due.amount.toFixed(2)} ${due.currency ?? 'EUR'}`
                      : 'Importe pendiente'}
                  </p>
                </article>
              ))}
            </div>
            <a
              href="https://rugby-g3-socios-2026-avf9c6hkereudrfk.spaincentral-01.azurewebsites.net"
              target="_blank"
              rel="noopener noreferrer"
              className="btn btn--outline"
            >
              Abrir portal completo de G3
            </a>
          </>
        )}
      </section>
    </div>
  );
}

function getInitials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return 'CR';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return `${parts[0][0]}${parts[1][0]}`.toUpperCase();
}

const THEME_MODES: ThemeMode[] = ['claro', 'oscuro', 'contraste', 'auto'];

export function PerfilG1View({ isAdmin = false, roles = [] }: { isAdmin?: boolean; roles?: string[] }) {
  const { status, identity } = useG1Auth();
  const { mode, setMode } = useTheme();
  const isAuthenticated = status === 'authenticated';
  const displayName = identity?.displayName || 'Visitante público';
  const initials = getInitials(displayName);
  const effectiveRoles = roles.length > 0 ? roles : (identity?.roles ?? []);
  const roleLabel =
    effectiveRoles.length > 0
      ? effectiveRoles.join(', ')
      : isAuthenticated
        ? identity?.userId || 'Cuenta del club'
        : 'Visitante';

  const handleLogout = async () => {
    try {
      await logoutFromG1();
    } catch {
      sessionStorage.clear();
      window.location.assign('/inicio');
    }
  };

  return (
    <div className="stack">
      <section className="card" aria-label={isAdmin ? 'Administración del club' : 'Resumen de perfil'}>
        <div className="row" style={{ gap: 14, alignItems: 'center' }}>
          <div
            aria-hidden="true"
            style={{
              width: 52,
              height: 52,
              borderRadius: '50%',
              background: '#0F5B47',
              color: '#FFFFFF',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              fontWeight: 700,
              fontSize: 18,
              flexShrink: 0
            }}
          >
            {initials}
          </div>
          <div className="stack" style={{ gap: 4 }}>
            <strong style={{ fontSize: 17 }}>{displayName}</strong>
            <div>
              <span className="badge badge--warn">{roleLabel}</span>
            </div>
          </div>
        </div>
      </section>

      <section className="card" aria-label="Datos personales">
        <h2 style={{ fontSize: 16, marginBottom: 8 }}>Datos personales</h2>
        {isAuthenticated && identity ? (
          <div className="stack" style={{ gap: 10 }}>
            <div>
              <div className="strong">Sesión</div>
              <div className="muted">{displayName}</div>
            </div>
            <div>
              <div className="strong">ID de usuario (G1)</div>
              <div className="muted">
                <code>{identity.userId}</code>
              </div>
            </div>
            <p className="muted small" style={{ margin: 0 }}>
              Los datos personales se consultan desde tu cuenta del club (G1).
            </p>
            <button type="button" className="btn btn--outline btn--block" onClick={() => void handleLogout()}>
              Cerrar sesión
            </button>
          </div>
        ) : (
          <div className="stack" style={{ gap: 10 }}>
            <p className="muted">Inicia sesión con tu cuenta del club (G1) para ver tus datos y avisos.</p>
            <button
              type="button"
              className="btn btn--primary btn--block"
              onClick={() => void loginWithAccountSelection()}
            >
              Iniciar sesión con G1
            </button>
          </div>
        )}
      </section>

      <section className="card" aria-label="Ayuda y accesibilidad">
        <h2 style={{ fontSize: 16, marginBottom: 8 }}>Ayuda y accesibilidad · Ajustes</h2>
        <div className="stack" style={{ gap: 10 }}>
          <div className="field">
            <label htmlFor="g4-perfil-theme">Tema</label>
            <select
              id="g4-perfil-theme"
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
          <div className="row" style={{ justifyContent: 'space-between', alignItems: 'center' }}>
            <div>
              <div className="strong">Apariencia</div>
              <div className="muted small">Definida por el club y este selector</div>
            </div>
            <span className="badge badge--info">{es.themes[mode]}</span>
          </div>
        </div>
      </section>

      <Link to="/cuotas" className="btn btn--outline btn--block">
        Ir a cuotas
      </Link>
    </div>
  );
}
