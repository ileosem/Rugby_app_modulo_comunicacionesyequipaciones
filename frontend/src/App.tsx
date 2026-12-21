import { useCallback, useEffect, useState } from 'react';
import { BrowserRouter, Navigate, Route, Routes, useNavigate } from 'react-router-dom';
import { G1AuthCallback, G1AuthProvider, G1LogoutCallback, useG1Auth } from '@g1/auth-react';
import { buildG4OidcConfig } from './modules/comunicacion-equipaciones/auth/oidcConfig';
import { ThemeProvider } from './shared/providers/ThemeProvider';
import { ModuleLayout } from './modules/comunicacion-equipaciones/ui/ModuleLayout';
import type { ViewportMode } from './modules/comunicacion-equipaciones/ui/ModuleLayout';
import { apiClient, getDemoUserId, setAuthToken } from './modules/comunicacion-equipaciones/api/apiClient';
import type { DemoProfile, Equipacion } from './modules/comunicacion-equipaciones/api/apiClient';
import { NewsList } from './modules/comunicacion-equipaciones/ui/NewsList';
import { NewsDetail } from './modules/comunicacion-equipaciones/ui/NewsDetail';
import { ContactForm } from './modules/comunicacion-equipaciones/ui/ContactForm';
import { NoticeCenter } from './modules/comunicacion-equipaciones/ui/NoticeCenter';
import { AdminNewsForm } from './modules/comunicacion-equipaciones/ui/AdminNewsForm';
import { ContactRequestQueue } from './modules/comunicacion-equipaciones/ui/ContactRequestQueue';
import { EquipmentView } from './modules/comunicacion-equipaciones/ui/EquipmentView';
import { IncidentForm } from './modules/comunicacion-equipaciones/ui/IncidentForm';
import { IncidentReview } from './modules/comunicacion-equipaciones/ui/IncidentReview';
import { HomeInicio } from './modules/comunicacion-equipaciones/ui/HomeInicio';
import {
  CalendarioG2View,
  CuotasG3View,
  PerfilG1View
} from './modules/comunicacion-equipaciones/ui/ExternalModulesView';
import es from './modules/comunicacion-equipaciones/i18n/es.json';

function getInitialViewportMode(): ViewportMode {
  if (typeof window !== 'undefined' && window.innerWidth >= 900) {
    return 'pc';
  }
  return 'movil';
}

function NoticiasSection({ profile }: { profile: DemoProfile }) {
  const canCreateNews = profile === 'club_admin' || profile === 'communications_staff';
  const [tab, setTab] = useState<'public' | 'admin'>('public');
  const [refreshKey, setRefreshKey] = useState<number>(0);

  const activeTab = canCreateNews ? tab : 'public';

  return (
    <div className="stack">
      {canCreateNews && (
        <div className="row" role="group" aria-label={es.nav.noticias}>
          <button
            type="button"
            aria-pressed={activeTab === 'public'}
            className={activeTab === 'public' ? 'btn btn--primary' : 'btn btn--outline'}
            onClick={() => setTab('public')}
          >
            {es.news.tabPublic}
          </button>
          <button
            type="button"
            aria-pressed={activeTab === 'admin'}
            className={activeTab === 'admin' ? 'btn btn--primary' : 'btn btn--outline'}
            onClick={() => setTab('admin')}
          >
            {es.news.tabAdmin}
          </button>
        </div>
      )}

      {activeTab === 'public' ? (
        <NewsList refreshKey={refreshKey} />
      ) : (
        <AdminNewsForm
          userRoles={[profile]}
          createNoticia={(payload) => apiClient.createNoticia(payload)}
          onCreated={() => setRefreshKey((k) => k + 1)}
        />
      )}
    </div>
  );
}

