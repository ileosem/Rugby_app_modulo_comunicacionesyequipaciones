using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Persistence;
using ComunicacionEquipaciones.Api.Validation;
using Microsoft.AspNetCore.Http;

namespace ComunicacionEquipaciones.Api.Api.SolicitudesContacto;

/// <summary>
/// Endpoint administrativo GET /api/v1/comunicacion/solicitudes-contacto (T059).
/// Solo club_admin / communications_staff puede consultar solicitudes y ver datos personales de contacto (FR-025).
/// </summary>
public static class SolicitudContactoReadEndpoint
{
    public static async Task<IResult> ListarSolicitudesContactoAsync(
        HttpContext httpContext,
        IAvisoIdentityContextResolver identityResolver,
        ISolicitudContactoRepository repository,
        string? estado = null,
        int page = 1,
        int limit = 20,
        CancellationToken cancellationToken = default)
    {
        SolicitudContactoEndpoints.PropagateCorrelationId(httpContext);

        var caller = await identityResolver.ResolveAsync(httpContext, cancellationToken);
        if (caller.Status == CallerResolutionStatus.DependencyUnavailable)
        {
            return SolicitudContactoEndpoints.Problem(
                httpContext,
                StatusCodes.Status503ServiceUnavailable,
                "g4.dependency.unavailable",
                "Dependencia no disponible",
                caller.ErrorDetail ?? "No se pudo validar la sesión con G1 en este momento.");
        }

        if (caller.Status == CallerResolutionStatus.Unauthenticated || caller.Context is null)
        {
            return SolicitudContactoEndpoints.Problem(
                httpContext,
                StatusCodes.Status401Unauthorized,
                "g4.auth.required",
                "Autenticación requerida",
                caller.ErrorDetail ?? "Es necesario iniciar sesión con un token válido de G1.");
        }

        if (!AuthorizationPolicies.CanManageNewsOrContacts(caller.Context))
        {
            return SolicitudContactoEndpoints.Problem(
                httpContext,
                StatusCodes.Status403Forbidden,
                "g4.permission.denied",
                "Permiso insuficiente",
                "Solo la administración del club puede consultar las solicitudes de contacto.");
        }

        var camposInvalidos = new List<string>();
        SolicitudContactoEstado? estadoFiltro = null;

        if (!string.IsNullOrWhiteSpace(estado))
        {
            if (SolicitudContactoCatalogo.TryParseEstado(estado, out var parsedEstado))
            {
                estadoFiltro = parsedEstado;
            }
            else
            {
                camposInvalidos.Add("estado");
            }
        }

        if (page < 1)
        {
            camposInvalidos.Add("page");
        }

        if (limit < 1 || limit > 100)
        {
            camposInvalidos.Add("limit");
        }

        if (camposInvalidos.Count > 0)
        {
            return SolicitudContactoEndpoints.Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "Revisa el estado solicitado y los parámetros de paginación (page >= 1, 1 <= limit <= 100).",
                camposInvalidos);
        }

        var todas = await repository.GetAllAsync(cancellationToken);

        var filtradas = todas
            .Where(s => !estadoFiltro.HasValue || s.Estado == estadoFiltro.Value)
            .OrderByDescending(s => s.CreadaEn)
            .ThenBy(s => s.Id, StringComparer.Ordinal)
            .ToArray();

        var pagina = filtradas
            .Skip((page - 1) * limit)
            .Take(limit)
            .Select(SolicitudContactoResponse.FromDomain)
            .ToArray();

        return Results.Ok(new PaginatedSolicitudesResponse(
            Items: pagina,
            Page: page,
            Limit: limit,
            Total: filtradas.Length));
    }
}
