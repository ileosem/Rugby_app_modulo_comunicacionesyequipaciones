using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ComunicacionEquipaciones.Api.Api.Errors;

/// <summary>
/// Modelo estándar application/problem+json alineado con G1 y contracts/rest-api.md (T011).
/// </summary>
public sealed record ApiError(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("status")] int Status,
    [property: JsonPropertyName("detail")] string Detail,
    [property: JsonPropertyName("instance")] string Instance,
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("traceId")] string TraceId,
    [property: JsonPropertyName("campos")] IReadOnlyList<string> Campos)
{
    public static ApiError Create(
        int status,
        string code,
        string title,
        string detail,
        string instance,
        string traceId,
        IReadOnlyList<string>? campos = null) =>
        new(
            Type: $"https://valenciarugby.example/errors/{code}",
            Title: title,
            Status: status,
            Detail: detail,
            Instance: instance,
            Code: code,
            TraceId: traceId,
            Campos: campos ?? []);
}

/// <summary>
/// Middleware global de errores y correlación (X-Correlation-ID).
/// Nunca incluye trazas internas ni datos personales en respuestas o logs.
/// </summary>
public sealed class ApiErrorMiddleware(RequestDelegate next, ILogger<ApiErrorMiddleware> logger)
{
    public const string CorrelationHeader = "X-Correlation-ID";
    private const string ProblemMediaType = "application/problem+json";

    public async Task InvokeAsync(HttpContext context)
    {
        var traceId = ResolveTraceId(context);
        context.Response.Headers[CorrelationHeader] = traceId;

        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error no controlado en G4. TraceId={TraceId}", traceId);
            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = ProblemMediaType;

            var problem = ApiError.Create(
                StatusCodes.Status500InternalServerError,
                "g4.internal.error",
                "Error interno",
                "Se ha producido un error inesperado al procesar la solicitud.",
                context.Request.Path.Value ?? "/",
                traceId);

            await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
        }
    }

    public static string ResolveTraceId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(CorrelationHeader, out var header) &&
            !string.IsNullOrWhiteSpace(header))
        {
            return header.ToString().Trim();
        }

        return Activity.Current?.Id ?? context.TraceIdentifier;
    }
}
