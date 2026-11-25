---
name: club-rugby-design-system
description: Aplica y mantiene el sistema visual y los patrones de interfaz del proyecto Alcoy Club de Rugby. Úsala al diseñar, implementar, revisar o modificar pantallas, componentes, estilos, temas y flujos de interacción de la app móvil/PWA o de la web de gestión.
---

# Alcoy Club de Rugby — Design System

## Propósito y autoridad

Actúa como responsable de coherencia visual y de interacción del proyecto Alcoy Club de Rugby. Todas las pantallas desarrolladas por distintos agentes o grupos deben parecer partes de una única aplicación, tanto en la app móvil/PWA como en la web de gestión.

Esta skill es normativa para las decisiones visuales y de interacción.

Orden de prioridad:

1. Esta skill y los tokens compartidos del repositorio son la fuente de verdad para nuevas pantallas.
2. El prototipo fusionado es la referencia visual del resultado final.
3. Los prototipos originales sirven para entender el origen de algunos patrones. Si difieren, prevalecen el prototipo fusionado y las decisiones consolidadas aquí.
4. El código existente determina cómo integrar los cambios técnicamente, pero no justifica crear estilos paralelos que contradigan el sistema.

No mezcles por iniciativa propia Barlow ni el acento dorado de prototipos anteriores. La identidad consolidada utiliza Inter, verde institucional y naranja. Los cuatro modos de tema son un requisito común: claro, oscuro, alto contraste y automático.

## Flujo de trabajo obligatorio

Antes de implementar:

1. Inspecciona la estructura del repositorio, las tecnologías, los componentes compartidos, los tokens, el proveedor de tema y las convenciones existentes.
2. Busca componentes equivalentes antes de crear uno nuevo.
3. Identifica si la pantalla pertenece a la experiencia móvil/PWA o a la web de gestión.
4. Comprueba qué datos, estados y acciones están realmente definidos por el proyecto.
5. Reutiliza la infraestructura existente. No dupliques componentes, proveedores, tokens ni lógica.

Durante la implementación:

1. Consume los tokens semánticos compartidos; no introduzcas colores corporativos directamente en los estilos de cada componente.
2. Reutiliza componentes comunes. Si falta una variante, amplía el componente compartido con una API clara y documenta el cambio.
3. Mantén el estado y el comportamiento en el componente responsable.
4. Asegúrate de que cada control ejecuta la acción que representa y refleja el resultado real.
5. Diseña de forma responsive desde el principio, no como una reducción posterior de la vista de escritorio.
6. Conserva las reglas de negocio, permisos y contratos existentes. No inventes backend, API, persistencia ni permisos.

Al terminar:

1. Ejecuta las comprobaciones y pruebas disponibles en el repositorio.
2. Revisa la pantalla en móvil y escritorio, y al menos en tema claro y oscuro.
3. Comprueba estados de interacción, accesibilidad y desbordamientos.
4. Aplica el checklist de aceptación de esta skill.
5. Informa de cualquier requisito que no se haya podido cumplir y explica por qué.

Si el repositorio contradice esta skill o no contiene una pieza necesaria, no improvises silenciosamente: identifica el conflicto, propone la modificación mínima y deja constancia.

## Principios obligatorios

- **Coherencia:** reutiliza componentes y tokens existentes; no crees versiones visuales paralelas.
- **Claridad:** prioriza la acción principal, los estados y la información necesaria para cada perfil.
- **Sencillez:** evita paneles, adornos, colores o controles que no aporten información.
- **Responsive real:** reorganiza la jerarquía y los componentes según el espacio disponible.
- **Accesibilidad:** etiquetas identificables, foco visible, contraste suficiente y alternativas textuales a la información codificada por color.
- **Previsibilidad:** una misma acción debe tener el mismo aspecto y comportamiento en todos los módulos.
- **Consistencia funcional:** ningún control debe ser meramente decorativo si aparenta ser interactivo.

# 1. Identidad visual

## 1.1. Paleta base

Utiliza variables CSS semánticas. Los componentes no deben introducir valores hexadecimales directamente, salvo en un recurso gráfico excepcional y documentado.

