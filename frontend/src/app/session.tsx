import { createContext, useCallback, useContext, useEffect, useRef, useState, type ReactNode } from 'react'
import { api, ApiError } from '../services/http'
import type { Role, User } from '../services/types'

type Session = { user: User | null; loading: boolean; error: string | null; refresh: () => Promise<void>; login: (email: string, password: string, path: string) => Promise<User>; logout: () => Promise<void> }
const Context = createContext<Session | null>(null)
export function SessionProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const generation = useRef(0)
  const refresh = useCallback(async () => {
    const current = ++generation.current
    try { const next = await api.me(); if (current === generation.current) { setUser(next); setError(null) } }
    catch (e) { if (current === generation.current) { setUser(null); setError(e instanceof ApiError && e.status === 401 ? null : e instanceof Error ? e.message : 'No se pudo consultar la sesión.') } }
    finally { if (current === generation.current) setLoading(false) }
  }, [])
  useEffect(() => { void refresh() }, [refresh])
  useEffect(() => {
    const check = () => { if (document.visibilityState === 'visible') void refresh() }
    document.addEventListener('visibilitychange', check)
    return () => document.removeEventListener('visibilitychange', check)
  }, [refresh])
  const login = async (email: string, password: string, path: string) => {
    const result = await api.login(email, password, path); ++generation.current; setUser(result.user); setError(null); setLoading(false)
    try { await api.csrf() } catch { setError('No se pudo renovar la verificación de seguridad. Vuelve a intentarlo antes de una operación.') }
    return result.user
  }
  const logout = async () => { await api.logout(); ++generation.current; setUser(null); try { await api.csrf() } catch { setError('No se pudo renovar la verificación de seguridad.') } }
  return <Context.Provider value={{ user, loading, error, refresh, login, logout }}>{children}</Context.Provider>
}
export function useSession() { const value = useContext(Context); if (!value) throw new Error('SessionProvider requerido'); return value }
export function roleHome(role: Role) { return role === 'CUSTOMER' ? '/' : role === 'ADMIN' ? '/admin' : role === 'RECEPTIONIST' ? '/receptionist' : '/housekeeping' }
export function safeReturn(value: string | null, role: Role): string {
  if (!value || !value.startsWith('/') || value.startsWith('//') || /[\\\u0000-\u001f]/.test(value) || /%2f|%5c|%0[0-9a-f]/i.test(value)) return roleHome(role)
  const allowed = role === 'CUSTOMER' ? /^\/(?:$|habitaciones(?:\/[^/?#]+)?(?:\?[^#]*)?$|politicas$)/ : new RegExp(`^${roleHome(role)}$`)
  return allowed.test(value) ? value : roleHome(role)
}
