import { Link, Route, Routes, useOutletContext } from 'react-router-dom'
import Dashboard from './Dashboard'
import { limaDay, nextDay } from './dates'
import Board from '../../features/operations/Board'
import Cleaning from '../../features/operations/Cleaning'
import Incidents from '../../features/operations/Incidents'
import NewReservation from '../../features/operations/NewReservation'
import { Detail, Receipt, Reservations } from '../../features/operations/Reservations'
import { NotificationList } from '../../features/notifications/NotificationList'
export default function Reception({ base = '/receptionist' }: { base?: string }) {
  const reception = base === '/receptionist'
  const context = useOutletContext<{ refreshUnread: () => void; day: string } | null>()
  const today = context?.day ?? limaDay()
  const movements = <nav className="rx-tabs" aria-label="Movimientos de estancias"><Link to={base+'/ingresos'}>Check-in</Link><Link to={base+'/salidas'}>Check-out</Link></nav>
  return <Routes><Route index element={reception ? <Dashboard /> : <Board base={base} />} />{reception && <><Route path="tablero" element={<Board base={base} />} /><Route path="ingresos" element={<>{movements}<Reservations key="in" base={base} initialStatus="CONFIRMADA" /></>} /><Route path="salidas" element={<>{movements}<Reservations key="out" base={base} initialStatus="CHECK_IN" /></>} /><Route path="agenda" element={<Reservations key={today} base={base} initialFrom={today} initialTo={nextDay(today)} />} /></>}<Route path="reservas" element={<Reservations base={base} />} /><Route path="reservas/nueva" element={<NewReservation base={base} />} /><Route path="reservas/:id" element={<Detail base={base} />} /><Route path="reservas/:id/pagos/:paymentId" element={<Receipt />} /><Route path="limpieza" element={<Cleaning />} /><Route path="incidencias" element={<Incidents />} /><Route path="notificaciones" element={<><h1>Notificaciones</h1><NotificationList onRead={context?.refreshUnread} /></>} /></Routes>
}
