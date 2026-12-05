import { useState, type FormEvent } from 'react'
import { loginSchema, type LoginInput } from './auth-schemas'

interface LoginFormProps {
  isSubmitting: boolean
  isWakingServer: boolean
  errorMessage: string | null
  onSubmit: (input: LoginInput) => Promise<void>
}

export function LoginForm({
  isSubmitting,
  isWakingServer,
  errorMessage,
  onSubmit,
}: LoginFormProps) {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [isPasswordVisible, setIsPasswordVisible] = useState(false)
  const [validationError, setValidationError] = useState<string | null>(null)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setValidationError(null)

    const parsed = loginSchema.safeParse({ email, password })
    if (!parsed.success) {
      setValidationError(parsed.error.issues[0]?.message ?? 'Revisá los datos ingresados.')
      return
    }

    await onSubmit(parsed.data)
  }

  const displayedError = validationError ?? errorMessage

  return (
    <form onSubmit={handleSubmit} className="space-y-4" noValidate>
      <div>
        <label htmlFor="email" className="block text-sm font-medium text-slate-700">
          Correo electrónico
        </label>
        <input
          id="email"
          name="email"
          type="email"
          autoComplete="username"
          spellCheck={false}
          enterKeyHint="next"
          required
          value={email}
          onChange={(event) => setEmail(event.target.value)}
          disabled={isSubmitting}
          className="mt-1 block w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 text-base text-slate-900 shadow-xs focus:border-teal-600 focus:ring-2 focus:ring-teal-600/20 focus:outline-none disabled:bg-slate-100"
        />
      </div>

      <div>
        <div className="flex items-center justify-between">
          <label htmlFor="current-password" className="block text-sm font-medium text-slate-700">
            Contraseña
          </label>
          <button
            type="button"
            onClick={() => setIsPasswordVisible((previous) => !previous)}
            aria-pressed={isPasswordVisible}
            className="text-xs font-medium text-teal-700 hover:text-teal-800 focus:outline-none focus-visible:underline"
          >
            {isPasswordVisible ? 'Ocultar contraseña' : 'Mostrar contraseña'}
          </button>
        </div>
        <input
          id="current-password"
          name="password"
          type={isPasswordVisible ? 'text' : 'password'}
          autoComplete="current-password"
          enterKeyHint="done"
          required
          value={password}
          onChange={(event) => setPassword(event.target.value)}
          disabled={isSubmitting}
          className="mt-1 block w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 text-base text-slate-900 shadow-xs focus:border-teal-600 focus:ring-2 focus:ring-teal-600/20 focus:outline-none disabled:bg-slate-100"
        />
      </div>

      {displayedError && (
        <div
          role="alert"
          className="rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-sm text-rose-800"
        >
          {displayedError}
        </div>
      )}

      {isWakingServer && (
        <div
          role="status"
          aria-live="polite"
          className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-900"
        >
          Despertando el servidor... esto puede demorar unos segundos.
        </div>
      )}

      <button
        type="submit"
        disabled={isSubmitting}
        className="w-full rounded-lg bg-teal-700 px-4 py-2.5 text-sm font-semibold text-white shadow-xs transition hover:bg-teal-800 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-teal-700 disabled:cursor-not-allowed disabled:opacity-60"
      >
        {isSubmitting ? 'Ingresando...' : 'Iniciar sesión'}
      </button>
    </form>
  )
}
