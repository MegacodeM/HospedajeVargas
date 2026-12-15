import AxeBuilder from '@axe-core/playwright'
import { test, expect, type Page } from '@playwright/test'
import { randomUUID } from 'node:crypto'
import { mkdir, writeFile } from 'node:fs/promises'
import { resolve } from 'node:path'

async function login(page: Page, email: string, password: string) {
  await page.goto('/login')
  await page.getByLabel('Correo electrónico').fill(email)
  await page.getByLabel('Contraseña', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Iniciar sesión' }).click()
  await expect(page).not.toHaveURL(/\/login$/)
}

test('axe: portal y paneles de los cuatro roles', async ({ page, browser }) => {
  test.setTimeout(180_000)
  const output = resolve(process.env.E2E_A11Y_EVIDENCE_DIR || '../docs/evidencias/t24/accesibilidad')
  await mkdir(output, { recursive: true })
  const findings: { view: string; width: number; violations: { id: string; impact: string | null | undefined; count: number }[] }[] = []
  async function scan(target: Page, view: string) {
    await expect(target.getByRole('heading', { level: 1 })).toBeVisible()
    for (const width of [360, 768, 1440]) {
      await target.setViewportSize({ width, height: 900 })
      await expect.poll(()=>target.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true)
      await target.emulateMedia({reducedMotion:'reduce'})
      const result = await new AxeBuilder({ page: target }).analyze()
      findings.push({ view, width, violations: result.violations.map(v => ({ id: v.id, impact: v.impact, count: v.nodes.length })) })
    }
    // Reflow equivalente a 1280 px al 400 %, sin desenfoque disponible.
    await target.setViewportSize({width:320,height:720})
    await target.addStyleTag({content:'* { backdrop-filter:none !important; -webkit-backdrop-filter:none !important }'})
    await expect(target.getByRole('heading',{level:1})).toBeVisible()
    await expect.poll(()=>target.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true)
    const fallback = await new AxeBuilder({page:target}).analyze()
    findings.push({view,width:320,violations:fallback.violations.map(v=>({id:v.id,impact:v.impact,count:v.nodes.length}))})
    const publicLayout = view === 'portal' || view === 'CUSTOMER'
    const menu = publicLayout ? target.locator('button[aria-controls="portal-nav"]') : target.getByRole('button',{name:'Menú',exact:true})
    for (let step=0; step<60 && !await menu.evaluate(el=>el===document.activeElement); step++) {
      await target.keyboard.press('Tab')
    }
    await expect(menu).toBeFocused()
    await target.keyboard.press('Enter')
    await expect(menu).toHaveAttribute('aria-expanded','true')
    await target.keyboard.press('Tab')
    await target.keyboard.press('Escape')
    await expect(menu).toHaveAttribute('aria-expanded','false')
    await expect(menu).toBeFocused()
  }
  try {
    await page.goto('/')
    await scan(page, 'portal')
    await login(page, 'admin@example.test', process.env.E2E_ADMIN_PASSWORD!)
    await page.goto('/admin')
    await expect(page.getByRole('heading', { name: /Bienvenido/ })).toBeVisible()
    await scan(page, 'ADMIN')
    const password = `Hv-${randomUUID()}-Aa9!`
    for (const [role, path] of [['RECEPTIONIST', '/receptionist'], ['HOUSEKEEPING', '/housekeeping']] as const) {
      const email = `${randomUUID()}@example.test`
      const status = await page.evaluate(async ({ email, password, role }) => {
        const csrf = await (await fetch('/api/v1/auth/csrf')).json() as { requestToken: string }
        return (await fetch('/api/v1/admin/users', { method: 'POST', headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf.requestToken }, body: JSON.stringify({ name: 'Personal sintético', email, password, role }) })).status
      }, { email, password, role })
      expect(status).toBe(201)
      const context = await browser.newContext()
      const member = await context.newPage()
      await login(member, email, password)
      await member.goto(path)
      await scan(member, role)
      await context.close()
    }
    const customer = await browser.newContext()
    const visitor = await customer.newPage()
    await visitor.goto('/registro')
    const email = `${randomUUID()}@example.test`
    await visitor.getByLabel('Nombre completo').fill('Cliente sintético')
    await visitor.getByLabel('Correo electrónico').fill(email)
    await visitor.getByLabel('Contraseña', { exact: true }).fill(password)
    await visitor.getByRole('button', { name: 'Crear cuenta' }).click()
    await expect(visitor.getByText('Tu cuenta fue creada.')).toBeVisible()
    await login(visitor, email, password)
    await scan(visitor, 'CUSTOMER')
    await customer.close()
  } finally {
    await writeFile(resolve(output, 'axe-vistas-listas.json'), JSON.stringify(findings, null, 2))
  }
  expect(findings.flatMap(f => f.violations.filter(v => v.impact === 'critical'))).toEqual([])
})
