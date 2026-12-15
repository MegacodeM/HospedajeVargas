import { test, expect, type Page } from '@playwright/test'
import { randomUUID } from 'node:crypto'
import { mkdir } from 'node:fs/promises'
import { resolve } from 'node:path'
import { execFileSync } from 'node:child_process'

const evidence = resolve(process.env.E2E_CUSTOMER_EVIDENCE_DIR || '../docs/evidencias/t20')
const date = (offset: number) => { const value = new Date(); value.setUTCDate(value.getUTCDate() + offset); return value.toISOString().slice(0, 10) }
async function register(page: Page) {
  const email = `${randomUUID()}@example.test`; const password = `Hv-${randomUUID()}-Aa9!`
  await page.goto('/registro'); await page.getByLabel('Nombre completo').fill('Cliente sintético'); await page.getByLabel('Correo electrónico').fill(email); await page.getByLabel('Contraseña', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Crear cuenta' }).click(); await expect(page.getByText('Tu cuenta fue creada.')).toBeVisible(); await page.getByRole('link', { name: 'Iniciar sesión' }).last().click()
  await page.getByLabel('Correo electrónico').fill(email); await page.getByLabel('Contraseña', { exact: true }).fill(password); await page.getByRole('button', { name: 'Iniciar sesión' }).click()
  await expect(page.getByText('Cliente sintético')).toBeVisible()
}
async function search(page: Page, offset: number, nights = 1) {
  await page.goto('/disponibilidad'); await page.getByLabel('Fecha de llegada').fill(date(offset)); await page.getByLabel('Fecha de salida').fill(date(offset + nights)); await page.getByLabel('Huéspedes').fill('2')
  await page.getByRole('button', { name: 'Buscar habitaciones' }).click(); await expect(page.getByRole('heading', { name: 'Habitaciones disponibles' })).toBeVisible()
  await page.getByRole('link', { name: /Seleccionar/ }).first().click(); await expect(page.getByRole('heading', { name: 'Revisa tu cotización' })).toBeVisible()
}
async function completeBooking(page: Page) {
  await page.getByLabel('Nombre del huésped').fill('Huésped sintético'); await page.getByLabel('Correo de contacto').fill('guest@example.test')
  await page.getByLabel('He leído y acepto').check(); await page.getByRole('button', { name: 'Confirmar y continuar' }).click(); await expect(page.getByRole('heading', { name: /Reserva HV-/ })).toBeVisible()
}
test('cliente reserva, paga, consulta aviso y cancela con reversión simulada', async ({ page }) => {
  await mkdir(evidence, { recursive: true }); await register(page); await search(page, 30)
  await expect(page.getByText('Ingreso desde las 14:00', { exact: false })).toBeVisible(); await expect(page.getByText('Gracias por elegir nuestro hospedaje.', { exact: false })).toBeVisible()
  await page.screenshot({ path: resolve(evidence, 'cotizacion.png'), fullPage: true }); await completeBooking(page)
  const detailUrl = page.url(); await expect(page.getByText('DEMOSTRACIÓN ACADÉMICA')).toBeVisible()
  await page.getByRole('button', { name: 'Confirmar pago simulado' }).click(); await expect(page.getByText('Pago simulado aprobado', { exact: false })).toBeVisible()
  await expect(page.getByText('CONFIRMADA', { exact: true })).toBeVisible(); await page.screenshot({ path: resolve(evidence, 'reserva-confirmada.png'), fullPage: true })
  for (const width of [360, 768, 1440]) {
    await page.setViewportSize({ width, height: 900 }); await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
    await page.evaluate(() => { if (document.activeElement instanceof HTMLElement) document.activeElement.blur(); window.scrollTo(0, 0) })
    await page.screenshot({ path: resolve(evidence, `reserva-${width}.png`), fullPage: true })
  }
  await page.getByRole('link', { name: /Ver constancia interna/ }).click(); await expect(page.getByRole('heading', { name: 'Constancia interna' })).toBeVisible(); await expect(page.getByText('No es un comprobante tributario', { exact: false })).toBeVisible()
  const receipt = page.locator('.receipt')
  await expect(receipt.getByText('S/ 100.00 PEN', {exact:true})).toBeVisible()
  await expect(receipt.getByText(new URL(page.url()).pathname.split('/').pop()!, {exact:true})).toBeVisible()
  await expect(receipt.locator('dt')).toHaveText(['Estado','Importe','Fecha','Identificador'])
  await page.goto('/notificaciones'); await expect.poll(async () => page.evaluate(async () => { const r = await fetch('/api/v1/me/notifications?page=1&pageSize=20'); if (!r.ok) return false; const body = await r.json() as { items: { kind: string }[] }; return body.items.some(item => item.kind === 'RESERVATION_CONFIRMED') }), { timeout: 20000 }).toBe(true)
  await page.reload(); await expect(page.getByText('Reserva confirmada (demo)')).toBeVisible()
  await page.getByRole('button', { name: 'Marcar como leída' }).first().click(); await expect(page.getByText('Leída', { exact: false }).first()).toBeVisible()
  await page.goto(detailUrl); await page.getByLabel('Confirmo que deseo cancelar').check(); await page.getByRole('button', { name: 'Confirmar cancelación' }).click()
  await expect(page.getByText('CANCELADA', { exact: true })).toBeVisible(); await expect(page.getByText('Reversión simulada:', { exact: false })).toBeVisible()
  const reservationId = new URL(detailUrl).pathname.split('/').find(segment => /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(segment))
  expect(reservationId).toBeDefined()
  const container = process.env.E2E_DB_CONTAINER
  if (!container) throw new Error('Falta la base de datos efímera de prueba.')
  const reversals = execFileSync('docker', ['exec', '-i', container, 'psql', '-U', 'postgres', '-d', 'postgres', '-At', '-v', 'ON_ERROR_STOP=1'], {
    input: `SELECT count(*) FROM billing.payment_reversals WHERE reservation_id='${reservationId}';`, encoding: 'utf8',
  }).trim()
  expect(reversals).toBe('1')
  await page.screenshot({ path: resolve(evidence, 'reserva-cancelada.png'), fullPage: true })
  // El fixture contiene una sola habitación: vuelve a ofrecerse para las mismas fechas.
  await search(page, 30)
})
test('pago rechazado y recuperación idempotente después de perder la respuesta', async ({ page }) => {
  await register(page)
  const quoteResponse=page.waitForResponse(r=>r.url().includes('/api/v1/public/quote?') && r.ok())
  await search(page,35,2)
  const quote=await (await quoteResponse).json()
  await completeBooking(page)
  const code=await page.getByRole('heading',{name:/Reserva HV-/}).innerText()
  await expect(page.getByText('PENDIENTE',{exact:true})).toBeVisible()
  await page.getByLabel('Escenario').selectOption('DECLINE_DEMO'); await page.getByRole('button', { name: 'Confirmar pago simulado' }).click()
  await expect(page.getByText('Pago simulado rechazado', { exact: false })).toBeVisible(); await expect(page.getByText('PENDIENTE', { exact: true })).toBeVisible()
  await page.getByLabel('Escenario').selectOption('STANDARD_DEMO')
  const keys: string[] = []; let first = true
  await page.route('**/api/v1/reservations/*/payments', async route => {
    if (route.request().method() !== 'POST') { await route.continue(); return }
    keys.push(route.request().headers()['idempotency-key'])
    if (first) { first = false; try { await route.fetch() } catch { await route.abort('failed'); throw new Error('No se pudo enviar la prueba de pérdida de respuesta.') }; await route.abort('failed') } else await route.continue()
  })
  await page.getByRole('button', { name: 'Confirmar pago simulado' }).click(); await expect(page.getByText('El resultado es incierto', { exact: false })).toBeVisible()
  await page.getByRole('button', { name: 'Consultar reserva y pagos' }).click(); await page.getByRole('button', { name: 'Recuperar la misma operación' }).click()
  await expect.poll(() => keys.length).toBe(2); await expect(page.getByText('Pago simulado aprobado', { exact: false })).toBeVisible(); expect(keys[0]).toBe(keys[1])
  await page.reload()
  await expect(page.getByRole('heading',{name:code,exact:true})).toBeVisible()
  await expect(page.getByText('CONFIRMADA',{exact:true})).toBeVisible()
  await expect(page.getByText('APROBADO · S/ '+quote.total,{exact:false})).toHaveCount(1)
})
test('acceso propio, sesión y presentación adaptable', async ({ page }) => {
  await register(page)
  await page.goto('/mis-reservas/00000000-0000-4000-8000-000000000000'); await expect(page.getByRole('alert')).toContainText('No encontramos')
  await page.goto('/disponibilidad'); await page.getByLabel('Fecha de llegada').focus()
  for (let i = 0; i < 8 && !await page.getByLabel('Fecha de salida').evaluate(el => el === document.activeElement); i++) await page.keyboard.press('Tab')
  await expect(page.getByLabel('Fecha de salida')).toBeFocused()
  for (let i = 0; i < 8 && !await page.getByLabel('Huéspedes').evaluate(el => el === document.activeElement); i++) await page.keyboard.press('Tab')
  await expect(page.getByLabel('Huéspedes')).toBeFocused(); await page.keyboard.press('Tab'); await expect(page.getByRole('button', { name: 'Buscar habitaciones' })).toBeFocused()
  for (const width of [360, 768, 1440]) {
    await page.setViewportSize({ width, height: 900 }); await page.goto('/disponibilidad'); await expect(page.getByLabel('Fecha de llegada')).toBeVisible()
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
    await page.screenshot({ path: resolve(evidence, `busqueda-${width}.png`), fullPage: true })
  }
})
test('expiración persistente y sesión revocada', async ({ page }) => {
  await register(page)
  const userId = await page.evaluate(async () => { const r = await fetch('/api/v1/auth/me'); return (await r.json() as { id: string }).id })
  expect(userId).toMatch(/^[0-9a-f-]{36}$/i); const reservation = randomUUID(); const container = process.env.E2E_DB_CONTAINER
  if (!container) throw new Error('Falta el contenedor efímero de la prueba.')
  const sql = `INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
    SELECT '${reservation}','E2E-${reservation}','00000000-0000-4000-8000-000000001502','${userId}','${userId}','WEB','PENDIENTE',daterange('${date(50)}','${date(51)}','[)'),1,100,'PEN','t20-academic',1,t,t+interval '15 minutes',1 FROM (SELECT clock_timestamp()-interval '16 minutes' AS t) q;
    INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='${reservation}';`
  execFileSync('docker', ['exec', container, 'psql', '-U', 'postgres', '-d', 'postgres', '-v', 'ON_ERROR_STOP=1', '-c', sql], { stdio: 'ignore' })
  await page.goto(`/mis-reservas/${reservation}`); await expect(page.getByRole('heading', { name: /Reserva E2E-/ })).toBeVisible()
  if (await page.getByRole('button', { name: 'Confirmar pago simulado' }).count()) await page.getByRole('button', { name: 'Confirmar pago simulado' }).click()
  await expect(page.getByText('EXPIRADA', { exact: true })).toBeVisible(); await expect(page.getByRole('button', { name: 'Confirmar pago simulado' })).toHaveCount(0)
  execFileSync('docker', ['exec', container, 'psql', '-U', 'postgres', '-d', 'postgres', '-v', 'ON_ERROR_STOP=1', '-c', `UPDATE identity.sessions SET revoked_at=clock_timestamp() WHERE user_id='${userId}' AND revoked_at IS NULL`], { stdio: 'ignore' })
  await page.goto('/mis-reservas'); await expect(page).toHaveURL(/\/login$/)
})
test('conflicto de disponibilidad y reserva ajena', async ({ page, browser }) => {
  await register(page); await search(page, 60)
  const other = await browser.newPage(); try {
    await register(other); await search(other, 60); await completeBooking(page); const own = page.url().replace('/reservar/', '/mis-reservas/').replace('/pago', '')
    await other.getByLabel('Nombre del huésped').fill('Otro huésped sintético'); await other.getByLabel('Correo de contacto').fill('other@example.test'); await other.getByLabel('He leído y acepto').check()
    await other.getByRole('button', { name: 'Confirmar y continuar' }).click(); await expect(other.getByRole('alert')).toContainText('disponibilidad')
    await other.goto(own); await expect(other.getByRole('alert')).toContainText('No encontramos')
  } finally { await other.close() }
})
test('cambio de tarifa exige nueva cotización y aceptación', async ({ page, browser }) => {
  await register(page); await search(page, 66, 2); await completeBooking(page)
  const frozen = page.url()
  await expect(page.getByText('S/ 200.00 PEN', { exact: true })).toBeVisible()
  await search(page, 70)
  const admin = await browser.newPage(); try {
    await admin.goto('/login'); await admin.getByLabel('Correo electrónico').fill('admin@example.test'); await admin.getByLabel('Contraseña', { exact: true }).fill(process.env.E2E_ADMIN_PASSWORD ?? '')
    await admin.getByRole('button', { name: 'Iniciar sesión' }).click(); await expect(admin).toHaveURL(/\/admin$/)
    const changed = await admin.evaluate(async () => {
      const token = (await (await fetch('/api/v1/auth/csrf')).json() as { requestToken: string }).requestToken
      const response = await fetch('/api/v1/admin/room-types/00000000-0000-4000-8000-000000001501/base-rate', { method: 'PUT', headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token }, body: JSON.stringify({ amount: '120.00', expectedVersion: 1 }) })
      return response.status
    }); expect(changed).toBe(200)
  } finally { await admin.close() }
  await page.getByLabel('Nombre del huésped').fill('Cliente sintético'); await page.getByLabel('Correo de contacto').fill('guest@example.test'); await page.getByLabel('He leído y acepto').check()
  await page.getByRole('button', { name: 'Confirmar y continuar' }).click(); await expect(page.getByRole('alert')).toContainText('cambió')
  await page.getByRole('button', { name: 'Obtener nueva cotización' }).click(); await expect(page.getByText('S/ 120.00').first()).toBeVisible(); await expect(page.getByLabel('He leído y acepto')).not.toBeChecked()
  await page.goto(frozen)
  await expect(page.getByText('S/ 200.00 PEN', { exact: true })).toBeVisible()
})
test('el visitante vuelve a la selección no sensible tras registrarse', async ({ page }) => {
  await search(page, 75); await page.getByRole('link', { name: 'Crear cuenta' }).click()
  const email = `${randomUUID()}@example.test`; const password = `Hv-${randomUUID()}-Aa9!`
  await page.getByLabel('Nombre completo').fill('Cliente sintético'); await page.getByLabel('Correo electrónico').fill(email); await page.getByLabel('Contraseña', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Crear cuenta' }).click(); await expect(page.getByText('Tu cuenta fue creada.')).toBeVisible(); await page.getByRole('link', { name: 'Iniciar sesión' }).last().click()
  await page.getByLabel('Correo electrónico').fill(email); await page.getByLabel('Contraseña', { exact: true }).fill(password); await page.getByRole('button', { name: 'Iniciar sesión' }).click()
  await expect(page).toHaveURL(/\/reservar\/.*arrival=/); await expect(page.getByLabel('He leído y acepto')).not.toBeChecked()
  expect(await page.evaluate(() => Object.keys(localStorage))).toHaveLength(0)
  await page.getByRole('button', {name:'Cliente sintético',exact:true}).click()
  await page.getByRole('button', {name:'Cerrar sesión'}).click()
  await expect.poll(()=>page.evaluate(async()=>(await fetch('/api/v1/auth/me')).status)).toBe(401)
  await page.goto('/')
  await expect(page.getByRole('heading',{level:1})).toBeVisible()
})
test('reserva incierta se consulta y recupera con la misma clave', async ({ page }) => {
  await register(page); await search(page, 80)
  await page.getByLabel('Nombre del huésped').fill('Huésped sintético'); await page.getByLabel('Correo de contacto').fill('guest@example.test'); await page.getByLabel('He leído y acepto').check()
  const keys: string[] = []; let first = true
  await page.route('**/api/v1/reservations', async route => {
    if (route.request().method() !== 'POST') { await route.continue(); return }
    keys.push(route.request().headers()['idempotency-key'])
    if (first) { first = false; try { await route.fetch() } catch { await route.abort('failed'); throw new Error('No se pudo enviar la prueba de reserva incierta.') }; await route.abort('failed') } else await route.continue()
  })
  await page.getByRole('button', { name: 'Confirmar y continuar' }).click(); await expect(page.getByText('No se conoce el resultado', { exact: false })).toBeVisible()
  await page.getByRole('button', { name: 'Consultar mis reservas' }).click(); await expect(page.getByText('Resultados recientes de tu cuenta:')).toBeVisible()
  await page.getByRole('button', { name: 'Recuperar la misma operación' }).click(); await expect(page.getByRole('heading', { name: /Reserva HV-/ })).toBeVisible()
  expect(keys).toHaveLength(2); expect(keys[0]).toBe(keys[1])
})
test('cambio de política con igual importe exige aceptación nueva', async ({ page, browser }) => {
  await register(page); await search(page, 85); const initial = await page.getByText('S/ 120.00').first().innerText()
  const admin = await browser.newPage(); try {
    await admin.goto('/login'); await admin.getByLabel('Correo electrónico').fill('admin@example.test'); await admin.getByLabel('Contraseña', { exact: true }).fill(process.env.E2E_ADMIN_PASSWORD ?? '')
    await admin.getByRole('button', { name: 'Iniciar sesión' }).click(); await expect(admin).toHaveURL(/\/admin$/)
    const changed = await admin.evaluate(async () => {
      const token = (await (await fetch('/api/v1/auth/csrf')).json() as { requestToken: string }).requestToken
      const response = await fetch('/api/v1/admin/website/policy-text', { method: 'PUT', headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token }, body: JSON.stringify({ displayText: 'Para más información, comuníquese con el hospedaje.', revision: 1 }) })
      return response.status
    }); expect(changed).toBe(200)
  } finally { await admin.close() }
  await page.getByLabel('Nombre del huésped').fill('Cliente sintético'); await page.getByLabel('Correo de contacto').fill('guest@example.test'); await page.getByLabel('He leído y acepto').check()
  await page.getByRole('button', { name: 'Confirmar y continuar' }).click(); await expect(page.getByRole('alert')).toContainText('cambió'); await page.getByRole('button', { name: 'Obtener nueva cotización' }).click()
  await expect(page.getByText('Para más información, comuníquese con el hospedaje.', { exact: false })).toBeVisible(); expect(await page.getByText('S/ 120.00').first().innerText()).toBe(initial); await expect(page.getByLabel('He leído y acepto')).not.toBeChecked()
})
test('recarga con resultado incierto bloquea una nueva intención', async ({ page }) => {
  await register(page); await search(page, 90)
  await page.getByLabel('Nombre del huésped').fill('Huésped sintético'); await page.getByLabel('Correo de contacto').fill('guest@example.test'); await page.getByLabel('He leído y acepto').check()
  await page.route('**/api/v1/reservations', async route => {
    if (route.request().method() !== 'POST') { await route.continue(); return }
    try { await route.fetch() } catch { await route.abort('failed'); throw new Error('No se pudo enviar la prueba de recarga incierta.') }; await route.abort('failed')
  })
  await page.getByRole('button', { name: 'Confirmar y continuar' }).click(); await expect(page.getByText('No se conoce el resultado', { exact: false })).toBeVisible()
  await page.reload(); await expect(page.getByRole('heading', { name: 'Resultado pendiente de consulta' })).toBeVisible()
  await expect(page.getByRole('button', { name: 'Confirmar y continuar' })).toBeDisabled(); await page.getByRole('button', { name: 'Consultar mis reservas' }).click()
  await expect(page.getByText('Solicita conciliación antes de iniciar otra reserva.', { exact: false })).toBeVisible(); await expect(page.getByRole('button', { name: 'Recuperar la misma operación' })).toHaveCount(0)
})
