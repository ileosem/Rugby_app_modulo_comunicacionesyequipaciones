# Quickstart: Validación de Comunicaciones y Equipaciones (G4)

Esta guía valida los contratos y flujos de G4 con fixtures en español, mocks
fieles y respuestas congeladas. La integración con G1 usa REST; G2/G3 se simulan
con los eventos versionados de
[integration-events.md](contracts/integration-events.md). No requiere que
ningún proveedor de otro grupo esté desplegado.

## Prerrequisitos

- .NET 10 SDK y Node.js/npm compatibles con los manifiestos del proyecto.
- Proyectos backend y frontend creados en `backend/` y `frontend/`.
- El backend debe tener proyectos xUnit bajo `backend/tests/`.
- El frontend debe tener `package-lock.json`, scripts npm `test` y
  `test:e2e`, y Playwright configurado.
- Mocks habilitados explícitamente en entorno de desarrollo/pruebas. Nunca
  habilitar mocks de identidad como fallback en un entorno real.
- No usar datos personales reales para solicitudes de contacto hasta aprobar
  aviso de privacidad, conservación y controles contra abuso.
- La UI consume el sistema de diseño compartido; no crear estilos alternativos.

> **Estado del workspace:** todavía no hay proyectos `.csproj`/`.sln`,
> `package.json` o configuración Playwright. Los comandos de ejecución
> siguientes son los comandos de destino definidos para cuando el scaffolding
> de backend y frontend esté disponible; no pueden ejecutarse en el estado
> documental actual.

## Comandos de validación

Desde la raíz del proyecto, ejecutar las pruebas xUnit encontradas bajo
`backend/tests/`:

```powershell
$testProjects = Get-ChildItem .\backend\tests -Filter *.csproj -Recurse
if ($testProjects.Count -eq 0) { throw "No hay proyectos xUnit bajo backend/tests." }
foreach ($project in $testProjects) {
    dotnet test $project.FullName
    if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas de $($project.Name)." }
}
```

Instalar las dependencias fijadas y ejecutar pruebas del frontend y Playwright:

```powershell
$ErrorActionPreference = "Stop"
Push-Location .\frontend
try {
    npm ci
    if ($LASTEXITCODE -ne 0) { throw "Falló npm ci." }
    npm test
    if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas del frontend." }
    npm run test:e2e
    if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas Playwright." }
}
finally {
    Pop-Location
}
```

Los comandos requieren los proyectos descritos arriba y el SDK correspondiente.
No se declara un build o prueba superados antes de ejecutarlos con esos
proyectos.

## Fixtures mínimos

- Una noticia publicada por cada categoría (`general`, `base`, `senior`) y una
  no publicada.
- Una jornada pública con CTA «Quiero unirme».
- Una solicitud de contacto sintética válida, otra sin medio de contacto y otra
  sin aceptación del aviso; ningún fixture identifica a un menor.
- Un aviso manual con lista explícita de `userId`, un aviso urgente con
  caducidad y los eventos `evento.cambiado` y `cuota.vence` de v1, usando el
  mapeo de título/prioridad aprobado por el proyecto.
- Una reentrega idéntica por `eventId` y un caso de reutilización del mismo
  `eventId` con contenido distinto.
- Una unidad reutilizable limpia/lista, otra asignada, una devolución pendiente,
  una unidad en lavado y una incidencia abierta.
- Identidades/roles de prueba para `jugador`, `familiar`, `entrenador`,
  `personal_material` y `administrador`.
- Respuestas de dependencia `401`, `403`, `404`, `409` y `503`.

## Escenarios de validación

1. **Noticias y agenda públicas**: listar, filtrar por categoría, abrir detalle
   y comprobar que una publicación no publicada responde `404`.
2. **Formulario público**: enviar datos sintéticos válidos y comprobar
   confirmación y estado inicial `recibida`; rechazar la falta de nombre,
   contacto o consentimiento. No pedir identificadores del menor.
3. **Privacidad de solicitudes**: comprobar que solo `administrador` consulta
   las solicitudes y que los demás perfiles no reciben datos personales.
4. **Seguimiento**: permitir `recibida` → `en_seguimiento` → `cerrada` a
   `administrador`, registrar actor/fecha y devolver `409` para transiciones
   inválidas.
5. **Avisos segmentados**: confirmar que el usuario solo recibe avisos
   autorizados por la sesión de G1; rechazar roles/sesiones inválidos sin
   convertir el error en una lista vacía.
6. **Destinatarios manuales**: comprobar que G4 requiere `userIdsDestino`
   explícitos y no consulta ni expande equipos, categorías, socios o federados
   mediante G2/G3.
7. **Eventos**: convertir cada evento válido en un aviso para sus destinatarios;
   una redelivery del mismo `(origen, eventId)` no crea otro aviso. Un mismo
   identificador con payload distinto produce un error observable, no una
   sobrescritura silenciosa.
8. **Equipaciones**: permitir la consulta propia o de ámbito confirmado por G1;
   ocultar o denegar recursos fuera del ámbito y minimizar datos según rol.
9. **Incidencias/material**: permitir el reporte por `jugador`, `familiar` y
   `entrenador`; permitir cambios de estado solo a `personal_material`. El
   reporte no cambia automáticamente el estado de la equipación.
10. **Ciclo reutilizable**: comprobar que `personal_material` puede registrar
    asignación, devolución y limpieza, que cada transición añade historial y
    que no se puede reasignar una unidad antes de `limpia_lista`. Rechazar
    devolución/limpieza en prendas no reutilizables.
11. **Fallos de integración**: simular indisponibilidad de G1 y confirmar
    respuestas explícitas `401`/`503`; nunca activar permisos simulados como
    fallback real.
12. **Interfaz**: comprobar carga, vacío, éxito y error en viewport móvil,
    navegación táctil, foco, contraste y los temas claro, oscuro, alto
    contraste y automático del sistema común.

## Criterios de aprobación

- Los 12 endpoints REST cumplen [rest-api.md](contracts/rest-api.md); el
  esquema inicial de versionado debe estar acordado antes de publicar rutas.
- Los dos eventos cumplen [integration-events.md](contracts/integration-events.md);
  G3 confirma `eventId` para `cuota.vence` y el proyecto aprueba el mapeo de
  título/prioridad antes de integrar datos reales.
- Los datos y permisos de G4 no dependen de consultas a G2/G3.
- Cada unidad refleja su estado real y cada movimiento de material queda
  trazado; las prendas no reutilizables no reciben ciclos de lavado.
- Los errores son explícitos y estables; los mocks y respuestas reales mantienen
  la misma forma.
- No se exponen solicitudes de contacto a perfiles distintos de
  `administrador`.
- La interfaz supera las verificaciones de accesibilidad y diseño compartido.
- No se declara producción lista con decisiones abiertas de versionado,
  privacidad, conservación, protección antiabuso o eventos.

## Medición de criterios de aceptación

SC-003 requiere documentar el tamaño del conjunto de datos, el perfil
reproducible de red, las operaciones y el número de solicitudes antes de medir
el umbral de 2 segundos.

SC-007 requiere acordar la muestra, perfiles, dispositivos y protocolo de
tareas antes de medir finalización sin ayuda. Registrar resultados y bloqueos;
no declarar estos criterios superados mientras esos perfiles no estén fijados.
