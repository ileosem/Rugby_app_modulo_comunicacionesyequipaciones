namespace ValenciaRugby.G4.Contracts;

/// <summary>Resumen de equipación de G4 para el bloque de inicio de G1.</summary>
public sealed record BloqueInicioEquipacionDto(
    string UserId,
    int TotalPrendasAsignadas,
    int IncidenciasAbiertas);
