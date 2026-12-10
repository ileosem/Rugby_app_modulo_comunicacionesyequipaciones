export type RoleCode =
  | 'club_admin'
  | 'communications_staff'
  | 'coach'
  | 'player'
  | 'tutor'
  | 'kit_staff';
export type DemoProfile = 'public' | RoleCode;

export type NoticiaCategoria = 'general' | 'base' | 'senior';
export type NoticiaTipo = 'noticia' | 'jornada_puertas_abiertas' | 'acto_institucional';

export interface NoticiaCta {
  texto: string;
  url: string;
  externo: boolean;
}

export interface Noticia {
  id: string;
  titulo: string;
  resumen: string;
  contenido: string;
  categoria: NoticiaCategoria;
  tipo: NoticiaTipo;
  imagenUrl: string | null;
  cta: NoticiaCta | null;
  publicada: boolean;
  fechaPublicacion: string;
  fechaActualizacion: string;
}

export interface CrearNoticiaRequest {
  titulo: string;
  resumen: string;
  contenido: string;
  categoria: NoticiaCategoria;
  tipo: NoticiaTipo;
  imagenUrl: string | null;
  cta: NoticiaCta | null;
  publicada: boolean;
}

export type SolicitudInteres = 'general' | 'base' | 'senior' | 'otro';
export type SolicitudEstado = 'recibida' | 'en_seguimiento' | 'cerrada';

export interface SolicitudContacto {
  id: string;
  nombreContacto: string;
  email: string | null;
  telefono: string | null;
  interes: SolicitudInteres | null;
  mensaje?: string | null;
  aceptaAvisoPrivacidad: boolean;
  estado: SolicitudEstado;
  creadaEn: string;
  actualizadaPorUserId: string | null;
  actualizadaEn: string | null;
}

export interface CrearSolicitudContactoRequest {
  nombreContacto: string;
  email: string | null;
  telefono: string | null;
  interes: SolicitudInteres | null;
  aceptaAvisoPrivacidad: boolean;
}

export interface CrearSolicitudContactoResponse {
  id: string;
  estado: SolicitudEstado;
  creadaEn: string;
  mensaje?: string;
}

export type AvisoPrioridad = 'informativa' | 'importante' | 'urgente';
export type AvisoTipo = 'general' | 'cambio_campo' | 'actividad' | 'material' | 'cuota_vence';
export type AvisoOrigen = 'manual' | 'fuente_conselleria' | 'evento_g2' | 'evento_g3';
export type AvisoEstado = 'activo' | 'archivado';

export interface Aviso {
  id: string;
  titulo: string;
  mensaje: string;
  prioridad: AvisoPrioridad;
  tipo: AvisoTipo;
  origen: AvisoOrigen;
  estado: AvisoEstado;
  creadoEn: string;
  expiraEn: string | null;
}

export interface CrearAvisoRequest {
  titulo: string;
  mensaje: string;
  prioridad: AvisoPrioridad;
  tipo: AvisoTipo;
  rolesDestino?: string[];
  userIdsDestino?: string[];
  ambitosDestino?: string[];
  expiraEn?: string | null;
}

export type EquipacionPrenda = 'camiseta' | 'pantalon' | 'chandal' | 'sudadera' | 'otra';
export type EquipacionEstado =
  | 'pendiente'
  | 'asignada'
  | 'pendiente_devolucion'
  | 'pendiente_lavar'
  | 'en_lavado'
  | 'limpia_lista'
  | 'incidencia'
  | 'baja';

export interface Equipacion {
  id: string;
  userId: string | null;
  prenda: EquipacionPrenda;
  talla: string;
  numero: string | null;
  reutilizable: boolean;
  estado: EquipacionEstado;
  asignadaEn: string | null;
  devueltaEn: string | null;
  limpiezaEn: string | null;
  actualizadaPorUserId: string | null;
  actualizadaEn: string;
}

export interface ActualizarEstadoEquipacionRequest {
  estado: EquipacionEstado;
  userId?: string | null;
}

export interface CrearEquipacionRequest {
  prenda: EquipacionPrenda;
  talla: string;
  numero?: string | null;
  reutilizable: boolean;
  userId?: string | null;
}

export interface SolicitarEquipacionRequest {
  prenda: EquipacionPrenda;
  talla: string;
  motivo?: string;
  userId: string;
}

export const DEMO_CLUB_PLAYERS: Array<{ userId: string; nombre: string; equipo: string }> = [
  { userId: 'usr_player_01', nombre: 'Marcos Ibáñez', equipo: 'Rugby 7 · Senior · Equipo A' },
  { userId: 'usr_player_02', nombre: 'Hugo Pons', equipo: 'Rugby 7 · Juvenil · Equipo A' },
  { userId: 'usr_player_03', nombre: 'Iván Soler', equipo: 'Rugby 15 · Senior · Equipo A' },
  { userId: 'usr_player_04', nombre: 'Irene Sala', equipo: 'Rugby 7 · Senior · Equipo A' }
];

export type HistorialEquipacionAccion =
  | 'creada'
  | 'asignada'
  | 'devolucion_pendiente'
  | 'devuelta'
  | 'lavado_pendiente'
  | 'lavado_iniciado'
  | 'limpia_lista'
  | 'incidencia'
  | 'baja';

export interface HistorialEquipacion {
  id: string;
  equipacionId: string;
  accion: HistorialEquipacionAccion;
  userId: string | null;
  actorUserId: string;
  estadoAnterior: EquipacionEstado | null;
  estadoNuevo: EquipacionEstado;
  creadaEn: string;
}

export interface BloqueInicioEquipacionDto {
  userId: string;
  totalPrendasAsignadas: number;
  incidenciasAbiertas: number;
}

export type IncidenciaTipo = 'rotura' | 'desperfecto' | 'perdida' | 'talla_incorrecta' | 'otro';
export type IncidenciaPrioridad = 'normal' | 'urgente';
export type IncidenciaEstado = 'abierta' | 'en_revision' | 'resuelta' | 'rechazada';

