import http from 'node:http';
import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
export const DEMO_KEY = 'g3-demo-only-not-for-production-2026-64chars-local-key-0000000000';
const issuer = 'http://localhost:5083/demo';
export const users = [
  {userId:'usr-g3-admin',role:'club_admin',label:'Administración (demo)'},
  {userId:'usr-g3-socio-1',role:'member',label:'Socio 1 (demo)'},
  {userId:'usr-g3-socio-2',role:'member',label:'Socio 2 (demo)'},
  {userId:'usr-g3-jugador',role:'player',label:'Jugador y socio (demo)'},
  {userId:'usr-g3-entrenador',role:'coach',label:'Entrenador sin acceso económico'},
  {userId:'usr-g3-sin-ficha',role:'member',label:'Cuenta sin ficha de socio'}
];
export function seed() {
  return {
    miembros:['usr-g3-socio-1','usr-g3-socio-2','usr-g3-jugador'].map((userId,i)=>({socioId:`soc-00${i+1}`,userId,estado:'activo',fechaAlta:'2026-11-24',fechaBaja:null,version:1})),
    cuotas:[{cuotaId:'cuota-001',concepto:'Cuota demostración',importeCentimos:4500,moneda:'EUR',periodo:'2026-DEMO',vencimiento:'2026-12-15'}],
    asignaciones:[1,2,3].map(i=>({asignacionId:`asig-00${i}`,socioId:`soc-00${i}`,cuotaId:'cuota-001'})),
    pagos:[],auditoria:[],events:[],idempotencia:{}
  };
}
function b64(value) {return Buffer.from(JSON.stringify(value)).toString('base64url');}
export function tokenFor(user, overrides={}) {
  const now=Math.floor(Date.now()/1000);
  const payload={iss:issuer,aud:'socios-api',sub:user.userId,role:user.role,scope:'socios.api',iat:now,nbf:now-1,exp:now+3600,...overrides};
  const unsigned=`${b64({alg:'HS256',typ:'JWT'})}.${b64(payload)}`;
  return `${unsigned}.${crypto.createHmac('sha256',DEMO_KEY).update(unsigned).digest('base64url')}`;
}
class ApiError extends Error {constructor(status,code,detail){super(detail);Object.assign(this,{status,code});}}
const fail=(s,c,d)=>{throw new ApiError(s,c,d);};
function readToken(req) {
  try {
    const bearer=req.headers.authorization;
    if(!bearer?.startsWith('Bearer ')) throw Error();
    const parts=bearer.slice(7).split('.'); if(parts.length!==3) throw Error();
    const header=JSON.parse(Buffer.from(parts[0],'base64url'));
    if(header.alg!=='HS256') throw Error();
    const expected=crypto.createHmac('sha256',DEMO_KEY).update(`${parts[0]}.${parts[1]}`).digest();
    const actual=Buffer.from(parts[2],'base64url');
    if(actual.length!==expected.length || !crypto.timingSafeEqual(actual,expected)) throw Error();
    const p=JSON.parse(Buffer.from(parts[1],'base64url'));
    const now=Math.floor(Date.now()/1000);
    if(p.iss!==issuer || ![p.aud].flat().includes('socios-api') || !Number.isFinite(p.exp) || p.exp<=now || (p.nbf&&p.nbf>now) || typeof p.sub!=='string' || !p.sub.trim()) throw Error();
    if(!(p.scope??'').split(' ').includes('socios.api')) fail(403,'SCOPE_INSUFICIENTE','Se requiere el scope socios.api.');
    return p;
  } catch(e) {if(e instanceof ApiError)throw e;fail(401,'IDENTIDAD_INVALIDA','Falta un access token válido para socios-api.');}
}
const admin=p=>{if(p.role!=='club_admin')fail(403,'PERMISO_INSUFICIENTE','Se requiere autorización de administración de socios.');};
const personal=p=>{if(!['club_admin','member','player'].includes(p.role))fail(403,'PERMISO_INSUFICIENTE','El perfil deportivo por sí solo no da acceso a información económica.');};
function text(value,name,max=160){if(typeof value!=='string'||!value.trim()||value.length>max)fail(400,'DATOS_INVALIDOS',`${name} debe ser un texto no vacío de hasta ${max} caracteres.`);return value.trim();}
function date(value,name){if(typeof value!=='string'||!/^\d{4}-\d{2}-\d{2}$/.test(value)||Number.isNaN(Date.parse(`${value}T00:00:00Z`))||new Date(`${value}T00:00:00Z`).toISOString().slice(0,10)!==value)fail(400,'DATOS_INVALIDOS',`${name} debe ser una fecha válida YYYY-MM-DD.`);return value;}
function instant(value){if(typeof value!=='string'||!/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|[+-]\d{2}:\d{2})$/.test(value)||Number.isNaN(Date.parse(value)))fail(400,'DATOS_INVALIDOS','fecha debe ser un instante ISO 8601 con zona horaria.');date(value.slice(0,10),'fecha');return value;}
function money(value){if(!Number.isSafeInteger(value)||value<1||value>100000000)fail(400,'IMPORTE_INVALIDO','importeCentimos debe ser un entero positivo, máximo 100000000.');return value;}
function page(items,q){const rawP=q.get('page')??'1',rawS=q.get('pageSize')??'20';if(!/^\d+$/.test(rawP)||!/^\d+$/.test(rawS))fail(400,'PAGINACION_INVALIDA','Paginación inválida.');const p=Number(rawP),s=Number(rawS);if(!Number.isSafeInteger(p)||p<1||p>1000000||!Number.isSafeInteger(s)||s<1||s>100)fail(400,'PAGINACION_INVALIDA','page entre 1 y 1000000 y pageSize entre 1 y 100.');return {items:items.slice((p-1)*s,p*s),page:p,pageSize:s,total:items.length};}
function stable(v){return JSON.stringify(v,(_k,x)=>x&&typeof x==='object'&&!Array.isArray(x)?Object.fromEntries(Object.entries(x).sort(([a],[b])=>a.localeCompare(b))):x);}
async function body(req){let value='';for await(const chunk of req){value+=chunk;if(Buffer.byteLength(value)>65536)fail(413,'PETICION_DEMASIADO_GRANDE','Máximo 64 KiB.');}if(!req.headers['content-type']?.startsWith('application/json'))fail(415,'FORMATO_INVALIDO','Se requiere application/json.');try{const b=JSON.parse(value);if(!b||typeof b!=='object'||Array.isArray(b))throw Error();return b;}catch{fail(400,'JSON_INVALIDO','Se requiere un objeto JSON válido.');}}

