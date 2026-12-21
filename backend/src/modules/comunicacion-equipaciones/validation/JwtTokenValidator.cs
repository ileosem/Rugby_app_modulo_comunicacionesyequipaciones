using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ComunicacionEquipaciones.Api.Validation;

public sealed record IdentityValidationOptions
{
    public string Authority { get; init; } = "https://localhost:7180";
    public string Audience { get; init; } = "g4-api";
    public string RequiredScope { get; init; } = "g4.api";
    public string ClientId { get; init; } = "g4-service";
    public string ClientSecret { get; init; } = string.Empty;
    public bool AllowDevelopmentMock { get; init; } = true;
}

public sealed record JsonWebKeyItem(
    [property: JsonPropertyName("kty")] string Kty,
    [property: JsonPropertyName("kid")] string? Kid,
    [property: JsonPropertyName("alg")] string? Alg,
    [property: JsonPropertyName("use")] string? Use,
    [property: JsonPropertyName("n")] string N,
    [property: JsonPropertyName("e")] string E);

public sealed record JsonWebKeySetDocument(
    [property: JsonPropertyName("keys")] IReadOnlyList<JsonWebKeyItem> Keys);

public sealed record OidcDiscoveryDocument(
    [property: JsonPropertyName("issuer")] string Issuer,
    [property: JsonPropertyName("authorization_endpoint")] string AuthorizationEndpoint,
    [property: JsonPropertyName("token_endpoint")] string TokenEndpoint,
    [property: JsonPropertyName("jwks_uri")] string JwksUri,
    [property: JsonPropertyName("userinfo_endpoint")] string? UserinfoEndpoint = null);

public interface IJwksProvider
{
    Task<IReadOnlyList<JsonWebKeyItem>> GetSigningKeysAsync(CancellationToken cancellationToken = default);
}

public sealed class HttpJwksProvider(
    HttpClient httpClient,
    IdentityValidationOptions options) : IJwksProvider
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IReadOnlyList<JsonWebKeyItem>? _cachedKeys;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;

    public async Task<IReadOnlyList<JsonWebKeyItem>> GetSigningKeysAsync(CancellationToken cancellationToken = default)
    {
        if (_cachedKeys is not null && DateTimeOffset.UtcNow < _expiresAt)
        {
            return _cachedKeys;
        }

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_cachedKeys is not null && DateTimeOffset.UtcNow < _expiresAt)
            {
                return _cachedKeys;
            }

            var discoveryUrl = $"{options.Authority.TrimEnd('/')}/.well-known/openid-configuration";
            using var discoveryResp = await httpClient.GetAsync(discoveryUrl, cancellationToken);
            discoveryResp.EnsureSuccessStatusCode();
            var discoveryJson = await discoveryResp.Content.ReadAsStringAsync(cancellationToken);
            var discovery = JsonSerializer.Deserialize<OidcDiscoveryDocument>(discoveryJson)
                ?? throw new InvalidOperationException("Documento discovery OIDC inválido.");

            using var jwksResp = await httpClient.GetAsync(discovery.JwksUri, cancellationToken);
            jwksResp.EnsureSuccessStatusCode();
            var jwksJson = await jwksResp.Content.ReadAsStringAsync(cancellationToken);
            var jwks = JsonSerializer.Deserialize<JsonWebKeySetDocument>(jwksJson)
                ?? throw new InvalidOperationException("Documento JWKS inválido.");

            _cachedKeys = jwks.Keys;
            _expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);
            return _cachedKeys;
        }
        finally
        {
            _lock.Release();
        }
    }
}

public sealed record ValidatedJwtClaims(
    string Subject,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string> Scopes,
    string Audience,
    string Issuer);

public enum JwtValidationFailureReason
{
    None,
    MalformedToken,
    InvalidSignature,
    Expired,
    NotYetValid,
    InvalidIssuer,
    InvalidAudience,
    IdTokenRejected,
    MissingRequiredScope,
    MissingSubject,
    DependencyUnavailable
}

public sealed record JwtValidationResult(
    bool IsValid,
    ValidatedJwtClaims? Claims = null,
    JwtValidationFailureReason FailureReason = JwtValidationFailureReason.None,
    string? ErrorDetail = null);

