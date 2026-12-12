import { Link } from 'react-router-dom'
import { api, mediaUrl } from '../../services/http'
import { useResource } from '../../components/useResource'
import { Loading, Failure } from '../../components/Feedback'
import { RoomCard } from '../../components/RoomCard'
import { Icon } from '../../components/Icon'

export default function Home() {
  const website = useResource(api.website); const rooms = useResource(() => api.rooms(1))
  const cover = mediaUrl(website.data?.site.cover?.url)
  return <>
    <section className={`hero ${cover ? 'hero-photo' : ''}`} style={cover ? { backgroundImage: `linear-gradient(90deg, rgba(51,10,23,.94), rgba(51,10,23,.22)), url("${cover}")` } : undefined}>
      <div className="container hero-content"><p className="eyebrow light"><span /> HOSPEDAJE VARGAS <span className="eyebrow-rule" /> UNA ESTANCIA A TU MANERA</p>
        {website.loading ? <Loading label="Cargando portada…" /> : website.error ? <Failure message={website.error} retry={website.retry} /> : <><h1>{website.data?.site.title}</h1><p className="hero-description">{website.data?.site.description}</p><Link className="button button-light" to="/disponibilidad">Buscar disponibilidad <Icon name="arrow" /></Link> <Link className="button button-light" to="/habitaciones">Explorar habitaciones <Icon name="arrow" /></Link></>}
      </div><div className="hero-number" aria-hidden="true">01 <span /> BIENVENIDOS</div>
    </section>
    <section className="intro-strip"><div className="container intro-inner"><span className="intro-icon"><Icon name="spark" /></span><div><strong>Un lugar para detenerse.</strong><p>Conoce nuestras habitaciones y la información publicada del hospedaje.</p></div><Link to="/habitaciones">Conocer habitaciones <Icon name="arrow" /></Link></div></section>
    <section className="section container" id="habitaciones"><div className="section-heading"><div><p className="eyebrow"><span /> DESCUBRE EL ESPACIO</p><h2>Nuestras habitaciones</h2><p>Encuentra un espacio que se adapte a tu estadía.</p></div><Link className="text-link" to="/habitaciones">Ver catálogo completo <Icon name="arrow" /></Link></div>
      {rooms.loading ? <Loading /> : rooms.error ? <Failure message={rooms.error} retry={rooms.retry} /> : rooms.data?.items.length ? <><div className="room-grid">{rooms.data.items.slice(0, 4).map(room => <RoomCard key={room.id} room={room} />)}</div><p className="catalog-note">Precios referenciales por noche. El catálogo no confirma disponibilidad.</p></> : <div className="empty-state"><Icon name="bed" /><p>Aún no hay habitaciones publicadas.</p></div>}
    </section>
    <section className="services-band" id="servicios"><div className="container services-inner"><div className="services-heading"><p className="eyebrow light"><span /> PENSADO PARA TI</p><h2>Detalles que acompañan tu estancia.</h2><p>Conoce los servicios publicados del hospedaje.</p></div><div className="services-content">
      {website.loading ? <Loading /> : website.error ? <Failure message={website.error} retry={website.retry} /> : website.data?.services.length ? website.data.services.map(service => <article className="service-card" key={service.id}><Icon name="spark" /><h3>{service.name}</h3><p>{service.description}</p></article>) : <p className="light-muted">Por ahora no hay servicios publicados.</p>}
    </div></div></section>
    <section className="contact-section container" id="contacto"><div><p className="eyebrow"><span /> ESTAMOS PARA AYUDARTE</p><h2>Conversemos</h2><p>Encuentra aquí la información de contacto publicada.</p></div>
      {website.loading ? <Loading /> : website.error ? <Failure message={website.error} retry={website.retry} /> : <div className="contact-grid">{website.data?.contact.locationText && <p><Icon name="pin" /><span><small>UBICACIÓN</small>{website.data.contact.locationText}</span></p>}{website.data?.contact.email && <p><Icon name="mail" /><span><small>CORREO</small><a href={`mailto:${website.data.contact.email}`}>{website.data.contact.email}</a></span></p>}{website.data?.contact.phone && <p><Icon name="phone" /><span><small>TELÉFONO</small><a href={`tel:${website.data.contact.phone}`}>{website.data.contact.phone}</a></span></p>}</div>}
    </section>
  </>
}
