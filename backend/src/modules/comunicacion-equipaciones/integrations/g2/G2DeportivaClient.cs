using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using ComunicacionEquipaciones.Api.Integrations.Auth;

namespace ComunicacionEquipaciones.Api.Integrations.G2;

public sealed record G2UserScopeResponse(
    [property: JsonPropertyName("userId")] string UserId,
    [property: JsonPropertyName("teamIds")] IReadOnlyList<string> TeamIds,
    [property: JsonPropertyName("athleteIds")] IReadOnlyList<string> AthleteIds);

public sealed record G2ActividadSummary(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("tipo")] string Tipo,
    [property: JsonPropertyName("teamId")] string TeamId,
    [property: JsonPropertyName("startsAt")] DateTimeOffset StartsAt,
    [property: JsonPropertyName("endsAt")] DateTimeOffset EndsAt,
    [property: JsonPropertyName("location")] string Location,
    [property: JsonPropertyName("status")] string Status);

public sealed record G2FieldChange(
    [property: JsonPropertyName("previousValue")] string? PreviousValue,
    [property: JsonPropertyName("newValue")] string? NewValue);

public sealed record G2EventChanges(
    [property: JsonPropertyName("startsAt")] G2FieldChange? StartsAt = null,
    [property: JsonPropertyName("location")] G2FieldChange? Location = null);

public sealed record G2IntegrationEvent(
    [property: JsonPropertyName("eventId")] string EventId,
    [property: JsonPropertyName("eventType")] string EventType,
    [property: JsonPropertyName("occurredAt")] DateTimeOffset OccurredAt,
    [property: JsonPropertyName("activityId")] string ActivityId,
    [property: JsonPropertyName("teamIds")] IReadOnlyList<string> TeamIds,
    [property: JsonPropertyName("recipientUserIds")] IReadOnlyList<string> RecipientUserIds,
    [property: JsonPropertyName("changes")] G2EventChanges Changes);

public sealed record G2IntegrationEventsPage(
    [property: JsonPropertyName("items")] IReadOnlyList<G2IntegrationEvent> Items,
    [property: JsonPropertyName("nextCursor")] string? NextCursor);

public sealed record G2CursorExpiredProblem(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("resumeCursor")] string? ResumeCursor);

public sealed record G2EventsFeedResult(
    bool IsCursorExpired,
    IReadOnlyList<G2IntegrationEvent> Items,
    string? NextCursor,
    string? ResumeCursor);

/// <summary>
/// Cliente REST de G4 hacia G2 (Gestión Deportiva) usando g4-service (audiencia deportiva-api).
/// </summary>
public interface IG2DeportivaClient
{
    Task<G2UserScopeResponse> GetUserScopeAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<G2ActividadSummary>> GetActividadesAsync(DateTimeOffset fechaDesde, DateTimeOffset fechaHasta, CancellationToken cancellationToken = default);
    Task<G2EventsFeedResult> GetIntegrationEventsAsync(string? cursor, int limit = 100, CancellationToken cancellationToken = default);
}

public sealed class HttpG2DeportivaClient(
    HttpClient httpClient,
    IServiceTokenProvider tokenProvider) : IG2DeportivaClient
{
    public const string Audience = "deportiva-api";
    public const string Scope = "deportiva.api";

    public async Task<G2UserScopeResponse> GetUserScopeAsync(string userId, CancellationToken cancellationToken = default)
    {
        var token = await tokenProvider.GetAccessTokenAsync(Audience, Scope, cancellationToken);
        using var req = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/deportiva/users/{Uri.EscapeDataString(userId)}/scope");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var resp = await httpClient.SendAsync(req, cancellationToken);
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<G2UserScopeResponse>(body)
            ?? throw new InvalidOperationException("Respuesta vacía de G2 scope.");
    }

    public async Task<IReadOnlyList<G2ActividadSummary>> GetActividadesAsync(
        DateTimeOffset fechaDesde,
        DateTimeOffset fechaHasta,
        CancellationToken cancellationToken = default)
    {
        var token = await tokenProvider.GetAccessTokenAsync(Audience, Scope, cancellationToken);
        var url = $"/api/v1/deportiva/actividades?fechaDesde={Uri.EscapeDataString(fechaDesde.ToString("yyyy-MM-dd"))}&fechaHasta={Uri.EscapeDataString(fechaHasta.ToString("yyyy-MM-dd"))}";
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var resp = await httpClient.SendAsync(req, cancellationToken);
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadAsStringAsync(cancellationToken);
        var trimmed = body.TrimStart();
        if (trimmed.StartsWith('['))
        {
            return JsonSerializer.Deserialize<List<G2ActividadSummary>>(body) ?? [];
        }

        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.TryGetProperty("activities", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            return JsonSerializer.Deserialize<List<G2ActividadSummary>>(arr.GetRawText()) ?? [];
        }
        return [];
    }

    public async Task<G2EventsFeedResult> GetIntegrationEventsAsync(
        string? cursor,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var clampedLimit = Math.Clamp(limit, 1, 500);
        var token = await tokenProvider.GetAccessTokenAsync(Audience, Scope, cancellationToken);
        var query = string.IsNullOrWhiteSpace(cursor)
            ? $"/api/v1/deportiva/integration/events?limit={clampedLimit}"
            : $"/api/v1/deportiva/integration/events?cursor={Uri.EscapeDataString(cursor)}&limit={clampedLimit}";

        using var req = new HttpRequestMessage(HttpMethod.Get, query);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var resp = await httpClient.SendAsync(req, cancellationToken);
        var body = await resp.Content.ReadAsStringAsync(cancellationToken);

        if (resp.StatusCode == HttpStatusCode.Gone)
        {
            var expired = JsonSerializer.Deserialize<G2CursorExpiredProblem>(body);
            if (expired is not null && string.Equals(expired.Code, "EVENT_CURSOR_EXPIRED", StringComparison.Ordinal))
            {
                return new G2EventsFeedResult(true, [], null, expired.ResumeCursor);
            }
        }

        resp.EnsureSuccessStatusCode();
        var page = JsonSerializer.Deserialize<G2IntegrationEventsPage>(body)
            ?? throw new InvalidOperationException("Respuesta inválida del feed de eventos de G2.");

        return new G2EventsFeedResult(false, page.Items, page.NextCursor, null);
    }
}
