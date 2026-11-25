# Data Model: Comunicaciones y Equipaciones (G4)

## Ownership

G4 es propietario de las entidades de este documento. Las equipaciones solo
guardan el `userId` de G1; G4 no almacena `deportistaId` ni copia nombres de
G2. Los identificadores externos que sean necesarios en otros contratos son
opacos. G4 no replica perfiles, roles, directorios, colectivos ni vínculos
familiares, y no consulta G2/G3 para resolver destinatarios manuales.

## Noticia

Representa una publicación pública o institucional.

| Campo | Tipo | Obligatorio | Regla |
|---|---|---:|---|
| `id` | string | Respuesta | Único y generado por G4 |
| `titulo` | string | Sí | Texto breve y accesible |
| `resumen` | string | Sí | Extracto para tarjeta |
| `contenido` | string | Sí | Contenido completo |
| `categoria` | enum | Sí | `general`, `base`, `senior` |
| `tipo` | enum | Sí | `noticia`, `jornada_puertas_abiertas`, `acto_institucional` |
| `imagenUrl` | string/null | No | URL segura |
| `cta` | object/null | No | `texto`, `url`, `externo` |
| `autorUserId` | string | Persistencia | `userId` validado por G1 |
| `publicada` | boolean | Sí | Solo las publicadas son públicas |
| `fechaPublicacion` | datetime | Sí | ISO 8601 |
| `fechaActualizacion` | datetime | Sí | ISO 8601 |

## Aviso

Representa una comunicación segmentada o alerta urgente.

| Campo | Tipo | Obligatorio | Regla |
|---|---|---:|---|
| `id` | string | Sí | Único y generado por G4 |
| `titulo` | string | Sí | Texto corto |
| `mensaje` | string | Sí | Información accionable |
| `prioridad` | enum | Sí | `informativa`, `importante`, `urgente` |
| `tipo` | enum | Sí | `general`, `cambio_campo`, `actividad`, `material`, `cuota_vence` |
| `origen` | enum | Sí | `manual`, `fuente_conselleria`, `evento_g2`, `evento_g3` |
| `fuenteExternaId` | string/null | No | Solo para origen `fuente_conselleria` |
| `claveIdempotencia` | string/null | No | Obligatoria para avisos derivados de eventos; única por origen |
| `rolesDestino` | array<enum> | Sí | Roles receptores |
| `userIdsDestino` | array<string> | No | Destinatarios explícitos; G4 no expande colectivos |
| `ambitosDestino` | array<string> | No | Referencias opacas autorizadas, nunca consultadas en G2/G3 |
| `emisorUserId` | string/null | Sí | Identidad validada por G1; nulo para orígenes automáticos |
| `estado` | enum | Sí | `activo`, `archivado` |
| `creadoEn` | datetime | Sí | ISO 8601 |
| `expiraEn` | datetime/null | Sí | Obligatorio para `urgente` |

## SolicitudContacto

Representa una petición pública de contacto de «Quiero unirme». G4 es
propietario del registro y solo `administrador` puede consultarlo o actualizar
su seguimiento.

| Campo | Tipo | Obligatorio | Regla |
|---|---|---:|---|
| `id` | string | Respuesta | Único y generado por G4 |
| `nombreContacto` | string | Sí | Persona adulta de contacto; no se solicitan datos identificativos del menor |
| `email` | string/null | Condicional | Si se proporciona, debe tener formato válido; email o teléfono es obligatorio |
| `telefono` | string/null | Condicional | Si se proporciona, debe tener formato válido; email o teléfono es obligatorio |
| `interes` | enum/null | No | `general`, `base`, `senior`, `otro` |
| `aceptaAvisoPrivacidad` | boolean | Sí | Debe ser `true` para crear la solicitud |
| `estado` | enum | Sí | `recibida`, `en_seguimiento`, `cerrada` |
| `creadaEn` | datetime | Sí | ISO 8601 |
| `actualizadaPorUserId` | string/null | Sí | Administrador de la última transición; nulo al crear |
| `actualizadaEn` | datetime/null | Sí | ISO 8601; nula al crear |

## Equipacion

Representa una unidad física de inventario y su estado actual.

