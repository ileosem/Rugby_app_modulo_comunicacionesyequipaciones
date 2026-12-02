using System.Text.Json.Serialization;
using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Persistence;
using ComunicacionEquipaciones.Api.Validation;
using Microsoft.AspNetCore.Http;

namespace ComunicacionEquipaciones.Api.Api.SolicitudesContacto;

public sealed record ActualizarEstadoSolicitudRequest(
    [property: JsonPropertyName("estado")] string? Estado);

/// <summary>
/// Endpoint administrativo PATCH /api/v1/comunicacion/solicitudes-contacto/{id}/estado (T060).
/// Solo club_admin / communications_staff puede avanzar el seguimiento siguiendo exclusivamente
/// recibida → en_seguimiento → cerrada, auditando actor y fecha (FR-026).
/// </summary>
public static class SolicitudContactoStateEndpoint
{
    public static async Task<IResult> ActualizarEstadoSolicitudAsync(
        HttpContext httpContext,
        string id,
        ActualizarEstadoSolicitudRequest? request,
        IAvisoIdentityContextResolver identityResolver,
        ISolicitudContactoRepository repository,
        TimeProvider? timeProvider = null,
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
                "Solo la administración del club puede actualizar el seguimiento de solicitudes de contacto.");
        }

        if (request is null || !SolicitudContactoCatalogo.TryParseEstado(request.Estado, out var nuevoEstado))
        {
            return SolicitudContactoEndpoints.Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "Indica un estado de seguimiento válido (en_seguimiento o cerrada).",
                ["estado"]);
        }

        if (string.IsNullOrWhiteSpace(id))
        {
            return SolicitudContactoEndpoints.Problem(
                httpContext,
                StatusCodes.Status404NotFound,
                "g4.resource.not_found",
                "Recurso no encontrado",
                "No existe la solicitud de contacto indicada.");
        }

        var solicitud = await repository.GetByIdAsync(id.Trim(), cancellationToken);
        if (solicitud is null)
        {
            return SolicitudContactoEndpoints.Problem(
                httpContext,
                StatusCodes.Status404NotFound,
                "g4.resource.not_found",
                "Recurso no encontrado",
                "No existe la solicitud de contacto indicada.");
        }

        if (!solicitud.PuedeTransicionarA(nuevoEstado))
        {
            return SolicitudContactoEndpoints.Problem(
                httpContext,
                StatusCodes.Status409Conflict,
                "g4.state.conflict",
                "Conflicto de estado",
                $"No se puede pasar una solicitud desde '{solicitud.Estado.ToApiString()}' a '{nuevoEstado.ToApiString()}'. La secuencia permitida es recibida → en_seguimiento → cerrada.",
                ["estado"]);
        }

        var ahora = (timeProvider ?? TimeProvider.System).GetUtcNow();
        solicitud.Transicionar(nuevoEstado, caller.Context.UserId, ahora);
        await repository.UpdateAsync(solicitud, cancellationToken);

        return Results.Ok(SolicitudContactoResponse.FromDomain(solicitud));
    }
}
