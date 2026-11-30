# Implementation Plan: Comunicaciones y Equipaciones (G4)

**Branch**: `001-comunicacion-equipaciones` | **Date**: 2026-11-23 | **Spec**:
[spec.md](./spec.md)

**Input**: Feature specification for Grupo 4 (G4), Comunicaciones y Equipaciones.

## Summary

Implementar G4 como módulo propietario de noticias, agenda pública, avisos,
solicitudes de contacto, equipaciones e incidencias. G4 usa contratos REST
versionados (`/api/v1/`) para su integración con G1 (identidad, roles y permisos;
vínculos tutor–menor y Conselleria quedan fuera de Fase A en G1, por lo que los
avisos de Conselleria son manuales en v1) y con G2 (ámbitos deportivos y evento
`evento.cambiado`), y consume el evento `cuota.vence` de G3. No consulta sus
APIs internas ni sus almacenes.

La Constitución v1.4.0 fija el stack y los límites de propiedad. El versionado
por ruta `/api/v1/` ya está acordado; la herramienta frontend/PWA, el proveedor
relacional, el periodo de compatibilidad/deprecación, el transporte de eventos,
la política de conservación de solicitudes y los controles contra abuso siguen
siendo decisiones de proyecto que este plan conserva como puertas explícitas.

## Technical Context

**Language/Version**: Frontend React + TypeScript; backend .NET 10 y C# 14;
Node.js para las herramientas frontend.

**Primary Dependencies**: ASP.NET Core Minimal APIs, Entity Framework Core,
OpenAPI/Swagger, OAuth 2.0 Bearer y el sistema de diseño compartido. G1 se
integra por REST. G2 y G3 publican eventos versionados; el transporte queda
pendiente. La herramienta de build/PWA frontend también queda pendiente de
selección del proyecto.

**Storage**: Persistencia relacional propietaria de G4 mediante EF Core. El
proveedor concreto es una decisión del proyecto.

**Testing**: xUnit, pruebas de contrato y autorización, y Playwright para
flujos web/PWA. Mocks y respuestas congeladas deben respetar los contratos
reales; nunca otorgan autorización en entornos reales.

**Target Platform**: PWA Mobile-First y API web del proyecto.

**Project Type**: Backend API .NET y frontend React/TypeScript independientes,
con builds y despliegues propios.

**Scope**: 12 endpoints REST de G4 bajo versionado por ruta `/api/v1/`, 6 entidades propietarias y los 5 perfiles autenticados de G4 del catálogo de G1 (`player`, `tutor`, `coach`, `kit_staff`, `club_admin`; `communications_staff` no se habilita en v1), además de lectura y envío públicos donde la especificación lo permite. Los contratos de eventos G2/G3 no se cuentan como endpoints REST.

**Performance Goals**: El 95% de las consultas cubiertas por SC-003 debe mostrar
resultado, vacío o error comprensible en un máximo de 2 segundos bajo un perfil
reproducible aún pendiente en `quickstart.md`.

**Constraints**:

- G4 es propietario de sus entidades y mantiene referencias externas opacas.
- G1 es propietario de identidad (`userId`), `roles` y `permissions` vía JWT Bearer y OpenAPI REST (`openapi.v1.yaml`, sin NuGet de DTOs); el servidor valida `iss`, firma JWKS, `aud` propia de G4 (rechazando `aud=identity-api` hasta cerrar `D-016`) y permisos.
- G2 es propietario de equipos, categorías y ámbitos deportivos (`D-003`) y emite `evento.cambiado`; G4 consulta su contrato de ámbitos y no lee sus tablas.
- G3 sigue pendiente de confirmar `cuota.vence` (`eventId`); G4 trabaja con eventos simulados hasta su cierre.
- Los avisos de Conselleria son únicamente de creación manual en G4 en la primera entrega (G1 no valida Conselleria ni incluye `/dependents` en Fase A).
- Mocks de identidad solo en desarrollo y pruebas; no existe fallback real.
- Solo `kit_staff` modifica el estado de equipaciones o incidencias.
- Las solicitudes públicas no recogen identificadores del menor; no se usan
  datos personales reales hasta aprobar privacidad, conservación y controles
  contra abuso.
