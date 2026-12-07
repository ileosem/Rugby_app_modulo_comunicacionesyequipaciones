namespace ComunicacionEquipaciones.Api.Domain;

/// <summary>
/// Entidad propietaria de G4 que representa un reporte de incidencia de material.
/// Registrar una incidencia NO cambia automáticamente el estado de la Equipacion asociada (FR-013).
/// Cumple specs/001-comunicacion-equipaciones/data-model.md (T051).
/// </summary>
public sealed class IncidenciaMaterial
{
    public string Id { get; init; } = string.Empty;

    public string EquipacionId { get; init; } = string.Empty;

    /// <summary>
    /// Usuario autenticado que reporta la incidencia (player, tutor o coach).
    /// </summary>
    public string UserIdReportante { get; init; } = string.Empty;

    /// <summary>
    /// Referencia opaca de G1 al deportista afectado (^usr_[A-Za-z0-9_-]+$).
    /// </summary>
    public string UserIdDeportista { get; init; } = string.Empty;

    public TipoIncidenciaMaterial Tipo { get; init; }

    public string Descripcion { get; init; } = string.Empty;

    public PrioridadIncidencia Prioridad { get; init; }

    public EstadoIncidenciaMaterial Estado { get; private set; } = EstadoIncidenciaMaterial.Abierta;

    public DateTimeOffset CreadaEn { get; init; }

    /// <summary>
    /// Solo se establece cuando la incidencia pasa a estado Resuelta; permanece nulo en Rechazada.
    /// </summary>
    public DateTimeOffset? ResueltaEn { get; private set; }

    /// <summary>
    /// Auditoría interna del usuario kit_staff que realizó la última transición.
    /// </summary>
    public string? ActualizadaPorUserId { get; private set; }

    public DateTimeOffset? ActualizadaEn { get; private set; }

    public IncidenciaMaterial() { }

    public IncidenciaMaterial(
        string id,
        string equipacionId,
        string userIdReportante,
        string userIdDeportista,
        TipoIncidenciaMaterial tipo,
        string descripcion,
        PrioridadIncidencia prioridad,
        DateTimeOffset creadaEn)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("El identificador de la incidencia es obligatorio.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(equipacionId))
        {
            throw new ArgumentException("La referencia a la equipación es obligatoria.", nameof(equipacionId));
        }

        if (string.IsNullOrWhiteSpace(userIdReportante))
        {
            throw new ArgumentException("El usuario reportante es obligatorio.", nameof(userIdReportante));
        }

        if (string.IsNullOrWhiteSpace(userIdDeportista))
        {
            throw new ArgumentException("El usuario deportista afectado es obligatorio.", nameof(userIdDeportista));
        }

        if (string.IsNullOrWhiteSpace(descripcion))
        {
            throw new ArgumentException("La descripción de la incidencia no puede estar vacía.", nameof(descripcion));
        }

        Id = id;
        EquipacionId = equipacionId;
        UserIdReportante = userIdReportante;
        UserIdDeportista = userIdDeportista;
        Tipo = tipo;
        Descripcion = descripcion.Trim();
        Prioridad = prioridad;
        Estado = EstadoIncidenciaMaterial.Abierta;
        CreadaEn = creadaEn;
        ResueltaEn = null;
    }

    /// <summary>
    /// Aplica una transición de estado (solo permitida a kit_staff).
    /// Lanza InvalidOperationException (mapear a 409 g4.state.conflict) ante transiciones incompatibles.
    /// </summary>
    public void CambiarEstado(
        EstadoIncidenciaMaterial nuevoEstado,
        string actorUserId,
        DateTimeOffset ahora)
    {
        if (string.IsNullOrWhiteSpace(actorUserId))
        {
            throw new ArgumentException("El actor kit_staff es obligatorio.", nameof(actorUserId));
        }

        if (nuevoEstado == Estado)
        {
            throw new InvalidOperationException("La incidencia ya se encuentra en el estado solicitado.");
        }

        var transicionValida = (Estado, nuevoEstado) switch
        {
            (EstadoIncidenciaMaterial.Abierta, EstadoIncidenciaMaterial.EnRevision) => true,
            (EstadoIncidenciaMaterial.Abierta, EstadoIncidenciaMaterial.Resuelta) => true,
            (EstadoIncidenciaMaterial.Abierta, EstadoIncidenciaMaterial.Rechazada) => true,
            (EstadoIncidenciaMaterial.EnRevision, EstadoIncidenciaMaterial.Resuelta) => true,
            (EstadoIncidenciaMaterial.EnRevision, EstadoIncidenciaMaterial.Rechazada) => true,
            _ => false
        };

        if (!transicionValida)
        {
            throw new InvalidOperationException(
                $"Transición no permitida de '{Estado}' a '{nuevoEstado}'.");
        }

        Estado = nuevoEstado;
        ActualizadaPorUserId = actorUserId;
        ActualizadaEn = ahora;

        if (nuevoEstado == EstadoIncidenciaMaterial.Resuelta)
        {
            ResueltaEn = ahora;
        }
        else if (nuevoEstado == EstadoIncidenciaMaterial.Rechazada)
        {
            ResueltaEn = null;
        }
    }
}

