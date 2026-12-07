import { useCallback, useState } from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { ThemeProvider } from './shared/providers/ThemeProvider';
import { ModuleLayout } from './modules/comunicacion-equipaciones/ui/ModuleLayout';
import type { ViewportMode } from './modules/comunicacion-equipaciones/ui/ModuleLayout';
import { apiClient, getDemoUserId } from './modules/comunicacion-equipaciones/api/apiClient';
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

function AvisosSection({ profile }: { profile: DemoProfile }) {
  const fetchAvisos = useCallback(async (soloActivos: boolean) => {
    const res = await apiClient.listAvisos(soloActivos);
    return res.items;
  }, []);

  if (profile === 'public') {
    return (
      <section className="alert alert--warn" role="alert" aria-label={es.nav.avisos}>
        <div className="tx">
          <h2>{es.notices.authRequiredTitle}</h2>
          <span>{es.notices.authRequiredDescription}</span>
        </div>
      </section>
    );
  }

  return (
    <NoticeCenter
      userRoles={[profile]}
      fetchAvisos={fetchAvisos}
      createAviso={(payload) => apiClient.createAviso(payload)}
    />
  );
}

function EquipacionesSection({ profile }: { profile: DemoProfile }) {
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
          <h2>{es.equipment.authRequiredTitle}</h2>
          <span>{es.equipment.authRequiredDescription}</span>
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

function AppShell() {
  const [view, setView] = useState<ViewportMode>(getInitialViewportMode);
  const [profile, setProfile] = useState<DemoProfile>('public');

  return (
    <Routes>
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
            <AvisosSection profile={profile} />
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
            <EquipacionesSection profile={profile} />
          </ModuleLayout>
        }
      />
      <Route path="*" element={<Navigate to="/noticias" replace />} />
    </Routes>
  );
}

export default function App() {
  return (
    <ThemeProvider>
      <BrowserRouter>
        <AppShell />
      </BrowserRouter>
    </ThemeProvider>
  );
}
