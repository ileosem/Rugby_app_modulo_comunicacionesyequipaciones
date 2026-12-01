namespace ComunicacionEquipaciones.Api.Domain;

/// <summary>
/// Registro append-only de cada cambio relevante de una unidad de equipación.
/// Cumple specs/001-comunicacion-equipaciones/data-model.md (T042).
/// </summary>
public sealed class HistorialEquipacion
{
    public string Id { get; init; } = string.Empty;

    public string EquipacionId { get; init; } = string.Empty;

    public AccionHistorialEquipacion Accion { get; init; }

    /// <summary>
    /// Usuario asignado o afectado (userId opaco de G1); nulo si no aplica.
    /// </summary>
    public string? UserId { get; init; }

    /// <summary>
    /// Usuario autenticado de kit_staff que realizó el cambio.
    /// </summary>
    public string ActorUserId { get; init; } = string.Empty;

    public EstadoEquipacion? EstadoAnterior { get; init; }

    public EstadoEquipacion EstadoNuevo { get; init; }

    public DateTimeOffset CreadaEn { get; init; }
}

public enum AccionHistorialEquipacion
{
    Creada,
    Asignada,
    DevolucionPendiente,
    Devuelta,
    LavadoPendiente,
    LavadoIniciado,
    LimpiaLista,
    Incidencia,
    Baja
}