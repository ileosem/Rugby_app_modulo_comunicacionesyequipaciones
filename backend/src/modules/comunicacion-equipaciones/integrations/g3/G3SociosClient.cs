using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ComunicacionEquipaciones.Api.Integrations.Auth;

namespace ComunicacionEquipaciones.Api.Integrations.G3;

public sealed record G3ResolveRecipientsRequest(
    [property: JsonPropertyName("cohortId")] string CohortId,
    [property: JsonPropertyName("asOf")] DateTimeOffset AsOf);

public sealed record G3ResolveRecipientsResponse(
    [property: JsonPropertyName("cohortId")] string CohortId,
    [property: JsonPropertyName("resolvedAt")] DateTimeOffset ResolvedAt,
    [property: JsonPropertyName("recipientUserIds")] IReadOnlyList<string> RecipientUserIds);

public sealed record G3CuotaVenceEvent(
    [property: JsonPropertyName("eventId")] string EventId,
    [property: JsonPropertyName("eventType")] string EventType,
    [property: JsonPropertyName("occurredAt")] DateTimeOffset OccurredAt,
    [property: JsonPropertyName("userId")] string UserId,
    [property: JsonPropertyName("dueId")] string DueId,
    [property: JsonPropertyName("dueAt")] DateTimeOffset DueAt);

public sealed record G3IntegrationEventsPage(
    [property: JsonPropertyName("items")] IReadOnlyList<G3CuotaVenceEvent> Items,
    [property: JsonPropertyName("nextCursor")] string? NextCursor);

public sealed record G3CursorExpiredProblem(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("resumeCursor")] string? ResumeCursor);

public sealed record G3EventsFeedResult(
    bool IsCursorExpired,
    IReadOnlyList<G3CuotaVenceEvent> Items,
    string? NextCursor,
    string? ResumeCursor);

public sealed record G3DueNotificationStatusResponse(
    [property: JsonPropertyName("dueId")] string DueId,
    [property: JsonPropertyName("userId")] string UserId,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("dueAt")] DateTimeOffset DueAt,
    [property: JsonPropertyName("amount")] decimal Amount,
    [property: JsonPropertyName("currency")] string Currency);

public sealed record G3DueNotificationCandidate(
    [property: JsonPropertyName("dueId")] string DueId,
    [property: JsonPropertyName("userId")] string UserId,
    [property: JsonPropertyName("dueAt")] DateTimeOffset DueAt,
    [property: JsonPropertyName("status")] string? Status = null,
    [property: JsonPropertyName("amount")] decimal? Amount = null,
    [property: JsonPropertyName("currency")] string? Currency = null);

public sealed record G3NotificationCandidatesPage(
    [property: JsonPropertyName("items")] IReadOnlyList<G3DueNotificationCandidate> Items);

/// <summary>
/// Cliente REST de G4 hacia G3 (Socios y Cuotas) usando g4-service (audiencia socios-api).
/// </summary>
public interface IG3SociosClient
{
    Task<G3ResolveRecipientsResponse> ResolveRecipientsAsync(string cohortId, DateTimeOffset asOf, CancellationToken cancellationToken = default);
    Task<G3EventsFeedResult> GetIntegrationEventsAsync(string? cursor, int limit = 100, CancellationToken cancellationToken = default);
    Task<G3DueNotificationStatusResponse> GetDueNotificationStatusAsync(string dueId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<G3DueNotificationCandidate>> GetDueNotificationCandidatesAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default);
}

public sealed class HttpG3SociosClient(
    HttpClient httpClient,
    IServiceTokenProvider tokenProvider) : IG3SociosClient
{
    public const string Audience = "socios-api";
    public const string Scope = "socios.api";

    public async Task<G3ResolveRecipientsResponse> ResolveRecipientsAsync(
        string cohortId,
        DateTimeOffset asOf,
        CancellationToken cancellationToken = default)
    {
        var token = await tokenProvider.GetAccessTokenAsync(Audience, Scope, cancellationToken);
        var json = JsonSerializer.Serialize(new G3ResolveRecipientsRequest(cohortId, asOf));
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/socios/integration/recipients/resolve")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var resp = await httpClient.SendAsync(req, cancellationToken);
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<G3ResolveRecipientsResponse>(body)
            ?? throw new InvalidOperationException("Respuesta inválida de G3 recipients/resolve.");
    }

    public async Task<G3EventsFeedResult> GetIntegrationEventsAsync(
        string? cursor,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var clampedLimit = Math.Clamp(limit, 1, 500);
        var token = await tokenProvider.GetAccessTokenAsync(Audience, Scope, cancellationToken);
        var query = string.IsNullOrWhiteSpace(cursor)
            ? $"/api/v1/socios/integration/events?limit={clampedLimit}"
            : $"/api/v1/socios/integration/events?cursor={Uri.EscapeDataString(cursor)}&limit={clampedLimit}";

        using var req = new HttpRequestMessage(HttpMethod.Get, query);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var resp = await httpClient.SendAsync(req, cancellationToken);
        var body = await resp.Content.ReadAsStringAsync(cancellationToken);

        if (resp.StatusCode == HttpStatusCode.Gone)
        {
            var expired = JsonSerializer.Deserialize<G3CursorExpiredProblem>(body);
            if (expired is not null && string.Equals(expired.Code, "EVENT_CURSOR_EXPIRED", StringComparison.Ordinal))
            {
                return new G3EventsFeedResult(true, [], null, expired.ResumeCursor);
            }
        }

        resp.EnsureSuccessStatusCode();
        var page = JsonSerializer.Deserialize<G3IntegrationEventsPage>(body)
            ?? throw new InvalidOperationException("Respuesta inválida del feed de eventos de G3.");

        return new G3EventsFeedResult(false, page.Items, page.NextCursor, null);
    }

    public async Task<G3DueNotificationStatusResponse> GetDueNotificationStatusAsync(
        string dueId,
        CancellationToken cancellationToken = default)
    {
        var token = await tokenProvider.GetAccessTokenAsync(Audience, Scope, cancellationToken);
        using var req = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/socios/integration/dues/{Uri.EscapeDataString(dueId)}/notification-status");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var resp = await httpClient.SendAsync(req, cancellationToken);
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<G3DueNotificationStatusResponse>(body)
            ?? throw new InvalidOperationException("Respuesta inválida de G3 notification-status.");
    }

    public async Task<IReadOnlyList<G3DueNotificationCandidate>> GetDueNotificationCandidatesAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default)
    {
        var token = await tokenProvider.GetAccessTokenAsync(Audience, Scope, cancellationToken);
        var url = $"/api/v1/socios/integration/dues/notification-candidates?from={Uri.EscapeDataString(from.ToString("O"))}&to={Uri.EscapeDataString(to.ToString("O"))}";
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var resp = await httpClient.SendAsync(req, cancellationToken);
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadAsStringAsync(cancellationToken);
        var page = JsonSerializer.Deserialize<G3NotificationCandidatesPage>(body);
        return page?.Items ?? [];
    }
}
