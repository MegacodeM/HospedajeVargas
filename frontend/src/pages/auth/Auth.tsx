import { useState, type FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { api, ApiError } from '../../services/http'
import { safeReturn, useSession } from '../../app/session'
import { Icon } from '../../components/Icon'

export default function Auth({ mode }: { mode: 'login' | 'register' }) {
  const isLogin = mode === 'login'; const [name, setName] = useState(''); const [email, setEmail] = useState(''); const [password, setPassword] = useState(''); const [visible, setVisible] = useState(false)
  const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [success, setSuccess] = useState(false)
  const session = useSession(); const navigate = useNavigate(); const location = useLocation(); const requested = (location.state as { from?: string } | null)?.from ?? '/'
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setError(''); setBusy(true)
    try {
      if (isLogin) { const user = await session.login(email.trim(), password, '/'); navigate(safeReturn(requested, user.role), { replace: true }) }
      else { await api.register(name.trim(), email.trim(), password); setPassword(''); setSuccess(true) }
    } catch (e) {
      const message = e instanceof Error ? e.message : 'No fue posible completar la solicitud.'
      setError(e instanceof ApiError && e.status === 429 && e.retryAfter ? `${message} Vuelve a intentarlo en ${e.retryAfter} segundos.` : message)
    } finally { setBusy(false) }
  }
  return <section className="auth-section"><div className="auth-wrap"><div className="auth-intro"><p className="eyebrow light"><span /> HOSPEDAJE VARGAS</p><h1>Tu próxima estancia comienza aquí.</h1><p>Accede a tu cuenta y continúa explorando nuestros espacios.</p><div className="auth-intro-mark"><Icon name="bed" /></div></div>
    <div className="auth-panel"><Link className="back-link" to="/">← Volver al inicio</Link><p className="eyebrow"><span /> TU CUENTA</p><h2>{isLogin ? 'Bienvenido de nuevo' : 'Crea tu cuenta'}</h2><p className="auth-subtitle">{isLogin ? 'Ingresa tus datos para iniciar sesión.' : 'Regístrate para continuar como cliente.'}</p>
      {success ? <div className="success-panel" role="status"><strong>Tu cuenta fue creada.</strong><p>Ahora puedes iniciar sesión con tus datos.</p><Link className="button button-primary full" to="/login" state={{ from: requested }}>Iniciar sesión <Icon name="arrow" /></Link></div> : <form onSubmit={submit}>
        {!isLogin && <label htmlFor="name">Nombre completo<input id="name" autoComplete="name" maxLength={120} required value={name} onChange={e => setName(e.target.value)} /></label>}
        <label htmlFor="email">Correo electrónico<input id="email" type="email" autoComplete="email" maxLength={254} required value={email} onChange={e => setEmail(e.target.value)} /></label>
        <label htmlFor="password">Contraseña</label><div className="password-field"><input id="password" type={visible ? 'text' : 'password'} autoComplete={isLogin ? 'current-password' : 'new-password'} minLength={isLogin ? undefined : 12} maxLength={128} required value={password} onChange={e => setPassword(e.target.value)} aria-describedby={!isLogin ? 'password-hint' : undefined} /><button type="button" onClick={() => setVisible(!visible)} aria-label={visible ? 'Ocultar contraseña' : 'Mostrar contraseña'}>{visible ? 'Ocultar' : 'Mostrar'}</button></div>
        {!isLogin && <p className="field-hint" id="password-hint">Usa entre 12 y 128 caracteres.</p>}
        {error && <p className="form-error" role="alert">{error}</p>}
        <button className="button button-primary full" disabled={busy} type="submit">{busy ? 'Un momento…' : isLogin ? 'Iniciar sesión' : 'Crear cuenta'} <Icon name="arrow" /></button>
      </form>}
      {!success && <p className="auth-switch">{isLogin ? '¿Aún no tienes cuenta?' : '¿Ya tienes una cuenta?'} <Link to={isLogin ? '/registro' : '/login'} state={{ from: requested }}>{isLogin ? 'Regístrate' : 'Inicia sesión'}</Link></p>}
    </div></div></section>
}
