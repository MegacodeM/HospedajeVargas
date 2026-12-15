// Recorrido de solo lectura de la demo, salvo inicio y cierre de la propia sesión.
const { chromium, expect } = require('@playwright/test')
const AxeBuilder = require('@axe-core/playwright').default
const { mkdir, writeFile } = require('node:fs/promises')
const path = require('node:path')
const out = path.resolve(__dirname, '../../docs/evidencias/t24/rediseno-portal')
const baseURL = process.env.HV_DEMO_URL
if (!/^https:\/\/127\.0\.0\.1:\d+\/$/.test(baseURL || '')) throw new Error('Se requiere la URL local de la demo.')

async function run() {
  await mkdir(out, { recursive: true })
  const browser = await chromium.launch()
  try {
    const context = await browser.newContext({ baseURL, ignoreHTTPSErrors: true, locale: 'es-PE' })
    const page = await context.newPage()
    const results = []
    async function capture(view, width, height, audit = true) {
      await page.setViewportSize({ width, height })
      await page.evaluate(async () => {
        await document.fonts.ready
        await Promise.all([...document.images].filter(img => img.getBoundingClientRect().top < innerHeight).map(img => img.decode()))
      })
      const overflow = await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)
      expect(overflow).toBeLessThanOrEqual(0)
      await page.screenshot({ path: path.join(out, view + '-' + width + '.png'), fullPage: width < 1000 })
      const checks = audit ? await new AxeBuilder({ page }).analyze() : null
      results.push({ view, width, height, overflow, violations: checks?.violations.map(v => ({ id: v.id, impact: v.impact, elements: v.nodes.map(n => n.target) })) })
      await writeFile(path.join(out, 'comprobaciones.json'), JSON.stringify(results, null, 2))
    }
    await page.goto('/')
    await expect(page.locator('.featured .room-card')).toHaveCount(4)
    for (const width of [1648, 360, 390, 768, 1024, 1440, 1920]) {
      await capture('portal', width, width < 600 ? 844 : 928, [360, 768, 1648].includes(width))
    }
    const day = n => { const d = new Date(); d.setUTCDate(d.getUTCDate() + n); return d.toISOString().slice(0,10) }
    await page.getByLabel('Fecha de ingreso').fill(day(8))
    await page.getByLabel('Fecha de salida').fill(day(10))
    await page.getByRole('button', { name: 'Buscar disponibilidad' }).click()
    await expect(page.getByRole('heading', { name: 'Habitaciones disponibles' })).toBeVisible({ timeout: 30000 })
    await expect(page.locator('.room-card').first()).toBeVisible()
    await capture('disponibilidad',768,928)
    await page.getByRole('link', { name: /Seleccionar/ }).first().click()
    await expect(page.getByRole('heading', { name: 'Revisa tu cotización' })).toBeVisible()
    await expect(page.getByRole('heading', { name: 'Condiciones de tu estancia' })).toBeVisible()
    await capture('cotizacion',390,844)
    await page.goto('/')
    await page.getByRole('link', { name: 'Reservar Habitación Individual', exact: true }).click()
    await expect(page.getByRole('heading', { name: 'Reservar esta habitación' })).toBeVisible()
    await page.getByLabel('Fecha de llegada').fill(day(8))
    await page.getByLabel('Fecha de salida').fill(day(10))
    await page.getByRole('button', { name: 'Buscar habitaciones' }).click()
    await expect(page.getByRole('heading', { name: 'Revisa tu cotización' })).toBeVisible()
    await page.goto('/login')
    await expect(page.getByLabel('Correo electrónico')).toBeVisible()
    await capture('acceso',390,844)
    await page.getByLabel('Correo electrónico').fill('cliente@demo.test')
    await page.getByLabel('Contraseña', { exact: true }).fill(process.env.HV_DEMO_CUSTOMER_PASSWORD)
    await page.getByRole('button', { name: 'Iniciar sesión' }).click()
    await page.waitForURL(baseURL)
    await page.setViewportSize({ width:1648, height:928 })
    await page.getByRole('button', { name: 'Cliente demostración' }).click()
    await capture('cuenta',1648,928)
    await page.getByRole('link', { name: 'Mis reservas' }).click()
    await expect(page.locator('.reservation-row').first()).toBeVisible()
    await capture('mis-reservas',1648,928)
    await capture('mis-reservas',390,844)
    await page.locator('.reservation-row').filter({ hasText: 'CONFIRMADA' }).getByRole('link').first().click()
    await expect(page.getByRole('heading', { name: 'Resumen' })).toBeVisible()
    await capture('detalle',390,844)
    await page.getByRole('link', { name: 'Ver constancia interna' }).first().click()
    await expect(page.locator('.receipt')).toBeVisible()
    await capture('constancia',390,844)
    await page.goto('/notificaciones')
    await expect(page.getByRole('heading', { name: 'Notificaciones' })).toBeVisible()
    await capture('notificaciones',390,844)
    await page.getByRole('button', { name: 'Abrir menú' }).click()
    await page.getByRole('button', { name: 'Cliente demostración' }).click()
    await page.getByRole('button', { name: 'Cerrar sesión' }).click()
    await page.waitForURL(baseURL)
    console.log('Capturas, consulta de disponibilidad y recorrido CUSTOMER completados.')
  } finally { await browser.close() }
}
run().catch(e => { console.error(e.message); process.exitCode = 1 })
