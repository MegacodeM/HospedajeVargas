const { chromium, expect } = require('@playwright/test')
const { default: AxeBuilder } = require('@axe-core/playwright')
const { resolve } = require('node:path')
const { mkdir } = require('node:fs/promises')
const baseURL = process.env.HV_DEMO_URL
if (!/^https:\/\/127\.0\.0\.1:\d+\/$/.test(baseURL || '')) throw new Error('Se requiere la demo HTTPS local.')
const output = resolve(__dirname,'../../docs/evidencias/t24/rediseno-admin')
async function run() {
  await mkdir(output,{recursive:true})
  const browser = await chromium.launch()
  try {
    const context = await browser.newContext({baseURL,ignoreHTTPSErrors:true,locale:'es-PE',viewport:{width:1648,height:928}})
    const page = await context.newPage()
    const errors = []
    page.on('pageerror',error => errors.push(error.message))
    const reports = new Map()
    page.on('response',async response => {
      const url = new URL(response.url())
      if(response.ok() && url.pathname.includes('/admin/reports/')) {
        const key = [url.pathname.split('/').pop(),url.searchParams.get('from'),url.searchParams.get('to')].join('/')
        try { reports.set(key,await response.json()) } catch { /* Cancelación al navegar. */ }
      }
    })
    await page.goto('/login')
    await page.getByLabel('Correo electrónico').fill('admin@demo.test')
    await page.getByLabel('Contraseña',{exact:true}).fill(process.env.HV_ADMIN_PASS)
    await page.getByRole('button',{name:'Iniciar sesión'}).click()
    await expect(page.locator('.ad-home')).toBeVisible({timeout:30000})
    await expect(page.locator('.rx-ring')).toBeVisible()
    await expect(page.locator('.ad-bars')).toBeVisible()
    await expect(page.locator('.ad-recent li').first()).toBeVisible()
    await page.evaluate(()=>document.fonts.ready)
    const day = await page.evaluate(()=>new Intl.DateTimeFormat('en-CA',{timeZone:'America/Lima',year:'numeric',month:'2-digit',day:'2-digit'}).format(new Date()))
    const tomorrow = new Date(Date.parse(day+'T00:00:00Z')+86400000).toISOString().slice(0,10)
    const count = reports.get(['reservations',day,tomorrow].join('/')).groups.reduce((sum,g)=>sum+g.count,0)
    const net = reports.get(['revenue',day,tomorrow].join('/')).net
    await expect(page.locator('.rx-kpis b').first()).toHaveText(String(count))
    await expect(page.locator('.rx-kpis b').last()).toHaveText('S/ '+net)
    for (const [width,height] of [[1648,928],[1440,900],[1366,768],[1280,720],[1024,768],[768,1024],[390,844],[360,800]]) {
      await page.setViewportSize({width,height})
      await expect.poll(()=>page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true)
      await page.screenshot({path:resolve(output,'admin-'+width+'.png'),fullPage:width<=768,animations:'disabled'})
      if ([1648,768,360].includes(width)) {
        const results = await new AxeBuilder({page}).withTags(['wcag2a','wcag2aa','wcag21aa']).analyze()
        const violations=results.violations.map(v=>({id:v.id,nodes:v.nodes.map(n=>n.target)}))
        console.log(width,JSON.stringify(violations))
        expect(violations).toEqual([])
      }
    }
    const menu=page.getByRole('button',{name:'Menú',exact:true})
    await menu.focus()
    await page.keyboard.press('Enter')
    await expect(page.getByRole('dialog')).toBeVisible()
    await page.keyboard.press('Escape')
    await expect(menu).toBeFocused()
    await page.setViewportSize({width:1648,height:928})
    const range=page.getByRole('combobox',{name:'Periodo de ingresos mensuales'})
    for (const months of [3,6]) {
      await range.selectOption(String(months))
      await expect(page.locator('.ad-month-values dl div')).toHaveCount(months)
      await page.locator('.ad-month-values summary').click()
      for (const row of await page.locator('.ad-month-values dl div').all()) {
        const month=await row.locator('dt').innerText()
        const start=month+'-01'
        const end=month===day.slice(0,7)?tomorrow:new Date(Date.UTC(Number(month.slice(0,4)),Number(month.slice(5)),1)).toISOString().slice(0,10)
        await expect(row.locator('dd')).toHaveText('S/ '+reports.get(['revenue',start,end].join('/')).net)
      }
      await page.locator('.ad-month-values summary').click()
    }
    for (const [name,path] of [['Gestionar habitaciones','/admin/habitaciones'],['Nueva reserva','/admin/recepcion/reservas/nueva'],['Asignar limpieza','/admin/recepcion/limpieza'],['Editar página web','/admin/web']]) {
      await page.locator('.rx-quick').getByRole('link',{name,exact:true}).click()
      await expect(page).toHaveURL(baseURL.slice(0,-1)+path)
      await expect(page.locator('main h1')).toBeVisible()
      await page.getByRole('link',{name:'Dashboard',exact:true}).click()
    }
    for (const [name,path] of [['Clientes','/admin/clientes'],['Fotos de habitaciones','/admin/habitaciones'],['Personal','/admin/usuarios'],['Pagos','/admin/pagos'],['Reportes','/admin/reportes'],['Portada principal','/admin/web#portada']]) {
      await page.getByRole('navigation',{name:'Navegación administrativa'}).getByRole('link',{name,exact:true}).click()
      await expect(page).toHaveURL(baseURL.slice(0,-1)+path)
      await expect(page.locator('main h1')).toBeVisible()
    }
    await expect(page.locator('#portada')).toBeVisible({timeout:20000})
    await expect(page.locator('#portada')).toBeFocused()
    expect(errors).toEqual([])
    console.log('Ocho resoluciones, reportes, enlaces administrativos, teclado y accesibilidad verificados.')
  } finally {await browser.close()}
}
run().catch(error=>{console.error(error.message);process.exitCode=1})
