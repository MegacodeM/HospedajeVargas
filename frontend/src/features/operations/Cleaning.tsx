import { useState } from 'react'
import { useResource } from '../../components/useResource'
import { Failure, Loading } from '../../components/Feedback'
import { Pager } from '../../pages/admin/Reports'
import { operations, type Task } from './api'
export default function Cleaning() {
  const [page, setPage] = useState(1); const [candidatePage, setCandidatePage] = useState(1); const [revision, setRevision] = useState(0); const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [message, setMessage] = useState('')
  const tasks = useResource(() => operations.tasks(page), [page, revision]); const candidates = useResource(() => operations.candidates(candidatePage), [candidatePage, revision])
  const assignedNames = useResource(async () => {
    const names = new Map<string,string>()
    if (!tasks.data || !candidates.data) return names
    const missing = new Set(tasks.data.items.flatMap(task => task.assigneeId ? [task.assigneeId] : []))
    function collect(items: {id:string; name:string}[]) {
      for (const worker of items) {
        if (missing.delete(worker.id)) names.set(worker.id,worker.name)
      }
    }
    const current = candidates.data
    collect(current.items)
    const lastPage = Math.ceil(current.total / current.pageSize)
    for (let index = 1; missing.size && index <= lastPage; index++) {
      if (index !== current.page) collect((await operations.candidates(index)).items)
    }
    return names
  }, [tasks.data, candidates.data])
  async function assign(task: Task, id: string) { if (!id || busy || !window.confirm('¿Confirmas la asignación de esta tarea?')) return; setBusy(true); setError(''); setMessage(''); try { await operations.assign(task.id, id, task.version); setMessage('Asignación registrada.'); setRevision(x => x + 1) } catch (e) { setError(e instanceof Error ? `${e.message} Actualiza las tareas y comprueba que el trabajador siga activo.` : 'No se pudo asignar la tarea.'); setRevision(x => x + 1) } finally { setBusy(false) } }
  return <><h1>Limpieza</h1><p className="lead">Solo se pueden asignar tareas pendientes a trabajadores elegibles.</p>{error && <Failure message={error} />}{message && <p role="status">{message}</p>}<section className="admin-panel"><h2>Candidatos activos</h2>{candidates.loading ? <Loading /> : candidates.error ? <Failure message={candidates.error} retry={candidates.retry} /> : candidates.data && <><p>Selecciona un trabajador de la página actual para asignarlo a una tarea pendiente.</p><Pager page={candidatePage} total={candidates.data.total} size={candidates.data.pageSize} setPage={setCandidatePage} /></>}<h2>Tareas de limpieza</h2>{assignedNames.error && <Failure message={assignedNames.error} retry={assignedNames.retry} />}{tasks.loading ? <Loading /> : tasks.error ? <Failure message={tasks.error} retry={tasks.retry} /> : tasks.data && <><div className="table-wrap" role="region" aria-label="Tareas de limpieza" tabIndex={0}><table><thead><tr><th>Habitación</th><th>Estado</th><th>Trabajador asignado</th><th>Próxima llegada</th><th>Asignación</th></tr></thead><tbody>{tasks.data.items.map(t => <tr key={t.id}><td>{t.roomNumber}</td><td>{t.status}</td><td>{t.assigneeId ? (assignedNames.data?.get(t.assigneeId) ?? t.assigneeId) : 'Sin asignar'}</td><td>{t.nextArrival || '—'}</td><td>{t.status === 'PENDIENTE' && <label>Trabajador<select aria-label={`Trabajador para habitación ${t.roomNumber}`} disabled={busy || !candidates.data?.items.length} value="" onChange={e => void assign(t, e.target.value)}><option value="">Selecciona</option>{candidates.data?.items.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}</select></label>}</td></tr>)}</tbody></table></div>{!tasks.data.items.length && <p>No hay tareas.</p>}<Pager page={page} total={tasks.data.total} size={tasks.data.pageSize} setPage={setPage} /></>}</section></>
}
