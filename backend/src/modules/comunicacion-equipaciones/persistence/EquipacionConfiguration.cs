using ComunicacionEquipaciones.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ComunicacionEquipaciones.Api.Persistence;

/// <summary>
/// Configuración EF Core para Equipacion, HistorialEquipacion e IncidenciaMaterial (T043).
/// </summary>
public sealed class EquipacionConfiguration : IEntityTypeConfiguration<Equipacion>
{
    public void Configure(EntityTypeBuilder<Equipacion> entity)
    {
        entity.ToTable("Equipaciones");
        entity.HasKey(e => e.Id);

        entity.Property(e => e.Id).HasMaxLength(128).IsRequired();
        entity.Property(e => e.UserId).HasMaxLength(128);
        entity.Property(e => e.Prenda).HasConversion<string>().HasMaxLength(32).IsRequired();
        entity.Property(e => e.Talla).HasMaxLength(16).IsRequired();
        entity.Property(e => e.Numero).HasMaxLength(16);
        entity.Property(e => e.Reutilizable).IsRequired();
        entity.Property(e => e.Estado).HasConversion<string>().HasMaxLength(32).IsRequired();
        entity.Property(e => e.AsignadaEn);
        entity.Property(e => e.DevueltaEn);
        entity.Property(e => e.LimpiezaEn);
        entity.Property(e => e.ActualizadaPorUserId).HasMaxLength(128);
        entity.Property(e => e.ActualizadaEn).IsRequired();

        entity.HasIndex(e => e.UserId);
        entity.HasIndex(e => new { e.Estado, e.Reutilizable });
    }
}

public sealed class HistorialEquipacionConfiguration : IEntityTypeConfiguration<HistorialEquipacion>
{
    public void Configure(EntityTypeBuilder<HistorialEquipacion> entity)
    {
        entity.ToTable("HistorialEquipaciones");
        entity.HasKey(h => h.Id);

        entity.Property(h => h.Id).HasMaxLength(128).IsRequired();
        entity.Property(h => h.EquipacionId).HasMaxLength(128).IsRequired();
        entity.Property(h => h.Accion).HasConversion<string>().HasMaxLength(32).IsRequired();
        entity.Property(h => h.UserId).HasMaxLength(128);
        entity.Property(h => h.ActorUserId).HasMaxLength(128).IsRequired();
        entity.Property(h => h.EstadoAnterior).HasConversion<string>().HasMaxLength(32);
        entity.Property(h => h.EstadoNuevo).HasConversion<string>().HasMaxLength(32).IsRequired();
        entity.Property(h => h.CreadaEn).IsRequired();

        entity.HasOne<Equipacion>()
            .WithMany()
            .HasForeignKey(h => h.EquipacionId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(h => new { h.EquipacionId, h.CreadaEn });
    }
}

public sealed class IncidenciaMaterialConfiguration : IEntityTypeConfiguration<IncidenciaMaterial>
{
    public void Configure(EntityTypeBuilder<IncidenciaMaterial> entity)
    {
        entity.ToTable("IncidenciasMaterial");
        entity.HasKey(i => i.Id);

        entity.Property(i => i.Id).HasMaxLength(128).IsRequired();
        entity.Property(i => i.EquipacionId).HasMaxLength(128).IsRequired();
        entity.Property(i => i.UserIdReportante).HasMaxLength(128).IsRequired();
        entity.Property(i => i.UserIdDeportista).HasMaxLength(128).IsRequired();
        entity.Property(i => i.Tipo).HasConversion<string>().HasMaxLength(32).IsRequired();
        entity.Property(i => i.Descripcion).HasMaxLength(1000).IsRequired();
        entity.Property(i => i.Prioridad).HasConversion<string>().HasMaxLength(16).IsRequired();
        entity.Property(i => i.Estado).HasConversion<string>().HasMaxLength(32).IsRequired();
        entity.Property(i => i.CreadaEn).IsRequired();
        entity.Property(i => i.ResueltaEn);
        entity.Property(i => i.ActualizadaPorUserId).HasMaxLength(128);
        entity.Property(i => i.ActualizadaEn);

        entity.HasOne<Equipacion>()
            .WithMany()
            .HasForeignKey(i => i.EquipacionId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(i => new { i.EquipacionId, i.Estado });
        entity.HasIndex(i => new { i.UserIdDeportista, i.Estado });
    }
}