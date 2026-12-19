import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router'
import { useApi } from '@/api/context'
import type { TeacherSession } from '@/api/types'

interface AuthValue {
  session: TeacherSession | null
  ready: boolean
  signIn: (email: string, password: string) => Promise<void>
  signOut: () => Promise<void>
}

const AuthContext = createContext<AuthValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const api = useApi()
  const [session, setSession] = useState<TeacherSession | null>(null)
  const [ready, setReady] = useState(false)

  useEffect(() => {
    let alive = true
    api.getSession().catch(() => null).then((s) => {
      if (alive) {
        setSession(s)
        setReady(true)
      }
    })
    return () => {
      alive = false
    }
  }, [api])

  const signIn = useCallback(async (email: string, password: string) => {
    setSession(await api.signIn(email, password))
  }, [api])

  const signOut = useCallback(async () => {
    await api.signOut()
    setSession(null)
  }, [api])

  const value = useMemo(() => ({ session, ready, signIn, signOut }), [session, ready, signIn, signOut])
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthValue {
  const v = useContext(AuthContext)
  if (!v) throw new Error('useAuth phải nằm trong AuthProvider')
  return v
}

export function RequireAuth({ children }: { children: ReactNode }) {
  const { session, ready } = useAuth()
  const location = useLocation()
  if (!ready) return null
  if (!session) return <Navigate to="/login" replace state={{ from: location.pathname }} />
  return <>{children}</>
}
