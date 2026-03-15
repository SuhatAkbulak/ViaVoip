import { createContext, useContext, useState, useCallback, useMemo } from 'react'

const TOKEN_KEY = 'viavoip_token'
const USER_KEY = 'viavoip_user'

type AuthContextType = {
  token: string | null
  username: string | null
  login: (t: string, u: string) => void
  logout: () => void
}

const AuthContext = createContext<AuthContextType | null>(null)

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [token, setToken] = useState<string | null>(() => localStorage.getItem(TOKEN_KEY))
  const [username, setUsername] = useState<string | null>(() => localStorage.getItem(USER_KEY))

  const login = useCallback((t: string, u: string) => {
    setToken(t)
    setUsername(u)
    localStorage.setItem(TOKEN_KEY, t)
    localStorage.setItem(USER_KEY, u)
  }, [])

  const logout = useCallback(() => {
    setToken(null)
    setUsername(null)
    localStorage.removeItem(TOKEN_KEY)
    localStorage.removeItem(USER_KEY)
  }, [])

  const value = useMemo(
    () => ({ token, username, login, logout }),
    [token, username, login, logout]
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used within AuthProvider')
  return ctx
}
