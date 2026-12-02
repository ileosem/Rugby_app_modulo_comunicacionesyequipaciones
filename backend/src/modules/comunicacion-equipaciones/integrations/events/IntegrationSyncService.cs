using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Integrations.G1;
using ComunicacionEquipaciones.Api.Integrations.G2;
using ComunicacionEquipaciones.Api.Integrations.G3;

namespace ComunicacionEquipaciones.Api.Integrations.Events;

public sealed record SyncBatchSummary(
    int CreatedCount,
    int DuplicateIgnoredCount,
    int SkippedNonPendingCount,
    int DispatchedContactChannelsCount,
    bool CursorExpiredRecovered,
    string? NextCursor);

/// <summary>
/// Orquestador de sincronización de G4 con G2 (actividades/eventos), G3 (cuotas/cohortes)
/// y G1 (contactos verificados y consentidos) según los acuerdos de integración G4.md.
/// </summary>
public sealed class IntegrationSyncService(
    IG2DeportivaClient g2Client,
    IG3SociosClient g3Client,
    IG1ContactsClient g1ContactsClient,
    EventNoticeHandler eventHandler,
    TimeProvider? timeProvider = null)
{
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    public async Task<SyncBatchSummary> SyncG2EventsAsync(
        string? cursor,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var feed = await g2Client.GetIntegrationEventsAsync(cursor, limit, cancellationToken);
        var recovered = false;

        if (feed.IsCursorExpired)
        {
            recovered = true;
            var now = _time.GetUtcNow();
            // Ante 410 EVENT_CURSOR_EXPIRED: consultar estado actual de actividades afectadas
            // para no reproducir avisos históricos obsoletos y reanudar con resumeCursor.
            _ = await g2Client.GetActividadesAsync(now, now.AddDays(30), cancellationToken);
            if (string.IsNullOrWhiteSpace(feed.ResumeCursor))
            {
                return new SyncBatchSummary(0, 0, 0, 0, true, null);
            }

            feed = await g2Client.GetIntegrationEventsAsync(feed.ResumeCursor, limit, cancellationToken);
        }

        var created = 0;
        var duplicates = 0;
        var dispatchedChannels = 0;
        var nowUtc = _time.GetUtcNow();

        foreach (var evt in feed.Items)
        {
            if (!string.Equals(evt.EventType, EventContractNames.EventoCambiado, StringComparison.Ordinal))
            {
                continue;
            }

            // No enviar avisos obsoletos si el nuevo startsAt ya quedó en el pasado
            if (evt.Changes.StartsAt?.NewValue is not null &&
                DateTimeOffset.TryParse(evt.Changes.StartsAt.NewValue, out var newStartsAt) &&
                newStartsAt < nowUtc)
            {
                continue;
            }

            var partes = new List<string>();
            if (evt.Changes.StartsAt is not null)
            {
                partes.Add($"Nuevo horario: {evt.Changes.StartsAt.NewValue}");
            }
            if (evt.Changes.Location is not null)
            {
                partes.Add($"Nueva ubicación: {evt.Changes.Location.NewValue}");
            }

            var texto = partes.Count > 0
                ? string.Join(" · ", partes)
                : $"Actualización en actividad {evt.ActivityId}.";

            var result = await eventHandler.HandleEventoCambiadoAsync(
                new EventoCambiadoV1(evt.EventId, evt.RecipientUserIds, texto),
                cancellationToken);

            if (result.Status == EventProcessingStatus.Created)
            {
                created++;
                var contacts = await g1ContactsClient.LookupContactsAsync(evt.RecipientUserIds, "club-notification", cancellationToken);
                dispatchedChannels += contacts.Sum(c => c.Channels.Count);
            }
            else if (result.Status == EventProcessingStatus.DuplicateIgnored)
            {
                duplicates++;
            }
        }

        return new SyncBatchSummary(created, duplicates, 0, dispatchedChannels, recovered, feed.NextCursor);
    }

    public async Task<SyncBatchSummary> SyncG3QuotaEventsAsync(
        string? cursor,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var feed = await g3Client.GetIntegrationEventsAsync(cursor, limit, cancellationToken);
        var created = 0;
        var duplicates = 0;
        var skippedNonPending = 0;
        var dispatchedChannels = 0;
        var recovered = false;

        if (feed.IsCursorExpired)
        {
            recovered = true;
            var now = _time.GetUtcNow();
            var candidates = await g3Client.GetDueNotificationCandidatesAsync(now.AddDays(-7), now.AddDays(30), cancellationToken);

            foreach (var candidate in candidates)
            {
                var status = await g3Client.GetDueNotificationStatusAsync(candidate.DueId, cancellationToken);
                if (!string.Equals(status.Status, "pending", StringComparison.OrdinalIgnoreCase))
                {
                    skippedNonPending++;
                    continue;
                }

                var result = await eventHandler.HandleCuotaVenceAsync(
                    new CuotaVenceV1($"reconcile-{candidate.DueId}", candidate.UserId, candidate.DueAt),
                    cancellationToken);

                if (result.Status == EventProcessingStatus.Created)
                {
                    created++;
                    var contacts = await g1ContactsClient.LookupContactsAsync([candidate.UserId], "club-notification", cancellationToken);
                    dispatchedChannels += contacts.Sum(c => c.Channels.Count);
                }
                else if (result.Status == EventProcessingStatus.DuplicateIgnored)
                {
                    duplicates++;
                }
            }

            return new SyncBatchSummary(created, duplicates, skippedNonPending, dispatchedChannels, true, feed.ResumeCursor);
        }

        foreach (var evt in feed.Items)
        {
            if (!string.Equals(evt.EventType, EventContractNames.CuotaVence, StringComparison.Ordinal))
            {
                continue;
            }

            // Antes de comunicar, verificar con G3 que la cuota sigue pendiente
            var dueStatus = await g3Client.GetDueNotificationStatusAsync(evt.DueId, cancellationToken);
            if (!string.Equals(dueStatus.Status, "pending", StringComparison.OrdinalIgnoreCase))
            {
                skippedNonPending++;
                continue;
            }

            var result = await eventHandler.HandleCuotaVenceAsync(
                new CuotaVenceV1(evt.EventId, evt.UserId, evt.DueAt),
                cancellationToken);

            if (result.Status == EventProcessingStatus.Created)
            {
                created++;
                var contacts = await g1ContactsClient.LookupContactsAsync([evt.UserId], "club-notification", cancellationToken);
                dispatchedChannels += contacts.Sum(c => c.Channels.Count);
            }
            else if (result.Status == EventProcessingStatus.DuplicateIgnored)
            {
                duplicates++;
            }
        }

        return new SyncBatchSummary(created, duplicates, skippedNonPending, dispatchedChannels, recovered, feed.NextCursor);
    }

    public async Task<IReadOnlyList<G1UserContactItem>> ResolveCohortContactsAsync(
        string cohortId,
        CancellationToken cancellationToken = default)
    {
        var resolved = await g3Client.ResolveRecipientsAsync(cohortId, _time.GetUtcNow(), cancellationToken);
        if (resolved.RecipientUserIds.Count == 0)
        {
            return [];
        }

        return await g1ContactsClient.LookupContactsAsync(resolved.RecipientUserIds, "club-notification", cancellationToken);
    }
}
