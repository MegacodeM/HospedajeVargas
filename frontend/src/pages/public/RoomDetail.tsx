import { Link, useParams } from 'react-router-dom'
import { api, mediaUrl } from '../../services/http'
import { useResource } from '../../components/useResource'
import { Loading, Failure } from '../../components/Feedback'
import { Icon } from '../../components/Icon'
export default function RoomDetail() {
  const { id = '' } = useParams(); const room = useResource(() => api.room(id), [id]); const photo = mediaUrl(room.data?.photo?.url)
  return <section className="section container detail-page"><Link className="back-link" to="/habitaciones">← Volver a habitaciones</Link>{room.loading ? <Loading /> : room.error ? <Failure message={room.error} retry={room.retry} /> : room.data && <><div className="detail-heading"><p className="eyebrow"><span /> NUESTRO CATÁLOGO</p><h1>{room.data.typeName}</h1><p><Icon name="users" /> Hasta {room.data.capacity} {room.data.capacity === 1 ? 'persona' : 'personas'}</p></div><div className="detail-grid"><div className="detail-photo">{photo ? <img src={photo} alt={`Habitación ${room.data.typeName}`} /> : <div className="image-placeholder"><Icon name="bed" /><span>Imagen no disponible</span></div>}</div><aside className="detail-info"><p className="eyebrow"><span /> SOBRE ESTE ESPACIO</p><h2>Tu estancia</h2><p>{room.data.description}</p><div className="detail-price"><small>PRECIO REFERENCIAL POR NOCHE</small><strong>S/ {room.data.indicativeNightPrice}</strong><span>La disponibilidad y el precio final dependen de las fechas.</span></div><Link className="button button-outline full" to="/habitaciones">Ver otras habitaciones <Icon name="arrow" /></Link></aside></div></>}</section>
}
