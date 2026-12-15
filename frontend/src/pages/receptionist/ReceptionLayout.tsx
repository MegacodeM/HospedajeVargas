import { useEffect, useRef, useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Icon } from '../../components/Icon'
import { useSession } from '../../app/session'
import { useResource } from '../../components/useResource'
import { request } from '../../services/http'
import { limaDay } from './dates'
import './reception.css'

import { AdminNavigation } from '../admin/AdminNavigation'
const links = [
  ['', 'Dashboard', 'home'], ['/reservas', 'Reservas', 'calendar'], ['/ingresos', 'Check-in / Check-out', 'logout'],
  ['/reservas/nueva', 'Disponibilidad', 'bed'], ['/limpieza', 'Asignar limpieza', 'broom'],
  ['/incidencias', 'Incidencias', 'shield'], ['/notificaciones', 'Notificaciones', 'notification'],
] as const

const cleaningLinks = [
  ['', 'Dashboard', 'home'], ['/tareas','Mis tareas','calendar'],
  ['/habitaciones','Habitaciones','bed'], ['/reportes','Reportes','chart'],
] as const

export function HotelStaffLayout() {
  const { user, logout } = useSession()
  const admin = user?.role === 'ADMIN'
  const cleaning = user?.role === 'HOUSEKEEPING'
  const root = cleaning ? '/housekeeping' : admin ? '/admin' : '/receptionist'
  const avatar = !admin && !cleaning ? '/images/avatars/recepcion.webp' : '/images/avatars/cuenta.webp'
  const role = cleaning ? 'Limpieza' : admin ? 'Administrador' : 'Recepcionista'
  const area = cleaning ? 'limpieza' : admin ? 'administración' : 'recepción'
  const navigate = useNavigate()
  const { pathname } = useLocation()
  const [desktopView, setDesktopView] = useState(() => window.matchMedia('(min-width: 1101px)').matches)
  const [collapsed, setCollapsed] = useState(false)
  const [error, setError] = useState('')
  const [open, setOpen] = useState(false)
  const [account, setAccount] = useState(false)
  const drawer = useRef<HTMLDialogElement>(null)
  const toggle = useRef<HTMLButtonElement>(null)
  const accountButton = useRef<HTMLButtonElement>(null)
  const unread = useResource(() => request<{total:number}>('/me/notifications?page=1&pageSize=1&unread=true'), [pathname])
  const [day, setDay] = useState(limaDay)
  useEffect(() => {
    const timer = window.setInterval(() => setDay(limaDay()), 30000)
    const desktop = window.matchMedia('(min-width: 1101px)')
    const resize = () => { setDesktopView(desktop.matches); if (desktop.matches) drawer.current?.close() }
    desktop.addEventListener('change', resize)
    return () => { clearInterval(timer); desktop.removeEventListener('change', resize) }
  }, [])
  const date = new Intl.DateTimeFormat('es-PE', { weekday: 'short', day: 'numeric', month: 'long', year: 'numeric', timeZone: 'America/Lima' }).format(new Date(day + 'T12:00:00Z'))
  async function signOut() {
    try { await logout(); navigate('/') } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo cerrar sesión.') }
  }
  function toggleMenu() {
    if (window.matchMedia('(max-width: 1100px)').matches) { drawer.current?.showModal(); setOpen(true) }
    else setCollapsed(!collapsed)
  }
  const sidebar = (mobile: boolean) => <div className="rx-sidebar-body">
    <div className="rx-brand"><img src="/images/brand/hospedaje-vargas-blanco.svg" width="224" height="57" alt="Hospedaje Vargas" />{mobile && <button aria-label="Cerrar menú" onClick={() => drawer.current?.close()}><Icon name="close" /></button>}</div>
    <div className="rx-profile"><img src={avatar} alt="" width="54" height="54" /><div><strong>{cleaning ? 'Personal de Limpieza' : user?.name}</strong><span>{user?.email}</span></div></div>
    {admin ? <AdminNavigation close={() => drawer.current?.close()} /> : <nav aria-label={'Navegación de '+area}>{(cleaning ? cleaningLinks : links).map(([suffix,label,icon]) => <NavLink key={suffix} end={suffix === '' || suffix === '/reservas'} to={root+suffix} className={({isActive}) => isActive || (suffix === '/ingresos' && pathname === root+'/salidas') ? 'active' : ''} onClick={() => drawer.current?.close()}><Icon name={icon} />{label}</NavLink>)}</nav>}
    <button className="rx-signout" onClick={() => void signOut()}><Icon name="logout" />Cerrar sesión</button>
  </div>
  return <div className={'rx-shell' + (cleaning ? ' hk-shell' : admin ? ' ad-shell' : '') + (collapsed ? ' rx-collapsed' : '')}>
    <a className="skip-link" href="#main">Saltar al contenido</a>
    <aside className="rx-sidebar" aria-label={'Área de '+area}>{sidebar(false)}</aside>
    <dialog ref={drawer} className="rx-drawer" aria-label={'Menú de '+area} onClose={() => { setOpen(false); toggle.current?.focus() }} onClick={e => { if (e.target === drawer.current) drawer.current.close() }}>{sidebar(true)}</dialog>
    <div className="rx-work">
      <header className="rx-top"><button className="rx-toggle" ref={toggle} aria-label="Menú" aria-expanded={desktopView ? !collapsed : open} onClick={toggleMenu}><Icon name="menu" /></button>
        <div className="rx-title"><strong>{cleaning ? 'Panel de Limpieza' : 'Panel del '+role}</strong><span>{cleaning ? 'Gestión de tareas y estado de habitaciones' : admin ? 'Gestión integral del hospedaje y de la página web' : 'Gestión de reservas, huéspedes y atención en el hospedaje'}</span></div>
        <time dateTime={day}><Icon name="calendar" />{date}</time>
        <Link className="rx-notice" to={root+'/notificaciones'} aria-label={'Notificaciones' + (!unread.loading && unread.data ? ', ' + unread.data.total + ' sin leer' : '')}><Icon name="notification" />{!unread.loading && !!unread.data?.total && <b>{unread.data.total}</b>}</Link>
        <div className="rx-account" onBlur={e => { if (!e.currentTarget.contains(e.relatedTarget)) setAccount(false) }} onKeyDown={e => { if(e.key === 'Escape') { setAccount(false); accountButton.current?.focus() } }}>
          <button ref={accountButton} aria-label={'Cuenta de '+area} aria-expanded={account} onClick={() => setAccount(!account)}><img src={avatar} width="43" height="43" alt="" /><span>{role}</span><Icon name="chevron" /></button>
          {account && <div><Link to="/">Ver sitio público</Link><button onClick={() => void signOut()}>Cerrar sesión</button></div>}
        </div>
      </header>
      {error && <p role="alert" className="session-error">{error}</p>}
      <main className="rx-main" id="main" tabIndex={-1}><Outlet context={{ refreshUnread: unread.retry, day }} /></main>
    </div>
  </div>
}
