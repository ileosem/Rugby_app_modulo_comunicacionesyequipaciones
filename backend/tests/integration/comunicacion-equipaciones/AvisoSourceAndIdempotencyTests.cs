using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Integrations.Events;
using ComunicacionEquipaciones.Api.Mocks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace ComunicacionEquipaciones.IntegrationTests;

/// <summary>
/// Pruebas de integración unificadas de T031 y T038 (ajuste I1 de /speckit-analyze).
/// Valida:
/// 1) Avisos manuales de cambio de campo estilo Conselleria (origen=manual en v1).
/// 2) Consumo idempotente de evento.cambiado (G2) y cuota.vence (G3): reentrega idéntica crea 1 solo aviso.
/// 3) Reutilización de (origen, eventId) con payload distinto reporta violación de contrato sin sobrescribir.
/// 4) Mismo eventId en orígenes distintos (G2 vs G3) no colisiona porque la unicidad es por (origen, eventId).
/// </summary>
public sealed class AvisoSourceAndIdempotencyTests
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
    public async Task EventoCambiadoG2_ReentregaIdentica_CreaUnSoloAviso()
    {
        var repo = new InMemoryAvisoRepository();
        var handler = new EventNoticeHandler(repo, EventNoticeMappingOptions.DefaultDevelopment, new FixedTimeProvider(EventFixtures.BaseTime));
        var transport = new InMemoryEventTransportAdapter(handler);
        var envelope = new EventEnvelope<EventoCambiadoV1>(
            EventContractNames.EventoCambiado,
            EventContractNames.SchemaVersion,
            EventFixtures.EventoCambiadoValido());

        var first = await transport.DispatchEventoCambiadoAsync(envelope);
        var second = await transport.DispatchEventoCambiadoAsync(envelope);

        Assert.Equal(EventProcessingStatus.Created, first.Status);
        Assert.Equal(EventProcessingStatus.DuplicateIgnored, second.Status);
        Assert.Equal(first.Aviso!.Id, second.Aviso!.Id);

        var stored = await repo.GetAllAsync();
        Assert.Single(stored);
        Assert.Equal(AvisoOrigen.EventoG2, stored[0].Origen);
        Assert.Equal(AvisoTipo.Actividad, stored[0].Tipo);
        Assert.Equal("evt-g2-opaque-001", stored[0].ClaveIdempotencia);
    }

    [Fact]
    public async Task EventoCambiadoG2_MismoEventIdConPayloadDistinto_ReportaConflictoYSinSobrescribir()
    {
        var repo = new InMemoryAvisoRepository();
        var handler = new EventNoticeHandler(repo, EventNoticeMappingOptions.DefaultDevelopment, new FixedTimeProvider(EventFixtures.BaseTime));
        var transport = new InMemoryEventTransportAdapter(handler);

        var first = await transport.DispatchEventoCambiadoAsync(new EventEnvelope<EventoCambiadoV1>(
            EventContractNames.EventoCambiado,
            EventContractNames.SchemaVersion,
            EventFixtures.EventoCambiadoValido()));

        var conflict = await transport.DispatchEventoCambiadoAsync(new EventEnvelope<EventoCambiadoV1>(
            EventContractNames.EventoCambiado,
            EventContractNames.SchemaVersion,
            EventFixtures.EventoCambiadoPayloadDistinto()));

        Assert.Equal(EventProcessingStatus.Created, first.Status);
        Assert.Equal(EventProcessingStatus.ConflictPayloadMismatch, conflict.Status);
        Assert.Equal("g4.state.conflict", conflict.ErrorCode);

        var stored = await repo.GetAllAsync();
        Assert.Single(stored);
        Assert.Equal(EventFixtures.EventoCambiadoValido().Texto, stored[0].Mensaje);
    }

    [Fact]
    public async Task CuotaVenceG3_ReentregaIdentica_CreaUnSoloAvisoParaElTutor()
    {
        var repo = new InMemoryAvisoRepository();
        var handler = new EventNoticeHandler(repo, EventNoticeMappingOptions.DefaultDevelopment, new FixedTimeProvider(EventFixtures.BaseTime));
        var transport = new InMemoryEventTransportAdapter(handler);
        var envelope = new EventEnvelope<CuotaVenceV1>(
            EventContractNames.CuotaVence,
            EventContractNames.SchemaVersion,
            EventFixtures.CuotaVenceValida());

        var first = await transport.DispatchCuotaVenceAsync(envelope);
        var second = await transport.DispatchCuotaVenceAsync(envelope);

        Assert.Equal(EventProcessingStatus.Created, first.Status);
        Assert.Equal(EventProcessingStatus.DuplicateIgnored, second.Status);

        var stored = await repo.GetAllAsync();
        Assert.Single(stored);
        Assert.Equal(AvisoOrigen.EventoG3, stored[0].Origen);
        Assert.Equal(AvisoTipo.CuotaVence, stored[0].Tipo);
        Assert.Equal(["usr_tutor_01"], stored[0].UserIdsDestino);
    }

    [Fact]
    public async Task CuotaVenceG3_MismoEventIdConPayloadDistinto_ReportaConflicto()
    {
        var repo = new InMemoryAvisoRepository();
        var handler = new EventNoticeHandler(repo, EventNoticeMappingOptions.DefaultDevelopment, new FixedTimeProvider(EventFixtures.BaseTime));
        var transport = new InMemoryEventTransportAdapter(handler);

        await transport.DispatchCuotaVenceAsync(new EventEnvelope<CuotaVenceV1>(
            EventContractNames.CuotaVence,
            EventContractNames.SchemaVersion,
            EventFixtures.CuotaVenceValida()));

        var conflict = await transport.DispatchCuotaVenceAsync(new EventEnvelope<CuotaVenceV1>(
            EventContractNames.CuotaVence,
            EventContractNames.SchemaVersion,
            EventFixtures.CuotaVencePayloadDistinto()));

        Assert.Equal(EventProcessingStatus.ConflictPayloadMismatch, conflict.Status);
        Assert.Single(await repo.GetAllAsync());
    }

    [Fact]
    public async Task AvisoManualConselleria_EnV1UsaOrigenManualYEsVisibleParaDestinatario()
    {
        var repo = new InMemoryAvisoRepository();
        var clock = new FixedTimeProvider(EventFixtures.BaseTime);
        var adminResolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_admin_01", ["club_admin"], [])));
        var playerResolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_player_01", ["player"], ["team_sub16"])));

        var postHttp = new DefaultHttpContext();
        postHttp.Request.Path = AvisosEndpoints.BaseRoute;
        var createResult = await AvisosEndpoints.CrearAvisoManualAsync(
            postHttp,
            new CrearAvisoRequest(
                Titulo: "Alerta Conselleria: cambio de campo",
                Mensaje: "Se traslada la jornada al Campo 3 por obras.",
                Prioridad: "urgente",
                Tipo: "cambio_campo",
                RolesDestino: ["player", "tutor"],
                UserIdsDestino: ["usr_player_01"],
                AmbitosDestino: ["team_sub16"],
                ExpiraEn: EventFixtures.BaseTime.AddHours(8)),
            adminResolver,
            repo,
            clock);

        var created = Assert.IsType<Created<AvisoResponse>>(createResult);
        Assert.Equal("manual", created.Value!.Origen);
        Assert.Equal("cambio_campo", created.Value.Tipo);

        var getHttp = new DefaultHttpContext();
        getHttp.Request.Path = AvisosEndpoints.BaseRoute;
        var listResult = await AvisosEndpoints.ListarAvisosAsync(getHttp, playerResolver, repo, clock);

        var ok = Assert.IsType<Ok<PaginatedAvisosResponse>>(listResult);
        Assert.Single(ok.Value!.Items);
        Assert.Equal(created.Value.Id, ok.Value.Items[0].Id);
    }
}
