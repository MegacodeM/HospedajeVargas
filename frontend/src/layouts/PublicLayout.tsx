import { useRef, useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Icon } from '../components/Icon'
import { useSession, roleHome } from '../app/session'
import './portal.css'

export function Brand() { return <Link className="brand" to="/" aria-label="Hospedaje Vargas, inicio"><span className="brand-mark"><Icon name="bed" /></span><span>HOSPEDAJE<strong>VARGAS</strong></span></Link> }

function PortalBrand() {
  return <Link to="/" className="hotel-brand" aria-label="Hospedaje Vargas, inicio"><img src="/images/brand/hospedaje-vargas.svg" width="174" height="44" alt="" /></Link>
}

export function PublicLayout() {
  const { user, loading, error: sessionError, refresh, logout } = useSession()
  const [open, setOpen] = useState(false)
  const [account, setAccount] = useState(false)
  const [error, setError] = useState('')
  const navigate = useNavigate()
  const location = useLocation()
  const menuButton = useRef<HTMLButtonElement>(null)
  const accountButton = useRef<HTMLButtonElement>(null)
  function close() { setOpen(false); setAccount(false) }
  async function signOut() {
    try { await logout(); close(); navigate('/') }
    catch (e) { setError(e instanceof Error ? e.message : 'No se pudo cerrar sesión.') }
  }
  return <div className={'portal' + (location.pathname === '/' ? ' portal-home' : '')}>
    <a className="skip-link" href="#main">Saltar al contenido</a>
    <header className="hotel-header" onBlur={e => { if (!e.currentTarget.contains(e.relatedTarget)) close() }} onKeyDown={e => {
      if (e.key !== 'Escape') return
      if (account) { setAccount(false); accountButton.current?.focus() }
      else if (open) { setOpen(false); menuButton.current?.focus() }
    }}>
      <PortalBrand />
      <button ref={menuButton} className="hotel-toggle" aria-label={open ? 'Cerrar menú' : 'Abrir menú'} aria-controls="portal-nav" aria-expanded={open} onClick={() => setOpen(!open)}><Icon name={open ? 'close' : 'menu'} /></button>
      <nav id="portal-nav" className={'hotel-nav' + (open ? ' is-open' : '')} aria-label="Navegación principal">
        <NavLink to="/" end onClick={close}><Icon name="home" />Inicio</NavLink>
        <NavLink to="/habitaciones" onClick={close}><Icon name="bed" />Habitaciones</NavLink>
        <a href="/#servicios" onClick={close}><Icon name="grid" />Servicios</a>
        <a href="/#contacto" onClick={close}><Icon name="phone" />Contacto</a>
        <NavLink className="nav-reserve" to="/disponibilidad" onClick={close}><Icon name="calendar" />Reservar ahora</NavLink>
        {!loading && !sessionError && <div className="hotel-account">
          <button ref={accountButton} aria-expanded={account} aria-controls="account-links" title={user?.name || 'Cuenta'} onClick={() => setAccount(!account)}>
            {user ? <img src="/images/avatars/cuenta.webp" width="32" height="32" alt="" /> : <Icon name="user" />}
            <span>{user?.name || 'Cuenta'}</span><Icon name="chevron" />
          </button>
          {account && <div id="account-links" className="account-links">
            {!user ? <><Link to="/login" state={{ from: location.pathname + location.search }} onClick={close}>Iniciar sesión</Link><Link to="/registro" onClick={close}>Registrarse</Link></>
              : <>{user.role === 'CUSTOMER' ? <><Link to="/mis-reservas" onClick={close}>Mis reservas</Link><Link to="/notificaciones" onClick={close}>Notificaciones</Link></> : <Link to={roleHome(user.role)} onClick={close}>Mi panel</Link>}<button onClick={() => void signOut()}>Cerrar sesión</button></>}
          </div>}
        </div>}
      </nav>
    </header>
    {(error || sessionError) && <p className="session-error" role="alert">{error || sessionError} {sessionError && <button className="session-retry" onClick={() => void refresh()}>Reintentar</button>}</p>}
    <main id="main" tabIndex={-1}><Outlet /></main>
    <footer className="footer"><div className="container footer-inner"><PortalBrand /><div><Link to="/habitaciones">Habitaciones</Link><Link to="/politicas">Políticas</Link><a href="/#contacto">Contacto</a></div><small>Hospedaje Vargas · Proyecto académico con imágenes ilustrativas.</small></div></footer>
  </div>
}
