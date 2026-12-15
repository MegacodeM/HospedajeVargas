import { test, expect, type Page } from '@playwright/test'
import { createStaff, login, paidReservation } from './cleaning-fixture'
import { execFileSync } from 'node:child_process'
import { randomUUID } from 'node:crypto'
import { mkdir } from 'node:fs/promises'
import { existsSync } from 'node:fs'
import { resolve } from 'node:path'
const evidence = resolve(process.env.E2E_CLEANING_EVIDENCE_DIR || '../docs/evidencias/t23')
async function setupTask(page: Page) {
  await paidReservation(page); await page.getByLabel('Confirmo verificación').check(); page.once('dialog',d=>d.accept()); const incoming=page.waitForResponse(r=>r.url().endsWith('/check-in')); await page.getByRole('button',{name:'Registrar check-in'}).click(); expect((await incoming).headers()['x-t22-test-clock']).toBe('min-14:30-Lima'); await expect(page.getByRole('heading',{name:'Estancia activa'})).toBeVisible(); page.once('dialog',d=>d.accept()); await page.getByRole('button',{name:'Registrar check-out'}).click(); await expect(page.getByText('FINALIZADA',{exact:true})).toBeVisible(); await page.getByRole('link',{name:/Consultar tarea de limpieza/}).click(); const row=page.getByRole('row').filter({hasText:'T19'}).filter({hasText:'PENDIENTE'}); await expect(row).toBeVisible(); page.once('dialog',d=>d.accept()); await row.getByRole('combobox').selectOption({label:'Limpieza primera'}); await expect(page.getByText('Asignación registrada.')).toBeVisible(); const list=await page.evaluate(async()=>(await (await fetch('/api/v1/operations/cleaning-tasks?page=1&pageSize=20')).json() as {items:{id:string;roomNumber:string}[]}).items); return list.find(t=>t.roomNumber==='T19')!.id
}
// La segunda llegada ya estaba confirmada antes de inspeccionar la habitación.
function seedNextArrival() {
  const container = process.env.E2E_DB_CONTAINER
  if (!container || !/^[a-f0-9]{64}$/.test(container)) throw new Error('Falta PostgreSQL efímero de Playwright.')
  const id = randomUUID()
  const sql = `INSERT INTO reservations.reservations(id,code,room_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
    SELECT '${id}','023-${id}',room_id,registered_by,channel,'PENDIENTE',period,guests,total,currency,policy_version,policy_text_revision,statement_timestamp(),statement_timestamp()+interval '15 minutes',1
    FROM reservations.reservations WHERE status='FINALIZADA' AND room_id=(SELECT id FROM rooms.rooms WHERE number='T19');
    INSERT INTO billing.payment_attempts(id,reservation_id,amount,currency,status,scenario,recorded_at,recorded_by)
    SELECT gen_random_uuid(),id,total,currency,'APROBADO','STANDARD_DEMO',statement_timestamp(),registered_by FROM reservations.reservations WHERE id='${id}';
    UPDATE reservations.reservations SET status='CONFIRMADA',version=2 WHERE id='${id}';
    INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='${id}';`
  execFileSync('docker',['exec','-i',container,'psql','-X','-1','-v','ON_ERROR_STOP=1','-U','postgres'],{input:sql,stdio:['pipe','ignore','pipe']})
  return id
}
async function checkIn(page: Page, id: string, status: number) {
  await page.goto('/receptionist/reservas/'+id)
  await page.getByLabel('Confirmo verificación').check()
  page.once('dialog',dialog=>dialog.accept())
  const result=page.waitForResponse(r=>r.request().method()==='POST' && r.url().endsWith('/check-in'))
  await page.getByRole('button',{name:'Registrar check-in'}).click()
  expect((await result).status()).toBe(status)
}
test('check-out, tarea propia, incidencia crítica, finalización y bloqueo conservado', async ({ page, browser }) => {
  test.setTimeout(120_000); await mkdir(evidence,{recursive:true}); const staff=await createStaff(page); const taskId=await setupTask(page); const nextArrival=seedNextArrival(); await checkIn(page,nextArrival,409); await expect(page.getByText('CONFIRMADA',{exact:true})).toBeVisible(); const cleanerContext=await browser.newContext(); const cleaner=await cleanerContext.newPage(); await login(cleaner,staff.first,staff.pass); await expect(cleaner).toHaveURL(/\/housekeeping$/)
  await cleaner.setViewportSize({width:1600,height:900})
  const observation=cleaner.getByLabel(/Descripción de incidencia/)
  await expect(observation).toBeEnabled()
  await cleaner.screenshot({path:resolve(evidence,'tarea-abierta-1600.png')})
  await observation.fill('Revisión sintética de la lámpara')
  cleaner.once('dialog',d=>d.accept())
  await cleaner.getByRole('button',{name:'Registrar incidencia',exact:true}).click()
  await expect(cleaner.getByText('Incidencia registrada por el servidor.')).toBeVisible()
  await expect(observation).toHaveValue('')
  await cleaner.getByRole('link',{name:'Ver todas'}).click(); await expect(cleaner.getByRole('heading',{name:'Mis tareas', exact:true})).toBeVisible(); const card=cleaner.locator('article').filter({has:cleaner.getByRole('heading',{name:'T19',exact:true})}); await expect(card).toBeVisible()
  for(const width of [360,768,1440]) { await cleaner.setViewportSize({width,height:900}); await expect.poll(()=>cleaner.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true); const shot=resolve(evidence,`tareas-${width}.png`); if(!existsSync(shot)) await cleaner.screenshot({path:shot,fullPage:true}) }
  await cleaner.setViewportSize({width:360,height:900}); await card.getByText('Ver detalle de la tarea').focus(); await cleaner.keyboard.press('Enter'); await expect(card.getByText('No iniciado')).toBeVisible(); await expect(card.getByRole('button',{name:'Finalizar limpieza'})).toHaveCount(0)
  const own=await cleaner.evaluate(async()=>await(await fetch('/api/v1/housekeeping/tasks?page=1&pageSize=20')).json() as {items:Record<string,unknown>[]}); expect(own.items).toHaveLength(1); expect(JSON.stringify(own).toLowerCase()).not.toMatch(/guest|contact|email|phone|payment/)
  const otherContext=await browser.newContext(); const other=await otherContext.newPage(); await login(other,staff.other,staff.pass); await other.getByRole('link',{name:'Ver todas'}).click(); await expect(other.getByText('No tienes tareas en esta página.')).toBeVisible(); const foreign=await other.evaluate(async({taskId})=>{const c=await(await fetch('/api/v1/auth/csrf')).json() as {requestToken:string}; return (await fetch(`/api/v1/housekeeping/tasks/${taskId}/start`,{method:'POST',headers:{'Content-Type':'application/json','X-CSRF-TOKEN':c.requestToken,'Idempotency-Key':crypto.randomUUID()},body:'{}'})).status},{taskId}); expect(foreign).toBe(404); await other.goto(`/housekeeping/tareas/${taskId}`); await expect(other).toHaveURL(/\/housekeeping$/); await otherContext.close()
  const tooEarly=await cleaner.evaluate(async({taskId})=>{const c=await(await fetch('/api/v1/auth/csrf')).json() as {requestToken:string}; return (await fetch(`/api/v1/housekeeping/tasks/${taskId}/complete`,{method:'POST',headers:{'Content-Type':'application/json','X-CSRF-TOKEN':c.requestToken,'Idempotency-Key':crypto.randomUUID()},body:'{}'})).status},{taskId}); expect(tooEarly).toBe(409)
  const keys:string[]=[]; let first=true; let release!:()=>void; const gate=new Promise<void>(resolve=>{release=resolve}); await cleaner.route(`**/api/v1/housekeeping/tasks/${taskId}/start`,async route=>{keys.push(route.request().headers()['idempotency-key']); if(first){first=false;await gate;try{await route.fetch()}catch{await route.abort();throw new Error('No se pudo transmitir la prueba.')}await route.abort('failed')}else await route.continue()}); cleaner.once('dialog',d=>d.accept()); await card.getByRole('button',{name:'Iniciar limpieza'}).click(); await expect.poll(()=>keys.length).toBe(1); await expect(card.getByRole('button',{name:'Iniciar limpieza'})).toBeDisabled(); release(); await expect(card.getByRole('heading',{name:'Resultado pendiente'})).toBeVisible(); await card.getByRole('button',{name:'Consultar mi tarea'}).click(); await card.getByRole('button',{name:'Recuperar la misma operación'}).click(); await expect.poll(()=>keys.length).toBe(2); expect(keys[0]).toBe(keys[1]); await expect(card.getByRole('heading',{name:'Resultado pendiente'})).toHaveCount(0); await expect(card.getByText('En limpieza',{exact:true}).first()).toBeVisible(); await cleaner.unrouteAll()
  const stale=await cleaner.evaluate(async({taskId})=>{const c=await(await fetch('/api/v1/auth/csrf')).json() as {requestToken:string}; return (await fetch(`/api/v1/housekeeping/tasks/${taskId}/start`,{method:'POST',headers:{'Content-Type':'application/json','X-CSRF-TOKEN':c.requestToken,'Idempotency-Key':crypto.randomUUID()},body:'{}'})).status},{taskId}); expect(stale).toBe(409)
  await card.locator('summary').filter({hasText:'Registrar incidencia'}).click(); await card.getByLabel('Severidad').selectOption('CRITICA'); await card.getByLabel('Descripción').fill('Incidencia crítica sintética'); cleaner.once('dialog',d=>d.accept()); await card.getByRole('button',{name:'Registrar incidencia'}).click(); await expect(card.getByText('Incidencia registrada por el servidor.')).toBeVisible(); await cleaner.goto('/housekeeping')
  await cleaner.getByLabel('Nuevo estado').selectOption('complete')
  cleaner.once('dialog',d=>d.accept()); await cleaner.getByRole('button',{name:'Guardar',exact:true}).click()
  await expect(cleaner.getByText('Operación registrada.',{exact:true})).toBeVisible()
  await expect(cleaner.locator('.hk-list').getByText('Completada',{exact:true})).toBeVisible()
  await cleaner.getByRole('link',{name:'Ver detalle',exact:true}).click()
  await expect(card).toBeFocused(); await expect(card.getByText('Finalización:',{exact:false})).toBeVisible(); await expect(card.getByText('Completada',{exact:true}).first()).toBeVisible(); await expect(card.getByText('Finalización:',{exact:false})).not.toContainText('No finalizada')
  const denied=await cleaner.evaluate(async()=>Promise.all(['/api/v1/admin/users?page=1&pageSize=20','/api/v1/admin/rates/base?page=1&pageSize=20','/api/v1/reservations?page=1&pageSize=20','/api/v1/operations/incidents?page=1&pageSize=20'].map(async x=>(await fetch(x)).status))); expect(denied).toEqual([403,403,403,403]); await cleaner.goto('/admin'); await expect(cleaner).toHaveURL(/\/housekeeping$/)
  await expect.poll(async()=>cleaner.evaluate(async()=>{const n=await(await fetch('/api/v1/me/notifications?page=1&pageSize=20')).json() as {items:{kind:string}[]};return n.items.some(x=>x.kind==='CLEANING_ASSIGNED')}),{timeout:20000}).toBe(true); await cleaner.goto('/housekeeping/notificaciones'); await expect(cleaner.getByText('Tarea de limpieza asignada',{exact:false})).toBeVisible(); await cleaner.getByRole('button',{name:'Marcar como leída'}).first().click(); await expect(cleaner.getByText('Leída',{exact:false}).first()).toBeVisible()
  await page.goto('/receptionist/tablero'); const room=page.getByRole('row').filter({has:page.getByRole('cell',{name:'T19',exact:true})}); await expect(room).toContainText('LIMPIA'); await expect(room).toContainText('FUERA_DE_SERVICIO'); await cleanerContext.close()
  const admin = await browser.newPage()
  try {
    await login(admin,'admin@example.test',process.env.E2E_ADMIN_PASSWORD!)
    await admin.goto('/admin/operaciones')
    const critical=admin.getByRole('row').filter({hasText:'Incidencia crítica sintética'})
    admin.on('dialog',dialog=>dialog.accept(dialog.type()==='prompt' ? 'Inspección sintética' : undefined))
    await critical.getByRole('button',{name:'Resolver tras inspección'}).click()
    await expect(critical.getByRole('button')).toHaveCount(0)
    await checkIn(page,nextArrival,200)
    await expect(page.getByRole('heading',{name:'Estancia activa'})).toBeVisible()
  } finally { await admin.close() }
})
