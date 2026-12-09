using System.Net.Mail;
using System.Text.RegularExpressions;

namespace ComunicacionEquipaciones.Api.Domain;

/// <summary>
/// Entidad propietaria de G4 que representa una solicitud pública de contacto «Quiero unirme» (T023).
/// No recoge datos identificativos de menores (FR-024): el contacto siempre corresponde a una persona adulta.
/// Solo club_admin / communications_staff puede consultarlas y avanzar su seguimiento (FR-025, FR-026).
/// </summary>
public sealed partial class SolicitudContacto
{
    public string Id { get; init; } = string.Empty;

    public string NombreContacto { get; init; } = string.Empty;

    public string? Email { get; init; }

    public string? Telefono { get; init; }

    public SolicitudInteres? Interes { get; init; }

    public string? Mensaje { get; init; }

    public bool AceptaAvisoPrivacidad { get; init; }

    public SolicitudContactoEstado Estado { get; private set; } = SolicitudContactoEstado.Recibida;

    public DateTimeOffset CreadaEn { get; init; }

    public string? ActualizadaPorUserId { get; private set; }

    public DateTimeOffset? ActualizadaEn { get; private set; }

    [GeneratedRegex(@"^\+?[0-9\s\-()]{7,20}$", RegexOptions.Compiled)]
    private static partial Regex TelefonoRegex();

