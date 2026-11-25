# Research: Comunicaciones y Equipaciones (G4)

Ámbito: Grupo 4 (G4), Comunicaciones y Equipaciones.

## Decisión: stack obligatorio y diseño contract-first

**Decisión**: Mantener el diseño contract-first y usar React + TypeScript en el
frontend y .NET 10/C# 14 con ASP.NET Core Minimal APIs en el backend. La
persistencia relacional se implementa con Entity Framework Core. El proveedor
concreto de base de datos se decidirá a nivel de proyecto, no por G4.

**Rationale**:

- La Constitución v1.4.0 fija el stack, las tecnologías de pruebas y la
  documentación OpenAPI/Swagger.
- Los contratos REST versionados, la propiedad aislada de datos y la sustitución
  transparente de mocks siguen siendo obligatorios e independientes del detalle
  del proveedor de base de datos.
- La especificación fija rutas, payloads, errores, roles y estados sin depender
  de detalles de implementación no definidos por la Constitución.

**Alternatives considered**:

- Mantener el stack agnóstico: rechazado porque contradice la Constitución.
- Compartir almacenamiento entre grupos: rechazado por la arquitectura modular.

## Decisión: sistema de diseño común

**Decisión**: Las vistas de G4 consumen los tokens, componentes y proveedor de
tema compartidos. Deben soportar claro, oscuro, alto contraste y automático, y
superar el checklist visual y de accesibilidad del proyecto. La guía
[club-rugby-design-system](../../SKILL.md) concreta las pautas de interfaz; G4
no duplica estilos ni crea una paleta local.

**Rationale**:

- La Constitución exige coherencia visual entre grupos y la skill especifica el
  uso de tokens semánticos, componentes compartidos y pruebas responsive.
- Reutilizar el sistema evita interfaces divergentes y no modifica propiedad de
  datos, contratos ni permisos del módulo.

**Alternatives considered**:

- Crear una paleta o tema de G4: rechazado por la Constitución y la skill.
- Tratar la skill como sustituto de la autorización: rechazado; la autorización
  sigue validándose en servidor.

## Decisión: integración con Infraestructura

**Decisión**: G4 consume la identidad, roles, ámbitos, vínculos familiares y
avisos automáticos de Conselleria mediante contratos REST publicados por G1.
G4 no se conecta directamente a la fuente externa ni duplica perfiles.

**Rationale**:

- La autorización debe validarse en servidor y la Constitución establece que
  `userId` es una referencia externa.
- Centralizar la validación en G1 evita que cada módulo interprete identidades o
  relaciones legales de forma distinta.

**Alternatives considered**:

- Validación directa en G4: rechazada porque duplicaría responsabilidades de G1.
- Aceptar `userId` y rol enviados por el cliente: rechazado por riesgo de
  elevación de privilegios.

## Decisión: mocks de identidad

**Decisión**: Los mocks se habilitan únicamente en desarrollo y pruebas. En
  entornos reales, la caída o ausencia de G1 produce `401` o `503`; nunca se
  activa un fallback de permisos simulados.

**Rationale**:

- Permite trabajo paralelo sin convertir el mock en una vía de autorización.
- Mantiene una frontera clara entre pruebas reproducibles y seguridad real.

**Alternatives considered**:

- Fallback automático en producción: rechazado porque podría conceder acceso
  sin identidad verificable.

## Decisión: permisos de material

**Decisión**: Solo `personal_material` puede actualizar equipaciones y resolver
  o rechazar incidencias. `administrador` mantiene la administración de
  noticias y avisos, pero no modifica el inventario.

**Rationale**:

- La Constitución prevalece sobre la especificación cuando existe conflicto.
- Mantiene una única responsabilidad operativa sobre el inventario.

**Alternatives considered**:

- Permitir también a `administrador`: rechazado por la regla constitucional
  vigente.

## Decisión: inventario y ciclo de equipaciones

**Decisión**: G4 representa cada unidad física y sus estados actuales. Las
prendas reutilizables conservan un historial append-only de asignación,
devolución y limpieza; las prendas no reutilizables no pasan por esos estados.
La unidad guarda el `userId` de G1, no un `deportistaId` ni una copia del nombre
de G2.

**Rationale**:

- La Constitución exige que el inventario refleje el estado real de cada unidad
  y que el ciclo de prendas reutilizables sea trazable.
- La misma Constitución asigna a G4 el inventario y establece que la referencia
  necesaria para una equipación es el `userId` del jugador.

**Alternatives considered**:

- Un único campo de estado sin historial: rechazado porque no conserva ciclos
  repetidos de devolución y limpieza.
- Duplicar identificadores o nombres deportivos de G2: rechazado por propiedad
  modular y minimización de datos.

## Decisión: alertas de Conselleria

**Decisión**: G4 admite avisos automáticos normalizados por G1 y avisos
  manuales autorizados como respaldo. Ambos comparten el mismo contrato de
  salida y se distinguen mediante `origen`.

**Rationale**:

- La operación no se bloquea cuando la fuente automática está caída.
- La trazabilidad permite saber si el aviso procede de la fuente validada o de
  una creación manual.

**Alternatives considered**:

- Integración directa de G4 con Conselleria: rechazada por la frontera de G1.
- Solo avisos manuales: rechazada porque la especificación requiere origen
  automático y respaldo manual.

## Decisión: consulta de equipaciones por familiares

**Decisión**: Un familiar puede consultar equipaciones propias y de
  deportistas vinculados legalmente cuando G1 confirma la relación. G4 no
  almacena esa relación como perfil propio.

**Rationale**:

- Satisface el caso de uso sin duplicar información sensible.
- Permite revocar o cambiar la relación desde el propietario de identidad.

**Alternatives considered**:

