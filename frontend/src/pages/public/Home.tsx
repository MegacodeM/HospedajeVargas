import { Link, useNavigate } from 'react-router-dom'
import { api, mediaUrl } from '../../services/http'
import type { Room } from '../../services/types'
import { useResource } from '../../components/useResource'
import { Loading, Failure } from '../../components/Feedback'
import { RoomCard } from '../../components/RoomCard'
import { StaySearch } from '../../components/StaySearch'
import { Icon } from '../../components/Icon'

function serviceIcon(name: string) {
  if (/wi.?fi/i.test(name)) return 'wifi'
  if (/recep/i.test(name)) return 'bell'
  if (/informa/i.test(name)) return 'info'
  return 'grid'
}

function featured(rooms: Room[]) {
  const types = new Map<string, Room>()
  for (const room of rooms) if (!types.has(room.typeName)) types.set(room.typeName, room)
  const order = ['individual', 'matrimonial', 'doble', 'familiar']
  const priority = (room: Room) => {
    const index = order.indexOf(room.typeName.toLowerCase())
    return index < 0 ? order.length : index
  }
  return [...types.values()].sort((a, b) => priority(a) - priority(b)).slice(0, 4)
}

export default function Home() {
  const website = useResource(api.website)
  const rooms = useResource(() => api.rooms(1, 50))
  const navigate = useNavigate()
  const web = website.data
  const cover = mediaUrl(web?.site.cover?.url)
  return <>
    <section className="hotel-hero">
      {cover && <img className="hero-backdrop" src={cover} width="1920" height="640" alt="" fetchPriority="high" />}
      <div className="hero-copy">
        {website.loading ? <Loading label="Cargando portada…" /> : website.error ? <Failure message={website.error} retry={website.retry} /> : web && <>
          {web.contact.locationText && <p className="place-tag"><Icon name="pin" />{web.contact.locationText.split(' · ')[0]}</p>}
          <h1>{web.site.name}</h1><p className="hero-subtitle">{web.site.title}</p><p className="hero-summary">{web.site.description}</p>
          <div className="hero-actions"><a className="button button-primary" href="#consulta"><Icon name="calendar" />Reservar habitación</a><Link className="button hero-secondary" to="/habitaciones">Ver habitaciones <Icon name="chevron" /></Link></div>
        </>}
      </div>
    </section>
    <div className="search-wrap" id="consulta"><StaySearch compact onSearch={dates => navigate('/disponibilidad?' + new URLSearchParams(dates))} /></div>
    {web && (web.services.length > 0 || web.contact.locationText) && <div className="benefits portal-width">
      {web.services.map(s => <div key={s.id}><Icon name={serviceIcon(s.name)} /><p><strong>{s.name}</strong><span>{s.description}</span></p></div>)}
      {web.contact.locationText && <div><Icon name="pin" /><p><strong>Ubicación</strong><span>{web.contact.locationText}</span></p></div>}
    </div>}
    <section className="featured portal-width" id="habitaciones">
      <div className="featured-heading"><h2>Nuestras habitaciones</h2><Link className="text-link" to="/habitaciones" aria-label="Ver catálogo completo">Ver todas <Icon name="arrow" /></Link></div>
      {rooms.loading ? <Loading /> : rooms.error ? <Failure message={rooms.error} retry={rooms.retry} /> : rooms.data?.items.length ? <>
        <div className="room-grid">{featured(rooms.data.items).map(room => <RoomCard key={room.id} room={room} />)}</div>
        <p className="rate-caption">Precios referenciales por noche. El catálogo no confirma disponibilidad.</p>
      </> : <p className="empty-state">Aún no hay habitaciones publicadas.</p>}
    </section>
    <section className="hotel-services" id="servicios"><div className="portal-width service-row"><h2>Conoce nuestros servicios</h2>
      <div className="service-tiles">{website.loading ? <Loading /> : website.error ? <Failure message={website.error} retry={website.retry} /> : web?.services.length ? web.services.map(s => <article key={s.id}><Icon name={serviceIcon(s.name)} /><h3>{s.name}</h3></article>) : <p>Por ahora no hay servicios publicados.</p>}</div>
    </div></section>
    <section className="contact-section container" id="contacto"><h2>Contacto</h2>
      {website.loading ? <Loading /> : website.error ? <Failure message={website.error} retry={website.retry} /> : web && <div className="contact-grid">
        {web.contact.locationText && <p><Icon name="pin" /><span><small>UBICACIÓN</small>{web.contact.locationText}</span></p>}
        {web.contact.email && <p><Icon name="mail" /><span><small>CORREO</small><a href={'mailto:' + web.contact.email}>{web.contact.email}</a></span></p>}
        {web.contact.phone && <p><Icon name="phone" /><span><small>TELÉFONO</small><a href={'tel:' + web.contact.phone}>{web.contact.phone}</a></span></p>}
      </div>}
    </section>
  </>
}
