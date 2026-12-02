using ComunicacionEquipaciones.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ComunicacionEquipaciones.Api.Persistence;

/// <summary>
/// Contrato de persistencia para las publicaciones (Noticias y actos) propiedad de G4.
/// </summary>
public interface INoticiaRepository
{
    Task<IReadOnlyList<Noticia>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Noticia?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task AddAsync(Noticia noticia, CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementación EF Core de INoticiaRepository respaldada por la base de datos propia de G4.
/// </summary>
public sealed class EfNoticiaRepository(ComunicacionEquipacionesDbContext db) : INoticiaRepository
{
    public async Task<IReadOnlyList<Noticia>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Noticias
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public async Task<Noticia?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        await db.Noticias
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

    public async Task AddAsync(Noticia noticia, CancellationToken cancellationToken = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Noticias.Add(noticia);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }
}

/// <summary>
/// Implementación en memoria para pruebas unitarias y de contrato sin dependencia de disco.
/// </summary>
public sealed class InMemoryNoticiaRepository : INoticiaRepository
{
    private readonly List<Noticia> _noticias = [];
    private readonly object _gate = new();

    public InMemoryNoticiaRepository(IEnumerable<Noticia>? seed = null)
    {
        if (seed is not null)
        {
            _noticias.AddRange(seed);
        }
    }

    public Task<IReadOnlyList<Noticia>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<Noticia>>(_noticias.ToArray());
        }
    }

    public Task<Noticia?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            return Task.FromResult(_noticias.FirstOrDefault(n => string.Equals(n.Id, id, StringComparison.Ordinal)));
        }
    }

    public Task AddAsync(Noticia noticia, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _noticias.Add(noticia);
        }

        return Task.CompletedTask;
    }
}