| Campo | Tipo | Obligatorio | Regla |
|---|---|---:|---|
| `id` | string | Sí | Identificador opaco de la unidad física |
| `userId` | string/null | Sí | Usuario asignado de G1; nulo sin asignación vigente |
| `prenda` | enum | Sí | `camiseta`, `pantalon`, `chandal`, `sudadera`, `otra` |
| `talla` | string | Sí | Catálogo validado por G4 |
| `numero` | string/null | No | Dorsal |
| `reutilizable` | boolean | Sí | Determina si aplica devolución y limpieza |
| `estado` | enum | Sí | `pendiente`, `asignada`, `pendiente_devolucion`, `pendiente_lavar`, `en_lavado`, `limpia_lista`, `incidencia`, `baja` |
| `asignadaEn` | datetime/null | Sí | No nula cuando tiene asignación vigente |
| `devueltaEn` | datetime/null | Sí | Última devolución registrada |
| `limpiezaEn` | datetime/null | Sí | Última limpieza completada |
| `actualizadaPorUserId` | string/null | Sí | Usuario de `personal_material` |
| `actualizadaEn` | datetime | Sí | ISO 8601 |

## HistorialEquipacion

Registro append-only de cada cambio relevante de una unidad. Conserva los ciclos
repetidos de asignación, devolución y limpieza sin duplicar la identidad del
deportista.

| Campo | Tipo | Obligatorio | Regla |
|---|---|---:|---|
| `id` | string | Sí | Identificador opaco generado por G4 |
| `equipacionId` | string | Sí | Unidad física de G4 |
| `accion` | enum | Sí | `creada`, `asignada`, `devolucion_pendiente`, `devuelta`, `lavado_pendiente`, `lavado_iniciado`, `limpia_lista`, `incidencia`, `baja` |
| `userId` | string/null | Sí | Usuario asignado o afectado; nulo si no aplica |
| `actorUserId` | string | Sí | `userId` autenticado de `personal_material` |
| `estadoAnterior` | enum/null | Sí | Estado anterior; nulo al crear la unidad |
| `estadoNuevo` | enum | Sí | Estado resultante de la operación |
| `creadaEn` | datetime | Sí | ISO 8601; el registro no se modifica ni elimina |

## IncidenciaMaterial

Representa un reporte de material pendiente de revisión.

| Campo | Tipo | Obligatorio | Regla |
|---|---|---:|---|
| `id` | string | Respuesta | Único y generado por G4 |
| `equipacionId` | string | Sí | Referencia a `Equipacion` |
| `userIdReportante` | string | Sí | Usuario autenticado |
| `userIdDeportista` | string | Sí | Referencia validada al afectado |
| `tipo` | enum | Sí | `rotura`, `desperfecto`, `perdida`, `talla_incorrecta`, `otro` |
| `descripcion` | string | Sí | Texto accionable |
| `prioridad` | enum | Sí | `normal`, `urgente` |
| `estado` | enum | Sí | `abierta`, `en_revision`, `resuelta`, `rechazada` |
| `creadaEn` | datetime | Sí | ISO 8601 |
| `resueltaEn` | datetime/null | Sí | Solo al resolver |

## Relaciones y transiciones

- Una `Noticia` pertenece a G4 y referencia al autor mediante `autorUserId`.
- Un `Aviso` puede dirigirse a roles, usuarios, ámbitos o una combinación de
  ellos. Un aviso urgente requiere destinatarios explícitos y caducidad. Los
  avisos derivados de `evento.cambiado` o `cuota.vence` conservan una clave de
  idempotencia para evitar duplicados.
- Un `evento.cambiado` de G2 incluye destinatarios ya calculados; un
  `cuota.vence` de G3 identifica al destinatario por `userId`. G4 convierte
  ambos eventos en avisos y no consulta datos de los módulos emisores.
- Una `SolicitudContacto` comienza en `recibida`; solo `administrador` puede
  pasarla a `en_seguimiento` y luego a `cerrada`. Las demás transiciones
  devuelven `409 CONFLICTO_ESTADO`.
- Una `Equipacion` puede tener varias `IncidenciaMaterial`.
- Cada cambio de estado de una `Equipacion` crea un `HistorialEquipacion` en la
  misma operación; el actor y el cambio quedan auditados.
- Una unidad reutilizable sigue el ciclo
  `limpia_lista` → `asignada` → `pendiente_devolucion` → `pendiente_lavar` →
  `en_lavado` → `limpia_lista`. La asignación exige un `userId`; al registrar
  la devolución, la unidad deja de tener una asignación vigente.
- Una unidad no reutilizable no puede entrar en estados de devolución o lavado.
- `asignadaEn`, `devueltaEn` y `limpiezaEn` reflejan el ciclo vigente y la
  última operación; el historial conserva las operaciones anteriores.
- Crear una incidencia no cambia automáticamente el estado de la equipación.
- Solo `personal_material` puede cambiar estados de equipación e incidencia.
- Una incidencia nueva empieza en `abierta`; las transiciones incompatibles
  devuelven `409 CONFLICTO_ESTADO`.
