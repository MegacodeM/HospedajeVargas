const fs = require('node:fs')
const path = require('node:path')
const root = path.resolve(__dirname, '../..')
const source = fs.readFileSync(path.join(root, 'docs/04-requerimientos-funcionales.md'), 'utf8')
const groups = [
  [1, 5, 'HttpsCsrfTests; public.spec.ts; admin.spec.ts'],
  [7, 8, 'RoomInventoryTests; t21-validation.spec.ts'],
  [9, 10, 'RoomCatalogTests; public.spec.ts; admin.spec.ts'],
  [11, 11, 'OperationsBoardBatchTests; t22.spec.ts'],
  [12, 13, 'CleaningTests; t22.spec.ts; t23.spec.ts'],
  [14, 15, 'OperationalTests; OperationalConcurrencyTests; t21-validation.spec.ts; t23.spec.ts'],
  [16, 18, 'ReservationHttpConcurrencyTests; OperationalConcurrencyTests; customer.spec.ts; t22.spec.ts'],
  [19, 20, 'SimulatedPaymentTests; ReservationExpiryTests; customer.spec.ts'],
  [21, 22, 'ReservationAccessTests; CancellationTests; customer.spec.ts'],
  [23, 24, 'StayTests; t22.spec.ts; t23.spec.ts'],
  [25, 27, 'PricingTests; PricingValidationTests; QuoteTests; admin.spec.ts; customer.spec.ts'],
  [28, 29, 'SimulatedPaymentTests; customer.spec.ts; t22.spec.ts'],
  [30, 31, 'NotificationsIntegrationTests; NotificationsHttpsTests; customer.spec.ts; t23.spec.ts'],
  [32, 35, 'ReportingIntegrationTests; ReportingHttpsTests; t21-validation.spec.ts'],
  [36, 39, 'WebsiteContentTests; public.spec.ts; admin.spec.ts'],
]
const rows = []
for (const m of source.matchAll(/#### RF-(\d{3})[^\r\n]*[\s\S]*?```gherkin\s*([\s\S]*?)```/g)) {
  const id = Number(m[1])
  if (id === 6 || id === 40) continue
  const criterion = m[2].split(/\r?\n/).map(s => s.trim()).filter(s => /^(Dado|Dada|Dados|Dadas|Cuando|Entonces|Y |Pero )/.test(s)).join(' / ').replaceAll('|', '\\|')
  const group = groups.find(([first, last]) => id >= first && id <= last)
  if (!group || !criterion) throw new Error(`Sin correspondencia para RF-${m[1]}`)
  const proofs = {
    12: 'Asignación a HOUSEKEEPING activo, rechazo a CUSTOMER e inactivo y responsable conservado al paginar 21 candidatos. [Flujo y regresión](../flujo-limpieza/informe.md).',
    13: 'Inicio y fin persistidos, habitación LIMPIA y repetición con la misma clave. [Integración](../flujo-limpieza/integracion.trx) y [cortes SQL](../flujo-limpieza/resultados-sql.json).',
    14: 'Incidencia crítica sobre tarea propia, alerta al personal, conflicto de ingreso y compromiso futuro conservado. [Integración](../flujo-limpieza/operacion-avisos.trx) y [recorrido](../flujo-limpieza/informe.md).',
    15: 'Dos incidencias críticas, cierre de una y del último bloqueo. La inspección administrativa restituyó operatividad con la limpieza conservada. [Integración](../flujo-limpieza/operacion-avisos.trx) y [SQL](../flujo-limpieza/resultados-sql.json).',
    24: 'Salida repetida con la misma clave, estancia cerrada y una tarea por estancia. [StayTests](../flujo-limpieza/integracion.trx) y [SQL](../flujo-limpieza/resultados-sql.json).',
    30: 'Reentrega del evento deduplicada y aviso de asignación limitado al destinatario sin datos del huésped. [Integración](../flujo-limpieza/integracion.trx) y [avisos](../flujo-limpieza/operacion-avisos.trx).',
    31: 'Lectura propia persistida, aviso ajeno denegado con 404 y marca ajena intacta. [Prueba HTTPS](../flujo-limpieza/operacion-avisos.trx) y [captura](../flujo-limpieza/04-aviso-asignacion.png).',
    26: 'PricingTests: solape interior 409 y rango contiguo 201; PostgreSQL efímero 1/1 en T24-A',
    27: 'PricingTests: importes 100, 150, 100 y total 350.00; integración 33/33 instrumentada en T24-A',
    28: 'SimulatedPaymentTests: ocho pagos concurrentes, un aprobado y estado CONFIRMADA en SQL, siete conflictos; PostgreSQL 2/2 en filtro T24-A',
  }
  const verified = Object.hasOwn(proofs, id)
  const proof = proofs[id] || 'Resultados locales previos: resultados.md'
  rows.push(`| RF-${m[1]} | ${criterion} | ${group[2]} | ${verified ? 'VERIFICADO AT LOCAL' : 'PARCIAL'} | ${proof} | ${verified ? 'Aceptación académica pendiente.' : 'Contrastar cada cláusula y resultado con las aserciones ejecutadas; no se declara aceptación.'} |`)
}
if (rows.length !== 38) throw new Error(`Se esperaban 38 RF P0; se encontraron ${rows.length}`)
const output = `# T24-A — Matriz individual de RF P0\n\nCriterios copiados del Gherkin fuente; las pruebas son candidatas ejecutadas en T24, no equivalen por sí solas a la aceptación integral. RF-006 y RF-040 son P1 diferidos.\n\n| RF | Criterio AT-RF | Prueba ejecutada candidata | Resultado | Evidencia | Pendiente |\n|---|---|---|---|---|---|\n${rows.join('\n')}\n`
const target = path.join(root, 'docs/evidencias/t24/t24-a/matriz-rf.md')
fs.mkdirSync(path.dirname(target), { recursive: true })
fs.writeFileSync(target, output)
console.log(`Escritas ${rows.length} filas en ${target}`)
