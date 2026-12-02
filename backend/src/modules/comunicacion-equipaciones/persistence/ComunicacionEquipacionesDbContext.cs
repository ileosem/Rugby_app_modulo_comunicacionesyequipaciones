using System.Text.Json;
using ComunicacionEquipaciones.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ComunicacionEquipaciones.Api.Persistence;

/// <summary>
/// DbContext propietario de G4 (T014).
/// Expone las entidades de G4 exclusivamente a través de la API REST de G4.
/// </summary>
public sealed class ComunicacionEquipacionesDbContext(
    DbContextOptions<ComunicacionEquipacionesDbContext> options) : DbContext(options)
{
    public DbSet<Aviso> Avisos => Set<Aviso>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var listConverter = new ValueConverter<IReadOnlyList<string>, string>(
            v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
            v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>());

        var listComparer = new ValueComparer<IReadOnlyList<string>>(
            (a, b) => (a ?? Array.Empty<string>()).SequenceEqual(b ?? Array.Empty<string>(), StringComparer.Ordinal),
            v => v.Aggregate(0, (h, s) => HashCode.Combine(h, StringComparer.Ordinal.GetHashCode(s))),
            v => v.ToArray());

        modelBuilder.Entity<Aviso>(entity =>
        {
            entity.ToTable("Avisos");
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Id).HasMaxLength(128).IsRequired();
            entity.Property(a => a.Titulo).HasMaxLength(200).IsRequired();
            entity.Property(a => a.Mensaje).IsRequired();
            entity.Property(a => a.Prioridad).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(a => a.Tipo).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(a => a.Origen).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(a => a.Estado).HasConversion<string>().HasMaxLength(32).IsRequired();

            entity.Property(a => a.FuenteExternaId).HasMaxLength(128);
            entity.Property(a => a.UrlFuenteOficial).HasMaxLength(512);
            entity.Property(a => a.ComprobadoEn);
            entity.Property(a => a.ClaveIdempotencia).HasMaxLength(128);
            entity.Property(a => a.PayloadHash).HasMaxLength(128);
            entity.Property(a => a.EmisorUserId).HasMaxLength(128);

            entity.Property(a => a.RolesDestino)
                .HasConversion(listConverter)
                .Metadata.SetValueComparer(listComparer);

            entity.Property(a => a.UserIdsDestino)
                .HasConversion(listConverter)
                .Metadata.SetValueComparer(listComparer);

            entity.Property(a => a.AmbitosDestino)
                .HasConversion(listConverter)
                .Metadata.SetValueComparer(listComparer);

            entity.HasIndex(a => new { a.Origen, a.ClaveIdempotencia })
                .IsUnique()
                .HasFilter("[ClaveIdempotencia] IS NOT NULL");
        });
    }
}
