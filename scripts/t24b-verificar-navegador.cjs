const { chromium } = require('../frontend/node_modules/@playwright/test')

async function run() {
  const url = process.argv[2]
  if (!/^https:\/\/127\.0\.0\.1:\d+\/$/.test(url || '')) throw new Error('Se requiere la URL local HTTPS de demostración.')
  const browser = await chromium.launch({ headless: true })
  try {
    const context = await browser.newContext({ ignoreHTTPSErrors: true })
    const page = await context.newPage()
    await page.goto(url)
    await page.getByRole('heading', { name: 'Nuestras habitaciones' }).waitFor()
    await page.locator('.room-card img').first().waitFor()
    const imageReady = await page.locator('.room-card img').first().evaluate(img => img.complete && img.naturalWidth > 0)
    if (!imageReady) throw new Error('La imagen del catálogo no cargó en el navegador.')
    await page.getByRole('link', { name: 'Ver catálogo completo' }).click()
    await page.waitForURL('**/habitaciones')
    console.log('Chromium: portal, catálogo e imagen cargados en HTTPS local.')
  } finally { await browser.close() }
}
run().catch(error => { console.error(error.message); process.exitCode = 1 })
