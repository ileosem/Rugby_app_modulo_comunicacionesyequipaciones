using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Integrations.Events;

namespace ComunicacionEquipaciones.Api.Mocks;

/// <summary>
/// Datos sintéticos de prueba en español para avisos y eventos G2/G3 (T033).
/// Cumplen el Principio XI de la Constitución: misma forma que los reales,
/// cero datos personales reales ni identificadores de menores.
/// </summary>
public static class EventFixtures
{
    public static readonly DateTimeOffset BaseTime = new(2026, 12, 1, 10, 0, 0, TimeSpan.FromHours(1));

    /// <summary>Evento sintético de G2 (cambio de horario de entrenamiento).</summary>
    public static EventoCambiadoV1 EventoCambiadoValido() => new(
        EventId: "evt-g2-opaque-001",
        Destinatarios: ["usr_player_01", "usr_tutor_01"],
        Texto: "El entrenamiento del sábado del equipo Sub-16 se adelanta a las 10:30 en el Campo 2.");

    /// <summary>Mismo eventId de G2 con payload distinto para probar conflicto de contrato.</summary>
    public static EventoCambiadoV1 EventoCambiadoPayloadDistinto() => new(
        EventId: "evt-g2-opaque-001",
        Destinatarios: ["usr_player_01"],
        Texto: "Texto alterado con el mismo eventId (debe reportar violación de contrato).");

    /// <summary>Evento sintético de G3 (cuota próxima a vencer, dirigido al tutor si es menor).</summary>
    public static CuotaVenceV1 CuotaVenceValida() => new(
        EventId: "evt-g3-opaque-001",
        UserId: "usr_tutor_01",
        Fecha: new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.FromHours(1)));

    /// <summary>Mismo eventId de G3 con payload distinto para probar conflicto de contrato.</summary>
    public static CuotaVenceV1 CuotaVencePayloadDistinto() => new(
        EventId: "evt-g3-opaque-001",
        UserId: "usr_player_02",
        Fecha: new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.FromHours(1)));

    /// <summary>
    /// Avisos sintéticos iniciales para pruebas y desarrollo local (incluye activo urgente,
    /// informativo general, cambio de campo manual estilo Conselleria y un aviso caducado).
    /// </summary>
    public static IReadOnlyList<Aviso> AvisosIniciales() =>
    [
        Aviso.CrearManual(
            id: "avi-001",
            titulo: "Cambio urgente de campo (Conselleria)",
            mensaje: "Por aviso de lluvia de la Conselleria, el entrenamiento de hoy pasa al Campo 2 a las 19:00.",
            prioridad: AvisoPrioridad.Urgente,
            tipo: AvisoTipo.CambioCampo,
            emisorUserId: "usr_admin_01",
            rolesDestino: ["player", "tutor", "coach"],
            userIdsDestino: ["usr_player_01", "usr_tutor_01"],
            ambitosDestino: ["team_sub16"],
            creadoEn: BaseTime,
            expiraEn: BaseTime.AddHours(10)),

        Aviso.CrearManual(
            id: "avi-002",
            titulo: "Reunión informativa de temporada",
            mensaje: "Recordatorio de reunión informativa para familias y socios el viernes a las 19:00 en la sede.",
            prioridad: AvisoPrioridad.Informativa,
            tipo: AvisoTipo.General,
            emisorUserId: "usr_admin_01",
            rolesDestino: ["tutor", "player", "member"],
            userIdsDestino: [],
            ambitosDestino: [],
            creadoEn: BaseTime.AddDays(-1),
            expiraEn: null),

        Aviso.CrearManual(
            id: "avi-003",
            titulo: "Aviso interno de entrenadores",
            mensaje: "Revisar el listado de material antes del desplazamiento del domingo.",
            prioridad: AvisoPrioridad.Importante,
            tipo: AvisoTipo.Material,
            emisorUserId: "usr_admin_01",
            rolesDestino: ["coach", "kit_staff"],
            userIdsDestino: [],
            ambitosDestino: ["team_senior_a"],
            creadoEn: BaseTime.AddHours(-3),
            expiraEn: null),

        Aviso.CrearManual(
            id: "avi-004-caducado",
            titulo: "Alerta meteorológica finalizada",
            mensaje: "Aviso urgente ya caducado que no debe aparecer con soloActivos=true.",
            prioridad: AvisoPrioridad.Urgente,
            tipo: AvisoTipo.CambioCampo,
            emisorUserId: "usr_admin_01",
            rolesDestino: ["player", "tutor"],
            userIdsDestino: ["usr_player_01"],
            ambitosDestino: [],
            creadoEn: BaseTime.AddDays(-3),
            expiraEn: BaseTime.AddDays(-2))
    ];
}
