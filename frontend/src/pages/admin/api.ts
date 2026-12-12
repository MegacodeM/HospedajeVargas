import { mutate, request } from '../../services/http'
import type { Page, User } from '../../services/types'

export interface BoardRoom { id: string; number: string; occupancy: string; cleaning: string; operability: string }
export interface Board { rooms: BoardRoom[]; page: number; pageSize: number; total: number; asOf: string; conflicts: { roomId: string; code: string }[] }
export interface Occupancy { from: string; to: string; occupiedRoomNights: number; eligibleRoomNights: number; percentage: string | null; asOf: string }
export interface Revenue { gross: string; reversed: string; net: string; currency: string; mode: string; asOf: string }
export interface ReservationReport { groups: { status: string; channel: string; count: number }[]; asOf: string }
export interface Audit { id: string; actorId: string | null; role: string; action: string; resourceId: string | null; at: string; result: string; correlationId: string }
export interface RoomType { id: string; name: string; description: string; capacity: number; active: boolean; version: number }
export interface AdminRoom extends BoardRoom { typeId: string; capacity: number; active: boolean; published: boolean; version: number }
export interface BaseRate { id: string; typeId: string; amount: string; currency: string; version: number }
export interface FestiveRate extends BaseRate { startDate: string; endDate: string; active: boolean }
const q = (params: Record<string, string | number>) => new URLSearchParams(Object.entries(params).filter(([, v]) => v !== '').map(([k, v]) => [k, String(v)])).toString()
export const admin = {
  board: (page: number) => request<Board>(`/operations/board?${q({ page, pageSize: 20 })}`),
  occupancy: (from: string, to: string) => request<Occupancy>(`/admin/reports/occupancy?${q({ from, to })}`),
  revenue: (from: string, to: string) => request<Revenue>(`/admin/reports/revenue?${q({ from, to })}`),
  reservations: (from: string, to: string, status = '', channel = '') => request<ReservationReport>(`/admin/reports/reservations?${q({ from, to, status, channel })}`),
  audit: (page: number, from = '', to = '', action = '', result = '') => request<Page<Audit>>(`/admin/audit?${q({ page, pageSize: 20, from, to, action, result })}`),
  users: (page: number, role = '', active = '') => request<Page<User>>(`/admin/users?${q({ page, pageSize: 20, role, active })}`),
  createUser: (body: object) => mutate<User>('/admin/users', body),
  updateUser: (id: string, body: object) => mutate<User>(`/admin/users/${encodeURIComponent(id)}`, body, 'PATCH'),
  types: (page: number) => request<Page<RoomType>>(`/admin/room-types?${q({ page, pageSize: 20 })}`),
  createType: (body: object) => mutate<RoomType>('/admin/room-types', body),
  updateType: (id: string, body: object) => mutate<RoomType>(`/admin/room-types/${encodeURIComponent(id)}`, body, 'PATCH'),
  rooms: (page: number) => request<Page<AdminRoom>>(`/admin/rooms?${q({ page, pageSize: 20 })}`),
  createRoom: (body: object) => mutate<AdminRoom>('/admin/rooms', body),
  updateRoom: (id: string, body: object) => mutate<AdminRoom>(`/admin/rooms/${encodeURIComponent(id)}`, body, 'PATCH'),
  publication: (id: string, body: object) => mutate<AdminRoom>(`/admin/rooms/${encodeURIComponent(id)}/publication`, body, 'PUT'),
  baseRates: (page: number) => request<Page<BaseRate>>(`/admin/rates/base?${q({ page, pageSize: 20 })}`),
  festiveRates: (page: number) => request<Page<FestiveRate>>(`/admin/rates/festive?${q({ page, pageSize: 20 })}`),
  setBase: (id: string, body: object) => mutate<BaseRate>(`/admin/room-types/${encodeURIComponent(id)}/base-rate`, body, 'PUT'),
  createFestive: (body: object) => mutate<FestiveRate>('/admin/rates/festive', body),
  updateFestive: (id: string, body: object) => mutate<FestiveRate>(`/admin/rates/festive/${encodeURIComponent(id)}`, body, 'PATCH'),
}
