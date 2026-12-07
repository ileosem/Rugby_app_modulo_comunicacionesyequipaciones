using System.Text.Json;
using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Api.V1.Equipaciones;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Integrations.Infraestructura;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ComunicacionEquipaciones.ContractTests;

/// <summary>
/// Pruebas de contrato xUnit para GET /api/v1/equipaciones/{userId} (T039)
/// y PATCH /api/v1/equipaciones/{id}/estado (T046).
/// Cubre: usuario propio, tutor/familia validado en G1, roles con ámbito (kit_staff, club_admin, coach),
/// ocultación/rechazo de recursos no autorizados, transiciones y persistencia atómica de historial.
/// </summary>
public sealed class EquipacionesReadTests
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

    [Fact]
    public async Task ObtenerEquipaciones_UsuarioPropio_DevuelveSoloCamposG4YUserIdOpaco()
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var client = new StubInfraestructuraClient(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext(EquipacionFixtures.PlayerUnoUserId, ["player"], ["team_sub16"])));
        var http = CreateHttpContext($"{EquipacionesReadEndpoint.BaseRoute}/{EquipacionFixtures.PlayerUnoUserId}");

        var result = await EquipacionesReadEndpoint.ObtenerEquipacionesPorUsuarioAsync(
            http, EquipacionFixtures.PlayerUnoUserId, client, repo);

        var ok = Assert.IsType<Ok<EquipacionesListResponse>>(result);
        Assert.NotNull(ok.Value);
        Assert.Equal(2, ok.Value.Items.Count);
        Assert.All(ok.Value.Items, item =>
        {
            Assert.Equal(EquipacionFixtures.PlayerUnoUserId, item.UserId);
            Assert.Equal("asignada", item.Estado);
            Assert.NotNull(item.AsignadaEn);
        });

        // Verificar que la serialización JSON no incluye campos de G2 ni datos personales de G1
        var json = JsonSerializer.Serialize(ok.Value);
        Assert.DoesNotContain("deportistaId", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("nombre", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("equipo", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("email", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerEquipaciones_TutorConVinculoValidadoEnG1_DevuelveEquipacionesDelMenor()
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var client = new StubInfraestructuraClient(
            callerResult: new CallerResolutionResult(
                CallerResolutionStatus.Authenticated,
                new AvisoCallerContext(EquipacionFixtures.TutorUnoUserId, ["tutor"], [])),
            familyLinkResult: new FamilyLinkValidationResult(FamilyLinkValidationStatus.Linked));
        var http = CreateHttpContext($"{EquipacionesReadEndpoint.BaseRoute}/{EquipacionFixtures.PlayerUnoUserId}");

        var result = await EquipacionesReadEndpoint.ObtenerEquipacionesPorUsuarioAsync(
            http, EquipacionFixtures.PlayerUnoUserId, client, repo);

        var ok = Assert.IsType<Ok<EquipacionesListResponse>>(result);
        Assert.Equal(2, ok.Value!.Items.Count);
        Assert.All(ok.Value.Items, e => Assert.Equal(EquipacionFixtures.PlayerUnoUserId, e.UserId));
    }

    [Fact]
    public async Task ObtenerEquipaciones_TutorSinVinculoEnG1_OcultaRecursoCon404()
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var client = new StubInfraestructuraClient(
            callerResult: new CallerResolutionResult(
                CallerResolutionStatus.Authenticated,
                new AvisoCallerContext(EquipacionFixtures.TutorUnoUserId, ["tutor"], [])),
            familyLinkResult: new FamilyLinkValidationResult(FamilyLinkValidationStatus.NotLinked));
        var http = CreateHttpContext($"{EquipacionesReadEndpoint.BaseRoute}/{EquipacionFixtures.PlayerDosUserId}");

        var result = await EquipacionesReadEndpoint.ObtenerEquipacionesPorUsuarioAsync(
            http, EquipacionFixtures.PlayerDosUserId, client, repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status404NotFound, json.StatusCode);
        Assert.Equal("application/problem+json", json.ContentType);
        Assert.Equal("g4.resource.not_found", json.Value!.Code);
    }

    [Theory]
    [InlineData("kit_staff")]
    [InlineData("club_admin")]
    public async Task ObtenerEquipaciones_RolConAmbitoGlobal_PermiteConsultarTerceros(string rol)
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var client = new StubInfraestructuraClient(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_staff_001", [rol], [])));
        var http = CreateHttpContext($"{EquipacionesReadEndpoint.BaseRoute}/{EquipacionFixtures.PlayerUnoUserId}");

        var result = await EquipacionesReadEndpoint.ObtenerEquipacionesPorUsuarioAsync(
            http, EquipacionFixtures.PlayerUnoUserId, client, repo);

        var ok = Assert.IsType<Ok<EquipacionesListResponse>>(result);
        Assert.Equal(2, ok.Value!.Items.Count);
    }

    [Fact]
    public async Task ObtenerEquipaciones_CoachConAmbitoValidadoYFueraDeAmbito_Devuelve200Y404()
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var coachCtx = new AvisoCallerContext("usr_01HXCOACHANA", ["coach"], ["team_sub16"]);
        var http = CreateHttpContext($"{EquipacionesReadEndpoint.BaseRoute}/{EquipacionFixtures.PlayerUnoUserId}");

        var inScopeClient = new StubInfraestructuraClient(
            new CallerResolutionResult(CallerResolutionStatus.Authenticated, coachCtx),
            coachScopeResult: new ScopeValidationResult(ScopeValidationStatus.Authorized));

        var okResult = await EquipacionesReadEndpoint.ObtenerEquipacionesPorUsuarioAsync(
            http, EquipacionFixtures.PlayerUnoUserId, inScopeClient, repo);
        var ok = Assert.IsType<Ok<EquipacionesListResponse>>(okResult);
        Assert.Equal(2, ok.Value!.Items.Count);

        var outOfScopeClient = new StubInfraestructuraClient(
            new CallerResolutionResult(CallerResolutionStatus.Authenticated, coachCtx),
            coachScopeResult: new ScopeValidationResult(ScopeValidationStatus.Denied));

        var hiddenResult = await EquipacionesReadEndpoint.ObtenerEquipacionesPorUsuarioAsync(
            http, EquipacionFixtures.PlayerDosUserId, outOfScopeClient, repo);
        var hidden = Assert.IsType<JsonHttpResult<ApiError>>(hiddenResult);
        Assert.Equal(StatusCodes.Status404NotFound, hidden.StatusCode);
        Assert.Equal("g4.resource.not_found", hidden.Value!.Code);
    }

    [Fact]
    public async Task ObtenerEquipaciones_JugadorConsultandoOtroUsuario_OcultaRecursoCon404()
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var client = new StubInfraestructuraClient(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext(EquipacionFixtures.PlayerUnoUserId, ["player"], ["team_sub16"])));
        var http = CreateHttpContext($"{EquipacionesReadEndpoint.BaseRoute}/{EquipacionFixtures.PlayerDosUserId}");

        var result = await EquipacionesReadEndpoint.ObtenerEquipacionesPorUsuarioAsync(
            http, EquipacionFixtures.PlayerDosUserId, client, repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status404NotFound, json.StatusCode);
        Assert.Equal("g4.resource.not_found", json.Value!.Code);
    }

    [Theory]
    [InlineData("member")]
    [InlineData("sponsor")]
    [InlineData("supporter")]
    [InlineData("communications_staff")]
    public async Task ObtenerEquipaciones_RolSinPermisoDeEquipaciones_Devuelve403(string rolSinPermiso)
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var client = new StubInfraestructuraClient(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_other_001", [rolSinPermiso], [])));
        var http = CreateHttpContext($"{EquipacionesReadEndpoint.BaseRoute}/{EquipacionFixtures.PlayerUnoUserId}");

        var result = await EquipacionesReadEndpoint.ObtenerEquipacionesPorUsuarioAsync(
            http, EquipacionFixtures.PlayerUnoUserId, client, repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, json.StatusCode);
        Assert.Equal("g4.permission.denied", json.Value!.Code);
    }

    [Fact]
    public async Task ObtenerEquipaciones_SinSesion_G1Caido_YUserIdInvalido_Devuelve401_503_400()
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var http = CreateHttpContext($"{EquipacionesReadEndpoint.BaseRoute}/{EquipacionFixtures.PlayerUnoUserId}");

        var unauth = await EquipacionesReadEndpoint.ObtenerEquipacionesPorUsuarioAsync(
            http,
            EquipacionFixtures.PlayerUnoUserId,
            new StubInfraestructuraClient(new CallerResolutionResult(CallerResolutionStatus.Unauthenticated)),
            repo);
        var unauthJson = Assert.IsType<JsonHttpResult<ApiError>>(unauth);
        Assert.Equal(StatusCodes.Status401Unauthorized, unauthJson.StatusCode);
        Assert.Equal("g4.auth.required", unauthJson.Value!.Code);

        var g1Down = await EquipacionesReadEndpoint.ObtenerEquipacionesPorUsuarioAsync(
            http,
            EquipacionFixtures.PlayerUnoUserId,
            new StubInfraestructuraClient(new CallerResolutionResult(CallerResolutionStatus.DependencyUnavailable)),
            repo);
        var g1DownJson = Assert.IsType<JsonHttpResult<ApiError>>(g1Down);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, g1DownJson.StatusCode);
        Assert.Equal("g4.dependency.unavailable", g1DownJson.Value!.Code);

        var g1FamilyDown = await EquipacionesReadEndpoint.ObtenerEquipacionesPorUsuarioAsync(
            http,
            EquipacionFixtures.PlayerUnoUserId,
            new StubInfraestructuraClient(
                new CallerResolutionResult(
                    CallerResolutionStatus.Authenticated,
                    new AvisoCallerContext(EquipacionFixtures.TutorUnoUserId, ["tutor"], [])),
                familyLinkResult: new FamilyLinkValidationResult(FamilyLinkValidationStatus.DependencyUnavailable)),
            repo);
        var g1FamilyDownJson = Assert.IsType<JsonHttpResult<ApiError>>(g1FamilyDown);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, g1FamilyDownJson.StatusCode);
        Assert.Equal("g4.dependency.unavailable", g1FamilyDownJson.Value!.Code);

        var badUserId = await EquipacionesReadEndpoint.ObtenerEquipacionesPorUsuarioAsync(
            http,
            "dep-g2-invalid",
            new StubInfraestructuraClient(new CallerResolutionResult(
                CallerResolutionStatus.Authenticated,
                new AvisoCallerContext(EquipacionFixtures.KitStaffUserId, ["kit_staff"], []))),
            repo);
        var badJson = Assert.IsType<JsonHttpResult<ApiError>>(badUserId);
        Assert.Equal(StatusCodes.Status400BadRequest, badJson.StatusCode);
        Assert.Equal("g4.validation.invalid", badJson.Value!.Code);
        Assert.Contains("userId", badJson.Value.Campos);
    }

    [Fact]
    public async Task ActualizarEstadoEquipacion_KitStaff_PersisteCambioEHistorialAtomicamenteEnEfCore()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ComunicacionEquipacionesDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new ComunicacionEquipacionesDbContext(options);
        await db.Database.EnsureCreatedAsync();
        db.Equipaciones.AddRange(EquipacionFixtures.CrearEquipaciones());
        await db.SaveChangesAsync();

        var repo = new EfEquipacionRepository(db);
        var client = new StubInfraestructuraClient(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext(EquipacionFixtures.KitStaffUserId, ["kit_staff"], [])));
        var now = new DateTimeOffset(2026, 12, 7, 18, 0, 0, TimeSpan.FromHours(1));
        var http = CreateHttpContext($"{EquipacionesReadEndpoint.BaseRoute}/eq-001/estado");

        // eq-001 es reutilizable en estado limpia_lista -> asignada a usr_player_002
        var result = await EquipacionesStateEndpoint.ActualizarEstadoEquipacionAsync(
            http,
            "eq-001",
            new ActualizarEstadoEquipacionRequest("asignada", EquipacionFixtures.PlayerDosUserId),
            client,
            repo,
            new FixedTimeProvider(now));

        var ok = Assert.IsType<Ok<EquipacionResponse>>(result);
        Assert.Equal("asignada", ok.Value!.Estado);
        Assert.Equal(EquipacionFixtures.PlayerDosUserId, ok.Value.UserId);
        Assert.Equal(EquipacionFixtures.KitStaffUserId, ok.Value.ActualizadaPorUserId);
        Assert.Equal(now, ok.Value.AsignadaEn);

        var historial = await repo.GetHistorialByEquipacionIdAsync("eq-001");
        Assert.Single(historial);
        Assert.Equal(AccionHistorialEquipacion.Asignada, historial[0].Accion);
        Assert.Equal(EstadoEquipacion.LimpiaLista, historial[0].EstadoAnterior);
        Assert.Equal(EstadoEquipacion.Asignada, historial[0].EstadoNuevo);
        Assert.Equal(EquipacionFixtures.KitStaffUserId, historial[0].ActorUserId);
        Assert.Equal(EquipacionFixtures.PlayerDosUserId, historial[0].UserId);
        Assert.Equal(now, historial[0].CreadaEn);
    }

    [Theory]
    [InlineData("pendiente_lavar")]
    [InlineData("en_lavado")]
    [InlineData("limpia_lista")]
    [InlineData("pendiente_devolucion")]
    public async Task ActualizarEstadoEquipacion_NoReutilizableEnEstadosDeLavado_Devuelve409(string estadoLavado)
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var client = new StubInfraestructuraClient(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext(EquipacionFixtures.KitStaffUserId, ["kit_staff"], [])));
        var http = CreateHttpContext($"{EquipacionesReadEndpoint.BaseRoute}/eq-007/estado");

        // eq-007 es prenda personal (reutilizable=false)
        var result = await EquipacionesStateEndpoint.ActualizarEstadoEquipacionAsync(
            http,
            "eq-007",
            new ActualizarEstadoEquipacionRequest(estadoLavado),
            client,
            repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status409Conflict, json.StatusCode);
        Assert.Equal("g4.state.conflict", json.Value!.Code);
        Assert.Empty(await repo.GetHistorialByEquipacionIdAsync("eq-007"));
    }

    [Theory]
    [InlineData("player")]
    [InlineData("tutor")]
    [InlineData("coach")]
    [InlineData("club_admin")]
    [InlineData("member")]
    public async Task ActualizarEstadoEquipacion_RolDistintoDeKitStaff_Devuelve403(string rolNoPermitido)
    {
        var repo = new InMemoryEquipacionRepository(EquipacionFixtures.CrearEquipaciones());
        var client = new StubInfraestructuraClient(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_no_kit", [rolNoPermitido], [])));
        var http = CreateHttpContext($"{EquipacionesReadEndpoint.BaseRoute}/eq-001/estado");

        var result = await EquipacionesStateEndpoint.ActualizarEstadoEquipacionAsync(
            http,
            "eq-001",
            new ActualizarEstadoEquipacionRequest("asignada", EquipacionFixtures.PlayerUnoUserId),
            client,
            repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, json.StatusCode);
        Assert.Equal("g4.permission.denied", json.Value!.Code);
    }
}
