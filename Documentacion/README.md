# Documentación del Grupo 4 (G4) – Comunicaciones y Equipaciones

Carpeta de documentación de gestión del proyecto (Scrum) para **Irene (Scrum Master), Carlota, Juan Carlos, Giorgia y Nicolás**.
**No contiene código de la aplicación** y no modifica nada de `specs/`, `.specify/` ni `.github/`.

| Archivo | Contenido |
|---|---|
| `01_Informe_Estado_Proyecto_G4.pdf` | Qué está hecho de análisis y diseño: constitución, especificación, modelo de datos, contratos, plan, backlog de 69 tareas, riesgos y acuerdos globales. |
| `02_Planificacion_y_Reparto_G4.pdf` | Planificación hasta el 22/12 (con entrega clave el **15 de diciembre**), arquitectura (BD + API REST propia + NuGet), reparto equitativo entre Irene, Carlota, Juan Carlos, Giorgia y Nicolás, reparto del **documento Word de DCU** y ficha de entrega del 15 dic. |
| `03_Guia_Tareas_Paso_a_Paso_G4.pdf` | Guía práctica («como para tontos») con los pasos exactos de cada tarea, comandos, quién la hace, cómo crear/usar los paquetes NuGet, cómo comprobar que funciona y qué poner en cada apartado del documento Word de DCU. |
| `04_Guia_Scrum_Master_Dependencias_y_Soluciones.pdf` | Guía para Irene (y cualquier futura Scrum Master): mapa de dependencias con G1/G2/G3, postura ante los 11 choques entre specs, guion para las reuniones de Scrum of Scrums y soluciones paso a paso ante bloqueos. |
| `fuentes/` | Archivos HTML y CSS con los que se generan los PDF. |

## Cómo regenerar los PDF

Desde PowerShell, en la raíz del proyecto:

```powershell
$edge = "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
$src  = (Resolve-Path .\Documentacion\fuentes).Path
& $edge --headless --disable-gpu --no-pdf-header-footer --print-to-pdf="$PWD\Documentacion\01_Informe_Estado_Proyecto_G4.pdf" "$src\01_informe_estado.html"
& $edge --headless --disable-gpu --no-pdf-header-footer --print-to-pdf="$PWD\Documentacion\02_Planificacion_y_Reparto_G4.pdf" "$src\02_planificacion_reparto.html"
& $edge --headless --disable-gpu --no-pdf-header-footer --print-to-pdf="$PWD\Documentacion\03_Guia_Tareas_Paso_a_Paso_G4.pdf" "$src\03_guia_tareas_paso_a_paso.html"
& $edge --headless --disable-gpu --no-pdf-header-footer --print-to-pdf="$PWD\Documentacion\04_Guia_Scrum_Master_Dependencias_y_Soluciones.pdf" "$src\04_guia_scrum_master.html"
```