function QuieroUnirmeSection({ profile }: { profile: DemoProfile }) {
  const canManageQueue = profile === 'club_admin' || profile === 'communications_staff';
  const [tab, setTab] = useState<'form' | 'queue'>('form');
  const [queueRefreshKey, setQueueRefreshKey] = useState<number>(0);

  const activeTab = canManageQueue ? tab : 'form';
  const currentUserId = getDemoUserId(profile) ?? 'usr_admin_01';

  const fetchSolicitudes = useCallback(async (estado?: 'recibida' | 'en_seguimiento' | 'cerrada') => {
    const res = await apiClient.listSolicitudesContacto({ estado });
    return res.items;
  }, []);

  const updateSolicitudEstado = useCallback(
    (id: string, nuevoEstado: 'en_seguimiento' | 'cerrada') =>
      apiClient.updateSolicitudContactoEstado(id, nuevoEstado, currentUserId),
    [currentUserId]
  );

  return (
    <div className="stack">
      {canManageQueue && (
        <div className="row" role="group" aria-label={es.nav.unirme}>
          <button
            type="button"
            aria-pressed={activeTab === 'form'}
            className={activeTab === 'form' ? 'btn btn--primary' : 'btn btn--outline'}
            onClick={() => setTab('form')}
          >
            {es.contact.tabForm}
          </button>
          <button
            type="button"
            aria-pressed={activeTab === 'queue'}
            className={activeTab === 'queue' ? 'btn btn--primary' : 'btn btn--outline'}
            onClick={() => setTab('queue')}
          >
            {es.contact.tabQueue}
          </button>
        </div>
      )}

      {activeTab === 'form' ? (
        <ContactForm onSubmitted={() => setQueueRefreshKey((k) => k + 1)} />
      ) : (
        <ContactRequestQueue
          key={queueRefreshKey}
          userRoles={[profile]}
          currentUserId={currentUserId}
          fetchSolicitudes={fetchSolicitudes}
          updateSolicitudEstado={updateSolicitudEstado}
        />
      )}
    </div>
  );
}

type PcComSection =
  | 'avisos'
  | 'noticias-ver'
  | 'noticias-crear'
  | 'solicitudes-bandeja';

function AvisosSection({ profile, view }: { profile: DemoProfile; view: ViewportMode }) {
  const [pcSection, setPcSection] = useState<PcComSection>('avisos');
  const [selectedNewsId, setSelectedNewsId] = useState<string | null>(null);
  const [newsRefreshKey, setNewsRefreshKey] = useState<number>(0);
  const [queueRefreshKey] = useState<number>(0);

  const canManageComms = profile === 'club_admin' || profile === 'communications_staff';
  const currentUserId = getDemoUserId(profile) ?? undefined;

  const fetchAvisos = useCallback(async (soloActivos: boolean) => {
    const res = await apiClient.listAvisos(soloActivos);
    return res.items;
  }, []);

  const fetchSolicitudes = useCallback(async (estado?: 'recibida' | 'en_seguimiento' | 'cerrada') => {
    const res = await apiClient.listSolicitudesContacto({ estado });
    return res.items;
  }, []);

  const updateSolicitudEstado = useCallback(
    (id: string, nuevoEstado: 'en_seguimiento' | 'cerrada') =>
      apiClient.updateSolicitudContactoEstado(id, nuevoEstado, currentUserId),
    [currentUserId]
  );

  const effectiveSection: PcComSection =
    !canManageComms && (pcSection === 'noticias-crear' || pcSection === 'solicitudes-bandeja')
      ? 'avisos'
      : pcSection;

  const avisosContent =
    profile === 'public' ? (
      <section className="alert alert--warn" role="alert" aria-label={es.nav.avisos}>
        <div className="tx">
          <h2>{es.notices.authRequiredTitle}</h2>
          <span>{es.notices.authRequiredDescription}</span>
        </div>
      </section>
    ) : (
      <NoticeCenter
        userRoles={[profile]}
        fetchAvisos={fetchAvisos}
        createAviso={(payload) => apiClient.createAviso(payload)}
      />
    );

  if (view !== 'pc') {
    return avisosContent;
  }

  return (
    <div className="stack">
      <div className="seg seg--block" role="group" aria-label="Secciones de comunicación">
        <button
          type="button"
          className="seg-btn"
          aria-pressed={effectiveSection === 'avisos'}
          onClick={() => {
            setSelectedNewsId(null);
            setPcSection('avisos');
          }}
        >
          Avisos
        </button>
        <button
          type="button"
          className="seg-btn"
          aria-pressed={effectiveSection === 'noticias-ver'}
          onClick={() => {
            setSelectedNewsId(null);
            setPcSection('noticias-ver');
          }}
        >
          Ver noticias
        </button>
        {canManageComms && (
          <button
            type="button"
            className="seg-btn"
            aria-pressed={effectiveSection === 'noticias-crear'}
            onClick={() => {
              setSelectedNewsId(null);
              setPcSection('noticias-crear');
            }}
          >
            Publicar noticia
          </button>
        )}
        {canManageComms && (
          <button
            type="button"
            className="seg-btn"
            aria-pressed={effectiveSection === 'solicitudes-bandeja'}
            onClick={() => {
              setSelectedNewsId(null);
              setPcSection('solicitudes-bandeja');
            }}
          >
            Solicitudes recibidas
          </button>
        )}
      </div>

      {effectiveSection === 'avisos' && avisosContent}
      {effectiveSection === 'noticias-ver' &&
        (selectedNewsId ? (
          <NewsDetail noticiaId={selectedNewsId} onBack={() => setSelectedNewsId(null)} />
        ) : (
          <NewsList refreshKey={newsRefreshKey} onSelectNews={(id) => setSelectedNewsId(id)} />
        ))}
      {effectiveSection === 'noticias-crear' && canManageComms && (
        <AdminNewsForm
          userRoles={[profile]}
          createNoticia={(payload) => apiClient.createNoticia(payload)}
          onCreated={() => {
            setNewsRefreshKey((k) => k + 1);
            setPcSection('noticias-ver');
          }}
        />
      )}
      {effectiveSection === 'solicitudes-bandeja' && canManageComms && (
        <ContactRequestQueue
          key={queueRefreshKey}
          userRoles={[profile]}
          currentUserId={currentUserId}
          fetchSolicitudes={fetchSolicitudes}
          updateSolicitudEstado={updateSolicitudEstado}
        />
      )}
    </div>
  );
}

