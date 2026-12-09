import React, { useCallback, useEffect, useId, useMemo, useState } from "react";

export type SolicitudEstado = "recibida" | "en_seguimiento" | "cerrada";
export type SolicitudInteres = "general" | "base" | "senior" | "otro";

export interface SolicitudContactoItem {
  id: string;
  nombreContacto: string;
  email: string | null;
  telefono: string | null;
  interes: SolicitudInteres | null;
  mensaje?: string | null;
  aceptaAvisoPrivacidad: boolean;
  estado: SolicitudEstado;
  creadaEn: string;
  actualizadaPorUserId: string | null;
  actualizadaEn: string | null;
}

export interface ContactRequestQueueProps {
  /** Roles del usuario autenticado (solo control visual; el servidor impone 403 a otros perfiles). */
  userRoles?: string[];
  /** Identificador de usuario actual para la vista local de demostración. */
  currentUserId?: string;
  /** Conector opcional a GET /api/v1/comunicacion/solicitudes-contacto (Nicolás, apiClient.ts). */
  fetchSolicitudes?: (estado?: SolicitudEstado) => Promise<SolicitudContactoItem[]>;
  /** Conector opcional a PATCH /api/v1/comunicacion/solicitudes-contacto/{id}/estado. */
  updateSolicitudEstado?: (
    id: string,
    nuevoEstado: "en_seguimiento" | "cerrada"
  ) => Promise<SolicitudContactoItem>;
}

/** Datos sintéticos de demostración en español (Principio XI y FR-024: sin datos reales ni de menores). */
const MOCK_SOLICITUDES: SolicitudContactoItem[] = [
  {
    id: "sol-001",
    nombreContacto: "Ana Pérez (ficticio)",
    email: "ana.ficticia@example.org",
    telefono: null,
    interes: "base",
    aceptaAvisoPrivacidad: true,
    estado: "recibida",
    creadaEn: "2026-11-30T10:00:00+01:00",
    actualizadaPorUserId: null,
    actualizadaEn: null,
  },
  {
    id: "sol-002",
    nombreContacto: "Carlos López (ficticio)",
    email: null,
    telefono: "+34 600 000 002",
    interes: "senior",
    aceptaAvisoPrivacidad: true,
    estado: "en_seguimiento",
    creadaEn: "2026-11-29T09:00:00+01:00",
    actualizadaPorUserId: "usr_01HXADMIN",
    actualizadaEn: "2026-11-29T12:00:00+01:00",
  },
];

const ESTADO_META: Record<SolicitudEstado, { label: string; icon: string; tokenVar: string; textVar: string }> = {
  recibida: { label: "Recibida", icon: "N", tokenVar: "var(--info)", textVar: "var(--info)" },
  en_seguimiento: { label: "En seguimiento", icon: "~", tokenVar: "var(--accent)", textVar: "var(--warn-ink)" },
  cerrada: { label: "Cerrada", icon: "v", tokenVar: "var(--ok)", textVar: "var(--ok-ink)" },
};

const INTERES_LABEL: Record<SolicitudInteres, string> = {
  general: "Información general",
  base: "Escuela / Base",
  senior: "Senior",
  otro: "Otro",
};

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
 * Cola privada de seguimiento de solicitudes «Quiero unirme» para administración (US5 / T061 — Carlota).
 * Aplica únicamente las transiciones recibida → en_seguimiento → cerrada (FR-026),
 * usa los tokens CSS comunes (4 temas) y cubre carga, vacío, éxito y error en español (WCAG 2.1 AA).
 */
