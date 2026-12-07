import React, { useCallback, useEffect, useId, useMemo, useState } from "react";

export type AvisoPrioridad = "informativa" | "importante" | "urgente";
export type AvisoTipo = "general" | "cambio_campo" | "actividad" | "material" | "cuota_vence";
export type AvisoOrigen = "manual" | "fuente_conselleria" | "evento_g2" | "evento_g3";
export type AvisoEstado = "activo" | "archivado";

export interface AvisoItem {
  id: string;
  titulo: string;
  mensaje: string;
  prioridad: AvisoPrioridad;
  tipo: AvisoTipo;
  origen: AvisoOrigen;
  estado: AvisoEstado;
  creadoEn: string;
  expiraEn: string | null;
}

export interface CrearAvisoPayload {
  titulo: string;
  mensaje: string;
  prioridad: AvisoPrioridad;
  tipo: AvisoTipo;
  rolesDestino?: string[];
  userIdsDestino?: string[];
  ambitosDestino?: string[];
  expiraEn?: string | null;
}

export interface NoticeCenterProps {
  /** Rol activo del usuario autenticado (solo para mostrar/ocultar controles; la autorización real es en servidor). */
  userRoles?: string[];
  /** Conector opcional al apiClient de G4 (Nicolás, T015). Si no se pasa, usa datos sintéticos locales. */
  fetchAvisos?: (soloActivos: boolean) => Promise<AvisoItem[]>;
  /** Conector opcional para POST /api/v1/comunicacion/avisos. */
  createAviso?: (payload: CrearAvisoPayload) => Promise<AvisoItem>;
}

/** Datos sintéticos de demostración en español (Principio XI: cero datos personales reales). */
const MOCK_AVISOS: AvisoItem[] = [
  {
    id: "avi-001",
    titulo: "Cambio urgente de campo",
    mensaje: "El entrenamiento de hoy del equipo Sub-16 pasa al Campo 2 a las 19:00 por aviso de lluvia.",
    prioridad: "urgente",
    tipo: "cambio_campo",
    origen: "manual",
    estado: "activo",
    creadoEn: "2026-12-01T10:00:00+01:00",
    expiraEn: "2026-12-31T21:00:00+01:00",
  },
  {
    id: "avi-002",
    titulo: "Cambio en actividad deportiva",
    mensaje: "El partido amistoso del sábado se adelanta a las 10:30 en el campo principal.",
    prioridad: "importante",
    tipo: "actividad",
    origen: "evento_g2",
    estado: "activo",
    creadoEn: "2026-12-01T09:15:00+01:00",
    expiraEn: null,
  },
  {
    id: "avi-003",
    titulo: "Reunión informativa de temporada",
    mensaje: "Recordatorio de reunión para familias y jugadores el viernes a las 19:00 en la sede del club.",
    prioridad: "informativa",
    tipo: "general",
    origen: "manual",
    estado: "activo",
    creadoEn: "2026-11-30T18:00:00+01:00",
    expiraEn: null,
  },
  {
    id: "avi-004-caducado",
    titulo: "Alerta meteorológica finalizada",
    mensaje: "Se reanudan los entrenamientos con normalidad tras finalizar el aviso de viento.",
    prioridad: "urgente",
    tipo: "cambio_campo",
    origen: "manual",
    estado: "activo",
    creadoEn: "2026-11-25T08:00:00+01:00",
    expiraEn: "2026-11-25T20:00:00+01:00",
  },
];

const PRIORIDAD_META: Record<AvisoPrioridad, { label: string; icon: string; tokenVar: string; textVar: string }> = {
  urgente: { label: "Urgente", icon: "!", tokenVar: "var(--danger)", textVar: "var(--danger-ink)" },
  importante: { label: "Importante", icon: "*", tokenVar: "var(--accent)", textVar: "var(--warn-ink)" },
  informativa: { label: "Informativa", icon: "i", tokenVar: "var(--info)", textVar: "var(--info)" },
};

