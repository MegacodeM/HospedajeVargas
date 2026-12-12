import { useRef, useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Icon } from '../components/Icon'
import { useSession, roleHome } from '../app/session'

export function Brand() { return <Link className="brand" to="/" aria-label="Hospedaje Vargas, inicio"><span className="brand-mark"><Icon name="bed" /></span><span>HOSPEDAJE<strong>VARGAS</strong></span></Link> }
export function PublicLayout() {
  const { user, loading, error: sessionError, refresh, logout } = useSession(); const [open, setOpen] = useState(false); const [error, setError] = useState(''); const navigate = useNavigate(); const location = useLocation(); const menuButton = useRef<HTMLButtonElement>(null)
  const signOut = async () => { try { await logout(); setOpen(false); navigate('/') } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo cerrar sesión.') } }
  return <><a className="skip-link" href="#main">Saltar al contenido</a><header className="topbar" onKeyDown={event => { if (event.key === 'Escape' && open) { setOpen(false); menuButton.current?.focus() } }}><div className="topbar-inner"><Brand />
    <button ref={menuButton} className="menu-toggle" aria-expanded={open} aria-controls="public-nav" aria-label={open ? 'Cerrar menú' : 'Abrir menú'} onClick={() => setOpen(!open)}><Icon name={open ? 'close' : 'menu'} /></button>
    <nav id="public-nav" className={`nav ${open ? 'open' : ''}`} aria-label="Navegación principal" onClick={() => setOpen(false)}>
      <NavLink to="/" end>Inicio</NavLink><NavLink to="/habitaciones">Habitaciones</NavLink><NavLink to="/disponibilidad">Reservar</NavLink><a href="/#servicios">Servicios</a><a href="/#contacto">Contacto</a>
      {!loading && !user && !sessionError && <Link className="nav-login" to="/login" state={{ from: location.pathname }}>Iniciar sesión <Icon name="arrow" /></Link>}
      {user && <>{user.role === 'CUSTOMER' && <><NavLink to="/mis-reservas">Mis reservas</NavLink><NavLink to="/notificaciones">Notificaciones</NavLink></>}<span className="nav-user"><Icon name="user" /> {user.name}</span>{user.role !== 'CUSTOMER' && <Link to={roleHome(user.role)}>Mi panel</Link>}<button className="nav-logout" onClick={(event) => { event.stopPropagation(); void signOut() }}>Cerrar sesión</button></>}
    </nav></div></header>{(error || sessionError) && <p className="session-error" role="alert">{error || sessionError} {sessionError && <button className="session-retry" onClick={() => void refresh()}>Reintentar</button>}</p>}<main id="main" tabIndex={-1}><Outlet /></main><footer className="footer"><div className="container footer-inner"><Brand /><p>Un espacio para tu estancia.</p><div><Link to="/habitaciones">Habitaciones</Link><Link to="/politicas">Políticas</Link><a href="/#contacto">Contacto</a></div><small>Hospedaje Vargas · Prototipo académico</small></div></footer></>
}
