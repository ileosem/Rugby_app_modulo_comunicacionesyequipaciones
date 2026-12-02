# Contratos G3 - v1.0.0

Propuesta técnica para compartir con G1/G4, preparada con OpenAPI, ejemplos JSON, paquete NuGet real y mock ejecutable.

- `openapi.json` y `contracts/openapi.json` son copias idénticas del contrato.
- `contracts/oauth-g3.json`: propuesta de registro para G1.
- `docs/RESPUESTA_G1.txt`: mensaje listo para enviar manualmente.
- `examples/`: 34 ejemplos ficticios.
- `contracts/packages/ValenciaRugby.G3.Contracts.1.0.0.nupkg`: DTO compilado net10; fuente en `src/ValenciaRugby.G3.Contracts`.
- `contracts/cuota-vence-v1.schema.json`: evento compatible con G4. El transporte sigue pendiente.

## Arrancar el mock

Requiere Node22.12+. En esta carpeta: `node mock/server.mjs`. No hay que instalar dependencias para arrancarlo.

Contrato: http://localhost:5083/openapi.json. Referencia: http://localhost:5083/docs. Swagger UI: http://localhost:5083/swagger.

Este ZIP contiene el mock y contratos; la interfaz y la API .NET están en el ZIP de proyecto completo.

## Token ficticio para probar

POST http://localhost:5083/demo/token con Content-Type application/json y `{"userId":"usr-g3-admin"}` devuelve `accessToken`. Utilizarlo como `Authorization: Bearer <token>` al llamar `/api/v1/socios/...`.

Tokens demo públicos solo para localhost; no acreditan identidad real. Las seis identidades locales no están acordadas con G1. G1 debe registrar cliente, scopes, audiencia y claims. No se envían avisos reales, ejecutan cargos ni emiten facturas definitivas.

Para validar: `npm ci` y `npm run validate`; pruebas del mock: `npm test`.
