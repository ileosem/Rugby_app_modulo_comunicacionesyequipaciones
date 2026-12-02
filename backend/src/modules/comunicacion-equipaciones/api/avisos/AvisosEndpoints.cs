using System.Diagnostics;
using System.Text.Json.Serialization;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Integrations.Events;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ComunicacionEquipaciones.Api.Api.Avisos;

/// <summary>
/// Contexto autenticado resuelto en servidor por G1 (y ámbitos de G2 cuando aplica).
/// Nunca se construye desde cabeceras o campos enviados libremente por el cliente (FR-008).
/// Se desacopla mediante interfaz para conectarse con IInfraestructuraClient de Irene (T012).
/// </summary>
public sealed record AvisoCallerContext(
    string UserId,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Ambitos);

public enum CallerResolutionStatus
{
    Authenticated,
    Unauthenticated,
    DependencyUnavailable
}

public sealed record CallerResolutionResult(
    CallerResolutionStatus Status,
    AvisoCallerContext? Context = null,
    string? ErrorDetail = null);

public interface IAvisoIdentityContextResolver
{
    Task<CallerResolutionResult> ResolveAsync(HttpContext httpContext, CancellationToken cancellationToken = default);
}

public sealed record AvisoResponse(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("titulo")] string Titulo,
    [property: JsonPropertyName("mensaje")] string Mensaje,
    [property: JsonPropertyName("prioridad")] string Prioridad,
    [property: JsonPropertyName("tipo")] string Tipo,
    [property: JsonPropertyName("origen")] string Origen,
    [property: JsonPropertyName("estado")] string Estado,
    [property: JsonPropertyName("creadoEn")] DateTimeOffset CreadoEn,
    [property: JsonPropertyName("expiraEn")] DateTimeOffset? ExpiraEn,
    [property: JsonPropertyName("urlFuenteOficial")] string? UrlFuenteOficial = null,
    [property: JsonPropertyName("comprobadoEn")] DateTimeOffset? ComprobadoEn = null)
{
    /// <summary>
    /// Proyecta un Aviso a su DTO público de lectura sin exponer nunca
    /// la lista completa de destinatarios (rest-api.md: Manual notice recipients).
    /// </summary>
    public static AvisoResponse FromDomain(Aviso aviso) => new(
        Id: aviso.Id,
        Titulo: aviso.Titulo,
        Mensaje: aviso.Mensaje,
        Prioridad: aviso.Prioridad.ToApiString(),
        Tipo: aviso.Tipo.ToApiString(),
        Origen: aviso.Origen.ToApiString(),
        Estado: aviso.Estado.ToApiString(),
        CreadoEn: aviso.CreadoEn,
        ExpiraEn: aviso.ExpiraEn,
        UrlFuenteOficial: aviso.UrlFuenteOficial,
        ComprobadoEn: aviso.ComprobadoEn);
}

public sealed record PaginatedAvisosResponse(
    [property: JsonPropertyName("items")] IReadOnlyList<AvisoResponse> Items,
    [property: JsonPropertyName("page")] int Page,
    [property: JsonPropertyName("limit")] int Limit,
    [property: JsonPropertyName("total")] int Total);

public sealed record CrearAvisoRequest(
    [property: JsonPropertyName("titulo")] string? Titulo,
    [property: JsonPropertyName("mensaje")] string? Mensaje,
    [property: JsonPropertyName("prioridad")] string? Prioridad,
    [property: JsonPropertyName("tipo")] string? Tipo,
    [property: JsonPropertyName("rolesDestino")] IReadOnlyList<string>? RolesDestino,
    [property: JsonPropertyName("userIdsDestino")] IReadOnlyList<string>? UserIdsDestino,
    [property: JsonPropertyName("ambitosDestino")] IReadOnlyList<string>? AmbitosDestino,
    [property: JsonPropertyName("expiraEn")] DateTimeOffset? ExpiraEn,
    [property: JsonPropertyName("esFuenteConselleria")] bool EsFuenteConselleria = false,
    [property: JsonPropertyName("urlFuenteOficial")] string? UrlFuenteOficial = null,
    [property: JsonPropertyName("comprobadoEn")] DateTimeOffset? ComprobadoEn = null);

