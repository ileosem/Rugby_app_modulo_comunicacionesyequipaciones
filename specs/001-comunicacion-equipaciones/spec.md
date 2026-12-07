# Feature Specification: Comunicaciones y Equipaciones (G4)

**Feature Branch**: `001-comunicacion-equipaciones`

**Created**: 2026-11-23

**Status**: Draft

**Input**: Especificación del módulo de Comunicación y Equipaciones basada en la Constitución del València Rugby Club.

## Contexto y nomenclatura

Esta especificación pertenece al **Grupo 4 (G4), Comunicaciones y
Equipaciones**. En todos los artefactos de esta feature se usará G4.

G4 es propietario de noticias, agenda pública, avisos, alertas, inventario de
equipaciones e incidencias de material. No es propietario de identidades,
roles, equipos, deportistas, socios, cuotas, pagos ni facturación.

## Clarifications

### Session 2026-11-23

- Q: ¿Quién debe poder modificar el estado de una equipación o resolver/rechazar una incidencia? → A: Solo `kit_staff`, según la Constitución.
- Q: ¿De dónde debe salir un aviso urgente de cambio de campo de la Conselleria? → A: Integración automática y creación manual como respaldo.
- Q: ¿Qué alcance debe tener la consulta de equipaciones para un familiar? → A: La propia y la de deportistas vinculados legalmente.
- Q: ¿Cuándo puede G4 usar identidades y permisos simulados en lugar de la identidad real de Infraestructura? → A: Solo desarrollo/pruebas; nunca como fallback en entornos reales.
- Q: ¿Quién debe validar y entregar a G4 los avisos automáticos de la Conselleria? → A: G1 valida la fuente y G4 consume su contrato REST.

### Session 2026-11-24

- Q: ¿Cómo debe proporcionar un administrador los destinatarios de un aviso manual dirigido a un equipo, categoría, socios o federados? → A: El administrador aporta la lista explícita de `userId`; G4 no consulta G2/G3 y valida la solicitud y el ámbito mediante los contratos autorizados.
- Q: Al pulsar «Quiero unirme», ¿debe abrirse un formulario de G4 que registre la solicitud de contacto o el CTA debe enlazar a un formulario existente? → A: Formulario de G4 y registro de la solicitud en G4.
- Q: ¿Qué información mínima debe pedir el formulario público «Quiero unirme»? → A: Nombre de contacto adulto, email o teléfono (al menos uno), interés opcional y aceptación del aviso de privacidad; no se recogen datos identificativos del menor.
- Q: ¿Quién debe poder consultar y dar seguimiento a las solicitudes de contacto que recibe G4? → A: Solo `club_admin` puede consultarlas y darles seguimiento dentro de G4.
- Q: ¿Qué estados y transiciones debe poder registrar el administrador para dar seguimiento a una solicitud de contacto? → A: `recibida` → `en_seguimiento` → `cerrada`; el administrador registra cada transición.

### Session 2026-11-30 (Alineación con G1 y G2)

- **Roles comunes (G1):** G4 adopta los códigos del catálogo v1 de G1 y habilita en esta primera entrega los 5 perfiles autenticados de su alcance (`club_admin`, `coach`, `player`, `tutor`, `kit_staff`). El rol interno `communications_staff` queda reservado para una fase futura y no se habilita en v1.
- **Rutas y errores (decisión cerrada):** Se adopta versionado por ruta **`/api/v1/`** y formato estándar `application/problem+json` con `code` (`g4.*`), `traceId` y cabecera `X-Correlation-ID`.
- **Frontera con G1:** G1 entrega únicamente identidad (`userId` opaco `^usr_[A-Za-z0-9_-]+$`), roles y permisos por OpenAPI/JWT Bearer (sin paquete NuGet de DTOs). G1 no resuelve ámbitos (`D-003`), no expone contactos de terceros (`D-017`), no incluye `/dependents` en Fase A y no centraliza avisos de la Conselleria (en la primera entrega G4 los mantiene como **creación manual**). La matriz de audiencias (`D-016`) sigue pendiente; G4 rechaza `aud=identity-api`.
- **Frontera con G2 (acordada):** G2 es propietario de equipos, categorías y ámbitos deportivos, publica su contrato de ámbitos y emite `evento.cambiado`.
- **Frontera con G3 (acordada en base):** G3 emite `cuota.vence` (definiendo anticipación/frecuencia y poniendo el `userId` del tutor cuando el socio sea menor) y realizará prueba conjunta de idempotencia con G4; queda solo concretar `eventId` y transporte.

## User Scenarios & Testing

### User Story 1 - Consultar noticias y agenda pública (Priority: P1)

Una persona visitante consulta las noticias del club, filtra por `general`,
`base` o `senior`, abre el detalle de una publicación y puede acceder al CTA
«Quiero unirme» de una jornada de puertas abiertas o acto institucional. El CTA
abre un formulario público de G4 que registra una solicitud de contacto.

**Why this priority**: Es el flujo público principal y permite informar y captar
nuevos miembros sin autenticación.

**Independent Test**: Con datos simulados publicados, una persona puede listar,
filtrar, abrir una noticia y enviar una solicitud de contacto sin iniciar sesión.

**Acceptance Scenarios**:

1. **Given** publicaciones públicas de varias categorías, **When** la persona
   abre el listado sin autenticarse, **Then** solo recibe publicaciones con
   `publicada=true`.
2. **Given** el filtro `categoria=base`, **When** solicita el listado,
   **Then** todas las publicaciones devueltas tienen categoría `base`.
3. **Given** una jornada con CTA, **When** la persona abre el detalle,
   **Then** ve el texto «Quiero unirme» y accede al formulario de contacto de G4.
