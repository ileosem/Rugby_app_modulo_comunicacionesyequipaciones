import { expect, test } from '@playwright/test';

test.describe('US1: Noticias públicas, detalle y formulario «Quiero unirme»', () => {
  test('lista noticias publicadas sin autenticación y filtra por categoría', async ({ page }) => {
    await page.goto('/noticias');

    // Solo se muestran publicaciones con publicada=true
    await expect(page.getByText('Jornada de puertas abiertas')).toBeVisible();
    await expect(page.getByText('Torneo escuela base')).toBeVisible();
    await expect(page.getByText('Inicio liga senior')).toBeVisible();
    await expect(page.getByText('Borrador interno de pretemporada')).toHaveCount(0);

    const filterGroup = page.getByRole('group', { name: 'Filtrar noticias por categoría' });

    // Filtrar por categoría base
    const baseBtn = filterGroup.getByRole('button', { name: 'Base' });
    await baseBtn.click();
    await expect(baseBtn).toHaveAttribute('aria-pressed', 'true');
    await expect(page.getByText('Torneo escuela base')).toBeVisible();
    await expect(page.getByText('Inicio liga senior')).toHaveCount(0);
    await expect(page.getByText('Jornada de puertas abiertas')).toHaveCount(0);

    // Filtrar por categoría senior
    const seniorBtn = filterGroup.getByRole('button', { name: 'Senior' });
    await seniorBtn.click();
    await expect(seniorBtn).toHaveAttribute('aria-pressed', 'true');
    await expect(page.getByText('Inicio liga senior')).toBeVisible();
    await expect(page.getByText('Torneo escuela base')).toHaveCount(0);

    // Volver a todas
    const allBtn = filterGroup.getByRole('button', { name: 'Todas' });
    await allBtn.click();
    await expect(allBtn).toHaveAttribute('aria-pressed', 'true');
    await expect(page.getByText('Jornada de puertas abiertas')).toBeVisible();
  });

  test('abre el detalle de una noticia, navega al CTA «Quiero unirme» y rechaza borradores con 404', async ({
    page
  }) => {
    await page.goto('/noticias');

    const openDayCard = page.locator('article', { hasText: 'Jornada de puertas abiertas' });
    await openDayCard.getByRole('link', { name: 'Ver detalle' }).click();

    await expect(page).toHaveURL(/\/noticias\/not-001$/);
    await expect(page.getByRole('heading', { name: 'Jornada de puertas abiertas' })).toBeVisible();
    await expect(page.getByRole('link', { name: /Volver a noticias/ })).toBeVisible();

    // CTA «Quiero unirme» abre el formulario público de G4
    await page.getByRole('link', { name: 'Quiero unirme' }).first().click();
    await expect(page).toHaveURL(/\/quiero-unirme$/);
    await expect(page.getByRole('heading', { name: 'Quiero unirme al club' })).toBeVisible();

    // Una noticia no publicada o inexistente muestra error 404 sin filtrar su contenido
    await page.goto('/noticias/not-borrador-001');
    await expect(page.getByRole('alert')).toContainText('Publicación no disponible');
    await expect(page.getByText('Contenido aún no publicado para visitantes.')).toHaveCount(0);
  });

  test('muestra errores de validación accesibles en envío inválido de «Quiero unirme»', async ({
    page
  }) => {
    await page.goto('/quiero-unirme');

    await page.getByRole('button', { name: 'Enviar solicitud' }).click();

    const nameInput = page.getByLabel(/Nombre de la persona adulta de contacto/);
    const emailInput = page.getByLabel('Correo electrónico');
    const phoneInput = page.getByLabel('Teléfono');
    const privacyCheckbox = page.getByLabel(/He leído y acepto el aviso de privacidad/);

    await expect(nameInput).toHaveAttribute('aria-invalid', 'true');
    await expect(emailInput).toHaveAttribute('aria-invalid', 'true');
    await expect(phoneInput).toHaveAttribute('aria-invalid', 'true');
    await expect(privacyCheckbox).toHaveAttribute('aria-invalid', 'true');

    // Asociación aria-describedby con mensajes de error role="alert"
    const nameDesc = await nameInput.getAttribute('aria-describedby');
    expect(nameDesc).toBeTruthy();
    await expect(page.locator(`#${nameDesc}`)).toHaveAttribute('role', 'alert');
    await expect(page.locator(`#${nameDesc}`)).toContainText('Indica el nombre');

    // Email con formato inválido y teléfono demasiado corto
    await nameInput.fill('Laura Gómez (sintético)');
    await emailInput.fill('correo-invalido');
    await phoneInput.fill('1234');
    await page.getByRole('button', { name: 'Enviar solicitud' }).click();

    await expect(emailInput).toHaveAttribute('aria-invalid', 'true');
    await expect(phoneInput).toHaveAttribute('aria-invalid', 'true');
    await expect(page.getByText('Introduce una dirección de correo electrónico válida.')).toBeVisible();
    await expect(page.getByText('Introduce un teléfono válido con al menos 9 dígitos.')).toBeVisible();
  });

  test('registra una solicitud válida en «Quiero unirme» y muestra confirmación', async ({
    page
  }) => {
    await page.goto('/quiero-unirme');

    await page.getByLabel(/Nombre de la persona adulta de contacto/).fill('Marta Ruiz (sintético)');
    await page.getByLabel('Correo electrónico').fill('marta.sintetico@example.org');
    await page.getByLabel(/Categoría o área de interés/).selectOption('base');
    await page.getByLabel(/He leído y acepto el aviso de privacidad/).check();

    await page.getByRole('button', { name: 'Enviar solicitud' }).click();

    await expect(page.getByRole('heading', { name: 'Solicitud enviada correctamente' })).toBeVisible();
    await expect(page.getByText('Estado inicial: Recibida')).toBeVisible();
    await expect(page.getByText(/Referencia: sol-/)).toBeVisible();
  });
});