/// <summary>
/// Validador JWT RS256 para G4 (acuerdos G1/G4):
/// verifica firma RSA contra JWKS, iss, aud exacto, exp, nbf, scope requerido y rechaza ID tokens.
/// </summary>
public sealed class JwtTokenValidator(
    IJwksProvider jwksProvider,
    IdentityValidationOptions options,
    TimeProvider? timeProvider = null)
{
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    public async Task<JwtValidationResult> ValidateAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return new(false, FailureReason: JwtValidationFailureReason.MalformedToken, ErrorDetail: "Token vacío.");
        }

        var parts = token.Split('.');
        if (parts.Length != 3)
        {
            return new(false, FailureReason: JwtValidationFailureReason.MalformedToken, ErrorDetail: "Formato JWT inválido.");
        }

        JsonElement headerDoc;
        JsonElement payloadDoc;
        byte[] signatureBytes;
        try
        {
            headerDoc = JsonDocument.Parse(Base64UrlDecode(parts[0])).RootElement;
            payloadDoc = JsonDocument.Parse(Base64UrlDecode(parts[1])).RootElement;
            signatureBytes = Base64UrlDecode(parts[2]);
        }
        catch
        {
            return new(false, FailureReason: JwtValidationFailureReason.MalformedToken, ErrorDetail: "No se pudo decodificar el JWT.");
        }

        var alg = headerDoc.TryGetProperty("alg", out var algEl) ? algEl.GetString() : null;
        if (!string.Equals(alg, "RS256", StringComparison.Ordinal))
        {
            return new(false, FailureReason: JwtValidationFailureReason.InvalidSignature, ErrorDetail: "Solo se admite firma RS256.");
        }

        var kid = headerDoc.TryGetProperty("kid", out var kidEl) ? kidEl.GetString() : null;

        IReadOnlyList<JsonWebKeyItem> keys;
        try
        {
            keys = await jwksProvider.GetSigningKeysAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            return new(false, FailureReason: JwtValidationFailureReason.DependencyUnavailable, ErrorDetail: $"No se pudo obtener JWKS de G1: {ex.Message}");
        }

        var signingInput = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");
        var matchingKeys = string.IsNullOrWhiteSpace(kid)
            ? keys
            : keys.Where(k => string.Equals(k.Kid, kid, StringComparison.Ordinal)).ToArray();

        if (matchingKeys.Count == 0 || !matchingKeys.Any(k => VerifyRs256(k, signingInput, signatureBytes)))
        {
            return new(false, FailureReason: JwtValidationFailureReason.InvalidSignature, ErrorDetail: "Firma RS256 inválida.");
        }

        // Rechazar explícitamente ID tokens (token_use=id o presencia de nonce sin scope de API)
        if (payloadDoc.TryGetProperty("token_use", out var tokenUseEl) &&
            string.Equals(tokenUseEl.GetString(), "id", StringComparison.OrdinalIgnoreCase))
        {
            return new(false, FailureReason: JwtValidationFailureReason.IdTokenRejected, ErrorDetail: "No se acepta un ID token como bearer de API.");
        }

        var expectedIssuer = options.Authority.TrimEnd('/');
        var iss = payloadDoc.TryGetProperty("iss", out var issEl) ? issEl.GetString()?.TrimEnd('/') : null;
        if (!string.Equals(iss, expectedIssuer, StringComparison.Ordinal))
        {
            return new(false, FailureReason: JwtValidationFailureReason.InvalidIssuer, ErrorDetail: "Emisor (iss) inválido.");
        }

        var audiences = ExtractStringOrArray(payloadDoc, "aud");
        if (!audiences.Contains(options.Audience, StringComparer.Ordinal))
        {
            return new(false, FailureReason: JwtValidationFailureReason.InvalidAudience, ErrorDetail: $"Audiencia inválida; se requiere '{options.Audience}'.");
        }

        var nowUnix = _time.GetUtcNow().ToUnixTimeSeconds();
        if (!payloadDoc.TryGetProperty("exp", out var expEl) || !expEl.TryGetInt64(out var exp) || nowUnix >= exp)
        {
            return new(false, FailureReason: JwtValidationFailureReason.Expired, ErrorDetail: "El token ha caducado.");
        }

        if (payloadDoc.TryGetProperty("nbf", out var nbfEl) && nbfEl.TryGetInt64(out var nbf) && nowUnix < nbf)
        {
            return new(false, FailureReason: JwtValidationFailureReason.NotYetValid, ErrorDetail: "El token aún no es válido (nbf).");
        }

        var scopes = ExtractScopes(payloadDoc);
        if (!string.IsNullOrWhiteSpace(options.RequiredScope) &&
            !scopes.Contains(options.RequiredScope, StringComparer.Ordinal))
        {
            return new(false, FailureReason: JwtValidationFailureReason.MissingRequiredScope, ErrorDetail: $"Falta el scope requerido '{options.RequiredScope}'.");
        }

        var sub = payloadDoc.TryGetProperty("sub", out var subEl) ? subEl.GetString() : null;
        if (string.IsNullOrWhiteSpace(sub))
        {
            return new(false, FailureReason: JwtValidationFailureReason.MissingSubject, ErrorDetail: "El token no contiene el claim 'sub'.");
        }

        var roles = ExtractStringOrArray(payloadDoc, "roles")
            .Concat(ExtractStringOrArray(payloadDoc, "role"))
            .Concat(ExtractStringOrArray(payloadDoc, "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var permissions = ExtractStringOrArray(payloadDoc, "permissions");

        return new(
            true,
            new ValidatedJwtClaims(sub, roles, permissions, scopes, options.Audience, iss!),
            JwtValidationFailureReason.None);
    }

    private static bool VerifyRs256(JsonWebKeyItem key, byte[] data, byte[] signature)
    {
        if (!string.Equals(key.Kty, "RSA", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        try
        {
            using var rsa = RSA.Create();
            rsa.ImportParameters(new RSAParameters
            {
                Modulus = Base64UrlDecode(key.N),
                Exponent = Base64UrlDecode(key.E)
            });
            return rsa.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        }
        catch
        {
            return false;
        }
    }

    private static IReadOnlyList<string> ExtractScopes(JsonElement payload)
    {
        if (!payload.TryGetProperty("scope", out var scopeEl))
        {
            return [];
        }

        if (scopeEl.ValueKind == JsonValueKind.String)
        {
            var raw = scopeEl.GetString() ?? string.Empty;
            return raw.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        return ExtractStringOrArray(payload, "scope");
    }

    private static IReadOnlyList<string> ExtractStringOrArray(JsonElement payload, string propertyName)
    {
        if (!payload.TryGetProperty(propertyName, out var el))
        {
            return [];
        }

        if (el.ValueKind == JsonValueKind.String)
        {
            var v = el.GetString();
            return string.IsNullOrWhiteSpace(v) ? [] : [v];
        }

        if (el.ValueKind == JsonValueKind.Array)
        {
            var list = new List<string>();
            foreach (var item in el.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    var s = item.GetString();
                    if (!string.IsNullOrWhiteSpace(s))
                    {
                        list.Add(s);
                    }
                }
            }
            return list;
        }

        return [];
    }

    public static byte[] Base64UrlDecode(string input)
    {
        var s = input.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }
        return Convert.FromBase64String(s);
    }

    public static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
