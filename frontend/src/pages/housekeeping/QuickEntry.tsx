import { useEffect, useState, type FormEvent } from 'react'
import { Icon } from '../../components/Icon'
import { Failure } from '../../components/Feedback'
import { useOperation } from '../../features/operations/useOperation'
import { states, transition, type Task } from './tasks'

interface Props {
  tasks: Task[]
  task?: Task
  select: (id:string)=>void
  refresh: ()=>Promise<void>
}

export function QuickEntry({tasks,task,select,refresh}:Props) {
  const [description,setDescription] = useState('')
  const [severity,setSeverity] = useState('NORMAL')
  const op = useOperation('housekeeping-task:'+task?.id,refresh)
  const incidentSaved = !!op.result && typeof op.result === 'object' && 'severity' in op.result
  useEffect(()=>{
    if (incidentSaved) setDescription('')
  },[incidentSaved,op.result])
  const roomCounts = new Map<string,number>()
  for (const item of tasks) roomCounts.set(item.roomId,(roomCounts.get(item.roomId) ?? 0)+1)
  const next = task && transition(task)
  const locked = op.busy || op.uncertain
  const disabled = locked || !next
  function save(e:FormEvent) {
    e.preventDefault()
    if (task && next && !locked && window.confirm(next.question))
      op.start('/housekeeping/tasks/'+encodeURIComponent(task.id)+'/'+next.action,{})
  }
  function incident(e:FormEvent) {
    e.preventDefault()
    if (task && !disabled && description.trim() && window.confirm('¿Confirmas el registro de la incidencia?'))
      op.start('/operations/rooms/'+encodeURIComponent(task.roomId)+'/incidents',{taskId:task.id,severity,description:description.trim()})
  }
  return <>
    <section className="rx-panel hk-quick"><header><h2><Icon name="bed"/>Registro rápido</h2></header>
      <form onSubmit={save}>
        <label>Habitación<select id="hk-room" value={task?.id ?? ''} disabled={locked || !tasks.length} onChange={e=>select(e.target.value)}>
          {!tasks.length && <option value="">Sin tareas</option>}
          {tasks.map(t=><option value={t.id} key={t.id}>Hab. {t.roomNumber} · {states[t.status]}{(roomCounts.get(t.roomId) ?? 0)>1 && ' · '+t.id.slice(-6)}</option>)}
        </select></label>
        <label>Nuevo estado<select key={task?.status} disabled={disabled} required defaultValue="">
          <option value="">{next ? 'Selecciona estado' : 'Sin transición'}</option>
          {next && <option value={next.action}>{next.label}</option>}
        </select></label>
        <button className="button button-primary" disabled={disabled}>Guardar</button>
      </form>
      {op.error && <Failure message={op.error}/>}
      {task?.status === 'COMPLETADA' && <small>La tarea seleccionada ya está completada.</small>}
      {op.message && !incidentSaved && <p role="status">{op.message}</p>}
      {op.uncertain && <div className="house-recovery"><h3>Resultado pendiente</h3>
        <button disabled={op.busy} onClick={()=>void op.consult()}>Consultar mi tarea</button>
        {op.checked && (op.canRetry ? <button disabled={op.busy} onClick={op.retry}>Recuperar la misma operación</button> : <p>Solicita conciliación antes de operar esta tarea.</p>)}</div>}
    </section>
    <section className="rx-panel hk-observations"><header><h2><Icon name="mail"/>Observaciones</h2></header>
      <form onSubmit={incident}><label>Descripción de incidencia{task && ' · Hab. '+task.roomNumber}
        <textarea disabled={disabled} required maxLength={500} value={description} onChange={e=>setDescription(e.target.value)} placeholder={disabled && !locked ? 'Selecciona una tarea abierta para registrar una incidencia.' : 'Ej. La lámpara de la habitación necesita reparación.'}/>
      </label>{next && <div><label>Severidad<select disabled={disabled} value={severity} onChange={e=>setSeverity(e.target.value)}><option value="NORMAL">Normal</option><option value="CRITICA">Crítica</option></select></label>
      <button className="button button-outline" disabled={disabled || !description.trim()}>Registrar incidencia</button></div>}</form>
      {incidentSaved && op.message && <p role="status">Incidencia registrada por el servidor.</p>}
    </section>
  </>
}
