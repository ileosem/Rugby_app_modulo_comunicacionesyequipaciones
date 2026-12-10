import { useCallback, useEffect, useId, useState } from 'react';
import { Link } from 'react-router-dom';
import { ProtoIcon } from '../../../shared/design-system/Icons';
import { ApiProblemError, apiClient } from '../api/apiClient';
import type { Noticia, NoticiaCategoria } from '../api/apiClient';
import es from '../i18n/es.json';

export interface NewsListProps {
  /** Incrementar para recargar el listado tras publicar una nueva noticia. */
  refreshKey?: number;
  /** Manejador opcional para abrir el detalle dentro del mismo contenedor (ej. pestaña Ver noticias en PC). */
  onSelectNews?: (id: string) => void;
}

type CategoryFilter = 'all' | NoticiaCategoria;

const CATEGORY_OPTIONS: CategoryFilter[] = ['all', 'general', 'base', 'senior'];

function formatDate(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return iso;
  return date.toLocaleDateString('es-ES', {
    day: '2-digit',
    month: 'long',
    year: 'numeric'
  });
}

function getErrorMessage(err: unknown): string {
  if (err instanceof ApiProblemError) {
    const known = es.errors[err.code as keyof typeof es.errors];
    return known ?? err.detail;
  }
  if (err instanceof Error && err.message) return err.message;
  return es.states.errorTitle;
}

function NewsCardMedia({
  label,
  imagenUrl,
  altText
}: {
  label: string;
  imagenUrl: string | null;
  altText: string;
}) {
  return (
    <div className="news-card-media">
      {imagenUrl ? (
        <img src={imagenUrl} alt={altText} />
      ) : (
        <div
          aria-hidden="true"
          style={{
            width: '100%',
            height: '100%',
            display: 'grid',
            placeItems: 'center',
            color: 'var(--on-brand)',
            background: 'linear-gradient(135deg, var(--brand) 0%, var(--brand-d) 100%)'
          }}
        >
          <ProtoIcon name="news" />
        </div>
      )}
      <span className="news-cover-tag">{label}</span>
    </div>
  );
}

export function NewsList({ refreshKey = 0, onSelectNews }: NewsListProps) {
  const [categoria, setCategoria] = useState<CategoryFilter>('all');
  const [items, setItems] = useState<Noticia[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [errorMessage, setErrorMessage] = useState<string>('');
  const [reloadNonce, setReloadNonce] = useState<number>(0);

  const headingId = useId();

  useEffect(() => {
    let cancelled = false;

    async function fetchList() {
      try {
        const res = await apiClient.listNoticias(
          categoria === 'all' ? undefined : { categoria }
        );
        if (cancelled) return;
        setItems(res.items);
        setErrorMessage('');
        setStatus('ready');
      } catch (err) {
        if (cancelled) return;
        setErrorMessage(getErrorMessage(err));
        setStatus('error');
      }
    }

    void fetchList();
    return () => {
      cancelled = true;
    };
  }, [categoria, refreshKey, reloadNonce]);

  const handleSelectCategory = useCallback((next: CategoryFilter) => {
    setStatus('loading');
    setErrorMessage('');
    setCategoria(next);
  }, []);

  const handleRetry = useCallback(() => {
    setStatus('loading');
    setErrorMessage('');
    setReloadNonce((n) => n + 1);
  }, []);

  return (
    <section className="stack" aria-labelledby={headingId}>
      <h2 id={headingId} className="sr">
        {es.news.heading}
      </h2>

      {/* SegmentedControl idéntico al prototipo para filtrar por categoría */}
      <div
        className="seg seg--block"
        role="group"
        aria-label={es.news.filterLabel}
      >
        {CATEGORY_OPTIONS.map((option) => {
          const active = categoria === option;
          return (
            <button
              key={option}
              type="button"
              aria-pressed={active}
              className="seg-btn"
              onClick={() => handleSelectCategory(option)}
            >
              {es.categories[option]}
            </button>
          );
        })}
      </div>

      {status === 'loading' && (
        <div className="card" role="status" aria-live="polite">
          <p className="muted">{es.states.loading}</p>
        </div>
      )}

      {status === 'error' && (
        <div className="alert alert--danger" role="alert">
          <div className="tx">
            <strong>{es.states.errorTitle}</strong>
            <span>{errorMessage}</span>
            <div className="row">
              <button type="button" className="btn btn--outline" onClick={handleRetry}>
                {es.states.retry}
              </button>
            </div>
          </div>
        </div>
      )}

      {status === 'ready' && items.length === 0 && (
        <div className="card" role="status" aria-live="polite">
          <h3>{es.news.emptyTitle}</h3>
          <p className="muted">{es.news.emptyDescription}</p>
        </div>
      )}

      {status === 'ready' && items.length > 0 && (
        <div className="news-grid news-grid--3">
          {items.map((item, idx) => {
            const typeLabel =
              item.tipo === 'jornada_puertas_abiertas'
                ? 'Puertas abiertas'
                : item.tipo === 'acto_institucional'
                  ? 'Acto institucional'
                  : 'Noticia';

            return (
              <article
                key={item.id}
                className={`news-card ${idx === 0 ? 'news-card--featured' : ''}`.trim()}
              >
                <NewsCardMedia
                  label={es.categories[item.categoria]}
                  imagenUrl={item.imagenUrl}
                  altText={item.titulo}
                />
                <div className="news-card-body">
                  <div className="row">
                    <span className="badge badge--info">{es.categories[item.categoria]}</span>
                    {item.tipo !== 'noticia' && (
                      <span className="badge badge--accent">{typeLabel}</span>
                    )}
                  </div>
                  <time className="muted small" dateTime={item.fechaPublicacion}>
                    {formatDate(item.fechaPublicacion)}
                  </time>
                  <h3>{item.titulo}</h3>
                  <p className="muted">{item.resumen}</p>
                  <div className="news-card-actions">
                    {onSelectNews ? (
                      <button
                        type="button"
                        className="btn btn--outline btn--sm"
                        onClick={() => onSelectNews(item.id)}
                      >
                        {es.news.readMore}
                      </button>
                    ) : (
                      <Link to={`/noticias/${item.id}`} className="btn btn--outline btn--sm">
                        {es.news.readMore}
                      </Link>
                    )}
                    {item.cta && (
                      <Link to={item.cta.url} className="btn btn--accent btn--sm">
                        {item.cta.texto}
                      </Link>
                    )}
                  </div>
                </div>
              </article>
            );
          })}
        </div>
      )}
    </section>
  );
}
