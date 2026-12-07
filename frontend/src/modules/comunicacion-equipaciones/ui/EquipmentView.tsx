import { useCallback, useEffect, useId, useMemo, useState } from 'react';
import {
  ALL_EQUIPACION_ESTADOS,
  ApiProblemError,
  apiClient,
  getAllowedEquipmentTransitions,
  getDemoUserId
} from '../api/apiClient';
import type { DemoProfile, Equipacion, EquipacionEstado } from '../api/apiClient';
import es from '../i18n/es.json';

export interface EquipmentViewProps {
  profile: DemoProfile;
  onReportIncident?: (item: Equipacion) => void;
  onItemsLoaded?: (items: Equipacion[]) => void;
}

const STATUS_BADGE: Record<EquipacionEstado, { className: string; icon: string }> = {
  pendiente: { className: 'badge badge--warn', icon: '○' },
  asignada: { className: 'badge badge--ok', icon: '✓' },
  pendiente_devolucion: { className: 'badge badge--warn', icon: '↩' },
  pendiente_lavar: { className: 'badge badge--info', icon: '≈' },
  en_lavado: { className: 'badge badge--info', icon: '⟳' },
  limpia_lista: { className: 'badge badge--ok', icon: '★' },
  incidencia: { className: 'badge badge--danger', icon: '!' },
  baja: { className: 'badge', icon: '×' }
};

