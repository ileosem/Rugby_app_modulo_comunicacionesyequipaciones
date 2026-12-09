using System.Text.Json.Serialization;
using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Integrations.Infraestructura;
using ComunicacionEquipaciones.Api.Persistence;
using ComunicacionEquipaciones.Api.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ComunicacionEquipaciones.Api.Api.V1.Equipaciones;

/// <summary>
/// Proyección REST de una Equipacion de G4.
/// Expone únicamente campos propios de G4 y el userId opaco de G1 (nunca datos personales de G1 ni nombres/IDs de G2).
/// </summary>
public sealed record EquipacionResponse(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("userId")] string? UserId,
    [property: JsonPropertyName("prenda")] string Prenda,
    [property: JsonPropertyName("talla")] string Talla,
    [property: JsonPropertyName("numero")] string? Numero,
    [property: JsonPropertyName("reutilizable")] bool Reutilizable,
    [property: JsonPropertyName("estado")] string Estado,
    [property: JsonPropertyName("asignadaEn")] DateTimeOffset? AsignadaEn,
    [property: JsonPropertyName("devueltaEn")] DateTimeOffset? DevueltaEn,
    [property: JsonPropertyName("limpiezaEn")] DateTimeOffset? LimpiezaEn,
    [property: JsonPropertyName("actualizadaPorUserId")] string? ActualizadaPorUserId,
    [property: JsonPropertyName("actualizadaEn")] DateTimeOffset ActualizadaEn)
{
    public static EquipacionResponse FromDomain(Equipacion equipacion) => new(
        Id: equipacion.Id,
        UserId: equipacion.UserId,
        Prenda: equipacion.Prenda.ToApiString(),
        Talla: equipacion.Talla,
        Numero: equipacion.Numero,
        Reutilizable: equipacion.Reutilizable,
        Estado: equipacion.Estado.ToApiString(),
        AsignadaEn: equipacion.AsignadaEn,
        DevueltaEn: equipacion.DevueltaEn,
        LimpiezaEn: equipacion.LimpiezaEn,
        ActualizadaPorUserId: equipacion.ActualizadaPorUserId,
        ActualizadaEn: equipacion.ActualizadaEn);
}

public sealed record EquipacionesListResponse(
    [property: JsonPropertyName("items")] IReadOnlyList<EquipacionResponse> Items);

/// <summary>
/// Endpoint REST GET /api/v1/equipaciones/{userId} (T045) y registro del grupo de equipaciones (T045, T046).
/// Valida acceso propio, vínculo familiar confirmado por G1 o rol con ámbito autorizado (kit_staff, club_admin, coach).
/// </summary>
public static class EquipacionesReadEndpoint
{
    public const string BaseRoute = "/api/v1/equipaciones";
    internal const string ProblemMediaType = "application/problem+json";

    public static IEndpointRouteBuilder MapEquipacionesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(BaseRoute).WithTags("Equipaciones");

        group.MapGet("/{userId}", ObtenerEquipacionesPorUsuarioAsync)
            .WithName("obtenerEquipacionesPorUsuario")
            .WithSummary("Consulta las equipaciones asignadas a un userId de G1 según relación o ámbito autorizado");

        group.MapPatch("/{id}/estado", EquipacionesStateEndpoint.ActualizarEstadoEquipacionAsync)
            .WithName("actualizarEstadoEquipacion")
            .WithSummary("Actualiza el estado de una unidad de equipación y registra historial atómico (solo kit_staff)");

        group.MapPost("", EquipacionesInventoryEndpoints.CrearEquipacionAsync)
            .WithName("crearEquipacion")
            .WithSummary("Añade una nueva unidad de equipación al inventario (solo kit_staff)");

        group.MapDelete("/{id}", EquipacionesInventoryEndpoints.EliminarEquipacionAsync)
            .WithName("eliminarEquipacion")
            .WithSummary("Elimina una unidad de equipación del inventario (solo kit_staff)");

        group.MapPost("/solicitudes", EquipacionesInventoryEndpoints.SolicitarEquipacionAsync)
            .WithName("solicitarEquipacion")
            .WithSummary("Permite al jugador o tutor autenticado solicitar una nueva equipación");

