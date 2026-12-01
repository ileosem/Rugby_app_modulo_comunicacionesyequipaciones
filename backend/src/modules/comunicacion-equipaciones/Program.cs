using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Integrations.Events;
using ComunicacionEquipaciones.Api.Integrations.Infraestructura;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=valencia_rugby_g4.db";

builder.Services.AddDbContext<ComunicacionEquipacionesDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddScoped<IAvisoRepository, EfAvisoRepository>();
builder.Services.AddScoped<EventNoticeHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(EventNoticeMappingOptions.DefaultDevelopment);

if (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddSingleton<IInfraestructuraClient, MockInfraestructuraClient>();
}
else
{
    builder.Services.AddSingleton<IInfraestructuraClient>(_ =>
        throw new InvalidOperationException("G1 real REST client must be configured in non-development environments."));
}

builder.Services.AddScoped<IAvisoIdentityContextResolver, AvisoIdentityContextResolver>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "API Comunicaciones y Equipaciones (G4) – València Rugby Club",
        Version = "v1"
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ComunicacionEquipacionesDbContext>();
    db.Database.EnsureCreated();

    if (app.Environment.IsDevelopment() && !db.Avisos.Any())
    {
        db.Avisos.AddRange(EventFixtures.AvisosIniciales());
        db.SaveChanges();
    }
}

app.UseMiddleware<ApiErrorMiddleware>();

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/api/v1/health", () => Results.Ok(new { status = "ok", module = "G4" }))
    .WithTags("Salud");

app.MapAvisosEndpoints();

app.Run();

public partial class Program;
