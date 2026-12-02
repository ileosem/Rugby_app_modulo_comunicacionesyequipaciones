using System.Text.Json.Serialization;

namespace ComunicacionEquipaciones.Api.Domain;

/// <summary>
/// Botón de llamada a la acción opcional en una noticia, jornada de puertas abiertas
/// o acto institucional (por ejemplo, «Quiero unirme»).
/// </summary>
public sealed record NoticiaCta(
    [property: JsonPropertyName("texto")] string Texto,
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("externo")] bool Externo);

/// <summary>
/// Entidad propietaria de G4 que representa una publicación pública o institucional (T022).
/// Cumple specs/001-comunicacion-equipaciones/data-model.md y rest-api.md.
/// </summary>
public sealed class Noticia
{
    public string Id { get; init; } = string.Empty;

    public string Titulo { get; init; } = string.Empty;

    public string Resumen { get; init; } = string.Empty;

    public string Contenido { get; init; } = string.Empty;

    public NoticiaCategoria Categoria { get; init; }

    public NoticiaTipo Tipo { get; init; }

    public string? ImagenUrl { get; init; }

    public NoticiaCta? Cta { get; init; }

    /// <summary>Identificador opaco de G1 del administrador autor (persistido, no expuesto en lectura pública).</summary>
    public string AutorUserId { get; init; } = string.Empty;

    /// <summary>Solo las publicaciones con Publicada == true son visibles en los endpoints públicos.</summary>
    public bool Publicada { get; init; }

    public DateTimeOffset FechaPublicacion { get; init; }

    public DateTimeOffset FechaActualizacion { get; init; }

    public bool EsPublicamenteVisible() => Publicada;

    /// <summary>
    /// Valida los campos de creación de una noticia según data-model.md y openapi-g4.json.
    /// Devuelve los nombres de campos inválidos (vacío si es válido).
    /// </summary>
    public static IReadOnlyList<string> ValidarCreacion(
        string? titulo,
        string? resumen,
        string? contenido,
        NoticiaCategoria? categoria,
        NoticiaTipo? tipo,
        string? imagenUrl,
        NoticiaCta? cta,
        bool? publicada)
    {
        var camposInvalidos = new List<string>();

        if (string.IsNullOrWhiteSpace(titulo) || titulo.Trim().Length > 200)
        {
            camposInvalidos.Add("titulo");
        }

        if (string.IsNullOrWhiteSpace(resumen) || resumen.Trim().Length > 500)
        {
            camposInvalidos.Add("resumen");
        }

        if (string.IsNullOrWhiteSpace(contenido))
        {
            camposInvalidos.Add("contenido");
        }

        if (categoria is null)
        {
            camposInvalidos.Add("categoria");
        }

        if (tipo is null)
        {
            camposInvalidos.Add("tipo");
        }

        if (publicada is null)
        {
            camposInvalidos.Add("publicada");
        }

        if (!string.IsNullOrWhiteSpace(imagenUrl) && !EsUrlSegura(imagenUrl, permitirRelativa: true))
        {
            camposInvalidos.Add("imagenUrl");
        }

        if (cta is not null)
        {
            if (string.IsNullOrWhiteSpace(cta.Texto) || cta.Texto.Trim().Length > 100)
            {
                camposInvalidos.Add("cta.texto");
            }

            var permitirRelativa = !cta.Externo;
            if (string.IsNullOrWhiteSpace(cta.Url) || !EsUrlSegura(cta.Url, permitirRelativa))
            {
                camposInvalidos.Add("cta.url");
            }
        }

        return camposInvalidos;
    }

    public static bool EsUrlSegura(string? url, bool permitirRelativa)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        var trimmed = url.Trim();

        if (permitirRelativa && trimmed.StartsWith('/') && !trimmed.StartsWith("//", StringComparison.Ordinal))
        {
            return !trimmed.Contains('\r') && !trimmed.Contains('\n');
        }

        return Uri.TryCreate(trimmed, UriKind.Absolute, out var parsed)
            && string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
    }

    public static Noticia Crear(
        string id,
        string titulo,
        string resumen,
        string contenido,
        NoticiaCategoria categoria,
        NoticiaTipo tipo,
        string autorUserId,
        bool publicada,
        DateTimeOffset ahora,
        string? imagenUrl = null,
        NoticiaCta? cta = null)
    {
        if (string.IsNullOrWhiteSpace(autorUserId))
        {
            throw new ArgumentException("El autorUserId es obligatorio.", nameof(autorUserId));
        }

        var errores = ValidarCreacion(titulo, resumen, contenido, categoria, tipo, imagenUrl, cta, publicada);
        if (errores.Count > 0)
        {
            throw new ArgumentException($"Datos de noticia inválidos: {string.Join(", ", errores)}.");
        }

        var ctaNormalizado = cta is null
            ? null
            : new NoticiaCta(cta.Texto.Trim(), cta.Url.Trim(), cta.Externo);

        return new Noticia
        {
            Id = id,
            Titulo = titulo.Trim(),
            Resumen = resumen.Trim(),
            Contenido = contenido.Trim(),
            Categoria = categoria,
            Tipo = tipo,
            ImagenUrl = string.IsNullOrWhiteSpace(imagenUrl) ? null : imagenUrl.Trim(),
            Cta = ctaNormalizado,
            AutorUserId = autorUserId.Trim(),
            Publicada = publicada,
            FechaPublicacion = ahora,
            FechaActualizacion = ahora
        };
    }
}

public enum NoticiaCategoria
{
    General,
    Base,
    Senior
}

public enum NoticiaTipo
{
    Noticia,
    JornadaPuertasAbiertas,
    ActoInstitucional
}

public static class NoticiaCatalogo
{
    public static bool TryParseCategoria(string? valor, out NoticiaCategoria resultado)
    {
        switch (valor?.Trim().ToLowerInvariant())
        {
            case "general":
                resultado = NoticiaCategoria.General;
                return true;
            case "base":
                resultado = NoticiaCategoria.Base;
                return true;
            case "senior":
                resultado = NoticiaCategoria.Senior;
                return true;
            default:
                resultado = default;
                return false;
        }
    }

    public static bool TryParseTipo(string? valor, out NoticiaTipo resultado)
    {
        switch (valor?.Trim().ToLowerInvariant())
        {
            case "noticia":
                resultado = NoticiaTipo.Noticia;
                return true;
            case "jornada_puertas_abiertas":
                resultado = NoticiaTipo.JornadaPuertasAbiertas;
                return true;
            case "acto_institucional":
                resultado = NoticiaTipo.ActoInstitucional;
                return true;
            default:
                resultado = default;
                return false;
        }
    }

    public static string ToApiString(this NoticiaCategoria categoria) => categoria switch
    {
        NoticiaCategoria.General => "general",
        NoticiaCategoria.Base => "base",
        NoticiaCategoria.Senior => "senior",
        _ => throw new ArgumentOutOfRangeException(nameof(categoria))
    };

    public static string ToApiString(this NoticiaTipo tipo) => tipo switch
    {
        NoticiaTipo.Noticia => "noticia",
        NoticiaTipo.JornadaPuertasAbiertas => "jornada_puertas_abiertas",
        NoticiaTipo.ActoInstitucional => "acto_institucional",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo))
    };
}
