namespace ValenciaRugby.G4.Contracts;

/// <summary>Esquema común de error application/problem+json de G4.</summary>
public sealed record ProblemDetailsG4(
    string Type,
    string Title,
    int Status,
    string Detail,
    string Code,
    string TraceId,
    IReadOnlyList<string>? Campos = null);
