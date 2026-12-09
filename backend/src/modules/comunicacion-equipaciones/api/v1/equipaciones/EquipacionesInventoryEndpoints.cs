using System.Text.Json.Serialization;
using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Domain;
using ComunicacionEquipaciones.Api.Integrations.Infraestructura;
using ComunicacionEquipaciones.Api.Persistence;
using ComunicacionEquipaciones.Api.Validation;
using Microsoft.AspNetCore.Http;

namespace ComunicacionEquipaciones.Api.Api.V1.Equipaciones;

public sealed record CrearEquipacionRequest(
    [property: JsonPropertyName("prenda")] string? Prenda,
    [property: JsonPropertyName("talla")] string? Talla,
    [property: JsonPropertyName("numero")] string? Numero = null,
    [property: JsonPropertyName("reutilizable")] bool Reutilizable = true,
    [property: JsonPropertyName("userId")] string? UserId = null);

public sealed record SolicitarEquipacionRequest(
    [property: JsonPropertyName("prenda")] string? Prenda,
    [property: JsonPropertyName("talla")] string? Talla,
    [property: JsonPropertyName("motivo")] string? Motivo = null);

/// <summary>
/// Endpoints propios del módulo G4 para alta, baja y solicitud de equipaciones en el inventario.
/// </summary>
public static class EquipacionesInventoryEndpoints
{
    public static async Task<IResult> CrearEquipacionAsync(
        HttpContext httpContext,
        CrearEquipacionRequest? request,
        IInfraestructuraClient infraestructuraClient,
        IEquipacionRepository repository,
        TimeProvider? timeProvider = null,
        CancellationToken cancellationToken = default)
    {
        EquipacionesReadEndpoint.PropagateCorrelationId(httpContext);

        var caller = await infraestructuraClient.ValidateContextAsync(httpContext, cancellationToken);
        if (caller.Status == CallerResolutionStatus.DependencyUnavailable)
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status503ServiceUnavailable,
                "g4.dependency.unavailable",
                "Dependencia no disponible",
                caller.ErrorDetail ?? "No se pudo validar la sesión con G1.");
        }

        if (caller.Status == CallerResolutionStatus.Unauthenticated || caller.Context is null)
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status401Unauthorized,
                "g4.auth.required",
                "Autenticación requerida",
                caller.ErrorDetail ?? "Es necesario iniciar sesión con un token válido de G1.");
        }

        if (!AuthorizationPolicies.CanManageEquipmentOrIncidents(caller.Context))
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status403Forbidden,
                "g4.permission.denied",
                "Permiso insuficiente",
                "Solo el personal de material (kit_staff) puede añadir equipaciones al inventario.");
        }

        if (request is null ||
            !TryParsePrenda(request.Prenda, out var prenda) ||
            string.IsNullOrWhiteSpace(request.Talla))
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "Debes indicar una prenda válida y una talla.",
                ["prenda", "talla"]);
        }

        var ahora = (timeProvider ?? TimeProvider.System).GetUtcNow();
        var userId = string.IsNullOrWhiteSpace(request.UserId) ? null : request.UserId.Trim();
        var estadoInicial = userId is not null ? EstadoEquipacion.Asignada : EstadoEquipacion.Pendiente;
        var id = $"eq-{Guid.NewGuid():N}"[..15];

        var equipacion = new Equipacion(
            id: id,
            prenda: prenda,
            talla: request.Talla.Trim(),
            reutilizable: request.Reutilizable,
            estadoInicial: estadoInicial,
            ahora: ahora,
            userId: userId,
            numero: string.IsNullOrWhiteSpace(request.Numero) ? null : request.Numero.Trim(),
            asignadaEn: userId is not null ? ahora : null,
            actualizadaPorUserId: caller.Context.UserId);

        var historial = new HistorialEquipacion
        {
            Id = $"hist-{Guid.NewGuid():N}"[..18],
            EquipacionId = equipacion.Id,
            Accion = userId is not null ? AccionHistorialEquipacion.Asignada : AccionHistorialEquipacion.Creada,
            UserId = userId,
            ActorUserId = caller.Context.UserId,
            EstadoAnterior = null,
            EstadoNuevo = estadoInicial,
            CreadaEn = ahora
        };

        await repository.AddAsync(equipacion, historial, cancellationToken);
        return Results.Created($"{EquipacionesReadEndpoint.BaseRoute}/{equipacion.Id}", EquipacionResponse.FromDomain(equipacion));
    }

    public static async Task<IResult> EliminarEquipacionAsync(
        HttpContext httpContext,
        string id,
        IInfraestructuraClient infraestructuraClient,
        IEquipacionRepository repository,
        CancellationToken cancellationToken = default)
    {
        EquipacionesReadEndpoint.PropagateCorrelationId(httpContext);

        var caller = await infraestructuraClient.ValidateContextAsync(httpContext, cancellationToken);
        if (caller.Status == CallerResolutionStatus.Unauthenticated || caller.Context is null)
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status401Unauthorized,
                "g4.auth.required",
                "Autenticación requerida",
                caller.ErrorDetail ?? "Es necesario iniciar sesión con un token válido de G1.");
        }

        if (!AuthorizationPolicies.CanManageEquipmentOrIncidents(caller.Context))
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status403Forbidden,
                "g4.permission.denied",
                "Permiso insuficiente",
                "Solo el personal de material (kit_staff) puede eliminar equipaciones del inventario.");
        }

        var equipacion = await repository.GetByIdAsync(id, cancellationToken);
        if (equipacion is null)
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status404NotFound,
                "g4.resource.not_found",
                "Recurso no encontrado",
                "La unidad de equipación solicitada no existe.");
        }

        await repository.DeleteAsync(equipacion, cancellationToken);
        return Results.NoContent();
    }

    public static async Task<IResult> SolicitarEquipacionAsync(
        HttpContext httpContext,
        SolicitarEquipacionRequest? request,
        IInfraestructuraClient infraestructuraClient,
        IEquipacionRepository repository,
        TimeProvider? timeProvider = null,
        CancellationToken cancellationToken = default)
    {
        EquipacionesReadEndpoint.PropagateCorrelationId(httpContext);

        var caller = await infraestructuraClient.ValidateContextAsync(httpContext, cancellationToken);
        if (caller.Status == CallerResolutionStatus.Unauthenticated || caller.Context is null)
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status401Unauthorized,
                "g4.auth.required",
                "Autenticación requerida",
                caller.ErrorDetail ?? "Es necesario iniciar sesión para solicitar equipación.");
        }

        if (request is null ||
            !TryParsePrenda(request.Prenda, out var prenda) ||
            string.IsNullOrWhiteSpace(request.Talla))
        {
            return EquipacionesReadEndpoint.Problem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "g4.validation.invalid",
                "Validación inválida",
                "Debes indicar una prenda válida y una talla.",
                ["prenda", "talla"]);
        }

        var ahora = (timeProvider ?? TimeProvider.System).GetUtcNow();
        var id = $"eq-sol-{Guid.NewGuid():N}"[..18];

        var equipacion = new Equipacion(
            id: id,
            prenda: prenda,
            talla: request.Talla.Trim(),
            reutilizable: true,
            estadoInicial: EstadoEquipacion.Pendiente,
            ahora: ahora,
            userId: caller.Context.UserId,
            actualizadaPorUserId: caller.Context.UserId);

        var historial = new HistorialEquipacion
        {
            Id = $"hist-{Guid.NewGuid():N}"[..18],
            EquipacionId = equipacion.Id,
            Accion = AccionHistorialEquipacion.Creada,
            UserId = caller.Context.UserId,
            ActorUserId = caller.Context.UserId,
            EstadoAnterior = null,
            EstadoNuevo = EstadoEquipacion.Pendiente,
            CreadaEn = ahora
        };

        await repository.AddAsync(equipacion, historial, cancellationToken);
        return Results.Created($"{EquipacionesReadEndpoint.BaseRoute}/{equipacion.Id}", EquipacionResponse.FromDomain(equipacion));
    }

    private static bool TryParsePrenda(string? raw, out TipoPrenda prenda)
    {
        switch (raw?.Trim().ToLowerInvariant())
        {
            case "camiseta":
                prenda = TipoPrenda.Camiseta;
                return true;
            case "pantalon":
                prenda = TipoPrenda.Pantalon;
                return true;
            case "chandal":
                prenda = TipoPrenda.Chandal;
                return true;
            case "sudadera":
                prenda = TipoPrenda.Sudadera;
                return true;
            case "otra":
                prenda = TipoPrenda.Otra;
                return true;
            default:
                prenda = default;
                return false;
        }
    }
}
