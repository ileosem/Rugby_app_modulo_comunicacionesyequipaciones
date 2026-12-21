using ComunicacionEquipaciones.Api.Integrations.G2;
using ComunicacionEquipaciones.Api.Integrations.G3;

namespace ComunicacionEquipaciones.Api.Api.Externos;

public static class ExternosEndpoints
{
    public static IEndpointRouteBuilder MapExternosEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/comunicacion/externos")
            .WithTags("Integraciones Externas");

        group.MapGet("/calendario", async (IG2DeportivaClient g2Client, CancellationToken ct) =>
        {
            try
            {
                var now = DateTimeOffset.UtcNow;
                var items = await g2Client.GetActividadesAsync(now.AddDays(-7), now.AddDays(60), ct);
                return Results.Ok(new
                {
                    available = true,
                    items,
                    sourceUrl = "https://rugby-g2-web.yellowgrass-ec2b7210.norwayeast.azurecontainerapps.io"
                });
            }
            catch (Exception ex)
            {
                return Results.Ok(new
                {
                    available = false,
                    items = Array.Empty<G2ActividadSummary>(),
                    detail = ex.Message,
                    sourceUrl = "https://rugby-g2-web.yellowgrass-ec2b7210.norwayeast.azurecontainerapps.io"
                });
            }
        });

        group.MapGet("/cuotas", async (IG3SociosClient g3Client, CancellationToken ct) =>
        {
            try
            {
                var now = DateTimeOffset.UtcNow;
                var dues = await g3Client.GetDueNotificationCandidatesAsync(now.AddDays(-30), now.AddDays(60), ct);
                var members = await g3Client.ResolveRecipientsAsync("active-members", now, ct);
                return Results.Ok(new
                {
                    available = true,
                    activeMembersCount = members.RecipientUserIds.Count,
                    items = dues,
                    sourceUrl = "https://rugby-g3-socios-2026-avf9c6hkereudrfk.spaincentral-01.azurewebsites.net"
                });
            }
            catch (Exception ex)
            {
                return Results.Ok(new
                {
                    available = false,
                    activeMembersCount = 0,
                    items = Array.Empty<G3DueNotificationCandidate>(),
                    detail = ex.Message,
                    sourceUrl = "https://rugby-g3-socios-2026-avf9c6hkereudrfk.spaincentral-01.azurewebsites.net"
                });
            }
        });

        return app;
    }
}
