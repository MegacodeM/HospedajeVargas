const {chromium, expect} = require('@playwright/test')
const baseURL = process.env.HV_DEMO_URL
if (!/^https:\/\/127\.0\.0\.1:\d+\/$/.test(baseURL || '')) throw new Error('Se requiere la demo HTTPS local.')
async function run() {
  const browser = await chromium.launch()
  try {
    for (const [account, secret, home, notifications] of [
      ['admin','HV_ADMIN_PASS','admin','/admin/notificaciones'],
      ['recepcion','HV_RECEPTION_PASS','receptionist','/receptionist/notificaciones'],
      ['limpieza','HV_CLEAN_PASS','housekeeping','/housekeeping/notificaciones'],
      ['cliente','HV_CLIENT_PASS','','/notificaciones'],
    ]) {
      const context = await browser.newContext({baseURL,ignoreHTTPSErrors:true})
      try {
        const page = await context.newPage()
        await page.goto('/login')
        await page.getByLabel('Correo electrónico').fill(account+'@demo.test')
        await page.getByLabel('Contraseña',{exact:true}).fill(process.env[secret])
        await page.getByRole('button',{name:'Iniciar sesión'}).click()
        await expect(page).toHaveURL(baseURL+home,{timeout:20000})
        await expect(page.locator(account === 'admin' ? '.ad-shell' : account === 'recepcion' ? '.rx-shell:not(.ad-shell):not(.hk-shell)' : home ? '.hk-shell' : '.portal')).toBeVisible()
        if (account !== 'recepcion') await expect(page.locator('.rx-shell:not(.ad-shell):not(.hk-shell)')).toHaveCount(0)
        if (account==='admin') {
          await page.goto('/admin/recepcion')
          await expect(page.getByRole('heading',{name:'Tablero operativo'})).toBeVisible()
          await page.goto('/admin/recepcion/reservas')
          await expect(page.getByRole('combobox',{name:/Estado/})).toHaveValue('')
        }
        const response = page.waitForResponse(r => r.url().includes('/api/v1/me/notifications?') && r.status()===200)
        await page.goto(notifications)
        await response
        await expect(page.getByRole('heading',{name:/notificaciones/i}).first()).toBeVisible()
        if (account !== 'recepcion') await expect(page.locator('.rx-shell:not(.ad-shell):not(.hk-shell)')).toHaveCount(0)
        console.log(account+': layout y avisos compartidos verificados.')
      } finally {await context.close()}
    }
  } finally {await browser.close()}
}
run().catch(e=>{console.error(e.message);process.exitCode=1})
