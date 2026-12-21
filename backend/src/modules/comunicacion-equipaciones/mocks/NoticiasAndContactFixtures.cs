using ComunicacionEquipaciones.Api.Domain;

namespace ComunicacionEquipaciones.Api.Mocks;

/// <summary>
/// Fixtures sintéticos en español de noticias públicas, actos institucionales y solicitudes
/// de contacto «Quiero unirme» (T024).
/// Cumple Principio XI y FR-024: cero datos personales reales y cero identificadores de menores.
/// </summary>
public static class NoticiasAndContactFixtures
{
    public static readonly DateTimeOffset BaseTime =
        new(2026, 11, 23, 9, 0, 0, TimeSpan.FromHours(1));

    /// <summary>
    /// Conjunto mínimo de noticias sintéticas: una publicada por cada categoría (general, base, senior),
    /// una jornada de puertas abiertas con CTA «Quiero unirme» y un borrador no publicado.
    /// </summary>
    public static IReadOnlyList<Noticia> NoticiasIniciales() =>
    [
        Noticia.Crear(
            id: "not-001",
            titulo: "Jornada de puertas abiertas",
            resumen: "Ven a conocer el club y prueba el rugby en un ambiente familiar.",
            contenido: "El sábado organizamos una jornada abierta en Quatre Carreres para familias, jóvenes y personas interesadas en conocer nuestras escuelas y equipos.",
            categoria: NoticiaCategoria.General,
            tipo: NoticiaTipo.JornadaPuertasAbiertas,
            autorUserId: "usr_01HXADMIN",
            publicada: true,
            ahora: BaseTime,
            imagenUrl: "/images/noticias/puertas-abiertas.jpg",
            cta: new NoticiaCta(
                Texto: "Quiero unirme",
                Url: "/quiero-unirme",
                Externo: false)),

        Noticia.Crear(
            id: "not-002",
            titulo: "Torneo escuela base",
            resumen: "Convivencia sub-12 y sub-14 en Quatre Carreres.",
            contenido: "Jornada de mañana para las categorías de escuela con partidos amistosos y tercer tiempo compartido entre clubes de la provincia.",
            categoria: NoticiaCategoria.Base,
            tipo: NoticiaTipo.Noticia,
            autorUserId: "usr_01HXADMIN",
            publicada: true,
            ahora: BaseTime.AddDays(1).AddHours(1),
            imagenUrl: "/images/noticias/escuela-base.jpg",
            cta: null),

        Noticia.Crear(
            id: "not-003",
            titulo: "Inicio liga senior",
            resumen: "Primer partido oficial de la temporada en casa.",
            contenido: "El equipo senior debuta el sábado a las 17:00 en el Campo del Río. Acceso libre para socios y simpatizantes.",
            categoria: NoticiaCategoria.Senior,
            tipo: NoticiaTipo.Noticia,
            autorUserId: "usr_01HXADMIN",
            publicada: true,
            ahora: BaseTime.AddDays(2).AddHours(2),
            imagenUrl: "/images/noticias/liga-senior.jpg",
            cta: null),

        Noticia.Crear(
            id: "not-004",
            titulo: "Presentación oficial de la temporada",
            resumen: "Acto institucional del club con todas las categorías.",
            contenido: "Reunión abierta de bienvenida de temporada para socios, familias y deportistas en las instalaciones municipales.",
            categoria: NoticiaCategoria.General,
            tipo: NoticiaTipo.ActoInstitucional,
            autorUserId: "usr_01HXADMIN",
            publicada: true,
            ahora: BaseTime.AddDays(3),
            imagenUrl: "/images/noticias/acto-club.jpg",
            cta: new NoticiaCta(
                Texto: "Quiero unirme",
                Url: "/quiero-unirme",
                Externo: false)),

        Noticia.Crear(
            id: "not-borrador-005",
            titulo: "Borrador interno de pretemporada",
            resumen: "Publicación todavía en revisión interna.",
            contenido: "Este borrador no debe aparecer en listados ni detalles públicos mientras publicada=false.",
            categoria: NoticiaCategoria.Senior,
            tipo: NoticiaTipo.Noticia,
            autorUserId: "usr_01HXADMIN",
            publicada: false,
            ahora: BaseTime.AddDays(4),
            imagenUrl: null,
            cta: null)
    ];

    /// <summary>
    /// Solicitudes sintéticas de demostración (exclusivamente personas adultas ficticias, sin datos reales ni menores).
    /// </summary>
    public static IReadOnlyList<SolicitudContacto> SolicitudesIniciales()
    {
        var recibida = SolicitudContacto.Crear(
            id: "sol-001",
            nombreContacto: "Ana Pérez (ficticio)",
            email: "ana.ficticia@example.org",
            telefono: null,
            interes: SolicitudInteres.Base,
            aceptaAvisoPrivacidad: true,
            creadaEn: BaseTime.AddDays(7).AddHours(1));

        var enSeguimiento = SolicitudContacto.Crear(
            id: "sol-002",
            nombreContacto: "Carlos López (ficticio)",
            email: null,
            telefono: "+34 600 000 002",
            interes: SolicitudInteres.Senior,
            aceptaAvisoPrivacidad: true,
            creadaEn: BaseTime.AddDays(6));
        enSeguimiento.Transicionar(SolicitudContactoEstado.EnSeguimiento, "usr_01HXADMIN", BaseTime.AddDays(6).AddHours(3));

        return [recibida, enSeguimiento];
    }
}
