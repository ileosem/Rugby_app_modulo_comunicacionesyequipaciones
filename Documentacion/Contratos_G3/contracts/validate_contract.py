"""Comprobaciones estructurales y de ejemplos, sin dependencias; no valida todo OpenAPI."""
from pathlib import Path
from datetime import date, datetime
import json
import re

ROOT = Path(__file__).resolve().parents[1]
DOC = json.loads((ROOT / "contracts/openapi.json").read_text(encoding="utf-8"))

def pointer(ref):
    if not ref.startswith("#/"):
        raise ValueError(f"Referencia externa sin resolver: {ref}")
    value = DOC
    for part in ref[2:].split("/"):
        value = value[part.replace("~1", "/").replace("~0", "~")]
    return value

def validate(value, schema, at="$ "):
    if "$ref" in schema:
        return validate(value, pointer(schema["$ref"]), at)
    typ = schema.get("type")
    types = typ if isinstance(typ, list) else [typ]
    check = {"object": lambda x: isinstance(x, dict), "array": lambda x: isinstance(x, list),
        "string": lambda x: isinstance(x, str), "integer": lambda x: isinstance(x, int) and not isinstance(x, bool),
        "boolean": lambda x: isinstance(x, bool), "null": lambda x: x is None}
    if typ is not None and not any(check[t](value) for t in types):
        raise AssertionError(f"{at}: tipo incorrecto; esperado {typ}")
    if "enum" in schema and value not in schema["enum"]:
        raise AssertionError(f"{at}: valor fuera de enum")
    if "const" in schema and value != schema["const"]:
        raise AssertionError(f"{at}: const incorrecta")
    if value is None:
        return
    if isinstance(value, dict):
        for required in schema.get("required", []):
            assert required in value, f"{at}: falta {required}"
        properties = schema.get("properties", {})
        if schema.get("additionalProperties") is False:
            assert not (set(value) - set(properties)), f"{at}: propiedades desconocidas"
        for key, child in value.items():
            if key in properties:
                validate(child, properties[key], at + "." + key)
    elif isinstance(value, list):
        assert "maxItems" not in schema or len(value) <= schema["maxItems"], f"{at}: demasiados elementos"
        for i, child in enumerate(value):
            validate(child, schema.get("items", {}), at + f"[{i}]")
    elif isinstance(value, str):
        assert "minLength" not in schema or len(value) >= schema["minLength"], f"{at}: cadena vacía"
        assert "maxLength" not in schema or len(value) <= schema["maxLength"], f"{at}: cadena demasiado larga"
        if schema.get("format") == "date":
            assert re.fullmatch(r"\d{4}-\d{2}-\d{2}", value), f"{at}: fecha sin formato YYYY-MM-DD"
            date.fromisoformat(value)
        elif schema.get("format") == "date-time":
            assert re.search(r"T.+(?:Z|[+-]\d{2}:\d{2})$", value), f"{at}: instante sin zona"
            datetime.fromisoformat(value.replace("Z", "+00:00"))
    elif isinstance(value, int) and not isinstance(value, bool):
        assert "minimum" not in schema or value >= schema["minimum"], f"{at}: menor que mínimo"
        assert "maximum" not in schema or value <= schema["maximum"], f"{at}: mayor que máximo"

def walk(value):
    if isinstance(value, dict):
        if "$ref" in value:
            pointer(value["$ref"])
        if "schema" in value and "examples" in value:
            for example in value["examples"].values():
                if "value" in example:
                    validate(example["value"], value["schema"])
        for child in value.values():
            walk(child)
    elif isinstance(value, list):
        for child in value:
            walk(child)

walk(DOC)
operation_ids = []
for path, operations in DOC["paths"].items():
    for method, operation in operations.items():
        operation_ids.append(operation["operationId"])
        if path.startswith("/api/v1/socios"):
            assert operation.get("x-required-scopes") == ["socios.api"], path
        for status in operation["responses"]:
            assert re.fullmatch(r"[1-5]\d\d", status), status
assert len(operation_ids) == len(set(operation_ids)), "operationId duplicado"
index = json.loads((ROOT / "examples/index.json").read_text(encoding="utf-8"))
count = 0
for entry in index["files"]:
    value = json.loads((ROOT / "examples" / entry["file"]).read_text(encoding="utf-8"))
    if entry["schema"]:
        validate(value, DOC["components"]["schemas"][entry["schema"]])
    elif entry["file"] == "mis-cuotas.json":
        validate(value, {"type": "array", "items": {"$ref":"#/components/schemas/Asignacion"}})
    elif entry["file"] == "mis-pagos.json":
        validate(value, {"type":"array","items":{"$ref":"#/components/schemas/Pago"}})
    elif entry["file"] == "demo-users.json":
        validate(value, {"type":"array","items":{"$ref":"#/components/schemas/DemoUser"}})
    count += 1

for invalid, schema in [({"userId":"a","fecha":"2026-12-15T00:00:00+00:00"}, "CuotaVenceV1"),
        ({"concepto":"x","importeCentimos":45.5,"moneda":"EUR","periodo":"demo","vencimiento":"2026-12-15"}, "CrearCuota")]:
    try:
        validate(invalid, DOC["components"]["schemas"][schema])
    except (AssertionError, ValueError):
        pass
    else:
        raise AssertionError(f"Ejemplo inválido aceptado: {schema}")
print(f"OK: referencias locales, {len(operation_ids)} operationId únicos, {count} ejemplos y controles negativos. Esta comprobación no sustituye un validador estándar OpenAPI.")
