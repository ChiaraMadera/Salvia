import { useCallback, useEffect, useState, type ReactNode } from 'react'
import { setAccessToken, setSlowRequestListener } from '../../shared/api/http-client'
import {
  getCurrentUserRequest,
  loginRequest,
  logoutRequest,
  refreshSessionRequest,
} from './auth-api'
import type { CurrentUser, LoginInput } from './auth-schemas'
import { AuthContext } from './use-auth'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<CurrentUser | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [isWakingServer, setIsWakingServer] = useState(false)

  useEffect(() => {
    setSlowRequestListener(setIsWakingServer)
    return () => setSlowRequestListener(null)
  }, [])

  useEffect(() => {
    let isCancelled = false

    async function bootstrapSession() {
      try {
        const token = await refreshSessionRequest()
        if (!token || isCancelled) {
          return
        }

        const currentUser = await getCurrentUserRequest()
        if (!isCancelled) {
          setUser(currentUser)
        }
      } catch {
        setAccessToken(null)
        if (!isCancelled) {
          setUser(null)
        }
      } finally {
        if (!isCancelled) {
          setIsLoading(false)
        }
      }
    }

    void bootstrapSession()
    return () => {
      isCancelled = true
    }
  }, [])

  const login = useCallback(async (input: LoginInput) => {
    await loginRequest(input)
    const currentUser = await getCurrentUserRequest()
    setUser(currentUser)
  }, [])

  const logout = useCallback(async () => {
    await logoutRequest()
    setUser(null)
  }, [])

  return (
    <AuthContext.Provider value={{ user, isLoading, isWakingServer, login, logout }}>
      {children}
    </AuthContext.Provider>
  )
}
