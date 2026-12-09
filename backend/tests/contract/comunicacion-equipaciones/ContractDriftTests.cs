using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Api.Errors;
using ComunicacionEquipaciones.Api.Api.V1.Equipaciones;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Integrations.Events;
using Xunit;

namespace ComunicacionEquipaciones.ContractTests;

/// <summary>
/// Pruebas de no-deriva de contratos REST y eventos de integración (T063).
/// Verifican que las rutas, catálogos de estados/acciones y estructura ProblemDetails
/// coinciden exactamente con specs/001-comunicacion-equipaciones/contracts/.
/// </summary>
public sealed class ContractDriftTests
{
    [Fact]
    public void Equipaciones_EstadoCatalogo_CoincideConContrato()
    {
        var expected = new[]
        {
            "pendiente",
            "asignada",
            "pendiente_devolucion",
            "pendiente_lavar",
            "en_lavado",
            "limpia_lista",
            "incidencia",
            "baja"
        };

        var actual = Enum.GetValues<EstadoEquipacion>()
            .Select(e => e.ToApiString())
            .ToArray();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void HistorialEquipacion_Acciones_CoincidenConContrato()
    {
        var expected = new[]
        {
            "creada",
            "asignada",
            "devolucion_pendiente",
            "devuelta",
            "lavado_pendiente",
            "lavado_iniciado",
            "limpia_lista",
            "incidencia",
            "baja"
        };

        var actual = Enum.GetValues<AccionHistorialEquipacion>()
            .Select(a => a.ToApiString())
            .ToArray();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ApiError_ProblemDetails_IncluyeCamposObligatoriosYNoFiltraPii()
    {
        var err = ApiError.Create(
            status: 400,
            code: "g4.validation.invalid",
            title: "Validación inválida",
            detail: "El correo test@example.org y teléfono +34 600 111 222 no son válidos.",
            instance: "/api/v1/comunicacion/solicitudes-contacto",
            traceId: "trace-drift-01",
            campos: ["email"]);

        Assert.Equal(400, err.Status);
        Assert.Equal("g4.validation.invalid", err.Code);
        Assert.Equal("/api/v1/comunicacion/solicitudes-contacto", err.Instance);
        Assert.DoesNotContain("test@example.org", err.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain("600 111 222", err.Detail, StringComparison.Ordinal);
        Assert.Single(err.Campos);
    }

    [Fact]
    public void RutasBase_CoincidenConContratosRest()
    {
        Assert.Equal("/api/v1/equipaciones", EquipacionesReadEndpoint.BaseRoute);
        Assert.Equal("/api/v1/comunicacion/avisos", AvisosEndpoints.BaseRoute);
    }

    [Fact]
    public void IntegrationEventMappingOptions_DefaultDevelopment_CubreEventoCambiadoYCuotaVence()
    {
        var defaults = EventNoticeMappingOptions.DefaultDevelopment;
        Assert.Equal("importante", defaults.EventoCambiadoPrioridad.ToApiString());
        Assert.Equal("importante", defaults.CuotaVencePrioridad.ToApiString());
        Assert.False(string.IsNullOrWhiteSpace(defaults.EventoCambiadoTitulo));
        Assert.False(string.IsNullOrWhiteSpace(defaults.CuotaVenceTitulo));
    }
}
