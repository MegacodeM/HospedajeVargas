import { Route, Routes } from 'react-router-dom'
import Board from '../../features/operations/Board'
import Cleaning from '../../features/operations/Cleaning'
import Incidents from '../../features/operations/Incidents'
import NewReservation from '../../features/operations/NewReservation'
import { Detail, Receipt, Reservations } from '../../features/operations/Reservations'
import { NotificationList } from '../../features/notifications/NotificationList'
export default function Reception({ base = '/receptionist' }: { base?: string }) {
  return <Routes><Route index element={<Board base={base} />} /><Route path="reservas" element={<Reservations base={base} />} /><Route path="reservas/nueva" element={<NewReservation base={base} />} /><Route path="reservas/:id" element={<Detail base={base} />} /><Route path="reservas/:id/pagos/:paymentId" element={<Receipt />} /><Route path="limpieza" element={<Cleaning />} /><Route path="incidencias" element={<Incidents />} /><Route path="notificaciones" element={<><h1>Notificaciones</h1><NotificationList /></>} /></Routes>
}
