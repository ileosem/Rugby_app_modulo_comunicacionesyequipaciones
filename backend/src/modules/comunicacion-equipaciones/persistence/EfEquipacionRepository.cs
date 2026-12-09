using ComunicacionEquipaciones.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ComunicacionEquipaciones.Api.Persistence;

/// <summary>
/// Contrato de persistencia para Equipacion, HistorialEquipacion e IncidenciaMaterial propiedad de G4.
/// Garantiza atomicidad entre cambios de estado de equipación y el historial append-only (T043/T046),
/// así como la independencia de estado al registrar incidencias (FR-013).
/// </summary>
public interface IEquipacionRepository
{
    Task<IReadOnlyList<Equipacion>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    Task<Equipacion?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HistorialEquipacion>> GetHistorialByEquipacionIdAsync(string equipacionId, CancellationToken cancellationToken = default);

    Task SaveStateTransitionAsync(Equipacion equipacion, HistorialEquipacion historial, CancellationToken cancellationToken = default);

    Task AddAsync(Equipacion equipacion, HistorialEquipacion? historialInicial = null, CancellationToken cancellationToken = default);

    Task DeleteAsync(Equipacion equipacion, CancellationToken cancellationToken = default);

    Task<IncidenciaMaterial?> GetIncidenciaByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IncidenciaMaterial>> GetIncidenciasByEquipacionIdAsync(string equipacionId, CancellationToken cancellationToken = default);

    Task AddIncidenciaAsync(IncidenciaMaterial incidencia, CancellationToken cancellationToken = default);

