import { useId, useState } from 'react';
import type { FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { ApiProblemError, apiClient } from '../api/apiClient';
import type {
  CrearSolicitudContactoResponse,
  SolicitudInteres
} from '../api/apiClient';
import es from '../i18n/es.json';

export interface ContactFormProps {
  /** Callback opcional cuando la solicitud se registra correctamente. */
  onSubmitted?: (response: CrearSolicitudContactoResponse) => void;
}

interface ContactFormErrors {
  nombreContacto?: string;
  email?: string;
  telefono?: string;
  aceptaAvisoPrivacidad?: string;
  general?: string;
}

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/;

export function ContactForm({ onSubmitted }: ContactFormProps) {
  const [nombreContacto, setNombreContacto] = useState<string>('');
  const [email, setEmail] = useState<string>('');
  const [telefono, setTelefono] = useState<string>('');
  const [interes, setInteres] = useState<'' | SolicitudInteres>('');
  const [aceptaAvisoPrivacidad, setAceptaAvisoPrivacidad] = useState<boolean>(false);

  const [errors, setErrors] = useState<ContactFormErrors>({});
  const [submitting, setSubmitting] = useState<boolean>(false);
  const [confirmation, setConfirmation] = useState<CrearSolicitudContactoResponse | null>(null);

  const headingId = useId();
  const baseId = useId();

  const validate = (): ContactFormErrors => {
    const next: ContactFormErrors = {};
    const trimmedName = nombreContacto.trim();
    const trimmedEmail = email.trim();
    const trimmedPhone = telefono.trim();

    if (!trimmedName) {
      next.nombreContacto = es.contact.validation.nombreRequired;
    }

    if (!trimmedEmail && !trimmedPhone) {
      next.email = es.contact.validation.contactRequired;
      next.telefono = es.contact.validation.contactRequired;
    } else {
      if (trimmedEmail && !EMAIL_PATTERN.test(trimmedEmail)) {
        next.email = es.contact.validation.emailInvalid;
      }
      if (trimmedPhone && trimmedPhone.replace(/\D/g, '').length < 9) {
        next.telefono = es.contact.validation.phoneInvalid;
      }
    }

    if (!aceptaAvisoPrivacidad) {
      next.aceptaAvisoPrivacidad = es.contact.validation.privacyRequired;
    }

    return next;
  };

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    const validationErrors = validate();
    if (Object.keys(validationErrors).length > 0) {
      setErrors({
        ...validationErrors,
        general: es.contact.validation.summary
      });
      return;
    }

    setErrors({});
    setSubmitting(true);
    try {
      const response = await apiClient.createSolicitudContacto({
        nombreContacto: nombreContacto.trim(),
        email: email.trim() ? email.trim() : null,
        telefono: telefono.trim() ? telefono.trim() : null,
        interes: interes === '' ? null : interes,
        aceptaAvisoPrivacidad
      });

      setConfirmation(response);
      setNombreContacto('');
      setEmail('');
      setTelefono('');
      setInteres('');
      setAceptaAvisoPrivacidad(false);
      onSubmitted?.(response);
    } catch (err) {
      if (err instanceof ApiProblemError) {
        const mapped: ContactFormErrors = {
          general: es.errors[err.code as keyof typeof es.errors] ?? err.detail
        };
        if (err.campos.includes('nombreContacto')) {
          mapped.nombreContacto = es.contact.validation.nombreRequired;
        }
        if (err.campos.includes('email')) {
          mapped.email = email.trim()
            ? es.contact.validation.emailInvalid
            : es.contact.validation.contactRequired;
        }
        if (err.campos.includes('telefono')) {
          mapped.telefono = telefono.trim()
            ? es.contact.validation.phoneInvalid
            : es.contact.validation.contactRequired;
        }
        if (err.campos.includes('aceptaAvisoPrivacidad')) {
          mapped.aceptaAvisoPrivacidad = es.contact.validation.privacyRequired;
        }
        setErrors(mapped);
      } else {
        setErrors({ general: es.states.errorTitle });
      }
    } finally {
      setSubmitting(false);
    }
  };

  if (confirmation) {
    return (
      <section className="card card--key stack" aria-labelledby={headingId} role="status" aria-live="polite">
        <div className="alert alert--ok">
          <div className="tx">
            <h2 id={headingId}>{es.contact.successTitle}</h2>
            <span>{confirmation.mensaje ?? es.contact.successDefault}</span>
          </div>
        </div>

        <div className="row">
          <span className="badge badge--info">
            {es.contact.successReference}: {confirmation.id}
          </span>
          <span className="badge badge--ok">{es.contact.successState}</span>
        </div>

        <div className="row">
          <button
            type="button"
            className="btn btn--primary"
            onClick={() => setConfirmation(null)}
          >
            {es.contact.sendAnother}
          </button>
          <Link to="/noticias" className="btn btn--outline">
            {es.contact.backToNews}
          </Link>
        </div>
      </section>
    );
  }

  const nameId = `${baseId}-nombre`;
  const nameErrId = `${baseId}-nombre-err`;
  const emailId = `${baseId}-email`;
  const emailErrId = `${baseId}-email-err`;
  const emailHintId = `${baseId}-contact-hint`;
  const phoneId = `${baseId}-telefono`;
  const phoneErrId = `${baseId}-telefono-err`;
  const interesId = `${baseId}-interes`;
  const privacyId = `${baseId}-privacidad`;
  const privacyErrId = `${baseId}-privacidad-err`;
  const privacyDescId = `${baseId}-privacidad-desc`;

  return (
    <section className="card stack" aria-labelledby={headingId}>
      <div>
        <h2 id={headingId}>{es.contact.heading}</h2>
        <p className="muted small">{es.contact.subtitle}</p>
      </div>

      <div className="alert" role="note">
        <div className="tx">
          <span className="small">{es.contact.minorDisclaimer}</span>
        </div>
      </div>

      {errors.general && (
        <div className="alert alert--danger" role="alert">
          <div className="tx">
            <strong>{es.states.errorTitle}</strong>
            <span>{errors.general}</span>
          </div>
        </div>
      )}

      <form onSubmit={(e) => void handleSubmit(e)} noValidate className="stack">
        <div className="field">
          <label htmlFor={nameId}>
            {es.contact.adultNameLabel} *
          </label>
          <input
            id={nameId}
            name="nombreContacto"
            type="text"
            autoComplete="name"
            className="input"
            placeholder={es.contact.adultNamePlaceholder}
            value={nombreContacto}
            onChange={(e) => setNombreContacto(e.target.value)}
            aria-required="true"
            aria-invalid={Boolean(errors.nombreContacto)}
            aria-describedby={errors.nombreContacto ? nameErrId : undefined}
          />
          {errors.nombreContacto && (
            <p id={nameErrId} role="alert" className="small" style={{ color: 'var(--danger-ink)' }}>
              {errors.nombreContacto}
            </p>
          )}
        </div>

        <p id={emailHintId} className="muted small">
          {es.contact.contactMethodHint}
        </p>

        <div className="field">
          <label htmlFor={emailId}>{es.contact.emailLabel}</label>
          <input
            id={emailId}
            name="email"
            type="email"
            autoComplete="email"
            className="input"
            placeholder={es.contact.emailPlaceholder}
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            aria-invalid={Boolean(errors.email)}
            aria-describedby={errors.email ? `${emailHintId} ${emailErrId}` : emailHintId}
          />
          {errors.email && (
            <p id={emailErrId} role="alert" className="small" style={{ color: 'var(--danger-ink)' }}>
              {errors.email}
            </p>
          )}
        </div>

        <div className="field">
          <label htmlFor={phoneId}>{es.contact.phoneLabel}</label>
          <input
            id={phoneId}
            name="telefono"
            type="tel"
            autoComplete="tel"
            className="input"
            placeholder={es.contact.phonePlaceholder}
            value={telefono}
            onChange={(e) => setTelefono(e.target.value)}
            aria-invalid={Boolean(errors.telefono)}
            aria-describedby={errors.telefono ? `${emailHintId} ${phoneErrId}` : emailHintId}
          />
          {errors.telefono && (
            <p id={phoneErrId} role="alert" className="small" style={{ color: 'var(--danger-ink)' }}>
              {errors.telefono}
            </p>
          )}
        </div>

        <div className="field">
          <label htmlFor={interesId}>{es.contact.interestLabel}</label>
          <select
            id={interesId}
            name="interes"
            className="input"
            value={interes}
            onChange={(e) => setInteres(e.target.value as '' | SolicitudInteres)}
          >
            <option value="">{es.contact.interests.none}</option>
            <option value="general">{es.contact.interests.general}</option>
            <option value="base">{es.contact.interests.base}</option>
            <option value="senior">{es.contact.interests.senior}</option>
            <option value="otro">{es.contact.interests.otro}</option>
          </select>
        </div>

        <div className="card" style={{ background: 'var(--app)' }}>
          <h3 className="small strong">{es.contact.privacyTitle}</h3>
          <p id={privacyDescId} className="muted small">
            {es.contact.privacyNotice}
          </p>

          <label
            htmlFor={privacyId}
            className="row"
            style={{ minHeight: '44px', cursor: 'pointer', alignItems: 'center' }}
          >
            <input
              id={privacyId}
              name="aceptaAvisoPrivacidad"
              type="checkbox"
              checked={aceptaAvisoPrivacidad}
              onChange={(e) => setAceptaAvisoPrivacidad(e.target.checked)}
              aria-required="true"
              aria-invalid={Boolean(errors.aceptaAvisoPrivacidad)}
              aria-describedby={
                errors.aceptaAvisoPrivacidad
                  ? `${privacyDescId} ${privacyErrId}`
                  : privacyDescId
              }
              style={{ width: '20px', height: '20px', flex: 'none' }}
            />
            <span>{es.contact.privacyAcceptLabel} *</span>
          </label>

          {errors.aceptaAvisoPrivacidad && (
            <p
              id={privacyErrId}
              role="alert"
              className="small"
              style={{ color: 'var(--danger-ink)' }}
            >
              {errors.aceptaAvisoPrivacidad}
            </p>
          )}
        </div>

        <div className="row">
          <button type="submit" className="btn btn--primary" disabled={submitting}>
            {submitting ? es.contact.submitting : es.contact.submit}
          </button>
        </div>
      </form>
    </section>
  );
}

export default ContactForm;