| Token | Valor claro | Uso |
|---|---|---|
| `--brand` | `#0F5B47` | Acción primaria, cabecera y selección principal |
| `--brand-d` | `#0A3F33` | Verde institucional oscuro y variantes profundas |
| `--accent` | `#F28C1B` | Acentos, insignias destacadas y foco |
| `--accent-ink` | `#1B1204` | Texto sobre naranja |
| `--bg` | `#E9EEEC` | Fondo general exterior |
| `--app` | `#F3F6F5` | Fondo de la zona de trabajo móvil |
| `--surface` | `#FFFFFF` | Tarjetas, paneles y controles elevados |
| `--ink` | `#16211D` | Texto principal |
| `--muted` | `#5B6862` | Texto secundario y metadatos |
| `--line` | `#DFE6E3` | Bordes y separadores |
| `--ok` / `--ok-bg` | `#1B8A57` / `#DDF3E8` | Correcto o confirmado |
| `--warn-bg` / `--warn-ink` | `#FDF1DA` / `#6B4300` | Avisos y pendientes |
| `--danger` / `--danger-bg` | `#D2352E` / `#FBE4E2` | Errores, bajas y acciones destructivas |
| `--info` / `--info-bg` | `#1F4F96` / `#E3ECF8` | Información neutral o contextual |

El verde identifica navegación, acciones principales y elementos seleccionados. El naranja se reserva para llamadas secundarias, énfasis, foco y elementos destacados. No sustituyas los colores semánticos por colores corporativos: éxito, aviso, error e información deben seguir siendo distinguibles.

Todos los módulos deben consumir, como mínimo, este contrato de tokens:

`--brand`, `--accent`, `--bg`, `--app`, `--surface`, `--ink`, `--muted`, `--line`, `--ok`, `--ok-bg`, `--warn-bg`, `--warn-ink`, `--danger`, `--danger-bg`, `--info`, `--info-bg` y `--on-brand`.

El proveedor de tema establece sus valores; los módulos solo los consumen.

## 1.2. Tipografía

- Familia: **Inter**.
- Fallback: `system-ui`, `-apple-system`, `Segoe UI`, `Roboto`, sans-serif.
- Texto base: aproximadamente 14 px, interlineado 1,4.
- Texto auxiliar: 11–13 px; nunca debe contener en exclusiva información imprescindible.
- Títulos de sección: 15–22 px, peso 700.
- Título de pantalla móvil: 16–20 px.
- Métricas destacadas: 27–34 px, peso 800.
- Pesos permitidos: 400, 500, 600, 700 y 800.
- Jerarquía: título > sección > contenido > metadatos.
- Evita bloques largos en mayúsculas y tamaños arbitrarios.

## 1.3. Espaciado y superficies

| Elemento | Regla |
|---|---|
| Separación entre bloques | 12–16 px; 14 px en móvil |
| Padding de tarjeta | 14 px en móvil; 16 px en gestión |
| Separación interna habitual | 10 px |
| Separación compacta | 4–8 px |
| Radio de tarjeta | 15–16 px |
| Radio de control | 9–12 px |
| Radio de píldora | 999 px |
| Borde | 1 px `--line`; 2 px solo cuando sea necesario |
| Sombra | Sutil; reservar para superficies flotantes o marco móvil |

Aplica `box-sizing: border-box` globalmente. Diferencia superficies principalmente mediante fondo, separación y borde. Evita acumular radios, sombras y bordes decorativos.

## 1.4. Iconografía

Usa una única familia de iconos lineales y mantén un grosor homogéneo, normalmente 1,8–2 px. Tamaños orientativos:

- 18–22 px en botones y navegación.
- 14–16 px en insignias.

Un icono decorativo no sustituye el texto de una acción crítica. Si un control solo muestra un icono, debe tener nombre accesible.

# 2. Temas y personalización

La aplicación debe soportar cuatro modos:

- **Claro:** fondo gris verdoso suave, superficies blancas, texto oscuro y bordes claros. Es la referencia visual.
- **Oscuro:** fondo profundo, superficies verde-gris oscuras, texto claro y bordes de bajo brillo. Conserva la legibilidad de los colores semánticos.
- **Alto contraste:** fondos y superficies muy diferenciados, texto negro/blanco según el fondo y bordes claramente visibles. No dependas de tonos suaves para distinguir controles.
- **Automático:** sigue `prefers-color-scheme` o el mecanismo equivalente del sistema. Si cambia la preferencia del dispositivo, actualiza la interfaz sin cambiar la selección «Automático».

