using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Api.Incidencias;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Integrations.Infraestructura;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace ComunicacionEquipaciones.ContractTests;

/// <summary>
/// Pruebas de contrato xUnit para POST /api/v1/equipaciones/incidencia (T049)
/// y PATCH /api/v1/equipaciones/incidencia/{id}/estado (T053).
/// Cubre los 5 tipos de incidencia, roles reportantes permitidos, validaciones, ámbito no autorizado,
/// invariante crítica FR-013 (Equipacion.estado no cambia) y transiciones de kit_staff con 409.
/// </summary>
public sealed class IncidenciasCreateTests
{
    private sealed class StubInfraestructuraClient(
        CallerResolutionResult callerResult,
        FamilyLinkValidationResult? familyLinkResult = null,
        ScopeValidationResult? coachScopeResult = null) : IInfraestructuraClient
    {
        public Task<CallerResolutionResult> ValidateContextAsync(HttpContext httpContext, CancellationToken cancellationToken = default) =>
            Task.FromResult(callerResult);

        public Task<FamilyLinkValidationResult> ValidateFamilyLinkAsync(
            string tutorUserId,
            string athleteUserId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(familyLinkResult ?? new FamilyLinkValidationResult(FamilyLinkValidationStatus.NotLinked));

        public Task<ScopeValidationResult> ValidateCoachScopeAsync(
            AvisoCallerContext caller,
            string athleteUserId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(coachScopeResult ?? new ScopeValidationResult(ScopeValidationStatus.Denied));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static DefaultHttpContext CreateHttpContext(string path)
    {
        var http = new DefaultHttpContext();
        http.Request.Path = path;
        return http;
    }

    [Theory]
    [InlineData("rotura", "normal")]
    [InlineData("desperfecto", "urgente")]
    [InlineData("perdida", "urgente")]
    [InlineData("talla_incorrecta", "normal")]
    [InlineData("otro", "normal")]
    public async Task CrearIncidencia_CincoTiposValidos_NaceAbiertaYNoModificaEstadoDeEquipacion(
        string tipo,
        string prioridad)
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var client = new StubInfraestructuraClient(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext(EquipacionFixtures.PlayerUnoUserId, ["player"], ["team_sub16"])));
        var now = new DateTimeOffset(2026, 12, 7, 19, 0, 0, TimeSpan.FromHours(1));
        var http = CreateHttpContext(IncidenciasCreateEndpoint.BaseRoute);

        var equipacionAntes = await repo.GetByIdAsync("eq-002");
        Assert.NotNull(equipacionAntes);
        var estadoAntes = equipacionAntes.Estado;

        var request = new CrearIncidenciaRequest(
            EquipacionId: "eq-002",
            UserIdDeportista: EquipacionFixtures.PlayerUnoUserId,
            Tipo: tipo,
            Descripcion: $"Incidencia de prueba de tipo {tipo}.",
            Prioridad: prioridad);

        var result = await IncidenciasCreateEndpoint.CrearIncidenciaAsync(
            http, request, client, repo, new FixedTimeProvider(now));

        var created = Assert.IsType<Created<IncidenciaMaterialResponse>>(result);
        Assert.NotNull(created.Value);
        Assert.Equal("abierta", created.Value.Estado);
        Assert.Equal(tipo, created.Value.Tipo);
        Assert.Equal(prioridad, created.Value.Prioridad);
        Assert.Equal(EquipacionFixtures.PlayerUnoUserId, created.Value.UserIdReportante);
        Assert.Equal(EquipacionFixtures.PlayerUnoUserId, created.Value.UserIdDeportista);
        Assert.Equal(now, created.Value.CreadaEn);
        Assert.Null(created.Value.ResueltaEn);

        // Invariante crítica FR-013: crear una incidencia NO cambia Equipacion.estado
        var equipacionDespues = await repo.GetByIdAsync("eq-002");
        Assert.Equal(estadoAntes, equipacionDespues!.Estado);
    }

    [Fact]
    public async Task CrearIncidencia_RolesPermitidos_TutorYCoachConAmbitoValidado_DerivaReportanteDesdeJwt()
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var now = new DateTimeOffset(2026, 12, 7, 19, 30, 0, TimeSpan.FromHours(1));
        var http = CreateHttpContext(IncidenciasCreateEndpoint.BaseRoute);

        // 1. Tutor con vínculo familiar validado por G1
        var tutorClient = new StubInfraestructuraClient(
            new CallerResolutionResult(
                CallerResolutionStatus.Authenticated,
                new AvisoCallerContext(EquipacionFixtures.TutorUnoUserId, ["tutor"], [])),
            familyLinkResult: new FamilyLinkValidationResult(FamilyLinkValidationStatus.Linked));

        var tutorResult = await IncidenciasCreateEndpoint.CrearIncidenciaAsync(
            http,
            new CrearIncidenciaRequest("eq-002", EquipacionFixtures.PlayerUnoUserId, "rotura", "Costura rasgada.", "normal"),
            tutorClient,
            repo,
            new FixedTimeProvider(now));

        var tutorCreated = Assert.IsType<Created<IncidenciaMaterialResponse>>(tutorResult);
        Assert.Equal(EquipacionFixtures.TutorUnoUserId, tutorCreated.Value!.UserIdReportante);
        Assert.Equal(EquipacionFixtures.PlayerUnoUserId, tutorCreated.Value.UserIdDeportista);
        Assert.Equal("abierta", tutorCreated.Value.Estado);

        // 2. Coach con ámbito deportivo validado por G2
        var coachClient = new StubInfraestructuraClient(
            new CallerResolutionResult(
                CallerResolutionStatus.Authenticated,
                new AvisoCallerContext("usr_01HXCOACHANA", ["coach"], ["team_sub16"])),
            coachScopeResult: new ScopeValidationResult(ScopeValidationStatus.Authorized));

        var coachResult = await IncidenciasCreateEndpoint.CrearIncidenciaAsync(
            http,
            new CrearIncidenciaRequest("eq-007", EquipacionFixtures.PlayerUnoUserId, "talla_incorrecta", "Talla pequeña para el deportista.", "urgente"),
            coachClient,
            repo,
            new FixedTimeProvider(now));

        var coachCreated = Assert.IsType<Created<IncidenciaMaterialResponse>>(coachResult);
        Assert.Equal("usr_01HXCOACHANA", coachCreated.Value!.UserIdReportante);
        Assert.Equal(EquipacionFixtures.PlayerUnoUserId, coachCreated.Value.UserIdDeportista);

        // Confirmar que ni eq-002 ni eq-007 han cambiado de estado
        Assert.Equal(EstadoEquipacion.Asignada, (await repo.GetByIdAsync("eq-002"))!.Estado);
        Assert.Equal(EstadoEquipacion.Asignada, (await repo.GetByIdAsync("eq-007"))!.Estado);
    }

