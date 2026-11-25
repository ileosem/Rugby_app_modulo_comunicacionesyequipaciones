<!--
Sync Impact Report
==================
Version change: 1.3.0 → 1.4.0
Bump rationale: Se incorpora el sistema de diseño y las pautas de interfaz como normativa común
para todos los grupos. Se consolida en esta constitución la guía visual 1.0 del Club de Rugby La
Safor, incluyendo tokens, temas, layouts, componentes, controles, accesibilidad y aceptación
visual. No se alteran los límites funcionales, la propiedad de datos ni los contratos existentes.

Cambios principales:
  - Nuevo Principio VII: coherencia visual y sistema de diseño común.
  - Los principios anteriores VII–X pasan a ser VIII–XI, manteniendo su contenido.
  - Se integra la guía del sistema de diseño como sección normativa de esta constitución.
  - La guía visual se adapta al marco común: los estilos y componentes no conceden permisos ni
    modifican el alcance de cada módulo.

Se conserva el reparto modular vigente:
  - G1 Infraestructura.
  - G2 Gestión Deportiva.
  - G3 Socios y Cuotas.
  - G4 Comunicaciones y Equipaciones.

Principios:
  I. Fidelidad al dominio y control del alcance
  II. Arquitectura modular e independiente
  III. Desarrollo guiado por contratos (API-First)
  IV. Seguridad, privacidad e identidad única (NON-NEGOTIABLE)
  V. Integridad de datos y trazabilidad
  VI. Experiencia por rol, accesibilidad e idioma
  VII. Coherencia visual y sistema de diseño común
  VIII. Calidad comprobable y pruebas
  IX. Simplicidad y mantenimiento
  X. Requisitos confirmados frente a decisiones pendientes
  XI. Integración progresiva con datos simulados

Decisiones pendientes existentes permanecen abiertas y no se resuelven por esta enmienda.
-->

# Constitución del Gestor del Club de Rugby (València Rugby Club)

Esta constitución establece las reglas de producto, ingeniería, integración, experiencia de
usuario y diseño visual que deben cumplir las especificaciones, planes, tareas e
implementaciones de **todos los módulos** del sistema de gestión del club. Cada módulo puede
añadir una constitución o sección específica con su alcance, pero **no puede contradecir**
esta constitución.

## Principios fundamentales

### I. Fidelidad al dominio y control del alcance

El sistema MUST representar el funcionamiento real del club y MUST NOT atribuirle
responsabilidades que pertenecen a terceros.

- El club utiliza instalaciones públicas de terceros. El sistema solo gestionará y consultará
  las franjas reservadas al club; MUST NOT gestionar la instalación, su mantenimiento, su
  disponibilidad global ni las reservas de otras entidades.
- MUST NOT existir venta de entradas a espectadores como fuente de ingresos. Las cuotas son el
  modelo económico principal. Ventas, patrocinios, gastos, descuentos y regalos se registran
  cuando correspondan a la operativa administrativa.
- Se distinguen las modalidades Rugby 15, Rugby 7 y Rugby Adaptado, y la estructura
  modalidad → categoría → equipo (una categoría puede contener varios equipos).
- Se mantienen diferenciados posible cliente, simpatizante, socio y deportista federado. Ser
  socio y estar federado NO son conceptos equivalentes.
- Las etiquetas de patrocinadores no son excluyentes: un patrocinador puede tener varios ámbitos.
- Las equipaciones reutilizables tienen trazabilidad de asignación, devolución y limpieza; MUST
  NOT suponerse que todas las prendas siguen el mismo ciclo.
- Cada funcionalidad MUST declarar a qué módulo pertenece. Los módulos no aprobados o fuera de
  alcance MUST NOT introducirse como dependencias implícitas. Toda ampliación requiere
  especificación y aprobación explícitas.

### II. Arquitectura modular e independiente

Cada módulo es dueño de sus datos, reglas de negocio, validaciones y ciclo de vida.

- Ningún módulo MUST leer o escribir directamente las tablas, colecciones o repositorios
  internos de otro módulo.
- La integración entre módulos se realiza solo mediante contratos REST versionados y
  documentados, o mediante los eventos de integración definidos en «Contratos compartidos»,
  con propietario identificado.
- Cada equipo MUST poder desarrollar y probar su módulo de forma independiente.
- `userId` es la referencia de vinculación con la identidad; los módulos no duplican el perfil
  completo ni crean identidades ni modifican roles.
- Un módulo se integra en la navegación del proyecto sin alterar rutas ni estilos de otros
  módulos, y reutiliza la sesión y los permisos del proyecto a través de los contratos
  definidos.
- Se evitan duplicaciones de reglas de negocio entre web de gestión, PWA y web pública; las
  reglas viven en el backend.

### III. Desarrollo guiado por contratos (API-First)

Toda comunicación entre frontends, backend y módulos se realiza mediante endpoints REST. Los
únicos eventos asíncronos entre módulos son los definidos en «Contratos compartidos» y tienen el
mismo rigor de contrato (esquema, versión, propietario y compatibilidad).

- El contrato MUST definirse antes de implementar proveedor o consumidor, e incluir método,
  ruta, parámetros, autenticación, autorización, esquema de respuesta, errores y versión.
- Los consumidores MUST NOT depender de detalles internos del proveedor.
- Un cambio incompatible requiere nueva versión de contrato, plan de migración y periodo de
  compatibilidad explícito.
- Las respuestas son deterministas y usan nombres de campo consistentes en español cuando sean
  datos funcionales; los nombres de endpoints permanecen estables.
- Convenciones comunes:
  - Colecciones: lista con metadatos de paginación cuando proceda; recurso: objeto identificado.
  - Fechas en ISO 8601 con zona horaria.
  - Identificadores opacos; no se interpretan como índices secuenciales.
  - `400` petición inválida, `401` identidad ausente o inválida, `403` rol insuficiente,
    `404` recurso inexistente o no visible, `409` conflicto de estado.
  - Los errores incluyen código estable, mensaje para la interfaz y, si es seguro, campos
    afectados. MUST NOT devolverse trazas internas.
- Los contratos se documentan con OpenAPI y Swagger UI (ver Restricciones Técnicas).

### IV. Seguridad, privacidad e identidad única (NON-NEGOTIABLE)

- **Validación en servidor.** La identidad, el rol, el ámbito del recurso y las reglas de
  negocio MUST validarse en el servidor o capa de dominio. Ocultar un botón o validar solo en
  la interfaz NO es control de acceso. El cliente nunca puede elevar privilegios mediante
  parámetros, mocks o cambios de interfaz; un `userId` o `rol` enviado por el cliente no basta
  y MUST contrastarse con la identidad autenticada.
- **Denegación por defecto y mínimo privilegio.** Cada persona tiene una identidad única, aunque
  pueda acumular varios perfiles. La autorización se expresa mediante una matriz explícita de
  permisos por perfil, recurso y ámbito. Añadir un perfil o permiso es un cambio deliberado y
  revisado. La asignación de roles registra quién la concede, a quién y cuándo.
- **Respuestas explícitas.** Las operaciones restringidas devuelven un error explícito, no una
  respuesta vacía que parezca éxito. Los datos se minimizan según rol y contexto; las alertas o
  datos restringidos se filtran antes de llegar al cliente y no son accesibles por
  identificadores alternativos.
- **Datos sensibles.** Los datos de menores y de lesiones/salud requieren protección reforzada:
  solo los consultan quienes los necesitan para sus funciones. Los datos del menor y su tutor
  tienen tratamiento diferenciado, con autorización del tutor, visibilidad restringida y sin
  exposición pública por defecto. Correo y teléfono son obligatorios en el registro; el DNI es
  opcional y solo se exige si el perfil o un requisito legal lo imponen, con acceso restringido.
  Se recoge el mínimo de datos necesario con finalidad declarada.
- **Credenciales y secretos.** Contraseñas con hash adaptativo y sal; sesiones con expiración y
  revocables; secretos fuera del repositorio. Ninguna credencial, token, dato de pago completo,
  dato personal o de salud innecesario MUST aparecer en código, registros, trazas o mensajes de
  error.
- **Reparto:** autenticación, verificación, recuperación, 2FA, roles y matriz base son
  responsabilidad de G1; el resto de módulos las consume por contrato y solo implementa la
  autorización de sus propios recursos. El acceso a las APIs se protegerá mediante OAuth 2.0,
  utilizando tokens de acceso (Bearer) emitidos por el proveedor de autorización acordado.
  OAuth 2.0 define la autorización para acceder a las APIs; si el sistema necesita un protocolo
  de identidad/autenticación de usuario, se concretará si se utiliza OpenID Connect sobre OAuth 2.0.
- **Verificación y recuperación (G1).** El estado de verificación de correo y teléfono forma parte de
  la identidad. La recuperación de cuenta y cualquier segundo factor no revelan si una cuenta
  existe y usan mecanismos de un solo uso con caducidad.
- **Auditoría.** Los eventos de autenticación, cambios de permisos, operaciones administrativas
  sensibles y cambios relevantes de estado dejan traza con marca temporal, actor y resultado,
  sin secretos ni datos personales innecesarios.
- **Errores al usuario.** Comprensibles y sin información interna, datos de terceros ni
  detalles que faciliten accesos no autorizados.
- El cumplimiento de RGPD y normativa española de protección de datos MUST verificarse antes de
  exponer datos reales; los tratamientos de menores, salud y pagos requieren validación legal y
  operativa del club. Esta constitución no sustituye dicha validación.

