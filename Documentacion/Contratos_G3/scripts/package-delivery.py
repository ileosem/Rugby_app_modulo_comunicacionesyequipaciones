"""Empaqueta el proyecto y los contratos sin dependencias, bases ni certificados."""
from pathlib import Path
import json
import shutil
import sys
import zipfile
import hashlib

source = Path(__file__).resolve().parents[1]
destination = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else source.parent / 'delivery'
destination.mkdir(parents=True, exist_ok=True)
project = destination / 'G3_Socios_Cuotas'
contracts = destination / 'Contratos_G3'
if project.exists() or contracts.exists():
    raise SystemExit('El destino ya contiene una entrega. Usa otra carpeta para conservar la anterior.')
excluded = {'node_modules', 'obj', 'bin', '.local', '.git', 'test-results', 'TestResults', 'playwright-report', '__pycache__'}
def allowed(file):
    return not any(part in excluded for part in file.parts) and file.name not in {'IMPLEMENTATION.md', '.env', '.env.local', '.env.oauth.local'} and file.suffix.lower() not in {'.db', '.db-shm', '.db-wal', '.pfx', '.pem', '.key', '.trx', '.tsbuildinfo'}
def copy_tree(src, dst):
    if not src.exists():
        raise SystemExit(f'Falta un artefacto: {src}')
    for file in src.rglob('*'):
        rel = file.relative_to(src)
        if file.is_file() and allowed(rel):
            target = dst / rel
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(file, target)
copy_tree(source, project)
for folder in ['contracts', 'examples', 'mock', 'scripts']:
    copy_tree(source / folder, contracts / folder)
copy_tree(source / 'src' / 'ValenciaRugby.G3.Contracts', contracts / 'src' / 'ValenciaRugby.G3.Contracts')
copy_tree(source / 'docs', contracts / 'docs')
for file in ['package.json', 'package-lock.json', '.gitignore', 'global.json']:
    shutil.copy2(source / file, contracts / file)
package = json.loads((contracts / 'package.json').read_text(encoding='utf-8'))
package['scripts'] = {k:v for k,v in package['scripts'].items() if not k.startswith('frontend:')}
(contracts / 'package.json').write_text(json.dumps(package, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
shutil.copy2(source / 'contracts' / 'openapi.json', contracts / 'openapi.json')
(contracts / 'README.md').write_text('''# Contratos G3 - v1.0.0

Propuesta técnica para compartir con G1/G4, preparada con OpenAPI, ejemplos JSON, paquete NuGet real y mock ejecutable.

- `openapi.json` y `contracts/openapi.json` son copias idénticas del contrato.
- `contracts/oauth-g3.json`: propuesta de registro para G1.
- `docs/RESPUESTA_G1.txt`: mensaje listo para enviar manualmente.
- `examples/`: 34 ejemplos ficticios.
- `contracts/packages/ValenciaRugby.G3.Contracts.1.0.0.nupkg`: DTO compilado net10; fuente en `src/ValenciaRugby.G3.Contracts`.
- `contracts/cuota-vence-v1.schema.json`: evento compatible con G4. El transporte sigue pendiente.

## Arrancar el mock

Requiere Node22.12+. En esta carpeta: `node mock/server.mjs`. No hay que instalar dependencias para arrancarlo.

Contrato: http://localhost:5083/openapi.json. Referencia: http://localhost:5083/docs. Swagger UI: http://localhost:5083/swagger.

Este ZIP contiene el mock y contratos; la interfaz y la API .NET están en el ZIP de proyecto completo.

## Token ficticio para probar

POST http://localhost:5083/demo/token con Content-Type application/json y `{"userId":"usr-g3-admin"}` devuelve `accessToken`. Utilizarlo como `Authorization: Bearer <token>` al llamar `/api/v1/socios/...`.

Tokens demo públicos solo para localhost; no acreditan identidad real. Las seis identidades locales no están acordadas con G1. G1 debe registrar cliente, scopes, audiencia y claims. No se envían avisos reales, ejecutan cargos ni emiten facturas definitivas.

Para validar: `npm ci` y `npm run validate`; pruebas del mock: `npm test`.
''', encoding='utf-8')

def archive(folder, name):
    output = destination / name
    with zipfile.ZipFile(output, 'w', compression=zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for file in sorted(folder.rglob('*')):
            if file.is_file():
                z.write(file, file.relative_to(destination).as_posix())
    with zipfile.ZipFile(output) as z:
        bad = z.testzip()
        if bad:
            raise RuntimeError(f'ZIP corrupto: {bad}')
    return {'file':name,'bytes':output.stat().st_size,'sha256':hashlib.sha256(output.read_bytes()).hexdigest()}

records = [archive(project, 'G3_Proyecto_Completo.zip'), archive(contracts, 'Contratos_G3.zip')]
(destination / 'MANIFEST_G3.json').write_text(json.dumps(records, indent=2)+'\n', encoding='utf-8')
print(json.dumps(records, indent=2))
