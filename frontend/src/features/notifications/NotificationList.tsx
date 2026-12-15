import { useEffect, useState } from 'react'
import { api } from '../../services/http'
import type { Notification, Page } from '../../services/types'
import { displayInstant } from '../reservations/selection'
import { Failure, Loading } from '../../components/Feedback'

export function NotificationList({ onRead }: { onRead?: () => void } = {}) {
  const [page, setPage] = useState(1); const [data, setData] = useState<Page<Notification> | null>(null); const [loading, setLoading] = useState(true); const [error, setError] = useState(''); const [busy, setBusy] = useState<string | null>(null); const [version, setVersion] = useState(0)
  useEffect(() => { let live = true; setLoading(true); api.notifications(page).then(x => { if (live) { setData(x); setError('') } }).catch(e => { if (live) setError(e instanceof Error ? e.message : 'No se pudieron consultar avisos.') }).finally(() => { if (live) setLoading(false) }); return () => { live = false } }, [page, version])
  async function read(id: string) { setBusy(id); try { const updated = await api.markRead(id); setData(current => current ? { ...current, items: current.items.map(n => n.id === id ? updated : n) } : current); onRead?.(); setError('') } catch (e) { setError(e instanceof Error ? e.message : 'No se pudo actualizar el aviso.') } finally { setBusy(null) } }
  if (loading) return <Loading label="Cargando notificaciones…" />
  if (error && !data) return <Failure message={error} retry={() => setVersion(x => x + 1)} />
  return <>{error && <Failure message={error} />}{!data?.items.length ? <div className="empty-state">No tienes notificaciones.</div> : <><ul className="notification-list">{data.items.map(n => <li className="booking-card notification-item" key={n.id}><div><strong>{n.message}</strong><p>{displayInstant(n.createdAt)} · {n.readAt ? 'Leída' : 'No leída'}</p></div>{!n.readAt && <button className="button button-outline" disabled={busy !== null} onClick={() => void read(n.id)}>{busy === n.id ? 'Actualizando…' : 'Marcar como leída'}</button>}</li>)}</ul><div className="pager"><button className="button button-outline" disabled={page <= 1} onClick={() => setPage(page - 1)}>Anterior</button><span>Página {page}</span><button className="button button-outline" disabled={page * data.pageSize >= data.total} onClick={() => setPage(page + 1)}>Siguiente</button></div></>}</>
}
