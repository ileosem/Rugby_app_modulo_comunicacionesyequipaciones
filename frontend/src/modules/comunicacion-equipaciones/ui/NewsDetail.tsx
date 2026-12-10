import { useCallback, useEffect, useId, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ApiProblemError, apiClient } from '../api/apiClient';
import type { Noticia } from '../api/apiClient';
import es from '../i18n/es.json';

function formatDate(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return iso;
  return date.toLocaleString('es-ES', {
    day: '2-digit',
    month: 'long',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  });
}

function getErrorMessage(err: unknown): { isNotFound: boolean; message: string } {
  if (err instanceof ApiProblemError) {
    if (err.status === 404 || err.code === 'g4.resource.not_found') {
      return { isNotFound: true, message: es.news.notFoundDescription };
    }
    const known = es.errors[err.code as keyof typeof es.errors];
    return { isNotFound: false, message: known ?? err.detail };
  }
  return { isNotFound: false, message: es.states.errorTitle };
}

export interface NewsDetailProps {
  /** Identificador opcional cuando se incrusta dentro de otra vista (ej. Comunicación en PC). */
  noticiaId?: string;
  /** Callback opcional para volver al listado dentro del mismo contenedor. */
  onBack?: () => void;
}

export function NewsDetail({ noticiaId, onBack }: NewsDetailProps = {}) {
  const { id: routeId } = useParams<{ id: string }>();
  const id = noticiaId ?? routeId;
  const [noticia, setNoticia] = useState<Noticia | null>(null);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [isNotFound, setIsNotFound] = useState<boolean>(false);
  const [errorMessage, setErrorMessage] = useState<string>('');
  const [reloadNonce, setReloadNonce] = useState<number>(0);

  const headingId = useId();

  useEffect(() => {
    let cancelled = false;

    async function fetchDetail() {
      if (!id) {
        setIsNotFound(true);
        setErrorMessage(es.news.notFoundDescription);
        setStatus('error');
        return;
      }

      try {
        const data = await apiClient.getNoticia(id);
        if (cancelled) return;
        setNoticia(data);
        setIsNotFound(false);
        setErrorMessage('');
        setStatus('ready');
      } catch (err) {
        if (cancelled) return;
        const parsed = getErrorMessage(err);
        setNoticia(null);
        setIsNotFound(parsed.isNotFound);
        setErrorMessage(parsed.message);
        setStatus('error');
      }
    }

    void fetchDetail();
    return () => {
      cancelled = true;
    };
  }, [id, reloadNonce]);

  const handleRetry = useCallback(() => {
    setStatus('loading');
    setErrorMessage('');
    setReloadNonce((n) => n + 1);
  }, []);

  return (
    <section className="stack" aria-labelledby={headingId}>
      <div className="row">
        {onBack ? (
          <button type="button" className="btn btn--outline" onClick={onBack}>
            ← {es.news.backToList}
          </button>
        ) : (
          <Link to="/noticias" className="btn btn--outline">
            ← {es.news.backToList}
          </Link>
        )}
      </div>

      {status === 'loading' && (
        <div className="card" role="status" aria-live="polite">
          <h2 id={headingId}>{es.states.loading}</h2>
        </div>
      )}

      {status === 'error' && (
        <div className="alert alert--danger" role="alert">
          <div className="tx">
            <h2 id={headingId}>
              {isNotFound ? es.news.notFoundTitle : es.states.errorTitle}
            </h2>
            <span>{errorMessage}</span>
            <div className="row">
              {!isNotFound && (
                <button type="button" className="btn btn--outline" onClick={handleRetry}>
                  {es.states.retry}
                </button>
              )}
              {onBack ? (
                <button type="button" className="btn btn--primary" onClick={onBack}>
                  {es.news.backToList}
                </button>
              ) : (
                <Link to="/noticias" className="btn btn--primary">
                  {es.news.backToList}
                </Link>
              )}
            </div>
          </div>
        </div>
      )}

      {status === 'ready' && noticia && (
        <article className="card stack">
          <div className="card-h">
            <div className="row">
              <span className="badge badge--info">
                {es.categories[noticia.categoria]}
              </span>
              <span className={noticia.tipo !== 'noticia' ? 'badge badge--accent' : 'badge'}>
                {es.newsTypes[noticia.tipo]}
              </span>
            </div>
            <time className="muted small" dateTime={noticia.fechaPublicacion}>
              {es.news.publishedOn} {formatDate(noticia.fechaPublicacion)}
            </time>
          </div>

          <h2 id={headingId}>{noticia.titulo}</h2>
          <p className="strong">{noticia.resumen}</p>

          {noticia.imagenUrl && (
            <img
              src={noticia.imagenUrl}
              alt={noticia.titulo}
              style={{
                width: '100%',
                maxHeight: '320px',
                objectFit: 'cover',
                borderRadius: '12px'
              }}
            />
          )}

          <p>{noticia.contenido}</p>

          <p className="muted small">
            {es.news.updatedOn}{' '}
            <time dateTime={noticia.fechaActualizacion}>
              {formatDate(noticia.fechaActualizacion)}
            </time>
          </p>

          {noticia.cta && (
            <div className="card card--key">
              <h3>{es.news.ctaBoxTitle}</h3>
              <p className="muted">{es.news.ctaBoxDescription}</p>
              <div className="row">
                {noticia.cta.externo ? (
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
                )}
              </div>
            </div>
          )}
        </article>
      )}
    </section>
  );
}

export default NewsDetail;
