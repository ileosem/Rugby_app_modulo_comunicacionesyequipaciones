using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Api.SolicitudesContacto;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace ComunicacionEquipaciones.ContractTests;

/// <summary>
/// Pruebas de contrato xUnit para POST /api/v1/comunicacion/solicitudes-contacto (T020).
/// Cubre creación pública válida (email o teléfono), validación de nombre adulto,
/// aceptación obligatoria de privacidad, interés inválido y controles antiabuso.
/// </summary>
public sealed class SolicitudContactoCreateTests
{
    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public async Task CrearSolicitud_ConEmailYPrivacidadAceptada_Devuelve201YEstadoRecibida()
    {
        var repo = new InMemorySolicitudContactoRepository();
        var clock = new FixedTimeProvider(NoticiasAndContactFixtures.BaseTime);
        var http = new DefaultHttpContext();
        http.Request.Path = SolicitudContactoEndpoints.BaseRoute;

        var request = new CrearSolicitudContactoRequest(
            NombreContacto: "Ana Pérez (ficticio)",
            Email: "ana.ficticia@example.org",
            Telefono: null,
            Interes: "base",
            AceptaAvisoPrivacidad: true);

        var result = await SolicitudContactoEndpoints.CrearSolicitudContactoAsync(
            http, request, repo, new SlidingWindowContactAbuseGuard(), clock);

        var created = Assert.IsType<Created<SolicitudContactoCreatedResponse>>(result);
        Assert.NotNull(created.Value);
        Assert.Equal("recibida", created.Value.Estado);
        Assert.Equal(NoticiasAndContactFixtures.BaseTime, created.Value.CreadaEn);
        Assert.False(string.IsNullOrWhiteSpace(created.Value.Mensaje));

        var guardadas = await repo.GetAllAsync();
        Assert.Single(guardadas);
        Assert.Null(guardadas[0].ActualizadaPorUserId);
        Assert.Null(guardadas[0].ActualizadaEn);
    }

    [Fact]
    public async Task CrearSolicitud_SoloConTelefonoValido_Devuelve201()
    {
        var repo = new InMemorySolicitudContactoRepository();
        var http = new DefaultHttpContext();
        http.Request.Path = SolicitudContactoEndpoints.BaseRoute;

        var request = new CrearSolicitudContactoRequest(
            NombreContacto: "Carlos López (ficticio)",
            Email: null,
            Telefono: "+34 600 123 456",
            Interes: null,
            AceptaAvisoPrivacidad: true);

        var result = await SolicitudContactoEndpoints.CrearSolicitudContactoAsync(http, request, repo);

        var created = Assert.IsType<Created<SolicitudContactoCreatedResponse>>(result);
        Assert.Equal("recibida", created.Value!.Estado);
    }

    [Fact]
    public async Task CrearSolicitud_SinMedioDeContacto_Devuelve400IndicandoCampos()
    {
        var repo = new InMemorySolicitudContactoRepository();
        var http = new DefaultHttpContext();
        http.Request.Path = SolicitudContactoEndpoints.BaseRoute;

        var request = new CrearSolicitudContactoRequest(
            NombreContacto: "Ana Pérez (ficticio)",
            Email: null,
            Telefono: null,
            Interes: "general",
            AceptaAvisoPrivacidad: true);

        var result = await SolicitudContactoEndpoints.CrearSolicitudContactoAsync(http, request, repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, json.StatusCode);
        Assert.Equal("g4.validation.invalid", json.Value!.Code);
        Assert.Contains("email", json.Value.Campos);
        Assert.Contains("telefono", json.Value.Campos);
        Assert.Empty(await repo.GetAllAsync());
    }