### V. Integridad de datos y trazabilidad

Las reglas de dominio de esta sección las implementa **únicamente el módulo propietario**
(ver Módulos y Responsabilidades); los demás las consumen por contrato.

- Las reglas de negocio críticas no dependen solo del estado mostrado en pantalla. Las
  modificaciones se validan y mantienen coherencia entre interfaces. Las integraciones externas
  no son fuente de verdad implícita.
- Las entradas se validan y las operaciones relacionadas evitan resultados parciales
  inconsistentes.
- La asistencia distingue como mínimo confirmada, ausencia, lesión y falta de respuesta; la falta
  de respuesta NO se interpreta como confirmación.
- Actividades y entrenamientos se asocian a las franjas reservadas por el club.
- Cuotas, pagos, ventas, patrocinios, gastos, descuentos y regalos son consultables de forma
  consistente desde áreas autorizadas, y el historial identifica concepto y naturaleza de cada
  operación. Un regalo se registra como tal y no se confunde con ingreso efectivo, ni siquiera
  como operación de importe cero. Registrar un pago es dejar constancia de un cobro; no ejecuta
  un cargo bancario.
- Inventario y asignaciones de equipación reflejan el estado real de cada unidad (asignada,
  pendiente de devolución, pendiente de lavar, en lavado, limpia/lista, según el flujo definido).
- Antes de usar datos reales MUST comprobarse la recuperación de copias de seguridad. Los
  cambios con riesgo de pérdida de información requieren estrategia de recuperación.

### VI. Experiencia por rol, accesibilidad e idioma

- **Canales:** web pública (noticias, eventos abiertos, vías de registro), web de gestión para
  PC (administración) y PWA móvil para socios y jugadores, con vista móvil específica para el
  entrenador. La PWA se diseña primero para teléfono y uso táctil con una mano.
- **Segmentación por rol:** la interfaz refleja necesidades y permisos de cada perfil; no se
  impone una interfaz única que exponga funciones irrelevantes o prohibidas. La segmentación no
  puede ocultar el motivo de una acción no disponible ni exponer datos de otro rol.
- **Accesibilidad:** cumplimiento de WCAG 2.1 AA (contraste, foco visible, etiquetas de
  formulario, mensajes de error). Operaciones esenciales compatibles con teclado y tecnologías
  de asistencia; MUST NOT depender de gestos complejos (arrastrar, pellizcar, mantener); áreas
  táctiles suficientes; información importante MUST NOT transmitirse solo por color o iconos sin
  etiqueta. La accesibilidad se comprueba en los flujos principales, no al final.
- **Estados:** todo flujo muestra de forma visible carga, vacío, éxito y error con texto
  comprensible; los errores indican qué ocurrió y cómo corregirlo. Las acciones críticas piden
  confirmación perceptible.
- **Idioma:** español como idioma de referencia, con vocabulario del club (modalidades,
  categorías, equipos, convocatorias, cuotas, fichas federativas, equipaciones) y comprensible
  sin conocimientos técnicos; textos centralizados y traducibles.
- Las vistas de gestión se revisan en resolución de ordenador y las generales en móvil y
  ordenador antes de aceptarse.

### VII. Coherencia visual y sistema de diseño común

Todos los módulos y grupos MUST compartir un único sistema visual y de interacción para que la
PWA, la web de gestión y la web pública se perciban como partes de la misma aplicación.

- El sistema de diseño definido en «Sistema de diseño y pautas de interfaz» es la fuente de
  verdad para tokens, tipografía, paleta, temas, espaciado, layouts, componentes y controles.
- Los grupos MUST reutilizar los componentes y tokens compartidos. MUST NOT crear paletas,
  tipografías, escalas, estilos de controles o temas independientes por módulo.
- Las pantallas MUST seguir los patrones del canal correspondiente: PWA móvil, gestión web/PC o
  web pública. La adaptación responsive debe reorganizar la jerarquía y no limitarse a reducir
  el tamaño de una vista de escritorio.
- La personalización por club o entidad se centraliza en el proveedor de tema. Los módulos
  consumen tokens semánticos y MUST NOT sobrescribirlos localmente para resolver una pantalla.
- Los controles visuales MUST representar interacciones reales y definir sus estados pertinentes
  (normal, foco, seleccionado, deshabilitado, carga, error y resultado). No se admiten controles
  decorativos que aparenten ejecutar acciones inexistentes.
- La coherencia visual NO sustituye a la autorización. Ocultar o mostrar controles según el rol
  es una ayuda de experiencia de usuario; los permisos se validan siempre en backend conforme al
  Principio IV.
- Toda pantalla nueva o modificada MUST superar el checklist de aceptación visual y las
  comprobaciones de accesibilidad antes de integrarse.

### VIII. Calidad comprobable y pruebas

Una función no está terminada porque funcione en el caso ideal ni mientras incumpla criterios
obligatorios.

- Cada función define quién la usa, qué necesidad resuelve, cómo se comporta y cómo se verifica.
- Cada entrega indica qué criterios se verificaron y cuáles siguen pendientes, e incluye
  instrucciones de uso y limitaciones o integraciones pendientes.
- Las reglas de negocio, permisos y persistencia tienen pruebas automatizadas proporcionales al
  riesgo. Las rutas de autenticación/autorización tienen pruebas de acceso permitido **y**
  denegado. Cada API tiene pruebas de contrato.
- Backend: xUnit (reglas de negocio e integración de APIs/persistencia). Navegador y E2E:
  Playwright (flujos críticos y combinaciones de roles relevantes).
- Los errores corregidos añaden prueba de regresión cuando sea viable.
- Antes de integrar se ejecutan pruebas, análisis estático, formato y compilación.
- Se priorizan los flujos de necesidad acreditada (la encuesta inicial de 12 respuestas respalda
  confirmación de asistencia y consulta de cuota/ficha federativa; es orientativa).

### IX. Simplicidad y mantenimiento

- Se elige la solución más sencilla que cumpla los requisitos. No se añaden capas,
  dependencias, servicios o automatizaciones sin necesidad demostrable; la complejidad añadida
  se justifica en el plan.
- La configuración se separa de la lógica de negocio. Las instrucciones de instalación,
  ejecución y verificación se mantienen actualizadas.
- La lógica de negocio es comprobable sin depender de la interfaz y se mantiene separada de la
  presentación y de proveedores externos; las integraciones de pago y mensajería se encapsulan
  para poder sustituir proveedor.
- Las decisiones de arquitectura, persistencia, despliegue, autenticación y proveedores que
  afecten a más de un módulo se documentan (ADR).

### X. Requisitos confirmados frente a decisiones pendientes

- Las especificaciones separan visiblemente requisitos confirmados, decisiones pendientes y
  fuera de alcance; las suposiciones se distinguen de los requisitos.
- Una decisión pendiente MUST NOT resolverse implícitamente en código, valores por defecto no
  documentados o suposiciones. Se registra con alcance, alternativas, responsable y efecto en
  seguridad, menores y UX. Mientras siga abierta, el código la trata como configurable o
  explícitamente no soportada, y las pruebas lo reflejan.
- Las decisiones pendientes viven en un registro único y se cierran antes de implementar el
  flujo afectado; su cierre actualiza la especificación.

### XI. Integración progresiva con datos simulados

- Los mocks permiten desarrollo en paralelo mientras la infraestructura real no esté
  disponible. Están en español, usan los mismos campos, estados, permisos y errores que la
  integración real y son sustituibles sin cambiar consumidores.
- Los mocks NO son una vía alternativa de autorización. Incluyen casos públicos, restringidos,
  vacíos, inválidos y de error.
- La documentación identifica qué datos están simulados y qué queda pendiente de integración
  real. Una demo aislada no acredita integración: esta se considera completa cuando se conecta a
  los servicios reales y se verifican los permisos.
- Demostraciones, pruebas y seeds usan datos ficticios, sin secretos ni datos personales reales.

## Módulos, Responsabilidades y Dependencias

El proyecto se divide en cuatro módulos, uno por grupo. **Cada grupo entrega, solo para su
dominio, la parte de usuario (PWA móvil) y la parte de administración (web de gestión en PC).**

| Grupo | Módulo | Es propietario de (y nadie más implementa) |
|---|---|---|
| G1 | Infraestructura | Identidad única, usuarios, registro, autenticación, sesión, verificación, recuperación de cuenta, 2FA, roles y matriz base de permisos, auditoría de autenticación, administración de usuarios, vínculo tutor–menor, ficha base, licencias, seguros y documentos, estructura común del proyecto (navegación/panel general, ver pendiente) |
| G2 | Gestión Deportiva | Catálogo y estructura modalidad → categoría → equipo; relación deportiva y composición de plantillas; datos deportivos del deportista; entrenamientos, partidos y franjas ya reservadas al club; convocatorias, respuestas de asistencia y disponibilidad/lesiones; consulta móvil del entrenador. Detalle y límites: sección específica G2. |
| G3 | Socios y Cuotas | Socios y su directorio, membresía, cuotas y vencimientos, carnet digital, registro de pagos, facturación (incl. patrocinadores) y beneficios |
| G4 | Comunicaciones y Equipaciones | Noticias, agenda pública, avisos y alertas, inventario y ciclo de equipaciones, incidencias de material |

### Alcance específico G2 — Gestión Deportiva

Esta sección concreta el alcance del grupo G2 sin modificar los principios comunes. En caso de
conflicto, prevalecen los principios y las reglas compartidas anteriores.

#### Objetivo y alcance funcional

