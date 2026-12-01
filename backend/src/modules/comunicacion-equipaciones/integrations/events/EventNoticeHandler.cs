using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ComunicacionEquipaciones.Api.Domain;

namespace ComunicacionEquipaciones.Api.Integrations.Events;

/// <summary>
/// Puerto de persistencia de avisos para desacoplar la lógica de Juan Carlos (US2)
/// del DbContext de EF Core que implementa Carlota (T014).
/// Cuando el DbContext esté creado, solo habrá que registrar una implementación
/// respaldada por EF Core con índice único en (Origen, ClaveIdempotencia).
/// </summary>
public interface IAvisoRepository
{
    Task<Aviso?> FindByIdempotencyKeyAsync(
        AvisoOrigen origen,
        string claveIdempotencia,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Persiste el aviso y su clave de idempotencia de forma atómica en una única transacción local.
    /// </summary>
    Task AddAsync(Aviso aviso, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Aviso>> GetAllAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Repositorio en memoria thread-safe para pruebas unitarias, integración simulada y desarrollo
/// previo a conectar la base de datos EF Core de Carlota.
/// </summary>
public sealed class InMemoryAvisoRepository : IAvisoRepository
{
    private readonly object _sync = new();
    private readonly List<Aviso> _avisos = [];

    public InMemoryAvisoRepository(IEnumerable<Aviso>? seed = null)
    {
        if (seed is not null)
        {
            _avisos.AddRange(seed);
        }
    }

    public Task<Aviso?> FindByIdempotencyKeyAsync(
        AvisoOrigen origen,
        string claveIdempotencia,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            var found = _avisos.FirstOrDefault(a =>
                a.Origen == origen &&
                string.Equals(a.ClaveIdempotencia, claveIdempotencia, StringComparison.Ordinal));
            return Task.FromResult(found);
        }
    }

    public Task AddAsync(Aviso aviso, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (aviso.ClaveIdempotencia is not null)
            {
                var duplicate = _avisos.Any(a =>
                    a.Origen == aviso.Origen &&
                    string.Equals(a.ClaveIdempotencia, aviso.ClaveIdempotencia, StringComparison.Ordinal));

                if (duplicate)
                {
                    throw new InvalidOperationException(
                        $"Violación de unicidad en (origen={aviso.Origen}, claveIdempotencia={aviso.ClaveIdempotencia}).");
                }
            }

            _avisos.Add(aviso);
            return Task.CompletedTask;
        }
    }

    public Task<IReadOnlyList<Aviso>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            return Task.FromResult<IReadOnlyList<Aviso>>(_avisos.ToArray());
        }
    }
}

public enum EventProcessingStatus
{
    Created,
    DuplicateIgnored,
    ConflictPayloadMismatch,
    InvalidContract
}

public sealed record EventProcessingResult(
    EventProcessingStatus Status,
    Aviso? Aviso,
    string? ErrorCode = null,
    string? ErrorDetail = null)
{
    public static EventProcessingResult Created(Aviso aviso) =>
        new(EventProcessingStatus.Created, aviso);

    public static EventProcessingResult DuplicateIgnored(Aviso existing) =>
        new(EventProcessingStatus.DuplicateIgnored, existing);

    public static EventProcessingResult Conflict(string detail) =>
        new(EventProcessingStatus.ConflictPayloadMismatch, null, "g4.state.conflict", detail);

    public static EventProcessingResult InvalidContract(string detail) =>
        new(EventProcessingStatus.InvalidContract, null, "g4.validation.invalid", detail);
}

/// <summary>
/// Manejador neutro de transporte para eventos evento.cambiado (G2) y cuota.vence (G3) (T035).
/// Garantiza idempotencia por (origen, eventId) y detecta reutilización con payload distinto.
/// </summary>
public sealed class EventNoticeHandler
{
    private readonly IAvisoRepository _repository;
    private readonly EventNoticeMappingOptions _mapping;
    private readonly TimeProvider _timeProvider;