4. **Given** una persona visitante con los datos obligatorios válidos,
   **When** envía el formulario, **Then** G4 registra la solicitud y muestra
   confirmación.
5. **Given** datos obligatorios ausentes o inválidos, **When** se envía el
   formulario, **Then** G4 rechaza la solicitud e indica los campos corregibles.
6. **Given** un identificador inexistente o no publicado, **When** solicita el
   detalle, **Then** recibe `404` sin datos internos.

### User Story 2 - Recibir avisos segmentados (Priority: P1)

Una persona autenticada consulta su centro de avisos y ve un pop-up cuando
existe una alerta dirigida a su rol, usuario o ámbito. Los cambios urgentes de
campo comunicados por la Conselleria se muestran con prioridad urgente y fecha
de caducidad. Los eventos versionados de G2 y G3 se convierten en avisos para
los destinatarios definidos por el emisor.

**Why this priority**: Los avisos operativos pueden afectar a la asistencia y
seguridad de las actividades deportivas.

**Independent Test**: Con usuarios y avisos simulados, se verifica que cada rol
solo recibe sus avisos y que una alerta urgente aparece mientras está vigente.

**Acceptance Scenarios**:

1. **Given** una sesión válida y un aviso dirigido al ámbito de la persona,
   **When** consulta el centro de avisos, **Then** recibe ese aviso y no los de
   otros ámbitos.
2. **Given** un cambio urgente de campo vigente, **When** la persona autorizada
   abre la aplicación, **Then** el aviso puede mostrarse como pop-up y contiene
   prioridad, mensaje y caducidad.
3. **Given** un rol o sesión inválidos, **When** solicita avisos, **Then**
   recibe `401` y no una lista vacía con apariencia de éxito.
4. **Given** un aviso caducado o archivado, **When** consulta avisos activos,
   **Then** no se muestra como alerta activa.
5. **Given** un evento versionado válido de G2 o G3 con destinatarios del
   contrato, **When** G4 lo procesa, **Then** crea el aviso correspondiente
   solo para esos destinatarios y una entrega duplicada no crea avisos
   duplicados.

### User Story 3 - Consultar la equipación autorizada (Priority: P2)

Un deportista o usuario vinculado consulta su indumentaria asignada. El
personal de material, entrenadores y administradores consultan equipaciones de
terceros únicamente dentro de su ámbito autorizado.

**Why this priority**: Permite conocer el estado de entrega sin exponer datos
de otros deportistas.

**Independent Test**: Con asignaciones simuladas y distintos ámbitos, se
comprueba una consulta propia permitida y una consulta ajena rechazada.

**Acceptance Scenarios**:

1. **Given** una asignación vinculada al usuario autenticado, **When** consulta
   su equipación, **Then** recibe sus prendas y estados actuales.
2. **Given** un entrenador con ámbito deportivo autorizado, **When** consulta
   una asignación de su ámbito, **Then** recibe la información mínima necesaria.
3. **Given** un usuario sin permiso sobre otra asignación, **When** intenta
   consultarla, **Then** recibe `403` o `404` según la política de ocultación,
   sin revelar si existe.
4. **Given** una asignación entregada, **When** se consulta, **Then** el estado
   es `asignada` y `asignadaEn` no es nulo.
5. **Given** una equipación reutilizable, **When** el personal registra una
   asignación, devolución o limpieza, **Then** G4 conserva cada movimiento de
   la unidad y refleja su estado actual.

### User Story 4 - Pasar nota de una incidencia (Priority: P2)

Un jugador, familiar o entrenador registra una rotura, desperfecto, pérdida o
problema de talla para que el personal de material lo revise.

**Why this priority**: Mantiene trazabilidad del material y evita que las
incidencias se pierdan en comunicaciones informales.

**Independent Test**: Un usuario permitido registra una incidencia válida y un
rol no permitido recibe un rechazo explícito.

**Acceptance Scenarios**:

1. **Given** un usuario permitido y una equipación vinculada, **When** envía
   una descripción válida, **Then** se crea una incidencia `abierta` asociada
   al usuario autenticado.
2. **Given** una descripción vacía o un tipo no permitido, **When** envía la
   incidencia, **Then** recibe `400` con los campos afectados.
3. **Given** una incidencia abierta, **When** el reportante la registra,
   **Then** no cambia automáticamente el estado de la equipación.
4. **Given** un usuario sin rol permitido, **When** intenta registrar la
   incidencia, **Then** recibe `403`.

### User Story 5 - Gestionar publicaciones y material (Priority: P3)

Un administrador crea publicaciones, consulta las solicitudes de contacto y da
seguimiento a estas; un entrenador o administrador emite avisos según su
autorización y el personal de material actualiza el estado de una equipación.

**Why this priority**: Completa las operaciones de gestión sin transferir la
propiedad de usuarios o permisos a G4.

**Independent Test**: Se ejecutan solicitudes positivas y negativas por rol
contra cada operación de escritura.

**Acceptance Scenarios**:

1. **Given** un administrador y un contenido válido, **When** crea una noticia,
   **Then** se guarda con su `autorUserId` y el estado de publicación indicado.
2. **Given** un entrenador, **When** emite un aviso urgente con destinatarios,
   caducidad y cambio de campo, **Then** se crea si Infraestructura confirma
   su ámbito.
3. **Given** `kit_staff`, **When** actualiza el estado de una
   equipación, **Then** se registra `actualizadaPorUserId` y la fecha del cambio.
4. **Given** cualquier rol no autorizado, **When** intenta una escritura,
   **Then** recibe `403` y no se modifica ningún dato.
5. **Given** una solicitud de contacto registrada, **When** un administrador
   consulta las solicitudes, **Then** puede verla; cualquier otro perfil o una
   persona no autenticada recibe `401` o `403` sin datos personales.
