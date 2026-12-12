import { lazy, Suspense, useEffect, type ReactNode } from 'react'
import { Navigate, Route, Routes, useLocation } from 'react-router-dom'
import { SessionProvider, roleHome, useSession } from './session'
import { PublicLayout } from '../layouts/PublicLayout'
import { StaffLayout } from '../layouts/StaffLayout'
import { Failure, Loading } from '../components/Feedback'
import type { Role } from '../services/types'

const Home = lazy(() => import('../pages/public/Home'))
const Catalog = lazy(() => import('../pages/public/Catalog'))
const RoomDetail = lazy(() => import('../pages/public/RoomDetail'))
const Policy = lazy(() => import('../pages/public/Policy'))
const Auth = lazy(() => import('../pages/auth/Auth'))
const Housekeeping = lazy(() => import('../pages/housekeeping/Housekeeping'))
const Availability = lazy(() => import('../pages/public/Availability'))
const Booking = lazy(() => import('../pages/public/Booking'))
const Reservations = lazy(() => import('../pages/customer/Reservations'))
const ReservationDetail = lazy(() => import('../pages/customer/ReservationDetail'))
const Receipt = lazy(() => import('../pages/customer/Receipt'))
const Notifications = lazy(() => import('../pages/customer/Notifications'))
const Admin = lazy(() => import('../pages/admin/Admin'))
const Reception = lazy(() => import('../pages/receptionist/Reception'))

function Guard({ role, children }: { role: Role; children: ReactNode }) {
  const { user, loading, error, refresh } = useSession(); const location = useLocation()
  useEffect(() => { if (!loading && user) void refresh() }, [location.pathname])
  if (loading) return <Loading label="Comprobando sesión…" />
  if (error) return <Failure message={error} retry={() => void refresh()} />
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  if (user.role !== role) return <Navigate to={roleHome(user.role)} replace />
  return children
}
function RoutesView() {
  return <Suspense fallback={<Loading />}><Routes><Route element={<PublicLayout />}>
    <Route index element={<Home />} /><Route path="habitaciones" element={<Catalog />} /><Route path="habitaciones/:id" element={<RoomDetail />} /><Route path="politicas" element={<Policy />} />
    <Route path="disponibilidad" element={<Availability />} /><Route path="reservar/:id" element={<Booking />} />
    <Route path="mis-reservas" element={<Guard role="CUSTOMER"><Reservations /></Guard>} />
    <Route path="mis-reservas/:id" element={<Guard role="CUSTOMER"><ReservationDetail /></Guard>} />
    <Route path="mis-reservas/:id/pagos/:paymentId" element={<Guard role="CUSTOMER"><Receipt /></Guard>} />
    <Route path="reservar/:id/pago" element={<Guard role="CUSTOMER"><ReservationDetail /></Guard>} />
    <Route path="notificaciones" element={<Guard role="CUSTOMER"><Notifications /></Guard>} />
    <Route path="login" element={<Auth key="login" mode="login" />} /><Route path="registro" element={<Auth key="register" mode="register" />} />
    <Route path="*" element={<section className="container section"><h1>Página no encontrada</h1><p>Esta página no está disponible.</p><a className="text-link" href="/">Volver al inicio</a></section>} />
  </Route><Route element={<Guard role="ADMIN"><StaffLayout /></Guard>}><Route path="/admin/*" element={<Admin />} /></Route><Route element={<Guard role="RECEPTIONIST"><StaffLayout /></Guard>}><Route path="/receptionist/*" element={<Reception />} /></Route><Route element={<Guard role="HOUSEKEEPING"><StaffLayout /></Guard>}><Route path="/housekeeping/*" element={<Housekeeping />} /></Route></Routes></Suspense>
}
export function App() { return <SessionProvider><RoutesView /></SessionProvider> }
