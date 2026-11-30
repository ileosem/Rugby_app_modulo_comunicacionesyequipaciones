namespace ValenciaRugby.G4.Contracts;

/// <summary>Evento emitido por G3 cuando vence una cuota (userId del tutor si es menor).</summary>
public sealed record CuotaVenceV1(
    string EventId,
    string UserId,
    DateTimeOffset Fecha);
