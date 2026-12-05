import { ApiError, apiRequest, setAccessToken } from '../../shared/api/http-client'
import {
  accessTokenResponseSchema,
  currentUserSchema,
  type CurrentUser,
  type LoginInput,
} from './auth-schemas'

export async function loginRequest(input: LoginInput): Promise<string> {
  const response = await apiRequest('/api/auth/login', {
    method: 'POST',
    body: input,
    requiresAuth: false,
    skipRefreshRetry: true,
  })

  if (!response.ok) {
    throw new ApiError(response.status, 'Credenciales inválidas. Verificá tu correo y contraseña.')
  }

  const data: unknown = await response.json()
  const parsed = accessTokenResponseSchema.parse(data)
  setAccessToken(parsed.accessToken)
  return parsed.accessToken
}

export async function refreshSessionRequest(): Promise<string | null> {
  const response = await apiRequest('/api/auth/refresh', {
    method: 'POST',
    requiresAuth: false,
    skipRefreshRetry: true,
  })

  if (!response.ok) {
    setAccessToken(null)
    return null
  }

  const data: unknown = await response.json()
  const parsed = accessTokenResponseSchema.parse(data)
  setAccessToken(parsed.accessToken)
  return parsed.accessToken
}

export async function getCurrentUserRequest(): Promise<CurrentUser> {
  const response = await apiRequest('/api/auth/me', {
    method: 'GET',
    requiresAuth: true,
  })

  if (!response.ok) {
    throw new ApiError(response.status, 'No se pudo obtener la sesión actual.')
  }

  const data: unknown = await response.json()
  return currentUserSchema.parse(data)
}

export async function logoutRequest(): Promise<void> {
  try {
    await apiRequest('/api/auth/logout', {
      method: 'POST',
      requiresAuth: false,
      skipRefreshRetry: true,
    })
  } finally {
    setAccessToken(null)
  }
}
