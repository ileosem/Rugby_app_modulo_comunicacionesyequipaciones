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

    public DbSet<Noticia> Noticias => Set<Noticia>();

    public DbSet<SolicitudContacto> SolicitudesContacto => Set<SolicitudContacto>();

    public DbSet<Equipacion> Equipaciones => Set<Equipacion>();
    public DbSet<HistorialEquipacion> HistorialEquipaciones => Set<HistorialEquipacion>();
    public DbSet<IncidenciaMaterial> IncidenciasMaterial => Set<IncidenciaMaterial>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var listConverter = new ValueConverter<IReadOnlyList<string>, string>(
            v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
            v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>());

        var listComparer = new ValueComparer<IReadOnlyList<string>>(
            (a, b) => (a ?? Array.Empty<string>()).SequenceEqual(b ?? Array.Empty<string>(), StringComparer.Ordinal),
            v => v.Aggregate(0, (h, s) => HashCode.Combine(h, StringComparer.Ordinal.GetHashCode(s))),
            v => v.ToArray());

        var ctaConverter = new ValueConverter<NoticiaCta?, string?>(
            v => v == null ? null : JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
            v => string.IsNullOrWhiteSpace(v) ? null : JsonSerializer.Deserialize<NoticiaCta>(v, (JsonSerializerOptions?)null));

        var ctaComparer = new ValueComparer<NoticiaCta?>(
            (a, b) => EqualityComparer<NoticiaCta?>.Default.Equals(a, b),
            v => v == null ? 0 : v.GetHashCode(),
            v => v == null ? null : new NoticiaCta(v.Texto, v.Url, v.Externo));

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

        modelBuilder.Entity<Noticia>(entity =>
        {
            entity.ToTable("Noticias");
            entity.HasKey(n => n.Id);

            entity.Property(n => n.Id).HasMaxLength(128).IsRequired();
            entity.Property(n => n.Titulo).HasMaxLength(200).IsRequired();
            entity.Property(n => n.Resumen).HasMaxLength(500).IsRequired();
            entity.Property(n => n.Contenido).IsRequired();
            entity.Property(n => n.Categoria).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(n => n.Tipo).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(n => n.ImagenUrl).HasMaxLength(512);
            entity.Property(n => n.Cta)
                .HasConversion(ctaConverter)
                .Metadata.SetValueComparer(ctaComparer);
            entity.Property(n => n.AutorUserId).HasMaxLength(128).IsRequired();
            entity.Property(n => n.Publicada).IsRequired();
            entity.Property(n => n.FechaPublicacion).IsRequired();
            entity.Property(n => n.FechaActualizacion).IsRequired();

            entity.HasIndex(n => new { n.Publicada, n.Categoria, n.FechaPublicacion });
        });

        modelBuilder.Entity<SolicitudContacto>(entity =>
        {
            entity.ToTable("SolicitudesContacto");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Id).HasMaxLength(128).IsRequired();
            entity.Property(s => s.NombreContacto).HasMaxLength(150).IsRequired();
            entity.Property(s => s.Email).HasMaxLength(254);
            entity.Property(s => s.Telefono).HasMaxLength(32);
            entity.Property(s => s.Interes).HasConversion<string>().HasMaxLength(32);
            entity.Property(s => s.AceptaAvisoPrivacidad).IsRequired();
            entity.Property(s => s.Estado).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(s => s.CreadaEn).IsRequired();
            entity.Property(s => s.ActualizadaPorUserId).HasMaxLength(128);
            entity.Property(s => s.ActualizadaEn);

            entity.HasIndex(s => new { s.Estado, s.CreadaEn });
        });

        modelBuilder.ApplyConfiguration(new EquipacionConfiguration());
        modelBuilder.ApplyConfiguration(new HistorialEquipacionConfiguration());
        modelBuilder.ApplyConfiguration(new IncidenciaMaterialConfiguration());
    }
}
