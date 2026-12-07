using ComunicacionEquipaciones.Api.Api.Avisos;

namespace ComunicacionEquipaciones.Api.Validation;

/// <summary>
/// Políticas de autorización en servidor basadas únicamente en el contexto validado por G1
/// y ámbitos de G2. Nunca acepta userId ni roles enviados libremente por el cliente.
/// </summary>
public static class AuthorizationPolicies
{
    public static readonly IReadOnlySet<string> ValidG1Roles = new HashSet<string>(StringComparer.Ordinal)
    {
        "club_admin", "coach", "player", "tutor", "member",
        "sponsor", "supporter", "sports_manager", "kit_staff", "communications_staff"
    };

    public static bool HasRole(AvisoCallerContext context, string role) =>
        context.Roles.Any(r => string.Equals(r, role, StringComparison.Ordinal));

    /// <summary>
    /// Permite gestionar noticias, contactos operativos y avisos globales del club
    /// al rol propio de G4 (communications_staff) o a club_admin.
    /// Los roles comunes (player, tutor, member, sponsor, supporter) nunca conceden acceso.
    /// </summary>
    public static bool CanManageNewsOrContacts(AvisoCallerContext context) =>
        HasRole(context, "communications_staff") || HasRole(context, "club_admin");

    public static bool CanEmitManualNotice(AvisoCallerContext context, IReadOnlyCollection<string> targetScopes) =>
        HasRole(context, "communications_staff") || HasRole(context, "club_admin");

    public static bool CanManageEquipmentOrIncidents(AvisoCallerContext context) =>
        HasRole(context, "kit_staff");

    /// <summary>
    /// Permite consultar equipaciones de cualquier deportista del club (ámbito global de material/gestión).
    /// </summary>
    public static bool CanReadAllEquipment(AvisoCallerContext context) =>
        HasRole(context, "kit_staff") || HasRole(context, "club_admin");

    /// <summary>
    /// Permite consultar la equipación propia a los perfiles operativos de G4.
    /// </summary>
    public static bool CanReadOwnEquipment(AvisoCallerContext context) =>
        HasRole(context, "player") ||
        HasRole(context, "tutor") ||
        HasRole(context, "coach") ||
        HasRole(context, "kit_staff") ||
        HasRole(context, "club_admin");

    public static bool IsTutor(AvisoCallerContext context) =>
        HasRole(context, "tutor");

    public static bool IsCoach(AvisoCallerContext context) =>
        HasRole(context, "coach");

    /// <summary>
    /// Permite registrar incidencias de material únicamente a player, tutor y coach (FR-012).
    /// </summary>
    public static bool CanReportIncident(AvisoCallerContext context) =>
        HasRole(context, "player") || HasRole(context, "tutor") || HasRole(context, "coach");
}
