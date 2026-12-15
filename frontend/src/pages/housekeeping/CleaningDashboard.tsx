import { useCallback, useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { Icon } from '../../components/Icon'
import { Failure, Loading } from '../../components/Feedback'
import { allTasks, states, type Task } from './tasks'
import { QuickEntry } from './QuickEntry'

const dateInLima = new Intl.DateTimeFormat('en-CA',{timeZone:'America/Lima',year:'numeric',month:'2-digit',day:'2-digit'})
const groups = [
  {status:'COMPLETADA',label:'Completadas',color:'#930e3c'},
  {status:'PENDIENTE',label:'Pendientes',color:'#eba3bb'},
  {status:'EN_LIMPIEZA',label:'En proceso',color:'#8e9ead'},
] as const

function Distribution({tasks}:{tasks:Task[]}) {
  let end = 0
  const slices = groups.map(group=>{
    const count = tasks.filter(t=>t.status===group.status).length
    const start = end
    end += tasks.length ? 360*count/tasks.length : 0
    return {...group,count,stop:group.color+' '+start+'deg '+end+'deg'}
  })
  return <section className="rx-panel hk-distribution"><header><h2>Estado de mis tareas</h2></header>
    <div className="rx-chart"><div className="rx-ring" style={{background:tasks.length?'conic-gradient('+slices.map(s=>s.stop).join(',')+')':'#c9c8d0'}}>
      <div><b>{tasks.length}</b>Total</div></div>
      <ul>{slices.map(s=><li key={s.status}><i style={{background:s.color}}/>{s.label} ({s.count})</li>)}</ul>
    </div></section>
}

type View = 'dashboard' | 'rooms' | 'report'
export function CleaningDashboard({day,view='dashboard'}:{day:string;view?:View}) {
  const [data,setData] = useState<Awaited<ReturnType<typeof allTasks>> | null>(null)
  const [error,setError] = useState('')
  const [selected,setSelected] = useState('')
  const focusRoom = useRef(false)
  useEffect(()=>{
    if (focusRoom.current) { document.getElementById('hk-room')?.focus(); focusRoom.current=false }
  },[selected])
  const requestId = useRef(0)
  const refresh = useCallback(async ()=>{
    const id = ++requestId.current
    try {
      const result = await allTasks()
      if (id===requestId.current) {
        setData(result)
        setSelected(current=>result.tasks.some(t=>t.id===current) ? current : (result.tasks.find(t=>t.status!=='COMPLETADA') ?? result.tasks[0])?.id ?? '')
        setError('')
      }
    } catch (e) {
      if (id===requestId.current) setError(e instanceof Error ? e.message : 'No se pudieron consultar tus tareas.')
      throw e
    }
  },[])
  useEffect(()=>{ void refresh().catch(()=>{}); return ()=>{requestId.current++} },[day,refresh])
  const retry = ()=>void refresh().catch(()=>{})
  if (!data) return error ? <Failure message={error} retry={retry}/> : <Loading label="Cargando tus tareas…"/>
  const {tasks,pageSize} = data
  const finished = tasks.filter(t=>t.status==='COMPLETADA')
  const pending = tasks.filter(t=>t.status==='PENDIENTE')
  const doneToday = finished.filter(t=>t.completedAt && dateInLima.format(new Date(t.completedAt))===day)
  const roomsToday = new Set(doneToday.map(t=>t.roomId)).size
  const shift = [...tasks.filter(t=>t.status!=='COMPLETADA'),...doneToday]
  const selectedTask = tasks.find(t=>t.id===selected) ?? shift[0] ?? tasks[0]
  const indices = new Map(tasks.map((t,index)=>[t.id,index]))
  function detail(task:Task) {
    const page = Math.floor((indices.get(task.id) ?? 0)/pageSize)+1
    return '/housekeeping/tareas?pagina='+page+'&tarea='+encodeURIComponent(task.id)
  }
  const kpis = [
    ['Tareas asignadas',tasks.length,'bed'],['Tareas completadas',finished.length,'shield'],
    ['Tareas pendientes',pending.length,'calendar'],['Habitaciones limpiadas',roomsToday,'spark'],
  ] as const
  const metrics = <div className="rx-kpis">{kpis.map(([label,value,icon])=><div key={label}><i><Icon name={icon}/></i>
    <div><strong>{label}</strong><b>{value}</b>{icon==='spark' && <small>Hoy · por ti</small>}</div></div>)}</div>
  const problem = error && <Failure message={error} retry={retry}/>
  if (view==='report') return <div className="hk-home"><div className="rx-welcome"><h1>Reportes de limpieza</h1><p>Resumen de tus tareas asignadas.</p></div>{problem}{metrics}<div className="hk-columns"><Distribution tasks={tasks}/></div></div>
  if (view==='rooms') {
    const rooms = new Map<string,Task[]>()
    for (const task of tasks) {
      const assigned = rooms.get(task.roomId)
      if (assigned) assigned.push(task)
      else rooms.set(task.roomId,[task])
    }
    return <><h1>Mis habitaciones asignadas</h1>{problem}<section className="rx-panel hk-rooms">
      {rooms.size ? Array.from(rooms,([id,assigned])=><div key={id}><h2><Icon name="bed"/> Hab. {assigned[0].roomNumber}</h2>
        <ul>{assigned.map(t=><li key={t.id}><Link to={detail(t)}>{states[t.status]} · Ver tarea {t.id.slice(-6)}</Link></li>)}</ul>
      </div>) : <p>No tienes habitaciones asignadas.</p>}</section></>
  }
  return <div className="hk-home"><div className="rx-welcome"><h1>¡Bienvenido, Personal de Limpieza!</h1>
    <p>Aquí puedes ver y gestionar tus tareas de limpieza asignadas.</p></div>{problem}{metrics}
    <div className="hk-columns"><section className="rx-panel hk-list"><header><h2><Icon name="calendar"/>Mis tareas de hoy</h2>
      <Link to="/housekeeping/tareas">Ver todas <Icon name="arrow"/></Link></header>
      {shift.length ? <ul>{shift.slice(0,4).map(t=><li key={t.id}><Icon name="bed"/><strong>Hab. {t.roomNumber}</strong>
        <span className={'house-status house-status-'+t.status}>{states[t.status]}</span>
        <Link className="hk-action" to={detail(t)}>{t.status==='COMPLETADA'?'Ver detalle':'Gestionar'}</Link></li>)}</ul> : <p>No tienes tareas pendientes, en proceso ni completadas hoy.</p>}
      <small>Tareas abiertas y finalizadas hoy en Lima.</small>
    </section><Distribution tasks={tasks}/>
    <QuickEntry key={selectedTask?.id ?? 'empty'} tasks={tasks} task={selectedTask} select={id=>{focusRoom.current=true; setSelected(id)}} refresh={refresh}/>
    </div></div>
}