    public EventNoticeHandler(
        IAvisoRepository repository,
        EventNoticeMappingOptions? mapping = null,
        TimeProvider? timeProvider = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _mapping = mapping ?? EventNoticeMappingOptions.DefaultDevelopment;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<EventProcessingResult> HandleEventoCambiadoAsync(
        EventoCambiadoV1 evento,
        CancellationToken cancellationToken = default)
    {
        if (evento is null ||
            string.IsNullOrWhiteSpace(evento.EventId) ||
            string.IsNullOrWhiteSpace(evento.Texto) ||
            evento.Destinatarios is null ||
            evento.Destinatarios.Count == 0 ||
            evento.Destinatarios.Any(string.IsNullOrWhiteSpace))
        {
            return EventProcessingResult.InvalidContract(
                "El evento evento.cambiado requiere eventId, texto y destinatarios explícitos.");
        }

        var destinatariosNormalizados = evento.Destinatarios
            .Select(d => d.Trim())
            .Distinct(StringComparer.Ordinal)
            .OrderBy(d => d, StringComparer.Ordinal)
            .ToArray();

        var payloadHash = ComputeHash(
            $"g2|{evento.EventId.Trim()}|{string.Join(",", destinatariosNormalizados)}|{evento.Texto.Trim()}");

        var existing = await _repository.FindByIdempotencyKeyAsync(
            AvisoOrigen.EventoG2,
            evento.EventId.Trim(),
            cancellationToken);

        if (existing is not null)
        {
            if (string.Equals(existing.PayloadHash, payloadHash, StringComparison.Ordinal))
            {
                return EventProcessingResult.DuplicateIgnored(existing);
            }

            return EventProcessingResult.Conflict(
                $"El eventId '{evento.EventId}' de evento_g2 ya fue procesado con un payload distinto.");
        }

        var aviso = Aviso.CrearDesdeEvento(
            id: $"avi-{Guid.NewGuid():N}",
            titulo: _mapping.EventoCambiadoTitulo,
            mensaje: evento.Texto.Trim(),
            prioridad: _mapping.EventoCambiadoPrioridad,
            tipo: AvisoTipo.Actividad,
            origen: AvisoOrigen.EventoG2,
            claveIdempotencia: evento.EventId.Trim(),
            payloadHash: payloadHash,
            userIdsDestino: destinatariosNormalizados,
            creadoEn: _timeProvider.GetUtcNow());

        await _repository.AddAsync(aviso, cancellationToken);
        return EventProcessingResult.Created(aviso);
    }

    public async Task<EventProcessingResult> HandleCuotaVenceAsync(
        CuotaVenceV1 evento,
        CancellationToken cancellationToken = default)
    {
        if (evento is null ||
            string.IsNullOrWhiteSpace(evento.EventId) ||
            string.IsNullOrWhiteSpace(evento.UserId) ||
            evento.Fecha == default)
        {
            return EventProcessingResult.InvalidContract(
                "El evento cuota.vence requiere eventId, userId y fecha ISO 8601 válida.");
        }

        var userId = evento.UserId.Trim();
        var fechaIso = evento.Fecha.ToString("O", CultureInfo.InvariantCulture);
        var payloadHash = ComputeHash($"g3|{evento.EventId.Trim()}|{userId}|{fechaIso}");

        var existing = await _repository.FindByIdempotencyKeyAsync(
            AvisoOrigen.EventoG3,
            evento.EventId.Trim(),
            cancellationToken);

        if (existing is not null)
        {
            if (string.Equals(existing.PayloadHash, payloadHash, StringComparison.Ordinal))
            {
                return EventProcessingResult.DuplicateIgnored(existing);
            }

            return EventProcessingResult.Conflict(
                $"El eventId '{evento.EventId}' de evento_g3 ya fue procesado con un payload distinto.");
        }

        var fechaLegible = evento.Fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var mensaje = $"Tu cuota del club tiene fecha de vencimiento el {fechaLegible}.";

        var aviso = Aviso.CrearDesdeEvento(
            id: $"avi-{Guid.NewGuid():N}",
            titulo: _mapping.CuotaVenceTitulo,
            mensaje: mensaje,
            prioridad: _mapping.CuotaVencePrioridad,
            tipo: AvisoTipo.CuotaVence,
            origen: AvisoOrigen.EventoG3,
            claveIdempotencia: evento.EventId.Trim(),
            payloadHash: payloadHash,
            userIdsDestino: [userId],
            creadoEn: _timeProvider.GetUtcNow());

        await _repository.AddAsync(aviso, cancellationToken);
        return EventProcessingResult.Created(aviso);
    }

    private static string ComputeHash(string canonicalInput)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(canonicalInput));
        return Convert.ToHexString(bytes);
    }
}
