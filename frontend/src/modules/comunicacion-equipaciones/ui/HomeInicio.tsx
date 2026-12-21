import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ProtoIcon } from '../../../shared/design-system/Icons';
import { apiClient } from '../api/apiClient';
import type { Aviso, DemoProfile, Noticia } from '../api/apiClient';
import type { ViewportMode } from './ModuleLayout';

interface HomeInicioProps {
  profile: DemoProfile;
  view: ViewportMode;
}

export function HomeInicio({ profile, view }: HomeInicioProps) {
  const [latestNoticia, setLatestNoticia] = useState<Noticia | null>(null);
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
        setLatestNoticia(published[0] ?? null);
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

  const canManageNews = profile === 'club_admin' || profile === 'communications_staff';

  return (
    <div className="stack">
      {/* Bloque 1: Última noticia destacada del club (gestionada desde Administración / Noticias) */}
      <section className="card card--key" aria-label="Noticia destacada del club">
        <div className="card-h">
          <h2>Última noticia</h2>
          <span className="badge badge--info">
            {latestNoticia ? latestNoticia.categoria.toUpperCase() : 'CLUB'}
          </span>
        </div>
        {latestNoticia ? (
          <>
            {latestNoticia.imagenUrl && (
              <img
                src={latestNoticia.imagenUrl}
                alt={latestNoticia.titulo}
                style={{
                  width: '100%',
                  maxHeight: 170,
                  objectFit: 'cover',
                  borderRadius: 10
                }}
              />
            )}
            <div className="stack" style={{ gap: 4 }}>
              <div className="strong">{latestNoticia.titulo}</div>
              <div className="muted small">
                {new Date(latestNoticia.fechaPublicacion).toLocaleDateString('es-ES', {
                  day: '2-digit',
                  month: 'long',
                  year: 'numeric'
                })}
              </div>
              <p className="muted" style={{ margin: 0 }}>
                {latestNoticia.resumen}
              </p>
            </div>
            <div className="row" style={{ flexWrap: 'wrap', gap: 8 }}>
              <Link to={`/noticias/${latestNoticia.id}`} className="btn btn--primary btn--sm">
                Ver detalle
              </Link>
              <Link to="/noticias" className="btn btn--outline btn--sm">
                Todas las noticias ({counts.noticias})
              </Link>
              {canManageNews && (
                <Link to="/noticias" className="btn btn--link btn--sm">
                  Editar desde Administración
                </Link>
              )}
            </div>
          </>
        ) : (
          <div className="stack">
            <p className="muted">Consulta la actualidad, actos y novedades del València Rugby Club.</p>
            <Link to="/noticias" className="btn btn--outline btn--sm">
              Ir a Noticias
            </Link>
          </div>
        )}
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