function EquipacionesSection({
  profile,
  isAuthenticated,
  roles,
}: {
  profile: DemoProfile;
  isAuthenticated?: boolean;
  roles?: string[];
}) {
  const canReport = profile === 'player' || profile === 'tutor' || profile === 'coach';
  const canReview = profile === 'kit_staff' || profile === 'club_admin';

  const [tab, setTab] = useState<'inventory' | 'report' | 'review'>('inventory');
  const [loadedItems, setLoadedItems] = useState<Equipacion[]>([]);
  const [selectedEqId, setSelectedEqId] = useState<string | undefined>(undefined);
  const [reviewRefreshKey, setReviewRefreshKey] = useState<number>(0);

  const effectiveTab =
    tab === 'report' && !canReport
      ? 'inventory'
      : tab === 'review' && !canReview
        ? 'inventory'
        : tab;

  const handleReportForItem = useCallback((item: Equipacion) => {
    setSelectedEqId(item.id);
    setTab('report');
  }, []);

  if (profile === 'public') {
    return (
      <section className="alert alert--warn" role="alert" aria-label={es.nav.equipaciones}>
        <div className="tx">
          <h2>
            {isAuthenticated
              ? 'Tu perfil actual no tiene equipaciones asignadas'
              : es.equipment.authRequiredTitle}
          </h2>
          <span>
            {isAuthenticated
              ? `Has iniciado sesión (${roles?.join(', ') || 'sin rol deportivo'}). Para ver equipaciones o avisos deportivos, prueba con un perfil como coach.ana o tutor.familiar.`
              : es.equipment.authRequiredDescription}
          </span>
        </div>
      </section>
    );
  }

  return (
    <div className="stack">
      {(canReport || canReview) && (
        <div className="row" role="group" aria-label={es.nav.equipaciones}>
          <button
            type="button"
            aria-pressed={effectiveTab === 'inventory'}
            className={effectiveTab === 'inventory' ? 'btn btn--primary' : 'btn btn--outline'}
            onClick={() => setTab('inventory')}
          >
            {es.equipment.tabInventory}
          </button>

          {canReport && (
            <button
              type="button"
              aria-pressed={effectiveTab === 'report'}
              className={effectiveTab === 'report' ? 'btn btn--primary' : 'btn btn--outline'}
              onClick={() => setTab('report')}
            >
              {es.equipment.tabReport}
            </button>
          )}

          {canReview && (
            <button
              type="button"
              aria-pressed={effectiveTab === 'review'}
              className={effectiveTab === 'review' ? 'btn btn--primary' : 'btn btn--outline'}
              onClick={() => setTab('review')}
            >
              {es.equipment.tabReview}
            </button>
          )}
        </div>
      )}

      {effectiveTab === 'inventory' && (
        <EquipmentView
          profile={profile}
          onReportIncident={canReport ? handleReportForItem : undefined}
          onItemsLoaded={setLoadedItems}
        />
      )}

      {effectiveTab === 'report' && canReport && (
        <IncidentForm
          profile={profile}
          equipaciones={loadedItems}
          initialEquipacionId={selectedEqId}
          onCreated={() => setReviewRefreshKey((k) => k + 1)}
        />
      )}

      {effectiveTab === 'review' && canReview && (
        <IncidentReview profile={profile} refreshKey={reviewRefreshKey} />
      )}
    </div>
  );
}

