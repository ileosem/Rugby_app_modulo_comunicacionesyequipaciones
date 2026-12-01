namespace ComunicacionEquipaciones.Api.Integrations.Events;

/// <summary>
/// Abstracción neutra de transporte para recibir eventos de G2 y G3 (T035).
/// Permite operar con el emisor simulado en memoria durante Fase A y conectar
/// Azure Service Bus o webhooks HTTP en Sprint 3 sin tocar la lógica de negocio.
/// </summary>
public interface IEventTransportAdapter
{
    Task<EventProcessingResult> DispatchEventoCambiadoAsync(
        EventEnvelope<EventoCambiadoV1> envelope,
        CancellationToken cancellationToken = default);

    Task<EventProcessingResult> DispatchCuotaVenceAsync(
        EventEnvelope<CuotaVenceV1> envelope,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Adaptador de transporte en memoria/simulado para desarrollo, pruebas y demo
/// cuando no exista todavía un bus compartido entre G2, G3 y G4 (Doc 04, punto 4).
/// </summary>
public sealed class InMemoryEventTransportAdapter : IEventTransportAdapter
{
    private readonly EventNoticeHandler _handler;

    public InMemoryEventTransportAdapter(EventNoticeHandler handler)
    {
        _handler = handler ?? throw new ArgumentNullException(nameof(handler));
    }

    public Task<EventProcessingResult> DispatchEventoCambiadoAsync(
        EventEnvelope<EventoCambiadoV1> envelope,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(envelope.EventName, EventContractNames.EventoCambiado, StringComparison.Ordinal))
        {
            return Task.FromResult(EventProcessingResult.InvalidContract(
                $"Nombre de evento inesperado '{envelope.EventName}'. Se esperaba '{EventContractNames.EventoCambiado}'."));
        }

        if (!string.Equals(envelope.SchemaVersion, EventContractNames.SchemaVersion, StringComparison.Ordinal))
        {
            return Task.FromResult(EventProcessingResult.InvalidContract(
                $"Versión de esquema no soportada '{envelope.SchemaVersion}'."));
        }

        return _handler.HandleEventoCambiadoAsync(envelope.Payload, cancellationToken);
    }

    public Task<EventProcessingResult> DispatchCuotaVenceAsync(
        EventEnvelope<CuotaVenceV1> envelope,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(envelope.EventName, EventContractNames.CuotaVence, StringComparison.Ordinal))
        {
            return Task.FromResult(EventProcessingResult.InvalidContract(
                $"Nombre de evento inesperado '{envelope.EventName}'. Se esperaba '{EventContractNames.CuotaVence}'."));
        }

        if (!string.Equals(envelope.SchemaVersion, EventContractNames.SchemaVersion, StringComparison.Ordinal))
        {
            return Task.FromResult(EventProcessingResult.InvalidContract(
                $"Versión de esquema no soportada '{envelope.SchemaVersion}'."));
        }

        return _handler.HandleCuotaVenceAsync(envelope.Payload, cancellationToken);
    }
}
