import { MockTeacherApi } from './mock'
import { createSupabaseTeacherApi, readSupabaseConfig } from './supabase'
import type { TeacherApi } from './types'

export * from './types'

/** Mặc định dùng API giả; VITE_API_MODE=supabase + anon key mới dùng bản Supabase. */
export function createTeacherApi(): TeacherApi {
  const config = readSupabaseConfig()
  if (import.meta.env.VITE_API_MODE === 'supabase') {
    if (!config) throw new Error('Thiếu cấu hình URL hoặc khóa công khai Supabase.')
    return createSupabaseTeacherApi(config)
  }
  return new MockTeacherApi({ latencyMs: import.meta.env.MODE === 'test' ? 0 : 300 })
}
