# ValenciaRugby.G3.Contracts 1.0.0

DTOs de la propuesta de contrato G3: Socios y Cuotas. **Pendiente de revisión y acuerdo con G1/G4**; el número de versión identifica el artefacto técnico y no significa aprobación intergrupal.

Incluye tipos de membresía, cuotas, asignaciones, pagos manuales, resumen de inicio, carnet provisional, paginación, errores y el payload `CuotaVenceV1` compatible con G4. Los atributos `JsonPropertyName` fijan camelCase incluso sin opciones web de System.Text.Json. Fechas de negocio: `DateOnly`; instantes con zona: `DateTimeOffset`. Dinero: céntimos enteros EUR.

No contiene servidor HTTP, persistencia, credenciales reales, autorización, transporte de eventos ni cliente HTTP. La emisión de facturas, beneficios definitivos, tutores/menores y transporte de `cuota.vence` siguen pendientes.

## Uso desde un feed local

Con el paquete en una carpeta compartida:

```powershell
dotnet add package ValenciaRugby.G3.Contracts --version 1.0.0 --source C:\ruta\al\feed
```

No se ha publicado automáticamente en NuGet.org ni GitHub Packages. Para generar de nuevo el paquete desde la raíz de la entrega:

```powershell
dotnet pack src/ValenciaRugby.G3.Contracts/ValenciaRugby.G3.Contracts.csproj -c Release -o contracts/packages
```

## Ejemplo

```csharp
using System.Text.Json;
using ValenciaRugby.G3.Contracts;

var evento = new CuotaVenceV1("cuota-vence-asig-001", "usr-g3-socio-1", DateTimeOffset.Parse("2026-12-15T00:00:00+00:00"));
var json = JsonSerializer.Serialize(evento);
```

`UserId` es el destinatario. La simulación local no resuelve tutores. La regla de fecha de la preview es demo y debe acordarse con G4 antes de publicar eventos reales.
