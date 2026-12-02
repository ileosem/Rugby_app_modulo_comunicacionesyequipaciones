using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Api.Noticias;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace ComunicacionEquipaciones.ContractTests;

/// <summary>
/// Pruebas de contrato xUnit para POST /api/v1/comunicacion/noticias (T056).
/// Cubre creación por club_admin / communications_staff con derivación de autorUserId desde G1,
/// validación de esquema (400), conflicto de publicación (409), 401 sin sesión, 403 roles no autorizados y 503 G1 caído.
/// </summary>
public sealed class NoticiasCreateTests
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
    public async Task CrearNoticia_ClubAdminValido_Devuelve201YDerivaAutorDeG1()
    {
        var repo = new InMemoryNoticiaRepository();
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_01HXADMIN", ["club_admin"], [])));
        var clock = new FixedTimeProvider(NoticiasAndContactFixtures.BaseTime);
        var http = new DefaultHttpContext();
        http.Request.Path = NoticiasEndpoints.BaseRoute;

        var request = new CrearNoticiaRequest(
            Titulo: "Jornada de escuela de rugby",
            Resumen: "Actividad abierta para nuevas familias.",
            Contenido: "El próximo domingo abrimos puertas en Quatre Carreres.",
            Categoria: "base",
            Tipo: "jornada_puertas_abiertas",
            ImagenUrl: null,
            Cta: new NoticiaCta("Quiero unirme", "/quiero-unirme", false),
            Publicada: true);

        var result = await NoticiasCreateEndpoint.CrearNoticiaAsync(http, request, resolver, repo, clock);

        var created = Assert.IsType<Created<NoticiaResponse>>(result);
        Assert.NotNull(created.Value);
        Assert.Equal("base", created.Value.Categoria);
        Assert.Equal("jornada_puertas_abiertas", created.Value.Tipo);
        Assert.True(created.Value.Publicada);

        var almacenadas = await repo.GetAllAsync();
        Assert.Single(almacenadas);
        Assert.Equal("usr_01HXADMIN", almacenadas[0].AutorUserId);
    }

    [Theory]
    [InlineData("player")]
    [InlineData("tutor")]
    [InlineData("coach")]
    [InlineData("kit_staff")]
    [InlineData("member")]
    public async Task CrearNoticia_RolNoAutorizado_Devuelve403SinModificarDatos(string rolNoPermitido)
    {
        var repo = new InMemoryNoticiaRepository();
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_test", [rolNoPermitido], [])));
        var http = new DefaultHttpContext();
        http.Request.Path = NoticiasEndpoints.BaseRoute;

        var request = new CrearNoticiaRequest(
            Titulo: "Intento no autorizado",
            Resumen: "Resumen",
            Contenido: "Contenido",
            Categoria: "general",
            Tipo: "noticia",
            ImagenUrl: null,
            Cta: null,
            Publicada: true);

        var result = await NoticiasCreateEndpoint.CrearNoticiaAsync(http, request, resolver, repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, json.StatusCode);
        Assert.Equal("g4.permission.denied", json.Value!.Code);
        Assert.Empty(await repo.GetAllAsync());
    }

    [Fact]
    public async Task CrearNoticia_SinSesion_Devuelve401()
    {
        var repo = new InMemoryNoticiaRepository();
        var resolver = new StubIdentityResolver(new CallerResolutionResult(CallerResolutionStatus.Unauthenticated));
        var http = new DefaultHttpContext();
        http.Request.Path = NoticiasEndpoints.BaseRoute;

        var request = new CrearNoticiaRequest("T", "R", "C", "general", "noticia", null, null, false);
        var result = await NoticiasCreateEndpoint.CrearNoticiaAsync(http, request, resolver, repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, json.StatusCode);
        Assert.Equal("g4.auth.required", json.Value!.Code);
    }

    [Fact]
    public async Task CrearNoticia_G1NoDisponible_Devuelve503()
    {
        var repo = new InMemoryNoticiaRepository();
        var resolver = new StubIdentityResolver(new CallerResolutionResult(CallerResolutionStatus.DependencyUnavailable));
        var http = new DefaultHttpContext();
        http.Request.Path = NoticiasEndpoints.BaseRoute;

        var request = new CrearNoticiaRequest("T", "R", "C", "general", "noticia", null, null, false);
        var result = await NoticiasCreateEndpoint.CrearNoticiaAsync(http, request, resolver, repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, json.StatusCode);
        Assert.Equal("g4.dependency.unavailable", json.Value!.Code);
    }

    [Fact]
    public async Task CrearNoticia_EsquemaInvalidoOUrlInsegura_Devuelve400()
    {
        var repo = new InMemoryNoticiaRepository();
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_01HXADMIN", ["club_admin"], [])));
        var http = new DefaultHttpContext();
        http.Request.Path = NoticiasEndpoints.BaseRoute;

        var request = new CrearNoticiaRequest(
            Titulo: "",
            Resumen: "Resumen",
            Contenido: "",
            Categoria: "invalida",
            Tipo: "desconocido",
            ImagenUrl: "javascript:alert(1)",
            Cta: new NoticiaCta("", "http://inseguro.example", true),
            Publicada: null);

        var result = await NoticiasCreateEndpoint.CrearNoticiaAsync(http, request, resolver, repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, json.StatusCode);
        Assert.Equal("g4.validation.invalid", json.Value!.Code);
        Assert.Contains("titulo", json.Value.Campos);
        Assert.Contains("contenido", json.Value.Campos);
        Assert.Contains("categoria", json.Value.Campos);
        Assert.Contains("tipo", json.Value.Campos);
        Assert.Contains("imagenUrl", json.Value.Campos);
        Assert.Contains("cta.url", json.Value.Campos);
    }

    [Fact]
    public async Task CrearNoticia_DuplicadaMismoDiaYCategoria_Devuelve409()
    {
        var clock = new FixedTimeProvider(NoticiasAndContactFixtures.BaseTime);
        var repo = new InMemoryNoticiaRepository(NoticiasAndContactFixtures.NoticiasIniciales());
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_01HXADMIN", ["club_admin"], [])));
        var http = new DefaultHttpContext();
        http.Request.Path = NoticiasEndpoints.BaseRoute;

        var duplicateReq = new CrearNoticiaRequest(
            Titulo: "Jornada de puertas abiertas",
            Resumen: "Resumen repetido",
            Contenido: "Contenido repetido",
            Categoria: "general",
            Tipo: "jornada_puertas_abiertas",
            ImagenUrl: null,
            Cta: null,
            Publicada: true);

        var result = await NoticiasCreateEndpoint.CrearNoticiaAsync(http, duplicateReq, resolver, repo, clock);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status409Conflict, json.StatusCode);
        Assert.Equal("g4.state.conflict", json.Value!.Code);
    }
}
