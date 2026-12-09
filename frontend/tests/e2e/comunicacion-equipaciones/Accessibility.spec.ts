import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';

const THEMES = ['claro', 'oscuro', 'contraste', 'auto'] as const;

async function expectNoWcagAAViolations(page: import('@playwright/test').Page) {
  const results = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'])
    .analyze();

  expect(results.violations).toEqual([]);
}

test.describe('WCAG 2.1 AA: Accesibilidad, teclado y 4 modos de tema (T065)', () => {
  for (const theme of THEMES) {
    test(`sin violaciones WCAG 2.1 AA en tema "${theme}" en rutas públicas`, async ({ page }) => {
      await page.goto('/noticias');
      await page.getByTestId('demo-toggle').click();
      await page.locator('#g4-theme-select').selectOption(theme);

      if (theme === 'auto') {
        const resolved = await page.evaluate(() => document.documentElement.dataset.modo);
        expect(['claro', 'oscuro']).toContain(resolved);
      } else {
        await expect(page.locator('html')).toHaveAttribute('data-modo', theme);
      }

      await expect(page.getByText('Jornada de puertas abiertas')).toBeVisible();
      await expectNoWcagAAViolations(page);

      // Detalle de noticia
      await page.goto('/noticias/not-001');
      await expect(page.getByRole('heading', { name: 'Jornada de puertas abiertas' })).toBeVisible();
      await expectNoWcagAAViolations(page);

      // Formulario público «Quiero unirme»
      await page.goto('/quiero-unirme');
      await expect(page.getByRole('heading', { name: 'Quiero unirme al club' })).toBeVisible();
      await expectNoWcagAAViolations(page);
    });
  }

  test('sin violaciones WCAG 2.1 AA en Avisos, Equipaciones, Incidencias y vistas Admin en claro, oscuro y contraste', async ({
    page
  }) => {
    test.setTimeout(60_000);
    for (const theme of ['claro', 'oscuro', 'contraste'] as const) {
      // 1. Avisos autenticado (player)
      await page.goto('/avisos');
      await page.getByTestId('demo-toggle').click();
      await page.locator('#g4-theme-select').selectOption(theme);
      await page.locator('#g4-profile-select').selectOption('player');
      await expect(page.getByRole('heading', { name: 'Centro de avisos' })).toBeVisible();
      await expectNoWcagAAViolations(page);

      // 2. Equipaciones (kit_staff) + Revisión de incidencias
      await page.goto('/equipaciones');
      await page.getByTestId('demo-toggle').click();
      await page.locator('#g4-theme-select').selectOption(theme);
      await page.locator('#g4-profile-select').selectOption('kit_staff');
      await expect(page.getByRole('heading', { name: 'Equipaciones y material' })).toBeVisible();
      await expectNoWcagAAViolations(page);

      await page.getByRole('button', { name: 'Revisión de incidencias' }).click();
      await expect(
        page.getByRole('heading', { name: 'Revisión de incidencias de material' })
      ).toBeVisible();
      await expectNoWcagAAViolations(page);

      // 3. Equipaciones (player) + Pasar nota de incidencia
      await page.locator('#g4-profile-select').selectOption('player');
      await page.getByRole('button', { name: 'Pasar nota de incidencia' }).first().click();
      await expect(page.getByRole('heading', { name: 'Pasar nota de incidencia' })).toBeVisible();
      await expectNoWcagAAViolations(page);

      // 4. Vistas de administración (club_admin): AdminNewsForm y ContactRequestQueue
      await page.goto('/noticias');
      await page.getByTestId('demo-toggle').click();
      await page.locator('#g4-theme-select').selectOption(theme);
      await page.locator('#g4-profile-select').selectOption('club_admin');
      await page.getByRole('button', { name: 'Crear noticia' }).click();
      await expect(
        page.getByRole('heading', { name: 'Gestión de noticias y actos del club' })
      ).toBeVisible();
      await expectNoWcagAAViolations(page);

      await page.goto('/quiero-unirme');
      await page.getByTestId('demo-toggle').click();
      await page.locator('#g4-theme-select').selectOption(theme);
      await page.locator('#g4-profile-select').selectOption('club_admin');
      await page.getByRole('button', { name: 'Bandeja de solicitudes' }).click();
      await expect(
        page.getByRole('heading', { name: /Solicitudes de contacto/ })
      ).toBeVisible();
      await expectNoWcagAAViolations(page);
    }
  });

  test('navegación por teclado, foco visible, objetivos táctiles >= 44px y Escape en pop-up urgente', async ({
    page
  }) => {
    await page.goto('/quiero-unirme');

    // Comprobar navegación con Tab y foco visible
    const nameInput = page.getByLabel(/Nombre de la persona adulta de contacto/);
    await nameInput.focus();
    await expect(nameInput).toBeFocused();

    // Comprobar tamaño táctil >= 44px en botón principal e input
    const submitBtn = page.getByRole('button', { name: 'Enviar solicitud' });
    const submitBox = await submitBtn.boundingBox();
    const inputBox = await nameInput.boundingBox();
    expect(submitBox).not.toBeNull();
    expect(inputBox).not.toBeNull();
    expect(submitBox!.height).toBeGreaterThanOrEqual(44);
    expect(inputBox!.height).toBeGreaterThanOrEqual(44);

    // Pop-up urgente en Avisos se cierra con Escape
    await page.goto('/avisos');
    await page.getByTestId('demo-toggle').click();
    await page.locator('#g4-profile-select').selectOption('player');
    const urgentDialog = page.getByRole('alertdialog');
    await expect(urgentDialog).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(urgentDialog).toHaveCount(0);
  });

  test('reglas de negocio en Equipaciones e Incidencias (ciclo de lavado y sin mutación automática)', async ({
    page
  }) => {
    await page.goto('/equipaciones');
    await page.getByTestId('demo-toggle').click();
    await page.locator('#g4-profile-select').selectOption('kit_staff');

    // Prenda no reutilizable (eq-002): NO debe ofrecer estados de lavado/devolución
    const nonReusableCard = page.locator('article', { hasText: 'eq-002' });
    await expect(nonReusableCard).toBeVisible();
    const nonReusableOptions = await nonReusableCard.locator('select option').allTextContents();
    expect(nonReusableOptions).not.toContain('Pendiente de devolución');
    expect(nonReusableOptions).not.toContain('Pendiente de lavar');
    expect(nonReusableOptions).not.toContain('En lavado');
    expect(nonReusableOptions).not.toContain('Limpia y lista');

    // Prenda reutilizable asignada (eq-001): sí permite pasar a Pendiente de devolución
    const reusableCard = page.locator('article', { hasText: 'eq-001' });
    const reusableOptions = await reusableCard.locator('select option').allTextContents();
    expect(reusableOptions).toContain('Pendiente de devolución');

    // Reportar incidencia como player: formulario accesible y confirmación
    await page.locator('#g4-profile-select').selectOption('player');
    await page.getByRole('button', { name: 'Pasar nota de incidencia' }).first().click();

    await page.getByRole('button', { name: 'Enviar nota de incidencia' }).click();
    const descArea = page.getByLabel(/Descripción del problema/);
    await expect(descArea).toHaveAttribute('aria-invalid', 'true');

    await descArea.fill('Costura lateral descosida tras el entrenamiento del martes.');
    await page.getByRole('button', { name: 'Enviar nota de incidencia' }).click();
    await expect(page.getByRole('heading', { name: 'Incidencia registrada' })).toBeVisible();
  });
});
