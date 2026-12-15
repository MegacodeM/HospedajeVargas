import type { Availability, Notification, Page, Payment, PaymentResult, Quote, Reservation, Room, Selection, User, Website } from './types'

export class ApiError extends Error {
  constructor(public readonly status: number, message: string, public readonly retryAfter?: string, public readonly code?: string) { super(message) }
}
const messages: Record<number, string> = {
  400: 'Revisa los datos e inténtalo de nuevo.', 401: 'Tu sesión terminó o los datos de acceso son incorrectos.',
  403: 'No tienes permiso para realizar esta acción.', 404: 'No encontramos lo que buscas.',
  409: 'No fue posible completar la solicitud. Revisa los datos e inténtalo de nuevo.',
  429: 'Demasiados intentos. Espera antes de volver a intentarlo.', 503: 'El servicio no está disponible en este momento. Inténtalo más tarde.',
}
export async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response
  try { response = await fetch(`/api/v1${path}`, { ...init, credentials: 'same-origin', cache: 'no-store' }) }
  catch { throw new ApiError(0, 'No pudimos conectar con el servicio. Comprueba tu conexión.') }
  if (!response.ok) {
    if (response.status === 401 && !path.startsWith('/auth/')) window.dispatchEvent(new Event('hv:session-expired'))
    let code: string | undefined
    if (response.headers.get('content-type')?.includes('application/problem+json')) {
      try { const problem = await response.json() as { code?: unknown }; if (typeof problem.code === 'string') code = problem.code } catch { /* Keep the generic safe message. */ }
    }
    const detail = code === 'CSRF_INVALID' ? 'La verificación de seguridad expiró. Inténtalo de nuevo.' : code === 'DUPLICATE_RESOURCE' ? 'No se pudo crear la cuenta con esos datos.' : messages[response.status]
    throw new ApiError(response.status, detail ?? 'Ocurrió un error. Inténtalo más tarde.', response.headers.get('Retry-After') ?? undefined, code)
  }
  return response.status === 204 ? undefined as T : await response.json() as T
}
export async function mutate<T>(path: string, body: object, method = 'POST', key?: string): Promise<T> {
  const { requestToken } = await request<{ requestToken: string }>('/auth/csrf')
  return request<T>(path, { method, headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': requestToken, ...(key ? { 'Idempotency-Key': key } : {}) }, body: JSON.stringify(body) })
}
const parameters = (value: object) => new URLSearchParams(Object.entries(value).map(([key, item]) => [key, String(item)])).toString()
export const api = {
  website: () => request<Website>('/public/website'),
  rooms: (page = 1, pageSize = 12) => request<Page<Room>>(`/public/rooms?page=${page}&pageSize=${pageSize}`),
  room: (id: string) => request<Room>(`/public/rooms/${encodeURIComponent(id)}`),
  me: () => request<User>('/auth/me'),
  register: (name: string, email: string, password: string) => mutate<User>('/auth/register', { name, email, password }),
  login: (email: string, password: string, returnPath: string) => mutate<{ user: User; returnPath: string | null }>('/auth/login', { email, password, returnPath }),
  logout: () => mutate<void>('/auth/logout', {}),
  csrf: () => request<{ requestToken: string }>('/auth/csrf'),
  availability: (arrival: string, departure: string, guests: number, page = 1, signal?: AbortSignal) => request<Page<Availability>>(`/public/availability?${parameters({ arrival, departure, guests, page, pageSize: 12 })}`, { signal }),
  quote: (selection: Selection, signal?: AbortSignal) => request<Quote>(`/public/quote?${parameters(selection)}`, { signal }),
  createReservation: (body: object, key: string) => mutate<Reservation>('/reservations', body, 'POST', key),
  reservations: (page = 1) => request<Page<Reservation>>(`/reservations?page=${page}&pageSize=20`),
  reservation: (id: string) => request<Reservation>(`/reservations/${encodeURIComponent(id)}`),
  cancelReservation: (id: string, body: object, key: string) => mutate<Reservation>(`/reservations/${encodeURIComponent(id)}/cancel`, body, 'POST', key),
  pay: (id: string, body: object, key: string) => mutate<PaymentResult>(`/reservations/${encodeURIComponent(id)}/payments`, body, 'POST', key),
  payments: (id: string, page = 1) => request<Page<Payment>>(`/reservations/${encodeURIComponent(id)}/payments?page=${page}&pageSize=20`),
  payment: (id: string, paymentId: string) => request<Payment>(`/reservations/${encodeURIComponent(id)}/payments/${encodeURIComponent(paymentId)}`),
  notifications: (page = 1) => request<Page<Notification>>(`/me/notifications?page=${page}&pageSize=20`),
  markRead: (id: string) => mutate<Notification>(`/me/notifications/${encodeURIComponent(id)}/read`, {}, 'PUT'),
}
// Media must remain on this origin and in the backend's public media namespace.
export function mediaUrl(url: string | undefined): string | undefined {
  return url && /^\/media\/(?:rooms|website)\/[0-9a-f-]+\.png$/i.test(url) ? url : undefined
}
