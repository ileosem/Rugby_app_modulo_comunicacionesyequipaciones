# Registro de decisiones de integración

El material disponible contiene borradores y propuestas contradictorias. Este proyecto hace revisable una implementación local; no convierte sus decisiones técnicas en aprobación del club.

| Tema | Estado en esta entrega | Quién debe confirmarlo |
|---|---|---|
| Contrato G3 v1.0.0 | Propuesto; nuevas rutas versionadas `/api/v1/socios` | G1, G3, G4 |
| OAuth | Registro `g3-web`, scope `socios.api`, recurso `socios-api` propuestos | G1 y G3 |
| Identidad previa | Directorio ficticio cerrado en demo; en OAuth alta devuelve503 hasta disponer de adaptador real | G1 y G3 |
| Contactos/nombres | No copiados a G3; búsqueda por IDs | G1, G3, G4 |
| Roles | club_admin administra; member/player consulta ficha propia | G1 y G3 |
| Menores/tutores | No soportados sin vínculo y permisos acordados; no resolución automática del tutor | G1, G3, G4 |
| Cuotas | EUR y céntimos enteros; periodo libre explícito y vencimiento por fecha | G3 y club |
| Pagos | Registro manual íntegro; parcial/exceso rechazado422 | G3 y club |
| Anulación/devolución | No implementadas sin procedimiento de trazabilidad aprobado | G3 y club |
| Baja/reactivación | Propuesta demo: baja con deuda409, historial conservado, reactivación409 | G3 y club |
| Carnet | Consulta provisional sin QR ni validez oficial | G3 y club |
| Facturas | P2, listado vacío; emisión devuelve501 FACTURACION_PENDIENTE | G3 y club, D07 |
| Patrocinadores | No se implementa CRM ni facturas definitivas sin fuente de destinatarios y D07 | Coordinación |
| Beneficios | Listado vacío; sin canje ni administración inventados | G3, G4 y club |
| Evento cuota.vence | DTO compatible G4; solo preview explícita, sin publicación | G3 y G4 |
| Fecha del evento | Preview propone medianoche UTC del vencimiento; semántica pendiente | G3 y G4 |
| Transporte G4 | Sin endpoint acordado; outbox/feed local es propuesta técnica, no canal activo | G3 y G4 |
| Bloque inicio | `/mi/resumen` aporta datos; composición visual común pendiente | G1 y G3 |
| G2 | Sin dependencia añadida; PDF y spec1 discrepan | Coordinación, G2, G3 |
| Persistencia | SQLite para ejecución local; motor de producción pendiente | Responsables técnicos |

No se ejecutan avisos automáticos, cargos, renovaciones, bloqueos deportivos ni elevaciones de permisos por estado de cuota.