    Task UpdateIncidenciaAsync(IncidenciaMaterial incidencia, CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementación EF Core de IEquipacionRepository respaldada por la base de datos propia de G4.
/// </summary>
public sealed class EfEquipacionRepository(ComunicacionEquipacionesDbContext db) : IEquipacionRepository
{
    public async Task<IReadOnlyList<Equipacion>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default) =>
        await db.Equipaciones
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderBy(e => e.Id)
            .ToListAsync(cancellationToken);

    public async Task<Equipacion?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        await db.Equipaciones
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<HistorialEquipacion>> GetHistorialByEquipacionIdAsync(
        string equipacionId,
        CancellationToken cancellationToken = default)
    {
        var items = await db.HistorialEquipaciones
            .AsNoTracking()
            .Where(h => h.EquipacionId == equipacionId)
            .ToListAsync(cancellationToken);

        return items.OrderBy(h => h.CreadaEn).ThenBy(h => h.Id, StringComparer.Ordinal).ToArray();
    }

    public async Task SaveStateTransitionAsync(
        Equipacion equipacion,
        HistorialEquipacion historial,
        CancellationToken cancellationToken = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        if (db.Entry(equipacion).State == EntityState.Detached)
        {
            db.Equipaciones.Update(equipacion);
        }

        db.HistorialEquipaciones.Add(historial);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task AddAsync(
        Equipacion equipacion,
        HistorialEquipacion? historialInicial = null,
        CancellationToken cancellationToken = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Equipaciones.Add(equipacion);
        if (historialInicial is not null)
        {
            db.HistorialEquipaciones.Add(historialInicial);
        }
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task DeleteAsync(Equipacion equipacion, CancellationToken cancellationToken = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var historiales = await db.HistorialEquipaciones
            .Where(h => h.EquipacionId == equipacion.Id)
            .ToListAsync(cancellationToken);
        if (historiales.Count > 0)
        {
            db.HistorialEquipaciones.RemoveRange(historiales);
        }

        var incidencias = await db.IncidenciasMaterial
            .Where(i => i.EquipacionId == equipacion.Id)
            .ToListAsync(cancellationToken);
        if (incidencias.Count > 0)
        {
            db.IncidenciasMaterial.RemoveRange(incidencias);
        }

        db.Equipaciones.Remove(equipacion);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task<IncidenciaMaterial?> GetIncidenciaByIdAsync(string id, CancellationToken cancellationToken = default) =>
        await db.IncidenciasMaterial
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<IReadOnlyList<IncidenciaMaterial>> GetIncidenciasByEquipacionIdAsync(
        string equipacionId,
        CancellationToken cancellationToken = default)
    {
        var items = await db.IncidenciasMaterial
            .AsNoTracking()
            .Where(i => i.EquipacionId == equipacionId)
            .ToListAsync(cancellationToken);

        return items.OrderByDescending(i => i.CreadaEn).ThenBy(i => i.Id, StringComparer.Ordinal).ToArray();
    }

    public async Task AddIncidenciaAsync(IncidenciaMaterial incidencia, CancellationToken cancellationToken = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        db.IncidenciasMaterial.Add(incidencia);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task UpdateIncidenciaAsync(IncidenciaMaterial incidencia, CancellationToken cancellationToken = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        if (db.Entry(incidencia).State == EntityState.Detached)
        {
            db.IncidenciasMaterial.Update(incidencia);
        }

        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }
}

/// <summary>
/// Implementación en memoria para pruebas unitarias y de contrato sin dependencia de disco.
/// </summary>
public sealed class InMemoryEquipacionRepository : IEquipacionRepository
{
    private readonly List<Equipacion> _equipaciones = [];
    private readonly List<HistorialEquipacion> _historial = [];
    private readonly List<IncidenciaMaterial> _incidencias = [];
    private readonly object _gate = new();

    public InMemoryEquipacionRepository(
        IEnumerable<Equipacion>? equipaciones = null,
        IEnumerable<HistorialEquipacion>? historial = null,
        IEnumerable<IncidenciaMaterial>? incidencias = null)
    {
        if (equipaciones is not null)
        {
            _equipaciones.AddRange(equipaciones);
        }

        if (historial is not null)
        {
            _historial.AddRange(historial);
        }

        if (incidencias is not null)
        {
            _incidencias.AddRange(incidencias);
        }
    }

    public Task<IReadOnlyList<Equipacion>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var result = _equipaciones
                .Where(e => string.Equals(e.UserId, userId, StringComparison.Ordinal))
                .OrderBy(e => e.Id, StringComparer.Ordinal)
                .ToArray();
            return Task.FromResult<IReadOnlyList<Equipacion>>(result);
        }
    }

    public Task<Equipacion?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            return Task.FromResult(_equipaciones.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.Ordinal)));
        }
    }

    public Task AddAsync(
        Equipacion equipacion,
        HistorialEquipacion? historialInicial = null,
        CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _equipaciones.Add(equipacion);
            if (historialInicial is not null)
            {
                _historial.Add(historialInicial);
            }
            return Task.CompletedTask;
        }
    }

    public Task DeleteAsync(Equipacion equipacion, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _equipaciones.RemoveAll(e => string.Equals(e.Id, equipacion.Id, StringComparison.Ordinal));
            return Task.CompletedTask;
        }
    }

    public Task<IReadOnlyList<HistorialEquipacion>> GetHistorialByEquipacionIdAsync(
        string equipacionId,
        CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var result = _historial
                .Where(h => string.Equals(h.EquipacionId, equipacionId, StringComparison.Ordinal))
                .OrderBy(h => h.CreadaEn)
                .ThenBy(h => h.Id, StringComparer.Ordinal)
                .ToArray();
            return Task.FromResult<IReadOnlyList<HistorialEquipacion>>(result);
        }
    }

    public Task SaveStateTransitionAsync(
        Equipacion equipacion,
        HistorialEquipacion historial,
        CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var index = _equipaciones.FindIndex(e => string.Equals(e.Id, equipacion.Id, StringComparison.Ordinal));
            if (index >= 0)
            {
                _equipaciones[index] = equipacion;
            }
            else
            {
                _equipaciones.Add(equipacion);
            }

            _historial.Add(historial);
        }

        return Task.CompletedTask;
    }

    public Task<IncidenciaMaterial?> GetIncidenciaByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            return Task.FromResult(_incidencias.FirstOrDefault(i => string.Equals(i.Id, id, StringComparison.Ordinal)));
        }
    }

    public Task<IReadOnlyList<IncidenciaMaterial>> GetIncidenciasByEquipacionIdAsync(
        string equipacionId,
        CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var result = _incidencias
                .Where(i => string.Equals(i.EquipacionId, equipacionId, StringComparison.Ordinal))
                .OrderByDescending(i => i.CreadaEn)
                .ThenBy(i => i.Id, StringComparer.Ordinal)
                .ToArray();
            return Task.FromResult<IReadOnlyList<IncidenciaMaterial>>(result);
        }
    }

    public Task AddIncidenciaAsync(IncidenciaMaterial incidencia, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _incidencias.Add(incidencia);
        }

        return Task.CompletedTask;
    }

    public Task UpdateIncidenciaAsync(IncidenciaMaterial incidencia, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var index = _incidencias.FindIndex(i => string.Equals(i.Id, incidencia.Id, StringComparison.Ordinal));
            if (index >= 0)
            {
                _incidencias[index] = incidencia;
            }
        }

        return Task.CompletedTask;
    }
}