G2 es responsable de organizar la actividad deportiva del club y mantener una visión fiable de
sus modalidades, categorías, equipos, deportistas, actividades, convocatorias y asistencia. El
módulo debe cubrir dos superficies coordinadas: la **web de gestión para PC**, destinada a la
administración deportiva, y las **vistas de Gestión Deportiva de la PWA**, destinadas a jugadores
y entrenadores. Las reglas de negocio residen en el backend de G2 y son compartidas por ambas
interfaces.

El alcance deportivo inicial comprende Rugby 15, Rugby 7 y Rugby Adaptado, con la jerarquía
**modalidad → categoría → equipo**. Una categoría MUST poder contener varios equipos y cada equipo
MUST poder gestionarse de forma independiente. El diseño MUST NOT asumir que todos los equipos,
modalidades o deportistas tienen las mismas necesidades de interacción.

#### 1. Web de gestión deportiva (PC)

La web de gestión MUST proporcionar, al menos, las siguientes capacidades:

1. **Panel deportivo.** Mostrar una visión rápida de la agenda de franjas/actividades del club y
   del estado de los equipos. Los indicadores deportivos deben permitir localizar equipos con
   respuestas pendientes o jugadores declarados como lesionados, sin mostrar datos médicos
   innecesarios. La información económica, las equipaciones y el envío de comunicaciones se
   obtienen de sus módulos propietarios y no se administran desde G2.
2. **Estructura deportiva.** Navegar y filtrar por modalidad, categoría y equipo (por ejemplo,
   Rugby 7 → Juvenil → Equipo A). Consultar y mantener las categorías y equipos, y gestionar la
   composición de cada equipo de manera independiente. La gestión de modalidades debe respetar
   el catálogo del club y no crear variantes incompatibles con los datos compartidos.
3. **Plantillas y deportistas.** Consultar el listado de miembros de cada equipo, vincular un
   deportista a uno o varios equipos cuando las reglas aprobadas lo permitan, y gestionar las
   altas, bajas o cambios de pertenencia deportiva. La ficha de G2 contendrá solo los atributos
   deportivos necesarios (por ejemplo, modalidad, posición habitual y antigüedad en el club) y
   referencias a la identidad. Los datos personales, de contacto y de tutoría se consultan a su
   módulo propietario; MUST NOT duplicarse en G2.
4. **Agenda y actividades deportivas.** Crear, consultar, modificar y cancelar registros de
   entrenamientos y partidos del club, indicando el equipo o ámbito deportivo correspondiente,
   fecha, horario y ubicación. Cuando una actividad utilice una instalación pública, podrá
   vincularse a una franja que el club ya tenga reservada.
5. **Franjas reservadas.** Registrar y consultar la representación interna de las franjas
   asignadas al club, relacionándolas con las actividades que se desarrollan en ellas. La agenda
   permitirá consultar las franjas por día/semana/mes y su detalle. G2 MUST NOT solicitar,
   confirmar ni administrar reservas en nombre de la entidad propietaria de la instalación.
6. **Convocatorias y asistencia.** Asociar una convocatoria a un entrenamiento o partido y al
   conjunto de deportistas convocados; consultar las respuestas recibidas y distinguir los
   estados definidos por el proyecto: asistencia confirmada, ausencia, lesión y falta de
   respuesta. La falta de respuesta MUST permanecer visible como tal y MUST NOT interpretarse
   como asistencia confirmada.
7. **Seguimiento por equipo.** Presentar de forma clara el estado de cada deportista para una
   actividad concreta y permitir consultar el historial deportivo necesario para organizar el
   equipo, respetando los permisos y la minimización de datos.

El panel y las vistas de G2 MUST priorizar agenda, composición de equipos y respuestas a
convocatorias. No deben convertirse en un panel económico o en una herramienta de comunicación
general del club.

#### 2. PWA — jugador/deportista

El jugador adulto federado y el jugador menor de edad utilizarán las funciones deportivas desde
la PWA. Cada jugador MUST poder:

- Consultar su calendario de entrenamientos y partidos, con fecha, horario y ubicación.
- Consultar el detalle de las convocatorias que le correspondan.
- Confirmar su asistencia o indicar que no asistirá.
- Declarar que está lesionado o que su lesión le impide participar en la actividad, de acuerdo
  con el flujo de respuesta definido por G2.
- Consultar el estado de su propia respuesta y corregirla mientras la convocatoria admita
  modificaciones.

La interfaz del jugador MUST mostrar únicamente sus convocatorias y sus propios datos
deportivos; MUST NOT permitir consultar listados, respuestas o lesiones de otros deportistas.

El jugador menor tendrá una experiencia simplificada y las mismas funciones deportivas básicas
que correspondan a su condición de jugador. No podrá acceder a pagos, compras ni gestiones
administrativas reservadas al adulto/tutor. G2 no gestiona la cuenta del tutor: utiliza la
referencia y las autorizaciones que proporcione G1 o el módulo propietario.

La documentación de investigación propone solicitar las respuestas aproximadamente tres o
cuatro días antes de cada entrenamiento o partido. Ese plazo sirve como referencia de diseño,
pero no se convierte en una fecha límite obligatoria hasta que el equipo acuerde y documente la
regla de cierre de convocatorias.

#### 3. PWA — entrenador

El entrenador dispondrá de una vista móvil específica, limitada a los equipos que tenga
asignados. Desde ella MUST poder:

- Consultar el calendario, entrenamientos, partidos y convocatorias de sus equipos.
- Ver el listado de deportistas convocados y el estado individual: va, no va, lesionado o sin
  responder.
- Identificar rápidamente las respuestas pendientes y la disponibilidad del equipo antes y
  durante la actividad.

En la primera versión, la vista del entrenador es de **consulta**: no podrá modificar datos
personales o deportivos de los jugadores, administrar equipos, consultar cuotas/facturas ni crear
o enviar avisos generales. Si detecta un cambio de horario o una necesidad de comunicación,
lo trasladará al responsable autorizado del club, que utilizará el módulo de comunicaciones.
La autoridad exacta para crear/publicar una convocatoria se mantiene como decisión pendiente
(ver Decisiones Pendientes).

La navegación debe adaptarse al rol. La PWA de jugadores mantiene las secciones Inicio,
Calendario, Noticias y Perfil; la vista del entrenador añade Equipos. Los perfiles de socio no
jugador, simpatizante y posible cliente MUST NOT mostrar funciones de equipos, entrenamientos,
convocatorias ni estado físico.

#### 4. Usuarios, permisos y ámbito de acceso de G2

| Perfil | Interfaz | Permisos de Gestión Deportiva |
|---|---|---|
| Gestor/admin del club | Web de gestión | Consulta global y gestión de los recursos deportivos de G2, de acuerdo con los permisos base de G1. |
| Gestor de equipos | Web de gestión | Consulta los equipos de su ámbito y gestiona su composición; consulta deportistas, convocatorias, respuestas y lesiones necesarias para esa función. No accede a facturas, historial económico, administración de usuarios ni envío de avisos. |
| Entrenador | PWA móvil | Consulta calendario, convocatorias, plantillas y estados de los equipos asignados. Sin permisos de edición de datos de personas/equipos ni de comunicación general. |
| Jugador adulto federado | PWA móvil | Consulta su calendario y convocatorias; registra y modifica su propia respuesta mientras esté abierta. No consulta datos de otros jugadores ni funciones de gestión. |
| Jugador menor de edad | PWA móvil | Consulta sus actividades y convocatorias; registra su propia respuesta. No accede a pagos, compras ni funciones administrativas. |
| Socio no jugador, simpatizante y posible cliente | PWA/web pública | Sin acceso a recursos internos de G2. Solo podrán ver información deportiva que otro módulo publique expresamente como contenido público. |
| Director deportivo | Fuera de la primera versión | La supervisión global, informes de rendimiento y permisos específicos quedan reservados para una fase futura aprobada. |

Los permisos anteriores se aplican en el backend y se restringen por recurso y ámbito (club,
modalidad, categoría, equipo y deportista). El frontend solo refleja dichos permisos; MUST NOT ser
la única barrera de seguridad. La asignación de roles y ámbitos sigue perteneciendo a G1.

#### 5. Datos y reglas de dominio propiedad de G2

G2 es propietario de las reglas y del ciclo de vida de los siguientes conceptos, cuyo esquema
exacto se definirá en la especificación del módulo:

- Catálogo de modalidades deportivas del club y estructura de categorías/equipos.
- Relación entre deportistas y equipos, y atributos estrictamente deportivos del deportista.
- Entrenamientos, partidos y su planificación deportiva.
- Registro interno de franjas ya reservadas al club y su asociación con actividades.
- Convocatorias, deportistas convocados y respuestas individuales de asistencia.
- Declaración de disponibilidad/lesión necesaria para determinar la participación en una
  actividad.

Reglas obligatorias:

- Toda pertenencia a equipo MUST quedar vinculada a una identidad existente mediante el
  identificador opaco proporcionado por G1. G2 MUST NOT crear usuarios, credenciales ni roles.
- La estructura modalidad → categoría → equipo MUST mantenerse coherente. Los cambios de
  composición o estructura MUST NOT romper la trazabilidad de actividades y convocatorias ya
  realizadas.
- Una respuesta de asistencia pertenece a un deportista y a una convocatoria concreta. Solo el
  propio deportista podrá registrar su respuesta desde la PWA; las acciones administrativas
  excepcionales deberán estar expresamente autorizadas y auditadas.
- Los estados de asistencia se validan en servidor. «Sin responder» es un estado explícito, no
  un valor por defecto que se convierta en «va».
