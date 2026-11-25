# REST Contract: Comunicaciones y Equipaciones (G4)

## Common rules

- Logical base path: `/api`. The project-wide REST versioning scheme and
  initial version remain a release gate; do not publish these routes until the
  selected version is applied consistently.
- Dates: ISO 8601 with timezone.
- IDs: opaque strings.
- Collections: `{ "items": [], "page": 1, "limit": 20, "total": 0 }`.
- Authentication and role context come from the validated session; client
  `userId` and role values are not authorization sources.
- REST contracts are versioned and documented with OpenAPI. G1-dependent
  operations validate identity, role and scope on the server.
- Incompatible changes require a new version, a documented migration plan and
  an explicit compatibility period. The project must decide the initial REST
  versioning scheme before publishing these routes.
- Error body:

```json
{
  "error": {
    "codigo": "PERMISO_INSUFICIENTE",
    "mensaje": "No tienes permiso para realizar esta operación.",
    "campos": []
  }
}
```

## Endpoints

| Method | Route | Auth | Purpose |
|---|---|---|---|
| GET | `/api/comunicacion/noticias` | Public | List published news and agenda |
| GET | `/api/comunicacion/noticias/{id}` | Public | Read one published item |
| POST | `/api/comunicacion/noticias` | `administrador` | Create a news item |
| POST | `/api/comunicacion/solicitudes-contacto` | Public | Submit a contact request |
| GET | `/api/comunicacion/solicitudes-contacto` | `administrador` | List contact requests |
| PATCH | `/api/comunicacion/solicitudes-contacto/{id}/estado` | `administrador` | Update contact follow-up state |
| GET | `/api/comunicacion/avisos` | Authenticated | Read notices for current context |
| POST | `/api/comunicacion/avisos` | `entrenador`, `administrador` | Create manual notices |
| GET | `/api/equipaciones/{userId}` | Linked or scoped role | Read authorized equipment |
| PATCH | `/api/equipaciones/{id}/estado` | `personal_material` | Update equipment state |
| POST | `/api/equipaciones/incidencia` | `jugador`, `familiar`, `entrenador` | Report an incident |
| PATCH | `/api/equipaciones/incidencia/{id}/estado` | `personal_material` | Resolve or reject an incident |

## Integration boundary with G1

G4 consumes a versioned REST contract from G1 for:

- authenticated `userId`, role and scope;
- legal family-to-athlete relationship validation;
- normalized Conselleria alerts with `origen=fuente_conselleria`.

G4 does not call the external Conselleria source directly. Automatic alerts
must carry `fuenteExternaId`; manual alerts use `origen=manual`.

## Contact requests

`POST /api/comunicacion/solicitudes-contacto` is public and accepts
`nombreContacto`, `email` or `telefono` (at least one), optional `interes`
(`general`, `base`, `senior`, `otro`) and `aceptaAvisoPrivacidad=true`.
It creates a G4-owned request in `recibida` and returns `201` with its ID,
state and creation time. It does not collect identifiers for a minor.

Only `administrador` can list requests or update their status. The allowed
transitions are `recibida` → `en_seguimiento` → `cerrada`; every transition
records the authenticated administrator and timestamp. Invalid transitions
return `409`. Retention and legal approval of the privacy notice remain release
gates before real personal data is used.

## Manual notice recipients

For manual targeting of a team, category, member or federated cohort, the
caller supplies explicit `userIdsDestino`. G4 validates the issuer's authority
through approved identity/scope contracts and does not query G2/G3 to expand a
cohort. `GET /api/comunicacion/avisos` returns only notices visible to the
authenticated user and never discloses the complete recipient list.

## Asynchronous integrations

G4 consumes the G2/G3 event contracts defined in
[integration-events.md](./integration-events.md). These are the only G2/G3
dependencies in this feature; G4 does not use their read APIs or storage.

## Equipment lifecycle

`GET /api/equipaciones/{userId}` returns equipment linked by the G1 `userId`;
G4 does not store a G2 `deportistaId` or athlete name. `PATCH
/api/equipaciones/{id}/estado` is restricted to `personal_material`. Every
successful state change creates an append-only `HistorialEquipacion` movement
in the same operation. Reusable units follow the assignment, return and
cleaning lifecycle in [data-model.md](../data-model.md); a non-reusable item
cannot enter return or washing states.

## Error mapping

| HTTP | Code | Required cases |
|---:|---|---|
| 400 | `VALIDACION_INVALIDA` | Missing fields, invalid enum or pagination |
| 401 | `AUTENTICACION_REQUERIDA` | Missing or invalid session |
| 403 | `PERMISO_INSUFICIENTE` | Role or scope is insufficient |
| 404 | `RECURSO_NO_ENCONTRADO` | Missing or intentionally hidden resource |
| 409 | `CONFLICTO_ESTADO` | Invalid state transition or concurrent conflict |
| 422 | `REGLA_NEGOCIO_INVALIDA` | Valid shape but invalid business rule |
| 503 | `DEPENDENCIA_NO_DISPONIBLE` | G1 or required provider unavailable |

## Contract test matrix

Every endpoint must have at least:

1. A valid response test.
2. A malformed payload or parameter test where applicable.
3. An unauthenticated test where authentication is required.
4. An unauthorized-role and unauthorized-scope test.
5. A dependency-unavailable test for G1-dependent operations.
