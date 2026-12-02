using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ComunicacionEquipaciones.Api.Integrations.Auth;

namespace ComunicacionEquipaciones.Api.Integrations.G1;

public sealed record G1ContactChannel(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("address")] string Address,
    [property: JsonPropertyName("verified")] bool Verified,
    [property: JsonPropertyName("consentedAt")] DateTimeOffset? ConsentedAt);

public sealed record G1UserContactItem(
    [property: JsonPropertyName("userId")] string UserId,
    [property: JsonPropertyName("channels")] IReadOnlyList<G1ContactChannel> Channels);

public sealed record G1ContactsLookupRequest(
    [property: JsonPropertyName("purpose")] string Purpose,
    [property: JsonPropertyName("userIds")] IReadOnlyList<string> UserIds);

public sealed record G1ContactsLookupResponse(
    [property: JsonPropertyName("items")] IReadOnlyList<G1UserContactItem> Items);

/// <summary>
/// Cliente REST de G4 hacia G1 (Identidad) para consultar contactos verificados y consentidos.
/// G4 nunca almacena ni conserva una agenda local de contactos.
/// </summary>
public interface IG1ContactsClient
{
    Task<IReadOnlyList<G1UserContactItem>> LookupContactsAsync(
        IReadOnlyCollection<string> userIds,
        string purpose = "club-notification",
        CancellationToken cancellationToken = default);
}

public sealed class HttpG1ContactsClient(
    HttpClient httpClient,
    IServiceTokenProvider tokenProvider) : IG1ContactsClient
{
    public const string Audience = "identity-api";
    public const string Scope = "identity.api";
    public const int MaxBatchSize = 100;

    public async Task<IReadOnlyList<G1UserContactItem>> LookupContactsAsync(
        IReadOnlyCollection<string> userIds,
        string purpose = "club-notification",
        CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        var token = await tokenProvider.GetAccessTokenAsync(Audience, Scope, cancellationToken);
        var results = new List<G1UserContactItem>();

        foreach (var batch in userIds.Distinct(StringComparer.Ordinal).Chunk(MaxBatchSize))
        {
            var payload = JsonSerializer.Serialize(new G1ContactsLookupRequest(purpose, batch));
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/identity/contacts/lookup")
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var resp = await httpClient.SendAsync(req, cancellationToken);
            resp.EnsureSuccessStatusCode();
            var body = await resp.Content.ReadAsStringAsync(cancellationToken);
            var parsed = JsonSerializer.Deserialize<G1ContactsLookupResponse>(body);
            if (parsed?.Items is null)
            {
                continue;
            }

            // Garantizar en consumidor que solo se usan canales verificados y consentidos
            foreach (var item in parsed.Items)
            {
                var validChannels = item.Channels
                    .Where(c => c.Verified && c.ConsentedAt.HasValue && !string.IsNullOrWhiteSpace(c.Address))
                    .ToArray();

                if (validChannels.Length > 0)
                {
                    results.Add(new G1UserContactItem(item.UserId, validChannels));
                }
            }
        }

        return results;
    }
}
