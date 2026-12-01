using ComunicacionEquipaciones.Api.Api.Avisos;
using ComunicacionEquipaciones.Api.Integrations.Infraestructura;

namespace ComunicacionEquipaciones.Api.Mocks;

/// <summary>
/// Mock de G1 habilitado únicamente en Development/Testing (T012).
/// Nunca actúa como fallback en entornos reales (FR-016 / Principio XI).
/// </summary>
public sealed class MockInfraestructuraClient(IHostEnvironment environment) : IInfraestructuraClient
{
    public static readonly IReadOnlyDictionary<string, AvisoCallerContext> MockUsers =
        new Dictionary<string, AvisoCallerContext>(StringComparer.OrdinalIgnoreCase)
        {
            ["mock-admin"] = new("usr_01HXADMIN", ["club_admin"], []),
            ["mock-coach"] = new("usr_01HXCOACHANA", ["coach"], ["team_sub16"]),
            ["mock-player"] = new("usr_01HXPLAYERMINOR", ["player"], ["team_sub16"]),
            ["mock-tutor"] = new("usr_01HXTUTOR", ["tutor"], []),
            ["mock-kit"] = new("usr_01HXKITSTAFF", ["kit_staff"], []),
            ["mock-member"] = new("usr_01HXMEMBER", ["member"], [])
        };

    public Task<CallerResolutionResult> ValidateContextAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken = default)
    {
        if (!environment.IsDevelopment() && !environment.IsEnvironment("Testing"))
        {
            return Task.FromResult(new CallerResolutionResult(
                CallerResolutionStatus.DependencyUnavailable,
                ErrorDetail: "El mock de identidad está deshabilitado fuera de Development/Testing."));
        }

        if (!httpContext.Request.Headers.TryGetValue("Authorization", out var authHeader) ||
            string.IsNullOrWhiteSpace(authHeader))
        {
            return Task.FromResult(new CallerResolutionResult(CallerResolutionStatus.Unauthenticated));
        }

        var raw = authHeader.ToString();
        const string prefix = "Bearer ";
        if (!raw.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(new CallerResolutionResult(CallerResolutionStatus.Unauthenticated));
        }

        var token = raw[prefix.Length..].Trim();
        if (string.Equals(token, "g1-down", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(new CallerResolutionResult(CallerResolutionStatus.DependencyUnavailable));
        }

        if (MockUsers.TryGetValue(token, out var context))
        {
            return Task.FromResult(new CallerResolutionResult(CallerResolutionStatus.Authenticated, context));
        }

        return Task.FromResult(new CallerResolutionResult(CallerResolutionStatus.Unauthenticated));
    }
}
