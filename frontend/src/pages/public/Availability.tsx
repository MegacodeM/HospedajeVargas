import { useEffect, useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api, mediaUrl } from '../../services/http'
import type { Availability as AvailableRoom, Page } from '../../services/types'
import { Failure, Loading } from '../../components/Feedback'
import { selectionQuery } from '../../features/reservations/selection'

export default function Availability() {
  const [params, setParams] = useSearchParams(); const [arrival, setArrival] = useState(params.get('arrival') ?? ''); const [departure, setDeparture] = useState(params.get('departure') ?? ''); const [guests, setGuests] = useState(params.get('guests') ?? '1')
  const [result, setResult] = useState<Page<AvailableRoom> | null>(null); const [loading, setLoading] = useState(false); const [error, setError] = useState(''); const [page, setPage] = useState(1); const [run, setRun] = useState(0)
  const dateIn = params.get('arrival') ?? ''; const dateOut = params.get('departure') ?? ''; const count = Number(params.get('guests'))
  useEffect(() => {
    if (!dateIn || !dateOut || dateOut <= dateIn || !Number.isInteger(count) || count < 1 || count > 100) return
    const controller = new AbortController(); let live = true
    setLoading(true); setError(''); setResult(null)
    void api.availability(dateIn, dateOut, count, page, controller.signal).then(data => { if (live) setResult(data) }).catch(e => { if (live) setError(e instanceof Error ? e.message : 'No se pudo consultar disponibilidad.') }).finally(() => { if (live) setLoading(false) })
    return () => { live = false; controller.abort() }
  }, [dateIn, dateOut, count, page, run])
  function submit(e: FormEvent) {
    e.preventDefault(); setResult(null); setError('')
    const number = Number(guests)
    const today = new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Lima', year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date())
    const nights = (Date.parse(`${departure}T00:00:00Z`) - Date.parse(`${arrival}T00:00:00Z`)) / 86400000
    if (!arrival || !departure || arrival < today || !Number.isInteger(nights) || nights < 1 || nights > 30 || !Number.isInteger(number) || number < 1 || number > 100) { setError('Revisa las fechas: el ingreso no puede ser pasado y la estancia debe tener entre 1 y 30 noches.'); return }
    setPage(1); setRun(x => x + 1); setParams({ arrival, departure, guests: String(number) })
  }
  return <section className="container section"><p className="eyebrow"><span /> PLANEA TU ESTANCIA</p><h1>Buscar disponibilidad</h1><p>Consulta habitaciones disponibles para tus fechas; la reserva se confirma después del pago simulado.</p>
    <form className="search-panel" onSubmit={submit}>
      <label>Fecha de llegada<input type="date" required value={arrival} onChange={e => setArrival(e.target.value)} /></label>
      <label>Fecha de salida<input type="date" required value={departure} min={arrival || undefined} onChange={e => setDeparture(e.target.value)} /></label>
      <label>Huéspedes<input type="number" min="1" max="100" required value={guests} onChange={e => setGuests(e.target.value)} /></label>
      <button className="button button-primary" type="submit">Buscar habitaciones</button>
    </form>
    {loading && <Loading label="Buscando disponibilidad…" />}{error && <Failure message={error} />}
    {result && <><div className="section-heading"><div><h2>Habitaciones disponibles</h2><p>{result.total} resultados para las fechas seleccionadas</p></div></div>
      {result.items.length ? <div className="room-grid">{result.items.map(({ room, quote }) => { const photo = mediaUrl(room.photo?.url); return <article className="room-card" key={room.id}>
        <div className="room-image">{photo ? <img src={photo} alt="" loading="lazy" /> : <div className="image-placeholder">Imagen no disponible</div>}<span className="room-badge">{room.typeName}</span></div>
        <div className="room-body"><h3>{room.typeName}</h3><p>Hasta {room.capacity} personas</p><p className="room-description">{room.description}</p><div className="room-bottom"><p><span className="price">S/ {quote.total}</span><span className="price-note"> / estancia estimada</span></p><Link className="card-link" to={`/reservar/${room.id}?${selectionQuery({ arrival: dateIn, departure: dateOut, guests: count })}`}>Seleccionar →</Link></div></div>
      </article> })}</div> : <div className="empty-state">No encontramos habitaciones para esta búsqueda. Prueba otras fechas.</div>}
      <div className="pager"><button className="button button-outline" disabled={page <= 1} onClick={() => setPage(page - 1)}>Anterior</button><span>Página {page}</span><button className="button button-outline" disabled={page * result.pageSize >= result.total} onClick={() => setPage(page + 1)}>Siguiente</button></div>
    </>}
  </section>
}
