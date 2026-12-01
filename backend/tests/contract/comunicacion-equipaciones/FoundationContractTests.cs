using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Persistence;
using ComunicacionEquipaciones.Api.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace ComunicacionEquipaciones.ContractTests;

/// <summary>
/// Pruebas fundacionales (T017): formato Problem Details, rechazo de identidad del cliente
/// y exclusión de mocks de G1 fuera de Development/Testing.
/// </summary>
public sealed class FoundationContractTests
{
    private sealed class FakeEnvironment(string envName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = envName;
        public string ApplicationName { get; set; } = "ComunicacionEquipaciones.Api";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public void ApiError_TieneFormatoProblemDetailsYCodigoEstable()
    {
        var err = ApiError.Create(403, "g4.permission.denied", "Permiso insuficiente", "Sin acceso.", "/api/v1/test", "trace-1");

        Assert.Equal(403, err.Status);
        Assert.Equal("g4.permission.denied", err.Code);
        Assert.Equal("trace-1", err.TraceId);
        Assert.Empty(err.Campos);
    }

    [Fact]
    public async Task MockInfraestructura_EnProduccion_NuncaAutoriza()
    {
        var mock = new MockInfraestructuraClient(new FakeEnvironment(Environments.Production));
        var http = new DefaultHttpContext();
        http.Request.Headers.Authorization = "Bearer mock-admin";

        var result = await mock.ValidateContextAsync(http);

        Assert.Equal(CallerResolutionStatus.DependencyUnavailable, result.Status);
        Assert.Null(result.Context);
    }

    [Fact]
    public void AuthorizationPolicies_IgnoraRolesInventadosPorCliente()
    {
        var fakeContext = new AvisoCallerContext("usr_fake", ["administrador", "superadmin"], []);

        Assert.False(AuthorizationPolicies.CanManageNewsOrContacts(fakeContext));
        Assert.False(AuthorizationPolicies.CanManageEquipmentOrIncidents(fakeContext));
        Assert.False(AuthorizationPolicies.CanEmitManualNotice(fakeContext, ["team_sub16"]));
    }

    [Fact]
    public async Task EfAvisoRepository_PersisteYRecuperaDesdeSqlite()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"g4_test_{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<ComunicacionEquipacionesDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            await using (var db = new ComunicacionEquipacionesDbContext(options))
            {
                await db.Database.EnsureCreatedAsync();
                var repo = new EfAvisoRepository(db);
                var aviso = EventFixtures.AvisosIniciales()[0];
                await repo.AddAsync(aviso);
            }

            await using (var dbRead = new ComunicacionEquipacionesDbContext(options))
            {
                var repoRead = new EfAvisoRepository(dbRead);
                var all = await repoRead.GetAllAsync();
                Assert.Single(all);
                Assert.Equal("avi-001", all[0].Id);
            }
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                try { File.Delete(dbPath); } catch { }
            }
        }
    }
}
