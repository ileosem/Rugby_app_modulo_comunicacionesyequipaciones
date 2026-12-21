import { UserManager, WebStorageStateStore } from 'oidc-client-ts';
import { buildG4OidcConfig } from './oidcConfig';

function createG4UserManager(): UserManager {
  const oidcConfig = buildG4OidcConfig(import.meta.env);
  return new UserManager({
    authority: oidcConfig.authority,
    client_id: oidcConfig.clientId,
    redirect_uri: oidcConfig.redirectUri,
    post_logout_redirect_uri: oidcConfig.postLogoutRedirectUri,
    scope: oidcConfig.scope,
    response_type: 'code',
    loadUserInfo: false,
    automaticSilentRenew: false,
    revokeTokensOnSignout: false,
    userStore: new WebStorageStateStore({ store: window.sessionStorage }),
  });
}

/**
 * Inicia sesión en G1 forzando `prompt=login` para que el navegador siempre
 * permita elegir otro usuario aunque exista una sesión previa en G1.
 */
export async function loginWithAccountSelection(returnTo?: string): Promise<void> {
  const manager = createG4UserManager();
  await manager.signinRedirect({
    prompt: 'login',
    state: {
      returnTo: returnTo ?? `${window.location.pathname}${window.location.search}`,
    },
  });
}

/**
 * Cierra sesión en G1 redirigiendo a `end_session_endpoint` (`/connect/logout`)
 * sin intentar `/connect/revoke` (que G1 rechaza con 400).
 */
export async function logoutFromG1(): Promise<void> {
  const manager = createG4UserManager();
  const user = await manager.getUser();
  if (!user) {
    sessionStorage.clear();
    window.location.assign('/inicio');
    return;
  }
  await manager.signoutRedirect({
    id_token_hint: user.id_token,
  });
}