- Los contratos son versionados por ruta (`/api/v1/`), documentados en OpenAPI y preceden a la
  implementación. El periodo de compatibilidad/deprecación debe cerrarse antes de
  publicar cambios incompatibles (`v2`).
- La interfaz mantiene estados accesibles y usa el sistema de diseño común; G4
  no crea temas ni paletas paralelas.
- Los perfiles reproducibles para SC-003 y SC-007 deben aprobarse antes de
  declarar medidos esos criterios.

## Constitution Check

| Principle / gate | Status | Evidence |
|---|---|---|
| Fidelidad al dominio y alcance | PASS | G4 cubre sus seis entidades; no asume propiedad de usuarios, equipos, socios o cuotas |
| Arquitectura modular | PASS | Datos propios; referencias opacas; solo REST G1 y eventos compartidos G2/G3 |
| API-First y contratos versionados | PASS | Contratos definidos bajo versionado por ruta `/api/v1/` y `application/problem+json` |
| Seguridad y privacidad | CONDITIONAL | Validación de servidor, mínimo privilegio y minimización definidas; retención/aviso legal y antiabuso bloquean datos reales |
| Integridad y trazabilidad | PASS | Auditoría de estados y deduplicación de eventos requerida |
| Experiencia móvil, accesibilidad e idioma | PASS | Estados de interfaz accesibles; interfaz en español y Mobile-First |
| Sistema de diseño común | PASS | Se reutilizan tokens, componentes y temas compartidos |
| Calidad comprobable | CONDITIONAL | xUnit/Playwright y pruebas de contrato; perfiles SC-003 y SC-007 pendientes |
| Simplicidad y mantenimiento | PASS | Backend y frontend separados; adaptadores en los límites del módulo |
| Requisitos confirmados vs decisiones pendientes | PASS | El plan conserva como pendientes las decisiones que la Constitución no resuelve |
| Integración con mocks | PASS | Mocks solo en desarrollo/pruebas y sin permisos de fallback |

No se declara cumplimiento de las puertas condicionales hasta registrar las
decisiones y evidencias indicadas. No se detectan violaciones que requieran una
excepción constitucional.

## Project Structure

### Documentation (this feature)

```text
specs/001-comunicacion-equipaciones/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── rest-api.md
│   └── integration-events.md
├── checklists/
│   └── requirements.md
└── tasks.md
```

### Source Code (target layout)

```text
backend/
├── ValenciaRugby.G4.sln
├── src/modules/comunicacion-equipaciones/
│   ├── api/
│   ├── application/
│   ├── domain/
│   ├── integrations/infraestructura/
│   ├── integrations/events/g2/
│   ├── integrations/events/g3/
│   ├── mocks/
│   ├── persistence/
│   └── validation/
└── tests/
    ├── contract/comunicacion-equipaciones/
    └── integration/comunicacion-equipaciones/

frontend/
├── package.json
├── src/modules/comunicacion-equipaciones/
│   ├── api/
│   ├── i18n/
│   └── ui/
└── tests/
    ├── acceptance/comunicacion-equipaciones/
    └── e2e/comunicacion-equipaciones/
```

**Structure Decision**: API/backend y PWA/frontend son proyectos
independientes. Los límites de G4 se mantienen en el módulo backend y en sus
vistas frontend. El backend usa adaptadores para REST de G1 y para el transporte
de eventos que el proyecto decida; los adaptadores G2/G3 no implementan
consultas REST. La UI consume el sistema de diseño común sin duplicarlo.

## Phase 0: Research

Research options and constraints are recorded in [research.md](./research.md).
The following implementation boundaries are established:

1. Usar el stack obligatorio de la Constitución; no seleccionar proveedor
   relacional localmente.
2. G1 es la única dependencia REST para identidad, permisos, vínculos familiares
   y alertas normalizadas de Conselleria.
3. G2/G3 son productores de los eventos definidos en
   [integration-events.md](./contracts/integration-events.md); el transporte no
   forma parte del contrato.
4. El consumidor debe deduplicar por identidad lógica estable del evento. El
   borrador v1 propone `eventId`, incluido para `cuota.vence`; G3 debe aprobar
   esa extensión antes de implementar o integrar ese contrato real.
5. Mocks de identidad solo en desarrollo y pruebas; los fallos de G1 nunca
   activan autorización simulada.
