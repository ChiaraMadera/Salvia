import { createContext, useContext } from 'react'
import type { CurrentUser, LoginInput } from './auth-schemas'

export interface AuthContextValue {
  user: CurrentUser | null
  isLoading: boolean
  isWakingServer: boolean
  login: (input: LoginInput) => Promise<void>
  logout: () => Promise<void>
}

export const AuthContext = createContext<AuthContextValue | null>(null)

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext)
  if (!context) {
    throw new Error('useAuth must be used within AuthProvider')
  }
  return context
}
