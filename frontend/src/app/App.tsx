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
const StaffHome = lazy(() => import('../pages/StaffHome'))

function Guard({ role, children }: { role: Role; children: ReactNode }) {
  const { user, loading, error, refresh } = useSession(); const location = useLocation()
  useEffect(() => { if (!loading && user) void refresh() }, [location.pathname])
  if (loading) return <Loading label="Comprobando sesión…" />
  if (error) return <Failure message={error} retry={() => void refresh()} />
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname }} />
  if (user.role !== role) return <Navigate to={roleHome(user.role)} replace />
  return children
}
function RoutesView() {
  return <Suspense fallback={<Loading />}><Routes><Route element={<PublicLayout />}>
    <Route index element={<Home />} /><Route path="habitaciones" element={<Catalog />} /><Route path="habitaciones/:id" element={<RoomDetail />} /><Route path="politicas" element={<Policy />} />
    <Route path="login" element={<Auth key="login" mode="login" />} /><Route path="registro" element={<Auth key="register" mode="register" />} />
    <Route path="*" element={<section className="container section"><h1>Página no encontrada</h1><p>Esta página no está disponible.</p><a className="text-link" href="/">Volver al inicio</a></section>} />
  </Route>{(['ADMIN', 'RECEPTIONIST', 'HOUSEKEEPING'] as const).map(role => <Route key={role} element={<Guard role={role}><StaffLayout /></Guard>}><Route path={roleHome(role)} element={<StaffHome />} /></Route>)}</Routes></Suspense>
}
export function App() { return <SessionProvider><RoutesView /></SessionProvider> }
