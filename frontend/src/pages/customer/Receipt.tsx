import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { api } from '../../services/http'
import type { Payment } from '../../services/types'
import { displayInstant } from '../../features/reservations/selection'
import { Failure, Loading } from '../../components/Feedback'

export default function Receipt() {
  const { id = '', paymentId = '' } = useParams(); const [payment, setPayment] = useState<Payment | null>(null); const [loading, setLoading] = useState(true); const [error, setError] = useState('')
  useEffect(() => { let live = true; api.payment(id, paymentId).then(x => { if (live) setPayment(x) }).catch(e => { if (live) setError(e instanceof Error ? e.message : 'Constancia no disponible.') }).finally(() => { if (live) setLoading(false) }); return () => { live = false } }, [id, paymentId])
  return <section className="container section"><Link className="back-link" to={`/mis-reservas/${id}`}>← Volver a la reserva</Link><p className="eyebrow"><span /> DEMOSTRACIÓN ACADÉMICA</p><h1>Constancia interna</h1>{loading ? <Loading /> : error || !payment ? <Failure message={error || 'Constancia no disponible.'} /> : <div className="booking-card receipt"><p>{payment.label}</p><dl><div><dt>Estado</dt><dd>{payment.status}</dd></div><div><dt>Importe</dt><dd>S/ {payment.amount} {payment.currency}</dd></div><div><dt>Fecha</dt><dd>{displayInstant(payment.recordedAt)}</dd></div><div><dt>Identificador</dt><dd>{payment.id}</dd></div>{payment.reversal && <div><dt>Reversión simulada</dt><dd>S/ {payment.reversal.amount} · {displayInstant(payment.reversal.recordedAt)}</dd></div>}</dl><p>No es un comprobante tributario ni bancario.</p></div>}</section>
}
