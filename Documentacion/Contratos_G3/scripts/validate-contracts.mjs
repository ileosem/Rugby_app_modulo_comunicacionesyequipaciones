import fs from 'node:fs/promises';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import SwaggerParser from '@apidevtools/swagger-parser';
import Ajv2020 from 'ajv/dist/2020.js';
import addFormats from 'ajv-formats';
import {once} from 'node:events';
import {createMockServer,tokenFor,users} from '../mock/server.mjs';

const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const load=async file=>JSON.parse(await fs.readFile(path.join(root,file),'utf8'));
const doc=await load('contracts/openapi.json');
await SwaggerParser.validate(path.join(root,'contracts','openapi.json'));
const ajv=new Ajv2020({strict:false,allErrors:true});addFormats(ajv);
function rewrite(v){if(Array.isArray(v))return v.map(rewrite);if(v&&typeof v==='object')return Object.fromEntries(Object.entries(v).map(([k,x])=>[k,k==='$ref'&&typeof x==='string'?x.replace('#/components/schemas/','#/$defs/'):rewrite(x)]));return v;}
const defs=rewrite(doc.components.schemas);
const compiled=new Map();
function check(schema,value,label){const rewritten=rewrite(schema);const key=JSON.stringify(rewritten);let validate=compiled.get(key);if(!validate){validate=ajv.compile({...rewritten,$defs:defs});compiled.set(key,validate);}if(!validate(value))throw Error(`${label}: ${JSON.stringify(validate.errors)}`);}
const manifest=await load('examples/index.json');let exampleCount=0;
for(const example of manifest.files){const value=await load(`examples/${example.file}`);if(example.schema)check({$ref:`#/components/schemas/${example.schema}`},value,example.file);else{const schema=example.file==='mis-cuotas.json'?{type:'array',items:{$ref:'#/components/schemas/Asignacion'}}:example.file==='mis-pagos.json'?{type:'array',items:{$ref:'#/components/schemas/Pago'}}:doc.paths['/demo/users'].get.responses['200'].content['application/json'].schema;check(schema,value,example.file);}exampleCount++;}
check(await load('contracts/cuota-vence-v1.schema.json'),await load('examples/cuota-vence-g3.json'),'evento G4');

const external=process.env.G3_VALIDATE_BASE_URL;
const server=external?null:createMockServer().server;
if(server){server.listen(0,'127.0.0.1');await once(server,'listening');}
const base=external??`http://127.0.0.1:${server.address().port}`;let responseCount=0;
async function request(route,{user=0,method='GET',body,key,expected=200}={}){const response=await fetch(base+route,{method,headers:{...(user===null?{}:{Authorization:`Bearer ${tokenFor(users[user])}`}),...(body?{'Content-Type':'application/json'}:{}),...(key?{'Idempotency-Key':key}:{})},body:body?JSON.stringify(body):undefined});const value=await response.json();if(response.status!==expected)throw Error(`${method} ${route}: esperado ${expected}, recibido ${response.status}: ${JSON.stringify(value)}`);const routePath=route.replace(/\?.*$/,'');const template=doc.paths[routePath]?routePath:Object.keys(doc.paths).find(p=>new RegExp('^'+p.replace(/\{[^}]+\}/g,'[^/]+')+'$').test(routePath));const operation=doc.paths[template]?.[method.toLowerCase()];const definition=operation?.responses[String(response.status)]??operation?.responses.default;if(!definition)throw Error(`Respuesta no documentada: ${method} ${route} ${response.status}`);const resolved=definition.$ref?doc.components.responses[definition.$ref.split('/').pop()]:definition;const media=response.headers.get('content-type').split(';')[0];const schema=resolved.content?.[media]?.schema;if(!schema)throw Error(`Content-type sin schema: ${method} ${route} ${media}`);check(schema,value,`${method} ${route}`);responseCount++;return value;}
try{
  await request('/health',{user:null});await request('/demo/users',{user:null});await request('/demo/token',{user:null,method:'POST',body:{userId:users[0].userId}});
  const p='/api/v1/socios';
  for(const endpoint of ['/miembros','/cuotas','/asignaciones','/pagos','/auditoria','/integration/events'])await request(p+endpoint);
  for(const endpoint of ['/mi','/mi/cuotas','/mi/pagos','/mi/carnet','/mi/beneficios','/mi/facturas','/mi/resumen'])await request(p+endpoint,{user:1});
  await request(p+'/miembros/soc-001',{user:1});
  await request(p+'/miembros',{user:null,expected:401});await request(p+'/miembros',{user:1,expected:403});await request(p+'/miembros/soc-002',{user:1,expected:404});
  const c=await request(p+'/cuotas',{method:'POST',body:{concepto:'Contrato de prueba',importeCentimos:1200,moneda:'EUR',periodo:'2026-DEMO',vencimiento:'2026-12-22'},key:'contrato-cuota',expected:201});
  const a=await request(p+'/asignaciones',{method:'POST',body:{socioId:'soc-001',cuotaId:c.cuotaId},key:'contrato-asignacion',expected:201});
  await request(p+'/pagos',{method:'POST',body:{asignacionId:a.asignacionId,importeCentimos:1200,fecha:'2026-12-01T10:00:00Z',concepto:'Contrato prueba'},key:'contrato-pago',expected:201});
  await request(p+'/integration/preview-vencimientos',{method:'POST',body:{fecha:'2026-12-22'}});
  await request(p+'/facturas',{method:'POST',body:{},expected:501});
  console.log(`OpenAPI válido. ${exampleCount} ejemplos y ${responseCount} respuestas HTTP reales de ${external?'API externa':'mock'} conformes a sus schemas.`);
}finally{if(server)await new Promise(resolve=>server.close(resolve));}
