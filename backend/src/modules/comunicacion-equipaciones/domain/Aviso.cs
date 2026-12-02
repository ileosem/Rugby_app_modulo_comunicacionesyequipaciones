namespace ComunicacionEquipaciones.Api.Domain;

/// <summary>
/// Entidad propietaria de G4 que representa un aviso segmentado o alerta urgente.
/// Cumple specs/001-comunicacion-equipaciones/data-model.md (T032).
/// </summary>
public sealed class Aviso
{
    public string Id { get; init; } = string.Empty;

    public string Titulo { get; init; } = string.Empty;

    public string Mensaje { get; init; } = string.Empty;

    public AvisoPrioridad Prioridad { get; init; }

    public AvisoTipo Tipo { get; init; }

    public AvisoOrigen Origen { get; init; }

    /// <summary>Solo se rellena cuando Origen == AvisoOrigen.FuenteConselleria.</summary>
    public string? FuenteExternaId { get; init; }

    /// <summary>URL oficial verificada cuando el aviso procede de la Conselleria (acuerdo G4).</summary>
    public string? UrlFuenteOficial { get; init; }

    /// <summary>Fecha y hora de comprobación contra el canal oficial de la Conselleria.</summary>
    public DateTimeOffset? ComprobadoEn { get; init; }

    /// <summary>
    /// Obligatoria para avisos derivados de eventos (evento_g2, evento_g3).
    /// Única por (Origen, ClaveIdempotencia) en la persistencia de G4.
    /// </summary>
    public string? ClaveIdempotencia { get; init; }

    /// <summary>
    /// Huella del payload normalizado del evento para detectar reutilización de
    /// clave de idempotencia con contenido diferente (violación de contrato).
    /// </summary>
    public string? PayloadHash { get; init; }

    public IReadOnlyList<string> RolesDestino { get; init; } = [];

    /// <summary>
    /// Destinatarios explícitos (userId opaco de G1). G4 nunca expande colectivos
    /// ni consulta G2/G3 para resolver destinatarios manuales.
    /// </summary>
    public IReadOnlyList<string> UserIdsDestino { get; init; } = [];

    /// <summary>Referencias opacas de ámbito autorizadas (nunca consultadas en G2/G3).</summary>
    public IReadOnlyList<string> AmbitosDestino { get; init; } = [];

    /// <summary>Identidad validada por G1; nulo para orígenes automáticos.</summary>
    public string? EmisorUserId { get; init; }

    public AvisoEstado Estado { get; private set; } = AvisoEstado.Activo;

    public DateTimeOffset CreadoEn { get; init; }

    /// <summary>Obligatorio cuando Prioridad == AvisoPrioridad.Urgente.</summary>
    public DateTimeOffset? ExpiraEn { get; init; }

    public bool EstaCaducado(DateTimeOffset ahora) =>
        ExpiraEn.HasValue && ExpiraEn.Value <= ahora;

    public bool EsVisiblePara(
        string userId,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> ambitos,
        bool soloActivos,
        DateTimeOffset ahora)
    {
        if (soloActivos)
        {
            if (Estado != AvisoEstado.Activo || EstaCaducado(ahora))
            {
                return false;
            }
        }

        var coincideUsuario = UserIdsDestino.Contains(userId, StringComparer.Ordinal);
        var coincideRol = RolesDestino.Any(r => roles.Contains(r, StringComparer.OrdinalIgnoreCase));
        var coincideAmbito = AmbitosDestino.Any(a => ambitos.Contains(a, StringComparer.Ordinal));

        return coincideUsuario || coincideRol || coincideAmbito;
    }

    public void Archivar()
    {
        Estado = AvisoEstado.Archivado;
    }

