using ComunicacionEquipaciones.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ComunicacionEquipaciones.Api.Persistence;

/// <summary>
/// Contrato de persistencia para las solicitudes públicas de contacto «Quiero unirme» propiedad de G4.
/// </summary>
public interface ISolicitudContactoRepository
{
    Task<IReadOnlyList<SolicitudContacto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<SolicitudContacto?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task AddAsync(SolicitudContacto solicitud, CancellationToken cancellationToken = default);

    Task UpdateAsync(SolicitudContacto solicitud, CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementación EF Core de ISolicitudContactoRepository respaldada por la base de datos propia de G4.
/// </summary>
public sealed class EfSolicitudContactoRepository(ComunicacionEquipacionesDbContext db) : ISolicitudContactoRepository
{
    public async Task<IReadOnlyList<SolicitudContacto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.SolicitudesContacto
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public async Task<SolicitudContacto?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        await db.SolicitudesContacto
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task AddAsync(SolicitudContacto solicitud, CancellationToken cancellationToken = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        db.SolicitudesContacto.Add(solicitud);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task UpdateAsync(SolicitudContacto solicitud, CancellationToken cancellationToken = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        if (db.Entry(solicitud).State == EntityState.Detached)
        {
            db.SolicitudesContacto.Update(solicitud);
        }

        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }
}

/// <summary>
/// Implementación en memoria para pruebas unitarias y de contrato sin dependencia de disco.
/// </summary>
public sealed class InMemorySolicitudContactoRepository : ISolicitudContactoRepository
{
    private readonly List<SolicitudContacto> _solicitudes = [];
    private readonly object _gate = new();

    public InMemorySolicitudContactoRepository(IEnumerable<SolicitudContacto>? seed = null)
    {
        if (seed is not null)
        {
            _solicitudes.AddRange(seed);
        }
    }

    public Task<IReadOnlyList<SolicitudContacto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<SolicitudContacto>>(_solicitudes.ToArray());
        }
    }

    public Task<SolicitudContacto?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            return Task.FromResult(_solicitudes.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.Ordinal)));
        }
    }

    public Task AddAsync(SolicitudContacto solicitud, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _solicitudes.Add(solicitud);
        }

        return Task.CompletedTask;
    }

    public Task UpdateAsync(SolicitudContacto solicitud, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var index = _solicitudes.FindIndex(s => string.Equals(s.Id, solicitud.Id, StringComparison.Ordinal));
            if (index >= 0)
            {
                _solicitudes[index] = solicitud;
            }
        }

        return Task.CompletedTask;
    }
}
