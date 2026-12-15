import { Link, useOutletContext } from 'react-router-dom'
import { Icon } from '../../components/Icon'
import { Failure, Loading } from '../../components/Feedback'
import { useResource } from '../../components/useResource'
import { loadOverview } from '../../features/operations/overview'
import { operations } from '../../features/operations/api'
import { nextDay } from '../receptionist/dates'
import { admin } from './api'
import { MonthlyRevenue } from './MonthlyRevenue'

const quick = [
  ['Gestionar habitaciones','bed','/admin/habitaciones'],['Nueva reserva','calendarPlus','/admin/recepcion/reservas/nueva'],
  ['Asignar limpieza','broom','/admin/recepcion/limpieza'],['Editar página web','window','/admin/web'],
] as const
const reminders = [
  ['Revisar reservas','/admin/recepcion/reservas'],['Asignar limpieza de habitaciones','/admin/recepcion/limpieza'],
  ['Revisar llegadas previstas','/admin/recepcion'],['Actualizar información de la web','/admin/web#general'],
] as const
export default function AdminDashboard() {
  const { day } = useOutletContext<{day:string}>()
  const overview = useResource(()=>loadOverview(day),[day])
  const today = useResource(()=>admin.reservations(day,nextDay(day)),[day])
  const income = useResource(()=>admin.revenue(day,nextDay(day)),[day])
  const recent = useResource(()=>operations.reservations(1,'','','',nextDay(day)),[day])
  const data = overview.data
  const occupied = data?.categories[0].count ?? 0
  const percent = data?.roomTotal ? Math.round(occupied/data.roomTotal*1000)/10 : null
  const percentage = percent === null ? 'N/D' : percent.toLocaleString('es-PE')+' %'
  const count = today.data?.groups.reduce((sum,g)=>sum+g.count,0)
  const kpis = [
    ['Reservas hoy','calendar',today.loading?'…':count ?? 'N/D'],
    ['Habitaciones ocupadas','bed',overview.loading?'…':data ? occupied+' / '+data.roomTotal : 'N/D'],
    ['Huéspedes alojados','users',overview.loading?'…':data?.guests ?? 'N/D'],
    ['Ingresos del día','card',income.loading?'…':income.data ? 'S/ '+income.data.net : 'N/D'],
  ] as const
  let angle=0
  const stops=data?.categories.map(c=>{const start=angle;angle+=data.roomTotal ? c.count/data.roomTotal*360 : 0;return c.color+' '+start+'deg '+angle+'deg'})
  return <div className="ad-home">
    <div className="rx-welcome"><h1>¡Bienvenido, Administrador!</h1>
      <p>Aquí puedes gestionar las reservas, habitaciones, personal, limpieza y el contenido de la página web.</p></div>
    <div className="rx-kpis">{kpis.map(([label,icon,value])=><div key={label}><i><Icon name={icon}/></i><div><strong>{label}</strong><b>{value}</b>{icon==='card' && <small>Neto simulado</small>}</div></div>)}</div>
    {today.error && <Failure message={today.error} retry={today.retry}/>}
    {income.error && <Failure message={income.error} retry={income.retry}/>}
    <div className="rx-row ad-upper">
      <section className="rx-panel"><header><h2>Ocupación de habitaciones</h2></header>
        {overview.loading ? <Loading/> : overview.error ? <Failure message={overview.error} retry={overview.retry}/> : data && <>
          <div className="rx-chart"><div className="rx-ring" style={{background:data.roomTotal?'conic-gradient('+stops?.join(',')+')':'#ddd'}}><div><b>{percentage}</b>Ocupación</div></div>
          <ul>{data.categories.filter(c=>c.count || c.label!=='Otros estados').map(c=><li key={c.label}><i style={{background:c.color}}/>{c.label} ({c.count})</li>)}</ul></div>
          <Link className="ad-subtle" to="/admin/tablero">Estado actual de habitaciones <Icon name="arrow"/></Link>
        </>}
      </section>
      <section className="rx-panel"><header><h2>Reservas recientes</h2><Link to="/admin/recepcion/reservas">Ver todas <Icon name="arrow"/></Link></header>
        {recent.loading ? <Loading/> : recent.error ? <Failure message={recent.error} retry={recent.retry}/> : recent.data?.items.length ? <><ul className="ad-recent">{recent.data.items.slice(0,4).map(r=><li key={r.id}><Icon name="bed"/><Link to={'/admin/recepcion/reservas/'+r.id} title={r.code} aria-label={'Reserva '+r.code}>{r.code.length>18 ? r.code.slice(0,3)+'…'+r.code.slice(-8) : r.code}</Link><span>Hab. {data?.number.get(r.roomId) ?? 'N/D'}</span><span className={'rx-pill status-'+r.status}>{r.status.replaceAll('_',' ')}</span></li>)}</ul><small>Por fecha de llegada, hasta hoy.</small></> : <p>Sin reservas con llegada hasta hoy.</p>}
      </section>
      <section className="rx-panel"><header><h2>Tareas de hoy</h2></header><ul className="ad-tasks">{reminders.map(([label,to])=><li key={to}><Link to={to}><Icon name="chevron"/>{label}</Link></li>)}</ul><small>Guía de trabajo</small></section>
    </div>
    <div className="rx-row ad-lower"><MonthlyRevenue day={day}/><section className="rx-panel"><header><h2>Accesos rápidos</h2></header><div className="rx-quick">{quick.map(([label,icon,to])=><Link key={to} to={to}><Icon name={icon}/>{label}</Link>)}</div></section></div>
  </div>
}
