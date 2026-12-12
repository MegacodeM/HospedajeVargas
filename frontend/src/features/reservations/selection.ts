import type { Selection } from '../../services/types'

export function querySelection(roomId: string, params: URLSearchParams): Selection | null {
  const arrival = params.get('arrival') ?? ''; const departure = params.get('departure') ?? ''; const guests = Number(params.get('guests'))
  if (!/^[0-9a-f-]{36}$/i.test(roomId) || !/^\d{4}-\d{2}-\d{2}$/.test(arrival) || !/^\d{4}-\d{2}-\d{2}$/.test(departure) || departure <= arrival || !Number.isInteger(guests) || guests < 1 || guests > 100) return null
  return { roomId, arrival, departure, guests }
}
export function selectionQuery(value: Pick<Selection, 'arrival' | 'departure' | 'guests'>) {
  return new URLSearchParams({ arrival: value.arrival, departure: value.departure, guests: String(value.guests) }).toString()
}
export function displayInstant(value: string) { return new Intl.DateTimeFormat('es-PE', { dateStyle: 'medium', timeStyle: 'short', timeZone: 'America/Lima' }).format(new Date(value)) }
