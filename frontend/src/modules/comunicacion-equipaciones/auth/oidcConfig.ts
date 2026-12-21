/**
 * Configuración OIDC / OAuth 2.0 PKCE S256 para g4-web (acuerdo G1/G4).
 * - Cliente público propio de G4 (token_endpoint_auth_method=none, sin secreto en navegador).
 * - Discovery consumido por variable de entorno (VITE_OIDC_AUTHORITY).
 * - Audiencia de la API de G4: g4-api, scope: g4.api, sin offline_access inicial.
 */

export interface G4OidcConfig {
  authority: string;
  clientId: string;
  redirectUri: string;
  postLogoutRedirectUri: string;
  responseType: "code";
  codeChallengeMethod: "S256";
  scope: string;
  audience: string;
}

export function buildG4OidcConfig(env: Record<string, string | undefined> = {}): G4OidcConfig {
  const origin = env.VITE_APP_ORIGIN || (typeof window !== "undefined" ? window.location.origin : "https://localhost:5173");
  const authority = env.VITE_OIDC_AUTHORITY || "https://localhost:7180";

  return {
    authority: authority.replace(/\/+$/, ""),
    clientId: env.VITE_OIDC_CLIENT_ID || "g4-web",
    redirectUri: `${origin.replace(/\/+$/, "")}/auth/callback`,
    postLogoutRedirectUri: `${origin.replace(/\/+$/, "")}/auth/logout-callback`,
    responseType: "code",
    codeChallengeMethod: "S256",
    scope: "openid profile g4.api",
    audience: "g4-api",
  };
}