const ORIGEN_LABEL: Record<AvisoOrigen, string> = {
  manual: "Aviso del club",
  fuente_conselleria: "Conselleria",
  evento_g2: "Actividad deportiva (G2)",
  evento_g3: "Cuotas (G3)",
};

function isExpired(aviso: AvisoItem, nowMs: number): boolean {
  if (!aviso.expiraEn) return false;
  const exp = Date.parse(aviso.expiraEn);
  return !Number.isNaN(exp) && exp <= nowMs;
}

function formatDate(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return iso;
  return date.toLocaleString("es-ES", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

/**
 * Pantalla del Centro de Avisos y pop-up urgente (US2 / T037 — Juan Carlos).
 * Usa exclusivamente tokens CSS del sistema de diseño común (Constitución v1.4.0, Principio VII)
 * y cumple WCAG 2.1 AA (foco visible, áreas táctiles >= 44px, información con icono+texto, aria-live).
 */
export const NoticeCenter: React.FC<NoticeCenterProps> = ({
  userRoles = ["player"],
  fetchAvisos,
  createAviso,
}) => {
  const [avisos, setAvisos] = useState<AvisoItem[]>([]);
  const [soloActivos, setSoloActivos] = useState<boolean>(true);
  const [status, setStatus] = useState<"loading" | "ready" | "error">("loading");
  const [errorMessage, setErrorMessage] = useState<string>("");
  const [readIds, setReadIds] = useState<Set<string>>(() => new Set());
  const [dismissedUrgentIds, setDismissedUrgentIds] = useState<Set<string>>(() => new Set());
  const [nowMs, setNowMs] = useState<number>(() => Date.now());
  const [reloadNonce, setReloadNonce] = useState<number>(0);

  // Estado del formulario manual (solo visible para club_admin / communications_staff en v1)
  const canCreate = useMemo(
    () => userRoles.some((r) => r === "club_admin" || r === "communications_staff"),
    [userRoles]
  );
  const [showCreateForm, setShowCreateForm] = useState<boolean>(false);
  const [titulo, setTitulo] = useState<string>("");
  const [mensaje, setMensaje] = useState<string>("");
  const [prioridad, setPrioridad] = useState<AvisoPrioridad>("informativa");
  const [tipo, setTipo] = useState<AvisoTipo>("general");
  const [destinatariosTexto, setDestinatariosTexto] = useState<string>("");
  const [expiraEn, setExpiraEn] = useState<string>("");
  const [formErrors, setFormErrors] = useState<Record<string, string>>({});
  const [formFeedback, setFormFeedback] = useState<string>("");
  const [submitting, setSubmitting] = useState<boolean>(false);

  const headingId = useId();
  const urgentTitleId = useId();
  const urgentDescId = useId();

  const triggerReload = useCallback(() => {
    setStatus("loading");
    setErrorMessage("");
    setReloadNonce((n) => n + 1);
  }, []);

  useEffect(() => {
    let cancelled = false;

    async function fetchItems() {
      try {
        const currentNow = Date.now();
        if (fetchAvisos) {
          const data = await fetchAvisos(soloActivos);
          if (cancelled) return;
          setAvisos(data);
        } else {
          const filtered = soloActivos
            ? MOCK_AVISOS.filter((a) => a.estado === "activo" && !isExpired(a, currentNow))
            : MOCK_AVISOS;
          if (cancelled) return;
          setAvisos(filtered);
        }
        setNowMs(currentNow);
        setErrorMessage("");
        setStatus("ready");
      } catch (err) {
        if (cancelled) return;
        setStatus("error");
        setErrorMessage(
          err instanceof Error
            ? err.message
            : "No se pudieron cargar los avisos en este momento. Inténtalo de nuevo."
        );
      }
    }

    void fetchItems();
    return () => {
      cancelled = true;
    };
  }, [fetchAvisos, soloActivos, reloadNonce]);

  const activeUrgentPopup = useMemo(() => {
    return (
      avisos.find(
        (a) =>
          a.prioridad === "urgente" &&
          a.estado === "activo" &&
          !isExpired(a, nowMs) &&
          !dismissedUrgentIds.has(a.id)
      ) ?? null
    );
  }, [avisos, nowMs, dismissedUrgentIds]);

  const unreadCount = useMemo(
    () => avisos.filter((a) => !readIds.has(a.id) && !isExpired(a, nowMs)).length,
    [avisos, readIds, nowMs]
  );

  // Cerrar el pop-up urgente con tecla Escape (WCAG 2.1 AA teclado)
  useEffect(() => {
    if (!activeUrgentPopup) return;
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        setDismissedUrgentIds((prev) => new Set(prev).add(activeUrgentPopup.id));
        setReadIds((prev) => new Set(prev).add(activeUrgentPopup.id));
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [activeUrgentPopup]);

  const markAsRead = (id: string) => {
    setReadIds((prev) => new Set(prev).add(id));
  };

  const handleDismissUrgent = (id: string) => {
    setDismissedUrgentIds((prev) => new Set(prev).add(id));
    markAsRead(id);
  };

  const handleCreateSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    setFormFeedback("");
    const errors: Record<string, string> = {};

    if (!titulo.trim()) errors.titulo = "Escribe un título breve para el aviso.";
    if (!mensaje.trim()) errors.mensaje = "Escribe el contenido del aviso.";

    const userIds = destinatariosTexto
      .split(",")
      .map((s) => s.trim())
      .filter(Boolean);

    if (userIds.length === 0) {
      errors.destinatarios = "Indica al menos un destinatario explícito (userId separado por comas).";
    }

    if (prioridad === "urgente") {
      if (!expiraEn) {
        errors.expiraEn = "Un aviso urgente requiere obligatoriamente una fecha y hora de caducidad.";
      } else if (Date.parse(expiraEn) <= Date.now()) {
        errors.expiraEn = "La fecha de caducidad debe ser posterior al momento actual.";
      }
    }

    setFormErrors(errors);
    if (Object.keys(errors).length > 0) return;

    const payload: CrearAvisoPayload = {
      titulo: titulo.trim(),
      mensaje: mensaje.trim(),
      prioridad,
      tipo,
      userIdsDestino: userIds,
      expiraEn: expiraEn ? new Date(expiraEn).toISOString() : null,
    };

    setSubmitting(true);
    try {
      const created: AvisoItem = createAviso
        ? await createAviso(payload)
        : {
            id: `avi-local-${Date.now()}`,
            titulo: payload.titulo,
            mensaje: payload.mensaje,
            prioridad: payload.prioridad,
            tipo: payload.tipo,
            origen: "manual",
            estado: "activo",
            creadoEn: new Date().toISOString(),
            expiraEn: payload.expiraEn ?? null,
          };

      setAvisos((prev) => [created, ...prev]);
      setTitulo("");
      setMensaje("");
      setDestinatariosTexto("");
      setExpiraEn("");
      setFormErrors({});
      setFormFeedback("Aviso enviado correctamente a los destinatarios indicados.");
    } catch (err) {
      setFormErrors({
        general:
          err instanceof Error
            ? err.message
            : "No se pudo enviar el aviso. Revisa tus permisos o inténtalo más tarde.",
      });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <section
      aria-labelledby={headingId}
      style={{
        backgroundColor: "var(--surface)",
        color: "var(--ink)",
        padding: "1rem",
        maxWidth: "48rem",
        margin: "0 auto",
      }}
    >
      {/* Cabecera con campana y contador de avisos sin leer */}
      <header
        style={{
          display: "flex",
          flexWrap: "wrap",
          alignItems: "center",
          justifyContent: "space-between",
          gap: "0.75rem",
          marginBottom: "1rem",
          borderBottom: "1px solid var(--line)",
          paddingBottom: "0.75rem",
        }}
      >
        <div style={{ display: "flex", alignItems: "center", gap: "0.625rem" }}>
          <span
            role="img"
            aria-label={`Campana de avisos, ${unreadCount} sin leer`}
            style={{
              display: "inline-flex",
              alignItems: "center",
              justifyContent: "center",
              minWidth: "44px",
              minHeight: "44px",
              borderRadius: "12px",
              backgroundColor: "var(--brand)",
              color: "var(--on-brand)",
              fontWeight: 700,
              position: "relative",
            }}
          >
            <svg width="22" height="22" viewBox="0 0 24 24" fill="none" aria-hidden="true">
              <path
                d="M12 3a6 6 0 0 0-6 6v3.5L4 15v1h16v-1l-2-2.5V9a6 6 0 0 0-6-6Zm0 18a2.5 2.5 0 0 0 2.45-2h-4.9A2.5 2.5 0 0 0 12 21Z"
                fill="currentColor"
              />
            </svg>
            {unreadCount > 0 && (
              <span
                aria-live="polite"
                style={{
                  position: "absolute",
                  top: "-4px",
                  right: "-4px",
                  minWidth: "20px",
                  height: "20px",
                  padding: "0 5px",
                  borderRadius: "999px",
                  backgroundColor: "var(--accent)",
                  color: "var(--accent-ink)",
                  fontSize: "0.75rem",
                  fontWeight: 700,
                  display: "inline-flex",
                  alignItems: "center",
                  justifyContent: "center",
                }}
              >
                {unreadCount}
              </span>
            )}
          </span>
          <div>
            <h1 id={headingId} style={{ margin: 0, fontSize: "1.35rem" }}>
              Centro de avisos
            </h1>
            <p style={{ margin: 0, fontSize: "0.875rem", color: "var(--muted)" }}>
              Avisos segmentados para tu perfil y alertas urgentes del club
            </p>
          </div>
        </div>

        <div style={{ display: "flex", gap: "0.5rem", flexWrap: "wrap" }}>
          <button
            type="button"
            onClick={() => {
              setStatus("loading");
              setSoloActivos((v) => !v);
            }}
            aria-pressed={!soloActivos}
            style={{
              minHeight: "44px",
              padding: "0.5rem 0.9rem",
              borderRadius: "10px",
              border: "1px solid var(--line)",
              backgroundColor: "var(--app)",
              color: "var(--ink)",
              cursor: "pointer",
              fontWeight: 600,
            }}
          >
            {soloActivos ? "Ver también caducados" : "Ver solo vigentes"}
          </button>

          {canCreate && (
            <button
              type="button"
              onClick={() => setShowCreateForm((v) => !v)}
              aria-expanded={showCreateForm}
              style={{
                minHeight: "44px",
                padding: "0.5rem 1rem",
                borderRadius: "10px",
                border: "none",
                backgroundColor: "var(--brand)",
                color: "var(--on-brand)",
                cursor: "pointer",
                fontWeight: 700,
              }}
            >
              {showCreateForm ? "Cerrar formulario" : "Nuevo aviso"}
            </button>
          )}
        </div>
      </header>

      {/* Ventana emergente (pop-up) para aviso urgente vigente */}
      {activeUrgentPopup && (
        <div
          role="alertdialog"
          aria-modal="true"
          aria-labelledby={urgentTitleId}
          aria-describedby={urgentDescId}
          style={{
            border: "2px solid var(--danger)",
            borderRadius: "16px",
            padding: "1rem 1.25rem",
            marginBottom: "1rem",
            backgroundColor: "var(--app)",
          }}
        >
          <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: "0.5rem" }}>
            <strong style={{ color: "var(--danger-ink)", fontSize: "0.875rem", textTransform: "uppercase" }}>
              [!] Aviso urgente vigente
            </strong>
            {activeUrgentPopup.expiraEn && (
              <span style={{ fontSize: "0.8rem", color: "var(--muted)" }}>
                Vigente hasta: {formatDate(activeUrgentPopup.expiraEn)}
              </span>
            )}
          </div>
          <h2 id={urgentTitleId} style={{ margin: "0.4rem 0", fontSize: "1.15rem" }}>
            {activeUrgentPopup.titulo}
          </h2>
          <p id={urgentDescId} style={{ margin: "0 0 0.75rem" }}>
            {activeUrgentPopup.mensaje}
          </p>
          <button
            type="button"
            onClick={() => handleDismissUrgent(activeUrgentPopup.id)}
            style={{
              minHeight: "44px",
              padding: "0.5rem 1.1rem",
              borderRadius: "10px",
              border: "none",
              backgroundColor: "var(--danger)",
              color: "var(--on-brand)",
              cursor: "pointer",
              fontWeight: 700,
            }}
          >
            Entendido, marcar como leído
          </button>
        </div>
      )}

      {/* Formulario de envío manual (club_admin / communications_staff) */}
      {canCreate && showCreateForm && (
        <form
          onSubmit={handleCreateSubmit}
          noValidate
          aria-label="Enviar nuevo aviso manual"
          style={{
            border: "1px solid var(--line)",
            borderRadius: "16px",
            padding: "1rem",
            marginBottom: "1.25rem",
            backgroundColor: "var(--app)",
            display: "grid",
            gap: "0.75rem",
          }}
        >
          <h2 style={{ margin: 0, fontSize: "1.1rem" }}>Enviar nueva notificación</h2>

          <div>
            <label htmlFor="aviso-titulo" style={{ display: "block", fontWeight: 600 }}>
              Título *
            </label>
            <input
              id="aviso-titulo"
              type="text"
              value={titulo}
              onChange={(e) => setTitulo(e.target.value)}
              aria-invalid={Boolean(formErrors.titulo)}
              aria-describedby={formErrors.titulo ? "err-titulo" : undefined}
              style={{ width: "100%", minHeight: "44px", padding: "0.5rem", borderRadius: "8px", border: "1px solid var(--line)" }}
            />
            {formErrors.titulo && (
              <p id="err-titulo" role="alert" style={{ color: "var(--danger-ink)", margin: "0.25rem 0 0", fontSize: "0.85rem" }}>
                {formErrors.titulo}
              </p>
            )}
          </div>

          <div>
            <label htmlFor="aviso-mensaje" style={{ display: "block", fontWeight: 600 }}>
              Mensaje *
            </label>
            <textarea
              id="aviso-mensaje"
              rows={3}
              value={mensaje}
              onChange={(e) => setMensaje(e.target.value)}
              aria-invalid={Boolean(formErrors.mensaje)}
              aria-describedby={formErrors.mensaje ? "err-mensaje" : undefined}
              style={{ width: "100%", padding: "0.5rem", borderRadius: "8px", border: "1px solid var(--line)" }}
            />
            {formErrors.mensaje && (
              <p id="err-mensaje" role="alert" style={{ color: "var(--danger-ink)", margin: "0.25rem 0 0", fontSize: "0.85rem" }}>
                {formErrors.mensaje}
              </p>
            )}
          </div>

          <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(180px, 1fr))", gap: "0.75rem" }}>
            <div>
              <label htmlFor="aviso-prioridad" style={{ display: "block", fontWeight: 600 }}>
                Prioridad
              </label>
              <select
                id="aviso-prioridad"
                value={prioridad}
                onChange={(e) => setPrioridad(e.target.value as AvisoPrioridad)}
                style={{ width: "100%", minHeight: "44px", padding: "0.5rem", borderRadius: "8px", border: "1px solid var(--line)" }}
              >
                <option value="informativa">Informativa</option>
                <option value="importante">Importante</option>
                <option value="urgente">Urgente (muestra pop-up)</option>
              </select>
            </div>

            <div>
              <label htmlFor="aviso-tipo" style={{ display: "block", fontWeight: 600 }}>
                Tipo de aviso
              </label>
              <select
                id="aviso-tipo"
                value={tipo}
                onChange={(e) => setTipo(e.target.value as AvisoTipo)}
                style={{ width: "100%", minHeight: "44px", padding: "0.5rem", borderRadius: "8px", border: "1px solid var(--line)" }}
              >
                <option value="general">General</option>
                <option value="cambio_campo">Cambio de campo (Conselleria / manual)</option>
                <option value="actividad">Actividad deportiva</option>
                <option value="material">Material</option>
                <option value="cuota_vence">Cuotas</option>
              </select>
            </div>
          </div>

          <div>
            <label htmlFor="aviso-destinatarios" style={{ display: "block", fontWeight: 600 }}>
              Destinatarios explícitos (userId separados por comas) *
            </label>
            <input
              id="aviso-destinatarios"
              type="text"
              placeholder="usr_player_01, usr_tutor_01"
              value={destinatariosTexto}
              onChange={(e) => setDestinatariosTexto(e.target.value)}
              aria-invalid={Boolean(formErrors.destinatarios)}
              aria-describedby={formErrors.destinatarios ? "err-dest" : "help-dest"}
              style={{ width: "100%", minHeight: "44px", padding: "0.5rem", borderRadius: "8px", border: "1px solid var(--line)" }}
            />
            <p id="help-dest" style={{ margin: "0.25rem 0 0", fontSize: "0.8rem", color: "var(--muted)" }}>
              Canal implementado en v1: notificación en la app. Estimación automática de colectivos y WhatsApp quedan como diseño futuro.
            </p>
            {formErrors.destinatarios && (
              <p id="err-dest" role="alert" style={{ color: "var(--danger-ink)", margin: "0.25rem 0 0", fontSize: "0.85rem" }}>
                {formErrors.destinatarios}
              </p>
            )}
          </div>

          <div>
            <label htmlFor="aviso-expira" style={{ display: "block", fontWeight: 600 }}>
              Caducidad {prioridad === "urgente" ? "(obligatoria en urgentes) *" : "(opcional)"}
            </label>
            <input
              id="aviso-expira"
              type="datetime-local"
              value={expiraEn}
              onChange={(e) => setExpiraEn(e.target.value)}
              aria-invalid={Boolean(formErrors.expiraEn)}
              aria-describedby={formErrors.expiraEn ? "err-expira" : undefined}
              style={{ width: "100%", minHeight: "44px", padding: "0.5rem", borderRadius: "8px", border: "1px solid var(--line)" }}
            />
            {formErrors.expiraEn && (
              <p id="err-expira" role="alert" style={{ color: "var(--danger-ink)", margin: "0.25rem 0 0", fontSize: "0.85rem" }}>
                {formErrors.expiraEn}
              </p>
            )}
          </div>

          {formErrors.general && (
            <p role="alert" style={{ color: "var(--danger-ink)", margin: 0, fontWeight: 600 }}>
              {formErrors.general}
            </p>
          )}
          {formFeedback && (
            <p role="status" aria-live="polite" style={{ color: "var(--ok-ink)", margin: 0, fontWeight: 600 }}>
              {formFeedback}
            </p>
          )}

          <button
            type="submit"
            disabled={submitting}
            style={{
              minHeight: "44px",
              padding: "0.6rem 1.2rem",
              borderRadius: "10px",
              border: "none",
              backgroundColor: "var(--brand)",
              color: "var(--on-brand)",
              cursor: submitting ? "wait" : "pointer",
              fontWeight: 700,
            }}
          >
            {submitting ? "Enviando aviso..." : "Enviar aviso"}
          </button>
        </form>
      )}

      {/* Estado de carga */}
      {status === "loading" && (
        <div role="status" aria-live="polite" style={{ padding: "1.5rem", textAlign: "center" }}>
          Cargando tus avisos...
        </div>
      )}

      {/* Estado de error */}
      {status === "error" && (
        <div
          role="alert"
          style={{
            border: "1px solid var(--danger)",
            borderRadius: "12px",
            padding: "1rem",
            backgroundColor: "var(--app)",
          }}
        >
          <p style={{ margin: "0 0 0.75rem", color: "var(--danger-ink)", fontWeight: 600 }}>
            {errorMessage}
          </p>
          <button
            type="button"
            onClick={triggerReload}
            style={{
              minHeight: "44px",
              padding: "0.5rem 1rem",
              borderRadius: "10px",
              border: "1px solid var(--line)",
              backgroundColor: "var(--surface)",
              color: "var(--ink)",
              cursor: "pointer",
            }}
          >
            Reintentar
          </button>
        </div>
      )}

      {/* Estado vacío */}
      {status === "ready" && avisos.length === 0 && (
        <div
          role="status"
          style={{
            border: "1px dashed var(--line)",
            borderRadius: "16px",
            padding: "1.5rem",
            textAlign: "center",
            color: "var(--muted)",
          }}
        >
          No tienes avisos {soloActivos ? "vigentes" : "registrados"} en este momento.
        </div>
      )}

      {/* Listado de avisos */}
      {status === "ready" && avisos.length > 0 && (
        <ul
          aria-label="Lista de avisos"
          style={{ listStyle: "none", padding: 0, margin: 0, display: "grid", gap: "0.75rem" }}
        >
          {avisos.map((aviso) => {
            const meta = PRIORIDAD_META[aviso.prioridad];
            const expired = isExpired(aviso, nowMs);
            const isRead = readIds.has(aviso.id);

            return (
              <li
                key={aviso.id}
                style={{
                  border: "1px solid var(--line)",
                  borderLeft: `5px solid ${meta.tokenVar}`,
                  borderRadius: "16px",
                  padding: "1rem",
                  backgroundColor: "var(--app)",
                  opacity: expired ? 0.75 : 1,
                }}
              >
                <div style={{ display: "flex", flexWrap: "wrap", justifyContent: "space-between", gap: "0.5rem" }}>
                  <div style={{ display: "flex", flexWrap: "wrap", gap: "0.4rem", alignItems: "center" }}>
                    <span
                      style={{
                        display: "inline-block",
                        padding: "0.15rem 0.55rem",
                        borderRadius: "999px",
                        border: `1px solid ${meta.textVar}`,
                        color: meta.textVar,
                        fontSize: "0.8rem",
                        fontWeight: 700,
                      }}
                    >
                      [{meta.icon}] {meta.label}
                    </span>
                    <span style={{ fontSize: "0.8rem", color: "var(--muted)" }}>
                      {ORIGEN_LABEL[aviso.origen]}
                    </span>
                    {expired && (
                      <span
                        style={{
                          fontSize: "0.78rem",
                          fontWeight: 700,
                          color: "var(--muted)",
                        }}
                      >
                        (Caducado)
                      </span>
                    )}
                  </div>
                  <time dateTime={aviso.creadoEn} style={{ fontSize: "0.8rem", color: "var(--muted)" }}>
                    {formatDate(aviso.creadoEn)}
                  </time>
                </div>

                <h3 style={{ margin: "0.5rem 0 0.25rem", fontSize: "1.05rem" }}>{aviso.titulo}</h3>
                <p style={{ margin: "0 0 0.75rem" }}>{aviso.mensaje}</p>

                <div style={{ display: "flex", flexWrap: "wrap", justifyContent: "space-between", alignItems: "center", gap: "0.5rem" }}>
                  <span style={{ fontSize: "0.8rem", color: "var(--muted)" }}>
                    {aviso.expiraEn ? `Caduca: ${formatDate(aviso.expiraEn)}` : "Sin fecha de caducidad"}
                  </span>
                  {!isRead ? (
                    <button
                      type="button"
                      onClick={() => markAsRead(aviso.id)}
                      style={{
                        minHeight: "44px",
                        padding: "0.4rem 0.85rem",
                        borderRadius: "10px",
                        border: "1px solid var(--line)",
                        backgroundColor: "var(--surface)",
                        color: "var(--ink)",
                        cursor: "pointer",
                        fontWeight: 600,
                      }}
                    >
                      Marcar como leído
                    </button>
                  ) : (
                    <span style={{ fontSize: "0.8rem", color: "var(--ok-ink)", fontWeight: 600 }}>
                      Leído
                    </span>
                  )}
                </div>
              </li>
            );
          })}
        </ul>
      )}
    </section>
  );
};

export default NoticeCenter;
