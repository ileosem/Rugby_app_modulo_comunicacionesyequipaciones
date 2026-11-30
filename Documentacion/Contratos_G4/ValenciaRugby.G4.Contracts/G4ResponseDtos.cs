namespace ValenciaRugby.G4.Contracts;

/// <summary>Botón de llamada a la acción opcional en una noticia o acto.</summary>
public sealed record CtaDto(string Texto, string Url, bool Externo);

/// <summary>Publicación pública o institucional de G4.</summary>
public sealed record NoticiaDto(
    string Id,
    string Titulo,
    string Resumen,
    string Contenido,
    string Categoria,
    string Tipo,
    string? ImagenUrl,
    CtaDto? Cta,
    bool Publicada,
    DateTimeOffset FechaPublicacion,
    DateTimeOffset FechaActualizacion);

/// <summary>Aviso segmentado o alerta urgente de G4.</summary>
public sealed record AvisoDto(
    string Id,
    string Titulo,
    string Mensaje,
    string Prioridad,
    string Tipo,
    string Origen,
    string Estado,
    DateTimeOffset CreadoEn,
    DateTimeOffset? ExpiraEn);

/// <summary>Unidad física de inventario de equipación de G4 (sin deportistaId).</summary>
public sealed record EquipacionDto(
    string Id,
    string? UserId,
    string Prenda,
    string Talla,
    string? Numero,
    bool Reutilizable,
    string Estado,
    DateTimeOffset? AsignadaEn,
    DateTimeOffset? DevueltaEn,
    DateTimeOffset? LimpiezaEn,
    string? ActualizadaPorUserId,
    DateTimeOffset ActualizadaEn);

/// <summary>Incidencia de material reportada en G4.</summary>
public sealed record IncidenciaMaterialDto(
    string Id,
    string EquipacionId,
    string UserIdReportante,
    string UserIdDeportista,
    string Tipo,
    string Descripcion,
    string Prioridad,
    string Estado,
    DateTimeOffset CreadaEn,
    DateTimeOffset? ResueltaEn);

/// <summary>Resumen de solicitud de contacto «Quiero unirme» (solo club_admin).</summary>
public sealed record SolicitudContactoDto(
    string Id,
    string NombreContacto,
    string? Email,
    string? Telefono,
    string? Interes,
    bool AceptaAvisoPrivacidad,
    string Estado,
    DateTimeOffset CreadaEn,
    string? ActualizadaPorUserId,
    DateTimeOffset? ActualizadaEn);
