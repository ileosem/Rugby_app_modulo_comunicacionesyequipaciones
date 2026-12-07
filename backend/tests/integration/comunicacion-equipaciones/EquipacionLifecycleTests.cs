using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ComunicacionEquipaciones.IntegrationTests;

/// <summary>
/// Pruebas de ciclo de vida de equipaciones reutilizables y personales,
/// historial append-only y persistencia EF Core (T040, T043, T048).
/// </summary>
public sealed class EquipacionLifecycleTests
{
    private static readonly DateTimeOffset BaseTime =
        new(2026, 12, 2, 10, 0, 0, TimeSpan.FromHours(1));

    private static (SqliteConnection Connection, ComunicacionEquipacionesDbContext Db) CrearDbEnMemoria()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<ComunicacionEquipacionesDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new ComunicacionEquipacionesDbContext(options);
        db.Database.EnsureCreated();
        return (connection, db);
    }

    [Fact]
    public async Task PrendaReutilizable_CicloCompleto_GuardaFechasEHistorialAppendOnly()
    {
        using var setup = CrearDbEnMemoria().Connection;
        var options = new DbContextOptionsBuilder<ComunicacionEquipacionesDbContext>()
            .UseSqlite(setup)
            .Options;

        await using var db = new ComunicacionEquipacionesDbContext(options);
        db.Database.EnsureCreated();

        var prenda = new Equipacion(
            id: "eq-test-001",
            prenda: TipoPrenda.Camiseta,
            talla: "M",
            reutilizable: true,
            estadoInicial: EstadoEquipacion.LimpiaLista,
            ahora: BaseTime,
            numero: "10",
            actualizadaPorUserId: EquipacionFixtures.KitStaffUserId);

        db.Equipaciones.Add(prenda);
        await db.SaveChangesAsync();

        // 1. LimpiaLista -> Asignada
        var h1 = prenda.CambiarEstado(
            EstadoEquipacion.Asignada,
            EquipacionFixtures.KitStaffUserId,
            BaseTime.AddHours(1),
            userIdAsignado: EquipacionFixtures.PlayerUnoUserId);
        db.HistorialEquipaciones.Add(h1);

        // 2. Asignada -> PendienteDevolucion
        var h2 = prenda.CambiarEstado(
            EstadoEquipacion.PendienteDevolucion,
            EquipacionFixtures.KitStaffUserId,
            BaseTime.AddDays(1));
        db.HistorialEquipaciones.Add(h2);

        // 3. PendienteDevolucion -> PendienteLavar (libera userId y guarda DevueltaEn)
        var h3 = prenda.CambiarEstado(
            EstadoEquipacion.PendienteLavar,
            EquipacionFixtures.KitStaffUserId,
            BaseTime.AddDays(2));
        db.HistorialEquipaciones.Add(h3);

        // 4. PendienteLavar -> EnLavado
        var h4 = prenda.CambiarEstado(
            EstadoEquipacion.EnLavado,
            EquipacionFixtures.KitStaffUserId,
            BaseTime.AddDays(3));
        db.HistorialEquipaciones.Add(h4);

        // 5. EnLavado -> LimpiaLista (guarda LimpiezaEn)
        var h5 = prenda.CambiarEstado(
            EstadoEquipacion.LimpiaLista,
            EquipacionFixtures.KitStaffUserId,
            BaseTime.AddDays(4));
        db.HistorialEquipaciones.Add(h5);

        await db.SaveChangesAsync();

        var guardada = await db.Equipaciones.SingleAsync(e => e.Id == "eq-test-001");
        var historial = (await db.HistorialEquipaciones
         .Where(h => h.EquipacionId == "eq-test-001")
         .ToListAsync())
         .OrderBy(h => h.CreadaEn)
         .ToList();

        Assert.Equal(EstadoEquipacion.LimpiaLista, guardada.Estado);
        Assert.Null(guardada.UserId);
        Assert.Equal(BaseTime.AddHours(1), guardada.AsignadaEn);
        Assert.Equal(BaseTime.AddDays(2), guardada.DevueltaEn);
        Assert.Equal(BaseTime.AddDays(4), guardada.LimpiezaEn);
        Assert.Equal(5, historial.Count);
        Assert.Equal(AccionHistorialEquipacion.Asignada, historial[0].Accion);
        Assert.Equal(AccionHistorialEquipacion.LimpiaLista, historial[4].Accion);
    }

    [Theory]
    [InlineData(EstadoEquipacion.PendienteLavar)]
    [InlineData(EstadoEquipacion.EnLavado)]
    [InlineData(EstadoEquipacion.PendienteDevolucion)]
    public void PrendaReutilizable_NoPermiteReasignarAntesDeLimpiaLista(EstadoEquipacion estadoActual)
    {
        var prenda = new Equipacion(
            id: "eq-test-002",
            prenda: TipoPrenda.Camiseta,
            talla: "L",
            reutilizable: true,
            estadoInicial: estadoActual,
            ahora: BaseTime,
            userId: estadoActual == EstadoEquipacion.PendienteDevolucion ? EquipacionFixtures.PlayerUnoUserId : null);

        Assert.Throws<InvalidOperationException>(() =>
            prenda.CambiarEstado(
                EstadoEquipacion.Asignada,
                EquipacionFixtures.KitStaffUserId,
                BaseTime.AddHours(2),
                userIdAsignado: EquipacionFixtures.PlayerDosUserId));
    }

    [Theory]
    [InlineData(EstadoEquipacion.PendienteDevolucion)]
    [InlineData(EstadoEquipacion.PendienteLavar)]
    [InlineData(EstadoEquipacion.EnLavado)]
    [InlineData(EstadoEquipacion.LimpiaLista)]
    public void PrendaPersonal_RechazaEstadosDeDevolucionYLavado(EstadoEquipacion estadoInvalido)
    {
        var prenda = new Equipacion(
            id: "eq-test-003",
            prenda: TipoPrenda.Sudadera,
            talla: "M",
            reutilizable: false,
            estadoInicial: EstadoEquipacion.Asignada,
            ahora: BaseTime,
            userId: EquipacionFixtures.PlayerUnoUserId,
            asignadaEn: BaseTime);

        Assert.Throws<InvalidOperationException>(() =>
            prenda.CambiarEstado(
                estadoInvalido,
                EquipacionFixtures.KitStaffUserId,
                BaseTime.AddHours(1)));
    }

    [Fact]
    public void PrendaEnBaja_NoAdmiteNuevasTransiciones()
    {
        var prenda = new Equipacion(
            id: "eq-test-004",
            prenda: TipoPrenda.Pantalon,
            talla: "S",
            reutilizable: false,
            estadoInicial: EstadoEquipacion.Baja,
            ahora: BaseTime);

        Assert.Throws<InvalidOperationException>(() =>
            prenda.CambiarEstado(
                EstadoEquipacion.Asignada,
                EquipacionFixtures.KitStaffUserId,
                BaseTime.AddHours(1),
                userIdAsignado: EquipacionFixtures.PlayerUnoUserId));
    }
}