import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ProtoIcon } from '../../../shared/design-system/Icons';
import { apiClient } from '../api/apiClient';
import type { Aviso, DemoProfile } from '../api/apiClient';
import type { ViewportMode } from './ModuleLayout';

interface HomeInicioProps {
  profile: DemoProfile;
  view: ViewportMode;
}

export function HomeInicio({ profile, view }: HomeInicioProps) {
  const [latestAviso, setLatestAviso] = useState<Aviso | null>(null);
  const [counts, setCounts] = useState({ noticias: 0, avisos: 0 });

  useEffect(() => {
    let active = true;
    async function load() {
      try {
        const [noticiasRes, avisosRes] = await Promise.all([
          apiClient.listNoticias(),
          profile === 'public' ? Promise.resolve(null) : apiClient.listAvisos(true),
        ]);
        if (!active) return;
        const published = noticiasRes.items.filter((n) => n.publicada);
        const avisos = avisosRes?.items ?? [];
        const important = avisos.find((a) => a.prioridad === 'importante') ?? avisos[0] ?? null;
        setLatestAviso(important);
        setCounts({
          noticias: published.length,
          avisos: avisos.length,
        });
      } catch {
        // Mantiene estado por defecto si no hay datos cargados
      }
    }
    void load();
    return () => {
      active = false;
    };
  }, [profile]);

  return (
    <div className="stack">
      {/* Bloque 1 del prototipo: Próxima convocatoria (G2 — solo vista de referencia) */}
      <section className="card card--key" aria-label="Próxima convocatoria">
        <div className="card-h">
          <h2>Próxima convocatoria</h2>
          <span className="badge">Entreno</span>
        </div>
        <div className="row row--nw">
          <div className="date" aria-hidden="true">
            <b>24</b>
            <span>NOV</span>
          </div>
          <div className="grow">
            <div className="strong">Entrenamiento</div>
            <div className="muted small">mar 24 nov · 20:00 · Polideportivo municipal · Campo 1</div>
            <div className="muted small">Rugby 7 · Senior · Equipo A</div>
          </div>
        </div>
        <div className="ans" role="group" aria-label="Tu respuesta (módulo G2)">
          <button type="button" className="btn btn--outline" disabled>
            <ProtoIcon name="check" />
            Voy
          </button>
          <button type="button" className="btn btn--outline" disabled>
            <ProtoIcon name="x" />
            No voy
          </button>
          <button type="button" className="btn btn--outline" disabled>
            <ProtoIcon name="alert" />
            Lesionado
          </button>
        </div>
        <div className="alert alert--info" role="status">
          <ProtoIcon name="info" />
          <div className="tx">
            <strong>Convocatoria gestionada por G2</strong>
            <span>La confirmación de asistencia y convocatorias pertenece al módulo G2 (Gestión Deportiva).</span>
          </div>
        </div>
        <Link to="/calendario" className="btn btn--link">
          Ver detalle de la convocatoria
        </Link>
      </section>

      {/* Bloque 2 del prototipo: Aviso importante (G4 funcional) */}
      <section className="alert alert--warn" role="status" aria-label="Aviso importante">
        <ProtoIcon name="alert" />
        <div className="tx">
          <strong>
            {latestAviso ? `Aviso importante: ${latestAviso.titulo}` : 'Aviso importante'}
          </strong>
          <span>
            {latestAviso
              ? latestAviso.mensaje
              : profile === 'public'
                ? 'Consulta las noticias públicas o inicia sesión con un perfil del club para ver tus avisos.'
                : 'No tienes avisos importantes pendientes.'}
          </span>
          <Link to="/avisos" className="btn btn--link">
            Abrir avisos
          </Link>
        </div>
      </section>

      {/* Bloque 3 del prototipo: Accesos */}
      <section className="stack" aria-label="Accesos">
        <h2 style={{ fontSize: 15 }}>Accesos</h2>
        <div className="access">
          <Link to="/cuotas" className="access-btn">
            <ProtoIcon name="card" />
            <span>Cuotas</span>
          </Link>
          <Link to="/equipaciones" className="access-btn">
            <ProtoIcon name="shirt" />
            <span>Equipación</span>
          </Link>
          <Link to="/noticias" className="access-btn">
            <ProtoIcon name="news" />
            <span>Noticias</span>
          </Link>
          <Link to="/tienda" className="access-btn">
            <ProtoIcon name="bag" />
            <span>Tienda</span>
          </Link>
        </div>
      </section>

      {/* Acceso público «Quiero unirme» de G4 */}
      <section className="card" aria-label="Únete al club">
        <div className="card-h">
          <h2>Quiero unirme</h2>
          <span className="badge badge--ok">G4</span>
        </div>
        <p className="muted">
          Formulario de solicitud de contacto para entrenar o informarte sobre el club.
        </p>
        <div className="row">
          <Link to="/quiero-unirme" className="btn btn--primary">
            Quiero unirme
          </Link>
          {view === 'pc' && (
            <span className="muted small">
              Noticias publicadas: {counts.noticias} · Avisos activos: {counts.avisos}
            </span>
          )}
        </div>
      </section>
    </div>
  );
}
