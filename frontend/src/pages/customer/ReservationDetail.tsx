import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import { api, ApiError } from '../../services/http'
import type { Page, Payment, PaymentResult, Reservation } from '../../services/types'
import { clearUncertain, isUncertain, markUncertain } from '../../features/reservations/intent'
import { displayInstant } from '../../features/reservations/selection'
import { Failure, Loading } from '../../components/Feedback'

type Intent = { key: string; body: object; operation: 'pay' | 'cancel' }
export default function ReservationDetail() {
  const { id = '' } = useParams(); const [reservation, setReservation] = useState<Reservation | null>(null); const [payments, setPayments] = useState<Page<Payment> | null>(null)
  const [loading, setLoading] = useState(true); const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [notice, setNotice] = useState(''); const [paymentPage, setPaymentPage] = useState(1)
  const [scenario, setScenario] = useState('STANDARD_DEMO'); const [reason, setReason] = useState(''); const [confirm, setConfirm] = useState(false); const [now, setNow] = useState(Date.now())
  const [uncertain, setUncertain] = useState(() => isUncertain(`reservation:${id}`)); const [checked, setChecked] = useState(false); const intent = useRef<Intent | null>(null); const sending = useRef(false)
  async function load(page = paymentPage) { const [r, p] = await Promise.all([api.reservation(id), api.payments(id, page)]); setReservation(r); setPayments(p) }
  useEffect(() => { let live = true; setLoading(true); setError(''); Promise.all([api.reservation(id), api.payments(id, paymentPage)]).then(([r, p]) => { if (live) { setReservation(r); setPayments(p) } }).catch(e => { if (live) setError(e instanceof Error ? e.message : 'No se pudo consultar la reserva.') }).finally(() => { if (live) setLoading(false) }); return () => { live = false } }, [id, paymentPage])
  useEffect(() => { const timer = window.setInterval(() => setNow(Date.now()), 1000); return () => window.clearInterval(timer) }, [])
  async function execute(saved: Intent) {
    if (sending.current) return; sending.current = true; setBusy(true); setError(''); setNotice('')
    try { markUncertain(`reservation:${id}`) } catch { sending.current = false; setBusy(false); setUncertain(true); setError('No se pudo preparar la recuperación segura. Consulta el estado antes de continuar.'); return }
    try {
      if (saved.operation === 'pay') { const result: PaymentResult = await api.pay(id, saved.body, saved.key); setReservation(result.reservation); setNotice(result.payment.status === 'APROBADO' ? 'Pago simulado aprobado; la reserva está confirmada.' : 'Pago simulado rechazado. La reserva permanece pendiente según el servidor.') }
      else { const r = await api.cancelReservation(id, saved.body, saved.key); setReservation(r); setNotice('La cancelación fue registrada por el servidor.') }
      clearUncertain(`reservation:${id}`); setUncertain(false); intent.current = null; setConfirm(false)
      try { await load() } catch { setError('La operación se completó, pero no se pudo actualizar el detalle. Consulta de nuevo.') }
    } catch (e) {
      if (e instanceof ApiError && (e.status === 0 || e.status === 503)) { setUncertain(true); setChecked(false); setError('El resultado es incierto. Consulta primero la reserva y sus pagos.') }
      else { clearUncertain(`reservation:${id}`); setUncertain(false); intent.current = null; setError(e instanceof Error ? e.message : 'No se pudo completar la operación.'); try { await load() } catch { /* Keep the original error. */ } }
    } finally { sending.current = false; setBusy(false) }
  }
  function pay(e: FormEvent) { e.preventDefault(); if (busy || uncertain || sending.current) return; const saved: Intent = { operation: 'pay', key: crypto.randomUUID(), body: { scenario } }; intent.current = saved; void execute(saved) }
  function cancel(e: FormEvent) { e.preventDefault(); if (!confirm || busy || uncertain || sending.current) return; const saved: Intent = { operation: 'cancel', key: crypto.randomUUID(), body: { confirmed: true, reason: reason.trim() || null } }; intent.current = saved; void execute(saved) }
  async function consult() { setBusy(true); try { await load(); setChecked(true); setError('') } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo consultar el estado.') } finally { setBusy(false) } }
  if (loading) return <section className="container section"><Loading /></section>
  if (!reservation) return <section className="container section"><Failure message={error || 'Reserva no disponible.'} /><Link to="/mis-reservas">Volver a mis reservas</Link></section>
  const seconds = Math.max(0, Math.floor((Date.parse(reservation.expiresAt) - now) / 1000))
  return <section className="container section"><Link className="back-link" to="/mis-reservas">← Mis reservas</Link><p className="eyebrow"><span /> TU ESTANCIA</p><h1>Reserva {reservation.code}</h1><p><span className="status-pill">{reservation.status.replaceAll('_', ' ')}</span></p>
    <div className="detail-grid"><div><div className="booking-card"><h2>Resumen</h2><p>{reservation.arrival} → {reservation.departure} · {reservation.guests} huéspedes</p><p>Política: {reservation.policyVersion}</p><div className="total-line"><span>Importe congelado</span><strong>S/ {reservation.total} {reservation.currency}</strong></div>{reservation.priceBreakdown && <ul className="detail-list">{reservation.priceBreakdown.map(n => <li key={n.date}><span>{n.date} · {n.kind === 'FESTIVE' ? 'Festiva' : 'Base'}</span><strong>S/ {n.amount}</strong></li>)}</ul>}</div>
      {reservation.status === 'PENDIENTE' && <form className="booking-card" onSubmit={pay}><p className="demo-label">DEMOSTRACIÓN ACADÉMICA</p><h2>Pago simulado</h2><p>No se solicitan tarjetas ni se realizan cobros reales.</p><p>Vencimiento informado: {displayInstant(reservation.expiresAt)} · contador orientativo {Math.floor(seconds / 60)}:{String(seconds % 60).padStart(2, '0')}. El servidor decide la vigencia.</p><fieldset disabled={busy || uncertain}><label>Escenario<select value={scenario} onChange={e => setScenario(e.target.value)}><option value="STANDARD_DEMO">Simular pago aprobado</option><option value="DECLINE_DEMO">Simular pago rechazado</option></select></label><button className="button button-primary" type="submit">{busy ? 'Procesando…' : 'Confirmar pago simulado'}</button></fieldset></form>}
      {(reservation.status === 'PENDIENTE' || reservation.status === 'CONFIRMADA') && <form className="booking-card" onSubmit={cancel}><h2>Cancelar reserva</h2><p>La cancelación está sujeta a la política aceptada y a la validación del servidor. Si corresponde, se registrará una reversión simulada total.</p><p><Link className="text-link" to="/politicas">Consultar condiciones publicadas</Link> · Pueden diferir de la versión aceptada.</p><fieldset disabled={busy || uncertain}><label>Motivo opcional<textarea maxLength={500} value={reason} onChange={e => setReason(e.target.value)} /></label><label className="check-line"><input type="checkbox" checked={confirm} onChange={e => setConfirm(e.target.checked)} /> Confirmo que deseo cancelar esta reserva.</label><button className="button button-outline" disabled={!confirm} type="submit">Confirmar cancelación</button></fieldset></form>}
      {notice && <p className="success-panel" role="status">{notice}</p>}{error && <Failure message={error} />}
      {uncertain && <div className="booking-card"><h2>Resultado pendiente de consulta</h2><p>La operación pudo haberse completado. Revisa el estado y los pagos antes de continuar.</p><button className="button button-outline" disabled={busy} onClick={() => void consult()}>Consultar reserva y pagos</button>{checked && intent.current ? <button className="button button-primary" disabled={busy} onClick={() => void execute(intent.current!)}>Recuperar la misma operación</button> : checked && <p>La solicitud ya no está en esta pestaña. Solicita conciliación antes de volver a operar.</p>}</div>}
    </div><section aria-label="Historial de pagos"><div className="booking-card"><h2>Pagos simulados</h2>{!payments?.items.length ? <p>No hay pagos registrados.</p> : <ul className="payments-list">{payments.items.map(p => <li key={p.id}><strong>{p.status} · S/ {p.amount}</strong><p>{displayInstant(p.recordedAt)}</p>{p.reversal && <p>Reversión simulada: S/ {p.reversal.amount} · {displayInstant(p.reversal.recordedAt)}</p>}<Link className="text-link" to={`/mis-reservas/${id}/pagos/${p.id}`}>Ver constancia interna →</Link></li>)}</ul>}{payments && <div className="pager"><button disabled={paymentPage <= 1} onClick={() => setPaymentPage(paymentPage - 1)}>Anterior</button><span>{paymentPage}</span><button disabled={paymentPage * payments.pageSize >= payments.total} onClick={() => setPaymentPage(paymentPage + 1)}>Siguiente</button></div>}</div></section></div>
  </section>
}
