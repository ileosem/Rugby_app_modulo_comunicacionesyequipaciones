import React, { useId, useMemo, useState } from "react";

export type NoticiaCategoria = "general" | "base" | "senior";
export type NoticiaTipo = "noticia" | "jornada_puertas_abiertas" | "acto_institucional";

export interface NoticiaCta {
  texto: string;
  url: string;
  externo: boolean;
}

export interface NoticiaItem {
  id: string;
  titulo: string;
  resumen: string;
  contenido: string;
  categoria: NoticiaCategoria;
  tipo: NoticiaTipo;
  imagenUrl: string | null;
  cta: NoticiaCta | null;
  publicada: boolean;
  fechaPublicacion: string;
  fechaActualizacion: string;
}

export interface CrearNoticiaPayload {
  titulo: string;
  resumen: string;
  contenido: string;
  categoria: NoticiaCategoria;
  tipo: NoticiaTipo;
  imagenUrl: string | null;
  cta: NoticiaCta | null;
  publicada: boolean;
}

export interface AdminNewsFormProps {
  /** Roles del usuario autenticado (solo control visual; la autorización real es en servidor). */
  userRoles?: string[];
  /** Conector opcional al apiClient de G4 (POST /api/v1/comunicacion/noticias). */
  createNoticia?: (payload: CrearNoticiaPayload) => Promise<NoticiaItem>;
  /** Callback opcional cuando la noticia se crea correctamente. */
  onCreated?: (noticia: NoticiaItem) => void;
}

function isSafeUrl(url: string, allowRelative: boolean): boolean {
  const trimmed = url.trim();
  if (!trimmed) return false;
  if (allowRelative && trimmed.startsWith("/") && !trimmed.startsWith("//")) {
    return true;
  }
  try {
    const parsed = new URL(trimmed);
    return parsed.protocol === "https:";
  } catch {
    return false;
  }
}

/**
 * Pantalla administrativa de creación de noticias y actos institucionales (US5 / T061 — Carlota).
 * Usa exclusivamente tokens CSS del sistema de diseño común (Constitución v1.4.0, Principio VII)
 * y cumple WCAG 2.1 AA (etiquetas asociadas, errores por campo, áreas táctiles >= 44px, aria-live).
 */