El alto contraste es un requisito de implementación, aunque no estuviera terminado en los prototipos.

## 2.1. Paleta oscura de referencia

| Token | Valor oscuro |
|---|---|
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

El naranja conserva su función de acento. Verifica el contraste del texto colocado encima y no lo utilices como fondo de bloques extensos.

## 2.2. Personalización por entidad

La configuración puede cambiar el nombre del club, el color principal y el color de acento. Los demás colores deben derivarse del par de marca y del modo seleccionado.

- Guarda la configuración en un contexto o proveedor común.
- Los módulos no deben calcular paletas localmente.
- Valida el contraste del texto sobre los colores de marca: referencia de 4,5:1 para texto normal y 7:1 para textos suaves o alto contraste.
- Incluye una opción para restablecer los colores y el tema del club.
- Cambiar el tema no debe alterar el contenido, el espaciado ni el estado de los formularios.
- La personalización nunca debe romper la semántica de éxito, aviso, error o información.

# 3. Layout móvil / PWA

La experiencia móvil sirve a socios, familiares, deportistas, entrenadores, simpatizantes y patrocinadores. El contenido visible depende del perfil, pero la estructura visual es común.

## 3.1. Estructura

1. **Cabecera:** fondo `--brand`, logotipo o avatar, nombre/título y, cuando proceda, notificaciones o acceso al perfil.
2. **Contenido:** fondo `--app`, desplazamiento vertical independiente y bloques separados por 12–14 px.
3. **Navegación inferior:** superficie `--surface`, borde superior, icono y etiqueta por destino. El destino activo usa `--brand`.
4. **Panel contextual:** detalles, confirmaciones o acciones relacionadas con el elemento seleccionado. No debe ocultar información imprescindible.

El marco de demostración de referencia utiliza 390 px de ancho y hasta 820 px de alto, pero la aplicación real debe ocupar el ancho disponible, respetar las áreas seguras y no imponer una altura fija que impida desplazarse.

## 3.2. Navegación y contenido

- Mantén entre 3 y 5 destinos principales en la barra inferior.
- Los destinos secundarios van en perfil, menú o pantallas internas.
- Cada destino combina icono y etiqueta; nunca dependas solo del icono.
- Marca el destino actual visual y semánticamente (`aria-current="page"`).
- No confundas selectores de perfil de demostración con navegación funcional de una cuenta real.
- En detalles, ofrece retorno claro y conserva el contexto de origen.
- Prioriza tarjetas de una columna.
- Usa dos columnas solo para métricas pequeñas, accesos rápidos o datos comparables.
- Evita tablas anchas: transforma filas en tarjetas o listas de datos.
- Reserva el botón principal para la acción más probable.
- En actividades y partidos, jerarquiza claramente fecha, hora, equipo y ubicación.
- Respeta el área segura inferior para que la navegación no tape controles.

# 4. Layout de gestión web / escritorio

La gestión web está orientada a tareas operativas de entrenadores y administración: equipos, plantillas, convocatorias, asistencia, agenda e incidencias.

## 4.1. Estructura

- Contenedor general: ancho máximo recomendado de 1500 px, centrado.
- Menú lateral: referencia de 238 px, con marca y navegación vertical.
- Área principal flexible, con `min-width: 0` para evitar desbordamientos.
- Barra superior: título o ruta, buscador y acciones globales.
- Contenido: título, descripción breve, KPI, paneles, agenda o tablas.
- Tarjetas: `--surface`, borde `--line`, radio aproximado de 15 px y padding de 16 px.
- El menú activo usa fondo suave y texto verde de marca.

## 4.2. Responsive

| Viewport | Adaptación |
|---|---|
| Más de 1050 px | Menú lateral 238 px, cuatro KPI por fila y paneles en dos columnas cuando proceda |
| 701–1050 px | Menú lateral de unos 190 px, KPI en dos columnas y paneles apilados |
| 700 px o menos | Menú horizontal desplazable, contenido a una columna, barra superior y filtros con salto de línea |
| 480 px o menos en marco móvil | Reducir radio del contenedor y eliminar límites de altura de demostración |

