using System.Text.Json.Serialization;
using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Integrations.Infraestructura;
using ComunicacionEquipaciones.Api.Persistence;
using ComunicacionEquipaciones.Api.Validation;
using Microsoft.AspNetCore.Http;

namespace ComunicacionEquipaciones.Api.Api.V1.Equipaciones;

public sealed record ActualizarEstadoEquipacionRequest(
    [property: JsonPropertyName("estado")] string? Estado,
    [property: JsonPropertyName("userId")] string? UserId = null);

/// <summary>
/// Endpoint REST PATCH /api/v1/equipaciones/{id}/estado (T046).
/// Restringido exclusivamente a kit_staff; valida transiciones y reglas de reutilización,
/// deriva el actor desde el JWT validado y persiste el estado + HistorialEquipacion de forma atómica.
/// </summary>
public static class EquipacionesStateEndpoint
{
    public static async Task<IResult> ActualizarEstadoEquipacionAsync(
        HttpContext httpContext,
        string id,
        ActualizarEstadoEquipacionRequest? request,
        IInfraestructuraClient infraestructuraClient,
        IEquipacionRepository repository,
        TimeProvider? timeProvider = null,
        CancellationToken cancellationToken = default)
    {
        EquipacionesReadEndpoint.PropagateCorrelationId(httpContext);

        var caller = await infraestructuraClient.ValidateContextAsync(httpContext, cancellationToken);
        if (caller.Status == CallerResolutionStatus.DependencyUnavailable)
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status503ServiceUnavailable,
                "g4.dependency.unavailable",
                "Dependencia no disponible",
                caller.ErrorDetail ?? "No se pudo validar la sesión con G1 en este momento.");
        }

        if (caller.Status == CallerResolutionStatus.Unauthenticated || caller.Context is null)
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status401Unauthorized,
                "g4.auth.required",
                "Autenticación requerida",
                caller.ErrorDetail ?? "Es necesario iniciar sesión con un token válido de G1.");
        }

        if (!AuthorizationPolicies.CanManageEquipmentOrIncidents(caller.Context))
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status403Forbidden,
                "g4.permission.denied",
                "Permiso insuficiente",
                "Solo el personal de material (kit_staff) puede actualizar el estado de una equipación.");
        }

        if (request is null)
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "El cuerpo de la petición es obligatorio.");
        }

        var camposInvalidos = new List<string>();
        var estadoValido = EquipacionCatalogo.TryParseEstado(request.Estado, out var nuevoEstado);
        if (!estadoValido)
        {
            camposInvalidos.Add("estado");
        }

        string? userIdNormalizado = null;
        if (estadoValido && nuevoEstado == EstadoEquipacion.Asignada)
        {
            if (!EquipacionCatalogo.IsValidG1UserId(request.UserId))
            {
                camposInvalidos.Add("userId");
            }
            else
            {
                userIdNormalizado = request.UserId!.Trim();
            }
        }
        else if (!string.IsNullOrWhiteSpace(request.UserId))
        {
            if (!EquipacionCatalogo.IsValidG1UserId(request.UserId))
            {
                camposInvalidos.Add("userId");
            }
            else
            {
                userIdNormalizado = request.UserId.Trim();
            }
        }

        if (camposInvalidos.Count > 0)
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "Revisa el estado de equipación del catálogo oficial y el userId opaco de G1 cuando aplique.",
                camposInvalidos);
        }

        if (string.IsNullOrWhiteSpace(id))
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status404NotFound,
                "g4.resource.not_found",
                "Recurso no encontrado",
                "No existe la unidad de equipación indicada.");
        }

        var equipacion = await repository.GetByIdAsync(id.Trim(), cancellationToken);
        if (equipacion is null)
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status404NotFound,
                "g4.resource.not_found",
                "Recurso no encontrado",
                "No existe la unidad de equipación indicada.");
        }

        var ahora = (timeProvider ?? TimeProvider.System).GetUtcNow();
        HistorialEquipacion movimientoHistorial;

        try
        {
            movimientoHistorial = equipacion.CambiarEstado(
                nuevoEstado: nuevoEstado,
                actorUserId: caller.Context.UserId,
                ahora: ahora,
                userIdAsignado: userIdNormalizado);
        }
        catch (InvalidOperationException ex)
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status409Conflict,
                "g4.state.conflict",
                "Conflicto de estado",
                ex.Message,
                ["estado"]);
        }
        catch (ArgumentException ex)
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                ex.Message,
                ["userId"]);
        }

        await repository.SaveStateTransitionAsync(equipacion, movimientoHistorial, cancellationToken);

        return Results.Ok(EquipacionResponse.FromDomain(equipacion));
    }
}