    /// <summary>
    /// Valida las reglas de dominio de Aviso según data-model.md y rest-api.md.
    /// Devuelve la lista de campos con error (vacía si es válido).
    /// </summary>
    public static IReadOnlyList<string> ValidarCreacionManual(
        string? titulo,
        string? mensaje,
        AvisoPrioridad? prioridad,
        AvisoTipo? tipo,
        IReadOnlyCollection<string>? rolesDestino,
        IReadOnlyCollection<string>? userIdsDestino,
        IReadOnlyCollection<string>? ambitosDestino,
        DateTimeOffset? expiraEn,
        DateTimeOffset ahora,
        bool esFuenteConselleria = false,
        string? urlFuenteOficial = null,
        DateTimeOffset? comprobadoEn = null)
    {
        var camposInvalidos = new List<string>();

        if (string.IsNullOrWhiteSpace(titulo))
        {
            camposInvalidos.Add("titulo");
        }

        if (string.IsNullOrWhiteSpace(mensaje))
        {
            camposInvalidos.Add("mensaje");
        }

        if (prioridad is null)
        {
            camposInvalidos.Add("prioridad");
        }

        if (tipo is null)
        {
            camposInvalidos.Add("tipo");
        }

        var tieneDestinatarios =
            (rolesDestino?.Any(r => !string.IsNullOrWhiteSpace(r)) ?? false) ||
            (userIdsDestino?.Any(u => !string.IsNullOrWhiteSpace(u)) ?? false) ||
            (ambitosDestino?.Any(a => !string.IsNullOrWhiteSpace(a)) ?? false);

        if (!tieneDestinatarios)
        {
            camposInvalidos.Add("destinatarios");
        }

        if (prioridad == AvisoPrioridad.Urgente)
        {
            if (!expiraEn.HasValue || expiraEn.Value <= ahora)
            {
                camposInvalidos.Add("expiraEn");
            }

            // Aviso urgente exige destinatarios explícitos (userIdsDestino, rolesDestino o ambitosDestino)
            if (!tieneDestinatarios)
            {
                if (!camposInvalidos.Contains("userIdsDestino"))
                {
                    camposInvalidos.Add("userIdsDestino");
                }
            }
        }

        if (esFuenteConselleria)
        {
            if (string.IsNullOrWhiteSpace(urlFuenteOficial) ||
                !Uri.TryCreate(urlFuenteOficial.Trim(), UriKind.Absolute, out var uri) ||
                !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                camposInvalidos.Add("urlFuenteOficial");
            }

            if (!comprobadoEn.HasValue)
            {
                camposInvalidos.Add("comprobadoEn");
            }
        }

        return camposInvalidos;
    }

    /// <summary>
    /// Crea un aviso manual ya validado. En v1 los avisos de Conselleria también
    /// entran como manuales (origen=manual, tipo=cambio_campo).
    /// </summary>
    public static Aviso CrearManual(
        string id,
        string titulo,
        string mensaje,
        AvisoPrioridad prioridad,
        AvisoTipo tipo,
        string emisorUserId,
        IReadOnlyList<string>? rolesDestino,
        IReadOnlyList<string>? userIdsDestino,
        IReadOnlyList<string>? ambitosDestino,
        DateTimeOffset creadoEn,
        DateTimeOffset? expiraEn,
        bool esFuenteConselleria = false,
        string? urlFuenteOficial = null,
        DateTimeOffset? comprobadoEn = null)
    {
        var errores = ValidarCreacionManual(
            titulo,
            mensaje,
            prioridad,
            tipo,
            rolesDestino,
            userIdsDestino,
            ambitosDestino,
            expiraEn,
            creadoEn,
            esFuenteConselleria,
            urlFuenteOficial,
            comprobadoEn);

        if (errores.Count > 0)
        {
            throw new ArgumentException(
                $"Datos de aviso manual inválidos: {string.Join(", ", errores)}.");
        }

        return new Aviso
        {
            Id = id,
            Titulo = titulo.Trim(),
            Mensaje = mensaje.Trim(),
            Prioridad = prioridad,
            Tipo = tipo,
            Origen = esFuenteConselleria ? AvisoOrigen.FuenteConselleria : AvisoOrigen.Manual,
            FuenteExternaId = null,
            UrlFuenteOficial = esFuenteConselleria ? urlFuenteOficial?.Trim() : null,
            ComprobadoEn = esFuenteConselleria ? comprobadoEn : null,
            ClaveIdempotencia = null,
            RolesDestino = (rolesDestino ?? []).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            UserIdsDestino = (userIdsDestino ?? []).Where(u => !string.IsNullOrWhiteSpace(u)).Distinct(StringComparer.Ordinal).ToArray(),
            AmbitosDestino = (ambitosDestino ?? []).Where(a => !string.IsNullOrWhiteSpace(a)).Distinct(StringComparer.Ordinal).ToArray(),
            EmisorUserId = emisorUserId,
            Estado = AvisoEstado.Activo,
            CreadoEn = creadoEn,
            ExpiraEn = expiraEn
        };
    }

