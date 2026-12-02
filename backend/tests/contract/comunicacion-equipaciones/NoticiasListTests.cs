using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Api.Noticias;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace ComunicacionEquipaciones.ContractTests;

/// <summary>
/// Pruebas de contrato xUnit para GET /api/v1/comunicacion/noticias (T018).
/// Verifica acceso público sin sesión, exclusión de borradores (publicada=false),
/// filtrado por categoría (general, base, senior), paginación y errores 400.
/// </summary>
public sealed class NoticiasListTests
{
    [Fact]
    public async Task ListarNoticias_SinSesion_DevuelveSoloPublicadasYExcluyeBorradores()
    {
        var repo = new InMemoryNoticiaRepository(NoticiasAndContactFixtures.NoticiasIniciales());
        var http = new DefaultHttpContext();
        http.Request.Path = NoticiasEndpoints.BaseRoute;

        var result = await NoticiasEndpoints.ListarNoticiasPublicasAsync(http, repo);

        var ok = Assert.IsType<Ok<PaginatedNoticiasResponse>>(result);
        Assert.NotNull(ok.Value);
        Assert.Equal(4, ok.Value.Total);
        Assert.Equal(1, ok.Value.Page);
        Assert.Equal(20, ok.Value.Limit);
        Assert.All(ok.Value.Items, item => Assert.True(item.Publicada));
        Assert.DoesNotContain(ok.Value.Items, item => item.Id == "not-borrador-005");
    }

    [Theory]
    [InlineData("general", 2)]
    [InlineData("base", 1)]
    [InlineData("senior", 1)]
    public async Task ListarNoticias_PorCategoriaValida_FiltraCorrectamente(string categoria, int esperadas)
    {
        var repo = new InMemoryNoticiaRepository(NoticiasAndContactFixtures.NoticiasIniciales());
        var http = new DefaultHttpContext();
        http.Request.Path = NoticiasEndpoints.BaseRoute;

        var result = await NoticiasEndpoints.ListarNoticiasPublicasAsync(http, repo, categoria: categoria);

        var ok = Assert.IsType<Ok<PaginatedNoticiasResponse>>(result);
        Assert.Equal(esperadas, ok.Value!.Total);
        Assert.All(ok.Value.Items, item => Assert.Equal(categoria, item.Categoria));
    }

    [Fact]
    public async Task ListarNoticias_ConPaginacionValida_RespetaPageYLimit()
    {
        var repo = new InMemoryNoticiaRepository(NoticiasAndContactFixtures.NoticiasIniciales());
        var http = new DefaultHttpContext();
        http.Request.Path = NoticiasEndpoints.BaseRoute;

        var result = await NoticiasEndpoints.ListarNoticiasPublicasAsync(http, repo, page: 2, limit: 2);

        var ok = Assert.IsType<Ok<PaginatedNoticiasResponse>>(result);
        Assert.Equal(4, ok.Value!.Total);
        Assert.Equal(2, ok.Value.Page);
        Assert.Equal(2, ok.Value.Limit);
        Assert.Equal(2, ok.Value.Items.Count);
    }

    [Theory]
    [InlineData("juvenil", 1, 20, "categoria")]
    [InlineData(null, 0, 20, "page")]
    [InlineData(null, 1, 0, "limit")]
    [InlineData(null, 1, 101, "limit")]
    public async Task ListarNoticias_FiltrosOPaginacionInvalidos_Devuelve400ProblemDetails(
        string? categoria,
        int page,
        int limit,
        string campoEsperado)
    {
        var repo = new InMemoryNoticiaRepository(NoticiasAndContactFixtures.NoticiasIniciales());
        var http = new DefaultHttpContext();
        http.Request.Path = NoticiasEndpoints.BaseRoute;

        var result = await NoticiasEndpoints.ListarNoticiasPublicasAsync(http, repo, categoria, page, limit);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, json.StatusCode);
        Assert.Equal("application/problem+json", json.ContentType);
        Assert.Equal("g4.validation.invalid", json.Value!.Code);
        Assert.Contains(campoEsperado, json.Value.Campos);
    }
}
