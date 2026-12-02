using System.Text.Json.Serialization;

namespace ValenciaRugby.G3.Contracts;

/// <summary>
/// Payload emitido por G3 y compatible con CuotaVenceV1 de G4.
/// El destinatario debe resolverse mediante un vínculo autorizado; tutores/menores,
/// significado temporal y transporte definitivo siguen pendientes de acuerdo.
/// </summary>
public sealed record CuotaVenceV1(
    [property: JsonPropertyName("eventId")] string EventId,
    [property: JsonPropertyName("userId")] string UserId,
    [property: JsonPropertyName("fecha")] DateTimeOffset Fecha);
