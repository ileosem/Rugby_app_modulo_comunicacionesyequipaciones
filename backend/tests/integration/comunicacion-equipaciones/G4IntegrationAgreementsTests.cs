using System.Net;
using System.Text;
using System.Text.Json;
using ComunicacionEquipaciones.Api.Integrations.Auth;
using ComunicacionEquipaciones.Api.Integrations.Events;
using ComunicacionEquipaciones.Api.Integrations.G1;
using ComunicacionEquipaciones.Api.Integrations.G2;
using ComunicacionEquipaciones.Api.Integrations.G3;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Validation;
using Xunit;

namespace ComunicacionEquipaciones.IntegrationTests;

/// <summary>
/// Pruebas de integración de los acuerdos G4.md:
/// - Tokens separados por audiencia con g4-service (deportiva-api, socios-api, identity-api).
/// - Sincronización de eventos G2 con deduplicación y recuperación 410 EVENT_CURSOR_EXPIRED.
/// - Sincronización de cuotas G3 comprobando status=pending (descarta paid/cancelled) y recuperación de cursor.
/// - Resolución de contactos G1 filtrando solo canales verificados y consentidos, sin persistir agenda.
/// </summary>
public sealed class G4IntegrationAgreementsTests
{
    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }

    private sealed class StubServiceTokenProvider : IServiceTokenProvider
    {
        public List<(string Audience, string Scope)> RequestedTokens { get; } = [];

        public Task<string> GetAccessTokenAsync(string targetAudience, string scope, CancellationToken cancellationToken = default)
        {
            RequestedTokens.Add((targetAudience, scope));
            return Task.FromResult($"svc-token-{targetAudience}");
        }
    }

    [Fact]
    public async Task G4Service_SolicitaTokensIndependientesPorAudiencia()
    {
        var requestedAudiences = new List<string>();
        var handler = new FakeHttpHandler(req =>
        {
            if (req.RequestUri!.AbsolutePath.EndsWith("/.well-known/openid-configuration"))
            {
                var doc = JsonSerializer.Serialize(new
                {
                    issuer = "https://mock-g1.local",
                    authorization_endpoint = "https://mock-g1.local/authorize",
                    token_endpoint = "https://mock-g1.local/token",
                    jwks_uri = "https://mock-g1.local/.well-known/jwks.json"
                });
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(doc, Encoding.UTF8, "application/json") };
            }

            var formBody = req.Content!.ReadAsStringAsync().Result;
            requestedAudiences.Add(formBody);
            var tokenJson = JsonSerializer.Serialize(new { access_token = $"tok-{requestedAudiences.Count}", expires_in = 300 });
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(tokenJson, Encoding.UTF8, "application/json") };
        });

        var options = new IdentityValidationOptions
        {
            Authority = "https://mock-g1.local",
            ClientId = "g4-service",
            ClientSecret = "test-secret-only-in-test"
        };
        var provider = new OAuthClientCredentialsTokenProvider(new HttpClient(handler), options, new FixedTimeProvider(EventFixtures.BaseTime));

        var tG2 = await provider.GetAccessTokenAsync("deportiva-api", "deportiva.api");
        var tG3 = await provider.GetAccessTokenAsync("socios-api", "socios.api");
        var tG1 = await provider.GetAccessTokenAsync("identity-api", "identity.api");

        Assert.NotEqual(tG2, tG3);
        Assert.NotEqual(tG3, tG1);
        Assert.Equal(3, requestedAudiences.Count);
        Assert.Contains("audience=deportiva-api", requestedAudiences[0]);
        Assert.Contains("audience=socios-api", requestedAudiences[1]);
        Assert.Contains("audience=identity-api", requestedAudiences[2]);
    }

    [Fact]
    public async Task SyncG3QuotaEvents_SoloEnviaCuandoStatusEsPending_YDescartaPaidYCancelled()
    {
        var now = EventFixtures.BaseTime;
        var repo = new InMemoryAvisoRepository();
        var eventHandler = new EventNoticeHandler(repo, EventNoticeMappingOptions.DefaultDevelopment, new FixedTimeProvider(now));
        var tokenProvider = new StubServiceTokenProvider();

        var g3Handler = new FakeHttpHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path == "/api/v1/socios/integration/events")
            {
                var page = new G3IntegrationEventsPage(
                    Items:
                    [
                        new("evt-q-1", "cuota.vence", now, "usr_pending", "due_1", now.AddDays(3)),
                        new("evt-q-2", "cuota.vence", now, "usr_paid", "due_2", now.AddDays(3)),
                        new("evt-q-3", "cuota.vence", now, "usr_cancelled", "due_3", now.AddDays(3))
                    ],
                    NextCursor: "cur-g3-2");
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(page), Encoding.UTF8, "application/json") };
            }

            if (path == "/api/v1/socios/integration/dues/due_1/notification-status")
            {
                var st = new G3DueNotificationStatusResponse("due_1", "usr_pending", "pending", now.AddDays(3), 45m, "EUR");
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(st), Encoding.UTF8, "application/json") };
            }

            if (path == "/api/v1/socios/integration/dues/due_2/notification-status")
            {
                var st = new G3DueNotificationStatusResponse("due_2", "usr_paid", "paid", now.AddDays(3), 45m, "EUR");
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(st), Encoding.UTF8, "application/json") };
            }

            var cancelled = new G3DueNotificationStatusResponse("due_3", "usr_cancelled", "cancelled", now.AddDays(3), 45m, "EUR");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(cancelled), Encoding.UTF8, "application/json") };
        });

        var g1Handler = new FakeHttpHandler(_ =>
        {
            var resp = new G1ContactsLookupResponse(
            [
                new("usr_pending",
                [
                    new("email", "socio@example.org", true, now.AddDays(-10)),
                    new("phone", "+34600000001", false, null) // no verificado ni consentido: debe filtrarse
                ])
            ]);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(resp), Encoding.UTF8, "application/json") };
        });

        var g2Client = new HttpG2DeportivaClient(new HttpClient(new FakeHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK))) { BaseAddress = new Uri("https://g2.local") }, tokenProvider);
        var g3Client = new HttpG3SociosClient(new HttpClient(g3Handler) { BaseAddress = new Uri("https://g3.local") }, tokenProvider);
        var g1Client = new HttpG1ContactsClient(new HttpClient(g1Handler) { BaseAddress = new Uri("https://g1.local") }, tokenProvider);

        var sync = new IntegrationSyncService(g2Client, g3Client, g1Client, eventHandler, new FixedTimeProvider(now));
        var summary = await sync.SyncG3QuotaEventsAsync(cursor: null);

        Assert.Equal(1, summary.CreatedCount);
        Assert.Equal(2, summary.SkippedNonPendingCount);
        Assert.Equal(1, summary.DispatchedContactChannelsCount);
        Assert.Equal("cur-g3-2", summary.NextCursor);

        var stored = await repo.GetAllAsync();
        Assert.Single(stored);
        Assert.Equal(["usr_pending"], stored[0].UserIdsDestino);
    }

    [Fact]
    public async Task SyncG2Events_AnteCursorCaducado410_ReconciliaYReanudaSinAvisosObsoletos()
    {
        var now = EventFixtures.BaseTime;
        var repo = new InMemoryAvisoRepository();
        var eventHandler = new EventNoticeHandler(repo, EventNoticeMappingOptions.DefaultDevelopment, new FixedTimeProvider(now));
        var tokenProvider = new StubServiceTokenProvider();
        var activitiesCalled = false;

        var g2Handler = new FakeHttpHandler(req =>
        {
            var path = req.RequestUri!.PathAndQuery;
            if (path.Contains("cursor=old-cursor"))
            {
                var problem = JsonSerializer.Serialize(new { code = "EVENT_CURSOR_EXPIRED", resumeCursor = "fresh-cursor" });
                return new HttpResponseMessage(HttpStatusCode.Gone) { Content = new StringContent(problem, Encoding.UTF8, "application/problem+json") };
            }

            if (path.StartsWith("/api/v1/deportiva/actividades"))
            {
                activitiesCalled = true;
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("[]", Encoding.UTF8, "application/json") };
            }

            var page = new G2IntegrationEventsPage(
                Items:
                [
                    // Evento pasado/obsoleto: debe ignorarse
                    new("evt-g2-past", "evento.cambiado", now.AddDays(-2), "act-1", ["team_sub16"], ["usr_1"],
                        new(StartsAt: new(now.AddDays(-3).ToString("O"), now.AddDays(-1).ToString("O")))),
                    // Evento futuro vigente: debe crearse
                    new("evt-g2-future", "evento.cambiado", now, "act-2", ["team_sub16"], ["usr_1"],
                        new(Location: new("Campo 1", "Campo 2")))
                ],
                NextCursor: "next-g2");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(page), Encoding.UTF8, "application/json") };
        });

        var g1Handler = new FakeHttpHandler(_ =>
        {
            var resp = new G1ContactsLookupResponse([]); // usuario sin canal consentido
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(resp), Encoding.UTF8, "application/json") };
        });

        var g2Client = new HttpG2DeportivaClient(new HttpClient(g2Handler) { BaseAddress = new Uri("https://g2.local") }, tokenProvider);
        var g3Client = new HttpG3SociosClient(new HttpClient(new FakeHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK))) { BaseAddress = new Uri("https://g3.local") }, tokenProvider);
        var g1Client = new HttpG1ContactsClient(new HttpClient(g1Handler) { BaseAddress = new Uri("https://g1.local") }, tokenProvider);

        var sync = new IntegrationSyncService(g2Client, g3Client, g1Client, eventHandler, new FixedTimeProvider(now));
        var summary = await sync.SyncG2EventsAsync("old-cursor");

        Assert.True(summary.CursorExpiredRecovered);
        Assert.True(activitiesCalled);
        Assert.Equal(1, summary.CreatedCount);
        Assert.Equal(0, summary.DispatchedContactChannelsCount);
        Assert.Equal("next-g2", summary.NextCursor);
    }
}
