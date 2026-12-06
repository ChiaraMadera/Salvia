import { Navigate, Route, Routes } from 'react-router'
import { LoginPage } from '../features/auth/LoginPage'
import { useAuth } from '../features/auth/use-auth'
import { DashboardPage } from '../features/dashboard/DashboardPage'
import { ProfilePage } from '../features/profile/ProfilePage'
import { StudiesPage } from '../features/studies/StudiesPage'
import { StudyDetailPage } from '../features/studies/StudyDetailPage'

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
      <Route
        path="/profile"
        element={
          <ProtectedRoute>
            <ProfilePage />
          </ProtectedRoute>
        }
      />
      <Route
        path="/studies"
        element={
          <ProtectedRoute>
            <StudiesPage />
          </ProtectedRoute>
        }
      />
      <Route
        path="/studies/:id"
        element={
          <ProtectedRoute>
            <StudyDetailPage />
          </ProtectedRoute>
        }
      />
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
