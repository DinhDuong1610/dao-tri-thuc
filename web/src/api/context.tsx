import { createContext, useContext, type ReactNode } from 'react'
import type { TeacherApi } from './types'

const ApiContext = createContext<TeacherApi | null>(null)

export function ApiProvider({ api, children }: { api: TeacherApi; children: ReactNode }) {
  return <ApiContext.Provider value={api}>{children}</ApiContext.Provider>
}

export function useApi(): TeacherApi {
  const api = useContext(ApiContext)
  if (!api) throw new Error('useApi phải nằm trong ApiProvider')
  return api
}
