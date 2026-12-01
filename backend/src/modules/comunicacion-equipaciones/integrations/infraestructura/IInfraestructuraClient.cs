using ComunicacionEquipaciones.Api.Api.Avisos;

namespace ComunicacionEquipaciones.Api.Integrations.Infraestructura;

/// <summary>
/// Frontera REST con G1 (identidad, roles y permisos) y G2 (ámbitos deportivos) (T012).
/// </summary>
public interface IInfraestructuraClient
{
    Task<CallerResolutionResult> ValidateContextAsync(HttpContext httpContext, CancellationToken cancellationToken = default);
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