export const AdminNewsForm: React.FC<AdminNewsFormProps> = ({
  userRoles = ["club_admin"],
  createNoticia,
  onCreated,
}) => {
  const canManage = useMemo(
    () => userRoles.some((r) => r === "club_admin" || r === "communications_staff"),
    [userRoles]
  );

  const [titulo, setTitulo] = useState<string>("");
  const [resumen, setResumen] = useState<string>("");
  const [contenido, setContenido] = useState<string>("");
  const [categoria, setCategoria] = useState<NoticiaCategoria>("general");
  const [tipo, setTipo] = useState<NoticiaTipo>("noticia");
  const [imagenUrl, setImagenUrl] = useState<string>("");
  const [incluirCta, setIncluirCta] = useState<boolean>(false);
  const [ctaTexto, setCtaTexto] = useState<string>("Quiero unirme");
  const [ctaUrl, setCtaUrl] = useState<string>("/quiero-unirme");
  const [ctaExterno, setCtaExterno] = useState<boolean>(false);
  const [publicada, setPublicada] = useState<boolean>(true);

  const [errors, setErrors] = useState<Record<string, string>>({});
  const [submitting, setSubmitting] = useState<boolean>(false);
  const [feedback, setFeedback] = useState<string>("");
  const [createdItems, setCreatedItems] = useState<NoticiaItem[]>([]);

  const headingId = useId();

  if (!canManage) {
    return (
      <section
        aria-labelledby={headingId}
        role="alert"
        style={{
          backgroundColor: "var(--surface)",
          color: "var(--text)",
          border: "1px solid var(--danger)",
          borderRadius: "16px",
          padding: "1.25rem",
          maxWidth: "48rem",
          margin: "0 auto",
        }}
      >
        <h1 id={headingId} style={{ margin: "0 0 0.5rem", fontSize: "1.25rem", color: "var(--danger)" }}>
          Acceso restringido a administración
        </h1>
        <p style={{ margin: 0 }}>
          Solo el personal de administración del club puede crear o publicar noticias y actos institucionales.
        </p>
      </section>
    );
  }

  const handleTipoChange = (nuevoTipo: NoticiaTipo) => {
    setTipo(nuevoTipo);
    if (nuevoTipo === "jornada_puertas_abiertas" && !incluirCta) {
      setIncluirCta(true);
      setCtaTexto("Quiero unirme");
      setCtaUrl("/quiero-unirme");
      setCtaExterno(false);
    }
  };

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    setFeedback("");

    const nextErrors: Record<string, string> = {};
    if (!titulo.trim()) {
      nextErrors.titulo = "Escribe un título claro para la publicación.";
    } else if (titulo.trim().length > 200) {
      nextErrors.titulo = "El título no puede superar los 200 caracteres.";
    }

    if (!resumen.trim()) {
      nextErrors.resumen = "Escribe un resumen breve para la tarjeta del listado.";
    } else if (resumen.trim().length > 500) {
      nextErrors.resumen = "El resumen no puede superar los 500 caracteres.";
    }

    if (!contenido.trim()) {
      nextErrors.contenido = "Escribe el contenido completo de la publicación.";
    }

    if (imagenUrl.trim() && !isSafeUrl(imagenUrl, true)) {
      nextErrors.imagenUrl = "Indica una URL segura (https://...) o una ruta relativa válida (/...).";
    }

    if (incluirCta) {
      if (!ctaTexto.trim()) {
        nextErrors.ctaTexto = "Indica el texto visible del botón (por ejemplo, «Quiero unirme»).";
      }
      if (!ctaUrl.trim() || !isSafeUrl(ctaUrl, !ctaExterno)) {
        nextErrors.ctaUrl = ctaExterno
          ? "Para enlaces externos debes indicar una URL https:// válida."
          : "Indica una ruta interna válida (por ejemplo, /quiero-unirme) o https://.";
      }
    }

    setErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) return;

    const payload: CrearNoticiaPayload = {
      titulo: titulo.trim(),
      resumen: resumen.trim(),
      contenido: contenido.trim(),
      categoria,
      tipo,
      imagenUrl: imagenUrl.trim() ? imagenUrl.trim() : null,
      cta: incluirCta
        ? {
            texto: ctaTexto.trim(),
            url: ctaUrl.trim(),
            externo: ctaExterno,
          }
        : null,
      publicada,
    };

    setSubmitting(true);
    try {
      const nowIso = new Date().toISOString();
      const created: NoticiaItem = createNoticia
        ? await createNoticia(payload)
        : {
            id: `not-local-${Date.now()}`,
            ...payload,
            fechaPublicacion: nowIso,
            fechaActualizacion: nowIso,
          };

      setCreatedItems((prev) => [created, ...prev]);
      onCreated?.(created);
      setTitulo("");
      setResumen("");
      setContenido("");
      setImagenUrl("");
      setErrors({});
      setFeedback(
        created.publicada
          ? "Noticia publicada correctamente y visible en el portal público."
          : "Borrador guardado correctamente (no visible para el público hasta su publicación)."
      );
    } catch (err) {
      setErrors({
        general:
          err instanceof Error
            ? err.message
            : "No se pudo guardar la noticia. Revisa tus permisos o inténtalo más tarde.",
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
        color: "var(--text)",
        padding: "1rem",
        maxWidth: "48rem",
        margin: "0 auto",
      }}
    >
      <header
        style={{
          marginBottom: "1rem",
          borderBottom: "1px solid var(--border)",
          paddingBottom: "0.75rem",
        }}
      >
        <h1 id={headingId} style={{ margin: 0, fontSize: "1.35rem" }}>
          Gestión de noticias y actos del club
        </h1>
        <p style={{ margin: "0.25rem 0 0", fontSize: "0.875rem", color: "var(--text-muted)" }}>
          Crea noticias, jornadas de puertas abiertas o actos institucionales para la web pública y la app móvil.
        </p>
      </header>

      <form
        onSubmit={handleSubmit}
        noValidate
        aria-label="Formulario para crear una noticia o acto institucional"
        style={{
          border: "1px solid var(--border)",
          borderRadius: "16px",
          padding: "1rem",
          backgroundColor: "var(--surface-alt)",
          display: "grid",
          gap: "0.85rem",
        }}
      >
        <div>
          <label htmlFor="admin-noticia-titulo" style={{ display: "block", fontWeight: 600 }}>
            Título *
          </label>
          <input
            id="admin-noticia-titulo"
            type="text"
            maxLength={200}
            value={titulo}
            onChange={(e) => setTitulo(e.target.value)}
            aria-invalid={Boolean(errors.titulo)}
            aria-describedby={errors.titulo ? "err-noticia-titulo" : undefined}
            placeholder="Ej.: Jornada de puertas abiertas de primavera"
            style={{
              width: "100%",
              minHeight: "44px",
              padding: "0.5rem",
              borderRadius: "8px",
              border: "1px solid var(--border)",
              backgroundColor: "var(--surface)",
              color: "var(--text)",
            }}
          />
          {errors.titulo && (
            <p id="err-noticia-titulo" role="alert" style={{ color: "var(--danger)", margin: "0.25rem 0 0", fontSize: "0.85rem" }}>
              {errors.titulo}
            </p>
          )}
        </div>

        <div>
          <label htmlFor="admin-noticia-resumen" style={{ display: "block", fontWeight: 600 }}>
            Resumen para tarjeta *
          </label>
          <input
            id="admin-noticia-resumen"
            type="text"
            maxLength={500}
            value={resumen}
            onChange={(e) => setResumen(e.target.value)}
            aria-invalid={Boolean(errors.resumen)}
            aria-describedby={errors.resumen ? "err-noticia-resumen" : undefined}
            placeholder="Extracto breve visible en el listado de noticias"
            style={{
              width: "100%",
              minHeight: "44px",
              padding: "0.5rem",
              borderRadius: "8px",
              border: "1px solid var(--border)",
              backgroundColor: "var(--surface)",
              color: "var(--text)",
            }}
          />
          {errors.resumen && (
            <p id="err-noticia-resumen" role="alert" style={{ color: "var(--danger)", margin: "0.25rem 0 0", fontSize: "0.85rem" }}>
              {errors.resumen}
            </p>
          )}
        </div>

        <div>
          <label htmlFor="admin-noticia-contenido" style={{ display: "block", fontWeight: 600 }}>
            Contenido completo *
          </label>
          <textarea
            id="admin-noticia-contenido"
            rows={5}
            value={contenido}
            onChange={(e) => setContenido(e.target.value)}
            aria-invalid={Boolean(errors.contenido)}
            aria-describedby={errors.contenido ? "err-noticia-contenido" : undefined}
            style={{
              width: "100%",
              padding: "0.5rem",
              borderRadius: "8px",
              border: "1px solid var(--border)",
              backgroundColor: "var(--surface)",
              color: "var(--text)",
            }}
          />
          {errors.contenido && (
            <p id="err-noticia-contenido" role="alert" style={{ color: "var(--danger)", margin: "0.25rem 0 0", fontSize: "0.85rem" }}>
              {errors.contenido}
            </p>
          )}
        </div>

        <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(200px, 1fr))", gap: "0.75rem" }}>
          <div>
            <label htmlFor="admin-noticia-categoria" style={{ display: "block", fontWeight: 600 }}>
              Categoría *
            </label>
            <select
              id="admin-noticia-categoria"
              value={categoria}
              onChange={(e) => setCategoria(e.target.value as NoticiaCategoria)}
              style={{
                width: "100%",
                minHeight: "44px",
                padding: "0.5rem",
                borderRadius: "8px",
                border: "1px solid var(--border)",
                backgroundColor: "var(--surface)",
                color: "var(--text)",
              }}
            >
              <option value="general">General (Club)</option>
              <option value="base">Escuelas y Base</option>
              <option value="senior">Senior</option>
            </select>
          </div>

          <div>
            <label htmlFor="admin-noticia-tipo" style={{ display: "block", fontWeight: 600 }}>
              Tipo de publicación *
            </label>
            <select
              id="admin-noticia-tipo"
              value={tipo}
              onChange={(e) => handleTipoChange(e.target.value as NoticiaTipo)}
              style={{
                width: "100%",
                minHeight: "44px",
                padding: "0.5rem",
                borderRadius: "8px",
                border: "1px solid var(--border)",
                backgroundColor: "var(--surface)",
                color: "var(--text)",
              }}
            >
              <option value="noticia">Noticia</option>
              <option value="jornada_puertas_abiertas">Jornada de puertas abiertas</option>
              <option value="acto_institucional">Acto institucional</option>
            </select>
          </div>
        </div>

        <div>
          <label htmlFor="admin-noticia-imagen" style={{ display: "block", fontWeight: 600 }}>
            URL de imagen (opcional)
          </label>
          <input
            id="admin-noticia-imagen"
            type="url"
            value={imagenUrl}
            onChange={(e) => setImagenUrl(e.target.value)}
            aria-invalid={Boolean(errors.imagenUrl)}
            aria-describedby={errors.imagenUrl ? "err-noticia-imagen" : "help-noticia-imagen"}
            placeholder="https://... o /assets/noticia.jpg"
            style={{
              width: "100%",
              minHeight: "44px",
              padding: "0.5rem",
              borderRadius: "8px",
              border: "1px solid var(--border)",
              backgroundColor: "var(--surface)",
              color: "var(--text)",
            }}
          />
          <p id="help-noticia-imagen" style={{ margin: "0.25rem 0 0", fontSize: "0.8rem", color: "var(--text-muted)" }}>
            Solo se admiten direcciones seguras (https://) o rutas relativas del portal.
          </p>
          {errors.imagenUrl && (
            <p id="err-noticia-imagen" role="alert" style={{ color: "var(--danger)", margin: "0.25rem 0 0", fontSize: "0.85rem" }}>
              {errors.imagenUrl}
            </p>
          )}
        </div>

        {/* Bloque opcional de CTA «Quiero unirme» */}
        <fieldset
          style={{
            border: "1px solid var(--border)",
            borderRadius: "12px",
            padding: "0.75rem",
            margin: 0,
          }}
        >
          <legend style={{ fontWeight: 600, padding: "0 0.35rem" }}>Llamada a la acción (CTA)</legend>
          <label style={{ display: "inline-flex", alignItems: "center", gap: "0.5rem", minHeight: "44px", cursor: "pointer" }}>
            <input
              type="checkbox"
              checked={incluirCta}
              onChange={(e) => setIncluirCta(e.target.checked)}
              style={{ width: "20px", height: "20px" }}
            />
            <span>Incluir botón de acción (ej. «Quiero unirme» hacia el formulario de contacto)</span>
          </label>

          {incluirCta && (
            <div style={{ display: "grid", gap: "0.65rem", marginTop: "0.5rem" }}>
              <div>
                <label htmlFor="admin-cta-texto" style={{ display: "block", fontWeight: 600 }}>
                  Texto del botón *
                </label>
                <input
                  id="admin-cta-texto"
                  type="text"
                  value={ctaTexto}
                  onChange={(e) => setCtaTexto(e.target.value)}
                  aria-invalid={Boolean(errors.ctaTexto)}
                  aria-describedby={errors.ctaTexto ? "err-cta-texto" : undefined}
                  style={{
                    width: "100%",
                    minHeight: "44px",
                    padding: "0.5rem",
                    borderRadius: "8px",
                    border: "1px solid var(--border)",
                    backgroundColor: "var(--surface)",
                    color: "var(--text)",
                  }}
                />
                {errors.ctaTexto && (
                  <p id="err-cta-texto" role="alert" style={{ color: "var(--danger)", margin: "0.25rem 0 0", fontSize: "0.85rem" }}>
                    {errors.ctaTexto}
                  </p>
                )}
              </div>

              <div>
                <label htmlFor="admin-cta-url" style={{ display: "block", fontWeight: 600 }}>
                  Destino del botón *
                </label>
                <input
                  id="admin-cta-url"
                  type="text"
                  value={ctaUrl}
                  onChange={(e) => setCtaUrl(e.target.value)}
                  aria-invalid={Boolean(errors.ctaUrl)}
                  aria-describedby={errors.ctaUrl ? "err-cta-url" : undefined}
                  style={{
                    width: "100%",
                    minHeight: "44px",
                    padding: "0.5rem",
                    borderRadius: "8px",
                    border: "1px solid var(--border)",
                    backgroundColor: "var(--surface)",
                    color: "var(--text)",
                  }}
                />
                {errors.ctaUrl && (
                  <p id="err-cta-url" role="alert" style={{ color: "var(--danger)", margin: "0.25rem 0 0", fontSize: "0.85rem" }}>
                    {errors.ctaUrl}
                  </p>
                )}
              </div>

              <label style={{ display: "inline-flex", alignItems: "center", gap: "0.5rem", minHeight: "44px", cursor: "pointer" }}>
                <input
                  type="checkbox"
                  checked={ctaExterno}
                  onChange={(e) => setCtaExterno(e.target.checked)}
                  style={{ width: "20px", height: "20px" }}
                />
                <span>Abrir como enlace externo (requiere https://)</span>
              </label>
            </div>
          )}
        </fieldset>

        <label style={{ display: "inline-flex", alignItems: "center", gap: "0.5rem", minHeight: "44px", cursor: "pointer", fontWeight: 600 }}>
          <input
            type="checkbox"
            checked={publicada}
            onChange={(e) => setPublicada(e.target.checked)}
            style={{ width: "20px", height: "20px" }}
          />
          <span>Publicar inmediatamente (desmarcar para guardar como borrador privado)</span>
        </label>

        {errors.general && (
          <p role="alert" style={{ color: "var(--danger)", margin: 0, fontWeight: 600 }}>
            {errors.general}
          </p>
        )}

        {feedback && (
          <p role="status" aria-live="polite" style={{ color: "var(--success)", margin: 0, fontWeight: 600 }}>
            {feedback}
          </p>
        )}

        <button
          type="submit"
          disabled={submitting}
          style={{
            minHeight: "44px",
            padding: "0.65rem 1.25rem",
            borderRadius: "10px",
            border: "none",
            backgroundColor: "var(--brand)",
            color: "var(--surface)",
            cursor: submitting ? "wait" : "pointer",
            fontWeight: 700,
          }}
        >
          {submitting ? "Guardando publicación..." : publicada ? "Publicar noticia" : "Guardar borrador"}
        </button>
      </form>

      {createdItems.length > 0 && (
        <div style={{ marginTop: "1.25rem" }}>
          <h2 style={{ fontSize: "1.05rem", margin: "0 0 0.5rem" }}>Publicaciones registradas en esta sesión</h2>
          <ul style={{ listStyle: "none", padding: 0, margin: 0, display: "grid", gap: "0.5rem" }}>
            {createdItems.map((item) => (
              <li
                key={item.id}
                style={{
                  border: "1px solid var(--border)",
                  borderRadius: "12px",
                  padding: "0.75rem",
                  backgroundColor: "var(--surface-alt)",
                  display: "flex",
                  justifyContent: "space-between",
                  alignItems: "center",
                  flexWrap: "wrap",
                  gap: "0.5rem",
                }}
              >
                <div>
                  <strong>{item.titulo}</strong>
                  <div style={{ fontSize: "0.82rem", color: "var(--text-muted)" }}>
                    Categoría: {item.categoria} · Tipo: {item.tipo}
                  </div>
                </div>
                <span
                  style={{
                    fontSize: "0.8rem",
                    fontWeight: 700,
                    padding: "0.2rem 0.6rem",
                    borderRadius: "999px",
                    border: `1px solid ${item.publicada ? "var(--success)" : "var(--accent)"}`,
                    color: item.publicada ? "var(--success)" : "var(--accent)",
                  }}
                >
                  {item.publicada ? "[v] Publicada" : "[~] Borrador"}
                </span>
              </li>
            ))}
          </ul>
        </div>
      )}
    </section>
  );
};

export default AdminNewsForm;
