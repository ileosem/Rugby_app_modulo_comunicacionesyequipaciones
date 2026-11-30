# ValenciaRugby.G2.Contracts

Paquete NuGet .NET 10 con los DTO del contrato intergrupal G2-G4 aprobado para el ámbito deportivo, la instantánea de actividades y los eventos `evento.cambiado`.

## Contenido

- DTO de ámbito de usuario y equipos.
- DTO de instantánea de actividades, sin franjas reservadas ni datos personales.
- DTO de página de eventos, cambios de hora y ubicación y errores Problem Details.

El paquete no contiene endpoints, persistencia, cliente HTTP ni credenciales. La integración en ejecución se realiza mediante REST conforme al contrato `specs/001-gestion-deportiva/contracts/openapi.json`.

## Cambios de la versión 1.0.0

- Primera versión con los DTOs de ámbito, instantánea de actividades, eventos `evento.cambiado` y errores Problem Details.

## Instalación desde un feed local

Desde la raíz del repositorio, añade el paquete al proyecto consumidor con este comando:

```powershell
dotnet add package ValenciaRugby.G2.Contracts --version 1.0.0 --source .\artifacts\nuget
```

La carpeta `artifacts\nuget` contiene el `.nupkg` de esta entrega. El paquete todavía no está publicado en GitHub Packages; su publicación espera la configuración de organización y permisos del feed privado.
