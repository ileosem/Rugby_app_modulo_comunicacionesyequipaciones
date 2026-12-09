import { expect, test } from '@playwright/test';

test.describe('Rendimiento SC-003 (T066)', () => {
  test('carga inicial y navegación principal por debajo de los umbrales de respuesta', async ({
    page
  }) => {
    const errors: string[] = [];
    page.on('pageerror', (err) => errors.push(err.message));

    const startInicio = Date.now();
    await page.goto('/inicio');
    await expect(page.getByRole('heading', { name: 'Próxima convocatoria' })).toBeVisible();
    const inicioMs = Date.now() - startInicio;
    expect(inicioMs).toBeLessThan(5000);

    const startNoticias = Date.now();
    await page.goto('/noticias');
    await expect(page.getByText('Jornada de puertas abiertas')).toBeVisible();
    const noticiasMs = Date.now() - startNoticias;
    expect(noticiasMs).toBeLessThan(4000);

    await page.goto('/equipaciones');
    await page.getByTestId('demo-toggle').click();
    await page.locator('#g4-profile-select').selectOption('kit_staff');
    await expect(page.getByRole('heading', { name: 'Equipaciones y material' })).toBeVisible();

    expect(errors).toEqual([]);
  });
});
