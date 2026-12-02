using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Integrations.G2;
using ComunicacionEquipaciones.Api.Mocks;
using ComunicacionEquipaciones.Api.Validation;

namespace ComunicacionEquipaciones.Api.Integrations.Infraestructura;

/// <summary>
/// Resolutor de contexto de llamada que valida JWT RS256 de G1 (g4-api / g4.api)
/// y consulta el ámbito deportivo en G2 cuando el actor tiene rol coach.
/// En Development/Testing permite además los tokens sintéticos mock-* si AllowDevelopmentMock=true.
/// </summary>
public sealed class JwtInfraestructuraClient(
    JwtTokenValidator jwtValidator,
    IdentityValidationOptions options,
    IHostEnvironment environment,
    IG2DeportivaClient? g2Client = null,
    MockInfraestructuraClient? mockFallback = null) : IInfraestructuraClient
{
    public async Task<CallerResolutionResult> ValidateContextAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken = default)
    {
        if (!httpContext.Request.Headers.TryGetValue("Authorization", out var authHeader) ||
            string.IsNullOrWhiteSpace(authHeader))
        {
            return new CallerResolutionResult(CallerResolutionStatus.Unauthenticated);
        }

        var raw = authHeader.ToString();
        const string prefix = "Bearer ";
        if (!raw.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return new CallerResolutionResult(CallerResolutionStatus.Unauthenticated);
        }

        var token = raw[prefix.Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            return new CallerResolutionResult(CallerResolutionStatus.Unauthenticated);
        }

        // Soporte acotado para tokens sintéticos locales exclusivamente en Development/Testing
        if (options.AllowDevelopmentMock &&
            (environment.IsDevelopment() || environment.IsEnvironment("Testing")) &&
            mockFallback is not null &&
            !token.Contains('.', StringComparison.Ordinal))
        {
            return await mockFallback.ValidateContextAsync(httpContext, cancellationToken);
        }

        var validation = await jwtValidator.ValidateAsync(token, cancellationToken);
        if (!validation.IsValid || validation.Claims is null)
        {
            var status = validation.FailureReason == JwtValidationFailureReason.DependencyUnavailable
                ? CallerResolutionStatus.DependencyUnavailable
                : CallerResolutionStatus.Unauthenticated;

            return new CallerResolutionResult(status, ErrorDetail: validation.ErrorDetail);
        }

        IReadOnlyList<string> ambitos = [];
        if (validation.Claims.Roles.Contains("coach", StringComparer.Ordinal) && g2Client is not null)
        {
            try
            {
                var scope = await g2Client.GetUserScopeAsync(validation.Claims.Subject, cancellationToken);
                ambitos = scope.TeamIds;
            }
            catch
            {
                return new CallerResolutionResult(
                    CallerResolutionStatus.DependencyUnavailable,
                    ErrorDetail: "No se pudo resolver el ámbito deportivo del entrenador en G2.");
            }
        }

        var context = new AvisoCallerContext(
            validation.Claims.Subject,
            validation.Claims.Roles,
            ambitos);

        return new CallerResolutionResult(CallerResolutionStatus.Authenticated, context);
    }
}
