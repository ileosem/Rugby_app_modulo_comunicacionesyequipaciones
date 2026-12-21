import { UserManager, WebStorageStateStore } from 'oidc-client-ts';
import { buildG4OidcConfig } from './oidcConfig';

/**
 * Inicia sesión en G1 forzando `prompt=login` para que el navegador siempre
 * permita elegir otro usuario aunque exista una sesión previa en G1.
 */
export async function loginWithAccountSelection(returnTo?: string): Promise<void> {
  const oidcConfig = buildG4OidcConfig(import.meta.env);
  const manager = new UserManager({
    authority: oidcConfig.authority,
    client_id: oidcConfig.clientId,
    redirect_uri: oidcConfig.redirectUri,
    post_logout_redirect_uri: oidcConfig.postLogoutRedirectUri,
    scope: oidcConfig.scope,
    response_type: 'code',
    loadUserInfo: false,
    automaticSilentRenew: false,
    userStore: new WebStorageStateStore({ store: window.sessionStorage }),
  });

  await manager.signinRedirect({
    prompt: 'login',
    state: {
      returnTo: returnTo ?? `${window.location.pathname}${window.location.search}`,
    },
  });
}
