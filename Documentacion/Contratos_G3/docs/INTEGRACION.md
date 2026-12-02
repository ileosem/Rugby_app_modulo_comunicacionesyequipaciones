# Integración G1/G4

## G1: paso de demo a identidad real

1. Compartir `contracts/oauth-g3.json` y `RESPUESTA_G1.txt`. Son una propuesta, no configuración importable universal de OpenIddict.
2. Obtener issuer HTTPS/discovery y confirmar access tokens JWT firmados verificables por nuestra API. Si G1 cifra tokens o usa referencia opaca, adaptar validación con claves de descifrado o introspección, sin desactivar validación de audiencia.
3. Acordar `sub` como userId común, claim `role`/permisos y mapeo. `profile` no implica recibir roles. Confirmar destino de claims en el access token, no solo en el ID token.
4. Registrar el cliente público con Code+PKCE S256 y callbacks HTTPS exactos. Autorizar CORS para https://localhost:5173 en endpoints consumidos desde navegador. El frontend demo HTTP es otro modo.
5. Configurar `Authentication__Mode=OAuth`, `Authentication__Authority=<issuer>` y `Authentication__Audience=socios-api` en API. En modo OAuth no se aceptan tokens demo.
6. Configurar frontend `VITE_AUTH_MODE=oidc`, `VITE_OIDC_AUTHORITY=<issuer>` y las demás variables de `.env.example`. Activar HTTPS local con certificado según README del frontend.
7. Implementar el adaptador de existencia de identidad cuando G1 publique su contrato. El alta OAuth falla con503 hasta entonces; no genera cuentas ni presupone identidad válida.
8. Probar tokens ausentes, expirados, audiencia identity-api, scope ausente, roles insuficientes y cambio de socioId. Comprobar sesión de dos socios distintos.

PC y PWA comparten cliente propuesto; si se montan en el frontend común de G1 puede convenir reutilizar su cliente. Acordarlo antes de congelar el registro. Las URL finales de despliegue no están inventadas en este proyecto.

## G4: evento

El contrato recibido de G4 contiene `CuotaVenceV1(EventId, UserId, Fecha)`. Se preservan esos tres campos en JSON camelCase. Su comentario sobre tutor para menores requiere un vínculo autorizado de G1 que aún no está resuelto. Esta entrega no emite eventos para menores ni copia tutorías a G3.

`POST /api/v1/socios/integration/preview-vencimientos` calcula un ejemplo explícito, estable por asignación, para adultos demo. La respuesta incluye `preview:true`. No agenda, envía ni marca entregado ningún evento. `/integration/events` expone una salida local inicialmente vacía: el transporte, retención, ACK, reintentos, deduplicación, destinatario y semántica temporal tienen que acordarse antes de conectar G4.

La propuesta técnica futura es una outbox transaccional y consumidor idempotente. No se declara implementado un bus real ni se toma `POST /comunicacion/avisos` manual como receptor intergrupal sin acuerdo.

## Operaciones y límites

- Idempotency-Key obligatorio en altas, definición, asignación y registro de pagos. La misma clave con otro contenido produce409; el mismo actor y contenido devuelve la respuesta guardada.
- La baja usa `version` para detectar modificaciones concurrentes.
- Los estados económicos se derivan de pagos persistidos y no se aceptan estados de pago enviados libremente.
- Los listados paginan hasta100. Buscar por nombre/contacto requiere contrato de G1.
- Moneda EUR y céntimos enteros evitan errores de coma flotante.
- No se utiliza la condición de socio ni el pago como mecanismo de autenticación o permiso deportivo.
