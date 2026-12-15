import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react'
import { Routes, Route, Navigate, useOutletContext, useSearchParams } from 'react-router-dom'
import { useSession } from '../../app/session'
import { Failure, Loading } from '../../components/Feedback'
import { NotificationList } from '../../features/notifications/NotificationList'
import { useOperation } from '../../features/operations/useOperation'
import { displayInstant } from '../../features/reservations/selection'
import { taskPage, type Task } from './tasks'
import { CleaningDashboard } from './CleaningDashboard'
import './cleaning.css'
import type { Page } from '../../services/types'
import { Pager } from '../admin/Reports'


function TaskCard({ task, refresh }: { task: Task; refresh: () => Promise<void> }) {
  const [severity, setSeverity] = useState('NORMAL'); const [description, setDescription] = useState(''); const op = useOperation(`housekeeping-task:${task.id}`, refresh)
  const state = task.status === 'PENDIENTE' ? 'Pendiente' : task.status === 'EN_LIMPIEZA' ? 'En limpieza' : 'Completada'
  function action(action: 'start' | 'complete') { if (window.confirm(action === 'start' ? '¿Iniciar esta limpieza?' : '¿Confirmas que terminaste esta limpieza?')) op.start(`/housekeeping/tasks/${encodeURIComponent(task.id)}/${action}`, {}) }
  function incident(e: FormEvent) { e.preventDefault(); if (window.confirm('¿Confirmas el registro de la incidencia?')) op.start(`/operations/rooms/${encodeURIComponent(task.roomId)}/incidents`, { taskId: task.id, severity, description: description.trim() }) }
  return <article className="house-task" id={task.id} tabIndex={-1}><div className="house-task-head"><div><p className="house-kicker">HABITACIÓN</p><h2>{task.roomNumber}</h2></div><span className={`house-status house-status-${task.status}`}>{state}</span></div><p className="house-task-meta">{task.nextArrival ? `Próxima llegada: ${task.nextArrival}` : 'Sin llegada próxima informada'}</p><details><summary>Ver detalle de la tarea</summary><div className="house-detail"><p>Estado: <strong>{state}</strong></p><p>Inicio: {task.startedAt ? displayInstant(task.startedAt) : 'No iniciado'}</p><p>Finalización: {task.completedAt ? displayInstant(task.completedAt) : 'No finalizada'}</p><p>Versión: {task.version}</p></div></details>{op.error && <Failure message={op.error} />}{op.message && <p role="status" className="house-notice">{op.message}</p>}{op.uncertain && <div className="house-recovery"><h3>Resultado pendiente</h3><p>La operación pudo completarse. Consulta tu tarea antes de recuperar la misma solicitud. El contrato no ofrece una lista de incidencias para este rol.</p><button className="button button-outline" disabled={op.busy} onClick={() => void op.consult()}>Consultar mi tarea</button>{op.checked && op.canRetry ? <button className="button button-primary" disabled={op.busy} onClick={op.retry}>Recuperar la misma operación</button> : op.checked && <p>El contexto se perdió. Solicita conciliación antes de operar esta tarea.</p>}</div>}{task.status === 'PENDIENTE' && <button className="button button-primary house-action" disabled={op.busy || op.uncertain} onClick={() => action('start')}>Iniciar limpieza</button>}{task.status === 'EN_LIMPIEZA' && <button className="button button-primary house-action" disabled={op.busy || op.uncertain} onClick={() => action('complete')}>Finalizar limpieza</button>}{task.status !== 'COMPLETADA' && <details className="house-incident"><summary>Registrar incidencia</summary><form onSubmit={incident}><label>Severidad<select value={severity} onChange={e => setSeverity(e.target.value)}><option value="NORMAL">Normal</option><option value="CRITICA">Crítica</option></select></label><label>Descripción<textarea required maxLength={500} value={description} onChange={e => setDescription(e.target.value)} /></label><p>Una incidencia crítica puede bloquear la habitación. Solo el personal autorizado puede resolverla.</p><button className="button button-outline house-action" disabled={op.busy || op.uncertain}>Registrar incidencia</button></form></details>}{!!op.result && typeof op.result === 'object' && 'severity' in op.result && <p className="house-notice">Incidencia registrada por el servidor.</p>}</article>
}
function Tasks() {
  const { user } = useSession(); const [params] = useSearchParams()
  const requestedPage = Number(params.get('pagina'))
  const [page, setPage] = useState(Number.isSafeInteger(requestedPage) && requestedPage > 0 ? requestedPage : 1); const [data, setData] = useState<Page<Task> | null>(null); const [loading, setLoading] = useState(true); const [error, setError] = useState('')
  const refresh = useCallback(async () => { const result = await taskPage(page); setData(result); setError('') }, [page])
  useEffect(() => { let active = true; setLoading(true); taskPage(page).then(value => { if (active) { setData(value); setError('') } }).catch(e => { if (active) { setData(null); setError(e instanceof Error ? e.message : 'No se pudieron consultar las tareas.') } }).finally(() => { if (active) setLoading(false) }); return () => { active = false } }, [page])
  const openedTask = useRef('')
  useEffect(() => {
    const id = params.get('tarea')
    if (!id || loading || openedTask.current === id || !data?.items.some(task=>task.id===id)) return
    const card = document.getElementById(id)
    const detail = card?.querySelector('details')
    if (card && detail) {
      detail.open = true
      card.focus()
      openedTask.current = id
    }
  },[data,loading,params])
  return <><p className="eyebrow"><span /> LIMPIEZA</p><h1>Mis tareas</h1><p className="lead">Hola, {user?.name}. Consulta y gestiona únicamente tus tareas asignadas.</p>{loading ? <Loading label="Cargando tus tareas…" /> : error ? <Failure message={error} retry={() => void refresh().catch(e => setError(e instanceof Error ? e.message : 'No se pudieron consultar las tareas.'))} /> : data && <>{!data.items.length ? <div className="empty-state">No tienes tareas en esta página.</div> : <div className="house-grid">{data.items.map(task => <TaskCard key={task.id} task={task} refresh={refresh} />)}</div>}<Pager page={page} total={data.total} size={data.pageSize} setPage={setPage} /></>}</>
}
export default function Housekeeping() {
  const { refreshUnread, day } = useOutletContext<{refreshUnread:()=>void;day:string}>()
  return <Routes>
    <Route index element={<CleaningDashboard day={day} />} />
    <Route path="habitaciones" element={<CleaningDashboard day={day} view="rooms" />} />
    <Route path="reportes" element={<CleaningDashboard day={day} view="report" />} />
    <Route path="tareas" element={<Tasks />} />
    <Route path="notificaciones" element={<><h1>Mis notificaciones</h1><NotificationList onRead={refreshUnread} /></>} />
    <Route path="*" element={<Navigate to="/housekeeping" replace />} />
  </Routes>
}