export interface IncidenciaMaterial {
  id: string;
  equipacionId: string;
  userIdReportante: string;
  userIdDeportista: string;
  tipo: IncidenciaTipo;
  descripcion: string;
  prioridad: IncidenciaPrioridad;
  estado: IncidenciaEstado;
  creadaEn: string;
  resueltaEn: string | null;
}

export interface CrearIncidenciaRequest {
  equipacionId: string;
  userIdDeportista: string;
  tipo: IncidenciaTipo;
  descripcion: string;
  prioridad: IncidenciaPrioridad;
}

export interface PaginatedResponse<T> {
  items: T[];
  page: number;
  limit: number;
  total: number;
}

export interface ProblemDetailsG4 {
  type?: string;
  title: string;
  status: number;
  detail?: string;
  instance?: string;
  code: string;
  traceId: string;
  campos?: string[];
}

export class ApiProblemError extends Error {
  readonly status: number;
  readonly code: string;
  readonly title: string;
  readonly detail: string;
  readonly traceId: string;
  readonly campos: string[];

  constructor(problem: ProblemDetailsG4) {
    super(problem.detail ?? problem.title);
    this.name = 'ApiProblemError';
    this.status = problem.status;
    this.code = problem.code;
    this.title = problem.title;
    this.detail = problem.detail ?? problem.title;
    this.traceId = problem.traceId;
    this.campos = problem.campos ?? [];
  }
}

export const ALL_EQUIPACION_ESTADOS: EquipacionEstado[] = [
  'pendiente',
  'asignada',
  'pendiente_devolucion',
  'pendiente_lavar',
  'en_lavado',
  'limpia_lista',
  'incidencia',
  'baja'
];

export const WASH_AND_RETURN_ESTADOS: ReadonlySet<EquipacionEstado> = new Set([
  'pendiente_devolucion',
  'pendiente_lavar',
  'en_lavado',
  'limpia_lista'
]);

export function getAllowedEquipmentTransitions(item: Pick<Equipacion, 'estado' | 'reutilizable'>): EquipacionEstado[] {
  if (item.estado === 'baja') {
    return [];
  }

  if (!item.reutilizable) {
    switch (item.estado) {
      case 'pendiente':
        return ['asignada', 'incidencia', 'baja'];
      case 'asignada':
        return ['incidencia', 'baja'];
      case 'incidencia':
        return ['pendiente', 'asignada', 'baja'];
      default:
        return ['incidencia', 'baja'];
    }
  }

  switch (item.estado) {
    case 'pendiente':
      return ['asignada', 'limpia_lista', 'incidencia', 'baja'];
    case 'limpia_lista':
      return ['asignada', 'incidencia', 'baja'];
    case 'asignada':
      return ['pendiente_devolucion', 'incidencia', 'baja'];
    case 'pendiente_devolucion':
      return ['pendiente_lavar', 'incidencia', 'baja'];
    case 'pendiente_lavar':
      return ['en_lavado', 'incidencia', 'baja'];
    case 'en_lavado':
      return ['limpia_lista', 'incidencia', 'baja'];
    case 'incidencia':
      return ['pendiente_lavar', 'limpia_lista', 'asignada', 'baja'];
    default:
      return [];
  }
}

export function getAllowedIncidentTransitions(estado: IncidenciaEstado): IncidenciaEstado[] {
  switch (estado) {
    case 'abierta':
      return ['en_revision', 'resuelta', 'rechazada'];
    case 'en_revision':
      return ['resuelta', 'rechazada'];
    case 'resuelta':
    case 'rechazada':
      return [];
  }
}

const DEMO_PROFILE_USER_IDS: Record<DemoProfile, string | null> = {
  public: null,
  player: 'usr_player_01',
  tutor: 'usr_tutor_01',
  coach: 'usr_coach_01',
  kit_staff: 'usr_kit_01',
  communications_staff: 'usr_comm_01',
  club_admin: 'usr_admin_01'
};

export function getDemoUserId(profile: DemoProfile): string | null {
  return DEMO_PROFILE_USER_IDS[profile];
}

export function getDemoVisibleUserIds(profile: DemoProfile): string[] {
  switch (profile) {
    case 'player':
      return ['usr_player_01'];
    case 'tutor':
      return ['usr_tutor_01', 'usr_player_02'];
    case 'coach':
      return ['usr_player_01', 'usr_player_02', 'usr_coach_01'];
    case 'kit_staff':
    case 'club_admin':
    case 'communications_staff':
      return [];
    default:
      return [];
  }
}

const API_BASE_URL =
  (import.meta.env.VITE_API_BASE_URL as string | undefined) ?? '/api/v1';

// Los mocks solo existen en desarrollo/pruebas; nunca como fallback en producción.
export const AVISOS_SYNC_EVENT = 'g4:avisos-sync';

function getReadStorageKey(profileKey: string): string {
  return `g4_read_avisos_${profileKey || 'default'}`;
}

export function getReadAvisoIds(profileKey = 'default'): string[] {
  if (typeof window === 'undefined') return [];
  try {
    const raw = window.sessionStorage.getItem(getReadStorageKey(profileKey));
    if (!raw) return [];
    const parsed = JSON.parse(raw);
    return Array.isArray(parsed) ? parsed.filter((x): x is string => typeof x === 'string') : [];
  } catch {
    return [];
  }
}

export function notifyAvisosSync(): void {
  if (typeof window !== 'undefined') {
    window.dispatchEvent(new CustomEvent(AVISOS_SYNC_EVENT));
  }
}

export function markAvisoReadLocal(id: string, profileKey = 'default'): string[] {
  const current = new Set(getReadAvisoIds(profileKey));
  current.add(id);
  const next = Array.from(current);
  if (typeof window !== 'undefined') {
    try {
      window.sessionStorage.setItem(getReadStorageKey(profileKey), JSON.stringify(next));
    } catch {
      // Ignorar si sessionStorage no está disponible
    }
    notifyAvisosSync();
  }
  return next;
}