6. **Given** una solicitud `recibida`, **When** el administrador la pasa a
   `en_seguimiento` y luego a `cerrada`, **Then** G4 registra actor y fecha de
   cada transición; una transición inválida devuelve `409`.

### Edge Cases

- Una categoría, prioridad, tipo o estado fuera del catálogo se rechaza con
  `400`.
- Una petición con `limit` fuera del rango permitido se rechaza con `400`.
- Una alerta urgente sin `expiraEn` o sin destinatarios explícitos se rechaza
  con `400`.
- Un aviso manual dirigido a un colectivo sin una lista explícita de
  destinatarios se rechaza con `400`; G4 no consulta G2 ni G3 para expandir el
  colectivo.
- Un cambio de estado incompatible, como cerrar una incidencia ya rechazada,
  devuelve `409`.
- Una prenda no reutilizable no puede avanzar por estados de devolución o
  limpieza; una unidad reutilizable no puede volver a asignarse antes de quedar
  limpia/lista.
- Si Infraestructura no puede validar la sesión, G4 no usa permisos del mock
  como sustituto silencioso; en entornos reales devuelve `401` o `503` según
  el fallo.
- Si la fuente externa de la Conselleria no está disponible, los avisos
  manuales autorizados siguen disponibles y los avisos automáticos pendientes
  quedan identificados como no confirmados.
- Los campos personales de una equipación se minimizan según el rol.
- La consulta de un familiar sobre un deportista vinculado requiere que
  Infraestructura confirme la relación en cada operación o mediante una
  autorización vigente; G4 no mantiene el vínculo legal como perfil propio.
- Los avisos no se sirven por un `userId` o `rol` arbitrario enviado por el
  cliente: el contexto autenticado es la fuente de autorización.

## Requirements

### Functional Requirements

- **FR-001**: G4 MUST permitir listar publicaciones públicas y filtrar por
  `general`, `base` y `senior`.
- **FR-002**: G4 MUST permitir consultar el detalle de una publicación
  publicada.
- **FR-003**: G4 MUST representar jornadas de puertas abiertas y actos
  institucionales, incluyendo el CTA «Quiero unirme» cuando corresponda. El
  CTA MUST abrir un formulario público de G4 que registre una `SolicitudContacto`.
- **FR-004**: G4 MUST permitir crear o publicar noticias únicamente a
  `club_admin`.
- **FR-005**: G4 MUST ofrecer un centro de avisos para usuarios autenticados.
- **FR-006**: G4 MUST segmentar avisos por `userId`, rol y ámbito validado por
  Infraestructura. Para avisos manuales dirigidos a colectivos, quien emite el
  aviso MUST aportar los `userId` destinatarios explícitos; G4 MUST NOT consultar
  datos de G2 o G3 para resolver la pertenencia al colectivo.
- **FR-007**: G4 MUST permitir avisos urgentes de cambios de campo de la
  Conselleria con prioridad, destinatarios explícitos (según `FR-006`),
  caducidad y `origen=manual` mediante creación manual autorizada en esta
  primera entrega (la integración automática queda diferida a una fase posterior).
- **FR-008**: G4 MUST impedir que el cliente determine por sí solo el
  `userId`, rol o ámbito efectivo de una consulta.
- **FR-009**: G4 MUST permitir consultar equipaciones propias a usuarios
  vinculados; un `tutor` también puede consultar las de deportistas
  vinculados legalmente cuando Infraestructura confirme la relación. Las
  consultas de terceros restantes solo se permiten a roles con ámbito
  autorizado.
- **FR-010**: G4 MUST permitir únicamente a `kit_staff` actualizar
  estados de inventario y asignación de equipaciones y registrar el actor y la
  fecha del cambio.
- **FR-011**: G4 MUST permitir únicamente a `kit_staff` resolver o
  rechazar una incidencia dentro de su ámbito.
- **FR-012**: G4 MUST permitir registrar incidencias a `player`, `tutor` y
  `coach`, asociándolas al usuario autenticado y al deportista afectado.
- **FR-013**: Registrar una incidencia MUST NOT cambiar automáticamente el
  estado de la equipación.
- **FR-014**: G4 MUST devolver errores con código estable, mensaje para la
  interfaz y campos afectados cuando sea seguro.
- **FR-015**: G4 MUST devolver únicamente los datos compatibles con el rol y
  ámbito del solicitante.
- **FR-016**: Los mocks MUST usar los mismos campos, estados, permisos,
  respuestas y errores que la integración real, y solo pueden habilitarse en
  entornos de desarrollo o pruebas.
- **FR-017**: G4 MUST conservar únicamente referencias externas opacas
  necesarias para sus contratos y MUST NOT duplicar perfiles, directorios,
  nombres de deportistas ni `deportistaId` en las equipaciones.
- **FR-018**: Todos los flujos MUST comunicar estados de carga, vacío, éxito y
  error de forma accesible en viewport móvil.
- **FR-019**: Los cambios incompatibles MUST publicarse con una nueva versión y
  un periodo de compatibilidad documentado.
- **FR-020**: En la primera entrega, los avisos de Conselleria se crean únicamente de forma manual por perfiles autorizados en G4 (`origen=manual`); G4 MUST NOT integrar directamente la fuente externa ni depender de un endpoint de Conselleria en G1 en Fase A.
- **FR-021**: Las pantallas de G4 MUST usar el sistema de diseño común del
  proyecto, mantener la jerarquía visual y los estados accesibles definidos, y
  MUST NOT introducir paletas o temas locales que diverjan del sistema común.