function extractTokenRoles(token: string | null): string[] {
  if (!token) return [];
  try {
    const payload = token.split('.')[1] ?? '';
    const base64 = payload.replace(/-/g, '+').replace(/_/g, '/').padEnd(Math.ceil(payload.length / 4) * 4, '=');
    const json = JSON.parse(atob(base64)) as Record<string, unknown>;
    const raw =
      json.roles ??
      json.role ??
      json['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];
    if (Array.isArray(raw)) return raw.filter((v): v is string => typeof v === 'string');
    if (typeof raw === 'string') return [raw];
  } catch {
    return [];
  }
  return [];
}

function inferRoleFromUserId(userId?: string): DemoProfile {
  if (!userId) return 'public';
  const id = userId.toLowerCase();
  if (id.includes('club_admin') || id.includes('admin')) return 'club_admin';
  if (id.includes('communications') || id.includes('comunicacion')) return 'communications_staff';
  if (id.includes('kit_staff') || id.includes('material')) return 'kit_staff';
  if (id.includes('coach')) return 'coach';
  if (id.includes('tutor')) return 'tutor';
  if (id.includes('player') || id.includes('jugador')) return 'player';
  return 'public';
}

function mapRolesToProfile(roles: string[], userId?: string): DemoProfile {
  const priority: Array<Exclude<DemoProfile, 'public'>> = [
    'club_admin',
    'communications_staff',
    'kit_staff',
    'coach',
    'tutor',
    'player'
  ];
  for (const role of priority) {
    if (roles.includes(role)) return role;
  }
  return inferRoleFromUserId(userId);
}

function AppShell() {
  const { status, identity, getAccessToken } = useG1Auth();
  const [view, setView] = useState<ViewportMode>(getInitialViewportMode);
  const [tokenRoles, setTokenRoles] = useState<string[]>([]);
  const navigate = useNavigate();

  const mergedRoles =
    status === 'authenticated'
      ? Array.from(new Set([...(identity?.roles ?? []), ...tokenRoles]))
      : [];
  const profile: DemoProfile =
    status === 'authenticated' ? mapRolesToProfile(mergedRoles, identity?.userId) : 'public';
  const greetingName =
    status === 'authenticated'
      ? identity?.displayName || mergedRoles[0] || es.demo.profiles[profile]
      : es.demo.profiles[profile];
  const setProfile = useCallback(() => {}, []);

  useEffect(() => {
    let active = true;
    if (status === 'authenticated') {
      void getAccessToken().then((token) => {
        if (!active) return;
        setAuthToken(token);
        setTokenRoles(extractTokenRoles(token));
      });
    } else {
      setAuthToken(null);
    }
    return () => {
      active = false;
    };
  }, [status, getAccessToken]);

  return (
    <Routes>
      <Route
        path="/auth/callback"
        element={<G1AuthCallback onComplete={(returnTo) => navigate(returnTo || '/noticias', { replace: true })} />}
      />
      <Route
        path="/auth/logout-callback"
        element={<G1LogoutCallback onComplete={() => navigate('/inicio', { replace: true })} />}
      />
      <Route
        path="/inicio"
        element={
          <ModuleLayout
            title={es.club.name}
            subtitle={`Hola, ${greetingName}`}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <HomeInicio profile={profile} view={view} />
          </ModuleLayout>
        }
      />
      <Route
        path="/calendario"
        element={
          <ModuleLayout
            title="Calendario"
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <CalendarioG2View mode="calendario" />
          </ModuleLayout>
        }
      />
      <Route
        path="/cuotas"
        element={
          <ModuleLayout
            title="Cuotas"
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <CuotasG3View section="cuotas" />
          </ModuleLayout>
        }
      />
      <Route
        path="/perfil"
        element={
          <ModuleLayout
            title="Mi perfil"
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <PerfilG1View roles={mergedRoles} />
          </ModuleLayout>
        }
      />
      <Route
        path="/equipos"
        element={
          <ModuleLayout
            title="Equipos"
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <CalendarioG2View mode="equipos" />
          </ModuleLayout>
        }
      />
      <Route
        path="/socios"
        element={
          <ModuleLayout
            title="Socios y patrocinadores"
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <CuotasG3View section="socios" />
          </ModuleLayout>
        }
      />
      <Route
        path="/tienda"
        element={
          <ModuleLayout
            title="Tienda y stock"
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <CuotasG3View section="tienda" />
          </ModuleLayout>
        }
      />
      <Route
        path="/operaciones"
        element={
          <ModuleLayout
            title="Operaciones y facturación"
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <CuotasG3View section="operaciones" />
          </ModuleLayout>
        }
      />
      <Route
        path="/instalaciones"
        element={
          <ModuleLayout
            title="Instalaciones"
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <CalendarioG2View mode="instalaciones" />
          </ModuleLayout>
        }
      />
      <Route
        path="/admin"
        element={
          <ModuleLayout
            title="Administración"
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <PerfilG1View isAdmin roles={mergedRoles} />
          </ModuleLayout>
        }
      />
      <Route
        path="/noticias"
        element={
          <ModuleLayout
            title={es.nav.noticias}
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <NoticiasSection profile={profile} />
          </ModuleLayout>
        }
      />
      <Route
        path="/noticias/:id"
        element={
          <ModuleLayout
            title={es.nav.noticias}
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <NewsDetail />
          </ModuleLayout>
        }
      />
      <Route
        path="/quiero-unirme"
        element={
          <ModuleLayout
            title={es.nav.unirme}
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <QuieroUnirmeSection profile={profile} />
          </ModuleLayout>
        }
      />
      <Route
        path="/avisos"
        element={
          <ModuleLayout
            title={es.nav.avisos}
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <AvisosSection profile={profile} view={view} />
          </ModuleLayout>
        }
      />
      <Route
        path="/equipaciones"
        element={
          <ModuleLayout
            title={es.nav.equipaciones}
            subtitle={es.club.name}
            view={view}
            onViewChange={setView}
            profile={profile}
            onProfileChange={setProfile}
          >
            <EquipacionesSection
              profile={profile}
              isAuthenticated={status === 'authenticated'}
              roles={mergedRoles}
            />
          </ModuleLayout>
        }
      />
      <Route path="*" element={<Navigate to="/inicio" replace />} />
    </Routes>
  );
}

export default function App() {
  const oidcConfig = buildG4OidcConfig(import.meta.env);

  return (
    <ThemeProvider>
      <G1AuthProvider
        config={{
          authority: oidcConfig.authority,
          clientId: oidcConfig.clientId,
          apiScope: 'g4.api',
          redirectUri: oidcConfig.redirectUri,
          postLogoutRedirectUri: oidcConfig.postLogoutRedirectUri,
        }}
      >
        <BrowserRouter>
          <AppShell />
        </BrowserRouter>
      </G1AuthProvider>
    </ThemeProvider>
  );
}
