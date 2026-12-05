import { Navigate, Route, Routes } from 'react-router'
import { useAuth } from '../features/auth/use-auth'
import { LoginPage } from '../features/auth/LoginPage'
import { DashboardPage } from '../features/dashboard/DashboardPage'

function ProtectedRoute({ children }: { children: React.ReactNode }) {
  const { user, isLoading, isWakingServer } = useAuth()

  if (isLoading) {
    return (
      <main className="flex min-h-dvh items-center justify-center bg-slate-50 px-4">
        <div role="status" aria-live="polite" className="text-center">
          <p className="text-sm font-medium text-slate-700">
            {isWakingServer
              ? 'Despertando el servidor... esto puede demorar unos segundos.'
              : 'Verificando sesión...'}
          </p>
        </div>
      </main>
    )
  }

  if (!user) {
    return <Navigate to="/login" replace />
  }

  return <>{children}</>
}

export function AppRouter() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route
        path="/"
        element={
          <ProtectedRoute>
            <DashboardPage />
          </ProtectedRoute>
        }
      />
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
