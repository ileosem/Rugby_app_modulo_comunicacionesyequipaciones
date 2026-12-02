# Qué se entrega y qué falta acordar

## Para compartir ahora

- Contrato OpenAPI versionado, esquemas, errores y permisos.
- Ejemplos ficticios válidos y mock HTTP ejecutable.
- Paquete real ValenciaRugby.G3.Contracts.1.0.0.nupkg y fuente C#.
- Configuración propuesta OAuth y texto preparado para G1.
- API .NET10, SQLite con migración versionada y pruebas xUnit.
- Web React/TypeScript compilada: administración y consulta personal responsive.
- Instrucciones reproducibles y resultados de las pruebas ejecutadas.

## Trabajo intergrupal que no se puede aprobar desde G3

1. G1 registra el cliente/audiencia/scope y facilita issuer, claims y contrato de identidades. Configurar y ejecutar pruebas reales de sesión y permisos con ellos.
2. G4 confirma cómo recibe cuota.vence, su semántica temporal y la identificación autorizada del destinatario. Actualmente solo hay preview, no entrega real de avisos.
3. Ratificar campos y reglas de negocio, en especial menores/tutores, baja, cuotas/pagos no íntegros, facturación D07, beneficios y carnet oficial.
4. Acordar despliegue, motor definitivo de datos y dominio HTTPS. El proyecto de aquí se ejecuta localmente.

Estas dependencias no se sustituyen por una interfaz de demo. Hay una base ejecutable y comprobada para trabajar con los otros grupos, pero no se presenta la entrega final integrada del 22 de diciembre como completada.

## Calendario de los materiales facilitados

Contratos y mocks: 30 noviembre. BD: 4 diciembre. API: 11 diciembre. Interfaz y tres capas: 15 diciembre. Integración real: 14-18 diciembre. Pruebas: 18-21 diciembre. Entrega integrada: 22 diciembre de 2026. Las contradicciones del reparto de contacto, tutoría y G2 se mantienen en el registro de decisiones para resolverlas conjuntamente.
