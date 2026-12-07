import { useId, useState } from 'react';
import type { FormEvent } from 'react';
import { ApiProblemError, apiClient, getDemoUserId } from '../api/apiClient';
import type {
  DemoProfile,
  Equipacion,
  IncidenciaMaterial,
  IncidenciaPrioridad,
  IncidenciaTipo
} from '../api/apiClient';
import es from '../i18n/es.json';

export interface IncidentFormProps {
  profile: DemoProfile;
  equipaciones: Equipacion[];
  initialEquipacionId?: string;
  onCreated?: (incidencia: IncidenciaMaterial) => void;
}

const INCIDENT_TYPES: IncidenciaTipo[] = [
  'rotura',
  'desperfecto',
  'perdida',
  'talla_incorrecta',
  'otro'
];

const INCIDENT_PRIORITIES: IncidenciaPrioridad[] = ['normal', 'urgente'];

interface IncidentFormErrors {
  equipacionId?: string;
  descripcion?: string;
  general?: string;
}

export function IncidentForm({
  profile,
  equipaciones,
  initialEquipacionId,
  onCreated
}: IncidentFormProps) {
  const canReport = profile === 'player' || profile === 'tutor' || profile === 'coach';

  const defaultEqId = initialEquipacionId ?? equipaciones[0]?.id ?? '';
  const [selectedEqId, setSelectedEqId] = useState<string>(defaultEqId);
  const [tipo, setTipo] = useState<IncidenciaTipo>('rotura');
  const [prioridad, setPrioridad] = useState<IncidenciaPrioridad>('normal');
  const [descripcion, setDescripcion] = useState<string>('');
  const [errors, setErrors] = useState<IncidentFormErrors>({});
  const [submitting, setSubmitting] = useState<boolean>(false);
  const [created, setCreated] = useState<IncidenciaMaterial | null>(null);

  const headingId = useId();
  const baseId = useId();

  const effectiveEquipacionId =
    selectedEqId && equipaciones.some((e) => e.id === selectedEqId)
      ? selectedEqId
      : initialEquipacionId && equipaciones.some((e) => e.id === initialEquipacionId)
        ? initialEquipacionId
        : equipaciones[0]?.id ?? '';

  if (!canReport) {
    return (
      <section className="alert alert--warn" role="alert" aria-labelledby={headingId}>
        <div className="tx">
          <h2 id={headingId}>{es.incidents.notAllowedTitle}</h2>
          <span>{es.incidents.notAllowedDescription}</span>
        </div>
      </section>
    );
  }

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    const nextErrors: IncidentFormErrors = {};

    if (!effectiveEquipacionId) {
      nextErrors.equipacionId = es.incidents.validation.equipacionRequired;
    }
    if (descripcion.trim().length < 10) {
      nextErrors.descripcion = es.incidents.validation.descripcionRequired;
    }

    if (Object.keys(nextErrors).length > 0) {
      setErrors({ ...nextErrors, general: es.incidents.validation.summary });
      return;
    }

    const selectedItem = equipaciones.find((e) => e.id === effectiveEquipacionId);
    const reporterUserId = getDemoUserId(profile) ?? 'usr_player_01';
    const userIdDeportista = selectedItem?.userId ?? reporterUserId;

    setErrors({});
    setSubmitting(true);
    try {
      const incident = await apiClient.createIncidencia(
        {
          equipacionId: effectiveEquipacionId,
          userIdDeportista,
          tipo,
          prioridad,
          descripcion: descripcion.trim()
        },
        reporterUserId
      );
      setCreated(incident);
      setDescripcion('');
      onCreated?.(incident);
    } catch (err) {
      if (err instanceof ApiProblemError) {
        setErrors({
          general: es.errors[err.code as keyof typeof es.errors] ?? err.detail
        });
      } else {
        setErrors({ general: es.states.errorTitle });
      }
    } finally {
      setSubmitting(false);
    }
  };

  if (created) {
    return (
      <section className="card card--key stack" aria-labelledby={headingId} role="status" aria-live="polite">
        <div className="alert alert--ok">
          <div className="tx">
            <h2 id={headingId}>{es.incidents.successTitle}</h2>
            <span>{es.incidents.successBody}</span>
          </div>
        </div>

        <div className="row">
          <span className="badge badge--info">{created.id}</span>
          <span className="badge badge--warn">{es.incidents.statuses[created.estado]}</span>
          <span className="badge">{es.incidents.types[created.tipo]}</span>
        </div>

        <div className="row">
          <button
            type="button"
            className="btn btn--primary"
            onClick={() => setCreated(null)}
          >
            {es.incidents.sendAnother}
          </button>
        </div>
      </section>
    );
  }

  const eqSelectId = `${baseId}-eq`;
  const eqErrId = `${baseId}-eq-err`;
  const tipoId = `${baseId}-tipo`;
  const prioridadId = `${baseId}-prioridad`;
  const descId = `${baseId}-desc`;
  const descHintId = `${baseId}-desc-hint`;
  const descErrId = `${baseId}-desc-err`;

  return (
    <section className="card stack" aria-labelledby={headingId}>
      <div>
        <h2 id={headingId}>{es.incidents.formHeading}</h2>
        <p className="muted small">{es.incidents.formSubtitle}</p>
      </div>

      <div className="alert" role="note">
        <div className="tx">
          <span className="small">{es.incidents.invariantNote}</span>
        </div>
      </div>

      {equipaciones.length === 0 ? (
        <div className="card" role="status">
          <p className="muted">{es.incidents.noEquipmentAvailable}</p>
        </div>
      ) : (
        <form onSubmit={(e) => void handleSubmit(e)} noValidate className="stack">
          {errors.general && (
            <div className="alert alert--danger" role="alert">
              <div className="tx">
                <strong>{es.states.errorTitle}</strong>
                <span>{errors.general}</span>
              </div>
            </div>
          )}

          <div className="field">
            <label htmlFor={eqSelectId}>{es.incidents.equipmentLabel} *</label>
            <select
              id={eqSelectId}
              className="input"
              value={effectiveEquipacionId}
              onChange={(e) => setSelectedEqId(e.target.value)}
              aria-required="true"
              aria-invalid={Boolean(errors.equipacionId)}
              aria-describedby={errors.equipacionId ? eqErrId : undefined}
            >
              <option value="">{es.incidents.equipmentPlaceholder}</option>
              {equipaciones.map((item) => (
                <option key={item.id} value={item.id}>
                  {es.equipment.garments[item.prenda]} ({es.equipment.sizeLabel} {item.talla}
                  {item.numero ? ` · #${item.numero}` : ''}) — {item.id}
                </option>
              ))}
            </select>
            {errors.equipacionId && (
              <p
                id={eqErrId}
                role="alert"
                className="small"
                style={{ color: 'var(--danger-ink)' }}
              >
                {errors.equipacionId}
              </p>
            )}
          </div>

          <div className="field">
            <label htmlFor={tipoId}>{es.incidents.typeLabel} *</label>
            <select
              id={tipoId}
              className="input"
              value={tipo}
              onChange={(e) => setTipo(e.target.value as IncidenciaTipo)}
            >
              {INCIDENT_TYPES.map((option) => (
                <option key={option} value={option}>
                  {es.incidents.types[option]}
                </option>
              ))}
            </select>
          </div>

          <div className="field">
            <label htmlFor={prioridadId}>{es.incidents.priorityLabel} *</label>
            <select
              id={prioridadId}
              className="input"
              value={prioridad}
              onChange={(e) => setPrioridad(e.target.value as IncidenciaPrioridad)}
            >
              {INCIDENT_PRIORITIES.map((option) => (
                <option key={option} value={option}>
                  {es.incidents.priorities[option]}
                </option>
              ))}
            </select>
          </div>

          <div className="field">
            <label htmlFor={descId}>{es.incidents.descriptionLabel} *</label>
            <textarea
              id={descId}
              rows={4}
              className="input"
              placeholder={es.incidents.descriptionPlaceholder}
              value={descripcion}
              onChange={(e) => setDescripcion(e.target.value)}
              aria-required="true"
              aria-invalid={Boolean(errors.descripcion)}
              aria-describedby={errors.descripcion ? `${descHintId} ${descErrId}` : descHintId}
            />
            <p id={descHintId} className="muted small">
              {es.incidents.descriptionHint}
            </p>
            {errors.descripcion && (
              <p
                id={descErrId}
                role="alert"
                className="small"
                style={{ color: 'var(--danger-ink)' }}
              >
                {errors.descripcion}
              </p>
            )}
          </div>

          <div className="row">
            <button type="submit" className="btn btn--primary" disabled={submitting}>
              {submitting ? es.incidents.submitting : es.incidents.submit}
            </button>
          </div>
        </form>
      )}
    </section>
  );
}

export default IncidentForm;
