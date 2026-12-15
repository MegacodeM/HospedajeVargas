import { Link } from 'react-router-dom'
import { mediaUrl } from '../services/http'
import type { Room } from '../services/types'
import { Icon } from './Icon'

export function RoomCard({ room }: { room: Room }) {
  const photo = mediaUrl(room.photo?.url)
  const detail = '/habitaciones/' + room.id
  const name = /^habitación\b/i.test(room.typeName) ? room.typeName : 'Habitación ' + room.typeName
  return <article className="room-card">
    <div className="room-image">{photo ? <img src={photo} alt={name} width="600" height="400" loading="lazy" /> : <div className="image-placeholder"><Icon name="bed" /><span>Imagen no disponible</span></div>}<span className="room-badge">{room.typeName}</span></div>
    <div className="room-body">
      <h3><Link to={detail} aria-label={'Ver detalle: ' + room.typeName}>{name}</Link></h3>
      <p className="room-capacity"><Icon name="user" /> Hasta {room.capacity} {room.capacity === 1 ? 'persona' : 'personas'}</p>
      <div className="room-bottom"><p><strong className="price">S/ {room.indicativeNightPrice}</strong> <span className="price-note">por noche</span></p>
        <Link className="card-link" to={detail + '#reservar'} aria-label={'Reservar ' + name}><Icon name="calendar" /> Reservar</Link>
      </div>
    </div>
  </article>
}
