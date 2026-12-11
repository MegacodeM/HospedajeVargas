import { useSearchParams } from 'react-router-dom'
import { api } from '../../services/http'
import { useResource } from '../../components/useResource'
import { Loading, Failure } from '../../components/Feedback'
import { RoomCard } from '../../components/RoomCard'
import { Icon } from '../../components/Icon'
export default function Catalog() {
  const [params, setParams] = useSearchParams(); const value = Number(params.get('page') ?? '1'); const page = Number.isSafeInteger(value) && value > 0 ? value : 1
  const rooms = useResource(() => api.rooms(page), [page])
  return <><section className="page-banner"><div className="container"><p className="eyebrow light"><span /> UN ESPACIO PARA TI</p><h1>Habitaciones</h1><p>Conoce los espacios publicados y elige el que mejor se adapte a ti.</p></div></section>
    <section className="section container"><div className="section-heading compact"><div><p className="eyebrow"><span /> NUESTRO CATÁLOGO</p><h2>Explora nuestras habitaciones</h2><p>Precios referenciales por noche. El catálogo no confirma disponibilidad.</p></div></div>
      {rooms.loading ? <Loading /> : rooms.error ? <Failure message={rooms.error} retry={rooms.retry} /> : rooms.data?.items.length ? <><div className="room-grid">{rooms.data.items.map(room => <RoomCard key={room.id} room={room} />)}</div><nav className="pagination" aria-label="Páginas del catálogo"><button disabled={page === 1} onClick={() => setParams({ page: String(page - 1) })}>Anterior</button><span>Página {page}</span><button disabled={page * 12 >= rooms.data.total} onClick={() => setParams({ page: String(page + 1) })}>Siguiente</button></nav></> : <div className="empty-state"><Icon name="bed" /><p>No hay habitaciones publicadas en esta página.</p>{page > 1 && <button className="button button-outline" onClick={() => setParams({ page: '1' })}>Volver al inicio</button>}</div>}
    </section></>
}
