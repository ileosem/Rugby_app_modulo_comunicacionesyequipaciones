# Evidencia de aceptación G2 → G4

- **G2BaseUrl:** `https://rugby-g2-api.yellowgrass-ec2b7210.norwayeast.azurecontainerapps.io`
- **Revisión desplegada (informada por G2):** `g2-api:20261213221101`
- **Frontends (CORS / Opción B):** `g2-web` y `g2-admin` configurados en `appsettings.Production.json`
- **Confirmación `evento.cambiado`:** título `"Cambio en actividad deportiva"`, prioridad `"Importante"` (`EventContracts.cs`)

## Resultado ejecutado hasta la fecha (sin credencial G1)

| Paso | Comprobación | Resultado observado | Estado |
| --- | --- | --- | --- |
| 1. Salud y revisión | `GET /api/health` | `200 {"name":"G2 Gestion Deportiva","status":"running"}` (14/12/2026) | Completado |
| 2a. Protección sin token | `GET /api/v1/deportiva/users/usr_test/scope` | `401 Unauthorized` | Completado |
| 2b. Protección sin token | `GET /api/v1/deportiva/actividades?fechaDesde=2026-12-14&fechaHasta=2026-12-21` | `401 Unauthorized` | Completado |
| 2c. Protección sin token | `GET /api/v1/deportiva/integration/events?limit=10` | `401 Unauthorized` | Completado |
| 2–5. Recorrido con token `g4-service` | Ámbito, instantánea, feed/idempotencia y `410 EVENT_CURSOR_EXPIRED` | Bloqueado: pendiente de `Authority` OIDC y `ClientSecret` de `g4-service` por parte de G1 | Pendiente de G1 |

## Cómo completar la aceptación en cuanto G1 entregue credenciales

Ejecutar el script `specs/001-comunicacion-equipaciones/checklists/run-g2-aceptacion.ps1` pasando un token válido de `g4-service` (sin guardar tokens ni cabeceras en la evidencia):

```powershell
.\specs\001-comunicacion-equipaciones\checklists\run-g2-aceptacion.ps1 -Token "<TOKEN_G4_SERVICE>"
```
