using System.Collections.Concurrent;
using System.Text.Json.Serialization;
using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ComunicacionEquipaciones.Api.Api.SolicitudesContacto;

public sealed record CrearSolicitudContactoRequest(
    [property: JsonPropertyName("nombreContacto")] string? NombreContacto,
    [property: JsonPropertyName("email")] string? Email,
    [property: JsonPropertyName("telefono")] string? Telefono,
    [property: JsonPropertyName("interes")] string? Interes,
    [property: JsonPropertyName("aceptaAvisoPrivacidad")] bool? AceptaAvisoPrivacidad,
    [property: JsonPropertyName("campoControl")] string? CampoControl = null,
    [property: JsonPropertyName("mensaje")] string? Mensaje = null);

public sealed record SolicitudContactoCreatedResponse(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("estado")] string Estado,
    [property: JsonPropertyName("creadaEn")] DateTimeOffset CreadaEn,
    [property: JsonPropertyName("mensaje")] string Mensaje);

public sealed record SolicitudContactoResponse(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("nombreContacto")] string NombreContacto,
    [property: JsonPropertyName("email")] string? Email,
    [property: JsonPropertyName("telefono")] string? Telefono,
    [property: JsonPropertyName("interes")] string? Interes,
    [property: JsonPropertyName("mensaje")] string? Mensaje,
    [property: JsonPropertyName("aceptaAvisoPrivacidad")] bool AceptaAvisoPrivacidad,
    [property: JsonPropertyName("estado")] string Estado,
    [property: JsonPropertyName("creadaEn")] DateTimeOffset CreadaEn,
    [property: JsonPropertyName("actualizadaPorUserId")] string? ActualizadaPorUserId,
    [property: JsonPropertyName("actualizadaEn")] DateTimeOffset? ActualizadaEn)
{
    public static SolicitudContactoResponse FromDomain(SolicitudContacto solicitud) => new(
        Id: solicitud.Id,
        NombreContacto: solicitud.NombreContacto,
        Email: solicitud.Email,
        Telefono: solicitud.Telefono,
        Interes: solicitud.Interes?.ToApiString(),
        Mensaje: solicitud.Mensaje,
        AceptaAvisoPrivacidad: solicitud.AceptaAvisoPrivacidad,
        Estado: solicitud.Estado.ToApiString(),
        CreadaEn: solicitud.CreadaEn,
        ActualizadaPorUserId: solicitud.ActualizadaPorUserId,
        ActualizadaEn: solicitud.ActualizadaEn);
}

public sealed record PaginatedSolicitudesResponse(
    [property: JsonPropertyName("items")] IReadOnlyList<SolicitudContactoResponse> Items,
    [property: JsonPropertyName("page")] int Page,
    [property: JsonPropertyName("limit")] int Limit,
    [property: JsonPropertyName("total")] int Total);

/// <summary>
/// Control configurable antiabuso para el formulario público «Quiero unirme» (T026 / T009).
/// </summary>
public interface IContactAbuseGuard
{
    bool AllowRequest(string clientKey, DateTimeOffset now);
}

public sealed class SlidingWindowContactAbuseGuard(
    int maxRequestsPerWindow = 5,
    TimeSpan? window = null) : IContactAbuseGuard
{
    private readonly TimeSpan _window = window ?? TimeSpan.FromMinutes(10);
    private readonly ConcurrentDictionary<string, Queue<DateTimeOffset>> _buckets = new(StringComparer.Ordinal);

    public bool AllowRequest(string clientKey, DateTimeOffset now)
    {
        var key = string.IsNullOrWhiteSpace(clientKey) ? "anonymous" : clientKey.Trim();
        var queue = _buckets.GetOrAdd(key, _ => new Queue<DateTimeOffset>());

        lock (queue)
        {
            var cutoff = now - _window;
            while (queue.Count > 0 && queue.Peek() <= cutoff)
            {
                queue.Dequeue();
            }

            if (queue.Count >= maxRequestsPerWindow)
            {
                return false;
            }

            queue.Enqueue(now);
            return true;
        }
    }
}

