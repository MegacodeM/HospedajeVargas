import { test, expect } from '@playwright/test'
import { mkdir } from 'node:fs/promises'
import { resolve } from 'node:path'

test.skip(process.env.E2E_OFFLINE !== '1', 'Esta prueba requiere el backend deliberadamente detenido.')
test('muestra un error recuperable y conserva el diseño sin backend', async ({ page }) => {
  const evidence = resolve(process.env.E2E_EVIDENCE_DIR || '../docs/evidencias/t19')
  await mkdir(evidence, { recursive: true })
  for (const width of [360, 768, 1440]) {
    await page.setViewportSize({ width, height: 900 })
    await page.goto('/')
    await expect(page.getByRole('alert').first()).toBeVisible()
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
    await page.screenshot({ path: resolve(evidence, `portal-sin-backend-${width}.png`), fullPage: true })
  }
  await page.goto('/login')
  await expect(page.getByRole('heading', { name: 'Bienvenido de nuevo' })).toBeVisible()
  await page.screenshot({ path: resolve(evidence, 'acceso-sin-backend.png'), fullPage: true })
})
