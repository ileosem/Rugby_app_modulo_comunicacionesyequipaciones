using ComunicacionEquipaciones.Api.Api.Avisos;

namespace ComunicacionEquipaciones.Api.Integrations.Infraestructura;

public enum FamilyLinkValidationStatus
{
    Linked,
    NotLinked,
    DependencyUnavailable
}

public sealed record FamilyLinkValidationResult(
    FamilyLinkValidationStatus Status,
    string? ErrorDetail = null);

public enum ScopeValidationStatus
{
    Authorized,
    Denied,
    DependencyUnavailable
}

public sealed record ScopeValidationResult(
    ScopeValidationStatus Status,
    string? ErrorDetail = null);

/// <summary>
/// Frontera REST con G1 (identidad, roles, permisos y vínculos familiares) y G2 (ámbitos deportivos) (T012).
/// </summary>
public interface IInfraestructuraClient
{
    Task<CallerResolutionResult> ValidateContextAsync(HttpContext httpContext, CancellationToken cancellationToken = default);

    /// <summary>
    /// Valida contra el contrato REST de G1 si el tutor autenticado mantiene un vínculo legal vigente
    /// con el deportista identificado por su userId opaco de G1. G4 nunca almacena vínculos familiares.
    /// </summary>
    Task<FamilyLinkValidationResult> ValidateFamilyLinkAsync(
        string tutorUserId,
        string athleteUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Valida contra el contrato REST de ámbitos deportivos de G2 si un entrenador (coach)
    /// tiene ámbito autorizado sobre el deportista identificado por su userId opaco de G1.
    /// </summary>
    Task<ScopeValidationResult> ValidateCoachScopeAsync(
        AvisoCallerContext caller,
        string athleteUserId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Adaptador que conecta la interfaz IAvisoIdentityContextResolver de AvisosEndpoints
/// con IInfraestructuraClient.
/// </summary>
public sealed class AvisoIdentityContextResolver(IInfraestructuraClient client) : IAvisoIdentityContextResolver
{
    public Task<CallerResolutionResult> ResolveAsync(HttpContext httpContext, CancellationToken cancellationToken = default) =>
        client.ValidateContextAsync(httpContext, cancellationToken);
}
