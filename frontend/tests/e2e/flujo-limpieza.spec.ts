import { expect, test, type Page } from '@playwright/test'
import { execFileSync } from 'node:child_process'
import { randomUUID } from 'node:crypto'
import { mkdir, readFile, writeFile } from 'node:fs/promises'
import { resolve } from 'node:path'
import { createStaff, date, login, paidReservation } from './cleaning-fixture'

const dir=resolve(process.env.E2E_JOURNEY_EVIDENCE_DIR || '../docs/evidencias/t24/flujo-limpieza')
const root='/api/v1'
const tasks='/operations/cleaning-tasks'
const row=(page:Page)=>page.getByRole('row').filter({has:page.getByRole('cell',{name:'T19',exact:true})})
async function json(page:Page,path:string) {
  const response=await page.request.get(root+path)
  expect(response.status()).toBe(200)
  return response.json()
}
async function update(page:Page,method:string,path:string,data:object) {
  const csrf=await json(page,'/auth/csrf')
  const res=await page.request.fetch(root+path,{method,data,headers:{'X-CSRF-TOKEN':csrf.requestToken,'Idempotency-Key':randomUUID()}})
  return res.status()
}
async function shot(page:Page,name:string,width:number) {
  for (const viewport of [360,768,1440]) {
    await page.setViewportSize({width:viewport,height:900})
    await expect(page.getByRole('main')).toBeVisible()
    await expect.poll(()=>page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true)
  }
  await page.setViewportSize({width,height:900})
  await page.screenshot({path:resolve(dir,name+'.png'),fullPage:true})
}
async function assign(page:Page,worker:string) {
  page.once('dialog',d=>d.accept())
  const response=page.waitForResponse(r=>r.url().endsWith('/assignee') && r.request().method()==='PUT')
  await row(page).getByRole('combobox').selectOption({label:worker})
  expect((await response).status()).toBe(200)
  await expect(row(page).getByRole('cell',{name:worker,exact:true})).toBeVisible()
}
async function signOut(page:Page) {
  await page.setViewportSize({width:1440,height:900})
  await page.getByRole('button',{name:'Cerrar sesión',exact:true}).click()
  await expect(page).toHaveURL(/\/$/)
}
test('T24 · salida, asignaciones, ejecución, avisos, auditoría y disponibilidad',async({page,browser})=>{
  test.setTimeout(210000)
  await mkdir(dir,{recursive:true})
  const db=process.env.E2E_DB_CONTAINER
  if(!db || !/^[a-f0-9]{64}$/.test(db)) throw new Error('Se requiere PostgreSQL efímero del runner T23.')
  const sql=await readFile(resolve('../docs/evidencias/t24/flujo-limpieza/verificar.sql'),'utf8')
  const snapshots:Record<string,unknown>={}
  const staff=await createStaff(page)
  const reservation=await paidReservation(page)
  await page.getByLabel('Confirmo verificación').check()
  page.once('dialog',d=>d.accept())
  const clock=page.waitForResponse(r=>r.url().endsWith('/check-in'))
  await page.getByRole('button',{name:'Registrar check-in'}).click()
  expect((await clock).headers()['x-t22-test-clock']).toBe('min-14:30-Lima')
  await expect(page.getByRole('heading',{name:'Estancia activa'})).toBeVisible()
  await page.goto('/receptionist/tablero')
  await expect(row(page)).toContainText('OCUPADA')
  const stays=page.locator('section').filter({has:page.getByRole('heading',{name:'Estancias activas'})})
  await stays.locator('a[href$="'+reservation+'"]').click()
  page.once('dialog',d=>d.accept())
  await page.getByRole('button',{name:'Registrar check-out'}).click()
  await expect(page.getByText('FINALIZADA',{exact:true})).toBeVisible()
  await shot(page,'01-check-out',1440)
  await page.goto('/receptionist')
  await page.locator('.rx-quick').getByRole('link',{name:/Asignar limpieza/}).click()
  await expect(row(page)).toContainText('Sin asignar')
  const entries=await json(page,tasks+'?status=PENDIENTE&page=1&pageSize=20')
  expect(entries.total).toBe(1)
  const task=entries.items[0]
  const candidates=await json(page,'/operations/housekeeping-candidates?page=1&pageSize=20')
  expect(candidates.items.map((c:{name:string})=>c.name).sort()).toEqual(['Limpieza primera','Limpieza segunda'])
  const worker=candidates.items.find((c:{name:string})=>c.name==='Limpieza primera').id
  function snapshot(label:string) {
    const value=execFileSync('docker',['exec','-i',db!,'psql','-X','-qAt','-v','ON_ERROR_STOP=1','-v','task='+task.id,'-v','worker='+worker,'-v','reservation='+reservation,'-U','postgres','-d','postgres'],{input:sql,encoding:'utf8'})
    const record=JSON.parse(value)
    snapshots[label]=record
    return record
  }
  expect(snapshot('salida')).toMatchObject({reserva:'FINALIZADA',estancia_cerrada:true,tareas_por_estancia:1,ocupacion:'LIBRE',limpieza:'PENDIENTE',asignada:false,relaciones_coherentes:true,asignacion_reserva_original_activa:false})
  await shot(page,'02-tarea-generada',768)
  await assign(page,'Limpieza primera')
  await shot(page,'03-asignacion-recepcion',1440)
  await assign(page,'Limpieza segunda')
  await paidReservation(page,7)
  await signOut(page)

  const supervisor=await browser.newContext()
  const admin=await supervisor.newPage()
  await login(admin,'admin@example.test',process.env.E2E_ADMIN_PASSWORD!)
  await admin.locator('.rx-quick').getByRole('link',{name:'Asignar limpieza'}).click()
  await expect(row(admin)).toContainText('Limpieza segunda')
  await assign(admin,'Limpieza primera')
  expect(snapshot('reasignada')).toMatchObject({tarea:'PENDIENTE',responsable_elegible:true,responsable_esperado:true,compromisos_futuros:1})

  await login(page,staff.first,staff.pass)
  await expect(page.locator('.hk-list')).toContainText('Hab. T19')
  await expect.poll(async()=>(await json(page,'/me/notifications?page=1&pageSize=20')).items.filter((n:{kind:string})=>n.kind==='CLEANING_ASSIGNED').length,{timeout:20000}).toBe(2)
  await page.getByRole('link',{name:/Notificaciones/}).click()
  const notice=page.getByRole('listitem').filter({hasText:'Tarea de limpieza asignada'}).first()
  await notice.getByRole('button',{name:'Marcar como leída'}).click()
  await expect(notice.getByRole('button')).toHaveCount(0)
  await shot(page,'04-aviso-asignacion',360)
  for(const id of candidates.items.map((c:{id:string})=>c.id)) {
    expect(await update(page,'PUT',tasks+'/'+task.id+'/assignee',{assigneeId:id,version:4})).toBe(403)
  }
  expect((await page.request.get(root+'/admin/reports/occupancy?from='+date(0)+'&to='+date(1))).status()).toBe(403)
  await page.goto('/housekeeping/tareas')
  const card=page.getByRole('article').filter({has:page.getByRole('heading',{name:'T19'})})
  await expect(card.getByRole('button',{name:'Iniciar limpieza'})).toBeVisible()
  await shot(page,'04b-iniciar-limpieza',360)
  page.once('dialog',d=>d.accept())
  await card.getByRole('button',{name:'Iniciar limpieza'}).click()
  await expect(card.getByRole('button',{name:'Finalizar limpieza'})).toBeVisible()
  await shot(page,'05-limpieza-iniciada',360)
  expect(snapshot('en_proceso')).toMatchObject({tarea:'EN_LIMPIEZA',limpieza:'EN_LIMPIEZA',fin_utc:null})
  await admin.reload()
  await expect(row(admin)).toContainText('EN_LIMPIEZA')
  await expect(row(admin).getByRole('combobox')).toHaveCount(0)
  const desk=await browser.newContext()
  const progress=await desk.newPage()
  await login(progress,staff.reception,staff.pass)
  await progress.goto('/receptionist/limpieza')
  await expect(row(progress)).toContainText('EN_LIMPIEZA')
  await desk.close()
  const assignmentPath=tasks+'/'+task.id+'/assignee'
  const current=async()=>(await json(admin,tasks+'?page=1&pageSize=20')).items[0]
  expect(await update(admin,'PUT',assignmentPath,{assigneeId:worker,version:(await current()).version})).toBe(409)
  await card.locator('summary').filter({hasText:'Registrar incidencia'}).click()
  await card.getByLabel('Severidad').selectOption('CRITICA')
  await card.getByLabel('Descripción').fill('Lámpara de prueba fuera de servicio')
  page.once('dialog',d=>d.accept())
  await card.getByRole('button',{name:'Registrar incidencia'}).click()
  await expect(card.getByText('Incidencia registrada por el servidor.')).toBeVisible()
  const incidents=await json(admin,'/operations/incidents?page=1&pageSize=20')
  const blocks=await json(admin,'/admin/rooms/'+task.roomId+'/blocks?page=1&pageSize=20')
  const block=blocks.items.find((b:{kind:string})=>b.kind==='CRITICO')
  expect(await update(page,'POST','/admin/maintenance/'+block.id+'/close',{verified:true,reason:'Prueba de autorización'})).toBe(403)
  const issue=incidents.items.find((i:{severity:string})=>i.severity==='CRITICA')
  expect(await update(page,'POST','/admin/incidents/'+issue.id+'/resolve',{verified:true,reason:'Prueba de autorización'})).toBe(403)
  page.once('dialog',d=>d.accept())
  await card.getByRole('button',{name:'Finalizar limpieza'}).click()
  await expect(card.getByText('Completada',{exact:true}).first()).toBeVisible()
  await shot(page,'06-tarea-completada',768)
  expect(await update(page,'POST','/housekeeping/tasks/'+task.id+'/complete',{})).toBe(409)
  expect(await update(admin,'PUT',assignmentPath,{assigneeId:worker,version:(await current()).version})).toBe(409)
  await expect.poll(async()=>(await json(page,'/me/notifications?page=1&pageSize=20')).items.filter((n:{kind:string})=>n.kind==='CLEANING_COMPLETED').length,{timeout:20000}).toBe(1)
  const final=snapshot('completada_con_bloqueo')
  expect(final).toMatchObject({tarea:'COMPLETADA',ocupacion:'LIBRE',limpieza:'LIMPIA',orden_temporal:true,avisos_asignacion:3,aviso_propio_leido:true,avisos_fin_propios:1,avisos_duplicados:0,eventos_fin:1,bloqueos_criticos_vigentes:1,incidencias_criticas_abiertas:1,compromisos_futuros:1,tareas_por_estancia:1})
  expect(final.historial.filter((x:string)=>x==='COMPLETED')).toHaveLength(1)
  await signOut(page)
  await login(page,staff.reception,staff.pass)
  await page.goto('/receptionist/tablero')
  await expect(row(page)).toContainText('LIMPIA')
  await expect(row(page)).toContainText('FUERA_DE_SERVICIO')
  await shot(page,'07-tablero-recepcion',1440)
  async function available(offset:number) {
    const list=await json(page,'/operations/availability?guests=1&page=1&pageSize=20&arrival='+date(offset)+'&departure='+date(offset+1))
    return list.items.some((i:{room:{id:string}})=>i.room.id===task.roomId)
  }
  expect(await available(0)).toBe(false)
  await admin.reload()
  await expect(row(admin)).toContainText('COMPLETADA')
  await expect(row(admin)).toContainText('Limpieza primera')
  await shot(admin,'08-supervision-admin',1440)
  await admin.goto('/admin/reportes')
  const audits=admin.getByRole('region',{name:'Registros de auditoría'}).getByRole('row').filter({hasText:task.id})
  for (const [action,count] of [['CLEANING_ASSIGN',3],['CLEANING_START',1],['CLEANING_COMPLETE',1]] as const) {
    await admin.getByLabel('Acción',{exact:true}).fill(action)
    const filtered=admin.waitForResponse(r=>r.url().includes('/admin/audit?') && r.url().includes('action='+action))
    await admin.getByRole('button',{name:'Filtrar'}).click()
    expect((await filtered).status()).toBe(200)
    await expect(audits.filter({hasText:action})).toHaveCount(count)
  }
  await shot(admin,'09-auditoria',1440)
  await admin.goto('/admin/operaciones')
  const critical=admin.getByRole('row').filter({hasText:'Lámpara de prueba'})
  await expect(critical).toContainText('ABIERTA')
  const confirm=(d:import('@playwright/test').Dialog)=>void d.accept(d.type()==='prompt'?'Inspección sintética satisfactoria':undefined)
  admin.on('dialog',confirm)
  await critical.getByRole('button',{name:'Resolver tras inspección'}).click()
  await expect(critical).toContainText('RESUELTA')
  admin.off('dialog',confirm)
  await page.reload()
  await expect(row(page)).toContainText('OPERATIVA')
  expect(await available(0)).toBe(true)
  expect(await available(7)).toBe(false)
  expect(snapshot('tras_inspeccion')).toMatchObject({limpieza:'LIMPIA',ocupacion:'LIBRE',incidencias_criticas_abiertas:0,bloqueos_criticos_vigentes:0,compromisos_futuros:1})
  await shot(page,'10-habitacion-preparada',1440)
  await writeFile(resolve(dir,'resultados-sql.json'),JSON.stringify(snapshots,null,2)+'\n')
  // Al cambiar la página de candidatos debe seguir identificándose el responsable de la tarea.
  for (let i=1;i<=19;i++) {
    expect(await update(admin,'POST','/admin/users',{
      email:randomUUID()+'@example.test',password:'Hv-'+randomUUID()+'-Aa9!',
      role:'HOUSEKEEPING',name:'Turno de prueba '+String(i).padStart(2,'0')
    })).toBe(201)
  }
  await admin.goto('/admin/recepcion/limpieza')
  await expect(row(admin)).toContainText('Limpieza primera')
  const resolved=admin.waitForResponse(r=>r.url().includes('/housekeeping-candidates?page=1&') && r.status()===200)
  await admin.getByRole('button',{name:'Siguiente',exact:true}).first().click()
  await resolved
  await expect(admin.getByText(/Página 2 · 21 resultados/)).toBeVisible()
  await expect(row(admin).getByRole('cell').nth(2)).toHaveText('Limpieza primera')
  await shot(admin,'11-responsable-paginacion',1440)
  await supervisor.close()
  await writeFile(resolve(dir,'playwright.json'),JSON.stringify({
    prueba:test.info().title,resultado:'APROBADA',motor:'Chromium',anchos:[360,768,1440],
    instancia:'PostgreSQL 18.1 efímero',rolApi:'hv_runtime',candidatosPruebaPaginacion:21,
    finUtc:new Date().toISOString()
  },null,2)+'\n')
})
