using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ComunicacionEquipaciones.IntegrationTests;

/// <summary>
/// Pruebas de ciclo de vida de incidencias de material e invariante FR-013
/// (abrir una incidencia nunca modifica automáticamente el estado de la prenda) (T050, T055).
/// </summary>
public sealed class IncidenciasStateTests
{
    private static readonly DateTimeOffset BaseTime =
        new(2026, 12, 2, 12, 0, 0, TimeSpan.FromHours(1));

    [Fact]
    public async Task CrearIncidencia_NaceAbierta_YNoModificaEstadoDeEquipacion()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ComunicacionEquipacionesDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new ComunicacionEquipacionesDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var prenda = new Equipacion(
            id: "eq-inc-001",
            prenda: TipoPrenda.Camiseta,
            talla: "L",
            reutilizable: true,
            estadoInicial: EstadoEquipacion.Asignada,
            ahora: BaseTime,
            userId: EquipacionFixtures.PlayerUnoUserId,
            numero: "8",
            asignadaEn: BaseTime);

        var incidencia = new IncidenciaMaterial(
            id: "inc-test-001",
            equipacionId: prenda.Id,
            userIdReportante: EquipacionFixtures.TutorUnoUserId,
            userIdDeportista: EquipacionFixtures.PlayerUnoUserId,
            tipo: TipoIncidenciaMaterial.Rotura,
            descripcion: "Costura rota en la manga izquierda.",
            prioridad: PrioridadIncidencia.Normal,
            creadaEn: BaseTime.AddHours(1));

        db.Equipaciones.Add(prenda);
        db.IncidenciasMaterial.Add(incidencia);
        await db.SaveChangesAsync();

        var prendaGuardada = await db.Equipaciones.SingleAsync(e => e.Id == "eq-inc-001");
        var incidenciaGuardada = await db.IncidenciasMaterial.SingleAsync(i => i.Id == "inc-test-001");

        Assert.Equal(EstadoIncidenciaMaterial.Abierta, incidenciaGuardada.Estado);
        Assert.Null(incidenciaGuardada.ResueltaEn);
        Assert.Equal(EstadoEquipacion.Asignada, prendaGuardada.Estado);
    }

    [Fact]
    public void TransicionAEnRevisionYResuelta_RegistraResueltaEnYActor()
    {
        var incidencia = new IncidenciaMaterial(
            id: "inc-test-002",
            equipacionId: "eq-002",
            userIdReportante: EquipacionFixtures.PlayerUnoUserId,
            userIdDeportista: EquipacionFixtures.PlayerUnoUserId,
            tipo: TipoIncidenciaMaterial.Desperfecto,
            descripcion: "Dorsal despegado.",
            prioridad: PrioridadIncidencia.Urgente,
            creadaEn: BaseTime);

        incidencia.CambiarEstado(
            EstadoIncidenciaMaterial.EnRevision,
            EquipacionFixtures.KitStaffUserId,
            BaseTime.AddHours(2));

        Assert.Equal(EstadoIncidenciaMaterial.EnRevision, incidencia.Estado);
        Assert.Null(incidencia.ResueltaEn);

        var momentoResolucion = BaseTime.AddHours(5);
        incidencia.CambiarEstado(
            EstadoIncidenciaMaterial.Resuelta,
            EquipacionFixtures.KitStaffUserId,
            momentoResolucion);

        Assert.Equal(EstadoIncidenciaMaterial.Resuelta, incidencia.Estado);
        Assert.Equal(momentoResolucion, incidencia.ResueltaEn);
        Assert.Equal(EquipacionFixtures.KitStaffUserId, incidencia.ActualizadaPorUserId);
    }

    [Fact]
    public void TransicionARechazada_MantieneResueltaEnNulo()
    {
        var incidencia = new IncidenciaMaterial(
            id: "inc-test-003",
            equipacionId: "eq-002",
            userIdReportante: EquipacionFixtures.PlayerUnoUserId,
            userIdDeportista: EquipacionFixtures.PlayerUnoUserId,
            tipo: TipoIncidenciaMaterial.Otro,
            descripcion: "Reporte duplicado.",
            prioridad: PrioridadIncidencia.Normal,
            creadaEn: BaseTime);

        incidencia.CambiarEstado(
            EstadoIncidenciaMaterial.Rechazada,
            EquipacionFixtures.KitStaffUserId,
            BaseTime.AddHours(1));

        Assert.Equal(EstadoIncidenciaMaterial.Rechazada, incidencia.Estado);
        Assert.Null(incidencia.ResueltaEn);
    }

    [Theory]
    [InlineData(EstadoIncidenciaMaterial.Resuelta)]
    [InlineData(EstadoIncidenciaMaterial.Rechazada)]
    public void IncidenciaCerrada_NoAdmiteNuevasTransiciones(EstadoIncidenciaMaterial estadoFinal)
    {
        var incidencia = new IncidenciaMaterial(
            id: "inc-test-004",
            equipacionId: "eq-002",
            userIdReportante: EquipacionFixtures.PlayerUnoUserId,
            userIdDeportista: EquipacionFixtures.PlayerUnoUserId,
            tipo: TipoIncidenciaMaterial.Perdida,
            descripcion: "Prenda extraviada.",
            prioridad: PrioridadIncidencia.Urgente,
            creadaEn: BaseTime);

        incidencia.CambiarEstado(estadoFinal, EquipacionFixtures.KitStaffUserId, BaseTime.AddHours(1));

        Assert.Throws<InvalidOperationException>(() =>
            incidencia.CambiarEstado(
                EstadoIncidenciaMaterial.EnRevision,
                EquipacionFixtures.KitStaffUserId,
                BaseTime.AddHours(2)));
    }
}