export const ContactRequestQueue: React.FC<ContactRequestQueueProps> = ({
  userRoles = ["club_admin"],
  currentUserId = "usr_01HXADMIN",
  fetchSolicitudes,
  updateSolicitudEstado,
}) => {
  const canManage = useMemo(
    () => userRoles.some((r) => r === "club_admin" || r === "communications_staff"),
    [userRoles]
  );

  const [solicitudes, setSolicitudes] = useState<SolicitudContactoItem[]>([]);
  const [filtroEstado, setFiltroEstado] = useState<"todas" | SolicitudEstado>("todas");
  const [status, setStatus] = useState<"loading" | "ready" | "error">("loading");
  const [errorMessage, setErrorMessage] = useState<string>("");
  const [actionFeedback, setActionFeedback] = useState<string>("");
  const [actionError, setActionError] = useState<string>("");
  const [updatingId, setUpdatingId] = useState<string | null>(null);
  const [reloadNonce, setReloadNonce] = useState<number>(0);

  const headingId = useId();

  const triggerReload = useCallback(() => {
    setStatus("loading");
    setErrorMessage("");
    setReloadNonce((n) => n + 1);
  }, []);

  useEffect(() => {
    if (!canManage) return;
    let cancelled = false;

    async function fetchItems() {
      try {
        const estadoParam = filtroEstado === "todas" ? undefined : filtroEstado;
        if (fetchSolicitudes) {
          const data = await fetchSolicitudes(estadoParam);
          if (cancelled) return;
          setSolicitudes(data);
        } else {
          const filtered = estadoParam
            ? MOCK_SOLICITUDES.filter((s) => s.estado === estadoParam)
            : MOCK_SOLICITUDES;
          if (cancelled) return;
          setSolicitudes(filtered);
        }
        setErrorMessage("");
        setStatus("ready");
      } catch (err) {
        if (cancelled) return;
        setStatus("error");
        setErrorMessage(
          err instanceof Error
            ? err.message
            : "No se pudieron cargar las solicitudes de contacto. Inténtalo de nuevo."
        );
      }
    }

    void fetchItems();
    return () => {
      cancelled = true;
    };
  }, [canManage, fetchSolicitudes, filtroEstado, reloadNonce]);

  if (!canManage) {
    return (
      <section
        aria-labelledby={headingId}
        role="alert"
        style={{
          backgroundColor: "var(--surface)",
          color: "var(--ink)",
          border: "1px solid var(--danger)",
          borderRadius: "16px",
          padding: "1.25rem",
          width: "100%",
        }}
      >
        <h1 id={headingId} style={{ margin: "0 0 0.5rem", fontSize: "1.25rem", color: "var(--danger-ink)" }}>
          Acceso restringido a administración
        </h1>
        <p style={{ margin: 0 }}>
          Por privacidad, únicamente la administración del club puede consultar y gestionar las solicitudes de contacto «Quiero unirme».
        </p>
      </section>
    );
  }

  const handleTransition = async (item: SolicitudContactoItem, nuevoEstado: "en_seguimiento" | "cerrada") => {
    setActionFeedback("");
    setActionError("");
    setUpdatingId(item.id);
    try {
      const updated: SolicitudContactoItem = updateSolicitudEstado
        ? await updateSolicitudEstado(item.id, nuevoEstado)
        : {
            ...item,
            estado: nuevoEstado,
            actualizadaPorUserId: currentUserId,
            actualizadaEn: new Date().toISOString(),
          };

      setSolicitudes((prev) => {
        const next = prev.map((s) => (s.id === item.id ? updated : s));
        return filtroEstado === "todas" ? next : next.filter((s) => s.estado === filtroEstado);
      });
      setActionFeedback(
        `Solicitud de ${item.nombreContacto} actualizada a «${ESTADO_META[nuevoEstado].label}».`
      );
    } catch (err) {
      setActionError(
        err instanceof Error
          ? err.message
          : "No se pudo actualizar el estado de la solicitud. Comprueba si ya fue modificada."
      );
    } finally {
      setUpdatingId(null);
    }
  };

  return (
    <section
      aria-labelledby={headingId}
      style={{
        backgroundColor: "var(--surface)",
        color: "var(--ink)",
        padding: "1rem",
        borderRadius: "16px",
        border: "var(--line-w) solid var(--line)",
        width: "100%",
      }}
    >
      <header
        style={{
          display: "flex",
          flexWrap: "wrap",
          justifyContent: "space-between",
          alignItems: "center",
          gap: "0.75rem",
          marginBottom: "1rem",
          borderBottom: "1px solid var(--line)",
          paddingBottom: "0.75rem",
        }}
      >
        <div>
          <h1 id={headingId} style={{ margin: 0, fontSize: "1.35rem" }}>
            Solicitudes de contacto («Quiero unirme»)
          </h1>
          <p style={{ margin: "0.25rem 0 0", fontSize: "0.875rem", color: "var(--muted)" }}>
            Seguimiento interno exclusivo de administración: Recibida → En seguimiento → Cerrada.
          </p>
        </div>

        <div role="group" aria-label="Filtrar solicitudes por estado" style={{ display: "flex", gap: "0.4rem", flexWrap: "wrap" }}>
          {(["todas", "recibida", "en_seguimiento", "cerrada"] as const).map((option) => {
            const active = filtroEstado === option;
            const label = option === "todas" ? "Todas" : ESTADO_META[option].label;
            return (
              <button
                key={option}
                type="button"
                aria-pressed={active}
                onClick={() => {
                  setStatus("loading");
                  setFiltroEstado(option);
                }}
                style={{
                  minHeight: "44px",
                  padding: "0.45rem 0.85rem",
                  borderRadius: "10px",
                  border: active ? "2px solid var(--brand)" : "1px solid var(--line)",
                  backgroundColor: active ? "var(--brand)" : "var(--app)",
                  color: active ? "var(--on-brand)" : "var(--ink)",
                  cursor: "pointer",
                  fontWeight: 600,
                }}
              >
                {label}
              </button>
            );
          })}
        </div>
      </header>

      {actionFeedback && (
        <p
          role="status"
          aria-live="polite"
          style={{
            color: "var(--ok-ink)",
            fontWeight: 600,
            margin: "0 0 0.75rem",
            padding: "0.6rem 0.85rem",
            borderRadius: "10px",
            border: "1px solid var(--ok)",
            backgroundColor: "var(--app)",
          }}
        >
          {actionFeedback}
        </p>
      )}

      {actionError && (
        <p
          role="alert"
          style={{
            color: "var(--danger-ink)",
            fontWeight: 600,
            margin: "0 0 0.75rem",
            padding: "0.6rem 0.85rem",
            borderRadius: "10px",
            border: "1px solid var(--danger)",
            backgroundColor: "var(--app)",
          }}
        >
          {actionError}
        </p>
      )}

      {status === "loading" && (
        <div role="status" aria-live="polite" style={{ padding: "1.5rem", textAlign: "center" }}>
          Cargando solicitudes de contacto...
        </div>
      )}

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

      {status === "ready" && solicitudes.length === 0 && (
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
          No hay solicitudes de contacto en este estado.
        </div>
      )}

      {status === "ready" && solicitudes.length > 0 && (
        <ul
          aria-label="Cola de solicitudes de contacto"
          style={{ listStyle: "none", padding: 0, margin: 0, display: "grid", gap: "0.75rem" }}
        >
          {solicitudes.map((item) => {
            const meta = ESTADO_META[item.estado];
            const isUpdating = updatingId === item.id;
            return (
              <li
                key={item.id}
                style={{
                  border: "1px solid var(--line)",
                  borderLeft: `5px solid ${meta.tokenVar}`,
                  borderRadius: "16px",
                  padding: "1rem",
                  backgroundColor: "var(--app)",
                  display: "grid",
                  gap: "0.5rem",
                }}
              >
                <div style={{ display: "flex", flexWrap: "wrap", justifyContent: "space-between", gap: "0.5rem", alignItems: "center" }}>
                  <div style={{ display: "flex", flexWrap: "wrap", gap: "0.5rem", alignItems: "center" }}>
                    <span
                      style={{
                        display: "inline-block",
                        padding: "0.15rem 0.6rem",
                        borderRadius: "999px",
                        border: `1px solid ${meta.textVar}`,
                        color: meta.textVar,
                        fontSize: "0.8rem",
                        fontWeight: 700,
                      }}
                    >
                      [{meta.icon}] {meta.label}
                    </span>
                    {item.interes && (
                      <span style={{ fontSize: "0.82rem", color: "var(--muted)" }}>
                        Interés: {INTERES_LABEL[item.interes]}
                      </span>
                    )}
                  </div>
                  <time dateTime={item.creadaEn} style={{ fontSize: "0.8rem", color: "var(--muted)" }}>
                    Recibida: {formatDate(item.creadaEn)}
                  </time>
                </div>

                <div>
                  <h2 style={{ margin: "0 0 0.25rem", fontSize: "1.05rem" }}>{item.nombreContacto}</h2>
                  <p style={{ margin: 0, fontSize: "0.9rem" }}>
                    {item.email && <span>Correo: {item.email}</span>}
                    {item.email && item.telefono && <span> · </span>}
                    {item.telefono && <span>Teléfono: {item.telefono}</span>}
                  </p>
                </div>

                <div
                  style={{
                    padding: "0.65rem 0.85rem",
                    borderRadius: "10px",
                    backgroundColor: "var(--surface)",
                    border: "1px solid var(--line)",
                    fontSize: "0.9rem",
                  }}
                >
                  <strong style={{ display: "block", fontSize: "0.78rem", color: "var(--muted)", marginBottom: "0.2rem" }}>
                    Mensaje enviado
                  </strong>
                  <span>
                    {item.mensaje?.trim()
                      ? item.mensaje
                      : `Solicitud de contacto${item.interes ? ` sobre ${INTERES_LABEL[item.interes]}` : ""}.`}
                  </span>
                </div>

                <div style={{ display: "flex", flexWrap: "wrap", justifyContent: "space-between", alignItems: "center", gap: "0.5rem" }}>
                  <span style={{ fontSize: "0.8rem", color: "var(--muted)" }}>
                    {item.actualizadaEn
                      ? `Última actualización: ${formatDate(item.actualizadaEn)} (${item.actualizadaPorUserId ?? "admin"})`
                      : "Pendiente de primera revisión"}
                  </span>

                  {item.estado === "recibida" && (
                    <button
                      type="button"
                      disabled={isUpdating}
                      onClick={() => void handleTransition(item, "en_seguimiento")}
                      style={{
                        minHeight: "44px",
                        padding: "0.45rem 1rem",
                        borderRadius: "10px",
                        border: "none",
                        backgroundColor: "var(--brand)",
                        color: "var(--on-brand)",
                        cursor: isUpdating ? "wait" : "pointer",
                        fontWeight: 700,
                      }}
                    >
                      {isUpdating ? "Actualizando..." : "Iniciar seguimiento"}
                    </button>
                  )}

                  {item.estado === "en_seguimiento" && (
                    <button
                      type="button"
                      disabled={isUpdating}
                      onClick={() => void handleTransition(item, "cerrada")}
                      style={{
                        minHeight: "44px",
                        padding: "0.45rem 1rem",
                        borderRadius: "10px",
                        border: "none",
                        backgroundColor: "var(--brand)",
                        color: "var(--on-brand)",
                        cursor: isUpdating ? "wait" : "pointer",
                        fontWeight: 700,
                      }}
                    >
                      {isUpdating ? "Cerrando..." : "Marcar como cerrada"}
                    </button>
                  )}

                  {item.estado === "cerrada" && (
                    <span style={{ fontSize: "0.82rem", color: "var(--ok-ink)", fontWeight: 700 }}>
                      Seguimiento finalizado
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

export default ContactRequestQueue;
