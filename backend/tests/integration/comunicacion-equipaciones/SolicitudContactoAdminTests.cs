using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Api.Noticias;
using ComunicacionEquipaciones.Api.Api.SolicitudesContacto;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xunit;

namespace ComunicacionEquipaciones.IntegrationTests;

/// <summary>
/// Pruebas de integración con EF Core + SQLite para Noticias y Solicitudes de Contacto (T062),
/// verificación de sanitización de logs/errores sin email ni teléfono (C2)
/// y verificación de copia de seguridad y restauración de la BD de G4 (C1 / T069).
/// </summary>
public sealed class SolicitudContactoAdminTests
{
    private sealed class StubIdentityResolver(CallerResolutionResult result) : IAvisoIdentityContextResolver
    {
        public Task<CallerResolutionResult> ResolveAsync(HttpContext httpContext, CancellationToken cancellationToken = default) =>
            Task.FromResult(result);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }
    }

    [Fact]
    public async Task FlujoCompletoNoticiasYSolicitudes_ConSqliteEfCore_CumplePrivacidadYTransiciones()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"g4_noticias_contacto_{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<ComunicacionEquipacionesDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            var adminResolver = new StubIdentityResolver(new CallerResolutionResult(
                CallerResolutionStatus.Authenticated,
                new AvisoCallerContext("usr_01HXADMIN", ["club_admin"], [])));
            var playerResolver = new StubIdentityResolver(new CallerResolutionResult(
                CallerResolutionStatus.Authenticated,
                new AvisoCallerContext("usr_01HXPLAYER", ["player"], ["team_sub16"])));

            var t0 = NoticiasAndContactFixtures.BaseTime;
            string solicitudId;

            await using (var db = new ComunicacionEquipacionesDbContext(options))
            {
                await db.Database.EnsureCreatedAsync();

                var noticiasRepo = new EfNoticiaRepository(db);
                var contactoRepo = new EfSolicitudContactoRepository(db);

                // 1. Admin crea una noticia publicada y un borrador
                var httpAdminNews = new DefaultHttpContext();
                httpAdminNews.Request.Path = NoticiasEndpoints.BaseRoute;

                var pubRes = await NoticiasCreateEndpoint.CrearNoticiaAsync(
                    httpAdminNews,
                    new CrearNoticiaRequest("Puertas abiertas escuela", "Resumen", "Contenido", "base", "jornada_puertas_abiertas", null, new NoticiaCta("Quiero unirme", "/quiero-unirme", false), true),
                    adminResolver,
                    noticiasRepo,
                    new FixedTimeProvider(t0));
                Assert.IsType<Created<NoticiaResponse>>(pubRes);

                var draftRes = await NoticiasCreateEndpoint.CrearNoticiaAsync(
                    httpAdminNews,
                    new CrearNoticiaRequest("Borrador privado", "Resumen", "Contenido", "senior", "noticia", null, null, false),
                    adminResolver,
                    noticiasRepo,
                    new FixedTimeProvider(t0.AddMinutes(5)));
                var draftCreated = Assert.IsType<Created<NoticiaResponse>>(draftRes);

                // 2. Visitante público lista noticias (solo ve la publicada) y el borrador devuelve 404
                var publicList = await NoticiasEndpoints.ListarNoticiasPublicasAsync(new DefaultHttpContext(), noticiasRepo);
                var okList = Assert.IsType<Ok<PaginatedNoticiasResponse>>(publicList);
                Assert.Single(okList.Value!.Items);
                Assert.Equal("base", okList.Value.Items[0].Categoria);

                var draftDetail = await NoticiasEndpoints.ObtenerNoticiaPublicaAsync(new DefaultHttpContext(), draftCreated.Value!.Id, noticiasRepo);
                var draftJson = Assert.IsType<JsonHttpResult<ApiError>>(draftDetail);
                Assert.Equal(StatusCodes.Status404NotFound, draftJson.StatusCode);

                // 3. Visitante público envía solicitud «Quiero unirme»
                var httpPublicContact = new DefaultHttpContext();
                httpPublicContact.Request.Path = SolicitudContactoEndpoints.BaseRoute;
                var createContact = await SolicitudContactoEndpoints.CrearSolicitudContactoAsync(
                    httpPublicContact,
                    new CrearSolicitudContactoRequest("Lucía Ficticia", "lucia.ficticia@example.org", "+34 600 999 888", "base", true),
                    contactoRepo,
                    new SlidingWindowContactAbuseGuard(),
                    new FixedTimeProvider(t0.AddHours(1)));

                var createdContact = Assert.IsType<Created<SolicitudContactoCreatedResponse>>(createContact);
                solicitudId = createdContact.Value!.Id;
            }

            // 4. Nueva sesión DbContext: verificar persistencia real, rechazo 403 a player y transiciones de admin
            await using (var dbVerify = new ComunicacionEquipacionesDbContext(options))
            {
                var contactoRepo = new EfSolicitudContactoRepository(dbVerify);

                var denied = await SolicitudContactoReadEndpoint.ListarSolicitudesContactoAsync(
                    new DefaultHttpContext(), playerResolver, contactoRepo);
                var deniedJson = Assert.IsType<JsonHttpResult<ApiError>>(denied);
                Assert.Equal(StatusCodes.Status403Forbidden, deniedJson.StatusCode);

                var rSeg = await SolicitudContactoStateEndpoint.ActualizarEstadoSolicitudAsync(
                    new DefaultHttpContext(),
                    solicitudId,
                    new ActualizarEstadoSolicitudRequest("en_seguimiento"),
                    adminResolver,
                    contactoRepo,
                    new FixedTimeProvider(t0.AddHours(2)));
                var okSeg = Assert.IsType<Ok<SolicitudContactoResponse>>(rSeg);
                Assert.Equal("en_seguimiento", okSeg.Value!.Estado);
                Assert.Equal("usr_01HXADMIN", okSeg.Value.ActualizadaPorUserId);

                var rCer = await SolicitudContactoStateEndpoint.ActualizarEstadoSolicitudAsync(
                    new DefaultHttpContext(),
                    solicitudId,
                    new ActualizarEstadoSolicitudRequest("cerrada"),
                    adminResolver,
                    contactoRepo,
                    new FixedTimeProvider(t0.AddHours(3)));
                var okCer = Assert.IsType<Ok<SolicitudContactoResponse>>(rCer);
                Assert.Equal("cerrada", okCer.Value!.Estado);
                Assert.Equal(t0.AddHours(3), okCer.Value.ActualizadaEn);
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(dbPath))
            {
                try { File.Delete(dbPath); } catch { }
            }
        }
    }

    [Fact]
    public async Task ApiErrorMiddleware_C2_NuncaRegistraEmailNiTelefonoEnLogsNiRespuesta()
    {
        var logger = new CapturingLogger<ApiErrorMiddleware>();
        var middleware = new ApiErrorMiddleware(
            next: _ => throw new InvalidOperationException("Fallo procesando contacto ana.ficticia@example.org / +34 612 345 678"),
            logger: logger);

        var http = new DefaultHttpContext();
        http.Request.Path = SolicitudContactoEndpoints.BaseRoute;
        http.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(http);

        Assert.Equal(StatusCodes.Status500InternalServerError, http.Response.StatusCode);
        Assert.Single(logger.Messages);
        Assert.DoesNotContain("ana.ficticia@example.org", logger.Messages[0]);
        Assert.DoesNotContain("612 345 678", logger.Messages[0]);
        Assert.Contains("[email-oculto]", logger.Messages[0]);
        Assert.Contains("[telefono-oculto]", logger.Messages[0]);

        http.Response.Body.Position = 0;
        var bodyText = await new StreamReader(http.Response.Body).ReadToEndAsync();
        Assert.DoesNotContain("ana.ficticia@example.org", bodyText);
        Assert.DoesNotContain("612 345 678", bodyText);
    }

    [Fact]
    public async Task BaseDeDatosG4_C1_CopiaDeSeguridadYRestauracionRecuperaNoticiasYSolicitudes()
    {
        var originalDb = Path.Combine(Path.GetTempPath(), $"g4_orig_{Guid.NewGuid():N}.db");
        var backupDb = Path.Combine(Path.GetTempPath(), $"g4_backup_{Guid.NewGuid():N}.db");
        var restoredDb = Path.Combine(Path.GetTempPath(), $"g4_restored_{Guid.NewGuid():N}.db");

        try
        {
            var origOptions = new DbContextOptionsBuilder<ComunicacionEquipacionesDbContext>()
                .UseSqlite($"Data Source={originalDb}")
                .Options;

            await using (var db = new ComunicacionEquipacionesDbContext(origOptions))
            {
                await db.Database.EnsureCreatedAsync();
                db.Noticias.AddRange(NoticiasAndContactFixtures.NoticiasIniciales());
                db.SolicitudesContacto.AddRange(NoticiasAndContactFixtures.SolicitudesIniciales());
                await db.SaveChangesAsync();
            }

            // Copia de seguridad consistente usando la API BackupDatabase de SQLite
            await using (var source = new SqliteConnection($"Data Source={originalDb}"))
            await using (var destination = new SqliteConnection($"Data Source={backupDb}"))
            {
                await source.OpenAsync();
                await destination.OpenAsync();
                source.BackupDatabase(destination);
            }

            // Restauración en una ubicación limpia
            SqliteConnection.ClearAllPools();
            File.Copy(backupDb, restoredDb, overwrite: true);

            var restoredOptions = new DbContextOptionsBuilder<ComunicacionEquipacionesDbContext>()
                .UseSqlite($"Data Source={restoredDb}")
                .Options;

            await using (var dbRestored = new ComunicacionEquipacionesDbContext(restoredOptions))
            {
                var noticias = await dbRestored.Noticias.AsNoTracking().ToListAsync();
                var solicitudes = await dbRestored.SolicitudesContacto.AsNoTracking().ToListAsync();

                Assert.Equal(5, noticias.Count);
                Assert.Equal(2, solicitudes.Count);
                Assert.Contains(noticias, n => n.Id == "not-001");
                Assert.Contains(solicitudes, s => s.Id == "sol-001");
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (var file in new[] { originalDb, backupDb, restoredDb })
            {
                if (File.Exists(file))
                {
                    try { File.Delete(file); } catch { }
                }
            }
        }
    }
}
