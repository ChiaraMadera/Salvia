import { useState } from 'react'
import { Navigate, useNavigate } from 'react-router'
import { ApiError } from '../../shared/api/http-client'
import { useAuth } from './use-auth'
import { LoginForm } from './LoginForm'
import type { LoginInput } from './auth-schemas'

export function LoginPage() {
  const { user, isWakingServer, login } = useAuth()
  const navigate = useNavigate()
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)

  if (user) {
    return <Navigate to="/" replace />
  }

  async function handleLogin(input: LoginInput) {
    setIsSubmitting(true)
    setErrorMessage(null)

    try {
      await login(input)
      navigate('/', { replace: true })
    } catch (error: unknown) {
      if (error instanceof ApiError) {
        setErrorMessage(error.message)
      } else {
        setErrorMessage('No se pudo conectar con el servidor. Intentá nuevamente.')
      }
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <main className="flex min-h-dvh flex-col justify-start bg-slate-50 px-4 pt-10 pb-8 sm:justify-center sm:pt-8">
      <div className="mx-auto w-full max-w-sm rounded-2xl border border-slate-200 bg-white p-6 shadow-xs">
        <header className="mb-6">
          <p className="text-xs font-semibold tracking-wide text-teal-700 uppercase">Salvia</p>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-slate-900">
            Iniciar sesión
          </h1>
          <p className="mt-1 text-sm text-slate-600">
            Acceso privado a tu historial médico personal.
          </p>
        </header>

        <LoginForm
          isSubmitting={isSubmitting}
          isWakingServer={isWakingServer}
          errorMessage={errorMessage}
          onSubmit={handleLogin}
        />
      </div>
    </main>
  )
}
