import { Link } from 'react-router-dom'
import { useSession } from '../app/session'
import { Icon } from '../components/Icon'
export default function StaffHome() {
  const { user } = useSession()
  const labels = { ADMIN: 'Administración', RECEPTIONIST: 'Recepción', HOUSEKEEPING: 'Limpieza', CUSTOMER: 'Cliente' }
  return <><p className="eyebrow"><span /> {user ? labels[user.role].toUpperCase() : ''}</p><h1>Hola, {user?.name}</h1><p className="lead">Has iniciado sesión en tu espacio de trabajo.</p><div className="staff-welcome"><span className="staff-welcome-icon"><Icon name="shield" /></span><div><h2>Sesión activa</h2><p>Tu acceso está asociado al rol de {user ? labels[user.role].toLowerCase() : ''}.</p><Link className="text-link" to="/">Ir al sitio público <Icon name="arrow" /></Link></div></div></>
}
