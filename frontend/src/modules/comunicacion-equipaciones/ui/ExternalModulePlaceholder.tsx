import { Link } from 'react-router-dom';

export interface ExternalModulePlaceholderProps {
  sectionTitle: string;
  ownerGroup: 'G1' | 'G2' | 'G3';
  ownerName: string;
  description: string;
}

export function ExternalModulePlaceholder({
  sectionTitle,
  ownerGroup,
  ownerName,
  description,
}: ExternalModulePlaceholderProps) {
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
            <strong>Apartado fuera del alcance funcional de G4</strong>
            <span>
              Este destino forma parte de la estructura común del prototipo, pero su funcionalidad real la desarrolla el equipo{' '}
              <strong>{ownerGroup} ({ownerName})</strong>.
            </span>
          </div>
        </div>
        <div className="row" style={{ flexWrap: 'wrap', gap: 8 }}>
          <Link to="/inicio" className="btn btn--primary">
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
