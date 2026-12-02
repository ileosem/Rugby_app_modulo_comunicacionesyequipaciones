# Comprobaciones ejecutadas

Fecha: 1 de diciembre de 2026. Entorno Windows, Node24 y SDK .NET10.0.404. Los resultados corresponden a este código y a datos ficticios locales.

| Comprobación | Resultado |
|---|---|
| Compilación API y contratos .NET10 | Correcta |
| Migración EF Core10.0.15 y snapshot | Generados y aplicados; sin cambios de modelo pendientes |
| SQL de migración | Generado en `src/G3.Api/Migrations/InitialSocios.sql` |
| Pruebas xUnit con SQLite real | **12/12 pasadas** |
| Pruebas HTTP del mock Node | **10/10 pasadas** |
| SwaggerParser, OpenAPI3.1 | Válido |
| Ejemplos JSON contra schemas AJV | **34/34 válidos** |
| Respuestas HTTP del mock contra OpenAPI | **25/25 válidas** |
| Respuestas HTTP de la API .NET contra OpenAPI | **25/25 válidas** |
| Frontend TypeScript y compilación Vite | Correctos |
| Playwright contra mock | **4/4 flujos pasados** |
| Playwright contra API .NET y SQLite | **4/4 flujos pasados** |
| Revisión visual escritorio1440 y móvil390 | Capturas inspeccionadas; navegación y controles legibles |
| Swagger UI local en API .NET | HTML, CSS y JS devuelven200 con tipos correctos, sin CDN |
| NuGet real | `dotnet pack` correcto; contrato embebido coincide con `contracts/openapi.json` |

## Qué demuestran las pruebas

- Access token ausente, firma alterada, audiencia exclusiva identity-api y sub inválido no permiten acceso; scope o rol insuficientes son rechazados.
- Un socio no puede acceder a la ficha de otro ni a administración. El entrenador sin permiso económico no accede al módulo.
- Alta duplicada y asignación repetida no crean entidades duplicadas.
- Reintentos y solicitudes concurrentes no duplican pagos. Las respuestas idempotentes sobreviven al reinicio del mock.
- Un error de persistencia del mock deja su estado previo intacto. Un trigger SQL de prueba fuerza el fallo del guardado en la API y comprueba rollback de pago, auditoría e idempotencia.
- Importes inválidos, pago parcial, fechas imposibles, contenido incorrecto y paginación fuera de límites son rechazados.
- La baja conserva historial, exige versión actual y aplica la regla demo de deuda; no se habilita reactivación.
- El navegador completa definir cuota, asignarla y registrar el cobro, y confirma que se conserva al volver a consultar. También comprueba consulta propia, carnet provisional, cuenta sin membresía y móvil con cuatro temas.

## Límites de la validación

No se ha probado el servidor de identidad real de G1, porque faltan issuer/registro/claims y contrato de consulta de identidades. No se ha conectado transporte real con G4. Las pruebas no acreditan facturación definitiva, reglas de tutores/menores, beneficios/canjes ni formato oficial de carnet; esos puntos siguen abiertos.

La comprobación de accesibilidad es funcional y visual (etiquetas, teclado, foco, tamaños, temas y responsive); no se presenta como una auditoría completa WCAG certificada. No se han ejecutado pruebas de carga ni despliegue de producción.

## Reproducir

Desde la raíz, `npm test` y, tras `npm ci`, `npm run validate`. Con SDK .NET10: `dotnet test G3.slnx`. Frontend: `npm --prefix frontend ci`, `npm --prefix frontend run build` y los E2E según `frontend/README.md`.

Para validar una API real en una base de pruebas aislada, arrancarla en otro puerto y ejecutar `$env:G3_VALIDATE_BASE_URL = 'http://localhost:5084'; npm run validate`. Esta comprobación crea datos ficticios; no debe apuntar a producción.
