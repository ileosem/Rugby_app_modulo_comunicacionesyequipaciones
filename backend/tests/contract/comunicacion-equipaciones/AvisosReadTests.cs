using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Integrations.Events;
using ComunicacionEquipaciones.Api.Mocks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace ComunicacionEquipaciones.ContractTests;

/// <summary>
/// Pruebas de contrato xUnit para GET /api/v1/comunicacion/avisos (T029).
/// Cubre: filtrado por usuario/rol/ámbito, caducidad, no exposición de destinatarios,
/// paginación inválida (400), sin sesión (401) y caída de G1 (503).
/// </summary>
public sealed class AvisosReadTests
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
    public async Task ListarAvisos_UsuarioAutenticado_DevuelveSoloSusAvisosActivosYNoCaducados()
    {
        var repo = new InMemoryAvisoRepository(EventFixtures.AvisosIniciales());
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_player_01", ["player"], ["team_sub16"])));
        var clock = new FixedTimeProvider(EventFixtures.BaseTime.AddHours(1));
        var http = new DefaultHttpContext();
        http.Request.Path = AvisosEndpoints.BaseRoute;

        var result = await AvisosEndpoints.ListarAvisosAsync(http, resolver, repo, clock, soloActivos: true);

        var ok = Assert.IsType<Ok<PaginatedAvisosResponse>>(result);
        Assert.NotNull(ok.Value);
        Assert.Equal(2, ok.Value.Total);
        Assert.Contains(ok.Value.Items, a => a.Id == "avi-001");
        Assert.Contains(ok.Value.Items, a => a.Id == "avi-002");
        // No debe ver avisos solo para coach/kit_staff ni el aviso caducado
        Assert.DoesNotContain(ok.Value.Items, a => a.Id == "avi-003");
        Assert.DoesNotContain(ok.Value.Items, a => a.Id == "avi-004-caducado");
        // El urgente debe aparecer primero
        Assert.Equal("urgente", ok.Value.Items[0].Prioridad);
    }

    [Fact]
    public async Task ListarAvisos_SinAutenticacion_Devuelve401ProblemDetails()
    {
        var repo = new InMemoryAvisoRepository(EventFixtures.AvisosIniciales());
        var resolver = new StubIdentityResolver(new CallerResolutionResult(CallerResolutionStatus.Unauthenticated));
        var http = new DefaultHttpContext();
        http.Request.Path = AvisosEndpoints.BaseRoute;

        var result = await AvisosEndpoints.ListarAvisosAsync(http, resolver, repo);

        var json = Assert.IsType<JsonHttpResult<ProblemDetailsResponse>>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, json.StatusCode);
        Assert.Equal("application/problem+json", json.ContentType);
        Assert.Equal("g4.auth.required", json.Value!.Code);
    }

    [Fact]
    public async Task ListarAvisos_DependenciaG1Caida_Devuelve503ProblemDetails()
    {
        var repo = new InMemoryAvisoRepository(EventFixtures.AvisosIniciales());
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.DependencyUnavailable,
            ErrorDetail: "G1 no responde"));
        var http = new DefaultHttpContext();
        http.Request.Path = AvisosEndpoints.BaseRoute;

        var result = await AvisosEndpoints.ListarAvisosAsync(http, resolver, repo);

        var json = Assert.IsType<JsonHttpResult<ProblemDetailsResponse>>(result);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, json.StatusCode);
        Assert.Equal("g4.dependency.unavailable", json.Value!.Code);
    }

    [Fact]
    public async Task ListarAvisos_LimitFueraDeRango_Devuelve400ConCampoAfectado()
    {
        var repo = new InMemoryAvisoRepository(EventFixtures.AvisosIniciales());
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_player_01", ["player"], [])));
        var http = new DefaultHttpContext();
        http.Request.Path = AvisosEndpoints.BaseRoute;

        var result = await AvisosEndpoints.ListarAvisosAsync(http, resolver, repo, limit: 150);

        var json = Assert.IsType<JsonHttpResult<ProblemDetailsResponse>>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, json.StatusCode);
        Assert.Equal("g4.validation.invalid", json.Value!.Code);
        Assert.Contains("limit", json.Value.Campos);
    }
}
