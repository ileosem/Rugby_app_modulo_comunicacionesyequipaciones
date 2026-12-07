# REST Contract: Comunicaciones y Equipaciones (G4)

## Common rules

- Base path (versionado v1 acordado): `/api/v1`.
- Dates: ISO 8601 with timezone.
- IDs: opaque strings (el `userId` de G1 sigue el patrón `^usr_[A-Za-z0-9_-]+$`).
- Collections: `{ "items": [], "page": 1, "limit": 20, "total": 0 }`.
- Authentication and role context come from the validated JWT Bearer session of G1 (`iss`, firma JWKS, `aud` propia de G4 — rechazando `aud=identity-api` de G1 —, `exp`/`nbf`, `roles` y `permissions`); client `userId` and role values are not authorization sources.
- Códigos de rol comunes (catálogo de G1): `club_admin`, `coach`, `player`, `tutor`, `kit_staff` (además de `communications_staff` si se habilita, `sports_manager`, `member`, `sponsor`, `supporter`).
- REST contracts are versioned (`/api/v1/...`) and documented with OpenAPI. La integración con G1 y G2 se realiza mediante sus contratos OpenAPI/REST (sin biblioteca NuGet compartida de DTOs de G1).
- Incompatible changes require a new version, a documented migration plan and an explicit compatibility period.
- Correlation header: aceptar y devolver `X-Correlation-ID`.
- Error body (`application/problem+json`, estándar común con G1):

```json
{
  "type": "https://valenciarugby.example/errors/g4.permission.denied",
  "title": "Permiso insuficiente",
  "status": 403,
  "detail": "No tienes permiso para realizar esta operación.",
  "instance": "/api/v1/comunicacion/noticias",
  "code": "g4.permission.denied",
  "traceId": "00-abc123...",
  "campos": []
}
```

## Endpoints

| Method | Route | Auth | Purpose |
|---|---|---|---|
| GET | `/api/v1/comunicacion/noticias` | Public | List published news and agenda |
| GET | `/api/v1/comunicacion/noticias/{id}` | Public | Read one published item |
| POST | `/api/v1/comunicacion/noticias` | `club_admin` | Create a news item |
| POST | `/api/v1/comunicacion/solicitudes-contacto` | Public | Submit a contact request |
| GET | `/api/v1/comunicacion/solicitudes-contacto` | `club_admin` | List contact requests |
| PATCH | `/api/v1/comunicacion/solicitudes-contacto/{id}/estado` | `club_admin` | Update contact follow-up state |
| GET | `/api/v1/comunicacion/avisos` | Authenticated | Read notices for current context |
| POST | `/api/v1/comunicacion/avisos` | `club_admin`, `communications_staff` | Create manual notices |
| GET | `/api/v1/equipaciones/{userId}` | Linked or scoped role | Read authorized equipment |
| PATCH | `/api/v1/equipaciones/{id}/estado` | `kit_staff` | Update equipment state |
| POST | `/api/v1/equipaciones/incidencia` | `player`, `tutor`, `coach` | Report an incident |
| PATCH | `/api/v1/equipaciones/incidencia/{id}/estado` | `kit_staff` | Resolve or reject an incident |

## Integration boundary with G1 and G2

- **G1 (Infraestructura):** entrega identidad autenticada (`userId` en `sub`), `roles` y `permissions` mediante JWT Bearer y OpenAPI REST (`openapi.v1.yaml`). G1 no interpreta ámbitos deportivos (`D-003`), no actúa como directorio de contactos (`D-017`), no incluye endpoint de vínculo tutor–menor en Fase A y no valida avisos de la Conselleria (los avisos de Conselleria se crean manualmente en G4 en la primera entrega).
- **G2 (Gestión Deportiva):** propietario de equipos, categorías y ámbitos deportivos. G4 consulta el contrato REST de ámbitos de G2 para validar cuando un `coach` actúa sobre un equipo o deportista, y consume el evento `evento.cambiado`.
- **G3 (Socios y Cuotas):** pendiente de confirmar el evento `cuota.vence` (con `eventId`); G4 usa eventos simulados hasta que G3 lo cierre.

## Contact requests

`POST /api/v1/comunicacion/solicitudes-contacto` is public and accepts
`nombreContacto`, `email` or `telefono` (at least one), optional `interes`
(`general`, `base`, `senior`, `otro`) and `aceptaAvisoPrivacidad=true`.
It creates a G4-owned request in `recibida` and returns `201` with its ID,
state and creation time. It does not collect identifiers for a minor.

Only `club_admin` can list requests or update their status. The allowed
transitions are `recibida` → `en_seguimiento` → `cerrada`; every transition
records the authenticated administrator and timestamp. Invalid transitions
return `409`. Retention and legal approval of the privacy notice remain release
gates before real personal data is used.

## Manual notice recipients

For manual targeting of a team, category, member or federated cohort, the
caller supplies explicit `userIdsDestino`. G4 validates the issuer's authority
through approved identity/scope contracts and does not query G2/G3 to expand a
cohort. `GET /api/v1/comunicacion/avisos` returns only notices visible to the
authenticated user and never discloses the complete recipient list.

## Asynchronous integrations

G4 consumes the G2/G3 event contracts defined in
[integration-events.md](./integration-events.md). These are the only G2/G3
dependencies in this feature; G4 does not use their read APIs or storage.

## Equipment lifecycle

`GET /api/v1/equipaciones/{userId}` returns equipment linked by the G1 `userId`;
G4 does not store a G2 `deportistaId` or athlete name. `PATCH
/api/v1/equipaciones/{id}/estado` is restricted to `kit_staff`. Every
successful state change creates an append-only `HistorialEquipacion` movement
in the same operation. Reusable units follow the assignment, return and
cleaning lifecycle in [data-model.md](../data-model.md); a non-reusable item
cannot enter return or washing states.

## Error mapping

| HTTP | Code (`code` en Problem Details) | Required cases |
|---:|---|---|
| 400 | `g4.validation.invalid` | Missing fields, invalid enum or pagination |
| 401 | `g4.auth.required` | Missing or invalid session / wrong `aud` |
| 403 | `g4.permission.denied` | Role or scope is insufficient |
| 404 | `g4.resource.not_found` | Missing or intentionally hidden resource |
| 409 | `g4.state.conflict` | Invalid state transition or concurrent conflict |
| 422 | `g4.business.invalid` | Valid shape but invalid business rule |
| 503 | `g4.dependency.unavailable` | G1, G2 or required provider unavailable |

## Contract test matrix

Every endpoint must have at least:

1. A valid response test.
2. A malformed payload or parameter test where applicable.
3. An unauthenticated test where authentication is required.
4. An unauthorized-role and unauthorized-scope test.
5. A dependency-unavailable test for G1-dependent operations.