- **FR-022**: G4 MUST consumir los eventos versionados `evento.cambiado` de G2
  y `cuota.vence` de G3 y convertirlos en avisos para los destinatarios incluidos
  en cada evento, sin consultar los datos internos de los módulos emisores.
  El procesamiento de un mismo evento MUST ser idempotente.
- **FR-023**: G4 MUST permitir que una persona visitante envíe una solicitud de
  contacto desde el formulario «Quiero unirme» y recibir confirmación cuando la
  solicitud válida quede registrada.
- **FR-024**: El formulario «Quiero unirme» MUST solicitar únicamente el nombre
  de la persona adulta de contacto, al menos uno entre email y teléfono, un
  interés opcional (`general`, `base`, `senior` u `otro`) y la aceptación del
  aviso de privacidad. MUST NOT solicitar datos identificativos del menor; la
  persona adulta/tutora actúa como contacto para solicitudes relativas a menores.
- **FR-025**: Solo `club_admin` MUST poder consultar solicitudes de contacto
  registradas en G4; cualquier otro perfil o persona no autenticada MUST recibir
  un error explícito y no obtener datos de contacto.
- **FR-026**: Solo `club_admin` MUST poder actualizar el seguimiento de una
  solicitud de contacto mediante las transiciones `recibida` →
  `en_seguimiento` → `cerrada`. G4 MUST registrar el actor y la fecha de cada
  transición y rechazar las demás con `409`.
- **FR-027**: G4 MUST reflejar el estado real de cada unidad de equipación.
  Para equipaciones reutilizables MUST conservar la trazabilidad de asignación,
  devolución y limpieza, sin aplicar ese ciclo a prendas no reutilizables.

### Reglas de permisos y códigos de error

| Operación | Público | Jugador/familiar | Entrenador | Personal material | Administrador |
|---|---:|---:|---:|---:|---:|
| Leer noticias publicadas | Sí | Sí | Sí | Sí | Sí |
| Crear noticias | No | No | No | No | Sí |
| Enviar solicitud de contacto | Sí | Sí | Sí | Sí | Sí |
| Consultar solicitudes de contacto | No | No | No | No | Sí |
| Leer avisos propios | No | Sí | Sí | Sí | Sí |
| Emitir aviso urgente | No | No | No (v1 solo lectura) | No | Sí (`club_admin` / `communications_staff`) |
| Consultar equipación propia | No | Sí, vinculado | Sí, vinculado | Sí | Sí |
| Consultar equipación de deportista vinculado | No | Sí, con relación validada | No aplica | No aplica | No aplica |
| Consultar equipación de terceros | No | No | Sí, con ámbito | Sí, con ámbito | Sí, con ámbito |
| Registrar incidencia | No | Sí | Sí | No | No |
| Actualizar estado de material | No | No | No | Sí | No |
| Resolver o rechazar incidencia | No | No | No | Sí | No |
| Actualizar seguimiento de contacto | No | No | No | No | Sí |

| Código HTTP | Código estable | Uso |
|---:|---|---|
| `400` | `g4.validation.invalid` | Campo ausente, formato o valor fuera de catálogo |
| `401` | `g4.auth.required` | Sesión ausente, inválida o no validada por Infraestructura |
| `403` | `g4.permission.denied` | Rol o ámbito sin autorización |
| `404` | `g4.resource.not_found` | Recurso inexistente o deliberadamente no visible |
| `409` | `g4.state.conflict` | Transición incompatible o conflicto de versión |
| `422` | `g4.business.invalid` | Datos con formato válido pero regla de negocio incumplida |
| `503` | `g4.dependency.unavailable` | Dependencia necesaria no disponible y no sustituible de forma segura |

### Key Entities

- **Noticia**: publicación pública o institucional. Tiene `id`, título,
  resumen, contenido, categoría, tipo, CTA opcional, autor y fechas.
- **Aviso**: comunicación segmentada con prioridad, tipo, destinatarios,
  emisor, estado y vigencia.
- **SolicitudContacto**: petición enviada desde el formulario público «Quiero
  unirme», propiedad de G4 y registrada para que el club pueda dar seguimiento.
- **Equipacion**: unidad física de inventario, con prenda, talla, dorsal
  opcional, indicador reutilizable, estado actual, referencia `userId` de G1 y
  auditoría de actualización. G4 no almacena `deportistaId` ni copia nombres
  de G2.
- **HistorialEquipacion**: movimientos inmutables de cada unidad, incluidos
  asignación, devolución y limpieza cuando el ciclo de la prenda lo requiere.
- **IncidenciaMaterial**: reporte de rotura, desperfecto, pérdida o talla
  incorrecta asociado a una equipación y a sus usuarios.
- **ReferenciaExterna**: identificador opaco, como `userId` o un ámbito
  explícitamente autorizado en un contrato. G4 no almacena el perfil completo
  asociado.

### Campos y catálogos

#### Noticia

| Campo | Tipo | Obligatorio | Regla |
|---|---|---:|---|
| `id` | string | Respuesta | Generado por G4 |
| `titulo` | string | Sí | Texto breve y accesible |
| `resumen` | string | Sí | Extracto para tarjeta |
| `contenido` | string | Sí | Contenido completo |
| `categoria` | enum | Sí | `general`, `base`, `senior` |
| `tipo` | enum | Sí | `noticia`, `jornada_puertas_abiertas`, `acto_institucional` |
| `imagenUrl` | string/null | No | URL segura |
| `cta` | object/null | No | `texto`, `url`, `externo`; «Quiero unirme» abre el formulario de G4 |
| `autorUserId` | string | Persistencia | `userId` de Infraestructura |
| `publicada` | boolean | Sí | Solo las publicadas son públicas |
| `fechaPublicacion` | datetime | Sí | ISO 8601 con zona horaria |
| `fechaActualizacion` | datetime | Sí | ISO 8601 con zona horaria |