public sealed record ProblemDetailsResponse(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("status")] int Status,
    [property: JsonPropertyName("detail")] string Detail,
    [property: JsonPropertyName("instance")] string Instance,
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("traceId")] string TraceId,
    [property: JsonPropertyName("campos")] IReadOnlyList<string> Campos);

/// <summary>
/// Endpoints REST de avisos de G4 (T036):
/// - GET  /api/v1/comunicacion/avisos
/// - POST /api/v1/comunicacion/avisos
/// Registrable desde Program.cs (Carlota) con app.MapAvisosEndpoints().
/// </summary>
public static class AvisosEndpoints
{
    public const string BaseRoute = "/api/v1/comunicacion/avisos";
    private const string CorrelationHeader = "X-Correlation-ID";
    private const string ProblemMediaType = "application/problem+json";

    public static IEndpointRouteBuilder MapAvisosEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(BaseRoute).WithTags("Comunicaciones - Avisos");

        group.MapGet(string.Empty, ListarAvisosAsync)
            .WithName("listarAvisosPropios")
            .WithSummary("Lista avisos visibles para la sesión autenticada");

        group.MapPost(string.Empty, CrearAvisoManualAsync)
            .WithName("crearAvisoManual")
            .WithSummary("Emite un aviso manual (club_admin o coach en su ámbito de G2)");

