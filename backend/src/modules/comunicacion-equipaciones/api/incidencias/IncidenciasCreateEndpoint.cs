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

namespace ComunicacionEquipaciones.Api.Api.Incidencias;

public sealed record CrearIncidenciaRequest(
    [property: JsonPropertyName("equipacionId")] string? EquipacionId,
    [property: JsonPropertyName("userIdDeportista")] string? UserIdDeportista,
    [property: JsonPropertyName("tipo")] string? Tipo,
    [property: JsonPropertyName("descripcion")] string? Descripcion,
    [property: JsonPropertyName("prioridad")] string? Prioridad);

public sealed record IncidenciaMaterialResponse(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("equipacionId")] string EquipacionId,
    [property: JsonPropertyName("userIdReportante")] string UserIdReportante,
    [property: JsonPropertyName("userIdDeportista")] string UserIdDeportista,
    [property: JsonPropertyName("tipo")] string Tipo,
    [property: JsonPropertyName("descripcion")] string Descripcion,
    [property: JsonPropertyName("prioridad")] string Prioridad,
    [property: JsonPropertyName("estado")] string Estado,
    [property: JsonPropertyName("creadaEn")] DateTimeOffset CreadaEn,
    [property: JsonPropertyName("resueltaEn")] DateTimeOffset? ResueltaEn,
    [property: JsonPropertyName("actualizadaPorUserId")] string? ActualizadaPorUserId = null,
    [property: JsonPropertyName("actualizadaEn")] DateTimeOffset? ActualizadaEn = null)
{
    public static IncidenciaMaterialResponse FromDomain(IncidenciaMaterial incidencia) => new(
        Id: incidencia.Id,
        EquipacionId: incidencia.EquipacionId,
        UserIdReportante: incidencia.UserIdReportante,
        UserIdDeportista: incidencia.UserIdDeportista,
        Tipo: incidencia.Tipo.ToApiString(),
        Descripcion: incidencia.Descripcion,
        Prioridad: incidencia.Prioridad.ToApiString(),
        Estado: incidencia.Estado.ToApiString(),
        CreadaEn: incidencia.CreadaEn,
        ResueltaEn: incidencia.ResueltaEn,
        ActualizadaPorUserId: incidencia.ActualizadaPorUserId,
        ActualizadaEn: incidencia.ActualizadaEn);
}

/// <summary>
/// Endpoint REST POST /api/v1/equipaciones/incidencia (T052) y registro del grupo de incidencias (T052, T053).
/// Deriva userIdReportante exclusivamente desde el JWT validado, verifica ámbito/vínculo familiar
/// y mantiene intacto Equipacion.Estado (invariante crítica FR-013).
/// </summary>
public static class IncidenciasCreateEndpoint
{
    public const string BaseRoute = "/api/v1/equipaciones/incidencia";
    internal const string ProblemMediaType = "application/problem+json";
    private const int MaxDescripcionLength = 1000;

    public static IEndpointRouteBuilder MapIncidenciasEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(BaseRoute).WithTags("Equipaciones - Incidencias");

        group.MapPost(string.Empty, CrearIncidenciaAsync)
            .WithName("crearIncidenciaMaterial")
            .WithSummary("Registra una incidencia de material en estado abierta sin alterar Equipacion.estado (player, tutor, coach)");

        group.MapPatch("/{id}/estado", IncidenciasStateEndpoint.ActualizarEstadoIncidenciaAsync)
            .WithName("actualizarEstadoIncidenciaMaterial")
            .WithSummary("Actualiza el estado de una incidencia de material (solo kit_staff)");

