# Contratos de G3 - v1.0.0

Este directorio es una **propuesta técnica para revisión**, no un contrato ratificado. Se ha preparado con el mismo tipo de artefactos que los paquetes de G2/G4: OpenAPI, ejemplos JSON y paquete .NET. El prefijo de paquete sigue su convención; el nombre final del club sigue pendiente.

## Qué compartir con los otros grupos

- `openapi.json`: contrato REST OpenAPI 3.1 completo. Base local `http://localhost:5083`, rutas de módulo `/api/v1/socios`.
- `oauth-g3.json`: propuesta para registro por G1: cliente público `g3-web`, Code+PKCE S256, audiencia `socios-api`, scope `socios.api`. No es un seed de OpenIddict listo para importar sin adaptación.
- `cuota-vence-v1.schema.json`: esquema del payload compatible con el DTO entregado por G4.
- `../examples/`: solicitudes, respuestas y errores ficticios. `index.json` relaciona cada ejemplo con su esquema.
- `packages/ValenciaRugby.G3.Contracts.1.0.0.nupkg`: paquete compilado de DTOs, si se incluye en el ZIP final. Su fuente está en `../src/ValenciaRugby.G3.Contracts/`.
- `docs/index.html`: referencia navegable sin CDN. Se sirve en `/docs`; también permite cargar manualmente `openapi.json` al abrirlo como archivo local.

## Reglas del contrato

- JSON camelCase, IDs string y fechas ISO 8601. Dinero exacto en `importeCentimos`, EUR. El importe de 4500 es un dato de ejemplo, no una tarifa aprobada.
- Límites técnicos iniciales: identificadores hasta 128 caracteres, concepto hasta 160, periodo hasta 64, importe entre 1 y 100000000 céntimos; `page` entre 1 y 1000000 y `pageSize` entre 1 y 100. No sustituyen los objetivos de rendimiento ni las reglas económicas pendientes.
- Todas las rutas de dominio exigen access token válido con audiencia `socios-api` y scope `socios.api`. `club_admin` administra; el socio consulta únicamente sus propios recursos. Conocer un identificador no concede acceso.
- Las cuatro altas de dominio requieren `Idempotency-Key`: membresía, cuota, asignación y pago. Al reintentar, conservar clave y payload. Clave aislada por actor; cambio de operación o payload: 409.
- El estado de una asignación se deriva de pagos persistidos. Política inicial demo: pago íntegro exacto; parcial/exceso rechazado. No se ejecutan cargos bancarios.
- PATCH de socio usa `version`; conflicto concurrente: 409. Baja con deuda y reactivación no soportadas por la política provisional.
- Errores `application/problem+json`: `type`, `title`, `status`, `detail`, `instance`, `code`. El código concreto puede especificar el caso sin revelar datos privados.

## Pendiente antes de integrar de verdad

1. G1: issuer/discovery, formato de access token, claims `sub`/`userId`, roles, permisos, audiencia, scope, CORS y consulta mínima de identidad. Sin adaptador acordado, el alta OAuth devuelve 503.
2. G1/G3: menores y tutores; no se habilita acceso implícito. Las seis identidades de prueba son **locales de G3**, aún no las seis comunes acordadas con G1.
3. G4: transporte, regla temporal, destinatario y deduplicación del evento. La preview no publica. `/integration/events` es una salida local propuesta, no un feed intergrupal ya acordado.
4. D07: emisión y ciclo de facturación. POST de facturas devuelve 501; la consulta propia está vacía. Beneficios y carnet se muestran sin inventar beneficios, formato oficial, validez, QR o canje aprobados.
5. Coordinación: ratificación de reglas económicas, fuente de contacto, composición del bloque de inicio y contradicción de los PDF antiguos sobre G2.

## Verificación y regeneración

Para consumir el paquete desde otro proyecto, usar esta carpeta como feed local, sin necesidad de publicarlo todavía en GitHub Packages:

```powershell
dotnet add C:/ruta/SuProyecto.csproj package ValenciaRugby.G3.Contracts --version 1.0.0 --source C:/ruta/G3_Socios_Cuotas/contracts/packages
```

El paquete no contiene servicios ni credenciales: comparte DTOs y contratos.

```powershell
python contracts/build_contract.py
dotnet pack src/ValenciaRugby.G3.Contracts/ValenciaRugby.G3.Contracts.csproj -c Release -o contracts/packages
```

El generador produce contrato y ejemplos coherentes. La autenticación demo no sustituye OAuth real; el paquete de DTOs no acredita integración.
