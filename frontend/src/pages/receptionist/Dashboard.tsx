import { Link, useOutletContext } from 'react-router-dom'
import { useSession } from '../../app/session'
import { Failure, Loading } from '../../components/Feedback'
import { Icon } from '../../components/Icon'
import { useResource } from '../../components/useResource'
import { loadOverview } from '../../features/operations/overview'

const base = '/receptionist'
const dateFormat = (value: string) => value.split('-').reverse().join('/')
const quickLinks = [
  ['Registrar Check-in', 'guestPlus', '/ingresos'], ['Registrar Check-out', 'logout', '/salidas'],
  ['Nueva reserva', 'calendarPlus', '/reservas/nueva'], ['Asignar limpieza', 'broom', '/limpieza'],
] as const

export default function Dashboard() {
  const { user } = useSession()
  const { day } = useOutletContext<{day:string}>()
  const result = useResource(() => loadOverview(day), [day])
  const data = result.data
  const kpis = [
    ['Reservas con llegada hoy', 'calendar', data?.daily.total], ['Check-in previstos hoy', 'bed', data?.arrivals],
    ['Check-out previstos hoy', 'logout', data?.departures], ['Huéspedes alojados', 'users', data?.guests],
  ] as const
  let angle = 0
  const stops = data?.categories.map(c => {
    const start = angle
    angle += data.roomTotal ? c.count * 360 / data.roomTotal : 0
    return c.color + ' ' + start + 'deg ' + angle + 'deg'
  })
  return <>
    <div className="rx-welcome"><h1>¡Bienvenido/a, {user?.name || 'Recepcionista'}!</h1><p>Gestiona las reservas, check-in, check-out y la atención de los huéspedes.</p></div>
    <div className="rx-kpis">{kpis.map(([label, icon, value]) => <div key={label}><i><Icon name={icon} /></i><div><strong>{label}</strong><b>{result.loading ? '…' : value ?? 'N/D'}</b></div></div>)}</div>
    {result.loading ? <Loading label="Cargando el tablero de recepción…" /> : result.error || !data ? <Failure message={result.error || 'Tablero no disponible.'} retry={result.retry} /> : <>
      <div className="rx-row rx-upper"><section className="rx-panel"><header><h2>Reservas del día</h2><Link to={base+'/agenda'}>Ver todas <Icon name="arrow" /></Link></header>
        <div className="rx-scroll" role="region" aria-label="Reservas con llegada hoy" tabIndex={0}><table><thead><tr><th>N.º reserva</th><th>Habitación</th><th>Llegada</th><th>Estado</th></tr></thead><tbody>
          {data.daily.items.slice(0,3).map(r => <tr key={r.id}><td><Link to={base+'/reservas/'+r.id}><Icon name="bed" />{r.code}</Link></td><td>{data.number.get(r.roomId) ?? 'N/D'}</td><td>{dateFormat(r.arrival)}</td><td><span className={'rx-pill status-'+r.status}>{r.status.replaceAll('_',' ')}</span></td></tr>)}
        </tbody></table></div>{!data.daily.total && <p className="rx-empty">Sin reservas con llegada hoy.</p>}
      </section><section className="rx-panel"><header><h2>Acciones rápidas</h2></header><div className="rx-quick">{quickLinks.map(([label,icon,path]) => <Link key={path} to={base+path}><Icon name={icon} />{label}</Link>)}</div></section></div>
      <div className="rx-row rx-lower"><section className="rx-panel"><header><h2>Habitaciones y disponibilidad</h2></header><div className="rx-chart"><div className="rx-ring" aria-hidden="true" style={{ background: data.roomTotal ? 'conic-gradient('+stops?.join(',')+')' : '#ccc' }}><div><b>{data.roomTotal}</b>Habitaciones</div></div>
        <ul aria-label={'Estado actual de '+data.roomTotal+' habitaciones'}>{data.categories.filter(c => c.count || c.label !== 'Otros estados').map(c => <li key={c.label}><i style={{background:c.color}} />{c.label} ({c.count})</li>)}</ul></div><Link className="rx-detail-link" to={base+'/tablero'}>Ver tablero operativo <Icon name="arrow" /></Link>
      </section><section className="rx-panel"><header><h2>Próximos check-out</h2><Link to={base+'/salidas'}>Ver todas <Icon name="arrow" /></Link></header>
        {data.stays.length ? <ul className="rx-stays">{data.stays.slice(0,3).map(r => <li key={r.id}><Icon name="bed" /><div><strong>Hab. {data.number.get(r.roomId) ?? 'N/D'}</strong><small>{r.code}</small></div><span>Salida {dateFormat(r.departure)}</span><Link to={base+'/reservas/'+r.id}>Check-out</Link></li>)}</ul> : <p className="rx-empty">No hay estancias activas.</p>}
      </section></div>
    </>}
  </>
}
