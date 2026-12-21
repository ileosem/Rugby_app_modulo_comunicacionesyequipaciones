import { Link } from 'react-router-dom';

export interface ExternalModulePlaceholderProps {
  sectionTitle: string;
  ownerGroup: 'G1' | 'G2' | 'G3';
  ownerName: string;
  description: string;
  externalUrl?: string;
}

const DEFAULT_MODULE_URLS: Record<'G1' | 'G2' | 'G3', string> = {
  G1: 'https://g1-identidad-rugby.azurewebsites.net',
  G2: 'https://rugby-g2-web.yellowgrass-ec2b7210.norwayeast.azurecontainerapps.io',
  G3: 'https://rugby-g3-socios-2026-avf9c6hkereudrfk.spaincentral-01.azurewebsites.net',
};

export function ExternalModulePlaceholder({
  sectionTitle,
  ownerGroup,
  ownerName,
  description,
  externalUrl,
}: ExternalModulePlaceholderProps) {
  const targetUrl = externalUrl ?? DEFAULT_MODULE_URLS[ownerGroup];

  return (
    <div className="stack">
      <section className="card card--key" aria-label={sectionTitle}>
        <div className="card-h">
          <h2>{sectionTitle}</h2>
          <span className="badge badge--info">Pertenece a {ownerGroup}</span>
        </div>
        <p className="muted">{description}</p>
        <div className="alert alert--info" role="status">
          <div className="tx">
            <strong>Módulo gestionado por {ownerGroup} ({ownerName})</strong>
            <span>
              La sesión de G1 es compartida entre los cuatro módulos. Pulsa el botón para abrir la aplicación real de{' '}
              <strong>{ownerGroup}</strong> con tu sesión iniciada.
            </span>
          </div>
        </div>
        <div className="row" style={{ flexWrap: 'wrap', gap: 8 }}>
          <a
            href={targetUrl}
            target="_blank"
            rel="noopener noreferrer"
            className="btn btn--primary"
          >
            Abrir {sectionTitle} ({ownerGroup})
          </a>
          <Link to="/inicio" className="btn btn--outline">
            Volver a Inicio
          </Link>
          <Link to="/noticias" className="btn btn--outline">
            Noticias (G4)
          </Link>
          <Link to="/equipaciones" className="btn btn--outline">
            Equipaciones (G4)
          </Link>
          <Link to="/avisos" className="btn btn--outline">
            Avisos (G4)
          </Link>
        </div>
      </section>
    </div>
  );
}
