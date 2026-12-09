using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Api.V1.Equipaciones;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Integrations.Infraestructura;
using ComunicacionEquipaciones.Api.Persistence;
using ComunicacionEquipaciones.Api.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ComunicacionEquipaciones.ContractTests;

/// <summary>
/// Pruebas transversales de regresión de autorización para todos los perfiles (T064):
/// player, tutor, coach, kit_staff, communications_staff, club_admin y acceso sin sesión.
/// </summary>
public sealed class AuthorizationRegressionTests
{
    private sealed class StubInfraClient(CallerResolutionResult callerResult) : IInfraestructuraClient
    {
        public Task<CallerResolutionResult> ValidateContextAsync(HttpContext httpContext, CancellationToken cancellationToken = default) =>
            Task.FromResult(callerResult);

        public Task<FamilyLinkValidationResult> ValidateFamilyLinkAsync(
            string tutorUserId,
            string athleteUserId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new FamilyLinkValidationResult(FamilyLinkValidationStatus.NotLinked));

        public Task<ScopeValidationResult> ValidateCoachScopeAsync(
            AvisoCallerContext caller,
            string athleteUserId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new ScopeValidationResult(ScopeValidationStatus.Denied));
    }

    [Theory]
    [InlineData("player", false)]
    [InlineData("tutor", false)]
    [InlineData("coach", false)]
    [InlineData("communications_staff", false)]
    [InlineData("club_admin", false)]
    [InlineData("kit_staff", true)]
    public void CanManageEquipmentOrIncidents_SoloKitStaff(string role, bool expected)
    {
        var ctx = new AvisoCallerContext("usr_test_01", [role], []);
        Assert.Equal(expected, AuthorizationPolicies.CanManageEquipmentOrIncidents(ctx));
    }

    [Theory]
    [InlineData("player", false)]
    [InlineData("tutor", false)]
    [InlineData("coach", false)]
    [InlineData("kit_staff", false)]
    [InlineData("communications_staff", true)]
    [InlineData("club_admin", true)]
    public void CanEmitManualNotice_ExcluyeCoachYRolesComunes(string role, bool expected)
    {
        var ctx = new AvisoCallerContext("usr_test_02", [role], []);
        Assert.Equal(expected, AuthorizationPolicies.CanEmitManualNotice(ctx, ["all"]));
    }

    [Fact]
    public async Task CrearEquipacion_SinAutenticacion_Responde401()
    {
        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<ComunicacionEquipacionesDbContext>()
            .UseSqlite(conn)
            .Options;
        await using var db = new ComunicacionEquipacionesDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var repo = new EfEquipacionRepository(db);
        var infra = new StubInfraClient(new CallerResolutionResult(CallerResolutionStatus.Unauthenticated, null, "Sin token"));
        var httpContext = new DefaultHttpContext();

        var result = await EquipacionesInventoryEndpoints.CrearEquipacionAsync(
            httpContext,
            new CrearEquipacionRequest("camiseta", "M"),
            infra,
            repo);

        var executed = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, executed.StatusCode);
    }

    [Theory]
    [InlineData("player")]
    [InlineData("tutor")]
    [InlineData("coach")]
    [InlineData("communications_staff")]
    public async Task CrearEquipacion_PerfilSinKitStaff_Responde403(string role)
    {
        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<ComunicacionEquipacionesDbContext>()
            .UseSqlite(conn)
            .Options;
        await using var db = new ComunicacionEquipacionesDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var repo = new EfEquipacionRepository(db);
        var caller = new AvisoCallerContext("usr_test_03", [role], []);
        var infra = new StubInfraClient(new CallerResolutionResult(CallerResolutionStatus.Authenticated, caller));
        var httpContext = new DefaultHttpContext();

        var result = await EquipacionesInventoryEndpoints.CrearEquipacionAsync(
            httpContext,
            new CrearEquipacionRequest("camiseta", "M"),
            infra,
            repo);

        var executed = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, executed.StatusCode);
    }

    [Fact]
    public async Task CrearYEliminarEquipacion_KitStaff_FuncionaYPersisteEnBd()
    {
        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<ComunicacionEquipacionesDbContext>()
            .UseSqlite(conn)
            .Options;
        await using var db = new ComunicacionEquipacionesDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var repo = new EfEquipacionRepository(db);
        var caller = new AvisoCallerContext("usr_kit_01", ["kit_staff"], []);
        var infra = new StubInfraClient(new CallerResolutionResult(CallerResolutionStatus.Authenticated, caller));

        var createResult = await EquipacionesInventoryEndpoints.CrearEquipacionAsync(
            new DefaultHttpContext(),
            new CrearEquipacionRequest("camiseta", "L", "15", true, "usr_player_01"),
            infra,
            repo);

        var createdStatus = Assert.IsAssignableFrom<IStatusCodeHttpResult>(createResult);
        Assert.Equal(StatusCodes.Status201Created, createdStatus.StatusCode);
        Assert.Single(db.Equipaciones);

        var eqId = db.Equipaciones.Single().Id;
        var deleteResult = await EquipacionesInventoryEndpoints.EliminarEquipacionAsync(
            new DefaultHttpContext(),
            eqId,
            infra,
            repo);

        var deleteStatus = Assert.IsAssignableFrom<IStatusCodeHttpResult>(deleteResult);
        Assert.Equal(StatusCodes.Status204NoContent, deleteStatus.StatusCode);
        Assert.Empty(db.Equipaciones);
    }
}
