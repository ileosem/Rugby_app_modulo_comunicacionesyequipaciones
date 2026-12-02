using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Integrations.Events;
using Microsoft.EntityFrameworkCore;

namespace ComunicacionEquipaciones.Api.Persistence;

/// <summary>
/// Implementación EF Core de IAvisoRepository respaldada por la base de datos de G4.
/// </summary>
public sealed class EfAvisoRepository(ComunicacionEquipacionesDbContext db) : IAvisoRepository
{
    public async Task<Aviso?> FindByIdempotencyKeyAsync(
        AvisoOrigen origen,
        string claveIdempotencia,
        CancellationToken cancellationToken = default) =>
        await db.Avisos
            .AsNoTracking()
            .FirstOrDefaultAsync(
                a => a.Origen == origen && a.ClaveIdempotencia == claveIdempotencia,
                cancellationToken);

    public async Task AddAsync(Aviso aviso, CancellationToken cancellationToken = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Avisos.Add(aviso);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Aviso>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Avisos
            .AsNoTracking()
            .ToListAsync(cancellationToken);
}
