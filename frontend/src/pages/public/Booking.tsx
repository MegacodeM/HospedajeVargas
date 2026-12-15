import { useEffect, useMemo, useRef, useState, type FormEvent } from 'react'
import { Link, useLocation, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { useSession } from '../../app/session'
import { Failure, Loading } from '../../components/Feedback'
import { clearUncertain, isUncertain, markUncertain } from '../../features/reservations/intent'
import { querySelection } from '../../features/reservations/selection'
import { api, ApiError, mediaUrl } from '../../services/http'
import type { Quote, Reservation, Room } from '../../services/types'

type Intent = { key: string; body: { roomId: string; arrival: string; departure: string; guests: number; quoteToken: string; guestName: string; contact: { email: string | null; phone: string | null } } }
export default function Booking() {
  const { id = '' } = useParams(); const [params] = useSearchParams(); const location = useLocation(); const navigate = useNavigate(); const { user, loading: sessionLoading } = useSession()
  const selection = useMemo(() => querySelection(id, params), [id, params]); const [quote, setQuote] = useState<Quote | null>(null); const [room, setRoom] = useState<Room | null>(null)
  const [loading, setLoading] = useState(true); const [error, setError] = useState(''); const [refreshIndex, setRefreshIndex] = useState(0)
  const [guestName, setGuestName] = useState(''); const [email, setEmail] = useState(''); const [phone, setPhone] = useState(''); const [accepted, setAccepted] = useState(false)
  const [busy, setBusy] = useState(false); const [unknown, setUnknown] = useState(() => isUncertain('create')); const [checked, setChecked] = useState(false); const [candidates, setCandidates] = useState<Reservation[] | null>(null)
  const intent = useRef<Intent | null>(null); const sending = useRef(false)
  useEffect(() => {
    if (!selection) { setLoading(false); return }
    let live = true; const controller = new AbortController(); setLoading(true); setError(''); setAccepted(false); setQuote(null)
    Promise.all([api.quote(selection, controller.signal), api.room(selection.roomId)]).then(([q, r]) => { if (live) { setQuote(q); setRoom(r) } }).catch(e => { if (live) setError(e instanceof Error ? e.message : 'No se pudo obtener la cotización.') }).finally(() => { if (live) setLoading(false) })
    return () => { live = false; controller.abort() }
  }, [selection, refreshIndex])
  async function send(saved: Intent) {
    if (sending.current) return; sending.current = true; setBusy(true); setError('')
    try { markUncertain('create') } catch { sending.current = false; setBusy(false); setUnknown(true); setError('No se pudo preparar la recuperación segura. Consulta tus reservas antes de continuar.'); return }
    try { const result = await api.createReservation(saved.body, saved.key); clearUncertain('create'); setUnknown(false); intent.current = null; navigate(`/reservar/${result.id}/pago`, { replace: true }) }
    catch (e) {
      if (e instanceof ApiError && (e.status === 0 || e.status === 503)) { setUnknown(true); setChecked(false); setError('No se conoce el resultado. Consulta tus reservas antes de intentar recuperar la misma operación.') }
      else { clearUncertain('create'); setUnknown(false); intent.current = null; setAccepted(false)
        if (e instanceof ApiError && e.status === 409) { setError('La disponibilidad, tarifa o política cambió. Solicita una nueva cotización y vuelve a aceptarla.'); setQuote(null) }
        else setError(e instanceof Error ? e.message : 'No se pudo crear la reserva.') }
    } finally { sending.current = false; setBusy(false) }
  }
  function submit(e: FormEvent) {
    e.preventDefault(); if (!quote || !selection || !accepted || !user || user.role !== 'CUSTOMER' || unknown || sending.current) return
    if (!email.trim() && !phone.trim()) { setError('Indica un correo o teléfono de contacto.'); return }
    const saved: Intent = { key: crypto.randomUUID(), body: { ...selection, quoteToken: quote.quoteToken, guestName: guestName.trim(), contact: { email: email.trim() || null, phone: phone.trim() || null } } }
    intent.current = saved; void send(saved)
  }
  async function consult() { setBusy(true); try { const data = await api.reservations(1); setCandidates(data.items); setChecked(true); setError('') } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo consultar tus reservas.') } finally { setBusy(false) } }
  if (!selection) return <section className="container section"><h1>Selecciona tus fechas</h1><p>Necesitamos una búsqueda válida para cotizar.</p><Link className="button button-primary" to="/disponibilidad">Buscar disponibilidad</Link></section>
  return <section className="container section booking-layout"><div><p className="eyebrow"><span /> TU ESTANCIA</p><h1>Revisa tu cotización</h1><p>La cotización no bloquea la habitación. Los importes y condiciones provienen del servidor.</p>
    {loading ? <Loading label="Preparando cotización…" /> : error && !quote && !unknown ? <><Failure message={error} /><button className="button button-outline" onClick={() => setRefreshIndex(x => x + 1)}>Obtener nueva cotización</button></> : quote && <>
      <div className="booking-card"><h2>{room?.typeName ?? 'Habitación'}</h2><p>Del {quote.arrival} al {quote.departure} · {quote.guests} huéspedes · {quote.nights.length} {quote.nights.length === 1 ? 'noche' : 'noches'}</p>
        <h3>Detalle por noche</h3><ul className="detail-list">{quote.nights.map(n => <li key={n.date}><span>{n.date} · {n.kind === 'FESTIVE' ? 'Tarifa festiva' : 'Tarifa base'}</span><strong>S/ {n.amount}</strong></li>)}</ul>
        <div className="total-line"><span>Total {quote.currency}</span><strong>S/ {quote.total}</strong></div>
      </div><div className="booking-card"><h2>Condiciones de tu estancia</h2><p>Política {quote.policyVersion} · revisión {quote.policyTextRevision}</p><p className="policy-snapshot">{quote.policyText}</p></div>
      {sessionLoading ? <Loading label="Comprobando sesión…" /> : !user ? <div className="booking-card"><h2>Continúa con tu cuenta</h2><p>Inicia sesión para confirmar. Después volveremos a consultar la cotización.</p><Link className="button button-primary" to="/login" state={{ from: location.pathname + location.search }}>Iniciar sesión</Link> <Link className="text-link" to="/registro" state={{ from: location.pathname + location.search }}>Crear cuenta</Link></div> : user.role !== 'CUSTOMER' ? <Failure message="Esta reserva está disponible para cuentas de cliente." /> : <form className="booking-card" onSubmit={submit}>
        <h2>Datos de la reserva</h2><fieldset disabled={busy || unknown}><label>Nombre del huésped<input value={guestName} required maxLength={120} onChange={e => setGuestName(e.target.value)} /></label><label>Correo de contacto<input type="email" maxLength={254} value={email} onChange={e => setEmail(e.target.value)} /></label><label>Teléfono de contacto<input type="tel" maxLength={30} value={phone} onChange={e => setPhone(e.target.value)} /></label><label className="check-line"><input type="checkbox" checked={accepted} onChange={e => setAccepted(e.target.checked)} required /> He leído y acepto las condiciones mostradas arriba.</label><button className="button button-primary" disabled={!accepted} type="submit">{busy ? 'Creando reserva…' : 'Confirmar y continuar'}</button></fieldset>
      </form>}
    </>}
    {error && (quote || unknown) && <Failure message={error} />}
    {unknown && <div className="booking-card" role="status"><h2>Resultado pendiente de consulta</h2><p>La operación pudo haberse completado. No iniciaremos una reserva nueva automáticamente.</p><button className="button button-outline" disabled={busy} onClick={() => void consult()}>Consultar mis reservas</button>
      {candidates && <><p>Resultados recientes de tu cuenta:</p><ul>{candidates.map(r => <li key={r.id}><Link to={`/mis-reservas/${r.id}`}>{r.code}</Link> · {r.arrival} a {r.departure} · {r.status}</li>)}</ul></>}
      {checked && intent.current ? <button className="button button-primary" disabled={busy} onClick={() => void send(intent.current!)}>Recuperar la misma operación</button> : checked && <p>La información de la solicitud ya no está en esta pestaña. Solicita conciliación antes de iniciar otra reserva.</p>}
    </div>}
  </div><section className="booking-aside" aria-label="Información sobre la reserva">{mediaUrl(room?.photo?.url) && <img src={mediaUrl(room?.photo?.url)} alt={room?.typeName} width="600" height="300" />}<strong>Reserva segura</strong><p>Los datos se comprueban nuevamente al confirmar. La disponibilidad puede cambiar.</p><p>Pago exclusivamente simulado, sin tarjetas ni cobros reales.</p><Link to="/disponibilidad">← Cambiar búsqueda</Link></section></section>
}