    /// <summary>
    /// Crea un aviso derivado de un evento de G2 o G3 con clave de idempotencia obligatoria.
    /// </summary>
    public static Aviso CrearDesdeEvento(
        string id,
        string titulo,
        string mensaje,
        AvisoPrioridad prioridad,
        AvisoTipo tipo,
        AvisoOrigen origen,
        string claveIdempotencia,
        string payloadHash,
        IReadOnlyList<string> userIdsDestino,
        DateTimeOffset creadoEn,
        DateTimeOffset? expiraEn = null)
    {
        if (origen is not (AvisoOrigen.EventoG2 or AvisoOrigen.EventoG3))
        {
            throw new ArgumentOutOfRangeException(nameof(origen), "Solo se permiten orígenes de evento G2 o G3.");
        }

        if (string.IsNullOrWhiteSpace(claveIdempotencia))
        {
            throw new ArgumentException("Los avisos de eventos requieren claveIdempotencia.", nameof(claveIdempotencia));
        }

        if (userIdsDestino is null || userIdsDestino.Count == 0 || userIdsDestino.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("Los avisos de eventos requieren destinatarios explícitos.", nameof(userIdsDestino));
        }

        return new Aviso
        {
            Id = id,
            Titulo = titulo.Trim(),
            Mensaje = mensaje.Trim(),
            Prioridad = prioridad,
            Tipo = tipo,
            Origen = origen,
            FuenteExternaId = null,
            ClaveIdempotencia = claveIdempotencia.Trim(),
            PayloadHash = payloadHash,
            RolesDestino = [],
            UserIdsDestino = userIdsDestino.Distinct(StringComparer.Ordinal).ToArray(),
            AmbitosDestino = [],
            EmisorUserId = null,
            Estado = AvisoEstado.Activo,
            CreadoEn = creadoEn,
            ExpiraEn = expiraEn
        };
    }
}

public enum AvisoPrioridad
{
    Informativa,
    Importante,
    Urgente
}

public enum AvisoTipo
{
    General,
    CambioCampo,
    Actividad,
    Material,
    CuotaVence
}

public enum AvisoOrigen
{
    Manual,
    FuenteConselleria,
    EventoG2,
    EventoG3
}

public enum AvisoEstado
{
    Activo,
    Archivado
}

public static class AvisoCatalogo
{
    public static bool TryParsePrioridad(string? valor, out AvisoPrioridad resultado)
    {
        switch (valor?.Trim().ToLowerInvariant())
        {
            case "informativa":
                resultado = AvisoPrioridad.Informativa;
                return true;
            case "importante":
                resultado = AvisoPrioridad.Importante;
                return true;
            case "urgente":
                resultado = AvisoPrioridad.Urgente;
                return true;
            default:
                resultado = default;
                return false;
        }
    }

    public static bool TryParseTipo(string? valor, out AvisoTipo resultado)
    {
        switch (valor?.Trim().ToLowerInvariant())
        {
            case "general":
                resultado = AvisoTipo.General;
                return true;
            case "cambio_campo":
                resultado = AvisoTipo.CambioCampo;
                return true;
            case "actividad":
                resultado = AvisoTipo.Actividad;
                return true;
            case "material":
                resultado = AvisoTipo.Material;
                return true;
            case "cuota_vence":
                resultado = AvisoTipo.CuotaVence;
                return true;
            default:
                resultado = default;
                return false;
        }
    }

    public static string ToApiString(this AvisoPrioridad prioridad) => prioridad switch
    {
        AvisoPrioridad.Informativa => "informativa",
        AvisoPrioridad.Importante => "importante",
        AvisoPrioridad.Urgente => "urgente",
        _ => throw new ArgumentOutOfRangeException(nameof(prioridad))
    };

    public static string ToApiString(this AvisoTipo tipo) => tipo switch
    {
        AvisoTipo.General => "general",
        AvisoTipo.CambioCampo => "cambio_campo",
        AvisoTipo.Actividad => "actividad",
        AvisoTipo.Material => "material",
        AvisoTipo.CuotaVence => "cuota_vence",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo))
    };

    public static string ToApiString(this AvisoOrigen origen) => origen switch
    {
        AvisoOrigen.Manual => "manual",
        AvisoOrigen.FuenteConselleria => "fuente_conselleria",
        AvisoOrigen.EventoG2 => "evento_g2",
        AvisoOrigen.EventoG3 => "evento_g3",
        _ => throw new ArgumentOutOfRangeException(nameof(origen))
    };

    public static string ToApiString(this AvisoEstado estado) => estado switch
    {
        AvisoEstado.Activo => "activo",
        AvisoEstado.Archivado => "archivado",
        _ => throw new ArgumentOutOfRangeException(nameof(estado))
    };
}