#### SolicitudContacto

| Campo | Tipo | Obligatorio | Regla |
|---|---|---:|---|
| `id` | string | Respuesta | Identificador generado por G4 |
| `nombreContacto` | string | Sí | Nombre de la persona adulta de contacto |
| `email` | string/null | Condicional | Email válido si se proporciona; email o teléfono debe estar presente |
| `telefono` | string/null | Condicional | Teléfono válido si se proporciona; email o teléfono debe estar presente |
| `interes` | enum/null | No | `general`, `base`, `senior`, `otro` |
| `aceptaAvisoPrivacidad` | boolean | Sí | Debe ser `true` para registrar la solicitud |
| `estado` | enum | Sí | `recibida` → `en_seguimiento` → `cerrada`; solo `club_admin` transiciona |
| `creadaEn` | datetime | Sí | ISO 8601 con zona horaria |
| `actualizadaPorUserId` | string/null | Sí | Administrador de la última transición; nulo al crear |
| `actualizadaEn` | datetime/null | Sí | Fecha de la última transición; nula al crear |

#### Aviso

| Campo | Tipo | Obligatorio | Regla |
|---|---|---:|---|
| `id` | string | Sí | Identificador generado por G4 |
| `titulo` | string | Sí | Texto corto |
| `mensaje` | string | Sí | Información accionable |
| `prioridad` | enum | Sí | `informativa`, `importante`, `urgente` |
| `tipo` | enum | Sí | `general`, `cambio_campo`, `actividad`, `material`, `cuota_vence` |
| `origen` | enum | Sí | `manual`, `fuente_conselleria`, `evento_g2`, `evento_g3` |
| `fuenteExternaId` | string/null | No | Identificador de la fuente cuando el origen es Conselleria |
| `claveIdempotencia` | string/null | Condicional | Clave estable de evento; obligatoria para `evento_g2` y `evento_g3` |
| `rolesDestino` | array<enum> | Sí | Roles receptores |
| `userIdsDestino` | array<string> | No | Usuarios concretos |
| `ambitosDestino` | array<string> | No | Referencias de ámbito autorizadas |
| `emisorUserId` | string/null | Sí | Identidad G1 para avisos manuales; nulo para orígenes automáticos |
| `estado` | enum | Sí | `activo`, `archivado` |
| `creadoEn` | datetime | Sí | ISO 8601 |
| `expiraEn` | datetime/null | Sí | Obligatorio para `urgente` |

#### Equipacion

| Campo | Tipo | Obligatorio | Regla |
|---|---|---:|---|
| `id` | string | Sí | Identificador opaco de la unidad física |
| `userId` | string/null | Sí | Usuario asignado de G1; nulo si no hay asignación vigente |
| `prenda` | enum | Sí | `camiseta`, `pantalon`, `chandal`, `sudadera`, `otra` |
| `talla` | string | Sí | Valor validado por G4 |
| `numero` | string/null | No | Dorsal o identificador |
| `reutilizable` | boolean | Sí | Determina si aplica devolución y limpieza |
| `estado` | enum | Sí | `pendiente`, `asignada`, `pendiente_devolucion`, `pendiente_lavar`, `en_lavado`, `limpia_lista`, `incidencia`, `baja` |
| `asignadaEn` | datetime/null | Sí | Obligatoria cuando está asignada |
| `devueltaEn` | datetime/null | Sí | Obligatoria tras la devolución de una unidad reutilizable |
| `limpiezaEn` | datetime/null | Sí | Fecha de la última limpieza completada |
| `actualizadaPorUserId` | string/null | Sí | Usuario que actualizó; nulo antes de la primera actualización |
| `actualizadaEn` | datetime | Sí | ISO 8601 |

#### HistorialEquipacion

| Campo | Tipo | Obligatorio | Regla |
|---|---|---:|---|
| `id` | string | Sí | Identificador del movimiento |
| `equipacionId` | string | Sí | Unidad física de G4 |
| `accion` | enum | Sí | `creada`, `asignada`, `devolucion_pendiente`, `devuelta`, `lavado_pendiente`, `lavado_iniciado`, `limpia_lista`, `incidencia`, `baja` |
| `userId` | string/null | Sí | Usuario asignado o afectado; nulo si no aplica |
| `actorUserId` | string | Sí | Personal de material autenticado |
| `estadoAnterior` | enum/null | Sí | Estado previo |
| `estadoNuevo` | enum | Sí | Estado resultante |
| `creadaEn` | datetime | Sí | ISO 8601; registro append-only |

#### IncidenciaMaterial

| Campo | Tipo | Obligatorio | Regla |
|---|---|---:|---|
| `id` | string | Respuesta | Identificador de incidencia |
| `equipacionId` | string | Sí | Referencia a una equipación de G4 |
| `userIdReportante` | string | Sí | Usuario autenticado |
| `userIdDeportista` | string | Sí | Referencia validada al afectado |
| `tipo` | enum | Sí | `rotura`, `desperfecto`, `perdida`, `talla_incorrecta`, `otro` |
| `descripcion` | string | Sí | Explicación accionable |
| `prioridad` | enum | Sí | `normal`, `urgente` |
| `estado` | enum | Sí | `abierta`, `en_revision`, `resuelta`, `rechazada` |
| `creadaEn` | datetime | Sí | ISO 8601 |
| `resueltaEn` | datetime/null | Sí | Solo al cerrar |

## Contrato inicial de API REST

### Convenciones comunes

- Las rutas usan el prefijo `/api` y los nombres funcionales definidos aquí.
- Las fechas usan ISO 8601 con zona horaria.
- Los IDs son opacos y no se interpretan como índices.
- Las colecciones responden con `items`, `page`, `limit` y `total`.
- Los cuerpos de error usan la forma:

```json
{
  "error": {
    "codigo": "g4.permission.denied",
    "mensaje": "No tienes permiso para realizar esta operación.",
    "campos": []
  }
}
```

### Noticias y agenda

#### `GET /api/v1/comunicacion/noticias`

Parámetros opcionales: `categoria`, `page` (por defecto `1`) y `limit` (por
defecto `20`, máximo `100`). Solo devuelve publicaciones con `publicada=true`.

Respuesta `200`:

```json
{
  "items": [
    {
      "id": "not-001",
      "titulo": "Jornada de puertas abiertas",
      "resumen": "Ven a conocer el club.",
      "contenido": "Actividad abierta para nuevas familias.",
      "categoria": "general",
      "tipo": "jornada_puertas_abiertas",
      "imagenUrl": null,
      "cta": {
        "texto": "Quiero unirme",
        "url": "/quiero-unirme",
        "externo": false
      },
      "publicada": true,
      "fechaPublicacion": "2026-11-23T09:00:00+01:00",
      "fechaActualizacion": "2026-11-23T09:00:00+01:00"
    }
  ],
  "page": 1,
  "limit": 20,
  "total": 1
}
```

Errores: `400 g4.validation.invalid` para categoría o paginación inválida.

#### `GET /api/v1/comunicacion/noticias/{id}`

Devuelve el detalle público de una noticia publicada. Responde `200` con un
objeto `Noticia`. Responde `404 g4.resource.not_found` si no existe o no está
publicada.

#### `POST /api/v1/comunicacion/noticias`

Requiere `club_admin`. Payload:

```json
{
  "titulo": "Cambio de horario",
  "resumen": "Actualización de la actividad.",
  "contenido": "La actividad comenzará a las 18:00.",
  "categoria": "senior",
  "tipo": "noticia",
  "imagenUrl": null,
  "cta": null,
  "publicada": false
}
```

G4 obtiene `autorUserId` de la identidad autenticada. Responde `201` con el
objeto `Noticia` creado. Errores: `400 g4.validation.invalid`, `401
g4.auth.required`, `403 g4.permission.denied` y `409 g4.state.conflict`
si existe un conflicto de publicación.

#### `POST /api/v1/comunicacion/solicitudes-contacto`

Público. Registra una `SolicitudContacto` enviada desde el formulario
«Quiero unirme». Payload:

```json
{
  "nombreContacto": "Ana Pérez",
  "email": "ana@example.org",
  "telefono": null,
  "interes": "base",
  "aceptaAvisoPrivacidad": true
}
```

Responde `201` con `id`, `estado=recibida` y `creadaEn`, además de una
confirmación para la persona. Devuelve `400 g4.validation.invalid` si falta el
nombre, no se proporciona ningún medio de contacto, un medio tiene formato
inválido o no se acepta el aviso de privacidad.

#### `GET /api/v1/comunicacion/solicitudes-contacto`

Requiere `club_admin`. Devuelve las solicitudes registradas con paginación;
solo incluye datos personales en esta respuesta autorizada. Responde `401
g4.auth.required` si no hay sesión válida y `403
g4.permission.denied` para cualquier perfil distinto de `club_admin`.

#### `PATCH /api/v1/comunicacion/solicitudes-contacto/{id}/estado`

Requiere `club_admin`. Payload:

```json
{
  "estado": "en_seguimiento"
}
```

Responde `200` con la solicitud actualizada y registra el actor autenticado y
la fecha. Errores: `400 g4.validation.invalid`, `401
g4.auth.required`, `403 g4.permission.denied`, `404
g4.resource.not_found` y `409 g4.state.conflict` para transiciones distintas de
`recibida` → `en_seguimiento` o `en_seguimiento` → `cerrada`.

### Avisos y alertas

#### `GET /api/v1/comunicacion/avisos`

Requiere sesión autenticada. Acepta `page`, `limit` y opcionalmente
`soloActivos=true`. `userId`, rol y ámbito se derivan de la sesión validada;
no se aceptan como autoridad los valores enviados por el cliente.

Respuesta `200`:

```json
{
  "items": [
    {
      "id": "avi-001",
      "titulo": "Cambio urgente de campo",
      "mensaje": "El entrenamiento pasa al campo 2.",
      "prioridad": "urgente",
      "tipo": "cambio_campo",
      "estado": "activo",
      "creadoEn": "2026-11-23T10:00:00+01:00",
      "expiraEn": "2026-11-23T20:00:00+01:00"
    }
  ],
  "page": 1,
  "limit": 20,
  "total": 1
}
```

Errores: `400 g4.validation.invalid`, `401 g4.auth.required` y `503
g4.dependency.unavailable` si no se puede validar el contexto.

La respuesta contiene únicamente los avisos visibles para la sesión validada;
no expone la lista completa de otros usuarios destinatarios.

#### `POST /api/v1/comunicacion/avisos`

Requiere `coach` o `club_admin`, según prioridad y ámbito. Payload:

```json
{
  "titulo": "Cambio urgente de campo",
  "mensaje": "El entrenamiento pasa al campo 2.",
  "prioridad": "urgente",
  "tipo": "cambio_campo",
  "rolesDestino": [],
  "userIdsDestino": ["usr-123", "usr-456"],
  "ambitosDestino": [],
  "expiraEn": "2026-11-23T20:00:00+01:00"
}
```

G4 obtiene `emisorUserId` de la sesión. Responde `201` con el `Aviso` creado.
Para un colectivo, el administrador proporciona los `userId` desde el flujo del
módulo propietario; G4 no consulta ni expande equipos, categorías o colectivos.
Un aviso urgente sin `expiraEn` o destinatarios explícitos responde `400
g4.validation.invalid`. Otros errores: `401`, `403` y `503`.