- La lesión se tratará como dato sensible. En esta versión se recogerá únicamente la indicación
  necesaria para comunicar que el deportista no está disponible por lesión; no se solicitarán
  diagnósticos ni historiales clínicos como parte del flujo ordinario. Solo se mostrará a los
  perfiles que necesiten esa información para organizar la actividad.
- Las actividades y las franjas se validan frente a la planificación interna del club. Los
  conflictos de horario/espacio deben producir un error comprensible y no guardar una asignación
  incoherente; las reglas exactas de recurrencia y solapamiento se concretarán en la
  especificación.
- El borrado o desactivación de equipos, categorías, actividades o deportistas MUST preservar
  las referencias históricas necesarias para entender convocatorias y asistencias anteriores.

#### 6. Límites entre módulos y contratos

- **G1 — Infraestructura:** es la fuente de identidad, cuenta, sesión, roles y permisos base.
  G2 consume `userId` y los ámbitos autenticados; no mantiene copias de datos personales ni
  implementa autenticación.
- **G3 — Socios y Cuotas:** mantiene la información de socio y los datos económicos que le
  correspondan. G2 y G3 NO dependen entre sí: se relacionan únicamente por el `userId` de G1.
  La cuota no condiciona ninguna función de G2 (pagar o no pagar no bloquea convocatorias ni
  asistencia). G2 no gestiona cuotas, pagos ni facturas.
- **G4 — Comunicaciones y Equipaciones:** G2 solo **emite** el evento `evento.cambiado`
  (ver «Contratos compartidos») con los destinatarios ya calculados (lista de `userId` de la
  plantilla afectada, que G2 conoce porque es dueño de la pertenencia a equipo); G4 lo convierte
  en aviso. G2 no crea noticias, no envía notificaciones ni integra directamente WhatsApp, y no
  necesita código de G4. G4 no accede a las tablas internas de G2. Las equipaciones de G4 solo
  necesitan el `userId` del jugador. La segmentación manual de avisos por equipo/categoría es
  una decisión pendiente (ver Decisiones Pendientes).
- Según el reparto acordado, la ficha base, las licencias, los seguros y los documentos
  pertenecen a G1. G2 se limita a la relación deportiva del deportista, no duplica esos datos y
  solo muestra su estado si G1 lo expone por contrato.
- Los contratos de G2 MUST publicar, como mínimo, las operaciones y esquemas necesarios para
  consultar estructura deportiva, equipos y ámbitos autorizados; consultar referencias de
  deportistas y su pertenencia a equipos; consultar agenda/actividades y franjas del club; y
  gestionar/consultar convocatorias y respuestas. Cada contrato especificará método, ruta,
  parámetros, autenticación, permisos, paginación, estados, errores y versión según el Principio
  III.
- Antes de que G4 consuma los eventos de G2, este grupo MUST publicar el esquema versionado de
  `evento.cambiado` y un emisor simulado. Para sus propias APIs, G2 MUST proporcionar
  OpenAPI/Swagger y un mock con casos permitidos, denegados, vacíos y de error. Los eventos
  destinados a G4 incluirán solo los datos necesarios (identificadores y texto del aviso),
  nunca diagnósticos, lesiones ni información personal ajena a su finalidad.

#### 7. Fuera de alcance de G2 en la primera versión

G2 MUST NOT implementar:

- Gestión global de instalaciones, mantenimiento, disponibilidad pública ni reservas de otras
  entidades; solo registra las franjas que el club ya tiene asignadas.
- Cuotas, pagos, facturas, directorio general de socios, compras o descuentos.
- Fichas federativas oficiales, pagos federativos o trámites de federación mientras no se
  ratifique su propietario y contrato.
- Noticias, avisos generales, envíos de WhatsApp o mensajería directa entrenador–jugador.
- Inventario, asignación, devolución o limpieza de equipaciones.
- Gestión pública de eventos sociales, web pública o publicación de resultados/clasificaciones.
- Informes globales de rendimiento, estadísticas avanzadas o supervisión del Director Deportivo.
  Estas capacidades requieren una fase y especificación posteriores.

#### 8. Prioridad y criterios de aceptación de G2

La prioridad funcional inicial es que el jugador pueda responder a una convocatoria y que el
entrenador/gestor consulte con claridad la disponibilidad del equipo. La encuesta de partida
obtuvo un 83,3 % de respuestas favorables a confirmar/cancelar asistencia (12 respuestas en
total); el dato orienta la prioridad, pero no se considera estadísticamente representativo de
todo el club.

Una entrega de G2 no se considera completa hasta verificar, como mínimo, que:

1. La web permite navegar modalidad → categoría → equipo, consultar plantillas y gestionar la
   composición dentro del ámbito autorizado.
2. Los entrenamientos/partidos y las franjas propias del club aparecen de forma coherente en la
   agenda, sin gestionar reservas de terceros.
3. Un jugador solo consulta sus convocatorias y puede registrar su propia respuesta; una
   convocatoria distingue asistencia, ausencia, lesión y falta de respuesta.
4. Un entrenador solo consulta los equipos asignados y ve el estado de cada convocado sin poder
   acceder a datos de otros equipos o a información económica.
5. Los permisos se comprueban en backend y tienen pruebas positivas y negativas por rol y
   ámbito.
6. La información de lesión no se expone a jugadores distintos del afectado ni a módulos que no
   la necesiten.
7. Los flujos esenciales funcionan en PC y móvil, con estados de carga/vacío/error/éxito y con
   los requisitos de accesibilidad del Principio VI.

### Reglas de responsabilidad

- **Responsabilidad limitada:** un grupo MUST NOT implementar funcionalidad que pertenezca a
  otro módulo (p. ej. login, gestión de usuarios, equipos o fichas federativas fuera de su
  dueño). Si necesita algo ajeno, lo solicita al propietario como contrato; no lo reimplementa
  ni lo duplica.
- Un módulo guarda de otro solo referencias opacas (`userId`, `equipoId`, etc.), nunca copias
  del dato ni de las reglas de negocio del propietario.
- Los datos ajenos se muestran en la interfaz consultando la API del propietario, aplicando
  siempre sus permisos.

### Contratos compartidos y dependencias

Reparto de datos acordado: cada módulo es dueño de sus datos y no necesita leer los de otro. La
pertenencia a equipo, eventos, asistencia, lesiones y resultados son de G2; usuario, rol,
tutor–menor, ficha base, licencias, seguros y documentos son de G1; noticias, avisos,
solicitudes de contacto y equipaciones son de G4; membresía, cuotas, facturas y beneficios son de
G3. Entre módulos solo hay **tres contratos compartidos**, que se acuerdan por escrito la
primera semana:

| Contrato | Lo define | Quién lo usa | Contenido | Hasta que exista la integración real |
|---|---|---|---|---|
| Identidad | G1 | G2, G3, G4 | `userId`, `rol` y ámbitos (tokens OAuth 2.0) | 6 usuarios de prueba fijos, uno por perfil, con tokens simulados de la misma forma que los reales |
| Eventos | G4 | Emiten G2 y G3; consume G4 | `evento.cambiado {eventId, destinatarios, texto}` (emite G2) y `cuota.vence {userId, fecha}` (emite G3) | Contrato escrito en la semana 1; G4 trabaja con eventos simulados |
| Bloques de inicio | G1 | G2, G3 y G4 entregan; G1 los muestra según el rol | Un bloque por módulo para la primera pantalla (calendario, cuota, equipación) | Bloques de relleno hasta que lleguen |

Dependencias que quedan, todas hacia G1 salvo el formato de eventos:

| Equipo | Depende de | Cómo evita bloquearse al empezar |
|---|---|---|
| G2, G3, G4 | `userId` y `rol` de G1 | Usuarios de prueba fijos |
| G4 | Formato de eventos de G2 y G3 | Contrato escrito en la semana 1 |
| G1 | Bloques de inicio de G2, G3 y G4 | Bloques de relleno |

- G2 y G3 solo emiten el evento; G4 lo convierte en aviso. Quien emite calcula los
  destinatarios, de modo que G4 no consulta datos de G2 ni de G3.
- Los eventos se transportan como mensajes asíncronos (Restricción Técnica 6, Azure Service
  Bus), con consumidores idempotentes. Propuesta pendiente de confirmar.
- No existen dependencias directas G2 ↔ G3 ni G1 → G3: la cuota no condiciona ninguna función.

- Las dependencias van en un solo sentido y MUST NOT formar ciclos; cualquier dependencia
  nueva se añade aquí con propietario y contrato.
- **Nadie queda bloqueado en el desarrollo:** el proveedor publica el contrato (OpenAPI) y un
  mock fiel **antes** de que el consumidor implemente (Principio XI). Lo único que puede
  esperar a un proveedor es la **integración real**, nunca el desarrollo ni las pruebas
  del consumidor.
- **G1 desbloquea al resto:** su primer entregable prioritario es el contrato de identidad
  (sesión → `userId`, `rol`, ámbitos) con mock operativo. Hasta que exista la integración
  real, el resto usa ese mock sin atajos de autorización.
- Integración por fases: (1) contrato + mock, (2) pruebas de contrato contra el proveedor,
  (3) integración real con permisos verificados.
- Un cambio en un contrato compartido requiere aviso y acuerdo de proveedor y consumidores;
  los incompatibles siguen el Principio III. El proveedor mantiene disponibles su Swagger y su
  mock actualizados.
- Los bloqueos entre grupos que no se resuelvan se registran como decisión pendiente y se
  escalan al responsable del proyecto.