    public static bool EsEmailValido(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var trimmed = email.Trim();
        if (trimmed.Length > 254 || trimmed.Any(char.IsWhiteSpace))
        {
            return false;
        }

        try
        {
            var address = new MailAddress(trimmed);
            if (!string.Equals(address.Address, trimmed, StringComparison.Ordinal))
            {
                return false;
            }

            var atIndex = trimmed.LastIndexOf('@');
            if (atIndex <= 0 || atIndex >= trimmed.Length - 1)
            {
                return false;
            }

            var domain = trimmed[(atIndex + 1)..];
            return domain.Contains('.') && !domain.StartsWith('.') && !domain.EndsWith('.');
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public static bool EsTelefonoValido(string? telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
        {
            return false;
        }

        var trimmed = telefono.Trim();
        if (!TelefonoRegex().IsMatch(trimmed))
        {
            return false;
        }

        var digitos = trimmed.Count(char.IsDigit);
        return digitos is >= 7 and <= 15;
    }

    /// <summary>
    /// Valida los campos obligatorios y opcionales de creación de una solicitud pública (FR-024).
    /// Devuelve los campos inválidos (vacío si es válida).
    /// </summary>
    public static IReadOnlyList<string> ValidarCreacion(
        string? nombreContacto,
        string? email,
        string? telefono,
        string? interesRaw,
        bool? aceptaAvisoPrivacidad)
    {
        var camposInvalidos = new List<string>();

        if (string.IsNullOrWhiteSpace(nombreContacto) || nombreContacto.Trim().Length < 2 || nombreContacto.Trim().Length > 150)
        {
            camposInvalidos.Add("nombreContacto");
        }

        var tieneEmail = !string.IsNullOrWhiteSpace(email);
        var tieneTelefono = !string.IsNullOrWhiteSpace(telefono);

        if (!tieneEmail && !tieneTelefono)
        {
            camposInvalidos.Add("email");
            camposInvalidos.Add("telefono");
        }
        else
        {
            if (tieneEmail && !EsEmailValido(email))
            {
                camposInvalidos.Add("email");
            }

            if (tieneTelefono && !EsTelefonoValido(telefono))
            {
                camposInvalidos.Add("telefono");
            }
        }

        if (!string.IsNullOrWhiteSpace(interesRaw) && !SolicitudContactoCatalogo.TryParseInteres(interesRaw, out _))
        {
            camposInvalidos.Add("interes");
        }

        if (aceptaAvisoPrivacidad != true)
        {
            camposInvalidos.Add("aceptaAvisoPrivacidad");
        }

        return camposInvalidos;
    }

    public static SolicitudContacto Crear(
        string id,
        string nombreContacto,
        string? email,
        string? telefono,
        SolicitudInteres? interes,
        bool aceptaAvisoPrivacidad,
        DateTimeOffset creadaEn,
        string? mensaje = null)
    {
        var errores = ValidarCreacion(
            nombreContacto,
            email,
            telefono,
            interes?.ToApiString(),
            aceptaAvisoPrivacidad);

        if (errores.Count > 0)
        {
            throw new ArgumentException($"Datos de solicitud de contacto inválidos: {string.Join(", ", errores)}.");
        }

        return new SolicitudContacto
        {
            Id = id,
            NombreContacto = nombreContacto.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
            Telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim(),
            Interes = interes,
            Mensaje = string.IsNullOrWhiteSpace(mensaje) ? null : mensaje.Trim(),
            AceptaAvisoPrivacidad = true,
            Estado = SolicitudContactoEstado.Recibida,
            CreadaEn = creadaEn,
            ActualizadaPorUserId = null,
            ActualizadaEn = null
        };
    }

    /// <summary>
    /// Solo se permiten las transiciones estrictas recibida → en_seguimiento → cerrada (FR-026).
    /// </summary>
    public bool PuedeTransicionarA(SolicitudContactoEstado nuevoEstado) => (Estado, nuevoEstado) switch
    {
        (SolicitudContactoEstado.Recibida, SolicitudContactoEstado.EnSeguimiento) => true,
        (SolicitudContactoEstado.EnSeguimiento, SolicitudContactoEstado.Cerrada) => true,
        _ => false
    };

    public void Transicionar(SolicitudContactoEstado nuevoEstado, string actorUserId, DateTimeOffset ahora)
    {
        if (string.IsNullOrWhiteSpace(actorUserId))
        {
            throw new ArgumentException("El identificador del actor es obligatorio.", nameof(actorUserId));
        }

        if (!PuedeTransicionarA(nuevoEstado))
        {
            throw new InvalidOperationException(
                $"Transición de estado no permitida: {Estado.ToApiString()} -> {nuevoEstado.ToApiString()}.");
        }

        Estado = nuevoEstado;
        ActualizadaPorUserId = actorUserId.Trim();
        ActualizadaEn = ahora;
    }
}

public enum SolicitudInteres
{
    General,
    Base,
    Senior,
    Otro
}

public enum SolicitudContactoEstado
{
    Recibida,
    EnSeguimiento,
    Cerrada
}

public static class SolicitudContactoCatalogo
{
    public static bool TryParseInteres(string? valor, out SolicitudInteres resultado)
    {
        switch (valor?.Trim().ToLowerInvariant())
        {
            case "general":
                resultado = SolicitudInteres.General;
                return true;
            case "base":
                resultado = SolicitudInteres.Base;
                return true;
            case "senior":
                resultado = SolicitudInteres.Senior;
                return true;
            case "otro":
                resultado = SolicitudInteres.Otro;
                return true;
            default:
                resultado = default;
                return false;
        }
    }

    public static bool TryParseEstado(string? valor, out SolicitudContactoEstado resultado)
    {
        switch (valor?.Trim().ToLowerInvariant())
        {
            case "recibida":
                resultado = SolicitudContactoEstado.Recibida;
                return true;
            case "en_seguimiento":
                resultado = SolicitudContactoEstado.EnSeguimiento;
                return true;
            case "cerrada":
                resultado = SolicitudContactoEstado.Cerrada;
                return true;
            default:
                resultado = default;
                return false;
        }
    }

    public static string ToApiString(this SolicitudInteres interes) => interes switch
    {
        SolicitudInteres.General => "general",
        SolicitudInteres.Base => "base",
        SolicitudInteres.Senior => "senior",
        SolicitudInteres.Otro => "otro",
        _ => throw new ArgumentOutOfRangeException(nameof(interes))
    };

    public static string ToApiString(this SolicitudContactoEstado estado) => estado switch
    {
        SolicitudContactoEstado.Recibida => "recibida",
        SolicitudContactoEstado.EnSeguimiento => "en_seguimiento",
        SolicitudContactoEstado.Cerrada => "cerrada",
        _ => throw new ArgumentOutOfRangeException(nameof(estado))
    };
}
