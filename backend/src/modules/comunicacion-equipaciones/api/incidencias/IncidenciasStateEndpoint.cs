using System.Text.Json.Serialization;
using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Integrations.Infraestructura;
using ComunicacionEquipaciones.Api.Persistence;
using ComunicacionEquipaciones.Api.Validation;
using Microsoft.AspNetCore.Http;

namespace ComunicacionEquipaciones.Api.Api.Incidencias;

public sealed record ActualizarEstadoIncidenciaRequest(
    [property: JsonPropertyName("estado")] string? Estado);

/// <summary>
/// Endpoint REST PATCH /api/v1/equipaciones/incidencia/{id}/estado (T053).
/// Restringido exclusivamente a kit_staff; registra actor, fecha y resueltaEn cuando corresponda,
/// devolviendo 409 g4.state.conflict ante transiciones inválidas según contracts/rest-api.md.
/// </summary>
public static class IncidenciasStateEndpoint
{
    public static async Task<IResult> ActualizarEstadoIncidenciaAsync(
        HttpContext httpContext,
        string id,
        ActualizarEstadoIncidenciaRequest? request,
        IInfraestructuraClient infraestructuraClient,
        IEquipacionRepository repository,
        TimeProvider? timeProvider = null,
        CancellationToken cancellationToken = default)
    {
        IncidenciasCreateEndpoint.PropagateCorrelationId(httpContext);

        var caller = await infraestructuraClient.ValidateContextAsync(httpContext, cancellationToken);
        if (caller.Status == CallerResolutionStatus.DependencyUnavailable)
        {
            return IncidenciasCreateEndpoint.Problem(
                httpContext,
                StatusCodes.Status503ServiceUnavailable,
                "g4.dependency.unavailable",
                "Dependencia no disponible",
                caller.ErrorDetail ?? "No se pudo validar la sesión con G1 en este momento.");
        }

        if (caller.Status == CallerResolutionStatus.Unauthenticated || caller.Context is null)
        {
            return IncidenciasCreateEndpoint.Problem(
                httpContext,
                StatusCodes.Status401Unauthorized,
                "g4.auth.required",
                "Autenticación requerida",
                caller.ErrorDetail ?? "Es necesario iniciar sesión con un token válido de G1.");
        }

        if (!AuthorizationPolicies.CanManageEquipmentOrIncidents(caller.Context))
        {
            return IncidenciasCreateEndpoint.Problem(
                httpContext,
                StatusCodes.Status403Forbidden,
                "g4.permission.denied",
                "Permiso insuficiente",
                "Solo el personal de material (kit_staff) puede actualizar el estado de una incidencia.");
        }

        if (request is null || !IncidenciaCatalogo.TryParseEstado(request.Estado, out var nuevoEstado))
        {
            return IncidenciasCreateEndpoint.Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "Indica un estado de incidencia válido del catálogo (abierta, en_revision, resuelta o rechazada).",
                ["estado"]);
        }

        if (string.IsNullOrWhiteSpace(id))
        {
            return IncidenciasCreateEndpoint.Problem(
                httpContext,
                StatusCodes.Status404NotFound,
                "g4.resource.not_found",
                "Recurso no encontrado",
                "No existe la incidencia de material indicada.");
        }

        var incidencia = await repository.GetIncidenciaByIdAsync(id.Trim(), cancellationToken);
        if (incidencia is null)
        {
            return IncidenciasCreateEndpoint.Problem(
                httpContext,
                StatusCodes.Status404NotFound,
                "g4.resource.not_found",
                "Recurso no encontrado",
                "No existe la incidencia de material indicada.");
        }

        var ahora = (timeProvider ?? TimeProvider.System).GetUtcNow();

        try
        {
            incidencia.CambiarEstado(nuevoEstado, caller.Context.UserId, ahora);
        }
        catch (InvalidOperationException ex)
        {
            return IncidenciasCreateEndpoint.Problem(
                httpContext,
                StatusCodes.Status409Conflict,
                "g4.state.conflict",
                "Conflicto de estado",
                ex.Message,
                ["estado"]);
        }

        await repository.UpdateIncidenciaAsync(incidencia, cancellationToken);

        return Results.Ok(IncidenciaMaterialResponse.FromDomain(incidencia));
    }
}
