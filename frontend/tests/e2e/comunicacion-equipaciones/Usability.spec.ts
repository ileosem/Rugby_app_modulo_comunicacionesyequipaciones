import { expect, test } from '@playwright/test';

test.describe('Usabilidad por perfil SC-007 (T067)', () => {
  test('visitante público navega desde Inicio a Noticias y Quiero unirme', async ({ page }) => {
    await page.goto('/inicio');
    await expect(page.getByRole('heading', { name: 'Próxima convocatoria' })).toBeVisible();

    await page.getByRole('link', { name: 'Noticias', exact: true }).first().click();
    await expect(page).toHaveURL(/\/noticias$/);
    await expect(page.getByText('Jornada de puertas abiertas')).toBeVisible();

    await page.goto('/inicio');
    await page.getByRole('link', { name: 'Quiero unirme' }).first().click();
    await expect(page).toHaveURL(/\/quiero-unirme$/);
    await expect(page.getByRole('heading', { name: 'Quiero unirme al club' })).toBeVisible();
  });

  test('jugador consulta notificaciones desde la campana y gestiona su equipación', async ({
    page
  }) => {
    await page.goto('/inicio');
    await page.getByTestId('demo-toggle').click();
    await page.locator('#g4-profile-select').selectOption('player');

    // En móvil, la campana abre el panel contextual de Notificaciones
    const bellBtn = page.getByRole('button', { name: /Notificaciones/ });
    await bellBtn.click();
    await expect(page.getByRole('dialog', { name: 'Notificaciones' })).toBeVisible();

    await page.getByRole('button', { name: 'Abrir centro de avisos' }).click();
    await expect(page).toHaveURL(/\/avisos$/);
    await expect(page.getByRole('heading', { name: 'Centro de avisos' })).toBeVisible();

    await page.goto('/equipaciones');
    await page.getByTestId('demo-toggle').click();
    await page.locator('#g4-profile-select').selectOption('player');
    await expect(page.getByRole('button', { name: '+ Solicitar equipación' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Marcar equipación entregada' }).first()).toBeVisible();
  });

  test('personal de material puede abrir el alta de equipación en inventario', async ({ page }) => {
    await page.goto('/equipaciones');
    await page.getByTestId('demo-toggle').click();
    await page.locator('#g4-profile-select').selectOption('kit_staff');

    await page.getByRole('button', { name: '+ Añadir equipación' }).click();
    await expect(
      page.getByRole('heading', { name: 'Añadir nueva equipación al inventario' })
    ).toBeVisible();
  });
});
