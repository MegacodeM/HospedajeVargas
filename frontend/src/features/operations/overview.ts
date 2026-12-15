import { operations, type Board } from './api'
import type { Page, Reservation } from '../../services/types'
import { nextDay } from '../../pages/receptionist/dates'

async function completePages<T extends {page:number;pageSize:number;total:number}>(load: (n:number) => Promise<T>, ids: (page:T) => string[]) {
  const first = await load(1)
  const pages = [first]
  for (let n = 2; n <= Math.ceil(first.total / first.pageSize); n++) {
    const page = await load(n)
    if (page.page !== n || page.total !== first.total || page.pageSize !== first.pageSize) throw new Error('Los datos cambiaron durante la consulta. Vuelve a cargar el tablero.')
    pages.push(page)
  }
  const keys = pages.flatMap(ids)
  if (keys.length !== first.total || new Set(keys).size !== first.total) throw new Error('La consulta paginada cambió. Vuelve a cargar el tablero.')
  return pages
}

export async function loadOverview(day:string) {
  const [boards, daily, active] = await Promise.all([
    completePages<Board>(n => operations.board(n, day), p => p.rooms.map(r => r.id)),
    operations.reservations(1, '', '', day, nextDay(day)),
    completePages<Page<Reservation>>(n => operations.reservations(n, 'CHECK_IN', ''), p => p.items.map(r => r.id)),
  ])
  const rooms = boards.flatMap(b => b.rooms)
  const number = new Map(rooms.map(r => [r.id,r.number]))
  const blocked = new Set(boards.flatMap(b => b.conflicts.filter(c => c.code === 'BLOCKED_FOR_DATE').map(c => c.roomId)))
  const categories = [
    { label: 'Ocupadas', color: '#940e40', count: 0 },
    { label: 'Libres y preparadas', color: '#f7a8c4', count: 0 },
    { label: 'Libres con bloqueo', color: '#9494a6', count: 0 },
    { label: 'Otros estados', color: '#d4a46b', count: 0 },
  ]
  for (const room of rooms) {
    if (room.occupancy === 'OCUPADA') categories[0].count++
    else if (room.occupancy === 'LIBRE' && (blocked.has(room.id) || room.operability !== 'OPERATIVA')) categories[2].count++
    else if (room.occupancy === 'LIBRE' && room.cleaning === 'LIMPIA') categories[1].count++
    else categories[3].count++
  }
  const stays = active.flatMap(p => p.items).sort((a,b) => a.departure.localeCompare(b.departure) || a.code.localeCompare(b.code))
  return { daily, number, stays, categories, roomTotal: rooms.length,
    guests: stays.reduce((sum,stay) => sum + stay.guests, 0),
    arrivals: new Set(boards.flatMap(b => b.arrivals.filter(r => r.arrival === day && r.status === 'CONFIRMADA').map(r => r.id))).size,
    departures: stays.filter(r => r.departure === day).length }
}
