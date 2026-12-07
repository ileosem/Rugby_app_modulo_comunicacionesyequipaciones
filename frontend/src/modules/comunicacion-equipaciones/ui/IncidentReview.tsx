import { useCallback, useEffect, useId, useState } from 'react';
import {
  ApiProblemError,
  apiClient,
  getAllowedIncidentTransitions
} from '../api/apiClient';
import type {
  DemoProfile,
  IncidenciaEstado,
  IncidenciaMaterial
} from '../api/apiClient';
import es from '../i18n/es.json';

export interface IncidentReviewProps {
  profile: DemoProfile;
  refreshKey?: number;
}

const FILTER_OPTIONS: Array<'all' | IncidenciaEstado> = [
  'all',
  'abierta',
  'en_revision',
  'resuelta',
  'rechazada'
];

const STATUS_BADGE: Record<IncidenciaEstado, { className: string; icon: string }> = {
  abierta: { className: 'badge badge--danger', icon: '!' },
  en_revision: { className: 'badge badge--warn', icon: '~' },
  resuelta: { className: 'badge badge--ok', icon: '✓' },
  rechazada: { className: 'badge', icon: '×' }
};

function formatDate(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return iso;
  return date.toLocaleString('es-ES', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  });
}

function getErrorMessage(err: unknown): string {
  if (err instanceof ApiProblemError) {
    return es.errors[err.code as keyof typeof es.errors] ?? err.detail;
  }
  if (err instanceof Error && err.message) return err.message;
  return es.states.errorTitle;
}