### Equipaciones

#### `GET /api/v1/equipaciones/{userId}`

Requiere que `{userId}` sea el usuario autenticado, un deportista legalmente
vinculado al familiar autenticado o una persona dentro del ámbito autorizado
del rol. La relación familiar se valida con Infraestructura; G4 no la infiere
ni la almacena como perfil. Respuesta `200`:

```json
{
  "items": [
    {
      "id": "eq-001",
      "userId": "usr-123",
      "prenda": "camiseta",
      "talla": "M",
      "numero": "10",
      "reutilizable": true,
      "estado": "asignada",
      "asignadaEn": "2026-09-01T10:00:00+02:00",
      "devueltaEn": null,
      "limpiezaEn": null,
      "actualizadaPorUserId": "usr-material-1",
      "actualizadaEn": "2026-09-01T10:00:00+02:00"
    }
  ]
}
```

Errores: `401`, `403 g4.permission.denied` o `404
g4.resource.not_found` cuando se oculte un recurso no visible.

#### `PATCH /api/v1/equipaciones/{id}/estado`

Requiere `kit_staff`. Payload:

```json
{
  "estado": "asignada",
  "userId": "usr-123"
}
```

El cuerpo de asignación incluye el `userId` de G1; G4 valida la identidad y no
solicita un `deportistaId` ni un nombre a G2. G4 obtiene
`actualizadaPorUserId` de la sesión, crea un movimiento de historial y responde
`200` con la `Equipacion` actualizada. Una unidad reutilizable solo puede
reasignarse desde `limpia_lista`; las prendas no reutilizables no aceptan
estados de devolución/limpieza. Errores: `400 g4.validation.invalid`, `401`,
`403`, `404` y `409 g4.state.conflict` para una transición no permitida.

### Incidencias

#### `POST /api/v1/equipaciones/incidencia`

Requiere `player`, `tutor` o `coach`. Payload:

```json
{
  "equipacionId": "eq-001",
  "userIdDeportista": "usr-123",
  "tipo": "rotura",
  "descripcion": "La costura de la manga está rota.",
  "prioridad": "normal"
}
```

G4 obtiene `userIdReportante`, crea el estado `abierta` y responde `201`:

```json
{
  "id": "inc-001",
  "equipacionId": "eq-001",
  "userIdReportante": "usr-familiar-1",
  "userIdDeportista": "usr-123",
  "tipo": "rotura",
  "descripcion": "La costura de la manga está rota.",
  "prioridad": "normal",
  "estado": "abierta",
  "creadaEn": "2026-11-23T10:35:00+01:00",
  "resueltaEn": null
}
```

Errores: `400 g4.validation.invalid`, `401`, `403`, `404` si la equipación no
pertenece al ámbito permitido y `409 g4.state.conflict` si existe una
incidencia incompatible.

#### `PATCH /api/v1/equipaciones/incidencia/{id}/estado`

Requiere `kit_staff`. Payload:

```json
{
  "estado": "resuelta"
}
```

G4 obtiene el usuario que realiza la transición de la sesión y responde `200`
con la `IncidenciaMaterial` actualizada. `resueltaEn` se establece al usar
`resuelta` y permanece nulo al usar `rechazada`. Errores: `400
g4.validation.invalid`, `401`, `403`, `404` y `409 g4.state.conflict`.

## Dependencias y trabajo paralelo

| Dependencia | Datos consumidos por G4 | Política de integración |
|---|---|---|
| G1 Infraestructura | `userId` (`^usr_...`), sesión JWT Bearer, `roles` y `permissions` | Contrato OpenAPI/REST `openapi.v1.yaml`; sin NuGet de DTOs; no resuelve ámbitos (`D-003`), no expone contactos (`D-017`), ni `/dependents` ni Conselleria en Fase A |
| G2 Gestión Deportiva | Consulta de ámbitos deportivos (`D-003`) y evento versionado `evento.cambiado {eventId, destinatarios, texto}` | G2 publica su contrato de ámbitos y emite el evento; G4 no accede a sus tablas internas |
| G3 Socios y Cuotas | Evento `cuota.vence {eventId, userId, fecha}` (G3 resuelve `userId` del tutor si es menor y decide anticipación) | Acuerdo base cerrado con prueba conjunta de idempotencia; falta solo confirmar `eventId` y transporte |
| Fuente de Conselleria | Cambios urgentes de campo | Creación manual autorizada en G4 en la primera entrega (`origen=manual`) |

Cada proveedor debe publicar el contrato y un mock fiel antes de la integración
real. G4 mantiene adaptadores y consumidores de eventos contra contratos, nunca
contra bases de datos, APIs de consulta de colectivos ni modelos internos de
otros grupos. Para avisos manuales, el emisor aporta la lista explícita de
destinatarios y G4 valida su autorización mediante los contratos autorizados.

Los mocks de G4 deben incluir como mínimo:

- Una noticia publicada por cada categoría.
- Una jornada con CTA «Quiero unirme».
- Un aviso informativo y un aviso urgente de cambio de campo segmentado.
- Eventos simulados `evento.cambiado` y `cuota.vence` con identidad estable
  y destinatarios definidos por el contrato.
- Una equipación pendiente y otra entregada.
- Una incidencia abierta y ejemplos de `400`, `401`, `403`, `404`, `409` y
  `503`.

El mock debe poder sustituirse por el proveedor real sin cambiar las respuestas
que consumen las vistas. Las pruebas deben ejecutarse con el mock y con
respuestas de contrato congeladas para que G4 pueda avanzar aunque G1, G2 o G3
no estén disponibles.

## Assumptions

