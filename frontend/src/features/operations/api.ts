import { request, mutate } from '../../services/http'
import type { Page, Quote, Reservation, Selection } from '../../services/types'
export interface Room { id: string; number: string; capacity: number; occupancy: string; cleaning: string; operability: string }
export interface Task { id: string; roomId: string; roomNumber: string; status: string; assigneeId: string | null; nextArrival: string | null; version: number }
export interface Incident { id: string; roomId: string; severity: string; description: string; status: string }
export interface Board { rooms: Room[]; arrivals: Reservation[]; departures: Reservation[]; tasks: Task[]; incidents: Incident[]; conflicts: { roomId: string; code: string }[]; page: number; pageSize: number; total: number; asOf: string }
export interface Candidate { id: string; name: string }
const params = (v: Record<string, string | number>) => new URLSearchParams(Object.entries(v).filter(([, value]) => value !== '').map(([key, value]) => [key, String(value)])).toString()
export const operations = {
  board: (page: number, date: string) => request<Board>(`/operations/board?${params({ page, pageSize: 20, date })}`),
  availability: (arrival: string, departure: string, guests: number, page: number) => request<Page<{room: Room; quote: Quote}>>(`/operations/availability?${params({ arrival, departure, guests, page, pageSize: 20 })}`),
  quote: (s: Selection) => request<Quote>(`/operations/quote?${params({ ...s })}`),
  create: (body: object, key: string) => mutate<Reservation>('/operations/reservations', body, 'POST', key),
  reservations: (page: number, status: string, code: string, from = '', to = '') => request<Page<Reservation>>(`/reservations?${params({ page, pageSize: 20, status, code, from, to })}`),
  tasks: (page: number) => request<Page<Task>>(`/operations/cleaning-tasks?${params({ page, pageSize: 20 })}`),
  candidates: (page: number) => request<Page<Candidate>>(`/operations/housekeeping-candidates?${params({ page, pageSize: 20 })}`),
  assign: (id: string, assigneeId: string, version: number) => mutate<Task>(`/operations/cleaning-tasks/${encodeURIComponent(id)}/assignee`, { assigneeId, version }, 'PUT'),
  incidents: (page: number, roomId = '', status = '') => request<Page<Incident>>(`/operations/incidents?${params({ page, pageSize: 20, roomId, status })}`),
}
