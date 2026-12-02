using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Api.SolicitudesContacto;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace ComunicacionEquipaciones.ContractTests;

/// <summary>
/// Pruebas de contrato xUnit para GET y PATCH /api/v1/comunicacion/solicitudes-contacto (T057).
/// Cubre acceso exclusivo de club_admin / communications_staff, privacidad frente a otros roles (401/403),
/// auditoría de actor y fecha en transiciones recibida → en_seguimiento → cerrada, y 409 en transiciones inválidas.
/// </summary>
public sealed class SolicitudContactoAdminTests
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
    public async Task ListarSolicitudes_ClubAdmin_DevuelveListadoPaginado()
    {
        var repo = new InMemorySolicitudContactoRepository(NoticiasAndContactFixtures.SolicitudesIniciales());
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_01HXADMIN", ["club_admin"], [])));
        var http = new DefaultHttpContext();
        http.Request.Path = SolicitudContactoEndpoints.BaseRoute;

        var result = await SolicitudContactoReadEndpoint.ListarSolicitudesContactoAsync(http, resolver, repo);

        var ok = Assert.IsType<Ok<PaginatedSolicitudesResponse>>(result);
        Assert.Equal(2, ok.Value!.Total);
        Assert.Equal(2, ok.Value.Items.Count);
    }

    [Theory]
    [InlineData("player")]
    [InlineData("tutor")]
    [InlineData("coach")]
    [InlineData("kit_staff")]
    [InlineData("member")]
    public async Task ListarSolicitudes_RolNoAutorizado_Devuelve403SinDatosPersonales(string rolNoPermitido)
    {
        var repo = new InMemorySolicitudContactoRepository(NoticiasAndContactFixtures.SolicitudesIniciales());
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_test", [rolNoPermitido], [])));
        var http = new DefaultHttpContext();
        http.Request.Path = SolicitudContactoEndpoints.BaseRoute;

        var result = await SolicitudContactoReadEndpoint.ListarSolicitudesContactoAsync(http, resolver, repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, json.StatusCode);
        Assert.Equal("g4.permission.denied", json.Value!.Code);
        Assert.DoesNotContain("ana.ficticia@example.org", json.Value.Detail);
    }

    [Fact]
    public async Task ListarSolicitudes_SinSesionYG1Caido_Devuelve401Y503()
    {
        var repo = new InMemorySolicitudContactoRepository(NoticiasAndContactFixtures.SolicitudesIniciales());
        var http = new DefaultHttpContext();
        http.Request.Path = SolicitudContactoEndpoints.BaseRoute;

        var unauth = await SolicitudContactoReadEndpoint.ListarSolicitudesContactoAsync(
            http,
            new StubIdentityResolver(new CallerResolutionResult(CallerResolutionStatus.Unauthenticated)),
            repo);
        var unauthJson = Assert.IsType<JsonHttpResult<ApiError>>(unauth);
        Assert.Equal(StatusCodes.Status401Unauthorized, unauthJson.StatusCode);

        var down = await SolicitudContactoReadEndpoint.ListarSolicitudesContactoAsync(
            http,
            new StubIdentityResolver(new CallerResolutionResult(CallerResolutionStatus.DependencyUnavailable)),
            repo);
        var downJson = Assert.IsType<JsonHttpResult<ApiError>>(down);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, downJson.StatusCode);
    }

    [Fact]
    public async Task ActualizarEstado_SecuenciaValida_RegistraActorYFecha()
    {
        var repo = new InMemorySolicitudContactoRepository(NoticiasAndContactFixtures.SolicitudesIniciales());
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_01HXADMIN", ["club_admin"], [])));
        var t1 = NoticiasAndContactFixtures.BaseTime.AddDays(8);
        var t2 = NoticiasAndContactFixtures.BaseTime.AddDays(9);
        var http = new DefaultHttpContext();
        http.Request.Path = $"{SolicitudContactoEndpoints.BaseRoute}/sol-001/estado";

        // recibida -> en_seguimiento
        var r1 = await SolicitudContactoStateEndpoint.ActualizarEstadoSolicitudAsync(
            http, "sol-001", new ActualizarEstadoSolicitudRequest("en_seguimiento"), resolver, repo, new FixedTimeProvider(t1));

        var ok1 = Assert.IsType<Ok<SolicitudContactoResponse>>(r1);
        Assert.Equal("en_seguimiento", ok1.Value!.Estado);
        Assert.Equal("usr_01HXADMIN", ok1.Value.ActualizadaPorUserId);
        Assert.Equal(t1, ok1.Value.ActualizadaEn);

        // en_seguimiento -> cerrada
        var r2 = await SolicitudContactoStateEndpoint.ActualizarEstadoSolicitudAsync(
            http, "sol-001", new ActualizarEstadoSolicitudRequest("cerrada"), resolver, repo, new FixedTimeProvider(t2));

        var ok2 = Assert.IsType<Ok<SolicitudContactoResponse>>(r2);
        Assert.Equal("cerrada", ok2.Value!.Estado);
        Assert.Equal("usr_01HXADMIN", ok2.Value.ActualizadaPorUserId);
        Assert.Equal(t2, ok2.Value.ActualizadaEn);
    }

    [Fact]
    public async Task ActualizarEstado_TransicionInvalidaSaltoORetroceso_Devuelve409()
    {
        var repo = new InMemorySolicitudContactoRepository(NoticiasAndContactFixtures.SolicitudesIniciales());
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_01HXADMIN", ["club_admin"], [])));
        var http = new DefaultHttpContext();
        http.Request.Path = $"{SolicitudContactoEndpoints.BaseRoute}/sol-001/estado";

        // Salto inválido: recibida -> cerrada
        var salto = await SolicitudContactoStateEndpoint.ActualizarEstadoSolicitudAsync(
            http, "sol-001", new ActualizarEstadoSolicitudRequest("cerrada"), resolver, repo);

        var saltoJson = Assert.IsType<JsonHttpResult<ApiError>>(salto);
        Assert.Equal(StatusCodes.Status409Conflict, saltoJson.StatusCode);
        Assert.Equal("g4.state.conflict", saltoJson.Value!.Code);

        // Retroceso inválido: en_seguimiento -> recibida (sol-002 ya está en_seguimiento)
        var retroceso = await SolicitudContactoStateEndpoint.ActualizarEstadoSolicitudAsync(
            http, "sol-002", new ActualizarEstadoSolicitudRequest("recibida"), resolver, repo);

        var retrocesoJson = Assert.IsType<JsonHttpResult<ApiError>>(retroceso);
        Assert.Equal(StatusCodes.Status409Conflict, retrocesoJson.StatusCode);
        Assert.Equal("g4.state.conflict", retrocesoJson.Value!.Code);
    }

    [Fact]
    public async Task ActualizarEstado_InexistenteOEstadoFueraDeCatalogo_Devuelve404Y400()
    {
        var repo = new InMemorySolicitudContactoRepository(NoticiasAndContactFixtures.SolicitudesIniciales());
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_01HXADMIN", ["club_admin"], [])));
        var http = new DefaultHttpContext();
        http.Request.Path = $"{SolicitudContactoEndpoints.BaseRoute}/sol-inexistente/estado";

        var notFound = await SolicitudContactoStateEndpoint.ActualizarEstadoSolicitudAsync(
            http, "sol-inexistente", new ActualizarEstadoSolicitudRequest("en_seguimiento"), resolver, repo);
        var notFoundJson = Assert.IsType<JsonHttpResult<ApiError>>(notFound);
        Assert.Equal(StatusCodes.Status404NotFound, notFoundJson.StatusCode);
        Assert.Equal("g4.resource.not_found", notFoundJson.Value!.Code);

        var bad = await SolicitudContactoStateEndpoint.ActualizarEstadoSolicitudAsync(
            http, "sol-001", new ActualizarEstadoSolicitudRequest("archivada"), resolver, repo);
        var badJson = Assert.IsType<JsonHttpResult<ApiError>>(bad);
        Assert.Equal(StatusCodes.Status400BadRequest, badJson.StatusCode);
        Assert.Equal("g4.validation.invalid", badJson.Value!.Code);
        Assert.Contains("estado", badJson.Value.Campos);
    }
}