6. `kit_staff` es el único rol que modifica estados de equipaciones e
   incidencias.
7. El proveedor EF Core, la estrategia REST, el transporte de eventos, las
   políticas de retención/abuso y los perfiles de aceptación son decisiones
   explícitas del proyecto, no elecciones de G4.

## Phase 1: Design & Contracts

Generated artifacts:

- [data-model.md](./data-model.md): seis entidades propietarias, referencias
  opacas, validaciones y transiciones.
- [contracts/rest-api.md](./contracts/rest-api.md): 12 endpoints REST, límites
  con G1, permisos y errores.
- [contracts/integration-events.md](./contracts/integration-events.md):
  contratos de eventos versionados G2/G3, mapeo a avisos e idempotencia.
- [quickstart.md](./quickstart.md): escenarios de validación con mocks y
  requisitos para ejecutar las pruebas cuando existan los proyectos.

Design rules:

1. Acordar y publicar los contratos antes de implementar cada proveedor o
   consumidor.
2. Validar identidad, rol, ámbito y relación familiar en el servidor por los
   contratos de G1.
3. Recibir eventos de G2/G3 por un adaptador; no importar modelos ni acceder a
   APIs de lectura o almacenamiento de esos grupos.
4. Mantener el mismo esquema y errores entre mocks, respuestas congeladas e
   integración.
5. Hacer atómica la deduplicación de eventos con la creación del aviso; una
   repetición no produce un segundo aviso.
6. Registrar actor y fecha en transiciones administrativas y de material.
7. Probar estados permitidos y denegados, transiciones inválidas y fallos de
   dependencias.
8. Reutilizar tokens, componentes y temas compartidos en claro, oscuro, alto
   contraste y automático.
9. No declarar listos para producción el formulario ni las APIs versionadas
   mientras sigan abiertas sus puertas de privacidad, abuso o versionado.

## Implementation sequencing

1. Confirmar con responsables de proyecto el versionado REST, proveedor EF Core,
   transporte y políticas de privacidad/antiabuso; confirmar con G2/G3 el
   contrato de eventos y su identidad estable.
2. Crear los esqueletos independientes del backend y frontend, pruebas xUnit y
   Playwright, y configuración del sistema de diseño compartido.
3. Publicar contratos REST y de eventos, y preparar mocks/respuestas congeladas.
4. Crear modelos y validadores de `Noticia`, `SolicitudContacto`, `Aviso`,
   `Equipacion`, `HistorialEquipacion` e `IncidenciaMaterial`.
5. Implementar noticias, agenda y formulario público sujeto a sus puertas de
   privacidad y protección contra abuso.
6. Implementar consulta y emisión manual de avisos, validando permisos con G1.
7. Implementar consumidores G2/G3 con deduplicación y pruebas de reentrega.
8. Implementar consulta y actualización de equipaciones e incidencias.
9. Ejecutar pruebas de contrato, autorización, estados, accesibilidad y flujos
   PWA en los cuatro temas.
10. Definir los perfiles reproducibles SC-003 y SC-007 y registrar evidencia.
11. Integrar proveedores reales conservando los contratos publicados y cerrar
    cada puerta de decisión antes de producción.

## Post-design Constitution Check

| Gate | Result |
|---|---|
| G4 owns its data and only stores opaque external references | PASS |
| G1 identity and authorization are validated server-side | PASS |
| G2/G3 integration is limited to versioned shared events | PASS |
| REST contracts are versioned and documented | CONDITIONAL: initial versioning scheme must be selected before publication |
| Event consumers are idempotent and do not infer recipients | CONDITIONAL: G3 must approve a stable identity for `cuota.vence` |
| No production mock authorization fallback | PASS |
| Only `kit_staff` modifies equipment and incident states | PASS |
| Contact data is minimized and restricted to administrators | PASS; retention/legal/anti-abuse gate remains open |
| Mobile, accessibility and shared design system are included | PASS |
| Mandatory stack and test technologies match Constitution | PASS |
| SC-003 and SC-007 have measurable acceptance procedures | CONDITIONAL: profiles and samples remain to be agreed |

**Design status**: Aligned and ready for task generation. Production/release is
not authorized until all conditional gates are resolved by their owners.

## Complexity Tracking

No constitution violations or additional complexity are introduced.