export function createMockServer({storePath=null,staticDirectory=path.join(root,'frontend','dist')}={}) {
  let state=storePath&&fs.existsSync(storePath)?JSON.parse(fs.readFileSync(storePath,'utf8')):seed();
  function commit(next){if(storePath){fs.mkdirSync(path.dirname(storePath),{recursive:true});const tmp=`${storePath}.tmp`;fs.writeFileSync(tmp,JSON.stringify(next,null,2));fs.renameSync(tmp,storePath);}state=next;}
  function trace(s,p,operacion,recursoId){s.auditoria.push({trazaId:crypto.randomUUID(),actor:p.sub,operacion,recursoId,fecha:new Date().toISOString()});}
  function assignment(s,a){const c=s.cuotas.find(c=>c.cuotaId===a.cuotaId);return {...a,concepto:c.concepto,importeCentimos:c.importeCentimos,moneda:c.moneda,vencimiento:c.vencimiento,estado:s.pagos.some(p=>p.asignacionId===a.asignacionId)?'pagada':'pendiente'};}
  const myMember=p=>{personal(p);const m=state.miembros.find(m=>m.userId===p.sub);if(!m)fail(404,'SIN_MEMBRESIA','La cuenta no tiene una ficha de socio vinculada.');return m;};
  const server=http.createServer(async(req,res)=>{
    const url=new URL(req.url,'http://localhost');const pathname=url.pathname;
    const origin=req.headers.origin;
    if(origin){if(!['http://localhost:5173','https://localhost:5173','http://localhost:5083'].includes(origin)){res.writeHead(403);res.end();return;}res.setHeader('Access-Control-Allow-Origin',origin);res.setHeader('Vary','Origin');}
    res.setHeader('X-Content-Type-Options','nosniff');res.setHeader('Cache-Control','no-store');
    const send=(status,value,extra={})=>{res.writeHead(status,{'Content-Type':'application/json; charset=utf-8',...extra});res.end(JSON.stringify(value));};
    const problem=e=>{if(e.status===401)res.setHeader('WWW-Authenticate','Bearer');send(e.status??500,{type:`urn:g3:problem:${e.code??'ERROR_INTERNO'}`,title:e.status===401?'No autenticado':e.status===403?'Acceso denegado':'No se pudo completar la operación',status:e.status??500,detail:e instanceof ApiError?e.message:'Error interno del mock; no se ha confirmado la operación.',instance:pathname,code:e.code??'ERROR_INTERNO'},{'Content-Type':'application/problem+json; charset=utf-8'});};
    try {
      if(req.method==='OPTIONS'){res.writeHead(204,{'Access-Control-Allow-Methods':'GET,POST,PATCH,OPTIONS','Access-Control-Allow-Headers':'Authorization,Content-Type,Idempotency-Key'});res.end();return;}
      if(req.method==='GET'&&pathname==='/health')return send(200,{status:'ok',mode:'mock'});
      if(req.method==='GET'&&pathname==='/demo/users')return send(200,users);
      if(req.method==='POST'&&pathname==='/demo/token'){const b=await body(req);const u=users.find(u=>u.userId===b.userId);if(!u)fail(400,'USUARIO_DEMO_INVALIDO','Seleccione una de las seis identidades ficticias.');return send(200,{accessToken:tokenFor(u),tokenType:'Bearer',expiresIn:3600,userId:u.userId,role:u.role});}
      if(req.method==='GET'&&pathname==='/openapi.json'){const f=path.join(root,'contracts','openapi.json');if(!fs.existsSync(f))fail(503,'CONTRATO_NO_DISPONIBLE','Contrato todavía no generado.');return send(200,JSON.parse(fs.readFileSync(f,'utf8')));}
      if(req.method==='GET'&&(pathname==='/swagger'||pathname.startsWith('/swagger/'))){const asset=pathname==='/swagger'?'index.html':pathname.slice('/swagger/'.length);if(!['index.html','swagger-ui.css','swagger-ui-bundle.js'].includes(asset))fail(404,'NO_ENCONTRADO','Recurso inexistente.');const file=path.join(root,'contracts','swagger',asset);res.writeHead(200,{'Content-Type':asset.endsWith('.html')?'text/html; charset=utf-8':asset.endsWith('.css')?'text/css; charset=utf-8':'text/javascript; charset=utf-8'});res.end(fs.readFileSync(file));return;}
      if(req.method==='GET'&&(pathname==='/docs'||pathname.startsWith('/docs/'))){const f=path.join(root,'contracts','docs','index.html');if(!fs.existsSync(f))fail(503,'DOCS_NO_DISPONIBLES','Documentación todavía no generada.');res.writeHead(200,{'Content-Type':'text/html; charset=utf-8'});res.end(fs.readFileSync(f));return;}
      if(!pathname.startsWith('/api/v1/socios')){
        if(req.method==='GET'&&fs.existsSync(staticDirectory)){
          const relative=decodeURIComponent(pathname).replace(/^\//,'');let f=path.resolve(staticDirectory,relative||'index.html');
          if(!f.startsWith(path.resolve(staticDirectory)+path.sep)&&f!==path.join(staticDirectory,'index.html'))fail(404,'NO_ENCONTRADO','Recurso inexistente.');
          if(!fs.existsSync(f)||!fs.statSync(f).isFile())f=path.join(staticDirectory,'index.html');
          const mime={'.html':'text/html','.js':'text/javascript','.css':'text/css','.json':'application/json','.webmanifest':'application/manifest+json','.svg':'image/svg+xml','.png':'image/png'}[path.extname(f)]??'application/octet-stream';res.writeHead(200,{'Content-Type':mime});res.end(fs.readFileSync(f));return;
        }
        fail(404,'NO_ENCONTRADO','Recurso inexistente.');
      }
      const p=readToken(req);const r=pathname.slice('/api/v1/socios'.length)||'/';
      if(req.method==='POST'&&r==='/facturas'){admin(p);fail(501,'FACTURACION_PENDIENTE','D07 pendiente: emisión definitiva no habilitada.');}
      const b=['POST','PATCH'].includes(req.method)?await body(req):null;
      if(req.method==='GET') {
        if(r==='/miembros'){admin(p);let items=state.miembros;const q=url.searchParams.get('search')?.trim().toLowerCase();if(q&&q.length>160)fail(400,'DATOS_INVALIDOS','La búsqueda admite hasta 160 caracteres.');if(q)items=items.filter(m=>`${m.socioId} ${m.userId}`.toLowerCase().includes(q));const e=url.searchParams.get('estado');if(e){if(!['activo','baja'].includes(e))fail(400,'ESTADO_INVALIDO','Estado inválido.');items=items.filter(m=>m.estado===e);}return send(200,page(items,url.searchParams));}
        if(r.startsWith('/miembros/')){const m=state.miembros.find(m=>m.socioId===r.split('/')[2]);if(!m||p.role!=='club_admin'&&m.userId!==p.sub)fail(404,'NO_ENCONTRADO','Socio inexistente o no visible.');if(p.role!=='club_admin')personal(p);return send(200,m);}
        if(r==='/cuotas'){admin(p);return send(200,page(state.cuotas,url.searchParams));}
        if(r==='/asignaciones'||r==='/pagos'){admin(p);let items=r==='/asignaciones'?state.asignaciones.map(a=>assignment(state,a)):state.pagos;const s=url.searchParams.get('socioId');if(s)items=items.filter(a=>a.socioId===s);return send(200,page(items,url.searchParams));}
        if(r==='/auditoria'){admin(p);return send(200,page([...state.auditoria].reverse(),url.searchParams));}
        if(r==='/integration/events'){admin(p);return send(200,page(state.events,url.searchParams));}
        if(r==='/mi'||r.startsWith('/mi/')){
          const m=myMember(p),as=state.asignaciones.filter(a=>a.socioId===m.socioId).map(a=>assignment(state,a));
          if(r==='/mi')return send(200,m);
          if(r==='/mi/cuotas')return send(200,as);
          if(r==='/mi/pagos')return send(200,state.pagos.filter(a=>a.socioId===m.socioId));
          if(r==='/mi/carnet')return send(200,{socioId:m.socioId,userId:m.userId,estado:m.estado,fechaAlta:m.fechaAlta,validoHasta:null,provisional:true});
          if(r==='/mi/beneficios'||r==='/mi/facturas')return send(200,[]);
          if(r==='/mi/resumen'){const ps=as.filter(a=>a.estado==='pendiente');return send(200,{socioId:m.socioId,pendientes:ps.length,importePendienteCentimos:ps.reduce((a,b)=>a+b.importeCentimos,0),moneda:'EUR',proximoVencimiento:ps.map(a=>a.vencimiento).sort()[0]??null});}
        }
      }
      if(req.method==='PATCH'&&r.startsWith('/miembros/')) {
        admin(p);const next=structuredClone(state);const m=next.miembros.find(m=>m.socioId===r.split('/')[2]);if(!m)fail(404,'NO_ENCONTRADO','Socio inexistente.');
        if(!['activo','baja'].includes(b.estado)||!Number.isSafeInteger(b.version))fail(400,'DATOS_INVALIDOS','Se requiere estado válido y version entera.');
        if(m.version!==b.version)fail(409,'VERSION_CONFLICTO','La ficha ha cambiado; recargue antes de editar.');
        if(m.estado==='baja'&&b.estado==='activo')fail(409,'REACTIVACION_PENDIENTE','Reactivación pendiente de acuerdo.');
        if(m.estado!==b.estado){if(next.asignaciones.some(a=>a.socioId===m.socioId&&assignment(next,a).estado==='pendiente'))fail(409,'BAJA_CON_DEUDA','La propuesta demo no permite baja con cuotas pendientes.');m.estado=b.estado;m.fechaBaja=new Date().toISOString().slice(0,10);m.version++;trace(next,p,'socio.baja',m.socioId);commit(next);}
        return send(200,m);
      }
      if(req.method==='POST'){
        admin(p);
        if(r==='/facturas')fail(501,'FACTURACION_PENDIENTE','D07 pendiente: emisión definitiva no habilitada.');
        if(r==='/integration/preview-vencimientos'){date(b.fecha,'fecha');const items=state.asignaciones.map(a=>assignment(state,a)).filter(a=>a.estado==='pendiente'&&a.vencimiento<=b.fecha&&state.miembros.find(m=>m.socioId===a.socioId)?.estado==='activo').map(a=>({eventId:`cuota-vence-${a.asignacionId}`,userId:state.miembros.find(m=>m.socioId===a.socioId).userId,fecha:`${a.vencimiento}T00:00:00+00:00`}));return send(200,{items,preview:true});}
        if(['/miembros','/cuotas','/asignaciones','/pagos'].includes(r)){
          const key=req.headers['idempotency-key'];if(typeof key!=='string'||!key.trim()||key.length>128)fail(400,'IDEMPOTENCY_KEY_REQUERIDA','Se requiere Idempotency-Key de 1 a 128 caracteres.');
          const storageKey=JSON.stringify([p.sub,key]);const fingerprint=crypto.createHash('sha256').update(`${req.method} ${pathname} ${stable(b)}`).digest('hex');const previous=state.idempotencia[storageKey];
          if(previous){if(previous.fingerprint!==fingerprint)fail(409,'IDEMPOTENCIA_CONFLICTO','La clave ya identifica otra operación o contenido.');return send(previous.status,previous.body,{'Idempotency-Replayed':'true'});}
          const next=structuredClone(state);let result;
          if(r==='/miembros'){const id=text(b.userId,'userId',128);if(!users.some(u=>u.userId===id))fail(400,'IDENTIDAD_NO_EXISTE','La identidad no existe en el directorio ficticio.');if(next.miembros.some(m=>m.userId===id))fail(409,'SOCIO_DUPLICADO','La identidad ya tiene ficha.');result={socioId:crypto.randomUUID(),userId:id,estado:'activo',fechaAlta:new Date().toISOString().slice(0,10),fechaBaja:null,version:1};next.miembros.push(result);trace(next,p,'socio.alta',result.socioId);}
          if(r==='/cuotas'){result={cuotaId:crypto.randomUUID(),concepto:text(b.concepto,'concepto'),importeCentimos:money(b.importeCentimos),moneda:b.moneda,periodo:text(b.periodo,'periodo',64),vencimiento:date(b.vencimiento,'vencimiento')};if(b.moneda!=='EUR')fail(400,'MONEDA_NO_SOPORTADA','El incremento demo solo admite EUR.');next.cuotas.push(result);trace(next,p,'cuota.creada',result.cuotaId);}
          if(r==='/asignaciones'){const m=next.miembros.find(m=>m.socioId===b.socioId),c=next.cuotas.find(c=>c.cuotaId===b.cuotaId);if(!m||!c)fail(404,'NO_ENCONTRADO','Socio o cuota inexistente.');if(m.estado!=='activo')fail(409,'SOCIO_INACTIVO','Solo se asignan cuotas a socios activos.');if(next.asignaciones.some(a=>a.socioId===m.socioId&&a.cuotaId===c.cuotaId))fail(409,'ASIGNACION_DUPLICADA','La cuota ya está asignada.');const a={asignacionId:crypto.randomUUID(),socioId:m.socioId,cuotaId:c.cuotaId};next.asignaciones.push(a);result=assignment(next,a);trace(next,p,'cuota.asignada',a.asignacionId);}
          if(r==='/pagos'){const a=next.asignaciones.find(a=>a.asignacionId===b.asignacionId);if(!a)fail(404,'NO_ENCONTRADO','Asignación inexistente.');const v=assignment(next,a);if(v.estado==='pagada')fail(409,'CUOTA_YA_PAGADA','La obligación ya tiene un pago registrado.');money(b.importeCentimos);if(b.importeCentimos!==v.importeCentimos)fail(422,'PAGO_NO_INTEGRO','Pagos parciales y excesos pendientes de definición; use el importe íntegro.');result={pagoId:crypto.randomUUID(),asignacionId:a.asignacionId,socioId:a.socioId,importeCentimos:b.importeCentimos,moneda:v.moneda,fecha:instant(b.fecha),concepto:text(b.concepto,'concepto'),registradoPor:p.sub};next.pagos.push(result);trace(next,p,'pago.registrado',result.pagoId);}
          next.idempotencia[storageKey]={fingerprint,status:201,body:result};commit(next);return send(201,result);
        }
      }
      fail(404,'NO_ENCONTRADO','Ruta u operación inexistente.');
    }catch(e){if(!res.headersSent)problem(e);else res.end();}
  });
  return {server,getState:()=>structuredClone(state)};
}

if(process.argv[1]&&path.resolve(process.argv[1])===fileURLToPath(import.meta.url)){
  if(process.env.NODE_ENV==='production')throw Error('El mock no se permite en producción.');
  const {server}=createMockServer({storePath:process.env.G3_STORE??path.join(root,'.local','mock-store.json')});
  const port=Number(process.env.PORT??5083);server.listen(port,'127.0.0.1',()=>console.log(`G3 MOCK (datos ficticios): http://localhost:${port}\nContrato: http://localhost:${port}/openapi.json\nReferencia: http://localhost:${port}/docs`));
}
