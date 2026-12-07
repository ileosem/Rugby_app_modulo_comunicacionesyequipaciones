import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './shared/design-system/tokens.css';
import './shared/design-system/themes.css';
import './shared/design-system/typography.css';
import './shared/design-system/layout.css';
import App from './App';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>
);