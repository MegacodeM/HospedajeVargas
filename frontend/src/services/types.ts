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
export interface Selection { roomId: string; arrival: string; departure: string; guests: number }
export interface Night { date: string; amount: string; kind: 'BASE' | 'FESTIVE' }
export interface Quote extends Selection { currency: string; nights: Night[]; total: string; policyVersion: string; policyTextRevision: number; policyText: string; quoteToken: string }
export interface Availability { room: Room; quote: Quote }
export interface Reservation { id: string; code: string; roomId: string; arrival: string; departure: string; guests: number; channel: string; status: string; total: string; currency: string; policyVersion: string; expiresAt: string; checkedInAt: string | null; checkedOutAt: string | null; version: number; priceBreakdown?: Night[] }
export interface Payment { id: string; reservationId: string; status: string; amount: string; currency: string; recordedAt: string; label: string; reversal: { id: string; amount: string; currency: string; recordedAt: string; reasonCode: string } | null }
export interface PaymentResult { payment: Payment; reservation: Reservation }
export interface Notification { id: string; kind: string; message: string; resourceId: string; createdAt: string; readAt: string | null }