No te limites a reducir el ancho: reorganiza paneles y mantén disponibles las acciones esenciales.

## 4.3. Tablas y listados

- Reserva las tablas para gestión de escritorio cuando comparar columnas aporte valor.
- Incluye encabezado reconocible, alineación consistente, filas separadas por borde y hover discreto.
- Añade búsqueda, ordenación y filtros cuando el volumen lo justifique.
- Mantén visibles los filtros activos.
- En ancho reducido, usa desplazamiento horizontal dentro del contenedor o sustituye la tabla por tarjetas. Nunca provoques scroll horizontal en toda la página.
- Alinea los datos numéricos y sus unidades de forma consistente.

# 5. Componentes compartidos

Antes de crear cualquiera de estos componentes, busca su equivalente en el repositorio. Reutiliza la implementación existente o amplíala; no copies su CSS a cada módulo.

## 5.1. Card

- Superficie clara u oscura según el tema.
- Borde de 1 px y radio de 15–16 px.
- Padding: 14 px en móvil y 16 px en gestión.
- Separación interna habitual: 10 px.
- Variantes: normal, suave/informativa y aviso.
- Agrupa información relacionada. No encierres cada texto o botón en una tarjeta independiente.

## 5.2. Button

| Variante | Uso |
|---|---|
| Primario | Acción principal; verde de marca, texto blanco, radio 12 px |
| Acento | Acción secundaria destacada; naranja con contraste validado |
| Contorno | Acción secundaria; superficie/transparente, borde y texto de marca |
| Enlace | Acción terciaria o navegación contextual |
| Deshabilitado | Sin interacción y con motivo explicado cuando no sea obvio |

En móvil, el botón principal debe tener una altura objetivo de 44–48 px y puede ocupar todo el ancho. Se admite una altura de 52 px para acciones centrales. Los botones pequeños secundarios no deben bajar de 36–40 px, salvo que el área táctil real sea mayor.

No muestres varios botones primarios con el mismo peso visual en una sección.

## 5.3. Badge / Chip

Píldoras redondeadas, texto corto y peso 700. Variantes semánticas: correcto, pendiente/aviso, error y neutro/información. Ejemplos: «Pagada», «Pendiente», «Baja», «Partido», «Nuevo». No sustituyas explicaciones necesarias por una insignia.

## 5.4. Alert / Banner

Bloque con icono, título o mensaje breve y fondo semántico suave. Explica qué ha ocurrido y, cuando proceda, qué hacer después. Éxito en verde, aviso en ámbar, error en rojo e información en azul.

Las confirmaciones de asistencia deben mostrar el resultado y permitir cambiar la respuesta cuando el flujo lo admita.

## 5.5. ListItem

Fila alineada verticalmente, separada por borde superior, con icono/avatar opcional, texto principal, metadato y acción/estado a la derecha. El texto debe poder truncarse sin desplazar los controles. Úsala en notificaciones, plantillas, historial y actividad reciente.

## 5.6. Avatar / DateBadge

- Avatar circular con iniciales o imagen, fondo de marca y texto de alto contraste.
- Fecha compacta con día destacado, mes abreviado y fondo de marca o neutro.
- Mantén tamaños consistentes dentro de una misma lista.

## 5.7. KPI / Progress

- KPI: etiqueta de unos 12 px, valor destacado de unos 27 px y contexto auxiliar.
- Progreso: barra horizontal de 8 px, fondo `--line` y relleno verde de estado correcto.
- Acompaña siempre la barra con valor textual, por ejemplo «18 de 22 convocados» o «75 %».
- No uses indicadores sin denominador, escala o interpretación explicable.

## 5.8. Calendar / EventRow

- Calendario de siete columnas, días legibles y marcador pequeño para días con eventos.
- Día actual: contorno. Día seleccionado: fondo de marca.
- Los tipos de evento pueden usar acentos diferenciados, pero siempre deben tener etiqueta textual.
- Fila de evento: barra lateral de 4 px, título, equipo, fecha/hora y ubicación.
- El color nunca debe ser el único identificador del tipo de evento.

## 5.9. Popover / Toast

