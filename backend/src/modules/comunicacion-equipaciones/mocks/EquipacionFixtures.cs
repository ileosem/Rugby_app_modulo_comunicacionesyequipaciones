using ComunicacionEquipaciones.Api.Domain;

namespace ComunicacionEquipaciones.Api.Mocks;

/// <summary>
/// Fixtures en español para unidades de equipación (reutilizables y personales),
/// historial inicial e incidencias abiertas. Sin datos personales reales ni IDs de G2.
/// Cumple specs/001-comunicacion-equipaciones/quickstart.md y tasks.md (T044).
/// </summary>
public static class EquipacionFixtures
{
    public const string PlayerUnoUserId = "usr_player_001";
    public const string PlayerDosUserId = "usr_player_002";
    public const string TutorUnoUserId = "usr_tutor_001";
    public const string KitStaffUserId = "usr_kit_staff_001";

    private static readonly DateTimeOffset FechaBase =
        new(2026, 11, 20, 10, 0, 0, TimeSpan.FromHours(1));

    public static IReadOnlyList<Equipacion> CrearEquipaciones() =>
    [
        // Unidad reutilizable limpia y lista para asignar
        new Equipacion(
            id: "eq-001",
            prenda: TipoPrenda.Camiseta,
            talla: "M",
            reutilizable: true,
            estadoInicial: EstadoEquipacion.LimpiaLista,
            ahora: FechaBase,
            userId: null,
            numero: "10",
            limpiezaEn: FechaBase.AddDays(-2),
            actualizadaPorUserId: KitStaffUserId),

        // Unidad reutilizable asignada actualmente a usr_player_001
        new Equipacion(
            id: "eq-002",
            prenda: TipoPrenda.Camiseta,
            talla: "L",
            reutilizable: true,
            estadoInicial: EstadoEquipacion.Asignada,
            ahora: FechaBase.AddDays(1),
            userId: PlayerUnoUserId,
            numero: "8",
            asignadaEn: FechaBase.AddDays(1),
            actualizadaPorUserId: KitStaffUserId),

        // Unidad reutilizable pendiente de devolución tras partido
        new Equipacion(
            id: "eq-003",
            prenda: TipoPrenda.Camiseta,
            talla: "S",
            reutilizable: true,
            estadoInicial: EstadoEquipacion.PendienteDevolucion,
            ahora: FechaBase.AddDays(2),
            userId: PlayerDosUserId,
            numero: "15",
            asignadaEn: FechaBase.AddDays(-10),
            actualizadaPorUserId: KitStaffUserId),

        // Unidad reutilizable devuelta y pendiente de lavar
        new Equipacion(
            id: "eq-004",
            prenda: TipoPrenda.Camiseta,
            talla: "XL",
            reutilizable: true,
            estadoInicial: EstadoEquipacion.PendienteLavar,
            ahora: FechaBase.AddDays(2),
            userId: null,
            numero: "4",
            devueltaEn: FechaBase.AddDays(2),
            actualizadaPorUserId: KitStaffUserId),

        // Unidad reutilizable actualmente en lavado
        new Equipacion(
            id: "eq-005",
            prenda: TipoPrenda.Camiseta,
            talla: "M",
            reutilizable: true,
            estadoInicial: EstadoEquipacion.EnLavado,
            ahora: FechaBase.AddDays(3),
            userId: null,
            numero: "7",
            devueltaEn: FechaBase.AddDays(2),
            actualizadaPorUserId: KitStaffUserId),

        // Prenda personal (no reutilizable) pendiente de entrega
        new Equipacion(
            id: "eq-006",
            prenda: TipoPrenda.Pantalon,
            talla: "M",
            reutilizable: false,
            estadoInicial: EstadoEquipacion.Pendiente,
            ahora: FechaBase,
            userId: null,
            actualizadaPorUserId: KitStaffUserId),

        // Prenda personal (no reutilizable) asignada a usr_player_001
        new Equipacion(
            id: "eq-007",
            prenda: TipoPrenda.Sudadera,
            talla: "L",
            reutilizable: false,
            estadoInicial: EstadoEquipacion.Asignada,
            ahora: FechaBase.AddDays(1),
            userId: PlayerUnoUserId,
            asignadaEn: FechaBase.AddDays(1),
            actualizadaPorUserId: KitStaffUserId)
    ];

    public static IReadOnlyList<HistorialEquipacion> CrearHistorialInicial() =>
    [
        new HistorialEquipacion
        {
            Id = "hist-001",
            EquipacionId = "eq-002",
            Accion = AccionHistorialEquipacion.Asignada,
            UserId = PlayerUnoUserId,
            ActorUserId = KitStaffUserId,
            EstadoAnterior = EstadoEquipacion.LimpiaLista,
            EstadoNuevo = EstadoEquipacion.Asignada,
            CreadaEn = FechaBase.AddDays(1)
        },
        new HistorialEquipacion
        {
            Id = "hist-002",
            EquipacionId = "eq-005",
            Accion = AccionHistorialEquipacion.LavadoIniciado,
            UserId = null,
            ActorUserId = KitStaffUserId,
            EstadoAnterior = EstadoEquipacion.PendienteLavar,
            EstadoNuevo = EstadoEquipacion.EnLavado,
            CreadaEn = FechaBase.AddDays(3)
        }
    ];

    public static IReadOnlyList<IncidenciaMaterial> CrearIncidencias() =>
    [
        // Incidencia abierta sobre eq-002 (la camiseta sigue en estado Asignada: FR-013)
        new IncidenciaMaterial(
            id: "inc-001",
            equipacionId: "eq-002",
            userIdReportante: TutorUnoUserId,
            userIdDeportista: PlayerUnoUserId,
            tipo: TipoIncidenciaMaterial.Rotura,
            descripcion: "La costura de la manga izquierda está rota tras el último partido.",
            prioridad: PrioridadIncidencia.Normal,
            creadaEn: FechaBase.AddDays(4))
    ];
}