    [Fact]
    public async Task CrearSolicitud_SinAceptarAvisoPrivacidad_Devuelve400()
    {
        var repo = new InMemorySolicitudContactoRepository();
        var http = new DefaultHttpContext();
        http.Request.Path = SolicitudContactoEndpoints.BaseRoute;

        var request = new CrearSolicitudContactoRequest(
            NombreContacto: "Ana Pérez (ficticio)",
            Email: "ana.ficticia@example.org",
            Telefono: null,
            Interes: "base",
            AceptaAvisoPrivacidad: false);

        var result = await SolicitudContactoEndpoints.CrearSolicitudContactoAsync(http, request, repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, json.StatusCode);
        Assert.Contains("aceptaAvisoPrivacidad", json.Value!.Campos);
        Assert.Empty(await repo.GetAllAsync());
    }

    [Theory]
    [InlineData("", "ana@example.org", null, "base", "nombreContacto")]
    [InlineData("Ana Pérez", "correo-invalido", null, "base", "email")]
    [InlineData("Ana Pérez", null, "123", "base", "telefono")]
    [InlineData("Ana Pérez", "ana@example.org", null, "veteranos", "interes")]
    public async Task CrearSolicitud_DatosInvalidos_Devuelve400ConCampoAfectado(
        string nombre,
        string? email,
        string? telefono,
        string? interes,
        string campoEsperado)
    {
        var repo = new InMemorySolicitudContactoRepository();
        var http = new DefaultHttpContext();
        http.Request.Path = SolicitudContactoEndpoints.BaseRoute;

        var request = new CrearSolicitudContactoRequest(
            NombreContacto: nombre,
            Email: email,
            Telefono: telefono,
            Interes: interes,
            AceptaAvisoPrivacidad: true);

        var result = await SolicitudContactoEndpoints.CrearSolicitudContactoAsync(http, request, repo);

        var json = Assert.IsType<JsonHttpResult<ApiError>>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, json.StatusCode);
        Assert.Equal("g4.validation.invalid", json.Value!.Code);
        Assert.Contains(campoEsperado, json.Value.Campos);
    }

    [Fact]
    public async Task CrearSolicitud_ControlAntiabusoHoneypotOLimite_RechazaSinGuardar()
    {
        var repo = new InMemorySolicitudContactoRepository();
        var http = new DefaultHttpContext();
        http.Request.Path = SolicitudContactoEndpoints.BaseRoute;

        var honeypotReq = new CrearSolicitudContactoRequest(
            NombreContacto: "Bot Sintético",
            Email: "bot@example.org",
            Telefono: null,
            Interes: "general",
            AceptaAvisoPrivacidad: true,
            CampoControl: "rellenado-por-bot");

        var honeypotResult = await SolicitudContactoEndpoints.CrearSolicitudContactoAsync(http, honeypotReq, repo);
        var honeypotJson = Assert.IsType<JsonHttpResult<ApiError>>(honeypotResult);
        Assert.Equal(StatusCodes.Status400BadRequest, honeypotJson.StatusCode);
        Assert.Empty(await repo.GetAllAsync());

        var guard = new SlidingWindowContactAbuseGuard(maxRequestsPerWindow: 1);
        var clock = new FixedTimeProvider(NoticiasAndContactFixtures.BaseTime);
        var validReq = new CrearSolicitudContactoRequest(
            NombreContacto: "Ana Pérez (ficticio)",
            Email: "ana.ficticia@example.org",
            Telefono: null,
            Interes: "general",
            AceptaAvisoPrivacidad: true);

        var first = await SolicitudContactoEndpoints.CrearSolicitudContactoAsync(http, validReq, repo, guard, clock);
        Assert.IsType<Created<SolicitudContactoCreatedResponse>>(first);

        var second = await SolicitudContactoEndpoints.CrearSolicitudContactoAsync(http, validReq, repo, guard, clock);
        var rateLimitJson = Assert.IsType<JsonHttpResult<ApiError>>(second);
        Assert.Equal(StatusCodes.Status429TooManyRequests, rateLimitJson.StatusCode);
    }
}
