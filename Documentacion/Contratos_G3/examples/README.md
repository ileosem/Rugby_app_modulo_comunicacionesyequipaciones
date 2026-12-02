# Ejemplos ficticios de G3

`index.json` identifica el esquema de cada archivo en `contracts/openapi.json`. Son datos de demostración sin información personal real. El seed inicial tiene tres membresías activas, una cuota de demostración y tres asignaciones pendientes, sin pagos. `pago.json` muestra una respuesta posterior a registrar un cobro y no forma parte del seed inicial.

Los datos económicos son enteros en céntimos EUR. `fechaAlta`, `vencimiento` y otras fechas de negocio usan `YYYY-MM-DD`; pagos y eventos usan instante ISO 8601 con offset. No almacenar tokens ni credenciales reales en estos ejemplos.

Flujo: obtener token demo de administración, consultar miembros y asignaciones, registrar el pago de `asig-001` con una `Idempotency-Key`, repetir la misma solicitud y comprobar que existe un solo pago; consultar `/mi` con la identidad del socio. El guion automatizado de la entrega realiza las comprobaciones pertinentes.

`cuota-vence-g3.json` conserva `eventId`, `userId`, `fecha`, compatibles con G4. La fecha y destinatario de este ejemplo son de demo; no prueban envío ni recepción de avisos reales.