## Restricciones Técnicas

1. **Frontend:** React + TypeScript, aplicación independiente del backend (proyecto y
   build/despliegue propios), que consume APIs por contrato. Node.js es el entorno de
   herramientas del frontend, no del backend.
2. **Backend:** .NET 10.0 y C# 14.0 con ASP.NET Core Minimal APIs; sin controladores MVC salvo
   enmienda aprobada. Cualquier cambio de versión requiere enmienda.
3. **Autorización de acceso a las APIs:** OAuth 2.0. Las solicitudes a endpoints protegidos
   MUST incluir un token de acceso válido mediante el esquema Bearer. Cada API MUST validar
   como mínimo la firma o mecanismo de validación establecido por el proveedor, emisor,
   audiencia, expiración y permisos/ámbitos del token; además MUST aplicar la autorización
   propia del recurso y del ámbito en el servidor. La presencia de un token válido no concede
   automáticamente acceso a todos los recursos. Los secretos y credenciales de clientes MUST
   mantenerse fuera del código y de los repositorios.
4. **Documentación de API:** OpenAPI + Swagger UI, con exposición segura según entorno.
5. **Persistencia:** Entity Framework Core (compatible con .NET 10), migraciones versionadas y
   revisables; seeding idempotente de datos iniciales/referencia, sin secretos ni datos
   personales reales, que no sustituye a las migraciones.
6. **Mensajería asíncrona:** Azure Service Bus para tareas por colas, con manejo de fallos,
   reintentos y entregas duplicadas (procesamiento idempotente cuando sea posible).
7. **Tiempo real:** SignalR (WebSockets preferente) solo cuando un requisito funcional lo
   justifique; no se añade por defecto.
8. **Pruebas:** xUnit (backend) y Playwright (navegador/E2E).
9. **Comunicaciones:** segmentables por colectivos, categorías o equipos. La aplicación es el
   canal; WhatsApp es complemento, sujeto a viabilidad técnica, configuración y consentimiento.
10. **Fuera del alcance inicial:** gestión de instalaciones de terceros, venta de entradas a
   espectadores, comunicación directa entrenador–jugador desde el sistema y supervisión global
   del Director Deportivo (fase futura), salvo aprobación posterior.
11. **Entorno de desarrollo inicial:** Windows, PowerShell y Spec Kit. El plan documenta
    requisitos de ejecución y decisiones de almacenamiento, alojamiento e integraciones.



## Sistema de diseño y pautas de interfaz

Esta sección incorpora la guía común de sistema de diseño del Club de Rugby La Safor y la hace
obligatoria para todos los grupos. Sus reglas visuales se aplican transversalmente a G1, G2, G3 y
G4, sin modificar la propiedad funcional de cada módulo ni las reglas de seguridad, privacidad,
permisos y negocio establecidas en esta constitución.

**Jerarquía:** ante una discrepancia visual entre prototipos o implementaciones, prevalecen los
tokens y pautas de esta sección. Ante una discrepancia entre una pauta visual y una regla de
seguridad, alcance o negocio, prevalece esta constitución. La interfaz nunca amplía permisos ni
convierte en implementable una decisión funcional que permanezca pendiente.

### 1. Objetivo y alcance

Esta guía define el lenguaje visual y los patrones de interacción que deben compartir todos los módulos del proyecto. Su objetivo es que las pantallas desarrolladas por distintos grupos parezcan partes de una única aplicación, tanto en la app móvil/PWA como en la web de gestión.

La referencia visual principal es el **prototipo fusionado**: verde institucional, acento naranja, tipografía Inter, superficies claras, tarjetas redondeadas, navegación inferior móvil y panel de gestión con menú lateral, indicadores, listados y tablas. El prototipo React inicial aporta además la configuración por entidad, los cuatro modos de tema y varios patrones de controles y filtros.

La guía es normativa para el desarrollo visual. Las capturas y el HTML de los prototipos sirven como referencia de resultado; esta guía fija las decisiones comunes para evitar que cada grupo interprete los estilos por su cuenta.

#### 1.1. Prioridad de referencia

1. Esta guía y sus tokens compartidos son la fuente de verdad para nuevas pantallas.
2. El prototipo fusionado es la referencia visual del resultado final.
3. Los prototipos originales explican el origen de algunos patrones. Cuando existan diferencias entre ellos, se seguirá el prototipo fusionado y los valores consolidados aquí.

**Importante:** el prototipo fusionado usa Inter y verde/naranja. No se deben mezclar por iniciativa propia la tipografía Barlow ni el acento dorado de la versión React anterior. Los cuatro modos de tema se consolidan como requisito del sistema: claro, oscuro, alto contraste y automático.

#### 1.2. Principios obligatorios

- **Coherencia:** reutilizar componentes y tokens existentes; no crear versiones visuales paralelas.
- **Claridad:** priorizar la acción principal, los estados y la información que necesita cada perfil.
- **Sencillez:** evitar paneles, adornos, colores o controles que no aporten información.
- **Responsive real:** una pantalla no debe ser una página de escritorio reducida sin adaptar su jerarquía.
- **Accesibilidad:** controles identificables, foco visible, contraste suficiente y alternativa textual a la información expresada con color.
- **Previsibilidad:** una misma acción debe tener el mismo aspecto y comportamiento en todos los módulos.
- **Consistencia funcional:** un control visual debe ejecutar la acción indicada y mostrar su estado resultante.

---

### 2. Fundamentos del sistema visual

#### 2.1. Marca y paleta base

La marca se construye con un verde institucional y un naranja de acento. El verde identifica la navegación, las acciones principales y los elementos seleccionados. El naranja se reserva para llamadas secundarias, énfasis, foco y elementos destacados. Los colores semánticos de éxito, aviso, error e información no deben sustituirse por el color corporativo.

| Token | Claro | Uso |
|---|---:|---|
| `--brand` | `#0F5B47` | Acción primaria, cabecera y selección principal |
| `--brand-d` | `#0A3F33` | Verde institucional oscuro, fondos o variantes profundas |
| `--accent` | `#F28C1B` | Acentos, insignias destacadas y foco |
| `--accent-ink` | `#1B1204` | Texto sobre el naranja |
| `--bg` | `#E9EEEC` | Fondo general exterior |
| `--app` | `#F3F6F5` | Fondo de la zona de trabajo móvil |
| `--surface` | `#FFFFFF` | Tarjetas, paneles y controles elevados |
| `--ink` | `#16211D` | Texto principal |
| `--muted` | `#5B6862` | Texto secundario y metadatos |
| `--line` | `#DFE6E3` | Bordes y separadores |
| `--ok` / `--ok-bg` | `#1B8A57` / `#DDF3E8` | Estado correcto o confirmado |
| `--warn-bg` / `--warn-ink` | `#FDF1DA` / `#6B4300` | Avisos y pendientes que requieren atención |
| `--danger` / `--danger-bg` | `#D2352E` / `#FBE4E2` | Errores, bajas o acciones destructivas |
| `--info` / `--info-bg` | `#1F4F96` / `#E3ECF8` | Información neutral o contextual |

Los colores se consumen mediante variables semánticas. Los componentes no deben introducir hexadecimales directamente en sus estilos salvo para un recurso gráfico excepcional y documentado.

#### 2.2. Tipografía

- **Familia:** Inter. Fallback: `system-ui`, `-apple-system`, `Segoe UI`, `Roboto`, sans-serif.
- **Texto base:** 14 px en la interfaz fusionada, con interlineado aproximado de 1,4.
- **Texto auxiliar:** 11–13 px. Debe seguir siendo legible y nunca contener información imprescindible en exclusiva.
- **Títulos de sección:** 15–22 px, peso 700.
- **Título de pantalla móvil:** 16–20 px según el espacio del encabezado.
- **Métricas destacadas:** 27–34 px, peso 800.
- **Jerarquía:** título > sección > contenido > metadatos. No se deben crear tamaños arbitrarios en cada módulo.

Usar pesos 400, 500, 600, 700 y 800. Evitar texto largo en mayúsculas; las etiquetas pequeñas pueden usar mayúsculas con espaciado moderado.

#### 2.3. Espaciado, bordes y elevación

| Elemento | Regla común |
|---|---|
| Espaciado entre bloques | 12–16 px; 14 px en contenido móvil |
| Separación interna de tarjeta | 10–14 px; 14 px en móvil y 16 px en gestión |
| Separación compacta | 4–8 px |
| Radio de tarjeta | 15–16 px |
| Radio de control | 9–12 px |
| Radio de píldora | 999 px / completamente redondeado |
| Borde | 1 px sólido `--line`; 2 px solo en controles que lo necesiten |
| Sombra | Sutil, reservada para superficies flotantes o el marco móvil |

Aplicar `box-sizing: border-box` globalmente. No combinar radios, sombras y bordes decorativos en exceso. Las superficies se diferencian principalmente mediante fondo, separación y borde.

#### 2.4. Iconografía

Usar una única familia de iconos lineales, consistente con los iconos del prototipo. Mantener un grosor de trazo homogéneo, normalmente entre 1,8 y 2 px. Tamaños orientativos: 18–22 px en botones y navegación; 14–16 px en insignias. Los iconos decorativos no sustituyen al texto en acciones críticas y deben llevar etiqueta accesible cuando no exista texto visible.

---

### 3. Sistema de temas y personalización

#### 3.1. Modos disponibles

El sistema común debe ofrecer estos cuatro modos, tal como permite el configurador del prototipo React:

| Modo | Comportamiento |
|---|---|
| **Claro** | Fondo gris verdoso muy suave, superficies blancas, texto oscuro y bordes claros. Es el modo de referencia visual. |
| **Oscuro** | Fondo profundo, superficies verde-gris oscuras, texto claro y bordes de bajo brillo. Debe conservar los colores semánticos legibles. |
| **Alto contraste** | Fondos y superficies muy diferenciados, texto negro/blanco según el fondo y bordes claramente visibles. No depender de tonos suaves para distinguir controles. |
| **Automático** | Sigue la preferencia de apariencia del sistema operativo. Si cambia la preferencia del dispositivo, la interfaz se actualiza sin perder la selección «Automático». |

El prototipo fusionado permite seleccionar claro y oscuro; la versión React añade alto contraste y automático. La implementación final debe unificar las cuatro opciones. No se debe presentar alto contraste como un modo ya terminado en el HTML fusionado: es una pauta que se debe completar.

#### 3.2. Paleta oscura de referencia

| Token | Oscuro |
|---|---:|
| `--brand` | `#14735A` |
| `--brand-d` | `#0C3F33` |
| `--bg` | `#0A100E` |
| `--app` | `#101A17` |
| `--surface` | `#18241F` |
| `--ink` | `#E8F0EC` |
| `--muted` | `#9AABA3` |
| `--line` | `#263631` |
| `--warn-bg` | `#3A2D12` |
| `--warn-ink` | `#F3D9A0` |
| `--danger-bg` | `#3E1D1B` |
| `--ok-bg` | `#16382A` |
| `--info-bg` | `#18273F` |
| `--info` | `#9DBFF2` |

El naranja de marca conserva su función de acento; debe comprobarse el contraste del texto que se coloca encima. No usar naranja como fondo de bloques extensos.

#### 3.3. Personalización por club o entidad

La configuración puede cambiar el nombre del club, el color principal y el color de acento. El resto de colores se derivan del par de marca y del modo seleccionado. La personalización no puede romper la semántica: éxito sigue siendo éxito, error sigue siendo error y aviso sigue siendo aviso.

Reglas:
- Guardar la configuración en un contexto o proveedor común, no en cada pantalla.
- Los grupos deben consumir los tokens; no calcular paletas localmente.
- Validar contraste del texto sobre los colores de marca. La lógica de referencia intenta alcanzar 4,5:1 para texto normal y 7:1 para textos suaves o alto contraste.
- Incluir una opción para restablecer los colores y el tema del club.
- Cambiar el tema no debe alterar el contenido, el espaciado ni el estado de los formularios.

#### 3.4. Contrato de tokens

Todos los grupos deben usar variables semánticas con una nomenclatura compartida: `--brand`, `--accent`, `--bg`, `--app`, `--surface`, `--ink`, `--muted`, `--line`, `--ok`, `--ok-bg`, `--warn-bg`, `--warn-ink`, `--danger`, `--danger-bg`, `--info`, `--info-bg` y `--on-brand`. El proveedor de tema establece los valores; los módulos solo los consumen.

---

### 4. Layout de aplicación móvil / PWA

La experiencia móvil está orientada a socios, familiares, deportistas, entrenadores, simpatizantes y patrocinadores. El contenido y las opciones visibles dependen del perfil, pero la estructura visual debe ser común.

#### 4.1. Estructura de pantalla

1. **Cabecera:** fondo `--brand`, logotipo o avatar, nombre/título y, cuando proceda, notificaciones o acceso al perfil.
2. **Área de contenido:** fondo `--app`, desplazamiento vertical independiente y bloques separados por 12–14 px.
3. **Navegación inferior:** superficie `--surface`, borde superior, icono y etiqueta por destino; el destino activo usa `--brand`.
4. **Panel contextual:** para detalles, confirmaciones o acciones relacionadas con el elemento seleccionado; no debe ocultar información imprescindible.

El contenedor del prototipo usa 390 px de ancho máximo y hasta 820 px de alto en el marco de demostración. En móvil real debe ocupar el ancho disponible, respetar las áreas seguras del dispositivo y no imponer una altura fija que impida desplazarse.

#### 4.2. Navegación

- Mantener entre 3 y 5 destinos principales en la barra inferior. Destinos secundarios van en perfil, menú o pantallas internas.
- Cada destino debe combinar icono y etiqueta; nunca depender solo del icono.
- El destino actual se marca con color y estado accesible (`aria-current="page"`).
- Los selectores de perfil son un recurso de demostración/prototipo; no deben confundirse con la navegación funcional de una cuenta real.
- En pantallas de detalle, ofrecer retorno claro y conservar el contexto de origen.

#### 4.3. Contenido móvil

- Priorizar tarjetas de una columna. Usar dos columnas solo para métricas pequeñas, accesos rápidos o datos comparables.
- Evitar tablas anchas; transformar filas en tarjetas o listas de datos.
- Reservar el botón principal para la acción más probable (por ejemplo, confirmar asistencia).
- Mostrar fecha, hora, equipo y ubicación con jerarquía clara en actividades y partidos.
- Respetar el área segura inferior para que la navegación no tape controles.

---

### 5. Layout de gestión web / PC

La gestión web está orientada a tareas operativas de entrenadores y administración: consulta de equipos y plantillas, convocatorias, asistencia, agenda y seguimiento de incidencias.

#### 5.1. Estructura de escritorio

- **Contenedor general:** ancho máximo recomendado de 1500 px, centrado.
- **Menú lateral:** 238 px en el prototipo fusionado, con marca en la parte superior y navegación vertical.
- **Área principal:** flexible, con anchura mínima controlada (`min-width: 0`) para evitar desbordamientos.
- **Barra superior:** título o ruta, buscador y acciones globales.
- **Contenido:** título de pantalla, descripción breve, tarjetas KPI, paneles, agenda o tablas.

Las tarjetas de gestión usan superficie `--surface`, borde `--line`, radio aproximado de 15 px y padding de 16 px. El menú activo usa un fondo de estado suave y texto verde de marca.

#### 5.2. Adaptación responsive

| Ancho de viewport | Adaptación |
|---|---|
| Más de 1050 px | Menú lateral de 238 px, cuatro KPI por fila y paneles en dos columnas cuando el contenido lo permita. |
| 701–1050 px | Menú lateral reducido a unos 190 px, KPI en dos columnas y paneles apilados. |
| 700 px o menos | Menú pasa a navegación horizontal desplazable; contenido a una columna; barra superior y filtros permiten salto de línea. |
| 480 px o menos en marco móvil | Reducir el radio del contenedor móvil y eliminar límites de altura propios de la vista de demostración. |

No basta con reducir el ancho: hay que reorganizar los paneles y mantener las acciones esenciales disponibles.

#### 5.3. Tablas y listados

- Las tablas se reservan para gestión de escritorio cuando la comparación por columnas aporta valor.
- Deben tener encabezado reconocible, alineación consistente, filas separadas por borde y estado hover discreto.
- Permitir búsqueda, ordenación y filtros cuando el volumen lo justifique; los filtros activos deben quedar visibles.
- En ancho reducido, habilitar desplazamiento horizontal dentro del contenedor o sustituir la tabla por tarjetas. No provocar scroll horizontal en toda la página.
- Los datos numéricos deben alinear unidades y precisión; evitar mezclar datos de naturaleza diferente en una sola columna.

---

### 6. Componentes y widgets compartidos

Los nombres siguientes describen componentes visuales comunes. Cada grupo debe reutilizar el componente compartido o solicitar su ampliación, en lugar de copiar su CSS.

#### 6.1. Tarjeta (`Card`)

Superficie blanca/clara en modo claro, superficie oscura en modo oscuro, borde de 1 px y radio de 15–16 px. Padding: 14 px en móvil y 16 px en gestión. Separación interna habitual: 10 px. Se usa para agrupar información relacionada, no para encerrar cada texto o cada botón en una tarjeta independiente.

Variantes: normal, suave/informativa y aviso. La variante de aviso debe usar tokens semánticos; no emplear el color de advertencia para decorar.

#### 6.2. Botones (`Button`)

| Variante | Uso |
|---|---|
| Primario | Acción principal de la pantalla. Fondo verde de marca, texto blanco, radio 12 px. |
| Acento | Acción destacada secundaria o llamada puntual. Fondo naranja y texto con contraste validado. |
| Contorno | Acción secundaria. Fondo transparente/superficie, borde y texto de marca. |
| Enlace | Acción terciaria o navegación contextual; aspecto de texto, pero área táctil suficiente. |
| Deshabilitado | Reduce énfasis y desactiva interacción; debe explicar el motivo cuando no sea obvio. |

En móvil, el botón principal tiene altura objetivo de 44–48 px y puede ocupar todo el ancho. En el prototipo React original se usa una variante destacada de 52 px; se admite cuando la acción es central (p. ej. confirmar asistencia). Botones pequeños se reservan para acciones secundarias y no deben quedar por debajo de 36–40 px salvo iconos dentro de un área táctil mayor.

No usar varios botones primarios con el mismo peso visual en una misma sección.

#### 6.3. Insignias y etiquetas (`Badge` / `Chip`)

Píldoras redondeadas con texto corto y peso 700. Variantes semánticas: correcto, pendiente/aviso, error y neutro/información. Ejemplos: «Pagada», «Pendiente», «Baja», «Partido», «Nuevo». No usar una insignia como sustituto de una explicación necesaria.

#### 6.4. Avisos y banners (`Alert` / `Banner`)

