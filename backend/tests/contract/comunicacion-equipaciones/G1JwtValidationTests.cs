using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Integrations.Events;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace ComunicacionEquipaciones.ContractTests;

/// <summary>
/// Pruebas de contrato para validación JWT RS256, audiencias, scopes,
/// políticas propias de G4 (communications_staff / kit_staff) y fuente oficial Conselleria (G4.md).
/// </summary>
public sealed class G1JwtValidationTests : IDisposable
{
    private readonly RSA _rsa = RSA.Create(2048);
    private readonly IdentityValidationOptions _options = new()
    {
        Authority = "https://mock-g1.local",
        Audience = "g4-api",
        RequiredScope = "g4.api",
        AllowDevelopmentMock = false
    };

    private sealed class InMemoryJwksProvider(RSA rsa, string kid = "key-1") : IJwksProvider
    {
        public Task<IReadOnlyList<JsonWebKeyItem>> GetSigningKeysAsync(CancellationToken cancellationToken = default)
        {
            var p = rsa.ExportParameters(false);
            var jwk = new JsonWebKeyItem(
                Kty: "RSA",
                Kid: kid,
                Alg: "RS256",
                Use: "sig",
                N: JwtTokenValidator.Base64UrlEncode(p.Modulus!),
                E: JwtTokenValidator.Base64UrlEncode(p.Exponent!));
            return Task.FromResult<IReadOnlyList<JsonWebKeyItem>>([jwk]);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class StubIdentityResolver(CallerResolutionResult result) : IAvisoIdentityContextResolver
    {
        public Task<CallerResolutionResult> ResolveAsync(HttpContext httpContext, CancellationToken cancellationToken = default) =>
            Task.FromResult(result);
    }

    private string SignJwt(object payload, string kid = "key-1", RSA? customRsa = null)
    {
        var headerJson = JsonSerializer.Serialize(new { alg = "RS256", typ = "JWT", kid });
        var payloadJson = JsonSerializer.Serialize(payload);
        var headerB64 = JwtTokenValidator.Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        var payloadB64 = JwtTokenValidator.Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        var signingInput = Encoding.ASCII.GetBytes($"{headerB64}.{payloadB64}");
        var sig = (customRsa ?? _rsa).SignData(signingInput, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{headerB64}.{payloadB64}.{JwtTokenValidator.Base64UrlEncode(sig)}";
    }

    [Fact]
    public async Task JwtValido_AudienciaYScopeG4_AutorizaYExtraeClaims()
    {
        var now = EventFixtures.BaseTime;
        var validator = new JwtTokenValidator(new InMemoryJwksProvider(_rsa), _options, new FixedTimeProvider(now));

        var token = SignJwt(new
        {
            iss = "https://mock-g1.local",
            aud = "g4-api",
            sub = "usr_01HXCOMMSSTAFF",
            scope = "openid profile g4.api",
            roles = new[] { "communications_staff" },
            permissions = Array.Empty<string>(),
            nbf = now.AddMinutes(-1).ToUnixTimeSeconds(),
            exp = now.AddMinutes(5).ToUnixTimeSeconds()
        });

        var result = await validator.ValidateAsync(token);

        Assert.True(result.IsValid);
        Assert.NotNull(result.Claims);
        Assert.Equal("usr_01HXCOMMSSTAFF", result.Claims.Subject);
        Assert.Contains("communications_staff", result.Claims.Roles);
    }

    [Fact]
    public async Task JwtExpirado_EsRechazado()
    {
        var now = EventFixtures.BaseTime;
        var validator = new JwtTokenValidator(new InMemoryJwksProvider(_rsa), _options, new FixedTimeProvider(now));

        var token = SignJwt(new
        {
            iss = "https://mock-g1.local",
            aud = "g4-api",
            sub = "usr_01HXCOMMSSTAFF",
            scope = "openid profile g4.api",
            nbf = now.AddMinutes(-10).ToUnixTimeSeconds(),
            exp = now.AddMinutes(-1).ToUnixTimeSeconds()
        });

        var result = await validator.ValidateAsync(token);

        Assert.False(result.IsValid);
        Assert.Equal(JwtValidationFailureReason.Expired, result.FailureReason);
    }

    [Fact]
    public async Task JwtConAudienciaIncorrecta_EsRechazado()
    {
        var now = EventFixtures.BaseTime;
        var validator = new JwtTokenValidator(new InMemoryJwksProvider(_rsa), _options, new FixedTimeProvider(now));

        var token = SignJwt(new
        {
            iss = "https://mock-g1.local",
            aud = "socios-api",
            sub = "usr_01HXCOMMSSTAFF",
            scope = "openid profile socios.api",
            nbf = now.AddMinutes(-1).ToUnixTimeSeconds(),
            exp = now.AddMinutes(5).ToUnixTimeSeconds()
        });

        var result = await validator.ValidateAsync(token);

        Assert.False(result.IsValid);
        Assert.Equal(JwtValidationFailureReason.InvalidAudience, result.FailureReason);
    }

    [Fact]
    public async Task JwtConFirmaInvalida_EsRechazado()
    {
        var now = EventFixtures.BaseTime;
        var validator = new JwtTokenValidator(new InMemoryJwksProvider(_rsa), _options, new FixedTimeProvider(now));
        using var otherRsa = RSA.Create(2048);

        var token = SignJwt(new
        {
            iss = "https://mock-g1.local",
            aud = "g4-api",
            sub = "usr_01HXCOMMSSTAFF",
            scope = "openid profile g4.api",
            nbf = now.AddMinutes(-1).ToUnixTimeSeconds(),
            exp = now.AddMinutes(5).ToUnixTimeSeconds()
        }, customRsa: otherRsa);

        var result = await validator.ValidateAsync(token);

        Assert.False(result.IsValid);
        Assert.Equal(JwtValidationFailureReason.InvalidSignature, result.FailureReason);
    }

    [Fact]
    public async Task IdToken_NoSeAceptaComoTokenDeApi()
    {
        var now = EventFixtures.BaseTime;
        var validator = new JwtTokenValidator(new InMemoryJwksProvider(_rsa), _options, new FixedTimeProvider(now));

        var token = SignJwt(new
        {
            iss = "https://mock-g1.local",
            aud = "g4-api",
            sub = "usr_01HXCOMMSSTAFF",
            token_use = "id",
            scope = "openid profile g4.api",
            nbf = now.AddMinutes(-1).ToUnixTimeSeconds(),
            exp = now.AddMinutes(5).ToUnixTimeSeconds()
        });

        var result = await validator.ValidateAsync(token);

        Assert.False(result.IsValid);
        Assert.Equal(JwtValidationFailureReason.IdTokenRejected, result.FailureReason);
    }

    [Fact]
    public void AuthorizationPolicies_RolesComunesNoConcedenAccesoG4_SoloRolesDeModulo()
    {
        foreach (var commonRole in new[] { "player", "tutor", "member", "sponsor", "supporter" })
        {
            var ctx = new AvisoCallerContext("usr_common", [commonRole], []);
            Assert.False(AuthorizationPolicies.CanManageNewsOrContacts(ctx));
            Assert.False(AuthorizationPolicies.CanManageEquipmentOrIncidents(ctx));
            Assert.False(AuthorizationPolicies.CanEmitManualNotice(ctx, ["team_sub16"]));
        }

        var commsCtx = new AvisoCallerContext("usr_comms", ["communications_staff"], []);
        Assert.True(AuthorizationPolicies.CanManageNewsOrContacts(commsCtx));
        Assert.True(AuthorizationPolicies.CanEmitManualNotice(commsCtx, ["team_sub16"]));
        Assert.False(AuthorizationPolicies.CanManageEquipmentOrIncidents(commsCtx));

        var kitCtx = new AvisoCallerContext("usr_kit", ["kit_staff"], []);
        Assert.True(AuthorizationPolicies.CanManageEquipmentOrIncidents(kitCtx));
        Assert.False(AuthorizationPolicies.CanManageNewsOrContacts(kitCtx));
    }

    [Fact]
    public async Task AvisoConselleria_SinUrlOficialOFechaComprobacion_Devuelve400()
    {
        var repo = new InMemoryAvisoRepository();
        var resolver = new StubIdentityResolver(new CallerResolutionResult(
            CallerResolutionStatus.Authenticated,
            new AvisoCallerContext("usr_comms", ["communications_staff"], [])));
        var clock = new FixedTimeProvider(EventFixtures.BaseTime);
        var http = new DefaultHttpContext();
        http.Request.Path = AvisosEndpoints.BaseRoute;

        var invalidReq = new CrearAvisoRequest(
            Titulo: "Cierre de instalación por Conselleria",
            Mensaje: "Instalación cerrada por alerta meteorológica.",
            Prioridad: "urgente",
            Tipo: "cambio_campo",
            RolesDestino: ["player"],
            UserIdsDestino: null,
            AmbitosDestino: ["team_sub16"],
            ExpiraEn: EventFixtures.BaseTime.AddHours(4),
            EsFuenteConselleria: true,
            UrlFuenteOficial: "http://no-https.example/aviso",
            ComprobadoEn: null);

        var invalidResult = await AvisosEndpoints.CrearAvisoManualAsync(http, invalidReq, resolver, repo, clock);
        var problem = Assert.IsType<JsonHttpResult<ProblemDetailsResponse>>(invalidResult);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);
        Assert.Contains("urlFuenteOficial", problem.Value!.Campos);
        Assert.Contains("comprobadoEn", problem.Value!.Campos);

        var validReq = invalidReq with
        {
            UrlFuenteOficial = "https://ceice.gva.es/es/avisos/alerta-123",
            ComprobadoEn = EventFixtures.BaseTime
        };
        var validResult = await AvisosEndpoints.CrearAvisoManualAsync(http, validReq, resolver, repo, clock);
        var created = Assert.IsType<Created<AvisoResponse>>(validResult);
        Assert.Equal("fuente_conselleria", created.Value!.Origen);
        Assert.Equal("https://ceice.gva.es/es/avisos/alerta-123", created.Value.UrlFuenteOficial);
    }

    public void Dispose() => _rsa.Dispose();
}