    [Theory]
    [InlineData("kit_staff")]
    [InlineData("club_admin")]
    [InlineData("member")]
    [InlineData("communications_staff")]
    [InlineData("sponsor")]
    [InlineData("supporter")]
    public async Task CrearIncidencia_RolNoPermitido_Devuelve403(string rolNoPermitido)
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var client = new StubInfraestructuraClient(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_no_reporter", [rolNoPermitido], [])));
        var http = CreateHttpContext(IncidenciasCreateEndpoint.BaseRoute);

        var result = await IncidenciasCreateEndpoint.CrearIncidenciaAsync(
            http,
            new CrearIncidenciaRequest("eq-002", EquipacionFixtures.PlayerUnoUserId, "rotura", "Manga rota.", "normal"),
            client,
            repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, json.StatusCode);
        Assert.Equal("g4.permission.denied", json.Value!.Code);
    }

    [Fact]
    public async Task CrearIncidencia_DescripcionInvalidaOCamposFueraDeCatalogo_Devuelve400ConCamposAfectados()
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var client = new StubInfraestructuraClient(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext(EquipacionFixtures.PlayerUnoUserId, ["player"], [])));
        var http = CreateHttpContext(IncidenciasCreateEndpoint.BaseRoute);

        var result = await IncidenciasCreateEndpoint.CrearIncidenciaAsync(
            http,
            new CrearIncidenciaRequest("eq-002", EquipacionFixtures.PlayerUnoUserId, "tipo_inventado", "   ", "critica"),
            client,
            repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, json.StatusCode);
        Assert.Equal("g4.validation.invalid", json.Value!.Code);
        Assert.Contains("tipo", json.Value.Campos);
        Assert.Contains("prioridad", json.Value.Campos);
        Assert.Contains("descripcion", json.Value.Campos);
    }

    [Fact]
    public async Task CrearIncidencia_AmbitoNoAutorizadoOEquipacionAjena_Devuelve404SinAlterarEstado()
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var http = CreateHttpContext(IncidenciasCreateEndpoint.BaseRoute);

        // Jugador intenta reportar sobre deportista ajeno (eq-003 pertenece a usr_player_002)
        var playerClient = new StubInfraestructuraClient(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext(EquipacionFixtures.PlayerUnoUserId, ["player"], [])));

        var playerDenied = await IncidenciasCreateEndpoint.CrearIncidenciaAsync(
            http,
            new CrearIncidenciaRequest("eq-003", EquipacionFixtures.PlayerDosUserId, "rotura", "Dorsal despegado.", "normal"),
            playerClient,
            repo);

        var playerJson = Assert.IsType<JsonHttpResult<ApiError>>(playerDenied);
        Assert.Equal(StatusCodes.Status404NotFound, playerJson.StatusCode);
        Assert.Equal("g4.resource.not_found", playerJson.Value!.Code);

        // Tutor sin vínculo en G1 intenta reportar sobre deportista no vinculado
        var tutorClient = new StubInfraestructuraClient(
            new CallerResolutionResult(
                CallerResolutionStatus.Authenticated,
                new AvisoCallerContext(EquipacionFixtures.TutorUnoUserId, ["tutor"], [])),
            familyLinkResult: new FamilyLinkValidationResult(FamilyLinkValidationStatus.NotLinked));

        var tutorDenied = await IncidenciasCreateEndpoint.CrearIncidenciaAsync(
            http,
            new CrearIncidenciaRequest("eq-003", EquipacionFixtures.PlayerDosUserId, "desperfecto", "Mancha permanente.", "normal"),
            tutorClient,
            repo);

        var tutorJson = Assert.IsType<JsonHttpResult<ApiError>>(tutorDenied);
        Assert.Equal(StatusCodes.Status404NotFound, tutorJson.StatusCode);
        Assert.Equal("g4.resource.not_found", tutorJson.Value!.Code);

        // Jugador intenta reportar sobre una prenda que no le pertenece (eq-003 pertenece a PlayerDos)
        var wrongItem = await IncidenciasCreateEndpoint.CrearIncidenciaAsync(
            http,
            new CrearIncidenciaRequest("eq-003", EquipacionFixtures.PlayerUnoUserId, "rotura", "Intento sobre prenda ajena.", "normal"),
            playerClient,
            repo);

        var wrongItemJson = Assert.IsType<JsonHttpResult<ApiError>>(wrongItem);
        Assert.Equal(StatusCodes.Status404NotFound, wrongItemJson.StatusCode);
        Assert.Equal("g4.resource.not_found", wrongItemJson.Value!.Code);
    }

    [Fact]
    public async Task CrearIncidencia_SinSesionOG1Caido_Devuelve401Y503()
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var http = CreateHttpContext(IncidenciasCreateEndpoint.BaseRoute);
        var req = new CrearIncidenciaRequest("eq-002", EquipacionFixtures.PlayerUnoUserId, "rotura", "Costura rota.", "normal");

        var unauth = await IncidenciasCreateEndpoint.CrearIncidenciaAsync(
            http, req, new StubInfraestructuraClient(new CallerResolutionResult(CallerResolutionStatus.Unauthenticated)), repo);
        Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<JsonHttpResult<ApiError>>(unauth).StatusCode);

        var down = await IncidenciasCreateEndpoint.CrearIncidenciaAsync(
            http, req, new StubInfraestructuraClient(new CallerResolutionResult(CallerResolutionStatus.DependencyUnavailable)), repo);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, Assert.IsType<JsonHttpResult<ApiError>>(down).StatusCode);
    }

    [Fact]
    public async Task ActualizarEstadoIncidencia_KitStaff_AuditaActorYResueltaEn_YDevuelve409EnTransicionInvalida()
    {
        var repo = new InMemoryEquipacionRepository(
            EquipacionFixtures.CrearEquipaciones(),
            EquipacionFixtures.CrearHistorialInicial(),
            EquipacionFixtures.CrearIncidencias());
        var kitClient = new StubInfraestructuraClient(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext(EquipacionFixtures.KitStaffUserId, ["kit_staff"], [])));
        var t1 = new DateTimeOffset(2026, 12, 7, 20, 0, 0, TimeSpan.FromHours(1));
        var t2 = t1.AddHours(2);
        var http = CreateHttpContext($"{IncidenciasCreateEndpoint.BaseRoute}/inc-001/estado");

        // abierta -> en_revision
        var r1 = await IncidenciasStateEndpoint.ActualizarEstadoIncidenciaAsync(
            http, "inc-001", new ActualizarEstadoIncidenciaRequest("en_revision"), kitClient, repo, new FixedTimeProvider(t1));
        var ok1 = Assert.IsType<Ok<IncidenciaMaterialResponse>>(r1);
        Assert.Equal("en_revision", ok1.Value!.Estado);
        Assert.Null(ok1.Value.ResueltaEn);
        Assert.Equal(EquipacionFixtures.KitStaffUserId, ok1.Value.ActualizadaPorUserId);
        Assert.Equal(t1, ok1.Value.ActualizadaEn);

        // en_revision -> resuelta
        var r2 = await IncidenciasStateEndpoint.ActualizarEstadoIncidenciaAsync(
            http, "inc-001", new ActualizarEstadoIncidenciaRequest("resuelta"), kitClient, repo, new FixedTimeProvider(t2));
        var ok2 = Assert.IsType<Ok<IncidenciaMaterialResponse>>(r2);
        Assert.Equal("resuelta", ok2.Value!.Estado);
        Assert.Equal(t2, ok2.Value.ResueltaEn);
        Assert.Equal(EquipacionFixtures.KitStaffUserId, ok2.Value.ActualizadaPorUserId);

        // Transición inválida desde resuelta -> rechazada => 409 g4.state.conflict
        var r3 = await IncidenciasStateEndpoint.ActualizarEstadoIncidenciaAsync(
            http, "inc-001", new ActualizarEstadoIncidenciaRequest("rechazada"), kitClient, repo, new FixedTimeProvider(t2.AddHours(1)));
        var conflict = Assert.IsType<JsonHttpResult<ApiError>>(r3);
        Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
        Assert.Equal("g4.state.conflict", conflict.Value!.Code);

        // Rol no kit_staff => 403
        var playerClient = new StubInfraestructuraClient(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext(EquipacionFixtures.PlayerUnoUserId, ["player"], [])));
        var forbidden = await IncidenciasStateEndpoint.ActualizarEstadoIncidenciaAsync(
            http, "inc-001", new ActualizarEstadoIncidenciaRequest("en_revision"), playerClient, repo);
        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<JsonHttpResult<ApiError>>(forbidden).StatusCode);
    }
}
