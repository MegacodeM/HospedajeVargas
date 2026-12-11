import { Link } from 'react-router-dom'
import { mediaUrl } from '../services/http'
import type { Room } from '../services/types'
import { Icon } from './Icon'
export function RoomCard({ room }: { room: Room }) {
  const photo = mediaUrl(room.photo?.url)
  return <article className="room-card">
    <Link className="room-image" to={`/habitaciones/${room.id}`} tabIndex={-1} aria-hidden="true">{photo ? <img src={photo} alt="" loading="lazy" /> : <div className="image-placeholder"><Icon name="bed" /><span>Imagen no disponible</span></div>}<span className="room-badge">{room.typeName}</span></Link>
    <div className="room-body"><h3>{room.typeName}</h3><p className="room-capacity"><Icon name="users" /> Hasta {room.capacity} {room.capacity === 1 ? 'persona' : 'personas'}</p>
      <p className="room-description">{room.description}</p><div className="room-bottom"><p><span className="price">S/ {room.indicativeNightPrice}</span><span className="price-note"> / noche referencial</span></p><Link className="card-link" to={`/habitaciones/${room.id}`} aria-label={`Ver detalle: ${room.typeName}`}>Ver detalle <Icon name="arrow" /></Link></div>
    </div></article>
}
