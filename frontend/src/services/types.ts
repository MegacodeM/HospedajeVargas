export type Role = 'ADMIN' | 'RECEPTIONIST' | 'HOUSEKEEPING' | 'CUSTOMER'
export interface User { id: string; name: string; email: string; role: Role; active: boolean; version: number }
export interface Page<T> { items: T[]; page: number; pageSize: number; total: number }
export interface Media { id: string; url: string }
export interface Room { id: string; typeName: string; capacity: number; description: string; photo: Media | null; indicativeNightPrice: string; currency: string }
export interface Website {
  site: { name: string; title: string; description: string; demo: boolean; cover: Media | null }
  services: { id: string; name: string; description: string }[]
  contact: { phone: string | null; email: string | null; locationText: string }
  policy: { version: string; displayText: string; operationalText: string } | null
}
