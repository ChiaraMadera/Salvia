const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL as string | undefined) ?? 'http://localhost:5000'
const COLD_START_THRESHOLD_MS = 2500

let accessToken: string | null = null
let refreshInFlight: Promise<string | null> | null = null
let slowRequestListener: ((isSlow: boolean) => void) | null = null

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

export function setAccessToken(token: string | null): void {
  accessToken = token
}

export function getAccessToken(): string | null {
  return accessToken
}

export function setSlowRequestListener(listener: ((isSlow: boolean) => void) | null): void {
  slowRequestListener = listener
}

async function fetchWithColdStartTracking(input: string, init: RequestInit): Promise<Response> {
  const timerId = window.setTimeout(() => {
    slowRequestListener?.(true)
  }, COLD_START_THRESHOLD_MS)

  try {
    return await fetch(input, init)
  } finally {
    window.clearTimeout(timerId)
    slowRequestListener?.(false)
  }
}

async function refreshAccessTokenInternal(): Promise<string | null> {
  if (refreshInFlight) {
    return refreshInFlight
  }

  refreshInFlight = (async () => {
    try {
      const response = await fetchWithColdStartTracking(`${API_BASE_URL}/api/auth/refresh`, {
        method: 'POST',
        credentials: 'include',
      })

      if (!response.ok) {
        setAccessToken(null)
        return null
      }

      const data: unknown = await response.json()
      if (
        typeof data === 'object'
        && data !== null
        && 'accessToken' in data
        && typeof (data as { accessToken: unknown }).accessToken === 'string'
      ) {
        const nextToken = (data as { accessToken: string }).accessToken
        setAccessToken(nextToken)
        return nextToken
      }

      setAccessToken(null)
      return null
    } catch {
      setAccessToken(null)
      return null
    } finally {
      refreshInFlight = null
    }
  })()

  return refreshInFlight
}

export interface ApiRequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'
  body?: unknown
  requiresAuth?: boolean
  skipRefreshRetry?: boolean
}

export async function apiRequest(path: string, options: ApiRequestOptions = {}): Promise<Response> {
  const {
    method = 'GET',
    body,
    requiresAuth = true,
    skipRefreshRetry = false,
  } = options

  const headers = new Headers()
  if (body !== undefined) {
    headers.set('Content-Type', 'application/json')
  }
  if (requiresAuth && accessToken) {
    headers.set('Authorization', `Bearer ${accessToken}`)
  }

  const init: RequestInit = {
    method,
    headers,
    credentials: 'include',
    body: body !== undefined ? JSON.stringify(body) : undefined,
  }

  let response = await fetchWithColdStartTracking(`${API_BASE_URL}${path}`, init)

  if (response.status === 401 && requiresAuth && !skipRefreshRetry) {
    const newToken = await refreshAccessTokenInternal()
    if (newToken) {
      headers.set('Authorization', `Bearer ${newToken}`)
      response = await fetchWithColdStartTracking(`${API_BASE_URL}${path}`, {
        ...init,
        headers,
      })
    }
  }

  return response
}
