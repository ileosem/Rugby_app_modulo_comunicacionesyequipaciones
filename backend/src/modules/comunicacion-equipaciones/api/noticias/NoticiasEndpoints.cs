using System.Text.Json.Serialization;
using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ComunicacionEquipaciones.Api.Api.Noticias;

public sealed record NoticiaResponse(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("titulo")] string Titulo,
    [property: JsonPropertyName("resumen")] string Resumen,
    [property: JsonPropertyName("contenido")] string Contenido,
    [property: JsonPropertyName("categoria")] string Categoria,
    [property: JsonPropertyName("tipo")] string Tipo,
    [property: JsonPropertyName("imagenUrl")] string? ImagenUrl,
    [property: JsonPropertyName("cta")] NoticiaCta? Cta,
    [property: JsonPropertyName("publicada")] bool Publicada,
    [property: JsonPropertyName("fechaPublicacion")] DateTimeOffset FechaPublicacion,
    [property: JsonPropertyName("fechaActualizacion")] DateTimeOffset FechaActualizacion)
{
    /// <summary>
    /// Proyecta una Noticia a su DTO REST sin exponer autorUserId en las lecturas públicas.
    /// </summary>
    public static NoticiaResponse FromDomain(Noticia noticia) => new(
        Id: noticia.Id,
        Titulo: noticia.Titulo,
        Resumen: noticia.Resumen,
        Contenido: noticia.Contenido,
        Categoria: noticia.Categoria.ToApiString(),
        Tipo: noticia.Tipo.ToApiString(),
        ImagenUrl: noticia.ImagenUrl,
        Cta: noticia.Cta,
        Publicada: noticia.Publicada,
        FechaPublicacion: noticia.FechaPublicacion,
        FechaActualizacion: noticia.FechaActualizacion);
}

public sealed record PaginatedNoticiasResponse(
    [property: JsonPropertyName("items")] IReadOnlyList<NoticiaResponse> Items,
    [property: JsonPropertyName("page")] int Page,
    [property: JsonPropertyName("limit")] int Limit,
    [property: JsonPropertyName("total")] int Total);

/// <summary>
/// Endpoints REST de noticias y agenda pública de G4 (T025 + registro T058):
/// - GET  /api/v1/comunicacion/noticias
/// - GET  /api/v1/comunicacion/noticias/{id}
/// - POST /api/v1/comunicacion/noticias (solo club_admin / communications_staff)
/// </summary>
public static class NoticiasEndpoints
{
    public const string BaseRoute = "/api/v1/comunicacion/noticias";
    internal const string ProblemMediaType = "application/problem+json";

    public static IEndpointRouteBuilder MapNoticiasEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(BaseRoute).WithTags("Comunicaciones - Noticias");

        group.MapGet(string.Empty, ListarNoticiasPublicasAsync)
            .WithName("listarNoticiasPublicas")
            .WithSummary("Lista noticias y agenda públicas (publicada=true)");

        group.MapGet("/{id}", ObtenerNoticiaPublicaAsync)
            .WithName("obtenerNoticiaPublica")
            .WithSummary("Obtiene el detalle de una noticia publicada");

        group.MapPost(string.Empty, NoticiasCreateEndpoint.CrearNoticiaAsync)
            .WithName("crearNoticia")
            .WithSummary("Crea una noticia o acto institucional (solo club_admin)");

        return endpoints;
    }

    public static async Task<IResult> ListarNoticiasPublicasAsync(
        HttpContext httpContext,
        INoticiaRepository repository,
        string? categoria = null,
        int page = 1,
        int limit = 20,
        CancellationToken cancellationToken = default)
    {
        PropagateCorrelationId(httpContext);

        var camposInvalidos = new List<string>();
        NoticiaCategoria? categoriaFiltro = null;

        if (!string.IsNullOrWhiteSpace(categoria))
        {
            if (NoticiaCatalogo.TryParseCategoria(categoria, out var parsed))
            {
                categoriaFiltro = parsed;
            }
            else
            {
                camposInvalidos.Add("categoria");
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
            return Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "Revisa la categoría (general, base o senior) y los parámetros de paginación (page >= 1, 1 <= limit <= 100).",
                camposInvalidos);
        }

        var todas = await repository.GetAllAsync(cancellationToken);

        var visibles = todas
            .Where(n => n.EsPublicamenteVisible()
                && (!categoriaFiltro.HasValue || n.Categoria == categoriaFiltro.Value))
            .OrderByDescending(n => n.FechaPublicacion)
            .ThenBy(n => n.Id, StringComparer.Ordinal)
            .ToArray();

        var pagina = visibles
            .Skip((page - 1) * limit)
            .Take(limit)
            .Select(NoticiaResponse.FromDomain)
            .ToArray();

        return Results.Ok(new PaginatedNoticiasResponse(
            Items: pagina,
            Page: page,
            Limit: limit,
            Total: visibles.Length));
    }

    public static async Task<IResult> ObtenerNoticiaPublicaAsync(
        HttpContext httpContext,
        string id,
        INoticiaRepository repository,
        CancellationToken cancellationToken = default)
    {
        PropagateCorrelationId(httpContext);

        if (string.IsNullOrWhiteSpace(id))
        {
            return Problem(
                httpContext,
                StatusCodes.Status404NotFound,
                "g4.resource.not_found",
                "Recurso no encontrado",
                "La noticia solicitada no existe o no está disponible públicamente.");
        }

        var noticia = await repository.GetByIdAsync(id.Trim(), cancellationToken);
        if (noticia is null || !noticia.EsPublicamenteVisible())
        {
            return Problem(
                httpContext,
                StatusCodes.Status404NotFound,
                "g4.resource.not_found",
                "Recurso no encontrado",
                "La noticia solicitada no existe o no está disponible públicamente.");
        }

        return Results.Ok(NoticiaResponse.FromDomain(noticia));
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