/// <summary>
/// Endpoints REST de solicitudes de contacto «Quiero unirme» de G4 (T026, T059, T060):
/// - POST  /api/v1/comunicacion/solicitudes-contacto (público)
/// - GET   /api/v1/comunicacion/solicitudes-contacto (solo club_admin)
/// - PATCH /api/v1/comunicacion/solicitudes-contacto/{id}/estado (solo club_admin)
/// </summary>
public static class SolicitudContactoEndpoints
{
    public const string BaseRoute = "/api/v1/comunicacion/solicitudes-contacto";
    internal const string ProblemMediaType = "application/problem+json";

    public static IEndpointRouteBuilder MapSolicitudesContactoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(BaseRoute).WithTags("Comunicaciones - Solicitudes de contacto");

        group.MapPost(string.Empty, CrearSolicitudContactoAsync)
            .WithName("crearSolicitudContacto")
            .WithSummary("Registra solicitud pública «Quiero unirme» (sin datos de menores)");

        group.MapGet(string.Empty, SolicitudContactoReadEndpoint.ListarSolicitudesContactoAsync)
            .WithName("listarSolicitudesContacto")
            .WithSummary("Lista solicitudes de contacto (solo club_admin)");

        group.MapPatch("/{id}/estado", SolicitudContactoStateEndpoint.ActualizarEstadoSolicitudAsync)
            .WithName("actualizarEstadoSolicitudContacto")
            .WithSummary("Transiciona recibida → en_seguimiento → cerrada (solo club_admin)");

        return endpoints;
    }

    public static async Task<IResult> CrearSolicitudContactoAsync(
        HttpContext httpContext,
        CrearSolicitudContactoRequest? request,
        ISolicitudContactoRepository repository,
        IContactAbuseGuard? abuseGuard = null,
        TimeProvider? timeProvider = null,
        CancellationToken cancellationToken = default)
    {
        PropagateCorrelationId(httpContext);

        if (request is null)
        {
            return Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "El cuerpo de la petición es obligatorio.");
        }

        // Control antiabuso: campo honeypot oculto
        if (!string.IsNullOrWhiteSpace(request.CampoControl))
        {
            return Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "La solicitud no ha superado el control de seguridad del formulario.");
        }

        var ahora = (timeProvider ?? TimeProvider.System).GetUtcNow();

        // Control antiabuso por frecuencia de envíos
        var clientKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "local";
        if (abuseGuard is not null && !abuseGuard.AllowRequest(clientKey, ahora))
        {
            return Problem(
                httpContext,
                StatusCodes.Status429TooManyRequests,
                "g4.rate_limit.exceeded",
                "Demasiadas solicitudes",
                "Has enviado demasiadas solicitudes en pocos minutos. Espera un momento antes de volver a intentarlo.");
        }

        var camposInvalidos = SolicitudContacto.ValidarCreacion(
            request.NombreContacto,
            request.Email,
            request.Telefono,
            request.Interes,
            request.AceptaAvisoPrivacidad);

        if (camposInvalidos.Count > 0)
        {
            return Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "Revisa el nombre de contacto adulto, facilita al menos un correo electrónico o teléfono válido y acepta el aviso de privacidad.",
                camposInvalidos);
        }

        SolicitudInteres? interes = null;
        if (!string.IsNullOrWhiteSpace(request.Interes) &&
            SolicitudContactoCatalogo.TryParseInteres(request.Interes, out var parsedInteres))
        {
            interes = parsedInteres;
        }

        var solicitud = SolicitudContacto.Crear(
            id: $"sol-{Guid.NewGuid():N}",
            nombreContacto: request.NombreContacto!,
            email: request.Email,
            telefono: request.Telefono,
            interes: interes,
            aceptaAvisoPrivacidad: request.AceptaAvisoPrivacidad!.Value,
            creadaEn: ahora,
            mensaje: request.Mensaje);

        await repository.AddAsync(solicitud, cancellationToken);

        var response = new SolicitudContactoCreatedResponse(
            Id: solicitud.Id,
            Estado: solicitud.Estado.ToApiString(),
            CreadaEn: solicitud.CreadaEn,
            Mensaje: "Solicitud recibida correctamente. El club se pondrá en contacto contigo.");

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
