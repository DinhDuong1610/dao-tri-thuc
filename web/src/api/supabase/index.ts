/**
 * Bản Supabase của TeacherApi — CHƯA cài đặt (task sau, khi backend có RPC/EF §7).
 * Chỉ dùng anon key qua biến môi trường VITE_SUPABASE_URL / VITE_SUPABASE_ANON_KEY;
 * không bao giờ đưa service_role hay bí mật vào web.
 */
import { ApiError, type TeacherApi } from '../types'

export interface SupabaseConfig {
  url: string
  anonKey: string
}

export function readSupabaseConfig(): SupabaseConfig | null {
  const url = import.meta.env.VITE_SUPABASE_URL as string | undefined
  const anonKey = import.meta.env.VITE_SUPABASE_ANON_KEY as string | undefined
  return url && anonKey ? { url, anonKey } : null
}

const todo = (name: string) => () => Promise.reject(new ApiError('NOT_IMPLEMENTED', `TODO: ${name} chưa nối Supabase`, {}, 501))

/**
 * TODO(T-50x): cài từng hàm:
 * - signIn: POST {url}/auth/v1/token?grant_type=password (email + mật khẩu, P-13).
 * - RPC: POST {url}/rest/v1/rpc/<name>, header apikey + Authorization Bearer, x-dtt-client: web/<semver>.
 * - EF: POST {url}/functions/v1/<name> (accounts-create, accounts-reset-pin, accounts-set-status, content-import).
 * - Lỗi: body {error:{code,message,details}} → ApiError(code); RPC lấy code từ message (API_CONTRACT §1.2).
 * - Ghi có idempotencyKey: thử lại tối đa 3 lần (1 s, 2 s, 4 s) với cùng key (§1.3).
 */
export function createSupabaseTeacherApi(config: SupabaseConfig): TeacherApi {
  void config
  return {
    mode: 'supabase',
    signIn: todo('signIn'),
    signOut: todo('signOut'),
    getSession: () => Promise.resolve(null),
    getMyClasses: todo('get_my_classes'),
    getClass: todo('get_class'),
    createClass: todo('create_class'),
    getStudents: todo('get_class_students'),
    createAccounts: todo('accounts-create'),
    resetPin: todo('accounts-reset-pin'),
    setStudentStatus: todo('accounts-set-status'),
    importContent: todo('content-import'),
    getSets: todo('get_sets'),
    createAssignment: todo('create_assignment'),
    getAssignments: todo('get_class_assignments'),
    getContest: todo('get_contest'),
    openContest: todo('contest_open'),
    closeContest: todo('contest_close'),
    getContestBoard: todo('get_contest_board'),
    reportAssignment: todo('report_assignment'),
    getRewards: todo('get_class_rewards'),
  }
}