- Popover: superficie, borde, radio 14 px y sombra visible. Debe permitir teclado y cerrarse al completar o cancelar la acción.
- Toast: resultado breve y temporal.
- No uses toast para errores que requieran intervención prolongada ni como única copia de un dato importante.

# 6. Formularios y controles

## 6.1. Campos de texto, selección y fecha

- Etiqueta visible encima del control, unos 12 px y peso 600.
- Altura mínima de 44 px y radio de 10 px.
- Borde `--line`, fondo `--surface`, texto `--ink` y padding horizontal de 10–12 px.
- El placeholder es un ejemplo, nunca sustituye a la etiqueta.
- Muestra ayuda y validación junto al campo.
- El error no debe depender solo de un borde rojo.
- Textarea: altura inicial aproximada de 76 px; permite redimensionar cuando sea útil.

## 6.2. Checkbox

Úsalo para selecciones independientes o elementos de un conjunto: filtros múltiples, aceptar condiciones o seleccionar varios elementos.

- Caja orientativa de 20 × 20 px y acento verde.
- La etiqueta completa debe ser clicable.
- Área táctil mínima de 44 px de alto.
- Estados: sin marcar, marcado, indeterminado (solo selección parcial), deshabilitado y foco.
- En filtros múltiples, ofrece «Seleccionar todos», «Limpiar» y «Aplicar» cuando no se apliquen inmediatamente.
- Usa `input type="checkbox"` y asocia la etiqueta mediante `label`.

## 6.3. Switch

Úsalo solo para una preferencia binaria que se activa/desactiva inmediatamente, como recibir avisos o una renovación automática. No lo uses para selecciones múltiples.

Referencia: pista de unos 46 × 28 px, extremos redondeados y círculo blanco de unos 22 px. Desactivado: fondo neutro; activado: verde de estado correcto. Expón `role="switch"` y `aria-checked`, o utiliza un componente nativo equivalente.

## 6.4. SegmentedControl

Úsalo para 2–4 opciones mutuamente excluyentes y de igual jerarquía, como «Estadísticas / Equipo».

- Contenedor con fondo `--line`, padding 3 px y radio 10 px.
- Opción activa sobre `--surface`, sombra muy sutil y texto `--ink`.
- Altura mínima orientativa de 32 px, manteniendo área táctil suficiente.
- Para más de cuatro opciones, usa pestañas desplazables o `select`.
- No conviertas cada filtro en un selector segmentado.

## 6.5. RangeSlider

Es una extensión especificada para el sistema, no un componente que estuviera implementado en los prototipos originales.

- Úsalo para valores continuos o aproximados.
- No lo uses para importes, fechas o cantidades exactas; prefiere input numérico o stepper.
- Muestra siempre el valor actual y, cuando proceda, mínimo y máximo.
- Pista de 4–6 px, tramo activo `--brand`, control circular de 18–22 px y foco visible.
- Área táctil alrededor del tirador de al menos 44 × 44 px.
- Permite teclado (flechas, inicio/fin) y expón `min`, `max`, `step` y `aria-valuenow`.
- No dependas únicamente del color.

## 6.6. Stepper

Úsalo para cantidades discretas y conocidas.

- Botones de unos 36 × 36 px, radio 10 px y separación 10 px.
- Valor central claramente visible.
- Deshabilita decremento/incremento al alcanzar límites.
- Anuncia el nuevo valor a tecnologías de asistencia.

## 6.7. Estados de interacción

Todo control debe definir los estados relevantes:

- Normal.
- Hover, cuando exista puntero.
- Foco visible.
- Activo/seleccionado.
- Deshabilitado.
- Carga, cuando aplique.
- Error.
- Resultado.

No todos se muestran a la vez, pero cada componente debe tener un comportamiento definido para los estados que le correspondan.

# 7. Accesibilidad y comportamiento