Bloques con icono, título o mensaje breve y fondo semántico suave. Deben explicar qué ha ocurrido y, si procede, qué hacer a continuación. Éxito en verde, aviso en ámbar, error en rojo e información en azul. Los banners de confirmación de asistencia deben reflejar el resultado y permitir cambiar la respuesta cuando el flujo lo admita.

#### 6.5. Filas de lista (`ListItem`)

Filas con alineación vertical centrada, separación por borde superior, icono/avatar opcional, texto principal, metadato y acción o estado a la derecha. El contenido de texto debe poder truncarse sin desplazar los controles. Usar este patrón en notificaciones, plantillas, historial y actividad reciente.

#### 6.6. Avatar y fecha (`Avatar` / `DateBadge`)

Avatar circular con iniciales o imagen, fondo de marca y texto de alto contraste. Bloque de fecha compacto: día destacado, mes abreviado y fondo de marca o neutro. Mantener el mismo tamaño dentro de una lista.

#### 6.7. Indicadores (`KPI` / `Progress`)

- KPI: etiqueta de 12 px aproximadamente, valor destacado de 27 px en el prototipo fusionado y texto auxiliar de contexto.
- Progreso: barra horizontal de 8 px, fondo `--line` y relleno verde de estado correcto. Siempre acompañar con valor textual, por ejemplo «18 de 22 convocados» o «75 %».
- No usar indicadores para datos sin denominador, escala o interpretación explicable.

#### 6.8. Calendario y actividad (`Calendar` / `EventRow`)

El calendario presenta siete columnas, días legibles y un marcador pequeño para días con eventos. El día actual se distingue con contorno; el día seleccionado con fondo de marca. Los tipos de evento pueden usar acentos diferenciados (entreno, partido, puertas abiertas), pero siempre con etiqueta textual en la lista de detalle.

La fila de evento usa una barra lateral de 4 px como código visual, título, equipo, fecha/hora y ubicación. Los colores no son el único identificador del tipo de evento.

#### 6.9. Paneles flotantes y notificaciones (`Popover` / `Toast`)

Los filtros contextuales pueden abrirse en un panel flotante de superficie, borde, radio 14 px y sombra visible. Deben cerrarse al completar o cancelar la acción y permitir teclado. Los toast comunican resultados breves y temporales; no deben transportar errores que requieran intervención prolongada ni contener la única copia de un dato importante.

---

### 7. Controles de formulario e interacción

#### 7.1. Campos de texto, selección y fecha

- Etiqueta visible encima del control, tamaño aproximado 12 px y peso 600.
- Altura mínima de 44 px para input y select; radio de 10 px.
- Borde `--line`, fondo `--surface`, texto `--ink` y padding horizontal de 10–12 px.
- Placeholder como ejemplo, nunca como sustituto de la etiqueta.
- Mostrar ayuda y validación junto al campo; el error no debe depender solo de un borde rojo.
- Textarea con altura inicial aproximada de 76 px y posibilidad de redimensionar cuando sea útil.

#### 7.2. Checkbox

Usar checkbox cuando la opción representa una selección independiente o una parte de un conjunto: filtros por columna, aceptar una condición o seleccionar varios elementos.

- Caja orientativa de 20 × 20 px, acento verde de marca.
- Etiqueta clicable completa; no obligar a pulsar exactamente el cuadrado.
- Filas de opciones con altura táctil mínima de 44 px.
- Estados: sin marcar, marcado, indeterminado (solo para selección parcial de un conjunto), deshabilitado y foco.
- Para filtros con selección múltiple, ofrecer acciones claras como «Seleccionar todos», «Limpiar» y «Aplicar» cuando el filtro no se aplique inmediatamente.
- Usar `input type="checkbox"` y asociar la etiqueta mediante `label`.

#### 7.3. Interruptor (`Switch`)

Usar interruptor solo para una preferencia binaria que se activa/desactiva inmediatamente, por ejemplo recibir avisos por WhatsApp o renovación automática. No usarlo para una lista de selección múltiple.

Referencia visual del prototipo fusionado: pista de unos 46 × 28 px, extremos redondeados y círculo blanco de unos 22 px. Desactivado: fondo neutro; activado: verde de estado correcto. El control debe exponer `role="switch"` y `aria-checked`, o usar un componente nativo equivalente.

#### 7.4. Selector segmentado (`SegmentedControl`)

Usar para cambiar entre 2–4 vistas u opciones mutuamente excluyentes de igual jerarquía, como «Estadísticas / Equipo». Contenedor con fondo `--line`, padding de 3 px y radio de 10 px. Opción activa sobre `--surface`, con sombra muy sutil y texto `--ink`. Altura mínima orientativa de 32 px (mantener área táctil global suficiente).

Para más de cuatro opciones, usar pestañas con desplazamiento o un `select`, según el contexto. No convertir cada filtro en un selector segmentado.

#### 7.5. Slider (`RangeSlider`)

El slider **no aparece como componente implementado en los prototipos entregados**. Esta especificación es una extensión propuesta para mantener coherencia si algún grupo lo necesita.

- Usarlo solo para valores continuos o aproximados (por ejemplo, ajustar un umbral o un rango visual).
- No usarlo para elegir importes, fechas o cantidades exactas cuando sea importante introducir un valor preciso; preferir input numérico o stepper.
- Mostrar siempre el valor actual y, cuando proceda, los extremos mínimo y máximo.
- Pista de 4–6 px con fondo `--line`; tramo activo en `--brand`; control circular de 18–22 px con superficie clara y foco visible.
- Reservar un área táctil alrededor del tirador de al menos 44 × 44 px aunque el elemento visual sea menor.
- Permitir teclado (flechas, inicio/fin), exponer `min`, `max`, `step` y `aria-valuenow` y no depender únicamente del color.

#### 7.6. Stepper / selector incremental

El stepper sí está representado en el prototipo fusionado. Usarlo para cantidades discretas y conocidas. Botones de aproximadamente 36 × 36 px, radio 10 px, separación 10 px y valor central claramente visible. Deshabilitar el decremento/incremento al alcanzar límites y anunciar el nuevo valor a tecnologías de asistencia.

#### 7.7. Estados de interacción obligatorios

Todo control interactivo debe definir: normal, hover (cuando exista puntero), foco visible, activo/seleccionado, deshabilitado, carga (si aplica), error y resultado. No todos aparecerán simultáneamente, pero el componente debe tener un comportamiento definido para cada caso relevante.

---

### 8. Reglas de comportamiento y accesibilidad

- El foco por teclado debe ser visible. La referencia fusionada utiliza un contorno de 2 px en `--accent` con separación de 2 px; se admite 3 px en los controles del prototipo React anterior.
- Objetivo táctil recomendado: 44 × 44 px. Si el icono visual es más pequeño, ampliar el área clicable.
- Mantener contraste de texto normal de al menos 4,5:1 y de texto grande de al menos 3:1. Para alto contraste, buscar 7:1 siempre que sea viable. Comprobar especialmente texto sobre `--brand` y `--accent`.
- Comunicar los estados mediante texto/icono además de color: «Confirmada», «Pendiente», «Baja», etc.
- Usar etiquetas asociadas a inputs, nombres accesibles en botones solo con icono y roles/estados ARIA correctos.
- No utilizar `div` genéricos como controles si existe un elemento HTML semántico equivalente.
- Respetar `prefers-reduced-motion`; evitar animaciones decorativas y no usar parpadeos rápidos.
- Las notificaciones importantes deben permanecer visibles hasta que el usuario las entienda o pueda consultarlas de nuevo.
- Los mensajes de error deben explicar la causa y cómo corregirla, no limitarse a «Error».
- En operaciones destructivas, pedir confirmación y explicar qué se va a eliminar o modificar.

---

### 9. Organización e integración entre grupos

#### 9.1. Fuente común de estilos

Mantener una única fuente compartida para tokens, temas y componentes. Estructura recomendada (adaptable al repositorio acordado):

```text
src/
  shared/
    design-system/
      tokens.css
      themes.css
      typography.css
      layout.css
      components/
        Button.tsx
        Card.tsx
        Badge.tsx
        Alert.tsx
        Checkbox.tsx
        Switch.tsx
        SegmentedControl.tsx
        RangeSlider.tsx
        TextField.tsx
        Progress.tsx
        DataTable.tsx
    providers/
      ThemeProvider.tsx
```

Esta estructura es una recomendación de organización, no una afirmación de que esos archivos ya existan. Se debe integrar en la arquitectura definitiva sin duplicar implementaciones.

#### 9.2. Reglas de contribución

1. Antes de crear un componente, comprobar si ya existe uno equivalente.
2. Si falta una variante, ampliar el componente compartido con una API clara y documentar el cambio.
3. No introducir colores, radios, sombras, alturas o tamaños de texto locales sin justificarlo y añadirlo al sistema común.
4. No crear un tema distinto por módulo; todos consumen el mismo `ThemeProvider`.
5. No modificar los tokens globales para resolver el problema visual de una sola pantalla.
6. Mantener estados y comportamiento en el componente responsable, sin estilos que simulen una interacción inexistente.
7. Revisar la pantalla en móvil, escritorio y al menos modo claro y oscuro antes de integrar.

#### 9.3. Ejemplo de consumo de tokens

```css
/* Correcto: usar variables semánticas compartidas */
.panel {
  background: var(--surface);
  color: var(--ink);
  border: 1px solid var(--line);
  border-radius: 16px;
  padding: 16px;
}

.panel__action {
  background: var(--brand);
  color: var(--on-brand);
  border-radius: 12px;
}
```

