import { useCallback, useEffect, useId, useState } from 'react';
import { Link } from 'react-router-dom';
import { ApiProblemError, apiClient } from '../api/apiClient';
import type { Noticia, NoticiaCategoria } from '../api/apiClient';
import es from '../i18n/es.json';

export interface NewsListProps {
  /** Incrementar para recargar el listado tras publicar una nueva noticia. */
  refreshKey?: number;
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

export function NewsList({ refreshKey = 0 }: NewsListProps) {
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
      <div className="card">
        <div className="card-h">
          <div>
            <h2 id={headingId}>{es.news.heading}</h2>
            <p className="muted small">{es.news.subtitle}</p>
          </div>
        </div>

        <div
          className="row"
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
                className={active ? 'btn btn--primary' : 'btn btn--outline'}
                onClick={() => handleSelectCategory(option)}
              >
                {es.categories[option]}
              </button>
            );
          })}
        </div>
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
        <ul className="stack" aria-label={es.news.heading}>
          {items.map((noticia) => {
            const isEvent = noticia.tipo !== 'noticia';
            return (
              <li key={noticia.id}>
                <article className={isEvent ? 'card card--key' : 'card'}>
                  <div className="card-h">
                    <div className="row">
                      <span className="badge badge--info">
                        {es.categories[noticia.categoria]}
                      </span>
                      <span className={isEvent ? 'badge badge--accent' : 'badge'}>
                        {es.newsTypes[noticia.tipo]}
                      </span>
                    </div>
                    <time className="muted small" dateTime={noticia.fechaPublicacion}>
                      {formatDate(noticia.fechaPublicacion)}
                    </time>
                  </div>

                  <h3>{noticia.titulo}</h3>
                  <p className="muted">{noticia.resumen}</p>

                  <div className="row">
                    <Link
                      to={`/noticias/${encodeURIComponent(noticia.id)}`}
                      className="btn btn--outline"
                    >
                      {es.news.readMore}
                    </Link>

                    {noticia.cta &&
                      (noticia.cta.externo ? (
                        <a
                          href={noticia.cta.url}
                          target="_blank"
                          rel="noopener noreferrer"
                          className="btn btn--accent"
                        >
                          {noticia.cta.texto}
                        </a>
                      ) : (
                        <Link to={noticia.cta.url} className="btn btn--accent">
                          {noticia.cta.texto}
                        </Link>
                      ))}
                  </div>
                </article>
              </li>
            );
          })}
        </ul>
      )}
    </section>
  );
}

export default NewsList;
