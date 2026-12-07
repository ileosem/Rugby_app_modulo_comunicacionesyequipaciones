using System.Text.RegularExpressions;

namespace ComunicacionEquipaciones.Api.Domain;

/// <summary>
/// Entidad propietaria de G4 que representa una unidad física de inventario de equipación.
/// Guarda únicamente el userId opaco de G1 (nunca deportistaId ni nombres de G2).
/// Cumple specs/001-comunicacion-equipaciones/data-model.md (T041).
/// </summary>
public sealed class Equipacion
{
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// Identificador opaco de G1 del usuario asignado (^usr_[A-Za-z0-9_-]+$); nulo sin asignación vigente.
    /// </summary>
    public string? UserId { get; private set; }

    public TipoPrenda Prenda { get; init; }

    public string Talla { get; init; } = string.Empty;

    public string? Numero { get; init; }

    /// <summary>
    /// Determina si aplica el ciclo de devolución y limpieza.
    /// </summary>
    public bool Reutilizable { get; init; }

    public EstadoEquipacion Estado { get; private set; }

    public DateTimeOffset? AsignadaEn { get; private set; }

    public DateTimeOffset? DevueltaEn { get; private set; }

    public DateTimeOffset? LimpiezaEn { get; private set; }

    /// <summary>
    /// Último usuario con rol kit_staff que actualizó la unidad.
    /// </summary>
    public string? ActualizadaPorUserId { get; private set; }

    public DateTimeOffset ActualizadaEn { get; private set; }

    public Equipacion() { }

    public Equipacion(
        string id,
        TipoPrenda prenda,
        string talla,
        bool reutilizable,
        EstadoEquipacion estadoInicial,
        DateTimeOffset ahora,
        string? userId = null,
        string? numero = null,
        DateTimeOffset? asignadaEn = null,
        DateTimeOffset? devueltaEn = null,
        DateTimeOffset? limpiezaEn = null,
        string? actualizadaPorUserId = null)
    {
        if (!reutilizable && EsEstadoDeCicloReutilizable(estadoInicial))
        {
            throw new InvalidOperationException(
                "Una prenda no reutilizable no puede iniciar en estados de devolución o lavado.");
        }

        if (estadoInicial == EstadoEquipacion.Asignada && string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("Una equipación asignada requiere un userId válido.", nameof(userId));
        }

        Id = id;
        Prenda = prenda;
        Talla = talla;
        Numero = numero;
        Reutilizable = reutilizable;
        Estado = estadoInicial;
        UserId = userId;
        AsignadaEn = asignadaEn;
        DevueltaEn = devueltaEn;
        LimpiezaEn = limpiezaEn;
        ActualizadaPorUserId = actualizadaPorUserId;
        ActualizadaEn = ahora;
    }

