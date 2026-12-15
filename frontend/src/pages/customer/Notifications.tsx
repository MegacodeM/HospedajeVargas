import { NotificationList } from '../../features/notifications/NotificationList'
import { CustomerHeading } from '../../components/CustomerHeading'

export default function Notifications() {
  return <section className="container section customer-section"><CustomerHeading title="Notificaciones" description="Los avisos aparecen aquí después de confirmarse las operaciones." /><NotificationList /></section>
}