function formatDate(iso: string | null): string {
  if (!iso) return '—';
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

export function EquipmentView({
  profile,
  onReportIncident,
  onItemsLoaded
}: EquipmentViewProps) {
  const canManage = profile === 'kit_staff' || profile === 'club_admin';
  const canReport = profile === 'player' || profile === 'tutor' || profile === 'coach';

  const [items, setItems] = useState<Equipacion[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>(
    profile === 'public' ? 'ready' : 'loading'
  );
  const [errorMessage, setErrorMessage] = useState<string>('');
  const [statusFilter, setStatusFilter] = useState<'all' | EquipacionEstado>('all');
  const [reloadNonce, setReloadNonce] = useState<number>(0);

  const [selectedNextStates, setSelectedNextStates] = useState<Record<string, EquipacionEstado | ''>>({});
  const [assignUserIds, setAssignUserIds] = useState<Record<string, string>>({});
  const [updatingId, setUpdatingId] = useState<string | null>(null);
  const [itemErrors, setItemErrors] = useState<Record<string, string>>({});
  const [actionFeedback, setActionFeedback] = useState<string>('');

  const headingId = useId();
  const baseId = useId();

  useEffect(() => {
    if (profile === 'public') return;

    let cancelled = false;
    async function load() {
      try {
        const res = await apiClient.listEquipacionesForProfile(profile);
        if (cancelled) return;
        setItems(res.items);
        onItemsLoaded?.(res.items);
        setErrorMessage('');
        setStatus('ready');
      } catch (err) {
        if (cancelled) return;
        setItems([]);
        onItemsLoaded?.([]);
        setErrorMessage(getErrorMessage(err));
        setStatus('error');
      }
    }

    void load();
    return () => {
      cancelled = true;
    };
  }, [profile, reloadNonce, onItemsLoaded]);

  const handleRetry = useCallback(() => {
    setStatus('loading');
    setErrorMessage('');
    setReloadNonce((n) => n + 1);
  }, []);

  const filteredItems = useMemo(() => {
    if (statusFilter === 'all') return items;
    return items.filter((item) => item.estado === statusFilter);
  }, [items, statusFilter]);

  const subtitle = useMemo(() => {
    switch (profile) {
      case 'player':
        return es.equipment.subtitlePlayer;
      case 'tutor':
        return es.equipment.subtitleTutor;
      case 'coach':
        return es.equipment.subtitleCoach;
      default:
        return es.equipment.subtitleStaff;
    }
  }, [profile]);

  if (profile === 'public') {
    return (
      <section className="alert alert--warn" role="alert" aria-labelledby={headingId}>
        <div className="tx">
          <h2 id={headingId}>{es.equipment.authRequiredTitle}</h2>
          <span>{es.equipment.authRequiredDescription}</span>
        </div>
      </section>
    );
  }

  const handleStateUpdate = async (item: Equipacion) => {
    const nextState = selectedNextStates[item.id];
    setActionFeedback('');

    if (!nextState) {
      setItemErrors((prev) => ({
        ...prev,
        [item.id]: es.equipment.selectRequired
      }));
      return;
    }

    const candidateUserId = (assignUserIds[item.id] ?? item.userId ?? '').trim();
    if (nextState === 'asignada' && !/^usr_[A-Za-z0-9_-]+$/.test(candidateUserId)) {
      setItemErrors((prev) => ({
        ...prev,
        [item.id]: es.equipment.assignUserInvalid
      }));
      return;
    }

    setItemErrors((prev) => {
      const next = { ...prev };
      delete next[item.id];
      return next;
    });
    setUpdatingId(item.id);

    try {
      const actorId = getDemoUserId(profile) ?? 'usr_kit_01';
      const updated = await apiClient.updateEquipacionEstado(
        item.id,
        {
          estado: nextState,
          userId: nextState === 'asignada' ? candidateUserId : undefined
        },
        actorId
      );

      setItems((prev) => {
        const nextList = prev.map((existing) =>
          existing.id === item.id ? updated : existing
        );
        onItemsLoaded?.(nextList);
        return nextList;
      });
      setSelectedNextStates((prev) => ({ ...prev, [item.id]: '' }));
      setActionFeedback(
        `${es.equipment.updatedFeedback} (${es.equipment.garments[updated.prenda]} ${updated.id} → ${es.equipment.statuses[updated.estado]})`
      );
    } catch (err) {
      setItemErrors((prev) => ({
        ...prev,
        [item.id]: getErrorMessage(err)
      }));
    } finally {
      setUpdatingId(null);
    }
  };

  return (
    <section className="stack" aria-labelledby={headingId}>
      <div className="card">
        <div className="card-h">
          <div>
            <h2 id={headingId}>{es.equipment.heading}</h2>
            <p className="muted small">{subtitle}</p>
          </div>
          <span className="badge badge--info">{items.length}</span>
        </div>

        {canManage && (
          <div
            className="row"
            role="group"
            aria-label={es.equipment.filterStatusLabel}
          >
            <button
              type="button"
              aria-pressed={statusFilter === 'all'}
              className={statusFilter === 'all' ? 'btn btn--primary btn--sm' : 'btn btn--outline btn--sm'}
              onClick={() => setStatusFilter('all')}
            >
              {es.equipment.allStatuses}
            </button>
            {ALL_EQUIPACION_ESTADOS.map((estado) => {
              const active = statusFilter === estado;
              return (
                <button
                  key={estado}
                  type="button"
                  aria-pressed={active}
                  className={active ? 'btn btn--primary btn--sm' : 'btn btn--outline btn--sm'}
                  onClick={() => setStatusFilter(estado)}
                >
                  {es.equipment.statuses[estado]}
                </button>
              );
            })}
          </div>
        )}
      </div>

      {actionFeedback && (
        <div className="alert alert--ok" role="status" aria-live="polite">
          <div className="tx">
            <span>{actionFeedback}</span>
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

      {status === 'ready' && filteredItems.length === 0 && (
        <div className="card" role="status" aria-live="polite">
          <h3>{es.equipment.emptyTitle}</h3>
          <p className="muted">{es.equipment.emptyDescription}</p>
        </div>
      )}

      {status === 'ready' && filteredItems.length > 0 && (
        <ul className="stack" aria-label={es.equipment.heading}>
          {filteredItems.map((item) => {
            const badge = STATUS_BADGE[item.estado];
            const allowedTransitions = getAllowedEquipmentTransitions(item);
            const selectedNext = selectedNextStates[item.id] ?? '';
            const needsUserId = selectedNext === 'asignada';
            const selectId = `${baseId}-estado-${item.id}`;
            const userInputId = `${baseId}-user-${item.id}`;
            const errId = `${baseId}-err-${item.id}`;
            const itemError = itemErrors[item.id];
            const isUpdating = updatingId === item.id;

            return (
              <li key={item.id}>
                <article className="card">
                  <div className="card-h">
                    <div className="row">
                      <span className={badge.className}>
                        <span aria-hidden="true">{badge.icon}</span>
                        <span>{es.equipment.statuses[item.estado]}</span>
                      </span>
                      <span className={item.reutilizable ? 'badge badge--info' : 'badge'}>
                        {item.reutilizable ? es.equipment.reusable : es.equipment.nonReusable}
                      </span>
                    </div>
                    <span className="muted small">
                      {es.equipment.unitIdLabel}: {item.id}
                    </span>
                  </div>

                  <h3>
                    {es.equipment.garments[item.prenda]} · {es.equipment.sizeLabel} {item.talla}
                    {item.numero ? ` · ${es.equipment.numberLabel} #${item.numero}` : ''}
                  </h3>

                  <div className="row small muted">
                    <span>
                      {es.equipment.assignedToLabel}:{' '}
                      <strong style={{ color: 'var(--ink)' }}>
                        {item.userId ?? es.equipment.unassigned}
                      </strong>
                    </span>
                    {item.asignadaEn && (
                      <span>
                        {es.equipment.assignedAt}: {formatDate(item.asignadaEn)}
                      </span>
                    )}
                    {item.devueltaEn && (
                      <span>
                        {es.equipment.returnedAt}: {formatDate(item.devueltaEn)}
                      </span>
                    )}
                    {item.limpiezaEn && (
                      <span>
                        {es.equipment.cleanedAt}: {formatDate(item.limpiezaEn)}
                      </span>
                    )}
                  </div>

                  <p className="muted small">
                    {es.equipment.updatedAt}: {formatDate(item.actualizadaEn)}
                    {item.actualizadaPorUserId
                      ? ` · ${es.equipment.updatedBy} ${item.actualizadaPorUserId}`
                      : ''}
                  </p>

                  {!item.reutilizable && (
                    <p className="muted small">{es.equipment.nonReusableNote}</p>
                  )}

                  {canReport && onReportIncident && (
                    <div className="row">
                      <button
                        type="button"
                        className="btn btn--outline"
                        onClick={() => onReportIncident(item)}
                      >
                        {es.equipment.reportIncidentAction}
                      </button>
                    </div>
                  )}

                  {canManage && (
                    <div className="card" style={{ background: 'var(--app)' }}>
                      {allowedTransitions.length === 0 ? (
                        <p className="muted small">{es.equipment.noTransitions}</p>
                      ) : (
                        <div className="stack">
                          <div className="field">
                            <label htmlFor={selectId}>{es.equipment.nextStateLabel}</label>
                            <select
                              id={selectId}
                              className="input"
                              value={selectedNext}
                              aria-invalid={Boolean(itemError && !needsUserId)}
                              aria-describedby={itemError ? errId : undefined}
                              onChange={(e) => {
                                const val = e.target.value as EquipacionEstado | '';
                                setSelectedNextStates((prev) => ({ ...prev, [item.id]: val }));
                                if (val === 'asignada' && !assignUserIds[item.id]) {
                                  setAssignUserIds((prev) => ({
                                    ...prev,
                                    [item.id]: item.userId ?? 'usr_player_01'
                                  }));
                                }
                              }}
                            >
                              <option value="">{es.equipment.selectPlaceholder}</option>
                              {allowedTransitions.map((nextEstado) => (
                                <option key={nextEstado} value={nextEstado}>
                                  {es.equipment.statuses[nextEstado]}
                                </option>
                              ))}
                            </select>
                          </div>

                          {needsUserId && (
                            <div className="field">
                              <label htmlFor={userInputId}>{es.equipment.assignUserLabel} *</label>
                              <input
                                id={userInputId}
                                type="text"
                                className="input"
                                placeholder={es.equipment.assignUserPlaceholder}
                                value={assignUserIds[item.id] ?? item.userId ?? ''}
                                aria-invalid={Boolean(itemError)}
                                aria-describedby={itemError ? errId : undefined}
                                onChange={(e) =>
                                  setAssignUserIds((prev) => ({
                                    ...prev,
                                    [item.id]: e.target.value
                                  }))
                                }
                              />
                            </div>
                          )}

                          {itemError && (
                            <p
                              id={errId}
                              role="alert"
                              className="small"
                              style={{ color: 'var(--danger-ink)' }}
                            >
                              {itemError}
                            </p>
                          )}

                          <div className="row">
                            <button
                              type="button"
                              className="btn btn--primary"
                              disabled={isUpdating}
                              onClick={() => void handleStateUpdate(item)}
                            >
                              {isUpdating ? es.equipment.updatingButton : es.equipment.updateButton}
                            </button>
                          </div>
                        </div>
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

export default EquipmentView;