    /// <summary>
    /// Aplica una transición de estado validando las reglas de negocio de G4
    /// y devuelve el registro inmutable para HistorialEquipacion (persistir en la misma transacción).
    /// Lanza InvalidOperationException (mapear a 409 g4.state.conflict) ante transiciones inválidas.
    /// </summary>
    public HistorialEquipacion CambiarEstado(
        EstadoEquipacion nuevoEstado,
        string actorUserId,
        DateTimeOffset ahora,
        string? userIdAsignado = null)
    {
        if (string.IsNullOrWhiteSpace(actorUserId))
        {
            throw new ArgumentException("El actor kit_staff es obligatorio.", nameof(actorUserId));
        }

        if (Estado == EstadoEquipacion.Baja)
        {
            throw new InvalidOperationException("Una equipación dada de baja no admite nuevas transiciones.");
        }

        if (nuevoEstado == Estado)
        {
            throw new InvalidOperationException("La equipación ya se encuentra en el estado solicitado.");
        }

        if (!Reutilizable && EsEstadoDeCicloReutilizable(nuevoEstado))
        {
            throw new InvalidOperationException(
                "Una prenda no reutilizable no puede entrar en estados de devolución ni lavado.");
        }

        if (!EsTransicionPermitida(Estado, nuevoEstado, Reutilizable))
        {
            throw new InvalidOperationException(
                $"Transición no permitida de '{Estado}' a '{nuevoEstado}' para reutilizable={Reutilizable}.");
        }

        if (nuevoEstado == EstadoEquipacion.Asignada && string.IsNullOrWhiteSpace(userIdAsignado))
        {
            throw new ArgumentException(
                "La asignación de una equipación requiere un userId de G1.", nameof(userIdAsignado));
        }

        var estadoAnterior = Estado;
        var usuarioAfectado = UserId;

        switch (nuevoEstado)
        {
            case EstadoEquipacion.Asignada:
                UserId = userIdAsignado;
                usuarioAfectado = userIdAsignado;
                AsignadaEn = ahora;
                break;

            case EstadoEquipacion.PendienteLavar:
                // Al registrar la devolución, la unidad deja de tener asignación vigente
                UserId = null;
                DevueltaEn = ahora;
                break;

            case EstadoEquipacion.LimpiaLista:
                UserId = null;
                if (estadoAnterior == EstadoEquipacion.EnLavado)
                {
                    LimpiezaEn = ahora;
                }
                break;

            case EstadoEquipacion.Baja:
                UserId = null;
                break;
        }

        Estado = nuevoEstado;
        ActualizadaPorUserId = actorUserId;
        ActualizadaEn = ahora;

        return new HistorialEquipacion
        {
            Id = $"hist-{Guid.NewGuid():N}",
            EquipacionId = Id,
            Accion = MapearAccion(nuevoEstado),
            UserId = usuarioAfectado,
            ActorUserId = actorUserId,
            EstadoAnterior = estadoAnterior,
            EstadoNuevo = nuevoEstado,
            CreadaEn = ahora
        };
    }

    private static bool EsEstadoDeCicloReutilizable(EstadoEquipacion estado) =>
        estado is EstadoEquipacion.PendienteDevolucion
            or EstadoEquipacion.PendienteLavar
            or EstadoEquipacion.EnLavado
            or EstadoEquipacion.LimpiaLista;

    private static bool EsTransicionPermitida(
        EstadoEquipacion actual,
        EstadoEquipacion destino,
        bool reutilizable)
    {
        if (destino == EstadoEquipacion.Baja)
        {
            return actual != EstadoEquipacion.Baja;
        }

        if (destino == EstadoEquipacion.Incidencia)
        {
            return actual != EstadoEquipacion.Baja && actual != EstadoEquipacion.Incidencia;
        }

        if (reutilizable)
        {
            return (actual, destino) switch
            {
                (EstadoEquipacion.Pendiente, EstadoEquipacion.LimpiaLista) => true,
                (EstadoEquipacion.LimpiaLista, EstadoEquipacion.Asignada) => true,
                (EstadoEquipacion.Asignada, EstadoEquipacion.PendienteDevolucion) => true,
                (EstadoEquipacion.PendienteDevolucion, EstadoEquipacion.PendienteLavar) => true,
                (EstadoEquipacion.PendienteLavar, EstadoEquipacion.EnLavado) => true,
                (EstadoEquipacion.EnLavado, EstadoEquipacion.LimpiaLista) => true,
                (EstadoEquipacion.Incidencia, EstadoEquipacion.PendienteLavar) => true,
                (EstadoEquipacion.Incidencia, EstadoEquipacion.LimpiaLista) => true,
                _ => false
            };
        }

        // Prenda personal (no reutilizable)
        return (actual, destino) switch
        {
            (EstadoEquipacion.Pendiente, EstadoEquipacion.Asignada) => true,
            (EstadoEquipacion.Incidencia, EstadoEquipacion.Asignada) => true,
            _ => false
        };
    }