- Permitir acceso a todo el equipo: rechazado por minimización y privacidad.
- Guardar la relación en G4: rechazado por duplicación de datos de G1.

## Decisión: estrategia de pruebas

**Decisión**: Probar todos los contratos con mocks fieles y respuestas
  congeladas de proveedores; cubrir éxito, vacío, validación, permisos,
  dependencia no disponible y transiciones de estado.

**Rationale**:

- G4 puede avanzar aunque G1, G2 o G3 no estén desplegados.
- Los mismos payloads y errores detectan divergencias antes de la integración.

**Alternatives considered**:

- Probar solo mediante integración con proveedores: rechazado porque bloquea el
  desarrollo y no cubre todos los casos negativos de forma determinista.

## Decisión: frontera de integración con G2 y G3

**Decisión**: G4 recibe únicamente los eventos compartidos versionados
`evento.cambiado` (G2) y `cuota.vence` (G3). No usa APIs de lectura ni almacenes
de esos grupos. El contrato se mantiene independiente del transporte elegido.

Para que el requisito de idempotencia sea verificable, cada evento necesita una
identidad lógica estable. `evento.cambiado` ya incluye `eventId`; la forma v1 de
`cuota.vence` lo requiere también y debe confirmarse con G3 antes de la
integración real. No se presupone entrega exactamente una vez, ordenamiento ni
un broker concreto.

**Rationale**:

- La Constitución limita el intercambio con G2/G3 a eventos definidos y
  versionados, y prohíbe acceder a sus datos internos.
- Una clave lógica estable permite reconocer reentregas sin depender del
  identificador de un broker.

**Alternatives considered**:

- Consultar APIs de G2/G3 para completar destinatarios: rechazado por la
  frontera de propiedad y por la decisión aclarada de destinatarios explícitos.
- Inferir destinatarios de `cuota.vence`: rechazado; el evento lleva un solo
  `userId` destinatario.
- Elegir transporte o semántica de entrega en G4: rechazado; es una decisión
  de integración del proyecto.

## Opciones investigadas (sin decisión de proyecto)

### Versionado de REST

ASP.NET API Versioning admite Minimal APIs y varios lectores de versión:
segmento de ruta, query string, encabezado y parámetro de media type. Ninguno
se selecciona aquí. El equipo del proyecto debe comparar legibilidad de URLs,
clientes/generación OpenAPI, gateways, cachés y el ciclo de deprecación antes
de publicar las rutas.

- [ASP.NET API Versioning: overview](https://dotnet.github.io/aspnet-api-versioning/aspnet-core/how-to/overview.html)
- [Version by URL](https://dotnet.github.io/aspnet-api-versioning/aspnet-core/how-to/version-by-url.html)
- [Version discovery](https://dotnet.github.io/aspnet-api-versioning/aspnet-core/version-discovery.html)
- [Microsoft API Management: versions](https://learn.microsoft.com/en-us/azure/api-management/api-management-versions)

La estrategia, versión inicial y respuestas a versión ausente/no soportada
siguen siendo decisiones de proyecto.

### Proveedor relacional EF Core

SQL Server/Azure SQL, PostgreSQL y SQLite son opciones posibles; la selección
afecta operaciones, compatibilidad del proveedor, consultas y migraciones.
SQLite, por ejemplo, tiene límites documentados para esquemas, secuencias,
concurrencia y ciertas operaciones de migración. La elección debe seguir las
necesidades de despliegue, concurrencia, soporte, licencias y versión de EF
Core; no se presume portabilidad gratuita entre proveedores.

- [EF Core database providers](https://learn.microsoft.com/en-us/ef/core/providers/)
- [SQL Server provider](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/)
- [Npgsql EF Core provider](https://www.npgsql.org/efcore/)
- [SQLite provider limitations](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations)
- [Migrations with multiple providers](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/providers)

El proveedor de producción sigue pendiente de decisión del proyecto.

### Idempotencia y transporte de eventos

El consumidor debe separar el transporte del manejador de aplicación y aplicar
la deduplicación con una clave lógica estable. El registro de deduplicación y la
creación del aviso deben quedar consistentes en una única transacción local.
No se declara «exactly once» entre sistemas; los reintentos y la deduplicación
deben producir un único efecto local. Las capacidades específicas de un broker
son alternativas, no requisitos del contrato.

- [Azure Architecture Center: Idempotent Consumer](https://learn.microsoft.com/en-us/azure/architecture/patterns/idempotent-consumer)
- [CloudEvents specification](https://github.com/cloudevents/spec/blob/main/cloudevents/spec.md)

No se adopta CloudEvents ni un mecanismo de broker sin aprobación. El método
de entrega, reintento, ordenamiento, retención de claves y manejo de mensajes
no procesables sigue pendiente; G3 debe confirmar el `eventId` requerido por
el contrato de `cuota.vence`.

## Decisiones de proyecto aún abiertas

Estas decisiones no se cubren con un valor predeterminado en este plan:

- herramienta de build/PWA para React/TypeScript: investigar y comparar
  opciones aprobadas por el proyecto antes de seleccionar una;
- esquema y versión inicial de las rutas REST, más política de deprecación;
- proveedor relacional EF Core y estrategia de migraciones;
- transporte, seguridad, reintentos, orden y retención de eventos;
- confirmación por G3 de una identidad estable para `cuota.vence`;
- prioridad y texto de presentación para avisos automáticos cuando el evento
  fuente no los incluya;
- aviso legal, base de tratamiento, retención y eliminación de solicitudes de
  contacto, con revisión legal/operativa antes de datos reales;
- controles contra abuso y límites de frecuencia del formulario público;
- propietario de la integración del formulario en el canal web público;
- conjunto de datos/perfil de red SC-003 y muestra/protocolo de SC-007.
