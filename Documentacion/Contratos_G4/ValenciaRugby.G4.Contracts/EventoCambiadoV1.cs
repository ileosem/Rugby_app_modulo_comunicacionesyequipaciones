namespace ValenciaRugby.G4.Contracts;

/// <summary>Evento emitido por G2 cuando cambia una actividad o convocatoria.</summary>
public sealed record EventoCambiadoV1(
    string EventId,
    IReadOnlyList<string> Destinatarios,
    string Texto);
