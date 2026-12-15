import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../services/http'
import { Failure, Loading } from '../../components/Feedback'
import type { Page, Reservation } from '../../services/types'
import { CustomerHeading } from '../../components/CustomerHeading'

export default function Reservations() {
  const [page, setPage] = useState(1); const [data, setData] = useState<Page<Reservation> | null>(null); const [loading, setLoading] = useState(true); const [error, setError] = useState(''); const [version, setVersion] = useState(0)
  useEffect(() => { let live = true; setLoading(true); setError(''); api.reservations(page).then(x => { if (live) setData(x) }).catch(e => { if (live) setError(e instanceof Error ? e.message : 'No se pudo consultar tus reservas.') }).finally(() => { if (live) setLoading(false) }); return () => { live = false } }, [page, version])
  return <section className="container section customer-section"><CustomerHeading title="Mis reservas" description="Consulta el estado y los importes históricos de tus estancias." /><div className="customer-actions"><Link className="button button-primary" to="/disponibilidad">Buscar habitación</Link></div>
    {loading ? <Loading /> : error ? <Failure message={error} retry={() => setVersion(x => x + 1)} /> : !data?.items.length ? <div className="empty-state">Aún no tienes reservas.</div> : <><div className="reservation-list">{data.items.map(r => <article className="booking-card reservation-row" key={r.id}><div><span className="status-pill">{r.status.replaceAll('_', ' ')}</span><h2>{r.code}</h2><p>{r.arrival} → {r.departure} · {r.guests} huéspedes</p></div><div><strong>S/ {r.total} {r.currency}</strong><p><Link className="text-link" to={`/mis-reservas/${r.id}`}>Ver reserva y pagos →</Link></p></div></article>)}</div><div className="pager"><button className="button button-outline" disabled={page === 1} onClick={() => setPage(page - 1)}>Anterior</button><span>Página {page}</span><button className="button button-outline" disabled={page * data.pageSize >= data.total} onClick={() => setPage(page + 1)}>Siguiente</button></div></>}
  </section>
}