        return endpoints;
    }

    public static async Task<IResult> ObtenerEquipacionesPorUsuarioAsync(
        HttpContext httpContext,
        string userId,
        IInfraestructuraClient infraestructuraClient,
        IEquipacionRepository repository,
        CancellationToken cancellationToken = default)
    {
        PropagateCorrelationId(httpContext);

        var caller = await infraestructuraClient.ValidateContextAsync(httpContext, cancellationToken);
        if (caller.Status == CallerResolutionStatus.DependencyUnavailable)
        {
            return Problem(
                httpContext,
                StatusCodes.Status503ServiceUnavailable,
                "g4.dependency.unavailable",
                "Dependencia no disponible",
                caller.ErrorDetail ?? "No se pudo validar la sesión con G1 en este momento.");
        }

        if (caller.Status == CallerResolutionStatus.Unauthenticated || caller.Context is null)
        {
            return Problem(
                httpContext,
                StatusCodes.Status401Unauthorized,
                "g4.auth.required",
                "Autenticación requerida",
                caller.ErrorDetail ?? "Es necesario iniciar sesión con un token válido de G1.");
        }

        if (!AuthorizationPolicies.CanReadOwnEquipment(caller.Context))
        {
            return Problem(
                httpContext,
                StatusCodes.Status403Forbidden,
                "g4.permission.denied",
                "Permiso insuficiente",
                "No tienes permiso para consultar equipaciones.");
        }

        var targetUserId = userId?.Trim() ?? string.Empty;
        if (!EquipacionCatalogo.IsValidG1UserId(targetUserId))
        {
            return Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "El identificador userId debe ser un identificador opaco válido de G1.",
                ["userId"]);
        }

        var autorizado = false;

        // 1. Consulta propia (sub == userId)
        if (string.Equals(caller.Context.UserId, targetUserId, StringComparison.Ordinal))
        {
            autorizado = true;
        }
        // 2. Rol con ámbito global sobre inventario/gestión (kit_staff / club_admin)
        else if (AuthorizationPolicies.CanReadAllEquipment(caller.Context))
        {
            autorizado = true;
        }
        else
        {
            // 3. Relación familiar validada contra el cliente REST de G1 (tutor)
            if (AuthorizationPolicies.IsTutor(caller.Context))
            {
                var linkResult = await infraestructuraClient.ValidateFamilyLinkAsync(
                    caller.Context.UserId,
                    targetUserId,
                    cancellationToken);

                if (linkResult.Status == FamilyLinkValidationStatus.DependencyUnavailable)
                {
                    return Problem(
                        httpContext,
                        StatusCodes.Status503ServiceUnavailable,
                        "g4.dependency.unavailable",
                        "Dependencia no disponible",
                        linkResult.ErrorDetail ?? "No se pudo validar el vínculo familiar con G1 en este momento.");
                }

                if (linkResult.Status == FamilyLinkValidationStatus.Linked)
                {
                    autorizado = true;
                }
            }

            // 4. Entrenador con ámbito deportivo validado contra G2 (coach)
            if (!autorizado && AuthorizationPolicies.IsCoach(caller.Context))
            {
                var scopeResult = await infraestructuraClient.ValidateCoachScopeAsync(
                    caller.Context,
                    targetUserId,
                    cancellationToken);

                if (scopeResult.Status == ScopeValidationStatus.DependencyUnavailable)
                {
                    return Problem(
                        httpContext,
                        StatusCodes.Status503ServiceUnavailable,
                        "g4.dependency.unavailable",
                        "Dependencia no disponible",
                        scopeResult.ErrorDetail ?? "No se pudo validar el ámbito deportivo con G2 en este momento.");
                }

                if (scopeResult.Status == ScopeValidationStatus.Authorized)
                {
                    autorizado = true;
                }
            }
        }

        // Política de ocultación de recursos ajenos no autorizados (spec.md US3 / rest-api.md):
        // responde 404 g4.resource.not_found sin revelar si el usuario o sus equipaciones existen.
        if (!autorizado)
        {
            return Problem(
                httpContext,
                StatusCodes.Status404NotFound,
                "g4.resource.not_found",
                "Recurso no encontrado",
                "No se encontró el recurso de equipaciones solicitado.");
        }

        var equipaciones = await repository.GetByUserIdAsync(targetUserId, cancellationToken);
        var items = equipaciones.Select(EquipacionResponse.FromDomain).ToArray();

        return Results.Ok(new EquipacionesListResponse(items));
    }

    internal static void PropagateCorrelationId(HttpContext httpContext)
    {
        var traceId = ApiErrorMiddleware.ResolveTraceId(httpContext);
        httpContext.Response.Headers[ApiErrorMiddleware.CorrelationHeader] = traceId;
    }

    internal static IResult Problem(
        HttpContext httpContext,
        int status,
        string code,
        string title,
        string detail,
        IReadOnlyList<string>? campos = null)
    {
        var traceId = ApiErrorMiddleware.ResolveTraceId(httpContext);
        var body = ApiError.Create(
            status: status,
            code: code,
            title: title,
            detail: detail,
            instance: httpContext.Request.Path.Value ?? BaseRoute,
            traceId: traceId,
            campos: campos);

        return Results.Json(body, contentType: ProblemMediaType, statusCode: status);
    }
}
