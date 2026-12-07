export type RoleCode = 'club_admin' | 'coach' | 'player' | 'tutor' | 'kit_staff';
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

const API_BASE_URL =
  (import.meta.env.VITE_API_BASE_URL as string | undefined) ?? '/api/v1';

// Los mocks solo existen en desarrollo/pruebas; nunca como fallback en producción.
const USE_MOCKS =
  !import.meta.env.PROD &&
  (import.meta.env.VITE_USE_MOCKS as string | undefined) !== 'false';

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

// Fixtures fieles a Documentacion/Contratos_G4/examples-g4/ (solo desarrollo/pruebas)
const MOCK_NOTICIAS: Noticia[] = [
  {
    id: 'not-001',
    titulo: 'Jornada de puertas abiertas',
    resumen: 'Ven a conocer el club.',
    contenido: 'Actividad abierta para nuevas familias y personas interesadas en probar el rugby.',
    categoria: 'general',
    tipo: 'jornada_puertas_abiertas',
    imagenUrl: null,
    cta: { texto: 'Quiero unirme', url: '/quiero-unirme', externo: false },
    publicada: true,
    fechaPublicacion: '2026-11-23T09:00:00+01:00',
    fechaActualizacion: '2026-11-23T09:00:00+01:00'
  },
  {
    id: 'not-002',
    titulo: 'Torneo escuela base',
    resumen: 'Convivencia sub-12 en Quatre Carreres.',
    contenido: 'Jornada de mañana para categorías base con equipos invitados.',
    categoria: 'base',
    tipo: 'noticia',
    imagenUrl: null,
    cta: null,
    publicada: true,
    fechaPublicacion: '2026-11-24T10:00:00+01:00',
    fechaActualizacion: '2026-11-24T10:00:00+01:00'
  },
  {
    id: 'not-003',
    titulo: 'Inicio liga senior',
    resumen: 'Primer partido en casa.',
    contenido: 'El equipo senior debuta el sábado a las 17:00 en el campo principal.',
    categoria: 'senior',
    tipo: 'noticia',
    imagenUrl: null,
    cta: null,
    publicada: true,
    fechaPublicacion: '2026-11-25T11:00:00+01:00',
    fechaActualizacion: '2026-11-25T11:00:00+01:00'
  }
];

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
      const filtered = MOCK_NOTICIAS.filter(
        (n) => n.publicada && (!params?.categoria || n.categoria === params.categoria)
      );
      const start = (page - 1) * limit;
      return {
        items: filtered.slice(start, start + limit),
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
      const found = MOCK_NOTICIAS.find((n) => n.id === id && n.publicada);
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
      return found;
    }

    return request<Noticia>(`/comunicacion/noticias/${encodeURIComponent(id)}`);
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

      return {
        id: `sol-${Date.now()}`,
        estado: 'recibida',
        creadaEn: new Date().toISOString(),
        mensaje: 'Solicitud recibida correctamente. El club se pondrá en contacto contigo.'
      };
    }

    return request<CrearSolicitudContactoResponse>('/comunicacion/solicitudes-contacto', {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  },

  async listAvisos(soloActivos = true, page = 1, limit = 20): Promise<PaginatedResponse<Aviso>> {
    const query = new URLSearchParams({
      soloActivos: String(soloActivos),
      page: String(page),
      limit: String(limit)
    });
    return request<PaginatedResponse<Aviso>>(`/comunicacion/avisos?${query.toString()}`);
  },

  async listEquipaciones(userId: string): Promise<{ items: Equipacion[] }> {
    return request<{ items: Equipacion[] }>(`/equipaciones/${encodeURIComponent(userId)}`);
  },

  async getBloqueInicioEquipacion(userId: string): Promise<BloqueInicioEquipacionDto> {
    if (USE_MOCKS) {
      return {
        userId,
        totalPrendasAsignadas: 2,
        incidenciasAbiertas: 1
      };
    }

    const { items } = await this.listEquipaciones(userId);
    const totalPrendasAsignadas = items.filter((e) => e.estado === 'asignada').length;
    const incidenciasAbiertas = items.filter((e) => e.estado === 'incidencia').length;
    return { userId, totalPrendasAsignadas, incidenciasAbiertas };
  }
};