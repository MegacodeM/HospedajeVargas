import { NavLink } from 'react-router-dom'

export function CustomerHeading({ title, description }: { title: string; description: string }) {
  return <header className="customer-heading">
    <div><h1>{title}</h1><p>{description}</p></div>
    <nav aria-label="Secciones de mi cuenta">
      <NavLink to="/mis-reservas">Mis reservas</NavLink>
      <NavLink to="/notificaciones">Notificaciones</NavLink>
    </nav>
  </header>
}
