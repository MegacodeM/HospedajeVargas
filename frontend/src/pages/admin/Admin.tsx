import { Link, Route, Routes, useOutletContext } from 'react-router-dom'
import { Board, Reports } from './Reports'
import { NotificationList } from '../../features/notifications/NotificationList'
import AdminDashboard from './AdminDashboard'
import { Reservations } from '../../features/operations/Reservations'
import './admin-dashboard.css'
import Users from './Users'
import Inventory from './Inventory'
import Rates from './Rates'
import Website from './Website'
import Operations from './Operations'
import Reception from '../receptionist/Reception'
export default function Admin() {
  const { refreshUnread } = useOutletContext<{refreshUnread:()=>void}>()
  return <Routes><Route index element={<AdminDashboard />} />
    <Route path="tablero" element={<><h1>Tablero detallado</h1><Reports dashboard /><Board /></>} />
    <Route path="clientes" element={<Users key="clientes" initialRole="CUSTOMER" />} />
    <Route path="pagos" element={<><p className="lead">Selecciona una reserva para consultar sus pagos y constancias.</p><Reservations base="/admin/recepcion" title="Pagos por reserva" /></>} /><Route path="usuarios" element={<Users key="usuarios" />} /><Route path="tipos-habitacion" element={<Inventory typesOnly />} /><Route path="habitaciones" element={<Inventory />} /><Route path="tarifas" element={<Rates />} /><Route path="web" element={<Website />} /><Route path="operaciones" element={<Operations />} /><Route path="recepcion/*" element={<Reception base="/admin/recepcion" />} /><Route path="reportes" element={<><h1>Reportes y auditoría</h1><Link className="text-link" to="/admin/tablero">Tablero detallado</Link><Reports /></>} /><Route path="notificaciones" element={<><h1>Notificaciones</h1><NotificationList onRead={refreshUnread} /></>} /></Routes>
}
