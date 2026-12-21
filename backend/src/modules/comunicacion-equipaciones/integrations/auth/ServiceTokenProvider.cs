using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using ComunicacionEquipaciones.Api.Validation;

namespace ComunicacionEquipaciones.Api.Integrations.Auth;

/// <summary>
/// Proveedor de tokens de servicio para g4-service (Client Credentials).
/// Obtiene y cachea un access token independiente por API/audiencia y scope.
/// Nunca expone secretos en el navegador ni mezcla audiencias entre APIs.
/// </summary>
public interface IServiceTokenProvider
{
    Task<string> GetAccessTokenAsync(string targetAudience, string scope, CancellationToken cancellationToken = default);
}

internal sealed record TokenEndpointResponse(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("expires_in")] int ExpiresIn);

public sealed class OAuthClientCredentialsTokenProvider(
    HttpClient httpClient,
    IdentityValidationOptions options,
    TimeProvider? timeProvider = null) : IServiceTokenProvider
{
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;
    private readonly ConcurrentDictionary<string, (string Token, DateTimeOffset ExpiresAt)> _cache = new(StringComparer.Ordinal);

    public async Task<string> GetAccessTokenAsync(string targetAudience, string scope, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(targetAudience))
        {
            throw new ArgumentException("La audiencia destino es obligatoria.", nameof(targetAudience));
        }

        if (string.IsNullOrWhiteSpace(scope))
        {
            throw new ArgumentException("El scope es obligatorio.", nameof(scope));
        }

        var cacheKey = $"{targetAudience}|{scope}";
        var now = _time.GetUtcNow();
        if (_cache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAt > now.AddSeconds(30))
        {
            return cached.Token;
        }

        if (string.IsNullOrWhiteSpace(options.ClientId) || string.IsNullOrWhiteSpace(options.ClientSecret))
        {
            throw new InvalidOperationException("Las credenciales de g4-service (Identity:ClientId / Identity:ClientSecret) deben configurarse por entorno.");
        }

        var discoveryUrl = $"{options.Authority.TrimEnd('/')}/.well-known/openid-configuration";
        using var discoveryResp = await httpClient.GetAsync(discoveryUrl, cancellationToken);
        discoveryResp.EnsureSuccessStatusCode();
        var discovery = JsonSerializer.Deserialize<OidcDiscoveryDocument>(
            await discoveryResp.Content.ReadAsStringAsync(cancellationToken))
            ?? throw new InvalidOperationException("Discovery OIDC inválido.");

        // OpenIddict en G1 deriva el claim 'aud' a partir del 'scope' (ID2195 rechaza 'audience' en client_credentials).
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = options.ClientId,
            ["client_secret"] = options.ClientSecret,
            ["scope"] = scope
        });

        using var tokenResp = await httpClient.PostAsync(discovery.TokenEndpoint, form, cancellationToken);
        tokenResp.EnsureSuccessStatusCode();
        var payload = JsonSerializer.Deserialize<TokenEndpointResponse>(
            await tokenResp.Content.ReadAsStringAsync(cancellationToken))
            ?? throw new InvalidOperationException("Respuesta de token_endpoint inválida.");

        var expiresAt = now.AddSeconds(Math.Max(60, payload.ExpiresIn));
        _cache[cacheKey] = (payload.AccessToken, expiresAt);
        return payload.AccessToken;
    }
}