public enum TipoIncidenciaMaterial
{
    Rotura,
    Desperfecto,
    Perdida,
    TallaIncorrecta,
    Otro
}

public enum PrioridadIncidencia
{
    Normal,
    Urgente
}

public enum EstadoIncidenciaMaterial
{
    Abierta,
    EnRevision,
    Resuelta,
    Rechazada
}

public static class IncidenciaCatalogo
{
    public static bool TryParseTipo(string? valor, out TipoIncidenciaMaterial resultado)
    {
        switch (valor?.Trim().ToLowerInvariant())
        {
            case "rotura":
                resultado = TipoIncidenciaMaterial.Rotura;
                return true;
            case "desperfecto":
                resultado = TipoIncidenciaMaterial.Desperfecto;
                return true;
            case "perdida":
                resultado = TipoIncidenciaMaterial.Perdida;
                return true;
            case "talla_incorrecta":
                resultado = TipoIncidenciaMaterial.TallaIncorrecta;
                return true;
            case "otro":
                resultado = TipoIncidenciaMaterial.Otro;
                return true;
            default:
                resultado = default;
                return false;
        }
    }

    public static bool TryParsePrioridad(string? valor, out PrioridadIncidencia resultado)
    {
        switch (valor?.Trim().ToLowerInvariant())
        {
            case "normal":
                resultado = PrioridadIncidencia.Normal;
                return true;
            case "urgente":
                resultado = PrioridadIncidencia.Urgente;
                return true;
            default:
                resultado = default;
                return false;
        }
    }

    public static bool TryParseEstado(string? valor, out EstadoIncidenciaMaterial resultado)
    {
        switch (valor?.Trim().ToLowerInvariant())
        {
            case "abierta":
                resultado = EstadoIncidenciaMaterial.Abierta;
                return true;
            case "en_revision":
                resultado = EstadoIncidenciaMaterial.EnRevision;
                return true;
            case "resuelta":
                resultado = EstadoIncidenciaMaterial.Resuelta;
                return true;
            case "rechazada":
                resultado = EstadoIncidenciaMaterial.Rechazada;
                return true;
            default:
                resultado = default;
                return false;
        }
    }

    public static string ToApiString(this TipoIncidenciaMaterial tipo) => tipo switch
    {
        TipoIncidenciaMaterial.Rotura => "rotura",
        TipoIncidenciaMaterial.Desperfecto => "desperfecto",
        TipoIncidenciaMaterial.Perdida => "perdida",
        TipoIncidenciaMaterial.TallaIncorrecta => "talla_incorrecta",
        TipoIncidenciaMaterial.Otro => "otro",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo))
    };

    public static string ToApiString(this PrioridadIncidencia prioridad) => prioridad switch
    {
        PrioridadIncidencia.Normal => "normal",
        PrioridadIncidencia.Urgente => "urgente",
        _ => throw new ArgumentOutOfRangeException(nameof(prioridad))
    };

    public static string ToApiString(this EstadoIncidenciaMaterial estado) => estado switch
    {
        EstadoIncidenciaMaterial.Abierta => "abierta",
        EstadoIncidenciaMaterial.EnRevision => "en_revision",
        EstadoIncidenciaMaterial.Resuelta => "resuelta",
        EstadoIncidenciaMaterial.Rechazada => "rechazada",
        _ => throw new ArgumentOutOfRangeException(nameof(estado))
    };
}