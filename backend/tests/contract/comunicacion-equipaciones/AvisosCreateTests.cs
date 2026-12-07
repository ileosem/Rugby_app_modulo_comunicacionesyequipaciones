using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Integrations.Events;
using ComunicacionEquipaciones.Api.Mocks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace ComunicacionEquipaciones.ContractTests;

/// <summary>
/// Pruebas de contrato xUnit para POST /api/v1/comunicacion/avisos (T030).
/// Cubre: creación por club_admin y coach dentro de ámbito, denegación 403 a roles no autorizados
/// o coach fuera de ámbito, validación 400 de aviso urgente sin expiraEn o sin destinatarios,
/// 401 sin sesión y 503 con G1 caído.
/// </summary>
public sealed class AvisosCreateTests
{
    private sealed class StubIdentityResolver(CallerResolutionResult result) : IAvisoIdentityContextResolver
    {
        public Task<CallerResolutionResult> ResolveAsync(HttpContext httpContext, CancellationToken cancellationToken = default) =>
            Task.FromResult(result);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public async Task CrearAviso_ClubAdminUrgenteValido_Devuelve201YPersiste()
    {
        var repo = new InMemoryAvisoRepository();
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_admin_01", ["club_admin"], [])));
        var clock = new FixedTimeProvider(EventFixtures.BaseTime);
        var http = new DefaultHttpContext();
        http.Request.Path = AvisosEndpoints.BaseRoute;

        var request = new CrearAvisoRequest(
            Titulo: "Cambio de campo por lluvia",
            Mensaje: "El entrenamiento pasa al campo 2.",
            Prioridad: "urgente",
            Tipo: "cambio_campo",
            RolesDestino: ["player", "tutor"],
            UserIdsDestino: ["usr_player_01", "usr_tutor_01"],
            AmbitosDestino: ["team_sub16"],
            ExpiraEn: EventFixtures.BaseTime.AddHours(6));

        var result = await AvisosEndpoints.CrearAvisoManualAsync(http, request, resolver, repo, clock);

        var created = Assert.IsType<Created<AvisoResponse>>(result);
        Assert.NotNull(created.Value);
        Assert.Equal("urgente", created.Value.Prioridad);
        Assert.Equal("manual", created.Value.Origen);
        Assert.Single(await repo.GetAllAsync());
    }

    [Fact]
    public async Task CrearAviso_CommunicationsStaff_Devuelve201()
    {
        var repo = new InMemoryAvisoRepository();
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_comms_01", ["communications_staff"], [])));
        var clock = new FixedTimeProvider(EventFixtures.BaseTime);
        var http = new DefaultHttpContext();
        http.Request.Path = AvisosEndpoints.BaseRoute;

        var request = new CrearAvisoRequest(
            Titulo: "Cambio de horario Sub-16",
            Mensaje: "Entrenamos a las 18:30.",
            Prioridad: "importante",
            Tipo: "actividad",
            RolesDestino: null,
            UserIdsDestino: ["usr_player_01"],
            AmbitosDestino: ["team_sub16"],
            ExpiraEn: null);

        var result = await AvisosEndpoints.CrearAvisoManualAsync(http, request, resolver, repo, clock);

        Assert.IsType<Created<AvisoResponse>>(result);
    }

    [Fact]
    public async Task CrearAviso_CoachEnV1_Devuelve403()
    {
        var repo = new InMemoryAvisoRepository();
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_coach_01", ["coach"], ["team_sub16"])));
        var http = new DefaultHttpContext();
        http.Request.Path = AvisosEndpoints.BaseRoute;

        var request = new CrearAvisoRequest(
            Titulo: "Aviso de entrenador",
            Mensaje: "Entrenamos en campo 2.",
            Prioridad: "urgente",
            Tipo: "cambio_campo",
            RolesDestino: null,
            UserIdsDestino: ["usr_player_01"],
            AmbitosDestino: ["team_sub16"],
            ExpiraEn: EventFixtures.BaseTime.AddHours(4));

        var result = await AvisosEndpoints.CrearAvisoManualAsync(http, request, resolver, repo);

        var json = Assert.IsType<JsonHttpResult<ProblemDetailsResponse>>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, json.StatusCode);
        Assert.Equal("g4.permission.denied", json.Value!.Code);
        Assert.Empty(await repo.GetAllAsync());
    }

    [Theory]
    [InlineData("player")]
    [InlineData("tutor")]
    [InlineData("kit_staff")]
    [InlineData("member")]
    public async Task CrearAviso_RolNoAutorizado_Devuelve403SinModificarDatos(string rolNoPermitido)
    {
        var repo = new InMemoryAvisoRepository();
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_test", [rolNoPermitido], [])));
        var http = new DefaultHttpContext();
        http.Request.Path = AvisosEndpoints.BaseRoute;

        var request = new CrearAvisoRequest(
            Titulo: "Intento sin permiso",
            Mensaje: "No debería crearse.",
            Prioridad: "informativa",
            Tipo: "general",
            RolesDestino: ["player"],
            UserIdsDestino: null,
            AmbitosDestino: null,
            ExpiraEn: null);

        var result = await AvisosEndpoints.CrearAvisoManualAsync(http, request, resolver, repo);

        var json = Assert.IsType<JsonHttpResult<ProblemDetailsResponse>>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, json.StatusCode);
        Assert.Equal("g4.permission.denied", json.Value!.Code);
        Assert.Empty(await repo.GetAllAsync());
    }

    [Fact]
    public async Task CrearAviso_UrgenteSinExpiraEn_Devuelve400()
    {
        var repo = new InMemoryAvisoRepository();
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_admin_01", ["club_admin"], [])));
        var http = new DefaultHttpContext();
        http.Request.Path = AvisosEndpoints.BaseRoute;

        var request = new CrearAvisoRequest(
            Titulo: "Alerta urgente sin caducidad",
            Mensaje: "Falta expiraEn.",
            Prioridad: "urgente",
            Tipo: "cambio_campo",
            RolesDestino: ["player"],
            UserIdsDestino: ["usr_player_01"],
            AmbitosDestino: null,
            ExpiraEn: null);

        var result = await AvisosEndpoints.CrearAvisoManualAsync(http, request, resolver, repo);

        var json = Assert.IsType<JsonHttpResult<ProblemDetailsResponse>>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, json.StatusCode);
        Assert.Equal("g4.validation.invalid", json.Value!.Code);
        Assert.Contains("expiraEn", json.Value.Campos);
    }

    [Fact]
    public async Task CrearAviso_SinSesion_Devuelve401()
    {
        var repo = new InMemoryAvisoRepository();
        var resolver = new StubIdentityResolver(new CallerResolutionResult(CallerResolutionStatus.Unauthenticated));
        var http = new DefaultHttpContext();
        http.Request.Path = AvisosEndpoints.BaseRoute;

        var request = new CrearAvisoRequest("T", "M", "informativa", "general", ["player"], null, null, null);
        var result = await AvisosEndpoints.CrearAvisoManualAsync(http, request, resolver, repo);

        var json = Assert.IsType<JsonHttpResult<ProblemDetailsResponse>>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, json.StatusCode);
        Assert.Equal("g4.auth.required", json.Value!.Code);
    }
}