        return endpoints;
    }

    public static async Task<IResult> ListarAvisosAsync(
        HttpContext httpContext,
        IAvisoIdentityContextResolver identityResolver,
        IAvisoRepository repository,
        TimeProvider? timeProvider = null,
        bool soloActivos = true,
        int page = 1,
        int limit = 20,
        CancellationToken cancellationToken = default)
    {
        PropagateCorrelationId(httpContext);

        var caller = await identityResolver.ResolveAsync(httpContext, cancellationToken);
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

        var invalidParams = new List<string>();
        if (page < 1)
        {
            invalidParams.Add("page");
        }

        if (limit < 1 || limit > 100)
        {
            invalidParams.Add("limit");
        }

        if (invalidParams.Count > 0)
        {
            return Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "Los parámetros de paginación están fuera de rango (page >= 1, 1 <= limit <= 100).",
                invalidParams);
        }

        var ahora = (timeProvider ?? TimeProvider.System).GetUtcNow();
        var todos = await repository.GetAllAsync(cancellationToken);

        var visibles = todos
            .Where(a => a.EsVisiblePara(
                caller.Context.UserId,
                caller.Context.Roles,
                caller.Context.Ambitos,
                soloActivos,
                ahora))
            .OrderByDescending(a => a.Prioridad == AvisoPrioridad.Urgente)
            .ThenByDescending(a => a.CreadoEn)
            .ToArray();

        var pagina = visibles
            .Skip((page - 1) * limit)
            .Take(limit)
            .Select(AvisoResponse.FromDomain)
            .ToArray();

        return Results.Ok(new PaginatedAvisosResponse(
            Items: pagina,
            Page: page,
            Limit: limit,
            Total: visibles.Length));
    }

    public static async Task<IResult> CrearAvisoManualAsync(
        HttpContext httpContext,
        CrearAvisoRequest? request,
        IAvisoIdentityContextResolver identityResolver,
        IAvisoRepository repository,
        TimeProvider? timeProvider = null,
        CancellationToken cancellationToken = default)
    {
        PropagateCorrelationId(httpContext);

        var caller = await identityResolver.ResolveAsync(httpContext, cancellationToken);
        if (caller.Status == CallerResolutionStatus.DependencyUnavailable)
        {
            return Problem(
                httpContext,
                StatusCodes.Status503ServiceUnavailable,
                "g4.dependency.unavailable",
                "Dependencia no disponible",
                caller.ErrorDetail ?? "No se pudo validar la sesión o los ámbitos en este momento.");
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

        var isStaffOrAdmin = caller.Context.Roles.Contains("communications_staff", StringComparer.OrdinalIgnoreCase) ||
                             caller.Context.Roles.Contains("club_admin", StringComparer.OrdinalIgnoreCase);
        var isCoach = caller.Context.Roles.Contains("coach", StringComparer.OrdinalIgnoreCase);

        if (!isStaffOrAdmin && !isCoach)
        {
            return Problem(
                httpContext,
                StatusCodes.Status403Forbidden,
                "g4.permission.denied",
                "Permiso insuficiente",
                "Solo communications_staff, club_admin o coach pueden emitir avisos manuales.");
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
        AvisoPrioridad? prioridad = null;
        if (AvisoCatalogo.TryParsePrioridad(request.Prioridad, out var parsedPrioridad))
        {
            prioridad = parsedPrioridad;
        }
        else
        {
            camposInvalidos.Add("prioridad");
        }

        AvisoTipo? tipo = null;
        if (AvisoCatalogo.TryParseTipo(request.Tipo, out var parsedTipo))
        {
            tipo = parsedTipo;
        }
        else
        {
            camposInvalidos.Add("tipo");
        }

        var ahora = (timeProvider ?? TimeProvider.System).GetUtcNow();
        var erroresDominio = Aviso.ValidarCreacionManual(
            request.Titulo,
            request.Mensaje,
            prioridad,
            tipo,
            request.RolesDestino,
            request.UserIdsDestino,
            request.AmbitosDestino,
            request.ExpiraEn,
            ahora,
            request.EsFuenteConselleria,
            request.UrlFuenteOficial,
            request.ComprobadoEn);

        foreach (var campo in erroresDominio)
        {
            if (!camposInvalidos.Contains(campo))
            {
                camposInvalidos.Add(campo);
            }
        }

        if (camposInvalidos.Count > 0)
        {
            return Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "Revisa los campos obligatorios, el catálogo permitido y la fecha de caducidad en avisos urgentes.",
                camposInvalidos);
        }

        // Validación de ámbito para coach (G2): solo puede emitir sobre ámbitos que le pertenecen
        if (!isStaffOrAdmin && isCoach)
        {
            var ambitosSolicitados = request.AmbitosDestino ?? [];
            var fueraDeAmbito = ambitosSolicitados.Any(a =>
                !caller.Context.Ambitos.Contains(a, StringComparer.Ordinal));

            if (ambitosSolicitados.Count == 0 && (request.UserIdsDestino?.Count ?? 0) == 0)
            {
                return Problem(
                    httpContext,
                    StatusCodes.Status403Forbidden,
                    "g4.permission.denied",
                    "Permiso insuficiente",
                    "Un entrenador solo puede emitir avisos dentro de sus ámbitos autorizados.");
            }

            if (fueraDeAmbito)
            {
                return Problem(
                    httpContext,
                    StatusCodes.Status403Forbidden,
                    "g4.permission.denied",
                    "Permiso insuficiente",
                    "No tienes ámbito autorizado sobre uno o más equipos/categorías indicados.",
                    ["ambitosDestino"]);
            }
        }

        var nuevoAviso = Aviso.CrearManual(
            id: $"avi-{Guid.NewGuid():N}",
            titulo: request.Titulo!,
            mensaje: request.Mensaje!,
            prioridad: prioridad!.Value,
            tipo: tipo!.Value,
            emisorUserId: caller.Context.UserId,
            rolesDestino: request.RolesDestino,
            userIdsDestino: request.UserIdsDestino,
            ambitosDestino: request.AmbitosDestino,
            creadoEn: ahora,
            expiraEn: request.ExpiraEn,
            esFuenteConselleria: request.EsFuenteConselleria,
            urlFuenteOficial: request.UrlFuenteOficial,
            comprobadoEn: request.ComprobadoEn);

        await repository.AddAsync(nuevoAviso, cancellationToken);

        var response = AvisoResponse.FromDomain(nuevoAviso);
        return Results.Created($"{BaseRoute}/{response.Id}", response);
    }

    private static void PropagateCorrelationId(HttpContext httpContext)
    {
        var correlationId = httpContext.Request.Headers[CorrelationHeader].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            correlationId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        }

        httpContext.Response.Headers[CorrelationHeader] = correlationId;
    }

    private static IResult Problem(
        HttpContext httpContext,
        int status,
        string code,
        string title,
        string detail,
        IReadOnlyList<string>? campos = null)
    {
        var body = new ProblemDetailsResponse(
            Type: $"https://valenciarugby.example/errors/{code}",
            Title: title,
            Status: status,
            Detail: detail,
            Instance: httpContext.Request.Path.Value ?? BaseRoute,
            Code: code,
            TraceId: Activity.Current?.Id ?? httpContext.TraceIdentifier,
            Campos: campos ?? []);

        return Results.Json(body, contentType: ProblemMediaType, statusCode: status);
    }
}
