import { useState } from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { ThemeProvider, useTheme } from './shared/providers/ThemeProvider';
import { ModuleLayout } from './modules/comunicacion-equipaciones/ui/ModuleLayout';
import type { ViewportMode } from './modules/comunicacion-equipaciones/ui/ModuleLayout';
import { apiClient } from './modules/comunicacion-equipaciones/api/apiClient';
import type { DemoProfile } from './modules/comunicacion-equipaciones/api/apiClient';
import es from './modules/comunicacion-equipaciones/i18n/es.json';

function ModuleOverview({ section }: { section: string }) {
  const { mode, resolvedMode } = useTheme();

  return (
    <div className="stack">
      <section className="card card--key" aria-label={section}>
        <div className="card-h">
          <h2>{section}</h2>
          <span className="badge badge--ok">Sistema de diseño activo</span>
        </div>
        <p className="muted">
          Base compartida del módulo G4 con los 4 temas de la Constitución v1.4.0 y cliente REST en modo{' '}
          <strong>{apiClient.isMockMode() ? 'datos simulados (desarrollo)' : 'API real'}</strong>.
        </p>
        <div className="row">
          <span className="badge badge--info">Tema: {es.themes[mode]}</span>
          <span className="badge">Aplicado: {es.themes[resolvedMode]}</span>
          <span className="badge badge--accent">WCAG 2.1 AA</span>
        </div>
      </section>

      <section className="card" aria-label="Estados de interfaz">
        <h2>Estados obligatorios del módulo</h2>
        <div className="alert alert--ok" role="status">
          <div className="tx">
            <strong>Éxito</strong>
            <span>Tokens semánticos cargados correctamente.</span>
          </div>
        </div>
        <div className="alert alert--warn" role="status">
          <div className="tx">
            <strong>Aviso</strong>
            <span>Las vistas del Sprint 2 se integrarán sobre esta estructura.</span>
          </div>
        </div>
        <div className="alert alert--danger" role="alert">
          <div className="tx">
            <strong>Error de ejemplo</strong>
            <span>{es.errors['g4.permission.denied']}</span>
          </div>
        </div>
      </section>
    </div>
  );
}

function AppShell() {
  const [view, setView] = useState<ViewportMode>('movil');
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
            <ModuleOverview section={es.nav.noticias} />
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
            <ModuleOverview section={es.nav.unirme} />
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
            <ModuleOverview section={es.nav.avisos} />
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
            <ModuleOverview section={es.nav.equipaciones} />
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