using System.Text.Json.Serialization;
using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Persistence;
using ComunicacionEquipaciones.Api.Validation;
using Microsoft.AspNetCore.Http;

namespace ComunicacionEquipaciones.Api.Api.Noticias;

public sealed record CrearNoticiaRequest(
    [property: JsonPropertyName("titulo")] string? Titulo,
    [property: JsonPropertyName("resumen")] string? Resumen,
    [property: JsonPropertyName("contenido")] string? Contenido,
    [property: JsonPropertyName("categoria")] string? Categoria,
    [property: JsonPropertyName("tipo")] string? Tipo,
    [property: JsonPropertyName("imagenUrl")] string? ImagenUrl,
    [property: JsonPropertyName("cta")] NoticiaCta? Cta,
    [property: JsonPropertyName("publicada")] bool? Publicada);

/// <summary>
/// Endpoint administrativo POST /api/v1/comunicacion/noticias (T058).
/// Solo club_admin / communications_staff puede crear noticias; autorUserId se deriva siempre del contexto validado de G1.
/// </summary>
public static class NoticiasCreateEndpoint
{
    public static async Task<IResult> CrearNoticiaAsync(
        HttpContext httpContext,
        CrearNoticiaRequest? request,
        IAvisoIdentityContextResolver identityResolver,
        INoticiaRepository repository,
        TimeProvider? timeProvider = null,
        CancellationToken cancellationToken = default)
    {
        NoticiasEndpoints.PropagateCorrelationId(httpContext);

        var caller = await identityResolver.ResolveAsync(httpContext, cancellationToken);
        if (caller.Status == CallerResolutionStatus.DependencyUnavailable)
        {
            return NoticiasEndpoints.Problem(
                httpContext,
                StatusCodes.Status503ServiceUnavailable,
                "g4.dependency.unavailable",
                "Dependencia no disponible",
                caller.ErrorDetail ?? "No se pudo validar la sesión con G1 en este momento.");
        }

        if (caller.Status == CallerResolutionStatus.Unauthenticated || caller.Context is null)
        {
            return NoticiasEndpoints.Problem(
                httpContext,
                StatusCodes.Status401Unauthorized,
                "g4.auth.required",
                "Autenticación requerida",
                caller.ErrorDetail ?? "Es necesario iniciar sesión con un token válido de G1.");
        }

        if (!AuthorizationPolicies.CanManageNewsOrContacts(caller.Context))
        {
            return NoticiasEndpoints.Problem(
                httpContext,
                StatusCodes.Status403Forbidden,
                "g4.permission.denied",
                "Permiso insuficiente",
                "Solo la administración del club puede crear o publicar noticias.");
        }

        if (request is null)
        {
            return NoticiasEndpoints.Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "El cuerpo de la petición es obligatorio.");
        }

        var camposInvalidos = new List<string>();

        NoticiaCategoria? categoria = null;
        if (NoticiaCatalogo.TryParseCategoria(request.Categoria, out var parsedCategoria))
        {
            categoria = parsedCategoria;
        }
        else
        {
            camposInvalidos.Add("categoria");
        }

        NoticiaTipo? tipo = null;
        if (NoticiaCatalogo.TryParseTipo(request.Tipo, out var parsedTipo))
        {
            tipo = parsedTipo;
        }
        else
        {
            camposInvalidos.Add("tipo");
        }

        var erroresDominio = Noticia.ValidarCreacion(
            request.Titulo,
            request.Resumen,
            request.Contenido,
            categoria,
            tipo,
            request.ImagenUrl,
            request.Cta,
            request.Publicada);

        foreach (var campo in erroresDominio)
        {
            if (!camposInvalidos.Contains(campo))
            {
                camposInvalidos.Add(campo);
            }
        }

        if (camposInvalidos.Count > 0)
        {
            return NoticiasEndpoints.Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "Revisa los campos obligatorios, la categoría, el tipo y las URLs de la noticia.",
                camposInvalidos);
        }

        var ahora = (timeProvider ?? TimeProvider.System).GetUtcNow();
        var existentes = await repository.GetAllAsync(cancellationToken);
        var tituloNormalizado = request.Titulo!.Trim();

        var conflictoPublicacion = existentes.Any(n =>
            n.Publicada == request.Publicada!.Value &&
            n.Categoria == categoria!.Value &&
            string.Equals(n.Titulo, tituloNormalizado, StringComparison.OrdinalIgnoreCase) &&
            n.FechaPublicacion.UtcDateTime.Date == ahora.UtcDateTime.Date);

        if (conflictoPublicacion)
        {
            return NoticiasEndpoints.Problem(
                httpContext,
                StatusCodes.Status409Conflict,
                "g4.state.conflict",
                "Conflicto de estado",
                "Ya existe una publicación con el mismo título y categoría registrada hoy.",
                ["titulo"]);
        }

        var nuevaNoticia = Noticia.Crear(
            id: $"not-{Guid.NewGuid():N}",
            titulo: request.Titulo!,
            resumen: request.Resumen!,
            contenido: request.Contenido!,
            categoria: categoria!.Value,
            tipo: tipo!.Value,
            autorUserId: caller.Context.UserId,
            publicada: request.Publicada!.Value,
            ahora: ahora,
            imagenUrl: request.ImagenUrl,
            cta: request.Cta);

        await repository.AddAsync(nuevaNoticia, cancellationToken);

        var response = NoticiaResponse.FromDomain(nuevaNoticia);
        return Results.Created($"{NoticiasEndpoints.BaseRoute}/{response.Id}", response);
    }
}
