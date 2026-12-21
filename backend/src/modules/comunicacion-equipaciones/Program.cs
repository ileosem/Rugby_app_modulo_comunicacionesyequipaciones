using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Api.Externos;
using ComunicacionEquipaciones.Api.Api.Incidencias;
using ComunicacionEquipaciones.Api.Api.Noticias;
using ComunicacionEquipaciones.Api.Api.SolicitudesContacto;
using ComunicacionEquipaciones.Api.Api.V1.Equipaciones;
using ComunicacionEquipaciones.Api.Integrations.Auth;
using ComunicacionEquipaciones.Api.Integrations.Events;
using ComunicacionEquipaciones.Api.Integrations.G1;
using ComunicacionEquipaciones.Api.Integrations.G2;
using ComunicacionEquipaciones.Api.Integrations.G3;
using ComunicacionEquipaciones.Api.Integrations.Infraestructura;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Persistence;
using ComunicacionEquipaciones.Api.Validation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=valencia_rugby_g4.db";

builder.Services.AddDbContext<ComunicacionEquipacionesDbContext>(options =>
    options.UseSqlite(connectionString));

var identityOptions = builder.Configuration.GetSection("Identity").Get<IdentityValidationOptions>()
    ?? new IdentityValidationOptions();
var g1ServiceClientId = builder.Configuration["Identity:ServiceClient:ClientId"];
var g1ServiceClientSecret = builder.Configuration["Identity:ServiceClient:ClientSecret"];
if (!string.IsNullOrWhiteSpace(g1ServiceClientId) || !string.IsNullOrWhiteSpace(g1ServiceClientSecret))
{
    identityOptions = new IdentityValidationOptions
    {
        Authority = identityOptions.Authority,
        Audience = identityOptions.Audience,
        RequiredScope = identityOptions.RequiredScope,
        ClientId = !string.IsNullOrWhiteSpace(g1ServiceClientId) ? g1ServiceClientId : identityOptions.ClientId,
        ClientSecret = !string.IsNullOrWhiteSpace(g1ServiceClientSecret) ? g1ServiceClientSecret : identityOptions.ClientSecret,
        AllowDevelopmentMock = identityOptions.AllowDevelopmentMock
    };
}
builder.Services.AddSingleton(identityOptions);

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["https://localhost:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("G4ExactOrigins", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddScoped<IAvisoRepository, EfAvisoRepository>();
builder.Services.AddScoped<INoticiaRepository, EfNoticiaRepository>();
builder.Services.AddScoped<ISolicitudContactoRepository, EfSolicitudContactoRepository>();
builder.Services.AddScoped<IEquipacionRepository, EfEquipacionRepository>();
builder.Services.AddSingleton<IContactAbuseGuard>(_ => new SlidingWindowContactAbuseGuard());
builder.Services.AddScoped<EventNoticeHandler>();
builder.Services.AddScoped<IntegrationSyncService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(EventNoticeMappingOptions.DefaultDevelopment);

builder.Services.AddHttpClient<IJwksProvider, HttpJwksProvider>();
builder.Services.AddSingleton<JwtTokenValidator>();

builder.Services.AddHttpClient<IServiceTokenProvider, OAuthClientCredentialsTokenProvider>();

var g1BaseUrl = builder.Configuration["Integrations:G1BaseUrl"] ?? identityOptions.Authority;
var g2BaseUrl = builder.Configuration["Integrations:G2BaseUrl"] ?? "https://localhost:7280";
var g3BaseUrl = builder.Configuration["Integrations:G3BaseUrl"] ?? "http://localhost:5083";

builder.Services.AddHttpClient<IG1ContactsClient, HttpG1ContactsClient>(c => c.BaseAddress = new Uri(g1BaseUrl));
builder.Services.AddHttpClient<IG2DeportivaClient, HttpG2DeportivaClient>(c => c.BaseAddress = new Uri(g2BaseUrl));
builder.Services.AddHttpClient<IG3SociosClient, HttpG3SociosClient>(c => c.BaseAddress = new Uri(g3BaseUrl));

if (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddSingleton<MockInfraestructuraClient>();
    builder.Services.AddScoped<IInfraestructuraClient>(sp =>
        new JwtInfraestructuraClient(
            sp.GetRequiredService<JwtTokenValidator>(),
            sp.GetRequiredService<IdentityValidationOptions>(),
            sp.GetRequiredService<IHostEnvironment>(),
            sp.GetRequiredService<IG2DeportivaClient>(),
            sp.GetRequiredService<MockInfraestructuraClient>()));
}
else
{
    builder.Services.AddScoped<IInfraestructuraClient>(sp =>
        new JwtInfraestructuraClient(
            sp.GetRequiredService<JwtTokenValidator>(),
            sp.GetRequiredService<IdentityValidationOptions>(),
            sp.GetRequiredService<IHostEnvironment>(),
            sp.GetRequiredService<IG2DeportivaClient>(),
            mockFallback: null));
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

    if (!app.Environment.IsEnvironment("Testing"))
    {
        if (!db.Avisos.Any())
        {
            db.Avisos.AddRange(EventFixtures.AvisosIniciales());
        }

        if (!db.Noticias.Any())
        {
            db.Noticias.AddRange(NoticiasAndContactFixtures.NoticiasIniciales());
        }

        if (!db.SolicitudesContacto.Any())
        {
            db.SolicitudesContacto.AddRange(NoticiasAndContactFixtures.SolicitudesIniciales());
        }

        if (!db.Equipaciones.Any())
        {
            db.Equipaciones.AddRange(EquipacionFixtures.CrearEquipaciones());
        }

        if (!db.HistorialEquipaciones.Any())
        {
            db.HistorialEquipaciones.AddRange(EquipacionFixtures.CrearHistorialInicial());
        }

        if (!db.IncidenciasMaterial.Any())
        {
            db.IncidenciasMaterial.AddRange(EquipacionFixtures.CrearIncidencias());
        }

        db.SaveChanges();

        var defaultNewsImages = new Dictionary<string, string>
        {
            ["not-001"] = "/images/noticias/puertas-abiertas.jpg",
            ["not-002"] = "/images/noticias/escuela-base.jpg",
            ["not-003"] = "/images/noticias/liga-senior.jpg",
            ["not-004"] = "/images/noticias/acto-club.jpg"
        };
        foreach (var (newsId, imgPath) in defaultNewsImages)
        {
            db.Noticias
                .Where(n => n.Id == newsId && n.ImagenUrl == null)
                .ExecuteUpdate(s => s.SetProperty(n => n.ImagenUrl, imgPath));
        }
    }
}

app.UseMiddleware<ApiErrorMiddleware>();
app.UseCors("G4ExactOrigins");

if (Directory.Exists(Path.Combine(app.Environment.ContentRootPath, "wwwroot")))
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/api/v1/health", () => Results.Ok(new { status = "ok", module = "G4" }))
    .WithTags("Salud");

app.MapAvisosEndpoints();
app.MapNoticiasEndpoints();
app.MapSolicitudesContactoEndpoints();
app.MapEquipacionesEndpoints();
app.MapIncidenciasEndpoints();
app.MapExternosEndpoints();

if (File.Exists(Path.Combine(app.Environment.ContentRootPath, "wwwroot", "index.html")))
{
    app.MapFallbackToFile("index.html");
}

app.Run();

public partial class Program;
