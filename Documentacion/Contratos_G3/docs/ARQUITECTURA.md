# Arquitectura local G3

```mermaid
flowchart LR
  PC[Web de administración / PWA React] -->|Access token Bearer| API[API G3 .NET 10]
  PC -. Code + PKCE, pendiente registro .-> G1[Identidad G1]
  API --> EF[EF Core / SQLite / migraciones]
  API -. Preview compatible; transporte pendiente .-> G4[Avisos G4]
  PC -->|Alternativa local| Mock[Mock Node / datos ficticios]
```

El mock y la API son alternativas de proveedor para el mismo frontend y contrato. El mock tiene almacenamiento JSON propio, y la API una base SQLite distinta. No se conectan entre sí. Las pruebas usan bases temporales y no forman parte del seed de entrega.

## Persistencia

| Tabla | Responsabilidad | Restricción principal |
|---|---|---|
| Socios | Membresía y referencia de identidad | userId único, versión para concurrencia |
| Cuotas | Definición, importe, periodo, vencimiento | Céntimos enteros y EUR |
| Asignaciones | Obligación de un socio | Socio + cuota únicos |
| Pagos | Cobro manual registrado | Un pago íntegro por asignación en este incremento |
| Trazas | Actor, operación, recurso y fecha | Se conserva historial |
| Solicitudes | Idempotencia de operaciones | Actor + clave únicos, huella y respuesta persistidas |
| Facturas | Reserva para D07 | Sin emisión definitiva habilitada |
| Outbox | Reserva de salida de eventos | Vacía; sin transporte ni publicación activos |

Pago, traza y respuesta idempotente se guardan en la misma transacción de base de datos. El estado pendiente/pagada se deriva de la existencia del pago: no hay un campo libre que pueda alterar el cliente. Índices únicos y transacciones complementan la exclusión de escrituras del proceso para impedir duplicados.

## Autenticación y permisos

OAuth real es el modo seguro por defecto de configuración general. Development habilita explícitamente la demostración local. El modo demo no puede ejecutarse en Production ni escuchar en una dirección externa. La clave demo es pública deliberadamente, porque no acredita identidad real.

La API verifica emisor, audiencia, firma, expiración, identificador y scope. Una identidad deportiva sin permiso de membresía no accede al módulo económico. El servidor comprueba la propiedad del socio; cambiar una URL no amplía permisos. El frontend adapta la navegación y nunca sustituye estas comprobaciones.

El backend es independiente de React. Las pantallas usan la API para persistir; no guardan fichas o cobros en LocalStorage. Solo se conserva la preferencia visual del tema. Los tokens del navegador se mantienen en memoria y el estado temporal PKCE se elimina tras el callback.
