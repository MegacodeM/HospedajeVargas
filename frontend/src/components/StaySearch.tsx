import { useState, type FormEvent } from 'react'
import { Icon } from './Icon'

export type SearchDates = { arrival: string; departure: string; guests: string }
type Props = { initial?: SearchDates; compact?: boolean; onSearch: (dates: SearchDates) => void }

export function StaySearch({ initial, compact = false, onSearch }: Props) {
  const [arrival, setArrival] = useState(initial?.arrival || '')
  const [departure, setDeparture] = useState(initial?.departure || '')
  const [guests, setGuests] = useState(initial?.guests || '1')
  const [error, setError] = useState('')
  function submit(event: FormEvent) {
    event.preventDefault()
    const today = new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Lima', year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date())
    const nights = (Date.parse(departure) - Date.parse(arrival)) / 86400000
    const count = Number(guests)
    if (arrival < today || !Number.isInteger(nights) || nights < 1 || nights > 30 || !Number.isInteger(count) || count < 1 || count > 100) {
      setError('Revisa las fechas: el ingreso no puede ser pasado y la estancia debe tener entre 1 y 30 noches.')
      return
    }
    setError('')
    onSearch({ arrival, departure, guests })
  }
  return <form className={'stay-search' + (compact ? ' floating-search' : '')} onSubmit={submit} aria-label="Consulta de disponibilidad">
    <label><Icon name="calendar" /><span>{compact ? 'Fecha de ingreso' : 'Fecha de llegada'}<input type="date" required value={arrival} onChange={e => setArrival(e.target.value)} /></span></label>
    <label><Icon name="calendar" /><span>Fecha de salida<input type="date" required value={departure} min={arrival || undefined} onChange={e => setDeparture(e.target.value)} /></span></label>
    <label><Icon name="user" /><span>Huéspedes<input type="number" min="1" max="100" required value={guests} onChange={e => setGuests(e.target.value)} /></span></label>
    <button className="button button-primary" type="submit"><Icon name="search" />{compact ? 'Buscar disponibilidad' : 'Buscar habitaciones'}</button>
    {error && <p className="search-error" role="alert">{error}</p>}
  </form>
}
