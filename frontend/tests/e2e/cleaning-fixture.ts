import { expect, type Page } from '@playwright/test'
import { randomUUID } from 'node:crypto'
export function date(offset: number) { const local = new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Lima', year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date()); const d = new Date(`${local}T12:00:00Z`); d.setUTCDate(d.getUTCDate() + offset); return d.toISOString().slice(0, 10) }
export async function login(page: Page, email: string, password: string) { await page.goto('/login'); await page.getByLabel('Correo electrónico').fill(email); await page.getByLabel('Contraseña', { exact: true }).fill(password); const response = page.waitForResponse(r=>r.url().endsWith('/auth/login') && r.request().method()==='POST'); await page.getByRole('button', { name: 'Iniciar sesión' }).click(); expect((await response).status()).toBe(200); await expect(page).not.toHaveURL(/\/login$/) }
export async function createStaff(page: Page) { await login(page, 'admin@example.test', process.env.E2E_ADMIN_PASSWORD!); const pass = `Hv-${randomUUID()}-Aa9!`; const reception = `${randomUUID()}@example.test`; const first = `${randomUUID()}@example.test`; const other = `${randomUUID()}@example.test`; const results = await page.evaluate(async ({ pass, reception, first, other }) => { async function create(email: string, role: string, name: string) { const csrf = await (await fetch('/api/v1/auth/csrf')).json() as {requestToken:string}; return (await fetch('/api/v1/admin/users', {method:'POST',headers:{'Content-Type':'application/json','X-CSRF-TOKEN':csrf.requestToken},body:JSON.stringify({name,email,password:pass,role})})).status } return [await create(reception,'RECEPTIONIST','Recepción sintética'),await create(first,'HOUSEKEEPING','Limpieza primera'),await create(other,'HOUSEKEEPING','Limpieza segunda')] }, {pass,reception,first,other}); expect(results).toEqual([201,201,201]); await page.getByRole('button', {name:'Cerrar sesión'}).click(); await page.getByRole('button',{name:'Cuenta',exact:true}).click(); await expect(page.getByRole('link', {name:'Iniciar sesión'}).first()).toBeVisible(); await login(page,reception,pass); return { pass, first, other, reception } }

export async function paidReservation(page:Page, offset=0) {
  await page.goto('/receptionist/reservas/nueva')
  await page.getByLabel('Llegada').fill(date(offset))
  await page.getByLabel('Salida').fill(date(offset+1))
  await page.getByLabel('Huéspedes').fill('1')
  await page.getByRole('button',{name:'Buscar disponibilidad'}).click()
  await page.getByRole('button',{name:'Cotizar'}).first().click()
  await page.getByLabel('Huésped',{exact:true}).fill('Huésped sintético')
  await page.getByLabel('Correo',{exact:true}).fill('guest@example.test')
  await page.getByLabel('Nombre de contacto').fill('Contacto sintético')
  await page.getByLabel('Confirmo que comuniqué').check()
  await page.getByRole('button',{name:'Crear reserva pendiente'}).click()
  await expect(page.getByRole('heading',{name:/Reserva HV-/})).toBeVisible()
  page.once('dialog',d=>d.accept())
  await page.getByRole('button',{name:'Confirmar pago simulado'}).click()
  await expect(page.getByText('CONFIRMADA',{exact:true})).toBeVisible();
  return new URL(page.url()).pathname.split('/').pop()!
}
