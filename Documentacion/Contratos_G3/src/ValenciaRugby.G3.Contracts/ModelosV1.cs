using System.Text.Json.Serialization;

namespace ValenciaRugby.G3.Contracts;

public sealed record SocioV1(
    [property: JsonPropertyName("socioId")] string SocioId,
    [property: JsonPropertyName("userId")] string UserId,
    [property: JsonPropertyName("estado")] string Estado,
    [property: JsonPropertyName("fechaAlta")] DateOnly FechaAlta,
    [property: JsonPropertyName("fechaBaja")] DateOnly? FechaBaja,
    [property: JsonPropertyName("version")] int Version);

public sealed record CrearSocioV1([property: JsonPropertyName("userId")] string UserId);

public sealed record ActualizarSocioV1(
    [property: JsonPropertyName("estado")] string Estado,
    [property: JsonPropertyName("version")] int Version);

public sealed record CuotaV1(
    [property: JsonPropertyName("cuotaId")] string CuotaId,
    [property: JsonPropertyName("concepto")] string Concepto,
    [property: JsonPropertyName("importeCentimos")] int ImporteCentimos,
    [property: JsonPropertyName("moneda")] string Moneda,
    [property: JsonPropertyName("periodo")] string Periodo,
    [property: JsonPropertyName("vencimiento")] DateOnly Vencimiento);

public sealed record CrearCuotaV1(
    [property: JsonPropertyName("concepto")] string Concepto,
    [property: JsonPropertyName("importeCentimos")] int ImporteCentimos,
    [property: JsonPropertyName("moneda")] string Moneda,
    [property: JsonPropertyName("periodo")] string Periodo,
    [property: JsonPropertyName("vencimiento")] DateOnly Vencimiento);

public sealed record CrearAsignacionV1(
    [property: JsonPropertyName("socioId")] string SocioId,
    [property: JsonPropertyName("cuotaId")] string CuotaId);

public sealed record AsignacionV1(
    [property: JsonPropertyName("asignacionId")] string AsignacionId,
    [property: JsonPropertyName("socioId")] string SocioId,
    [property: JsonPropertyName("cuotaId")] string CuotaId,
    [property: JsonPropertyName("concepto")] string Concepto,
    [property: JsonPropertyName("importeCentimos")] int ImporteCentimos,
    [property: JsonPropertyName("moneda")] string Moneda,
    [property: JsonPropertyName("vencimiento")] DateOnly Vencimiento,
    [property: JsonPropertyName("estado")] string Estado);

public sealed record RegistrarPagoV1(
    [property: JsonPropertyName("asignacionId")] string AsignacionId,
    [property: JsonPropertyName("importeCentimos")] int ImporteCentimos,
    [property: JsonPropertyName("fecha")] DateTimeOffset Fecha,
    [property: JsonPropertyName("concepto")] string Concepto);

public sealed record PagoV1(
    [property: JsonPropertyName("pagoId")] string PagoId,
    [property: JsonPropertyName("asignacionId")] string AsignacionId,
    [property: JsonPropertyName("socioId")] string SocioId,
    [property: JsonPropertyName("importeCentimos")] int ImporteCentimos,
    [property: JsonPropertyName("moneda")] string Moneda,
    [property: JsonPropertyName("fecha")] DateTimeOffset Fecha,
    [property: JsonPropertyName("concepto")] string Concepto,
    [property: JsonPropertyName("registradoPor")] string RegistradoPor);

public sealed record CarnetV1(
    [property: JsonPropertyName("socioId")] string SocioId,
    [property: JsonPropertyName("userId")] string UserId,
    [property: JsonPropertyName("estado")] string Estado,
    [property: JsonPropertyName("fechaAlta")] DateOnly FechaAlta,
    [property: JsonPropertyName("validoHasta")] DateOnly? ValidoHasta,
    [property: JsonPropertyName("provisional")] bool Provisional);

public sealed record ResumenCuotaV1(
    [property: JsonPropertyName("socioId")] string SocioId,
    [property: JsonPropertyName("pendientes")] int Pendientes,
    [property: JsonPropertyName("importePendienteCentimos")] long ImportePendienteCentimos,
    [property: JsonPropertyName("moneda")] string Moneda,
    [property: JsonPropertyName("proximoVencimiento")] DateOnly? ProximoVencimiento);

public sealed record TrazaV1(
    [property: JsonPropertyName("trazaId")] string TrazaId,
    [property: JsonPropertyName("actor")] string Actor,
    [property: JsonPropertyName("operacion")] string Operacion,
    [property: JsonPropertyName("recursoId")] string RecursoId,
    [property: JsonPropertyName("fecha")] DateTimeOffset Fecha);

public sealed record PaginadoV1<T>(
    [property: JsonPropertyName("items")] IReadOnlyList<T> Items,
    [property: JsonPropertyName("page")] int Page,
    [property: JsonPropertyName("pageSize")] int PageSize,
    [property: JsonPropertyName("total")] int Total);

public sealed record PrevisualizarVencimientosV1([property: JsonPropertyName("fecha")] DateOnly Fecha);

public sealed record PreviewVencimientosV1(
    [property: JsonPropertyName("items")] IReadOnlyList<CuotaVenceV1> Items,
    [property: JsonPropertyName("preview")] bool Preview);

public sealed record ProblemDetailsV1(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("status")] int Status,
    [property: JsonPropertyName("detail")] string Detail,
    [property: JsonPropertyName("instance")] string Instance,
    [property: JsonPropertyName("code")] string Code);

public sealed record DemoUsuarioV1(
    [property: JsonPropertyName("userId")] string UserId,
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("label")] string Label);

public sealed record SolicitarTokenDemoV1([property: JsonPropertyName("userId")] string UserId);

public sealed record TokenDemoV1(
    [property: JsonPropertyName("accessToken")] string AccessToken,
    [property: JsonPropertyName("tokenType")] string TokenType,
    [property: JsonPropertyName("expiresIn")] int ExpiresIn,
    [property: JsonPropertyName("userId")] string UserId,
    [property: JsonPropertyName("role")] string Role);
