const {chromium,expect} = require('@playwright/test')
const AxeBuilder = require('@axe-core/playwright').default
const {mkdir,writeFile} = require('node:fs/promises')
const {resolve} = require('node:path')
const baseURL = process.env.HV_DEMO_URL
const output = resolve(__dirname,'../../docs/evidencias/t24/rediseno-limpieza')
if (!/^https:\/\/127\.0\.0\.1:\d+\/$/.test(baseURL || '')) throw new Error('Se requiere la demo HTTPS local.')

async function run() {
  const browser=await chromium.launch()
  try {
    await mkdir(output,{recursive:true})
    const context=await browser.newContext({baseURL,ignoreHTTPSErrors:true,locale:'es-PE',viewport:{width:1600,height:900}})
    const page=await context.newPage()
    await page.goto('/login')
    await page.getByLabel('Correo electrónico').fill('limpieza@demo.test')
    await page.getByLabel('Contraseña',{exact:true}).fill(process.env.HV_CLEAN_PASS)
    await page.getByRole('button',{name:'Iniciar sesión'}).click()
    await expect(page.locator('.hk-list')).toBeVisible({timeout:25000})
    const expected=await page.evaluate(async()=>{
      async function load(n){ const r=await fetch('/api/v1/housekeeping/tasks?page='+n+'&pageSize=20'); if(!r.ok) throw new Error('Error al consultar mis tareas');return r.json() }
      const first=await load(1), tasks=[...first.items]
      for(let n=2;n<=Math.ceil(first.total/first.pageSize);n++) tasks.push(...(await load(n)).items)
      const fmt=new Intl.DateTimeFormat('en-CA',{timeZone:'America/Lima',year:'numeric',month:'2-digit',day:'2-digit'})
      const closed=tasks.filter(t=>t.status==='COMPLETADA')
      return [first.total,closed.length,tasks.filter(t=>t.status==='PENDIENTE').length,new Set(closed.filter(t=>t.completedAt && fmt.format(new Date(t.completedAt))===fmt.format(new Date())).map(t=>t.roomId)).size].map(String)
    })
    await expect(page.locator('.rx-kpis b')).toHaveText(expected)
    await page.evaluate(async()=>{await document.fonts.ready;const bg=new Image();bg.src='/images/dashboard/patio-recepcion.webp';await bg.decode()})
    const checks=[]
    async function audit(view,width) {
      const report=await new AxeBuilder({page}).withTags(['wcag2a','wcag2aa','wcag21aa']).analyze()
      const issues=report.violations.map(v=>({id:v.id,targets:v.nodes.map(n=>n.target)}))
      console.log(view,width,JSON.stringify(issues))
      expect(issues).toEqual([])
      checks.push({view,width,violations:issues.length})
    }
    for (const [width,height] of [[1600,900],[1440,900],[1366,768],[1280,720],[1024,768],[768,1024],[390,844],[360,800]]) {
      await page.setViewportSize({width,height})
      await expect.poll(()=>page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true)
      await page.screenshot({path:resolve(output,'limpieza-'+width+'.png'),fullPage:width<=768})
      if([1600,768,360].includes(width)) await audit('Dashboard',width)
    }
    const menu=page.getByRole('button',{name:'Menú',exact:true})
    await menu.focus()
    await page.keyboard.press('Enter')
    await expect(page.getByRole('dialog')).toBeVisible()
    await page.screenshot({path:resolve(output,'menu-360.png')})
    await audit('Menú',360)
    await page.keyboard.press('Escape')
    await expect(menu).toBeFocused()
    for (const [name,title] of [['Mis tareas','Mis tareas'],['Habitaciones','Mis habitaciones asignadas'],['Reportes','Reportes de limpieza']]) {
      await menu.click()
      await page.getByRole('dialog').getByRole('link',{name,exact:true}).click()
      await expect(page.getByRole('heading',{name:title,exact:true})).toBeVisible()
      await expect.poll(()=>page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true)
    }
    await page.getByRole('link',{name:/Notificaciones/}).click()
    await expect(page.getByRole('heading',{name:'Mis notificaciones'})).toBeVisible()
    await writeFile(resolve(output,'verificacion.json'),JSON.stringify({resoluciones:8,kpis:expected,axe:checks},null,2)+'\n')
    console.log('KPIs comprobados, capturas y navegación verificadas.')
  } finally { await browser.close() }
}
run().catch(error=>{console.error(error.message);process.exitCode=1})
