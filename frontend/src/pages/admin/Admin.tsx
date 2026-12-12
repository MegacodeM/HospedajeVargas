import { Route, Routes } from 'react-router-dom'
import { Board, Reports } from './Reports'
import { NotificationList } from '../../features/notifications/NotificationList'
import { useSession } from '../../app/session'
import Users from './Users'
import Inventory from './Inventory'
import Rates from './Rates'
import Website from './Website'
import Operations from './Operations'
import Reception from '../receptionist/Reception'
export default function Admin() {
  const { user } = useSession()
  return <Routes><Route index element={<><p className="eyebrow"><span /> ADMINISTRACIÓN</p><h1>Bienvenido, {user?.name}</h1><p className="lead">Información del hospedaje y gestión del caso académico.</p><Reports dashboard /><Board /></>} /><Route path="usuarios" element={<Users />} /><Route path="tipos-habitacion" element={<Inventory typesOnly />} /><Route path="habitaciones" element={<Inventory />} /><Route path="tarifas" element={<Rates />} /><Route path="web" element={<Website />} /><Route path="operaciones" element={<Operations />} /><Route path="recepcion/*" element={<Reception base="/admin/recepcion" />} /><Route path="reportes" element={<><h1>Reportes y auditoría</h1><Reports /></>} /><Route path="notificaciones" element={<><h1>Notificaciones</h1><NotificationList /></>} /></Routes>
}
