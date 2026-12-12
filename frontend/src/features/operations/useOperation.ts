import { useRef, useState } from 'react'
import { ApiError, mutate } from '../../services/http'
import { clearUncertain, isUncertain, markUncertain } from '../reservations/intent'
interface Intent { path: string; body: object; key: string }
export function useOperation(name: string, refresh: () => Promise<void>) {
  const [uncertain, setUncertain] = useState(() => isUncertain(name)); const [checked, setChecked] = useState(false); const [busy, setBusy] = useState(false); const [error, setError] = useState(''); const [message, setMessage] = useState(''); const [result, setResult] = useState<unknown>(null); const current = useRef<Intent | null>(null); const sending = useRef(false)
  async function execute(saved: Intent, retrying: boolean) {
    if (sending.current) return; sending.current = true; setBusy(true); setError(''); setMessage('')
    try { markUncertain(name) } catch { setUncertain(true); setError('No se pudo preparar la recuperación segura. Solicita conciliación.'); sending.current = false; setBusy(false); return }
    try { const response = await mutate<unknown>(saved.path, saved.body, 'POST', saved.key); clearUncertain(name); current.current = null; setUncertain(false); setChecked(false); setResult(response); setMessage('Operación registrada.'); try { await refresh() } catch { setError('La operación terminó, pero no se pudo actualizar la consulta.') } }
    catch (e) { if (!retrying && e instanceof ApiError && e.status >= 400 && e.status < 500 && e.status !== 429) { clearUncertain(name); current.current = null; setUncertain(false); setError(e.status === 409 && saved.path.endsWith('/check-in') ? 'El ingreso fue rechazado. Comprueba la fecha y horario, el estado de la reserva y si la habitación está libre, limpia y operativa; consulta el tablero para revisar bloqueos y tareas.' : e.message); try { await refresh() } catch { /* Keep the original error. */ } } else { setUncertain(true); setChecked(false); setError('El resultado es incierto. Consulta el estado antes de recuperar la operación.') } }
    finally { sending.current = false; setBusy(false) }
  }
  function start(path: string, body: object) { if (uncertain || busy || sending.current) return; const saved = { path, body, key: crypto.randomUUID() }; current.current = saved; void execute(saved, false) }
  async function consult() { setBusy(true); try { await refresh(); setChecked(true); setError('') } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo consultar.') } finally { setBusy(false) } }
  return { uncertain, checked, busy, error, message, result, start, consult, retry: () => current.current && void execute(current.current, true), canRetry: !!current.current }
}