- El foco por teclado debe ser visible. Referencia: contorno de 2 px en `--accent` con separación de 2 px; se admite 3 px.
- Objetivo táctil recomendado: 44 × 44 px. Si el icono es menor, amplía el área clicable.
- Contraste mínimo: 4,5:1 para texto normal y 3:1 para texto grande. En alto contraste, busca 7:1 cuando sea viable.
- Comprueba especialmente el texto sobre `--brand` y `--accent`.
- Comunica los estados mediante texto/icono además de color: «Confirmada», «Pendiente», «Baja», etc.
- Asocia etiquetas a inputs y define nombres accesibles para botones de solo icono.
- Usa roles y estados ARIA correctos.
- No uses `div` genéricos como controles cuando exista un elemento HTML semántico equivalente.
- Respeta `prefers-reduced-motion`; evita animaciones decorativas y parpadeos rápidos.
- Las notificaciones importantes deben permanecer visibles o poder consultarse de nuevo.
- Los errores deben explicar la causa y cómo corregirla.
- Las operaciones destructivas requieren confirmación y una explicación de qué se eliminará o modificará.

# 8. Organización e integración

La fuente de estilos debe ser común: tokens, temas y componentes compartidos. Una estructura orientativa es:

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

Esta estructura es una recomendación, no una afirmación de que esos archivos ya existan. Adáptala a la arquitectura real sin duplicar implementaciones.

Reglas de contribución:

1. Antes de crear un componente, comprueba si ya existe uno equivalente.
2. Si falta una variante, amplía el componente compartido con una API clara y documenta el cambio.
3. No introduzcas colores, radios, sombras, alturas o tamaños de texto locales sin justificarlo e incorporarlo al sistema común.
4. No crees un tema distinto por módulo: todos consumen el mismo `ThemeProvider`.
5. No modifiques tokens globales para resolver el problema visual de una sola pantalla.
6. Mantén estado y comportamiento en el componente responsable. No simules interacciones con estilos.
7. Revisa cada pantalla en móvil, escritorio y al menos en modo claro y oscuro antes de integrarla.

Ejemplo correcto:

```css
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

Evita repetir hexadecimales corporativos en componentes distintos. Si cambia la marca o el tema, los estilos locales quedarían fuera del sistema.

# 9. Checklist de aceptación

Antes de dar por terminada una pantalla o entrega, verifica:

- [ ] Usa Inter y la jerarquía tipográfica común.
- [ ] Consume tokens semánticos y no introduce una paleta propia.
- [ ] Funciona en claro y oscuro; alto contraste y automático respetan la configuración global.
- [ ] Respeta el layout móvil o de gestión correspondiente.
- [ ] Reutiliza Card, botones, badges, listas, campos y navegación comunes.
- [ ] Los botones primario, secundario y terciario tienen jerarquía correcta.
- [ ] Checkbox, switch, selector segmentado y slider se usan para el tipo de interacción adecuado.
- [ ] Los controles muestran foco, selección y deshabilitado cuando corresponde.
- [ ] Los estados se entienden sin depender solo del color.
- [ ] No hay desbordamientos, tablas que rompan la página ni botones tapados por la navegación móvil.
- [ ] Textos secundarios y controles siguen siendo legibles en pantallas pequeñas.
- [ ] Las acciones muestran confirmación, error o resultado real, no solo animaciones decorativas.
- [ ] Se ha revisado con teclado y, cuando corresponda, con lector de pantalla.

Criterio final: una pantalla es coherente cuando podría colocarse junto a otra del prototipo fusionado sin parecer diseñada por un equipo diferente.

# 10. Límites de alcance

Esta skill define apariencia e interacción esperada. No define por sí misma:

- Reglas de negocio.
- Permisos y roles reales.
- Contratos de API.
- Persistencia ni almacenamiento.
- Integración con backend.
- Funcionalidades que solo aparezcan como datos de demostración en los prototipos.

No presentes un prototipo como funcionalidad conectada. El slider y la consolidación de los cuatro modos de tema son pautas para la implementación común, no pruebas de que ya estén completados en el prototipo fusionado.

Cuando falte una definición funcional, conserva el alcance existente y solicita aclaración o documenta la dependencia; no inventes comportamiento.

## Respuesta esperada del agente

Al completar una tarea de interfaz, resume brevemente:

1. Qué pantallas o componentes se han modificado.
2. Qué componentes y tokens compartidos se han reutilizado o ampliado.
3. Qué adaptaciones responsive y de tema se han comprobado.
4. Qué pruebas y verificaciones de accesibilidad se han ejecutado.
5. Qué limitaciones, decisiones pendientes o incumplimientos quedan.
