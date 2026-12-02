using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Api.Noticias;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace ComunicacionEquipaciones.ContractTests;

/// <summary>
/// Pruebas de contrato xUnit para GET /api/v1/comunicacion/noticias/{id} (T019).
/// Cubre noticia publicada con CTA «Quiero unirme», borrador no publicado (404) e id inexistente (404).
/// </summary>
public sealed class NoticiasDetailTests
{
    [Fact]
    public async Task ObtenerNoticia_PublicadaConCta_Devuelve200YDatosCompletos()
    {
        var repo = new InMemoryNoticiaRepository(NoticiasAndContactFixtures.NoticiasIniciales());
        var http = new DefaultHttpContext();
        http.Request.Path = $"{NoticiasEndpoints.BaseRoute}/not-001";

        var result = await NoticiasEndpoints.ObtenerNoticiaPublicaAsync(http, "not-001", repo);

        var ok = Assert.IsType<Ok<NoticiaResponse>>(result);
        Assert.NotNull(ok.Value);
        Assert.Equal("not-001", ok.Value.Id);
        Assert.Equal("jornada_puertas_abiertas", ok.Value.Tipo);
        Assert.NotNull(ok.Value.Cta);
        Assert.Equal("Quiero unirme", ok.Value.Cta.Texto);
        Assert.Equal("/quiero-unirme", ok.Value.Cta.Url);
    }

    [Fact]
    public async Task ObtenerNoticia_NoPublicada_Devuelve404SinDatosInternos()
    {
        var repo = new InMemoryNoticiaRepository(NoticiasAndContactFixtures.NoticiasIniciales());
        var http = new DefaultHttpContext();
        http.Request.Path = $"{NoticiasEndpoints.BaseRoute}/not-borrador-005";

        var result = await NoticiasEndpoints.ObtenerNoticiaPublicaAsync(http, "not-borrador-005", repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status404NotFound, json.StatusCode);
        Assert.Equal("application/problem+json", json.ContentType);
        Assert.Equal("g4.resource.not_found", json.Value!.Code);
        Assert.DoesNotContain("borrador", json.Value.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerNoticia_Inexistente_Devuelve404()
    {
        var repo = new InMemoryNoticiaRepository(NoticiasAndContactFixtures.NoticiasIniciales());
        var http = new DefaultHttpContext();
        http.Request.Path = $"{NoticiasEndpoints.BaseRoute}/not-inexistente";

        var result = await NoticiasEndpoints.ObtenerNoticiaPublicaAsync(http, "not-inexistente", repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status404NotFound, json.StatusCode);
        Assert.Equal("g4.resource.not_found", json.Value!.Code);
    }
}