const USE_MOCKS =
  (import.meta.env.VITE_USE_MOCKS as string | undefined) === 'true' ||
  (!import.meta.env.PROD &&
    (import.meta.env.VITE_USE_MOCKS as string | undefined) !== 'false');

let activeToken: string | null = null;

export function setAuthToken(token: string | null): void {
  activeToken = token;
}

function createCorrelationId(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  return `g4-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

// Fixtures fieles a specs/001-comunicacion-equipaciones/ (solo desarrollo/pruebas, sin datos reales)
const mockNoticias: Noticia[] = [
  {
    id: 'not-001',
    titulo: 'Jornada de puertas abiertas',
    resumen:
      'Ven a conocer el club en Quatre Carreres: entrenamientos abiertos, juegos por edades y charla informativa para nuevas familias.',
    contenido:
      'Actividad abierta para nuevas familias y personas interesadas en probar el rugby en el campo de Quatre Carreres. Contaremos con entrenadores titulados y juegos adaptados por edades.',
    categoria: 'general',
    tipo: 'jornada_puertas_abiertas',
    imagenUrl: '/images/noticias/puertas-abiertas.jpg',
    cta: { texto: 'Quiero unirme', url: '/quiero-unirme', externo: false },
    publicada: true,
    fechaPublicacion: '2026-11-23T09:00:00+01:00',
    fechaActualizacion: '2026-11-23T09:00:00+01:00'
  },
  {
    id: 'not-002',
    titulo: 'Torneo escuela base',
    resumen:
      'Convivencia sub-12 en Quatre Carreres con escuelas invitadas de toda la Comunitat Valenciana y tercer tiempo para familias.',
    contenido:
      'Jornada de mañana para categorías base con equipos invitados de la Comunitat Valenciana y tercer tiempo para familias.',
    categoria: 'base',
    tipo: 'noticia',
    imagenUrl: '/images/noticias/escuela-base.jpg',
    cta: null,
    publicada: true,
    fechaPublicacion: '2026-11-24T10:00:00+01:00',
    fechaActualizacion: '2026-11-24T10:00:00+01:00'
  },
  {
    id: 'not-003',
    titulo: 'Inicio liga senior',
    resumen:
      'El primer equipo debuta en casa este sábado a las 17:00. Ven con los colores del club a animar en el campo principal.',
    contenido:
      'El equipo senior debuta el sábado a las 17:00 en el campo principal. Animamos a toda la afición a acercarse con los colores del club.',
    categoria: 'senior',
    tipo: 'noticia',
    imagenUrl: '/images/noticias/liga-senior.jpg',
    cta: null,
    publicada: true,
    fechaPublicacion: '2026-11-25T11:00:00+01:00',
    fechaActualizacion: '2026-11-25T11:00:00+01:00'
  },
  {
    id: 'not-004',
    titulo: 'Acto institucional de presentación de temporada',
    resumen:
      'Celebramos la foto oficial de temporada y la presentación de proyectos deportivos para todas las categorías del club.',
    contenido:
      'El domingo celebramos la foto oficial de temporada y la presentación de proyectos deportivos para todas las categorías.',
    categoria: 'general',
    tipo: 'acto_institucional',
    imagenUrl: '/images/noticias/acto-club.jpg',
    cta: { texto: 'Quiero unirme', url: '/quiero-unirme', externo: false },
    publicada: true,
    fechaPublicacion: '2026-11-26T12:00:00+01:00',
    fechaActualizacion: '2026-11-26T12:00:00+01:00'
  },
  {
    id: 'not-borrador-001',
    titulo: 'Borrador interno de pretemporada',
    resumen: 'Pendiente de revisión.',
    contenido: 'Contenido aún no publicado para visitantes.',
    categoria: 'general',
    tipo: 'noticia',
    imagenUrl: null,
    cta: null,
    publicada: false,
    fechaPublicacion: '2026-11-27T08:00:00+01:00',
    fechaActualizacion: '2026-11-27T08:00:00+01:00'
  }
];

const mockSolicitudes: SolicitudContacto[] = [
  {
    id: 'sol-001',
    nombreContacto: 'Ana Pérez (ficticio)',
    email: 'ana.ficticia@example.org',
    telefono: null,
    interes: 'base',
    mensaje: 'Hola, mi hijo tiene 11 años y nos gustaría probar un entrenamiento de escuela base este sábado.',
    aceptaAvisoPrivacidad: true,
    estado: 'recibida',
    creadaEn: '2026-11-30T10:00:00+01:00',
    actualizadaPorUserId: null,
    actualizadaEn: null
  },
  {
    id: 'sol-002',
    nombreContacto: 'Carlos López (ficticio)',
    email: null,
    telefono: '+34 600 000 002',
    interes: 'senior',
    mensaje: 'Buenas tardes, he jugado antes de tres cuartos y quiero informarme sobre horarios del equipo senior.',
    aceptaAvisoPrivacidad: true,
    estado: 'en_seguimiento',
    creadaEn: '2026-11-29T09:00:00+01:00',
    actualizadaPorUserId: 'usr_admin_01',
    actualizadaEn: '2026-11-29T12:00:00+01:00'
  }
];

const mockAvisos: Aviso[] = [
  {
    id: 'avi-001',
    titulo: 'Cambio urgente de campo',
    mensaje: 'El entrenamiento de hoy pasa al Campo 2 a las 19:00 por aviso de lluvia.',
    prioridad: 'urgente',
    tipo: 'cambio_campo',
    origen: 'manual',
    estado: 'activo',
    creadoEn: '2026-12-01T10:00:00+01:00',
    expiraEn: '2027-12-31T21:00:00+01:00'
  },
  {
    id: 'avi-002',
    titulo: 'Cambio en actividad deportiva',
    mensaje: 'El partido amistoso del sábado se adelanta a las 10:30 en el campo principal.',
    prioridad: 'importante',
    tipo: 'actividad',
    origen: 'evento_g2',
    estado: 'activo',
    creadoEn: '2026-12-01T09:15:00+01:00',
    expiraEn: null
  },
  {
    id: 'avi-003',
    titulo: 'Recordatorio de vencimiento de cuota',
    mensaje: 'Tu próxima cuota trimestral vence el 15 de diciembre.',
    prioridad: 'informativa',
    tipo: 'cuota_vence',
    origen: 'evento_g3',
    estado: 'activo',
    creadoEn: '2026-11-30T18:00:00+01:00',
    expiraEn: null
  },
  {
    id: 'avi-004-caducado',
    titulo: 'Alerta meteorológica finalizada',
    mensaje: 'Se reanudan los entrenamientos con normalidad tras finalizar el aviso de viento.',
    prioridad: 'urgente',
    tipo: 'cambio_campo',
    origen: 'manual',
    estado: 'activo',
    creadoEn: '2026-11-25T08:00:00+01:00',
    expiraEn: '2026-11-25T20:00:00+01:00'
  }
];

const mockEquipaciones: Equipacion[] = [
  {
    id: 'eq-001',
    userId: 'usr_player_01',
    prenda: 'camiseta',
    talla: 'M',
    numero: '10',
    reutilizable: true,
    estado: 'asignada',
    asignadaEn: '2026-09-01T10:00:00+02:00',
    devueltaEn: null,
    limpiezaEn: '2026-08-29T18:00:00+02:00',
    actualizadaPorUserId: 'usr_kit_01',
    actualizadaEn: '2026-09-01T10:00:00+02:00'
  },
  {
    id: 'eq-002',
    userId: 'usr_player_01',
    prenda: 'sudadera',
    talla: 'M',
    numero: null,
    reutilizable: false,
    estado: 'pendiente',
    asignadaEn: null,
    devueltaEn: null,
    limpiezaEn: null,
    actualizadaPorUserId: 'usr_kit_01',
    actualizadaEn: '2026-11-15T11:30:00+01:00'
  },
  {
    id: 'eq-003',
    userId: 'usr_player_02',
    prenda: 'camiseta',
    talla: 'S',
    numero: '7',
    reutilizable: true,
    estado: 'pendiente_devolucion',
    asignadaEn: '2026-09-05T17:00:00+02:00',
    devueltaEn: null,
    limpiezaEn: '2026-09-01T12:00:00+02:00',
    actualizadaPorUserId: 'usr_kit_01',
    actualizadaEn: '2026-11-28T19:00:00+01:00'
  },
  {
    id: 'eq-004',
    userId: null,
    prenda: 'pantalon',
    talla: 'L',
    numero: '15',
    reutilizable: true,
    estado: 'en_lavado',
    asignadaEn: null,
    devueltaEn: '2026-11-27T20:00:00+01:00',
    limpiezaEn: null,
    actualizadaPorUserId: 'usr_kit_01',
    actualizadaEn: '2026-11-28T09:00:00+01:00'
  },
  {
    id: 'eq-005',
    userId: null,
    prenda: 'camiseta',
    talla: 'L',
    numero: '4',
    reutilizable: true,
    estado: 'limpia_lista',
    asignadaEn: null,
    devueltaEn: '2026-11-20T19:00:00+01:00',
    limpiezaEn: '2026-11-22T12:00:00+01:00',
    actualizadaPorUserId: 'usr_kit_01',
    actualizadaEn: '2026-11-22T12:00:00+01:00'
  },
  {
    id: 'eq-006',
    userId: 'usr_player_02',
    prenda: 'chandal',
    talla: 'S',
    numero: null,
    reutilizable: false,
    estado: 'asignada',
    asignadaEn: '2026-10-01T10:00:00+02:00',
    devueltaEn: null,
    limpiezaEn: null,
    actualizadaPorUserId: 'usr_kit_01',
    actualizadaEn: '2026-10-01T10:00:00+02:00'
  }
];

const mockHistorialEquipaciones: HistorialEquipacion[] = [
  {
    id: 'hist-001',
    equipacionId: 'eq-001',
    accion: 'asignada',
    userId: 'usr_player_01',
    actorUserId: 'usr_kit_01',
    estadoAnterior: 'limpia_lista',
    estadoNuevo: 'asignada',
    creadaEn: '2026-09-01T10:00:00+02:00'
  }
];

const mockIncidencias: IncidenciaMaterial[] = [
  {
    id: 'inc-001',
    equipacionId: 'eq-001',
    userIdReportante: 'usr_player_01',
    userIdDeportista: 'usr_player_01',
    tipo: 'rotura',
    descripcion: 'La costura de la manga derecha se ha descosido durante el último partido.',
    prioridad: 'urgente',
    estado: 'abierta',
    creadaEn: '2026-11-29T18:30:00+01:00',
    resueltaEn: null
  },
  {
    id: 'inc-002',
    equipacionId: 'eq-006',
    userIdReportante: 'usr_tutor_01',
    userIdDeportista: 'usr_player_02',
    tipo: 'talla_incorrecta',
    descripcion: 'La talla S del chándal queda justa en los hombros; necesitaría talla M.',
    prioridad: 'normal',
    estado: 'en_revision',
    creadaEn: '2026-11-26T17:15:00+01:00',
    resueltaEn: null
  },
  {
    id: 'inc-003',
    equipacionId: 'eq-005',
    userIdReportante: 'usr_coach_01',
    userIdDeportista: 'usr_player_01',
    tipo: 'desperfecto',
    descripcion: 'Dorsal ligeramente despegado tras lavado.',
    prioridad: 'normal',
    estado: 'resuelta',
    creadaEn: '2026-11-18T11:00:00+01:00',
    resueltaEn: '2026-11-21T16:40:00+01:00'
  }
];

function estadoToHistorialAccion(estado: EquipacionEstado): HistorialEquipacionAccion {
  switch (estado) {
    case 'asignada':
      return 'asignada';
    case 'pendiente_devolucion':
      return 'devolucion_pendiente';
    case 'pendiente_lavar':
      return 'lavado_pendiente';
    case 'en_lavado':
      return 'lavado_iniciado';
    case 'limpia_lista':
      return 'limpia_lista';
    case 'incidencia':
      return 'incidencia';
    case 'baja':
      return 'baja';
    default:
      return 'creada';
  }
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers);
  headers.set('Accept', 'application/json, application/problem+json');
  headers.set('X-Correlation-ID', createCorrelationId());

  if (init.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }
  if (activeToken && !headers.has('Authorization')) {
    headers.set('Authorization', `Bearer ${activeToken}`);
  }

  let response: Response;
  try {
    response = await fetch(`${API_BASE_URL}${path}`, { ...init, headers });
  } catch {
    throw new ApiProblemError({
      title: 'Dependencia no disponible',
      status: 503,
      detail: 'No se pudo conectar con el servidor de Comunicaciones y Equipaciones.',
      code: 'g4.dependency.unavailable',
      traceId: headers.get('X-Correlation-ID') ?? 'g4-network',
      campos: []
    });
  }

  if (!response.ok) {
    let problem: ProblemDetailsG4 | null = null;
    try {
      const parsed = (await response.json()) as Partial<ProblemDetailsG4>;
      if (parsed && typeof parsed.code === 'string') {
        problem = {
          type: parsed.type,
          title: parsed.title ?? 'Error en la solicitud',
          status: parsed.status ?? response.status,
          detail: parsed.detail,
          instance: parsed.instance,
          code: parsed.code,
          traceId: parsed.traceId ?? headers.get('X-Correlation-ID') ?? 'g4-unknown',
          campos: Array.isArray(parsed.campos) ? parsed.campos : []
        };
      }
    } catch {
      problem = null;
    }

    throw new ApiProblemError(
      problem ?? {
        title: 'Error en la solicitud',
        status: response.status,
        detail: `La operación devolvió un estado HTTP ${response.status}.`,
        code: statusToCode(response.status),
        traceId: headers.get('X-Correlation-ID') ?? 'g4-http',
        campos: []
      }
    );
  }

  return (await response.json()) as T;
}

function statusToCode(status: number): string {
  switch (status) {
    case 400:
      return 'g4.validation.invalid';
    case 401:
      return 'g4.auth.required';
    case 403:
      return 'g4.permission.denied';
    case 404:
      return 'g4.resource.not_found';
    case 409:
      return 'g4.state.conflict';
    case 422:
      return 'g4.business.invalid';
    default:
      return 'g4.dependency.unavailable';
  }
}

export const apiClient = {
  isMockMode(): boolean {
    return USE_MOCKS;
  },

  async listNoticias(params?: {
    categoria?: NoticiaCategoria;
    page?: number;
    limit?: number;
  }): Promise<PaginatedResponse<Noticia>> {
    const page = params?.page ?? 1;
    const limit = params?.limit ?? 20;

    if (USE_MOCKS) {
      const filtered = mockNoticias.filter(
        (n) => n.publicada && (!params?.categoria || n.categoria === params.categoria)
      );
      const start = (page - 1) * limit;
      return {
        items: filtered.slice(start, start + limit).map((n) => ({ ...n })),
        page,
        limit,
        total: filtered.length
      };
    }

    const query = new URLSearchParams({ page: String(page), limit: String(limit) });
    if (params?.categoria) query.set('categoria', params.categoria);
    return request<PaginatedResponse<Noticia>>(`/comunicacion/noticias?${query.toString()}`);
  },

  async getNoticia(id: string): Promise<Noticia> {
    if (USE_MOCKS) {
      const found = mockNoticias.find((n) => n.id === id && n.publicada);
      if (!found) {
        throw new ApiProblemError({
          type: 'https://valenciarugby.example/errors/g4.resource.not_found',
          title: 'Recurso no encontrado',
          status: 404,
          detail: 'La noticia solicitada no existe o no está publicada.',
          code: 'g4.resource.not_found',
          traceId: '00-g4-mock-404',
          campos: []
        });
      }
      return { ...found };
    }

    return request<Noticia>(`/comunicacion/noticias/${encodeURIComponent(id)}`);
  },

  async createNoticia(payload: CrearNoticiaRequest): Promise<Noticia> {
    if (USE_MOCKS) {
      const nowIso = new Date().toISOString();
      const created: Noticia = {
        id: `not-${Date.now()}`,
        ...payload,
        fechaPublicacion: nowIso,
        fechaActualizacion: nowIso
      };
      mockNoticias.unshift(created);
      return { ...created };
    }

    return request<Noticia>('/comunicacion/noticias', {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  },

  async createSolicitudContacto(
    payload: CrearSolicitudContactoRequest
  ): Promise<CrearSolicitudContactoResponse> {
    if (USE_MOCKS) {
      const campos: string[] = [];
      if (!payload.nombreContacto.trim()) campos.push('nombreContacto');
      const hasEmail = Boolean(payload.email && payload.email.trim());
      const hasTel = Boolean(payload.telefono && payload.telefono.trim());
      if (!hasEmail && !hasTel) {
        campos.push('email', 'telefono');
      }
      if (hasEmail && !/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(payload.email!.trim())) {
        campos.push('email');
      }
      if (hasTel && payload.telefono!.replace(/\D/g, '').length < 9) {
        campos.push('telefono');
      }
      if (!payload.aceptaAvisoPrivacidad) campos.push('aceptaAvisoPrivacidad');

      if (campos.length > 0) {
        throw new ApiProblemError({
          type: 'https://valenciarugby.example/errors/g4.validation.invalid',
          title: 'Validación inválida',
          status: 400,
          detail: 'Revisa los campos obligatorios del formulario antes de enviar.',
          code: 'g4.validation.invalid',
          traceId: '00-g4-mock-400',
          campos: Array.from(new Set(campos))
        });
      }

      const nowIso = new Date().toISOString();
      const created: SolicitudContacto = {
        id: `sol-${Date.now()}`,
        nombreContacto: payload.nombreContacto.trim(),
        email: payload.email?.trim() ? payload.email.trim() : null,
        telefono: payload.telefono?.trim() ? payload.telefono.trim() : null,
        interes: payload.interes,
        aceptaAvisoPrivacidad: payload.aceptaAvisoPrivacidad,
        estado: 'recibida',
        creadaEn: nowIso,
        actualizadaPorUserId: null,
        actualizadaEn: null
      };
      mockSolicitudes.unshift(created);

      return {
        id: created.id,
        estado: created.estado,
        creadaEn: created.creadaEn,
        mensaje: 'Solicitud recibida correctamente. El club se pondrá en contacto contigo.'
      };
    }

    return request<CrearSolicitudContactoResponse>('/comunicacion/solicitudes-contacto', {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  },

  async listSolicitudesContacto(params?: {
    estado?: SolicitudEstado;
    page?: number;
    limit?: number;
  }): Promise<PaginatedResponse<SolicitudContacto>> {
    const page = params?.page ?? 1;
    const limit = params?.limit ?? 20;

    if (USE_MOCKS) {
      const filtered = params?.estado
        ? mockSolicitudes.filter((s) => s.estado === params.estado)
        : mockSolicitudes;
      const start = (page - 1) * limit;
      return {
        items: filtered.slice(start, start + limit).map((s) => ({ ...s })),
        page,
        limit,
        total: filtered.length
      };
    }

    const query = new URLSearchParams({ page: String(page), limit: String(limit) });
    if (params?.estado) query.set('estado', params.estado);
    return request<PaginatedResponse<SolicitudContacto>>(
      `/comunicacion/solicitudes-contacto?${query.toString()}`
    );
  },

  async updateSolicitudContactoEstado(
    id: string,
    estado: 'en_seguimiento' | 'cerrada',
    actorUserId = 'usr_admin_01'
  ): Promise<SolicitudContacto> {
    if (USE_MOCKS) {
      const target = mockSolicitudes.find((s) => s.id === id);
      if (!target) {
        throw new ApiProblemError({
          type: 'https://valenciarugby.example/errors/g4.resource.not_found',
          title: 'Recurso no encontrado',
          status: 404,
          detail: 'La solicitud de contacto no existe.',
          code: 'g4.resource.not_found',
          traceId: '00-g4-mock-404',
          campos: []
        });
      }

      const validTransition =
        (target.estado === 'recibida' && estado === 'en_seguimiento') ||
        (target.estado === 'en_seguimiento' && estado === 'cerrada');
      if (!validTransition) {
        throw new ApiProblemError({
          type: 'https://valenciarugby.example/errors/g4.state.conflict',
          title: 'Conflicto de estado',
          status: 409,
          detail: `No se puede pasar una solicitud de «${target.estado}» a «${estado}».`,
          code: 'g4.state.conflict',
          traceId: '00-g4-mock-409',
          campos: ['estado']
        });
      }

      target.estado = estado;
      target.actualizadaPorUserId = actorUserId;
      target.actualizadaEn = new Date().toISOString();
      return { ...target };
    }

    return request<SolicitudContacto>(
      `/comunicacion/solicitudes-contacto/${encodeURIComponent(id)}/estado`,
      {
        method: 'PATCH',
        body: JSON.stringify({ estado })
      }
    );
  },

  async listAvisos(soloActivos = true, page = 1, limit = 20): Promise<PaginatedResponse<Aviso>> {
    if (USE_MOCKS) {
      const nowMs = Date.now();
      const filtered = soloActivos
        ? mockAvisos.filter((a) => {
            if (a.estado !== 'activo') return false;
            if (!a.expiraEn) return true;
            const exp = Date.parse(a.expiraEn);
            return Number.isNaN(exp) || exp > nowMs;
          })
        : mockAvisos;
      const start = (page - 1) * limit;
      return {
        items: filtered.slice(start, start + limit).map((a) => ({ ...a })),
        page,
        limit,
        total: filtered.length
      };
    }

    const query = new URLSearchParams({
      soloActivos: String(soloActivos),
      page: String(page),
      limit: String(limit)
    });
    return request<PaginatedResponse<Aviso>>(`/comunicacion/avisos?${query.toString()}`);
  },

  async createAviso(payload: CrearAvisoRequest): Promise<Aviso> {
    if (USE_MOCKS) {
      const created: Aviso = {
        id: `avi-${Date.now()}`,
        titulo: payload.titulo,
        mensaje: payload.mensaje,
        prioridad: payload.prioridad,
        tipo: payload.tipo,
        origen: 'manual',
        estado: 'activo',
        creadoEn: new Date().toISOString(),
        expiraEn: payload.expiraEn ?? null
      };
      mockAvisos.unshift(created);
      notifyAvisosSync();
      return { ...created };
    }

    const created = await request<Aviso>('/comunicacion/avisos', {
      method: 'POST',
      body: JSON.stringify(payload)
    });
    notifyAvisosSync();
    return created;
  },

  async listEquipaciones(userId: string): Promise<{ items: Equipacion[] }> {
    if (USE_MOCKS) {
      return {
        items: mockEquipaciones.filter((e) => e.userId === userId).map((e) => ({ ...e }))
      };
    }

    return request<{ items: Equipacion[] }>(`/equipaciones/${encodeURIComponent(userId)}`);
  },

  async listEquipacionesForProfile(profile: DemoProfile): Promise<{ items: Equipacion[] }> {
    if (profile === 'public') {
      throw new ApiProblemError({
        type: 'https://valenciarugby.example/errors/g4.auth.required',
        title: 'Autenticación requerida',
        status: 401,
        detail: 'Necesitas iniciar sesión para consultar equipaciones.',
        code: 'g4.auth.required',
        traceId: '00-g4-mock-401',
        campos: []
      });
    }

    if (USE_MOCKS) {
      if (profile === 'kit_staff' || profile === 'club_admin' || profile === 'communications_staff') {
        return { items: mockEquipaciones.map((e) => ({ ...e })) };
      }
      const allowedUsers = new Set(getDemoVisibleUserIds(profile));
      return {
        items: mockEquipaciones
          .filter((e) => e.userId !== null && allowedUsers.has(e.userId))
          .map((e) => ({ ...e }))
      };
    }

    const demoUserId = getDemoUserId(profile) ?? 'me';
    return this.listEquipaciones(demoUserId);
  },

  async updateEquipacionEstado(
    id: string,
    payload: ActualizarEstadoEquipacionRequest,
    actorUserId = 'usr_kit_01'
  ): Promise<Equipacion> {
    if (USE_MOCKS) {
      const target = mockEquipaciones.find((e) => e.id === id);
      if (!target) {
        throw new ApiProblemError({
          type: 'https://valenciarugby.example/errors/g4.resource.not_found',
          title: 'Recurso no encontrado',
          status: 404,
          detail: 'La unidad de equipación solicitada no existe.',
          code: 'g4.resource.not_found',
          traceId: '00-g4-mock-404',
          campos: []
        });
      }

      if (!target.reutilizable && WASH_AND_RETURN_ESTADOS.has(payload.estado)) {
        throw new ApiProblemError({
          type: 'https://valenciarugby.example/errors/g4.state.conflict',
          title: 'Transición no permitida',
          status: 409,
          detail: 'Las prendas no reutilizables no admiten estados de devolución ni de lavado.',
          code: 'g4.state.conflict',
          traceId: '00-g4-mock-409',
          campos: ['estado']
        });
      }

      const allowed = getAllowedEquipmentTransitions(target);
      if (!allowed.includes(payload.estado)) {
        throw new ApiProblemError({
          type: 'https://valenciarugby.example/errors/g4.state.conflict',
          title: 'Conflicto de estado',
          status: 409,
          detail: `No se puede pasar la unidad de «${target.estado}» a «${payload.estado}».`,
          code: 'g4.state.conflict',
          traceId: '00-g4-mock-409',
          campos: ['estado']
        });
      }

      if (payload.estado === 'asignada') {
        const nextUserId = payload.userId?.trim() ?? target.userId ?? '';
        if (!/^usr_[A-Za-z0-9_-]+$/.test(nextUserId)) {
          throw new ApiProblemError({
            type: 'https://valenciarugby.example/errors/g4.validation.invalid',
            title: 'Validación inválida',
            status: 400,
            detail: 'Para asignar una unidad debes indicar un userId válido con formato usr_....',
            code: 'g4.validation.invalid',
            traceId: '00-g4-mock-400',
            campos: ['userId']
          });
        }
        target.userId = nextUserId;
      }

      const previousState = target.estado;
      const nowIso = new Date().toISOString();
      target.estado = payload.estado;
      target.actualizadaPorUserId = actorUserId;
      target.actualizadaEn = nowIso;

      if (payload.estado === 'asignada') {
        target.asignadaEn = nowIso;
      } else if (payload.estado === 'pendiente_lavar' || payload.estado === 'en_lavado') {
        target.userId = null;
        target.devueltaEn = target.devueltaEn ?? nowIso;
      } else if (payload.estado === 'limpia_lista') {
        target.userId = null;
        target.limpiezaEn = nowIso;
      } else if (payload.estado === 'baja') {
        target.userId = null;
      }

      mockHistorialEquipaciones.unshift({
        id: `hist-${Date.now()}`,
        equipacionId: target.id,
        accion: estadoToHistorialAccion(payload.estado),
        userId: target.userId,
        actorUserId,
        estadoAnterior: previousState,
        estadoNuevo: payload.estado,
        creadaEn: nowIso
      });

      return { ...target };
    }

    return request<Equipacion>(`/equipaciones/${encodeURIComponent(id)}/estado`, {
      method: 'PATCH',
      body: JSON.stringify(payload)
    });
  },

  async createEquipacion(
    payload: CrearEquipacionRequest,
    actorUserId = 'usr_kit_01'
  ): Promise<Equipacion> {
    if (USE_MOCKS) {
      const nowIso = new Date().toISOString();
      const assignedUser = payload.userId?.trim() || null;
      const created: Equipacion = {
        id: `eq-${Date.now()}`,
        userId: assignedUser,
        prenda: payload.prenda,
        talla: payload.talla.trim(),
        numero: payload.numero?.trim() || null,
        reutilizable: payload.reutilizable,
        estado: assignedUser ? 'asignada' : 'pendiente',
        asignadaEn: assignedUser ? nowIso : null,
        devueltaEn: null,
        limpiezaEn: null,
        actualizadaPorUserId: actorUserId,
        actualizadaEn: nowIso
      };
      mockEquipaciones.unshift(created);
      return { ...created };
    }

    return request<Equipacion>('/equipaciones', {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  },

  async deleteEquipacion(id: string): Promise<void> {
    if (USE_MOCKS) {
      const idx = mockEquipaciones.findIndex((e) => e.id === id);
      if (idx !== -1) {
        mockEquipaciones.splice(idx, 1);
      }
      return;
    }

    await request<void>(`/equipaciones/${encodeURIComponent(id)}`, {
      method: 'DELETE'
    });
  },

  async markEquipacionEntregada(id: string, actorUserId = 'usr_player_01'): Promise<Equipacion> {
    if (USE_MOCKS) {
      const target = mockEquipaciones.find((e) => e.id === id);
      if (!target) {
        throw new ApiProblemError({
          type: 'https://valenciarugby.example/errors/g4.resource.not_found',
          title: 'Recurso no encontrado',
          status: 404,
          detail: 'La unidad de equipación solicitada no existe.',
          code: 'g4.resource.not_found',
          traceId: '00-g4-mock-404',
          campos: []
        });
      }
      const nowIso = new Date().toISOString();
      target.estado = target.reutilizable ? 'pendiente_devolucion' : 'pendiente';
      target.devueltaEn = nowIso;
      target.actualizadaPorUserId = actorUserId;
      target.actualizadaEn = nowIso;
      return { ...target };
    }

    return this.updateEquipacionEstado(id, { estado: 'pendiente_devolucion' }, actorUserId);
  },

  async requestNewEquipacion(payload: SolicitarEquipacionRequest): Promise<Equipacion> {
    if (USE_MOCKS) {
      const nowIso = new Date().toISOString();
      const created: Equipacion = {
        id: `eq-sol-${Date.now()}`,
        userId: payload.userId,
        prenda: payload.prenda,
        talla: payload.talla.trim(),
        numero: null,
        reutilizable: true,
        estado: 'pendiente',
        asignadaEn: null,
        devueltaEn: null,
        limpiezaEn: null,
        actualizadaPorUserId: payload.userId,
        actualizadaEn: nowIso
      };
      mockEquipaciones.unshift(created);
      return { ...created };
    }

    return request<Equipacion>('/equipaciones/solicitudes', {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  },

  async listHistorialEquipacion(equipacionId: string): Promise<HistorialEquipacion[]> {
    if (USE_MOCKS) {
      return mockHistorialEquipaciones
        .filter((h) => h.equipacionId === equipacionId)
        .map((h) => ({ ...h }));
    }

    const res = await request<{ items: HistorialEquipacion[] }>(
      `/equipaciones/${encodeURIComponent(equipacionId)}/historial`
    );
    return res.items;
  },

  async listIncidencias(params?: {
    estado?: IncidenciaEstado;
    page?: number;
    limit?: number;
  }): Promise<PaginatedResponse<IncidenciaMaterial>> {
    const page = params?.page ?? 1;
    const limit = params?.limit ?? 20;

    if (USE_MOCKS) {
      const filtered = params?.estado
        ? mockIncidencias.filter((i) => i.estado === params.estado)
        : mockIncidencias;
      const start = (page - 1) * limit;
      return {
        items: filtered.slice(start, start + limit).map((i) => ({ ...i })),
        page,
        limit,
        total: filtered.length
      };
    }

    const query = new URLSearchParams({ page: String(page), limit: String(limit) });
    if (params?.estado) query.set('estado', params.estado);
    return request<PaginatedResponse<IncidenciaMaterial>>(
      `/equipaciones/incidencias?${query.toString()}`
    );
  },

  async createIncidencia(
    payload: CrearIncidenciaRequest,
    reporterUserId = 'usr_player_01'
  ): Promise<IncidenciaMaterial> {
    if (USE_MOCKS) {
      const campos: string[] = [];
      if (!payload.equipacionId.trim()) campos.push('equipacionId');
      if (!payload.userIdDeportista.trim()) campos.push('userIdDeportista');
      if (!payload.descripcion.trim() || payload.descripcion.trim().length < 10) {
        campos.push('descripcion');
      }

      if (campos.length > 0) {
        throw new ApiProblemError({
          type: 'https://valenciarugby.example/errors/g4.validation.invalid',
          title: 'Validación inválida',
          status: 400,
          detail: 'Completa los campos obligatorios de la incidencia antes de enviarla.',
          code: 'g4.validation.invalid',
          traceId: '00-g4-mock-400',
          campos
        });
      }

      const eqExists = mockEquipaciones.some((e) => e.id === payload.equipacionId);
      if (!eqExists) {
        throw new ApiProblemError({
          type: 'https://valenciarugby.example/errors/g4.resource.not_found',
          title: 'Recurso no encontrado',
          status: 404,
          detail: 'La equipación indicada no pertenece a tu ámbito o no existe.',
          code: 'g4.resource.not_found',
          traceId: '00-g4-mock-404',
          campos: ['equipacionId']
        });
      }

      // FR-013: Registrar una incidencia NO cambia automáticamente el estado de la equipación.
      const created: IncidenciaMaterial = {
        id: `inc-${Date.now()}`,
        equipacionId: payload.equipacionId,
        userIdReportante: reporterUserId,
        userIdDeportista: payload.userIdDeportista,
        tipo: payload.tipo,
        descripcion: payload.descripcion.trim(),
        prioridad: payload.prioridad,
        estado: 'abierta',
        creadaEn: new Date().toISOString(),
        resueltaEn: null
      };
      mockIncidencias.unshift(created);
      return { ...created };
    }

    return request<IncidenciaMaterial>('/equipaciones/incidencia', {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  },

  async updateIncidenciaEstado(id: string, estado: IncidenciaEstado): Promise<IncidenciaMaterial> {
    if (USE_MOCKS) {
      const target = mockIncidencias.find((i) => i.id === id);
      if (!target) {
        throw new ApiProblemError({
          type: 'https://valenciarugby.example/errors/g4.resource.not_found',
          title: 'Recurso no encontrado',
          status: 404,
          detail: 'La incidencia indicada no existe.',
          code: 'g4.resource.not_found',
          traceId: '00-g4-mock-404',
          campos: []
        });
      }

      const allowed = getAllowedIncidentTransitions(target.estado);
      if (!allowed.includes(estado)) {
        throw new ApiProblemError({
          type: 'https://valenciarugby.example/errors/g4.state.conflict',
          title: 'Conflicto de estado',
          status: 409,
          detail: `No se puede pasar una incidencia de «${target.estado}» a «${estado}».`,
          code: 'g4.state.conflict',
          traceId: '00-g4-mock-409',
          campos: ['estado']
        });
      }

      target.estado = estado;
      target.resueltaEn = estado === 'resuelta' ? new Date().toISOString() : null;
      return { ...target };
    }

    return request<IncidenciaMaterial>(`/equipaciones/incidencia/${encodeURIComponent(id)}/estado`, {
      method: 'PATCH',
      body: JSON.stringify({ estado })
    });
  },

  async getBloqueInicioEquipacion(userId: string): Promise<BloqueInicioEquipacionDto> {
    if (USE_MOCKS) {
      const items = mockEquipaciones.filter((e) => e.userId === userId);
      const totalPrendasAsignadas = items.filter((e) => e.estado === 'asignada').length;
      const incidenciasAbiertas = mockIncidencias.filter(
        (i) => i.userIdDeportista === userId && (i.estado === 'abierta' || i.estado === 'en_revision')
      ).length;
      return {
        userId,
        totalPrendasAsignadas,
        incidenciasAbiertas
      };
    }

    const { items } = await this.listEquipaciones(userId);
    const totalPrendasAsignadas = items.filter((e) => e.estado === 'asignada').length;
    const incidenciasAbiertas = items.filter((e) => e.estado === 'incidencia').length;
    return { userId, totalPrendasAsignadas, incidenciasAbiertas };
  }
};