Evitar reglas como `background: #0F5B47` repetidas en componentes diferentes: si el club cambia su marca o activa otro tema, esas reglas quedarían fuera del sistema.

---

### 10. Checklist de aceptación visual

Antes de dar por terminada una pantalla o una entrega de grupo, comprobar:

- [ ] Usa Inter y la jerarquía tipográfica común.
- [ ] Consume tokens semánticos y no introduce una paleta propia.
- [ ] Se ve correctamente en claro y oscuro; alto contraste y automático siguen la configuración global.
- [ ] Respeta el layout móvil o de gestión que corresponda.
- [ ] Reutiliza `Card`, botones, badges, listas, campos y navegación comunes.
- [ ] Los botones primario, secundario y terciario tienen jerarquía correcta.
- [ ] Checkboxes, switches, selectores segmentados y sliders se usan para el tipo de interacción adecuado.
- [ ] Todos los controles muestran foco, selección y deshabilitado cuando corresponde.
- [ ] Los estados se entienden sin depender solo del color.
- [ ] No hay desbordamientos, tablas que rompan la página ni botones tapados por la navegación móvil.
- [ ] Los textos secundarios y los controles siguen siendo legibles en pantallas pequeñas.
- [ ] Las acciones muestran confirmación, error o resultado real y no solo una animación decorativa.
- [ ] Se ha revisado con teclado y, cuando corresponda, con lector de pantalla.

**Criterio final:** una pantalla se considera coherente cuando podría colocarse junto a otra del prototipo fusionado sin que parezca diseñada por un equipo diferente.

---

### 11. Referencias utilizadas y límites

Esta guía se ha elaborado a partir de los siguientes materiales del proyecto:

- `club_rugby_prototipo_fusionado.html`: referencia visual principal para la app móvil/PWA, el modo de gestión y la paleta verde/naranja.
- `club-rugby-app/src/styles.css`: patrones iniciales de controles, navegación móvil, panel de gestión, filtros, tabla y temas.
- `club-rugby-app/src/theme.js` y `src/config/tenants.js`: derivación de colores de marca, contraste y configuración por entidad.
- `club-rugby-app/src/components/ui.jsx` y `ConfigPanel.jsx`: patrones de iconos, botones, asistencia, selector segmentado, configuración de marca y temas.
- `Club Rugby La Safor.html`: flujos móviles y componentes funcionales de perfiles, notificaciones, calendario, pagos, asistencia y lesiones.

Los prototipos contienen datos de demostración y no equivalen a un sistema funcional conectado a backend. La presente guía fija apariencia e interacción esperada; no define reglas de negocio, permisos, API ni persistencia. El slider y la consolidación de cuatro modos de tema se documentan como pautas de diseño para la implementación común, no como funcionalidades ya completadas en el prototipo fusionado.

## Decisiones Pendientes

Se resuelven por registro formal (Principio X) antes de implementar el flujo afectado:

- **Reparto de dominios sin dueño claro:** patrocinadores, tienda/ventas/descuentos/regalos,
  gastos y comunicación segmentada con WhatsApp no están asignados a ningún
  grupo con certeza (G3 y G4 podrían solaparse). También: quién es propietario del panel
  general/navegación y de la web pública (¿G1?).
- **Segmentación manual de avisos:** el reparto acordado cubre los avisos automáticos por
  evento, pero no cómo G4 permite al administrador dirigir un aviso manual a un equipo, una
  categoría, los socios o los federados, lo que exige conocer plantillas (G2) y socios (G3).
  Opciones: endpoint REST de solo lectura con datos mínimos (equipos/categorías y `userId`
  por equipo) o que el administrador pase la lista desde cada módulo. Decidir y documentar el
  contrato; mientras no se decida no se implementa ninguna dependencia directa.
- **Transporte de eventos:** confirmar si `evento.cambiado` y `cuota.vence` viajan por Azure
  Service Bus u otro mecanismo, y registrar el esquema versionado en la semana 1.
- **Numeración de grupos:** el reparto acordado se nombró E1–E4 (E3 Comunicación, E4 Socios);
  esta constitución usa G1–G4 (G3 Socios, G4 Comunicaciones). Unificar la nomenclatura.
- **Catálogo único de roles.** Las fuentes usan nombres distintos: gestor del club /
  administrador, gestor de equipos, entrenador, jugador / deportista, familiar / tutor,
  socio, patrocinador, simpatizante, personal de material, Director Deportivo (futuro).
- **Tutor/familiar:** v0.2.0 establece que el tutor no tiene cuenta propia; el módulo base y
  el Módulo 3 contemplan perfil «familia/tutor» / `familiar` con permisos. Resolver.
- **OAuth 2.0:** seleccionar proveedor/servidor de autorización, flujo o grant type apropiado
  para cada tipo de cliente (PWA y web de gestión), estrategia de renovación/revocación de
  tokens y gestión de audiencias/ámbitos. Decidir si OpenID Connect se utilizará para la
  autenticación e identidad de usuario. G1 coordina esta decisión con los demás módulos.
- Consentimiento y tratamiento de datos de menores.
- **G2 — Ficha federativa:** el reparto acordado asigna ficha base, licencias, seguros y
  documentos a G1; confirmarlo con el profesor. G2 solo mantiene la relación deportiva del
  deportista y no duplica la ficha administrativa.
- **G2 — Convocatorias:** decidir qué perfil crea, publica, cierra o reabre convocatorias y quién
  puede corregir una respuesta excepcionalmente. La documentación atribuye al entrenador una
  función de consulta y al responsable del club la comunicación de cambios, pero no concreta
  todos los permisos de creación.
- **G2 — Franjas y agenda:** acordar el modelo de franjas (recurrentes o puntuales), los datos de
  instalación/campo que mantiene el club, las reglas de solapamiento, cancelación y cambios, y
  cómo se registran las franjas que concede el tercero.
- **G2 — Composición deportiva:** decidir si un deportista puede pertenecer simultáneamente a
  varios equipos/modalidades y cómo se conserva el historial por temporada o categoría.
- **G2 — Disponibilidad/lesiones:** concretar el ciclo de vida de una declaración de lesión,
  cuándo deja de mostrarse como vigente y qué perfiles deportivos concretos pueden consultarla,
  manteniendo la minimización de datos sensibles.
- Motor de base de datos, alojamiento, pasarela de pago, proveedor de WhatsApp, copias de
  seguridad y observabilidad.

## Flujo de Desarrollo y Puertas de Calidad

1. **Especificar:** propósito, usuarios, alcance, reglas de negocio y criterios de aceptación
   verificables antes de implementar. Cambio de alcance ⇒ actualizar especificación y tareas.
2. **Aclarar** dudas que afecten a alcance, datos o flujos principales.
3. **Planificar contra la constitución** con comprobación explícita de principios; un conflicto
   se corrige, no se ignora.
4. **Descomponer** en tareas pequeñas y verificables vinculadas a requisitos, con dependencias y
   pruebas.
5. **Implementar por incrementos** y verificar los criterios afectados.
6. **Revisar** coherencia entre especificación, plan, tareas y resultado antes de entregar.

Cada pull request indica si modifica contratos, permisos, estructuras de datos o presentación
móvil/escritorio, y verifica: propiedad de datos y ausencia de dependencias directas, contrato
actualizado, permisos por rol, mocks y errores, flujo en móvil/escritorio con navegación
accesible, y documentación de cambios incompatibles.

**No se acepta una integración si:**
1. Permite acceder a datos fuera del rol o ámbito del solicitante.
2. Un mock difiere en forma de la respuesta real.
3. Un cambio incompatible no está versionado ni documentado.
4. Falta un estado de carga, vacío, error o confirmación.
5. Un endpoint no especifica IDs, campos obligatorios y errores esperados.
6. Hay pruebas relevantes fallidas, errores de compilación o incumplimientos conocidos de
   seguridad o accesibilidad.
7. Hay secretos en el código o datos personales en registros.

## Gobernanza

Esta constitución prevalece sobre prácticas, plantillas y convenciones locales que la
contradigan, incluida cualquier constitución de módulo. Ante contradicción con una regla MUST,
prevalece hasta que se apruebe formalmente una enmienda.

- **Enmiendas:** cualquier miembro puede proponerlas con motivación e impacto en usuarios,
  datos, permisos, contratos, pruebas y trabajo existente. Requieren revisión y aprobación del
  responsable del proyecto o del equipo (y de los responsables de módulos afectados). Deben
  incluir plan de migración si afectan a trabajo entregado, actualizar la fecha de revisión,
  conservar la fecha de adopción inicial y comprobar la compatibilidad de los documentos
  dependientes.
- **Versionado (SemVer):** MAJOR para eliminar o redefinir principios o gobernanza de forma
  incompatible; MINOR para añadir principios/secciones o ampliar materialmente obligaciones;
  PATCH para aclaraciones sin cambio de obligaciones.
- **Cumplimiento:** cada revisión y entrega verifica los principios aplicables. Las excepciones
  no son tácitas: se documentan con motivo, alcance, riesgo, responsable, alternativa adoptada y
  fecha de revisión; si contradicen una regla MUST, requieren enmienda previa. Las decisiones
  pendientes no autorizan a implementar comportamiento no especificado.
- **Spec Kit:** tras una enmienda se revisan especificaciones, planes y tareas afectados.

**Version**: 1.4.0 | **Ratified**: TODO(RATIFICATION_DATE): pendiente de aprobación del equipo | **Last Amended**: 2026-11-11