- La Constitución v1.4.0 es normativa: este módulo pertenece al Grupo 4 (G4),
  Comunicaciones y Equipaciones. G3 corresponde a Socios y Cuotas.
- La autenticación y la resolución de roles pertenecen a G1.
- G1 es responsable de validar la fuente externa de Conselleria y publicar el
  contrato REST de avisos automáticos; G4 no se conecta directamente a ella.
- G4 es responsable de sus propios datos y genera sus IDs internos.
- Las rutas de esta especificación usan el versionado por ruta **`/api/v1/`** acordado con G1/G2/G3/G4; el periodo de compatibilidad y deprecación para futuros cambios incompatibles (`v2`) se documenta antes de publicar. Los cambios incompatibles requieren nueva versión y migración.
- Las publicaciones no publicadas son visibles únicamente para roles
  autorizados de administración.
- La lista de destinatarios de un aviso urgente debe ser explícita por rol,
  usuario o ámbito, y debe tener caducidad.
- Para segmentación manual por equipo, categoría, socios o federados, el emisor
  aporta los `userId` explícitos; G4 no resuelve colectivos consultando G2/G3.
- El borrador de eventos v1 propone `evento.cambiado {eventId,
  destinatarios, texto}` y `cuota.vence {eventId, userId, fecha}`. Para G3, la
  Constitución lista `{userId, fecha}`; G3 debe aprobar la extensión estable
  `eventId` antes de cerrar el contrato o habilitar integración real. El
  transporte y sus políticas de entrega quedan pendientes; G4 no presupone
  Azure Service Bus ni otro proveedor.
- Los avisos automáticos de Conselleria y los avisos manuales usan el mismo
  contrato de salida; el campo `origen` permite distinguirlos.
- Las identidades y permisos simulados se habilitan únicamente en desarrollo y
  pruebas; ningún entorno real puede activar ese fallback.

## Decisiones pendientes

- **Perfil de rendimiento (SC-003):** G4 debe fijar en `quickstart.md` el
  conjunto de datos y el perfil de red reproducible antes de medir el umbral.
- **Protocolo de aceptación móvil (SC-007):** G4 debe documentar en
  `quickstart.md` la muestra, perfiles, dispositivos y tareas observadas antes
  de medir la tasa de finalización.
- **Versionado inicial de las APIs REST (CERRADA):** Se adopta el versionado por ruta **`/api/v1/`** (acordado con G1/G2/G3/G4); solo queda definir el periodo de deprecación antes de publicar cambios incompatibles (`v2`).
- **Proveedor relacional:** seleccionar el proveedor compatible con EF Core y
  registrar alternativas y decisión de proyecto. Responsable: equipo del
  proyecto; afecta a persistencia y despliegue.
- **Tratamiento de solicitudes de contacto:** el plazo de conservación y la
  revisión legal del aviso de privacidad deben acordarse antes de usar datos
  reales. Responsable: equipo del proyecto, por confirmar.
- **Protección del formulario público:** definir controles contra envíos
  automatizados y límites de frecuencia antes de publicar el formulario.
  Responsable: equipo del proyecto, por confirmar.
- **Canal web público:** G4 es propietario de las solicitudes; la ubicación e
  integración de la página pública «Quiero unirme» depende del propietario del
  canal público, aún por acordar.
- **Integración de eventos:** acordar el transporte antes de la integración
  real y confirmar con G3 la identidad `eventId` de `cuota.vence`. Alternativas
  de transporte: Azure Service Bus u otro mecanismo aprobado.
- **Mapeo de avisos automáticos:** acordar prioridad y texto de presentación
  cuando el evento fuente no incluya esos campos; G4 no debe inferirlos.

## Success Criteria

### Measurable Outcomes

- **SC-001**: El 100% de las noticias públicas se puede filtrar correctamente
  por `general`, `base` y `senior`.
- **SC-002**: El 100% de las respuestas de avisos excluye mensajes fuera del
  rol, usuario o ámbito validado.
- **SC-003**: Al menos el 95% de las consultas de noticias y equipaciones
  muestran un resultado o un estado vacío/error comprensible en un máximo de
  2 segundos bajo el perfil de red reproducible y el conjunto de datos
  documentados en `quickstart.md`.
- **SC-004**: El 100% de las operaciones de escritura no autorizadas devuelve
  `403` y no modifica datos.
- **SC-005**: El 100% de las incidencias válidas conserva el usuario reportante,
  el deportista afectado y el estado inicial `abierta`.
- **SC-006**: El equipo G4 puede ejecutar sus pruebas funcionales con los mocks
  aunque cualquiera de los proveedores G1, G2 o G3 no esté disponible.
- **SC-007**: En la muestra de aceptación móvil documentada en `quickstart.md`,
  al menos el 90% de las personas completa sin ayuda cada tarea observada:
  consultar una noticia, leer un aviso y registrar una incidencia.
- **SC-008**: El 100% de las pantallas de G4 supera el checklist común de
  sistema de diseño y accesibilidad en móvil y escritorio, incluidos los modos
  claro, oscuro, alto contraste y automático.
- **SC-009**: El 100% de las solicitudes válidas enviadas desde «Quiero
  unirme» queda registrada en G4 y recibe confirmación; las inválidas muestran
  los campos que deben corregirse.
- **SC-010**: El 100% de las consultas de solicitudes de contacto de personas
  no autenticadas o perfiles distintos de `club_admin` se rechaza sin
  exponer datos personales.
- **SC-011**: El 100% de las transiciones de seguimiento de contacto válidas
  registra el actor y la fecha; las inválidas se rechazan con `409`.
- **SC-012**: El 100% de los cambios en unidades reutilizables conserva los
  movimientos de asignación, devolución y limpieza, y evita su reasignación
  antes del estado `limpia_lista`.
