using System.Text.Json.Serialization;

namespace ComunicacionEquipaciones.Api.Integrations.Events;

/// <summary>
/// Contratos de eventos de integración consumidos por G4 (borrador v1.0).
/// Alineados 1:1 con Documentacion/Contratos_G4/ValenciaRugby.G4.Contracts
/// y specs/001-comunicacion-equipaciones/contracts/integration-events.md (T033).
/// </summary>
public static class EventContractNames
{
    public const string SchemaVersion = "v1.0";
    public const string EventoCambiado = "evento.cambiado";
    public const string CuotaVence = "cuota.vence";
}

/// <summary>
/// Evento emitido por G2 (Gestión Deportiva) cuando cambia una actividad o convocatoria.
/// G2 calcula y envía la lista explícita de destinatarios (userId opaco de G1).
/// </summary>
public sealed record EventoCambiadoV1(
    [property: JsonPropertyName("eventId")] string EventId,
    [property: JsonPropertyName("destinatarios")] IReadOnlyList<string> Destinatarios,
    [property: JsonPropertyName("texto")] string Texto);

/// <summary>
/// Evento emitido por G3 (Socios y Cuotas) cuando vence una cuota.
/// Si el socio es menor, G3 resuelve y envía directamente el userId del tutor.
/// Nota: el campo eventId es requisito de idempotencia (FR-022) y puerta abierta con G3 (T007).
/// </summary>
public sealed record CuotaVenceV1(
    [property: JsonPropertyName("eventId")] string EventId,
    [property: JsonPropertyName("userId")] string UserId,
    [property: JsonPropertyName("fecha")] DateTimeOffset Fecha);

/// <summary>
/// Metadatos de transporte neutros para cualquier evento entrante (en memoria, HTTP o Service Bus).
/// </summary>
public sealed record EventEnvelope<TPayload>(
    string EventName,
    string SchemaVersion,
    TPayload Payload,
    string? CorrelationId = null);

/// <summary>
/// Configuración explícita y externa de título y prioridad para avisos derivados de eventos.
/// Siguiendo integration-events.md (T007/T035), G4 no inventa silenciosamente la prioridad ni el
/// título en código duro: se inyectan mediante configuración explícita del proyecto.
/// </summary>
public sealed record EventNoticeMappingOptions(
    string EventoCambiadoTitulo,
    Domain.AvisoPrioridad EventoCambiadoPrioridad,
    string CuotaVenceTitulo,
    Domain.AvisoPrioridad CuotaVencePrioridad)
{
    public static EventNoticeMappingOptions DefaultDevelopment { get; } = new(
        EventoCambiadoTitulo: "Cambio en actividad deportiva",
        EventoCambiadoPrioridad: Domain.AvisoPrioridad.Importante,
        CuotaVenceTitulo: "Recordatorio de vencimiento de cuota",
        CuotaVencePrioridad: Domain.AvisoPrioridad.Importante);
}
