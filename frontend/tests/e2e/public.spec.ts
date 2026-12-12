import { test, expect } from '@playwright/test'
import { randomUUID } from 'node:crypto'
import { mkdir } from 'node:fs/promises'
import { resolve } from 'node:path'

const evidence = resolve(process.env.E2E_EVIDENCE_DIR || '../docs/evidencias/t19')
test('portal y catálogo reales, detalle, errores y diseño responsive', async ({ page }) => {
  await mkdir(evidence, { recursive: true })
  await page.goto('/')
  await expect(page.getByRole('heading', { name: 'Nuestras habitaciones' })).toBeVisible()
  await page.keyboard.press('Tab')
  await expect(page.getByRole('link', { name: 'Saltar al contenido' })).toBeFocused()
  await page.keyboard.press('Enter')
  await expect(page.locator('#main')).toBeFocused()
  await page.goto('/')
  await expect(page.getByRole('heading', { name: 'Nuestras habitaciones' })).toBeVisible()
  await expect(page.getByText('Habitación sintética').first()).toBeVisible()
  await expect(page.getByText('El catálogo no confirma disponibilidad.')).toBeVisible()
  await expect.poll(() => page.locator('.room-card img').first().evaluate((img: HTMLImageElement) => img.complete && img.naturalWidth > 0)).toBe(true)
  for (const width of [360, 768, 1440]) {
    await page.setViewportSize({ width, height: 900 })
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
    await page.screenshot({ path: resolve(evidence, `portal-${width}.png`), fullPage: true })
  }
  await page.getByRole('link', { name: 'Ver catálogo completo' }).click()
  await expect(page).toHaveURL(/\/habitaciones$/)
  await page.getByRole('link', { name: 'Ver detalle: Habitación sintética' }).first().click()
  await expect(page.getByRole('heading', { name: 'Habitación sintética', level: 1 })).toBeVisible()
  await expect(page.getByText('Precio referencial por noche', { exact: false })).toBeVisible()
  await page.goto('/habitaciones/00000000-0000-4000-8000-000000000000')
  await expect(page.getByRole('alert')).toContainText('No encontramos')
})
test('registro, acceso, persistencia, protección y cierre de sesión con backend real', async ({ page }) => {
  await mkdir(evidence, { recursive: true })
  await page.goto('/admin')
  await expect(page).toHaveURL(/\/login$/)
  await page.screenshot({ path: resolve(evidence, 'autenticacion.png'), fullPage: true })
  await page.getByLabel('Correo electrónico').fill(`${randomUUID()}@example.test`)
  await page.getByLabel('Contraseña', { exact: true }).fill(`Hv-${randomUUID()}-Aa9!`)
  await page.getByRole('button', { name: 'Iniciar sesión' }).click()
  await expect(page.getByRole('alert')).toContainText('incorrectos')
  await page.getByRole('link', { name: 'Regístrate' }).click()
  const email = `${randomUUID()}@example.test`; const password = `Hv-${randomUUID()}-Aa9!`
  await page.getByLabel('Nombre completo').fill('Cliente sintético')
  await page.getByLabel('Correo electrónico').fill(email)
  await page.getByLabel('Contraseña', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Crear cuenta' }).click()
  await expect(page.getByText('Tu cuenta fue creada.')).toBeVisible()
  await page.getByRole('link', { name: 'Iniciar sesión' }).last().click()
  await page.getByLabel('Correo electrónico').fill(email)
  await page.getByLabel('Contraseña', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Iniciar sesión' }).click()
  await expect(page).toHaveURL(/\/$/)
  await expect(page.getByText('Cliente sintético')).toBeVisible()
  await page.reload(); await expect(page.getByText('Cliente sintético')).toBeVisible()
  await page.goto('/admin'); await expect(page).toHaveURL(/\/$/)
  await expect(page.getByRole('heading', { name: 'Nuestras habitaciones' })).toBeVisible()
  await page.getByRole('button', { name: 'Cerrar sesión' }).click()
  await expect(page.getByRole('link', { name: 'Iniciar sesión' })).toBeVisible()
  await page.goto('/admin'); await expect(page).toHaveURL(/\/login$/)
})
test('muestra el bloqueo temporal sin revelar datos de la cuenta', async ({ page }) => {
  await page.goto('/login')
  const email = `${randomUUID()}@example.test`; const password = `Hv-${randomUUID()}-Aa9!`
  await page.getByLabel('Correo electrónico').fill(email)
  await page.getByLabel('Contraseña', { exact: true }).fill(password)
  for (let attempt = 0; attempt < 6; attempt++) {
    await page.getByRole('button', { name: 'Iniciar sesión' }).click()
    if (attempt < 5) await expect(page.getByRole('alert')).toContainText('incorrectos')
  }
  await expect(page.getByRole('alert')).toContainText('Demasiados intentos')
  await expect(page.getByRole('alert')).toContainText('segundos')
})
