"""Genera el contrato y ejemplos versionados de G3. Solo biblioteca estándar."""
from pathlib import Path
import json

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "contracts"
EX = ROOT / "examples"
EX.mkdir(parents=True, exist_ok=True)

def write(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

def ref(name):
    return {"$ref": "#/components/schemas/" + name}

def obj(properties, required=None, description=None):
    value = {"type": "object", "additionalProperties": False, "properties": properties,
             "required": required if required is not None else list(properties)}
    if description:
        value["description"] = description
    return value

ID = {"type": "string", "minLength": 1, "maxLength": 128}
DATE = {"type": "string", "format": "date"}
INSTANT = {"type": "string", "format": "date-time"}
NULLDATE = {"type": ["string", "null"], "format": "date"}
MONEY = {"type": "integer", "minimum": 1, "maximum": 100000000, "description": "Importe exacto en céntimos de euro; 4500 representa 45,00 EUR. Máximo técnico inicial: 100000000 céntimos."}
EUR = {"type": "string", "enum": ["EUR"]}
STATE = {"type": "string", "enum": ["activo", "baja"]}

schemas = {
    "Socio": obj({"socioId": ID, "userId": ID, "estado": STATE, "fechaAlta": DATE,
                  "fechaBaja": NULLDATE, "version": {"type": "integer", "minimum": 1}}),
    "CrearSocio": obj({"userId": ID}, description="Identidad existente. No crea una cuenta de G1."),
    "ActualizarSocio": obj({"estado": STATE, "version": {"type": "integer", "minimum": 1}},
        description="Control optimista de versión. Baja con deuda y reactivación no soportadas por la política demo; su regla definitiva sigue pendiente."),
    "CrearCuota": obj({"concepto": {"type": "string", "minLength": 1, "maxLength": 160}, "importeCentimos": MONEY,
        "moneda": EUR, "periodo": {"type": "string", "minLength": 1, "maxLength": 64}, "vencimiento": DATE}),
    "Cuota": obj({"cuotaId": ID, "concepto": {"type": "string", "maxLength": 160}, "importeCentimos": MONEY,
        "moneda": EUR, "periodo": {"type": "string", "maxLength": 64}, "vencimiento": DATE}),
    "CrearAsignacion": obj({"socioId": ID, "cuotaId": ID}),
    "Asignacion": obj({"asignacionId": ID, "socioId": ID, "cuotaId": ID, "concepto": {"type": "string", "maxLength": 160},
        "importeCentimos": MONEY, "moneda": EUR, "vencimiento": DATE,
        "estado": {"type": "string", "enum": ["pendiente", "pagada"], "description": "Derivado de pagos persistidos; no modificable por el cliente."}}),
    "RegistrarPago": obj({"asignacionId": ID, "importeCentimos": MONEY, "fecha": INSTANT,
        "concepto": {"type": "string", "minLength": 1, "maxLength": 160}}, description="Constancia de cobro recibido. Política inicial: solo importe íntegro exacto; sin cargo bancario."),
    "Pago": obj({"pagoId": ID, "asignacionId": ID, "socioId": ID, "importeCentimos": MONEY,
        "moneda": EUR, "fecha": INSTANT, "concepto": {"type": "string", "maxLength": 160}, "registradoPor": ID}),
    "Carnet": obj({"socioId": ID, "userId": ID, "estado": STATE, "fechaAlta": DATE,
        "validoHasta": NULLDATE, "provisional": {"type": "boolean", "const": True}},
        description="Vista provisional de membresía. No acredita formato, validez, QR ni uso offline de un carnet definitivo."),
    "ResumenCuota": obj({"socioId": ID, "pendientes": {"type": "integer", "minimum": 0},
        "importePendienteCentimos": {"type": "integer", "minimum": 0}, "moneda": EUR,
        "proximoVencimiento": NULLDATE}),
    "Traza": obj({"trazaId": ID, "actor": ID, "operacion": {"type": "string"}, "recursoId": ID, "fecha": INSTANT}),
    "CuotaVenceV1": obj({"eventId": ID, "userId": ID, "fecha": INSTANT},
        description="Payload compatible con CuotaVenceV1 de G4. userId identifica al destinatario resuelto por el emisor. No se resuelven tutores mientras el vínculo y sus permisos no estén acordados. Transporte y regla temporal pendientes."),
    "PrevisualizarVencimientos": obj({"fecha": DATE}),
    "PreviewVencimientos": obj({"items": {"type": "array", "items": ref("CuotaVenceV1")},
        "preview": {"type": "boolean", "const": True}}, description="Simulación, sin publicación de eventos ni avisos reales."),
    "ProblemDetails": {"type": "object", "additionalProperties": True,
        "required": ["type", "title", "status", "detail", "instance", "code"], "properties": {
            "type": {"type": "string", "format": "uri-reference"}, "title": {"type": "string"},
            "status": {"type": "integer", "minimum": 400, "maximum": 599}, "detail": {"type": "string"},
            "instance": {"type": "string"}, "code": {"type": "string"}}},
    "Health": obj({"status": {"type": "string", "const": "ok"}, "mode": {"type": "string", "enum": ["mock", "demo", "oauth"]}}),
    "DemoUser": obj({"userId": ID, "role": {"type": "string"}, "label": {"type": "string"}}),
    "SolicitarTokenDemo": obj({"userId": ID}),
    "TokenDemo": obj({"accessToken": {"type": "string"}, "tokenType": {"type": "string", "const": "Bearer"},
        "expiresIn": {"type": "integer", "const": 3600}, "userId": ID, "role": {"type": "string"}}),
    "BeneficiosPendientes": {"type": "array", "maxItems": 0, "items": {"type": "object"},
        "description": "Lista vacía hasta aprobar elegibilidad, vigencia y administración de beneficios. No se simulan beneficios aprobados."},
    "FacturasPendientes": {"type": "array", "maxItems": 0, "items": {"type": "object"},
        "description": "Lista vacía mientras D07 siga abierto. No se emiten documentos definitivos."}
}
for name in ["Socio", "Cuota", "Asignacion", "Pago", "Traza", "CuotaVenceV1"]:
    schemas[name + "Page"] = obj({"items": {"type": "array", "items": ref(name)},
        "page": {"type": "integer", "minimum": 1, "maximum": 1000000}, "pageSize": {"type": "integer", "minimum": 1, "maximum": 100},
        "total": {"type": "integer", "minimum": 0}})

socio = {"socioId": "soc-001", "userId": "usr-g3-socio-1", "estado": "activo", "fechaAlta": "2026-11-24", "fechaBaja": None, "version": 1}
cuota = {"cuotaId": "cuota-001", "concepto": "Cuota demostración", "importeCentimos": 4500, "moneda": "EUR", "periodo": "2026-DEMO", "vencimiento": "2026-12-15"}
asignacion = {"asignacionId": "asig-001", "socioId": "soc-001", "cuotaId": "cuota-001", "concepto": cuota["concepto"],
    "importeCentimos": 4500, "moneda": "EUR", "vencimiento": cuota["vencimiento"], "estado": "pendiente"}
pago = {"pagoId": "pago-ejemplo-001", "asignacionId": "asig-001", "socioId": "soc-001", "importeCentimos": 4500,
    "moneda": "EUR", "fecha": "2026-12-01T10:00:00+01:00", "concepto": "Cobro manual de demostración", "registradoPor": "usr-g3-admin"}
evento = {"eventId": "cuota-vence-asig-001", "userId": "usr-g3-socio-1", "fecha": "2026-12-15T00:00:00+00:00"}
usuarios = [{"userId": "usr-g3-admin", "role": "club_admin", "label": "Administración demo"},
    {"userId": "usr-g3-socio-1", "role": "member", "label": "Socio 1 demo"},
    {"userId": "usr-g3-socio-2", "role": "member", "label": "Socio 2 demo"},
    {"userId": "usr-g3-jugador", "role": "player", "label": "Jugador demo"},
    {"userId": "usr-g3-entrenador", "role": "coach", "label": "Entrenador demo"},
    {"userId": "usr-g3-sin-ficha", "role": "member", "label": "Usuario sin ficha demo"}]

def page(items):
    return {"items": items, "page": 1, "pageSize": 20, "total": len(items)}

examples = {
    "socio.json": ("Socio", socio),
    "socios-page.json": ("SocioPage", page([socio])),
    "socios-empty.json": ("SocioPage", page([])),
    "crear-socio.json": ("CrearSocio", {"userId": "usr-g3-sin-ficha"}),
    "actualizar-socio.json": ("ActualizarSocio", {"estado": "baja", "version": 1}),
    "cuota.json": ("Cuota", cuota),
    "crear-cuota.json": ("CrearCuota", {k: v for k, v in cuota.items() if k != "cuotaId"}),
    "cuotas-page.json": ("CuotaPage", page([cuota])),
    "asignacion.json": ("Asignacion", asignacion),
    "crear-asignacion.json": ("CrearAsignacion", {"socioId": "soc-001", "cuotaId": "cuota-001"}),
    "asignaciones-page.json": ("AsignacionPage", page([asignacion])),
    "registrar-pago.json": ("RegistrarPago", {k: pago[k] for k in ["asignacionId", "importeCentimos", "fecha", "concepto"]}),
    "pago.json": ("Pago", pago),
    "pagos-page.json": ("PagoPage", page([pago])),
    "pagos-empty.json": ("PagoPage", page([])),
    "mis-cuotas.json": (None, [asignacion]),
    "mis-pagos.json": (None, []),
    "carnet-provisional.json": ("Carnet", {"socioId": "soc-001", "userId": "usr-g3-socio-1", "estado": "activo", "fechaAlta": "2026-11-24", "validoHasta": None, "provisional": True}),
    "resumen-cuota.json": ("ResumenCuota", {"socioId": "soc-001", "pendientes": 1, "importePendienteCentimos": 4500, "moneda": "EUR", "proximoVencimiento": "2026-12-15"}),
    "cuota-vence-g3.json": ("CuotaVenceV1", evento),
    "events-empty.json": ("CuotaVenceV1Page", page([])),
    "preview-vencimientos.json": ("PreviewVencimientos", {"items": [evento], "preview": True}),
    "demo-users.json": (None, usuarios),
    "beneficios-empty.json": ("BeneficiosPendientes", []),
    "facturas-empty.json": ("FacturasPendientes", []),
    "auditoria-empty.json": ("TrazaPage", page([]))
}
codes = {400: ("SOLICITUD_INVALIDA", "Solicitud inválida", "Revisa los campos de la solicitud."),
    401: ("NO_AUTENTICADO", "Autenticación requerida", "Falta un access token válido."),
    403: ("ACCESO_DENEGADO", "Acceso denegado", "La identidad no dispone del permiso necesario."),
    404: ("NO_ENCONTRADO", "Recurso no disponible", "El recurso no existe o no es visible para esta identidad."),
    409: ("CONFLICTO", "Conflicto", "La solicitud entra en conflicto con el estado del recurso o la clave de idempotencia."),
    422: ("IMPORTE_NO_SOPORTADO", "Operación no soportada", "Solo se admite el pago íntegro exacto de la obligación."),
    501: ("FACTURACION_PENDIENTE", "Facturación pendiente", "La emisión definitiva requiere cerrar D07."),
    503: ("IDENTIDAD_NO_DISPONIBLE", "Integración no disponible", "No se ha acordado o no está disponible el contrato de consulta de identidades de G1.")}
for status, (code, title, detail) in codes.items():
    examples[f"problem-{status}.json"] = ("ProblemDetails", {"type": "about:blank", "title": title, "status": status,
        "detail": detail, "instance": "/api/v1/socios/pagos", "code": code})
for filename, (_, value) in examples.items():
    write(EX / filename, value)

def example(filename):
    return {"ejemplo": {"value": examples[filename][1], "x-example-file": "examples/" + filename}}

def response(schema, description="Respuesta correcta", filename=None, media="application/json"):
    value = {"description": description, "content": {media: {"schema": schema}}}
    if filename:
        value["content"][media]["examples"] = example(filename)
    return value

def errors(statuses):
    return {str(status): {"$ref": "#/components/responses/Error" + str(status)} for status in statuses}

def body(schema, filename=None):
    content = {"schema": ref(schema)}
    if filename:
        content["examples"] = example(filename)
    return {"required": True, "content": {"application/json": content}}

paths = {}
BASE = "/api/v1/socios"
PAGINATION = [{"$ref": "#/components/parameters/Page"}, {"$ref": "#/components/parameters/PageSize"}]

def op(path, method, operation_id, summary, schema, tag, *, admin=False, public=False,
       request=None, request_example=None, success=200, filename=None, parameters=None, statuses=None, description=None, idem=False):
    value = {"operationId": operation_id, "summary": summary, "tags": [tag], "responses": {
        str(success): response(schema, filename=filename), **errors(statuses if statuses is not None else ([] if public else [400, 401, 403, 404]))}}
    if description:
        value["description"] = description
    if public:
        value["security"] = []
    else:
        value["x-required-scopes"] = ["socios.api"]
        value["x-authorization"] = "club_admin" if admin else "club_admin o propietario con membresía y permiso económico; consulta personal requiere member/player"
    pars = list(parameters or [])
    if idem:
        pars.append({"$ref": "#/components/parameters/IdempotencyKey"})
        value["description"] = (value.get("description", "") + " Requiere Idempotency-Key. La clave se aísla por actor. Reintento idéntico devuelve status/body originales; reutilizarla con distinto método, ruta o payload devuelve 409.").strip()
        value["responses"][str(success)]["headers"] = {"Idempotency-Replayed": {"description": "true cuando la respuesta es una reproducción; su presencia es opcional.", "schema": {"type": "string", "enum": ["true", "false"]}}}
    if pars:
        value["parameters"] = pars
    if request:
        value["requestBody"] = body(request, request_example)
    paths.setdefault(path, {})[method] = value

op("/health", "get", "getHealth", "Estado del servicio", ref("Health"), "Servicio", public=True)
op("/openapi.json", "get", "getOpenApi", "Contrato OpenAPI versionado", {"type": "object"}, "Servicio", public=True)
op("/docs", "get", "getDocs", "Referencia local del contrato sin CDN", {"type": "string"}, "Servicio", public=True)
paths["/docs"]["get"]["responses"]["200"]["content"] = {"text/html": {"schema": {"type": "string"}}}
op("/demo/users", "get", "getDemoUsers", "Identidades ficticias de prueba", {"type": "array", "items": ref("DemoUser")}, "Demo", public=True, filename="demo-users.json",
    statuses=[404], description="Solo mock o Development+modo demo y loopback. No es catálogo ni endpoint de G1; usuarios locales aún no acordados.")
op("/demo/token", "post", "createDemoToken", "Emitir token ficticio para una identidad local", ref("TokenDemo"), "Demo", public=True,
    request="SolicitarTokenDemo", statuses=[400, 404], description="Solo mock o Development+modo demo y loopback. Firma HS256 ficticia, una hora, audiencia socios-api. Nunca se habilita en OAuth/producción.")

op(BASE + "/miembros", "get", "listMiembros", "Consultar directorio de socios", ref("SocioPage"), "Socios", admin=True, filename="socios-page.json", parameters=PAGINATION + [
    {"name": "search", "in": "query", "description": "Búsqueda por socioId o userId. Búsqueda por nombre requiere contrato G1.", "schema": {"type": "string", "maxLength": 160}},
    {"name": "estado", "in": "query", "schema": STATE}])
op(BASE + "/miembros", "post", "createMiembro", "Crear membresía para una identidad existente", ref("Socio"), "Socios", admin=True,
    request="CrearSocio", request_example="crear-socio.json", success=201, filename="socio.json", idem=True, statuses=[400,401,403,404,409,503],
    description="Alta disponible con directorio demo. OAuth devuelve 503 hasta acordar e implementar el adaptador de consulta G1. No crea identidad, roles ni credenciales.")
SOCIO_ID = [{"name": "socioId", "in": "path", "required": True, "schema": ID}]
op(BASE + "/miembros/{socioId}", "get", "getMiembro", "Consultar un socio autorizado", ref("Socio"), "Socios", filename="socio.json", parameters=SOCIO_ID)
op(BASE + "/miembros/{socioId}", "patch", "updateMiembro", "Actualizar estado de membresía con control de versión", ref("Socio"), "Socios", admin=True,
    request="ActualizarSocio", request_example="actualizar-socio.json", parameters=SOCIO_ID, filename="socio.json", statuses=[400,401,403,404,409],
    description="Propuesta técnica mínima: baja sin deuda, conservación de historial y rechazo de reactivación. Las reglas definitivas siguen pendientes de ratificar. No modifica datos G1.")
for route, schema_name, tag, plural, sample in [("cuotas", "Cuota", "Cuotas", "Cuotas", "cuotas-page.json"),
        ("asignaciones", "Asignacion", "Cuotas", "Asignaciones", "asignaciones-page.json"),
        ("pagos", "Pago", "Pagos", "Pagos", "pagos-page.json")]:
    params = PAGINATION + ([{"name": "socioId", "in": "query", "schema": ID}] if route != "cuotas" else [])
    op(BASE + "/" + route, "get", "list" + plural, "Consultar " + route, ref(schema_name + "Page"), tag, admin=True, filename=sample, parameters=params)
op(BASE + "/cuotas", "post", "createCuota", "Definir cuota", ref("Cuota"), "Cuotas", admin=True, request="CrearCuota", request_example="crear-cuota.json", success=201, filename="cuota.json", idem=True, statuses=[400,401,403,409])
op(BASE + "/asignaciones", "post", "createAsignacion", "Asignar cuota a socio activo", ref("Asignacion"), "Cuotas", admin=True, request="CrearAsignacion", request_example="crear-asignacion.json", success=201, filename="asignacion.json", idem=True, statuses=[400,401,403,404,409],
    description="Unicidad socio+cuota. No duplica obligaciones aunque se envíen con distintas claves.")
op(BASE + "/pagos", "post", "createPago", "Registrar cobro manual íntegro", ref("Pago"), "Pagos", admin=True, request="RegistrarPago", request_example="registrar-pago.json", success=201, filename="pago.json", idem=True, statuses=[400,401,403,404,409,422],
    description="No ejecuta ningún cargo bancario. Rechaza pago parcial, exceso o cuota ya pagada. Pago, traza y respuesta idempotente se guardan de forma coherente.")
op(BASE + "/mi", "get", "getMiMembresia", "Consultar mi membresía", ref("Socio"), "Consulta personal", filename="socio.json")
for route, schema, sample, summary in [("cuotas", {"type":"array","items":ref("Asignacion")}, "mis-cuotas.json", "Consultar mis cuotas"),
        ("pagos", {"type":"array","items":ref("Pago")}, "mis-pagos.json", "Consultar mis pagos"),
        ("carnet", ref("Carnet"), "carnet-provisional.json", "Consultar carnet provisional"),
        ("resumen", ref("ResumenCuota"), "resumen-cuota.json", "Bloque propuesto de resumen para inicio común"),
        ("beneficios", ref("BeneficiosPendientes"), "beneficios-empty.json", "Beneficios pendientes de definición"),
        ("facturas", ref("FacturasPendientes"), "facturas-empty.json", "Facturas propias pendientes de D07")]:
    op(BASE + "/mi/" + route, "get", "getMi" + route.title(), summary, schema, "Consulta personal", filename=sample,
        description="Solo datos del sujeto autenticado. Cuenta sin membresía: 404. Menores y tutores pendientes; no se concede acceso implícito.")
op(BASE + "/auditoria", "get", "listAuditoria", "Consultar trazabilidad administrativa", ref("TrazaPage"), "Auditoría", admin=True, parameters=PAGINATION, filename="auditoria-empty.json")
op(BASE + "/integration/events", "get", "listEvents", "Consultar salida local de outbox", ref("CuotaVenceV1Page"), "Integración", admin=True, parameters=PAGINATION, filename="events-empty.json",
    description="Exportación local propuesta; NO transporte acordado con G4. Sin scheduler ni publicación automática. Un consumidor técnico necesitará permisos y contrato propios antes de su habilitación real.")
op(BASE + "/integration/preview-vencimientos", "post", "previewVencimientos", "Simular vencimientos sin publicar avisos", ref("PreviewVencimientos"), "Integración", admin=True, request="PrevisualizarVencimientos", filename="preview-vencimientos.json",
    description="Solo simulación. Cuotas pendientes vencidas hasta fecha. eventId estable por asignación; fecha de vencimiento a medianoche UTC como regla DEMO, no acuerdo de negocio. No modifica la outbox.")
op(BASE + "/facturas", "post", "createFacturaPending", "Emisión definitiva pendiente de D07", ref("ProblemDetails"), "Facturación", admin=True,
    success=501, filename="problem-501.json", statuses=[400,401,403], description="Siempre 501 tras autorización. No se ha implementado emisión definitiva, numeración ni rectificación.")
paths[BASE + "/facturas"]["post"]["responses"]["501"] = response(ref("ProblemDetails"), "Facturación pendiente de definición", "problem-501.json", "application/problem+json")

doc = {"openapi": "3.1.0", "info": {"title": "G3 - Socios y Cuotas", "version": "1.0.0",
    "description": "Propuesta técnica de contrato G3 para revisión intergrupal. Contrato, mock y API local; no acredita aprobación G1/G4 ni integración real. Dinero exacto en céntimos EUR. Reglas de demo documentadas. Facturación, tutores, beneficios definitivos y transporte de eventos siguen pendientes.",
    "contact": {"name": "Grupo 3"}}, "servers": [{"url": "http://localhost:5083", "description": "Mock o API Development local"}],
    "security": [{"bearerAuth": []}], "tags": [{"name": name} for name in ["Socios", "Cuotas", "Pagos", "Consulta personal", "Auditoría", "Integración", "Facturación", "Servicio", "Demo"]],
    "paths": paths, "components": {"securitySchemes": {"bearerAuth": {"type": "http", "scheme": "bearer", "bearerFormat": "JWT",
        "description": "Access token G1: aud contiene socios-api; scope socios.api; sub no vacío representa el userId común acordado y los roles siguen el contrato G1. socios.api da acceso delegado a la API; no concede por sí mismo permisos de administración ni acceso a recursos ajenos. Demo HS256 solo local Development. El ID token no se acepta para invocar API. Discovery y formato final G1 pendientes."}},
        "schemas": schemas, "parameters": {
            "Page": {"name": "page", "in": "query", "schema": {"type":"integer","minimum":1,"maximum":1000000,"default":1}},
            "PageSize": {"name": "pageSize", "in": "query", "schema": {"type":"integer","minimum":1,"maximum":100,"default":20}},
            "IdempotencyKey": {"name":"Idempotency-Key","in":"header","required":True,"schema":{"type":"string","minLength":1,"maxLength":128},"description":"Clave única por actor y operación. Conservarla al reintentar la misma solicitud."}},
        "responses": {"Error" + str(status): response(ref("ProblemDetails"), title, f"problem-{status}.json", "application/problem+json")
            for status, (_, title, _) in codes.items()}},
    "x-contract-status": "propuesto-para-revision", "x-oauth-client-id": "g3-web", "x-api-audience": "socios-api", "x-api-scope": "socios.api"}
write(OUT / "openapi.json", doc)
write(EX / "index.json", {"description":"Ejemplos ficticios de G3. Los ejemplos de pago no forman parte del seed inicial.","files":[{"file":name,"schema":schema} for name,(schema,_) in examples.items()]})
write(OUT / "cuota-vence-v1.schema.json", {"$schema":"https://json-schema.org/draft/2020-12/schema", "$id":"urn:g3:cuota-vence:v1", **schemas["CuotaVenceV1"]})
write(OUT / "oauth-g3.json", {
    "status":"propuesta-pendiente-de-registro-G1", "client_id":"g3-web", "client_type":"public",
    "token_endpoint_auth_method":"none", "grant_types":["authorization_code"], "response_types":["code"],
    "require_pkce":True, "code_challenge_methods":["S256"], "audience":"socios-api",
    "scopes":["openid","profile","socios.api"], "optional_scopes":{"email":"si se consulta correo", "identity.api":"si se acuerdan llamadas protegidas a G1", "offline_access":"solo tras acordar refresh tokens protegidos mediante rotación"},
    "redirect_uris":["https://localhost:5173/auth/callback"], "post_logout_redirect_uris":["https://localhost:5173/auth/logout-callback"],
    "allowed_origins":["https://localhost:5173"], "production_uris":[],
    "notes":["Configuración de registro propuesta, no archivo importable sin adaptación al servidor G1.","Demo usa http://localhost:5173 y tokens ficticios. OAuth exige HTTPS local explícito.","Solicitar a G1 issuer/discovery, formato del access token y correspondencia sub-userId/roles/permisos.","Registrar socios.api como scope del recurso socios-api. Un token solo para identity-api no sirve para G3.","Cliente PC y PWA compartido propuesto; si G1 compone todo en frontend común hay que coordinar el registro."]})
print(f"Generado OpenAPI: {len(paths)} rutas, {sum(len(x) for x in paths.values())} operaciones, {len(schemas)} esquemas y {len(examples)} ejemplos")