        return endpoints;
    }

    public static async Task<IResult> CrearIncidenciaAsync(
        HttpContext httpContext,
        CrearIncidenciaRequest? request,
        IInfraestructuraClient infraestructuraClient,
        IEquipacionRepository repository,
        TimeProvider? timeProvider = null,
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

        if (!AuthorizationPolicies.CanReportIncident(caller.Context))
        {
            return Problem(
                httpContext,
                StatusCodes.Status403Forbidden,
                "g4.permission.denied",
                "Permiso insuficiente",
                "Solo los perfiles player, tutor o coach pueden registrar incidencias de material.");
        }

        if (request is null)
        {
            return Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "El cuerpo de la petición es obligatorio.");
        }

        var camposInvalidos = new List<string>();

        if (string.IsNullOrWhiteSpace(request.EquipacionId))
        {
            camposInvalidos.Add("equipacionId");
        }

        if (!EquipacionCatalogo.IsValidG1UserId(request.UserIdDeportista))
        {
            camposInvalidos.Add("userIdDeportista");
        }

        var tipoValido = IncidenciaCatalogo.TryParseTipo(request.Tipo, out var tipo);
        if (!tipoValido)
        {
            camposInvalidos.Add("tipo");
        }

        var prioridadValida = IncidenciaCatalogo.TryParsePrioridad(request.Prioridad, out var prioridad);
        if (!prioridadValida)
        {
            camposInvalidos.Add("prioridad");
        }

        if (string.IsNullOrWhiteSpace(request.Descripcion) || request.Descripcion.Trim().Length > MaxDescripcionLength)
        {
            camposInvalidos.Add("descripcion");
        }

        if (camposInvalidos.Count > 0)
        {
            return Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "Revisa la equipación, el userIdDeportista de G1, el tipo, la prioridad y la descripción de la incidencia.",
                camposInvalidos);
        }

        var equipacionId = request.EquipacionId!.Trim();
        var targetAthleteUserId = request.UserIdDeportista!.Trim();

        // Validar ámbito del reportante sobre el deportista afectado (sin confiar en datos del cliente)
        var autorizadoEnAmbito = false;
        if (string.Equals(caller.Context.UserId, targetAthleteUserId, StringComparison.Ordinal))
        {
            autorizadoEnAmbito = true;
        }
        else
        {
            if (AuthorizationPolicies.IsTutor(caller.Context))
            {
                var linkResult = await infraestructuraClient.ValidateFamilyLinkAsync(
                    caller.Context.UserId,
                    targetAthleteUserId,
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
                    autorizadoEnAmbito = true;
                }
            }

            if (!autorizadoEnAmbito && AuthorizationPolicies.IsCoach(caller.Context))
            {
                var scopeResult = await infraestructuraClient.ValidateCoachScopeAsync(
                    caller.Context,
                    targetAthleteUserId,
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
                    autorizadoEnAmbito = true;
                }
            }
        }

        if (!autorizadoEnAmbito)
        {
            return Problem(
                httpContext,
                StatusCodes.Status404NotFound,
                "g4.resource.not_found",
                "Recurso no encontrado",
                "La equipación indicada no existe o no pertenece al ámbito permitido.");
        }

        var equipacion = await repository.GetByIdAsync(equipacionId, cancellationToken);
        if (equipacion is null || !string.Equals(equipacion.UserId, targetAthleteUserId, StringComparison.Ordinal))
        {
            return Problem(
                httpContext,
                StatusCodes.Status404NotFound,
                "g4.resource.not_found",
                "Recurso no encontrado",
                "La equipación indicada no existe o no pertenece al ámbito permitido.");
        }

        // Evitar incidencias incompatibles activas (p. ej. duplicar una pérdida ya abierta)
        if (tipo == TipoIncidenciaMaterial.Perdida)
        {
            var existentes = await repository.GetIncidenciasByEquipacionIdAsync(equipacion.Id, cancellationToken);
            var perdidaActiva = existentes.Any(i =>
                i.Tipo == TipoIncidenciaMaterial.Perdida &&
                i.Estado is EstadoIncidenciaMaterial.Abierta or EstadoIncidenciaMaterial.EnRevision);

            if (perdidaActiva)
            {
                return Problem(
                    httpContext,
                    StatusCodes.Status409Conflict,
                    "g4.state.conflict",
                    "Conflicto de estado",
                    "Ya existe una incidencia de pérdida activa para esta equipación.",
                    ["tipo"]);
            }
        }

        var ahora = (timeProvider ?? TimeProvider.System).GetUtcNow();

        // El userIdReportante se deriva SIEMPRE de la sesión JWT validada, nunca del body.
        // Invariante crítica (FR-013): NO se modifica Equipacion.Estado.
        var incidencia = new IncidenciaMaterial(
            id: $"inc-{Guid.NewGuid():N}",
            equipacionId: equipacion.Id,
            userIdReportante: caller.Context.UserId,
            userIdDeportista: targetAthleteUserId,
            tipo: tipo,
            descripcion: request.Descripcion!,
            prioridad: prioridad,
            creadaEn: ahora);

        await repository.AddIncidenciaAsync(incidencia, cancellationToken);

        var response = IncidenciaMaterialResponse.FromDomain(incidencia);
        return Results.Created($"{BaseRoute}/{response.Id}", response);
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
