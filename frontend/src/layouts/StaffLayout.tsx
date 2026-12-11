import { Outlet, Link, useNavigate } from 'react-router-dom'
import { Brand } from './PublicLayout'
import { useSession } from '../app/session'
import { Icon } from '../components/Icon'
import { useState } from 'react'
export function StaffLayout() {
  const { user, logout } = useSession(); const navigate = useNavigate(); const [error, setError] = useState('')
  const signOut = async () => { try { await logout(); navigate('/') } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo cerrar sesión.') } }
  return <><a className="skip-link" href="#main">Saltar al contenido</a><div className="staff-shell"><aside className="staff-sidebar"><Brand /><div className="staff-caption">ESPACIO DE TRABAJO</div><Link className="staff-current" to={location.pathname}><Icon name="shield" /> Inicio</Link><Link to="/">Ver sitio público</Link></aside><div className="staff-content"><header className="staff-topbar"><span>Hospedaje Vargas <span className="staff-slash">/</span> <strong>Mi espacio</strong></span><div><span>{user?.name}</span><button onClick={() => void signOut()}><Icon name="logout" /> <span>Cerrar sesión</span></button></div></header>{error && <p role="alert" className="session-error">{error}</p>}<main id="main" className="staff-main" tabIndex={-1}><Outlet /></main></div></div></>
}