    private static AccionHistorialEquipacion MapearAccion(EstadoEquipacion estado) => estado switch
    {
        EstadoEquipacion.Asignada => AccionHistorialEquipacion.Asignada,
        EstadoEquipacion.PendienteDevolucion => AccionHistorialEquipacion.DevolucionPendiente,
        EstadoEquipacion.PendienteLavar => AccionHistorialEquipacion.LavadoPendiente,
        EstadoEquipacion.EnLavado => AccionHistorialEquipacion.LavadoIniciado,
        EstadoEquipacion.LimpiaLista => AccionHistorialEquipacion.LimpiaLista,
        EstadoEquipacion.Incidencia => AccionHistorialEquipacion.Incidencia,
        EstadoEquipacion.Baja => AccionHistorialEquipacion.Baja,
        _ => AccionHistorialEquipacion.Creada
    };
}

public enum TipoPrenda
{
    Camiseta,
    Pantalon,
    Chandal,
    Sudadera,
    Otra
}

public enum EstadoEquipacion
{
    Pendiente,
    Asignada,
    PendienteDevolucion,
    PendienteLavar,
    EnLavado,
    LimpiaLista,
    Incidencia,
    Baja
}

public static partial class EquipacionCatalogo
{
    [GeneratedRegex(@"^usr_[A-Za-z0-9_-]+$", RegexOptions.Compiled)]
    private static partial Regex G1UserIdRegex();

    public static bool IsValidG1UserId(string? value) =>
        !string.IsNullOrWhiteSpace(value) && G1UserIdRegex().IsMatch(value.Trim());

    public static bool TryParseEstado(string? valor, out EstadoEquipacion resultado)
    {
        switch (valor?.Trim().ToLowerInvariant())
        {
            case "pendiente":
                resultado = EstadoEquipacion.Pendiente;
                return true;
            case "asignada":
                resultado = EstadoEquipacion.Asignada;
                return true;
            case "pendiente_devolucion":
                resultado = EstadoEquipacion.PendienteDevolucion;
                return true;
            case "pendiente_lavar":
                resultado = EstadoEquipacion.PendienteLavar;
                return true;
            case "en_lavado":
                resultado = EstadoEquipacion.EnLavado;
                return true;
            case "limpia_lista":
                resultado = EstadoEquipacion.LimpiaLista;
                return true;
            case "incidencia":
                resultado = EstadoEquipacion.Incidencia;
                return true;
            case "baja":
                resultado = EstadoEquipacion.Baja;
                return true;
            default:
                resultado = default;
                return false;
        }
    }

    public static string ToApiString(this TipoPrenda prenda) => prenda switch
    {
        TipoPrenda.Camiseta => "camiseta",
        TipoPrenda.Pantalon => "pantalon",
        TipoPrenda.Chandal => "chandal",
        TipoPrenda.Sudadera => "sudadera",
        TipoPrenda.Otra => "otra",
        _ => throw new ArgumentOutOfRangeException(nameof(prenda))
    };

    public static string ToApiString(this EstadoEquipacion estado) => estado switch
    {
        EstadoEquipacion.Pendiente => "pendiente",
        EstadoEquipacion.Asignada => "asignada",
        EstadoEquipacion.PendienteDevolucion => "pendiente_devolucion",
        EstadoEquipacion.PendienteLavar => "pendiente_lavar",
        EstadoEquipacion.EnLavado => "en_lavado",
        EstadoEquipacion.LimpiaLista => "limpia_lista",
        EstadoEquipacion.Incidencia => "incidencia",
        EstadoEquipacion.Baja => "baja",
        _ => throw new ArgumentOutOfRangeException(nameof(estado))
    };

    public static string ToApiString(this AccionHistorialEquipacion accion) => accion switch
    {
        AccionHistorialEquipacion.Creada => "creada",
        AccionHistorialEquipacion.Asignada => "asignada",
        AccionHistorialEquipacion.DevolucionPendiente => "devolucion_pendiente",
        AccionHistorialEquipacion.Devuelta => "devuelta",
        AccionHistorialEquipacion.LavadoPendiente => "lavado_pendiente",
        AccionHistorialEquipacion.LavadoIniciado => "lavado_iniciado",
        AccionHistorialEquipacion.LimpiaLista => "limpia_lista",
        AccionHistorialEquipacion.Incidencia => "incidencia",
        AccionHistorialEquipacion.Baja => "baja",
        _ => throw new ArgumentOutOfRangeException(nameof(accion))
    };
}