import { useState } from 'react'
import { useAuth } from '../auth/use-auth'

export function DashboardPage() {
  const { user, logout } = useAuth()
  const [isLoggingOut, setIsLoggingOut] = useState(false)

  async function handleLogout() {
    setIsLoggingOut(true)
    try {
      await logout()
    } finally {
      setIsLoggingOut(false)
    }
  }

  return (
    <div className="min-h-dvh bg-slate-50">
      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-4xl items-center justify-between px-4 py-4">
          <div>
            <p className="text-xs font-semibold tracking-wide text-teal-700 uppercase">Salvia</p>
            <h1 className="text-lg font-semibold text-slate-900">Resumen de salud</h1>
          </div>

          <div className="flex items-center gap-3">
            <button
              type="button"
              onClick={handleLogout}
              disabled={isLoggingOut}
              className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-sm font-medium text-slate-700 transition hover:bg-slate-100 disabled:opacity-60"
            >
              {isLoggingOut ? 'Saliendo...' : 'Cerrar sesión'}
            </button>
          </div>
        </div>
      </header>

      <main className="mx-auto max-w-4xl px-4 py-6">
        <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
          <p className="text-sm text-slate-600">
            Sesión iniciada como <strong className="text-slate-900">{user?.email}</strong>.
          </p>
          <p className="mt-2 text-sm text-slate-500">
            Fundación de Salvia lista. En la próxima fase se incorporan la Ficha Médica Rápida y
            la gestión de Estudios y PDFs.
          </p>
        </section>
      </main>
    </div>
  )
}