export function IncidentReview({ profile, refreshKey = 0 }: IncidentReviewProps) {
  const canReview = profile === 'kit_staff' || profile === 'club_admin';

  const [items, setItems] = useState<IncidenciaMaterial[]>([]);
  const [filterEstado, setFilterEstado] = useState<'all' | IncidenciaEstado>('all');
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>(
    canReview ? 'loading' : 'ready'
  );
  const [errorMessage, setErrorMessage] = useState<string>('');
  const [actionFeedback, setActionFeedback] = useState<string>('');
  const [actionError, setActionError] = useState<string>('');
  const [updatingId, setUpdatingId] = useState<string | null>(null);
  const [reloadNonce, setReloadNonce] = useState<number>(0);

  const headingId = useId();

  useEffect(() => {
    if (!canReview) return;

    let cancelled = false;
    async function load() {
      try {
        const res = await apiClient.listIncidencias(
          filterEstado === 'all' ? undefined : { estado: filterEstado }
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

    void load();
    return () => {
      cancelled = true;
    };
  }, [canReview, filterEstado, refreshKey, reloadNonce]);

  const handleFilterChange = useCallback((next: 'all' | IncidenciaEstado) => {
    setStatus('loading');
    setErrorMessage('');
    setFilterEstado(next);
  }, []);

  const handleRetry = useCallback(() => {
    setStatus('loading');
    setErrorMessage('');
    setReloadNonce((n) => n + 1);
  }, []);

  if (!canReview) {
    return (
      <section className="alert alert--danger" role="alert" aria-labelledby={headingId}>
        <div className="tx">
          <h2 id={headingId}>{es.incidents.reviewRestrictedTitle}</h2>
          <span>{es.incidents.reviewRestrictedDescription}</span>
        </div>
      </section>
    );
  }

  const handleTransition = async (item: IncidenciaMaterial, nextEstado: IncidenciaEstado) => {
    setActionFeedback('');
    setActionError('');
    setUpdatingId(item.id);
    try {
      const updated = await apiClient.updateIncidenciaEstado(item.id, nextEstado);
      setItems((prev) => {
        const nextList = prev.map((existing) =>
          existing.id === item.id ? updated : existing
        );
        return filterEstado === 'all'
          ? nextList
          : nextList.filter((i) => i.estado === filterEstado);
      });
      setActionFeedback(
        `${es.incidents.updatedFeedback} (${item.id} → ${es.incidents.statuses[nextEstado]})`
      );
    } catch (err) {
      setActionError(getErrorMessage(err));
    } finally {
      setUpdatingId(null);
    }
  };

  return (
    <section className="stack" aria-labelledby={headingId}>
      <div className="card">
        <div className="card-h">
          <div>
            <h2 id={headingId}>{es.incidents.reviewHeading}</h2>
            <p className="muted small">{es.incidents.reviewSubtitle}</p>
          </div>
          <span className="badge badge--info">{items.length}</span>
        </div>

        <div
          className="row"
          role="group"
          aria-label={es.incidents.reviewFilterLabel}
        >
          {FILTER_OPTIONS.map((option) => {
            const active = filterEstado === option;
            const label =
              option === 'all' ? es.incidents.reviewAll : es.incidents.statuses[option];
            return (
              <button
                key={option}
                type="button"
                aria-pressed={active}
                className={active ? 'btn btn--primary btn--sm' : 'btn btn--outline btn--sm'}
                onClick={() => handleFilterChange(option)}
              >
                {label}
              </button>
            );
          })}
        </div>
      </div>

      {actionFeedback && (
        <div className="alert alert--ok" role="status" aria-live="polite">
          <div className="tx">
            <span>{actionFeedback}</span>
          </div>
        </div>
      )}

      {actionError && (
        <div className="alert alert--danger" role="alert">
          <div className="tx">
            <span>{actionError}</span>
          </div>
        </div>
      )}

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
          <p className="muted">{es.incidents.reviewEmpty}</p>
        </div>
      )}

      {status === 'ready' && items.length > 0 && (
        <ul className="stack" aria-label={es.incidents.reviewHeading}>
          {items.map((item) => {
            const badge = STATUS_BADGE[item.estado];
            const transitions = getAllowedIncidentTransitions(item.estado);
            const isUpdating = updatingId === item.id;

            return (
              <li key={item.id}>
                <article className="card">
                  <div className="card-h">
                    <div className="row">
                      <span className={badge.className}>
                        <span aria-hidden="true">{badge.icon}</span>
                        <span>{es.incidents.statuses[item.estado]}</span>
                      </span>
                      <span
                        className={
                          item.prioridad === 'urgente'
                            ? 'badge badge--accent'
                            : 'badge badge--info'
                        }
                      >
                        {es.incidents.priorities[item.prioridad]}
                      </span>
                      <span className="badge">{es.incidents.types[item.tipo]}</span>
                    </div>
                    <time className="muted small" dateTime={item.creadaEn}>
                      {es.incidents.createdAt}: {formatDate(item.creadaEn)}
                    </time>
                  </div>

                  <p>{item.descripcion}</p>

                  <div className="row small muted">
                    <span>
                      {es.equipment.unitIdLabel}: <strong style={{ color: 'var(--ink)' }}>{item.equipacionId}</strong>
                    </span>
                    <span>
                      {es.incidents.athleteLabel}: {item.userIdDeportista}
                    </span>
                    <span>
                      {es.incidents.reporterLabel}: {item.userIdReportante}
                    </span>
                    {item.resueltaEn && (
                      <span>
                        {es.incidents.resolvedAt}: {formatDate(item.resueltaEn)}
                      </span>
                    )}
                  </div>

                  {transitions.length === 0 ? (
                    <p className="muted small">{es.incidents.closedLabel}</p>
                  ) : (
                    <div className="row">
                      {transitions.includes('en_revision') && (
                        <button
                          type="button"
                          className="btn btn--outline"
                          disabled={isUpdating}
                          onClick={() => void handleTransition(item, 'en_revision')}
                        >
                          {isUpdating ? es.incidents.updating : es.incidents.actionToReview}
                        </button>
                      )}
                      {transitions.includes('resuelta') && (
                        <button
                          type="button"
                          className="btn btn--primary"
                          disabled={isUpdating}
                          onClick={() => void handleTransition(item, 'resuelta')}
                        >
                          {isUpdating ? es.incidents.updating : es.incidents.actionResolve}
                        </button>
                      )}
                      {transitions.includes('rechazada') && (
                        <button
                          type="button"
                          className="btn btn--outline"
                          disabled={isUpdating}
                          onClick={() => void handleTransition(item, 'rechazada')}
                        >
                          {isUpdating ? es.incidents.updating : es.incidents.actionReject}
                        </button>
                      )}
                    </div>
                  )}
                </article>
              </li>
            );
          })}
        </ul>
      )}
    </section>
  );
}

export default IncidentReview;
