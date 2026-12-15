import { Link, NavLink, useLocation } from 'react-router-dom'
import { Icon } from '../../components/Icon'

const pages = [
  ['/admin', 'Dashboard', 'home'], ['/admin/recepcion/reservas', 'Reservas', 'calendar'],
  ['/admin/habitaciones', 'Habitaciones', 'bed'], ['/admin/clientes', 'Clientes', 'users'],
  ['/admin/usuarios', 'Personal', 'user'], ['/admin/recepcion/limpieza', 'Limpieza', 'broom'],
  ['/admin/pagos', 'Pagos', 'card'], ['/admin/reportes', 'Reportes', 'chart'],
] as const
const website = [
  ['/admin/web#general','Información general'], ['/admin/web#portada','Portada principal'],
  ['/admin/web#servicios','Servicios'], ['/admin/habitaciones','Fotos de habitaciones'],
  ['/admin/web#contacto','Contacto y ubicación'], ['/admin/web#politicas','Políticas y avisos'],
]
export function AdminNavigation({ close }: { close: () => void }) {
  const { pathname, hash } = useLocation()
  return <nav aria-label="Navegación administrativa">
    {pages.map(([to,label,icon]) => <NavLink key={to} to={to} end={to === '/admin'} onClick={close}><Icon name={icon} />{label}</NavLink>)}
    <details open className="ad-nav-group"><summary><Icon name="globe" />Gestión de la Página Web</summary>
      {website.map(([to,label]) => <Link key={to} to={to} aria-current={hash && pathname+hash===to ? 'location' : undefined} onClick={close}>{label}</Link>)}
    </details>
    <details className="ad-nav-group"><summary><Icon name="settings" />Configuración</summary>
      {[['tipos-habitacion','Tipos de habitación'],['tarifas','Tarifas'],['operaciones','Incidencias y mantenimiento'],['recepcion','Recepción operativa'],['notificaciones','Notificaciones']].map(([path,label]) => <NavLink to={'/admin/'+path} end key={path} onClick={close}>{label}</NavLink>)}
    </details>
  </nav>
}
