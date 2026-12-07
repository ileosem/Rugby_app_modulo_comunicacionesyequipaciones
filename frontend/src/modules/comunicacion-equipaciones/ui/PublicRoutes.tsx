import { Navigate, Route, Routes } from 'react-router-dom';
import { NewsList } from './NewsList';
import { NewsDetail } from './NewsDetail';
import { ContactForm } from './ContactForm';

export interface PublicRoutesProps {
  /** Refresco opcional del listado de noticias al crear desde un panel integrado. */
  newsRefreshKey?: number;
  /** Callback opcional cuando se envía una solicitud de contacto. */
  onContactSubmitted?: () => void;
}

/**
 * Encapsulación de las rutas públicas del módulo G4 (/noticias, /noticias/:id, /quiero-unirme)
 * listas para integrarse en el canal público del club sin requerir autenticación.
 */
export function PublicRoutes({
  newsRefreshKey = 0,
  onContactSubmitted
}: PublicRoutesProps) {
  return (
    <Routes>
      <Route path="/noticias" element={<NewsList refreshKey={newsRefreshKey} />} />
      <Route path="/noticias/:id" element={<NewsDetail />} />
      <Route
        path="/quiero-unirme"
        element={<ContactForm onSubmitted={onContactSubmitted} />}
      />
      <Route path="*" element={<Navigate to="/noticias" replace />} />
    </Routes>
  );
}

export default PublicRoutes;
