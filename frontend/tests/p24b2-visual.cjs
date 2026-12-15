const { chromium, expect } = require('@playwright/test')
const AxeBuilder = require('@axe-core/playwright').default
const fs = require('node:fs/promises')
const path = require('node:path')
const output = path.resolve(__dirname, '../../docs/evidencias/t24/rediseno-recepcion')
const baseURL = process.env.HV_DEMO_URL
if (!/^https:\/\/127\.0\.0\.1:\d+\/$/.test(baseURL || '')) throw new Error('Se requiere la demo HTTPS local.')

async function run() {
  const browser = await chromium.launch()
  try {
    await fs.mkdir(output,{recursive:true})
    const context = await browser.newContext({ baseURL, ignoreHTTPSErrors:true, locale:'es-PE', viewport:{width:1648,height:928} })
    const page = await context.newPage()
    const results = []
    async function capture(name,width,height,scan=true) {
      await page.setViewportSize({width,height})
      await page.evaluate(async () => {
        await document.fonts.ready
        await Promise.all([...document.images].filter(i => i.offsetWidth).map(i => i.decode()))
        const bg = new Image(); bg.src='/images/dashboard/patio-recepcion.webp'; await bg.decode()
      })
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
      await page.screenshot({path:path.join(output,name+'-'+width+'.png'),fullPage:width<1000})
      const violations = scan ? (await new AxeBuilder({page}).analyze()).violations.map(v => ({id:v.id,impact:v.impact,nodes:v.nodes.map(n => n.target)})) : undefined
      results.push({name,width,height,overflow:false,violations})
      await fs.writeFile(path.join(output,'comprobaciones.json'),JSON.stringify(results,null,2))
    }
    await page.goto('/login')
    await page.getByLabel('Correo electrónico').fill('recepcion@demo.test')
    await page.getByLabel('Contraseña',{exact:true}).fill(process.env.HV_DEMO_RECEPTION_PASSWORD)
    await page.getByRole('button',{name:'Iniciar sesión'}).click()
    await expect(page.locator('.rx-ring')).toBeVisible({timeout:30000})
    const data = await page.evaluate(async () => {
      const res = await fetch('/api/v1/operations/board?page=1&pageSize=20')
      const notices = await fetch('/api/v1/me/notifications?page=1&pageSize=1&unread=true')
      return {total:(await res.json()).total,unread:(await notices.json()).total}
    })
    await expect(page.locator('.rx-ring b')).toHaveText(String(data.total))
    await expect(page.locator('.rx-notice')).toHaveAccessibleName('Notificaciones, '+data.unread+' sin leer')
    for (const w of [1648,1440,1920,1024,768,390,360]) await capture('recepcion',w,w<600?844:928,[1648,768,360].includes(w))
    const menu = page.getByRole('button',{name:'Menú',exact:true})
    await menu.focus(); await page.keyboard.press('Enter')
    const drawer = page.getByRole('dialog',{name:'Menú de recepción'})
    await expect(drawer).toBeVisible()
    for(let i=0;i<14;i++) {await page.keyboard.press('Tab'); expect(await drawer.evaluate(el=>el.contains(document.activeElement) || document.activeElement===document.body)).toBe(true)}
    await capture('menu',360,844)
    await page.keyboard.press('Escape'); await expect(drawer).not.toBeVisible(); await expect(menu).toBeFocused()
    await page.setViewportSize({width:1648,height:928})
    await menu.click(); await expect(page.locator('.rx-sidebar')).not.toBeVisible(); await menu.click()
    await page.getByRole('button',{name:'Cuenta de recepción'}).click(); await expect(page.getByRole('link',{name:'Ver sitio público'})).toBeVisible()
    await page.keyboard.press('Escape')
    const actions = [['Registrar Check-in','ingresos','CONFIRMADA'],['Registrar Check-out','salidas','CHECK_IN'],['Nueva reserva','reservas/nueva'],['Asignar limpieza','limpieza']]
    for(const [label,route,status] of actions) {
      await page.locator('.rx-quick').getByRole('link',{name:label,exact:true}).click()
      await expect(page).toHaveURL(baseURL+'receptionist/'+route)
      if(status) await expect(page.getByRole('combobox',{name:/Estado/})).toHaveValue(status)
      await expect(page.getByRole('heading',{level:1})).toBeVisible()
      if(!status) await capture(route==='limpieza'?'limpieza':'nueva-reserva',390,844)
      await page.goto('/receptionist')
      await expect(page.locator('.rx-ring')).toBeVisible()
    }
    await page.setViewportSize({width:1648,height:928})
    await page.locator('.rx-stays a').first().click()
    await expect(page.getByRole('button',{name:'Registrar check-out'})).toBeVisible()
    await capture('estancia',768,928)
    await page.goto('/receptionist')
    await page.setViewportSize({width:1648,height:928})
    for(const label of ['Reservas','Check-in / Check-out','Disponibilidad','Asignar limpieza','Incidencias','Notificaciones','Dashboard']) {
      await page.locator('.rx-sidebar nav').getByRole('link',{name:label,exact:true}).click()
      await expect(page.getByRole('heading',{level:1})).toBeVisible()
    }
    await page.getByRole('link',{name:'Ver tablero operativo'}).click()
    await expect(page.getByLabel('Fecha de agenda')).toBeVisible()
    await page.locator('.rx-signout').filter({visible:true}).click()
    await expect(page).toHaveURL(baseURL)
    console.log('Navegación de recepción, cuatro acciones, check-out, drawer y cierre verificados.')
  } finally { await browser.close() }
}
run().catch(e=>{ console.error(e.message); process.exitCode=1 })
