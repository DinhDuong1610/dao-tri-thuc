import { createClient, type Session } from '@supabase/supabase-js'
import { newIdempotencyKey } from '@/lib/id'
import { errorMessage } from '../errors'
import { ApiError, type TeacherApi, type TeacherSession, type ContestDetail, type SetSummary, type StudentAccount, type RewardRow } from '../types'

export interface SupabaseConfig {
  url: string
  anonKey: string
}

export function readSupabaseConfig(): SupabaseConfig | null {
  const url = import.meta.env.VITE_SUPABASE_URL
  const anonKey = import.meta.env.VITE_SUPABASE_ANON_KEY
  return url && anonKey ? { url, anonKey } : null
}

function failure(code: string, status: number, details: Record<string, unknown> = {}) {
  const error = new ApiError(code, code, details, status)
  error.message = errorMessage(error)
  return error
}

// Reuse the exact serialized request, including its key, for transport failures only.
const transport: typeof fetch = async (input, init) => {
  if (!/\/(rest|functions)\/v1\//.test(String(input))) return fetch(input, init)
  for (let attempt = 0; ; attempt++) {
    const controller = new AbortController()
    const timer = setTimeout(() => controller.abort(), 30000)
    const abort = () => controller.abort()
    init?.signal?.addEventListener('abort', abort)
    try {
      return await fetch(input, { ...init, signal: controller.signal })
    } catch (error) {
      if (attempt >= 3 || init?.signal?.aborted) throw error
    } finally {
      clearTimeout(timer)
      init?.signal?.removeEventListener('abort', abort)
    }
    await new Promise((resolve) => setTimeout(resolve, 1000 * 2 ** attempt))
  }
}

type ContestWire = Omit<ContestDetail, 'serverTime' | 'studentCount' | 'submittedCount' | 'inProgressCount'> & {
  serverNow: string
  counts: { notStarted: number; inProgress: number; submitted: number }
}
type RewardEvent = Pick<RewardRow, 'studentId' | 'displayName'> & Partial<RewardRow['badges'][number]> & {
  amount: number
  source: string
  at: string
}

export function createSupabaseTeacherApi(config: SupabaseConfig): TeacherApi {
  const client = createClient(config.url, config.anonKey, {
    db: { retry: false },
    global: { fetch: transport, headers: { 'x-dtt-client': 'web/0.1.0' } },
  })

  async function sessionOf(session: Session | null): Promise<TeacherSession> {
    if (!session) throw failure('UNAUTHENTICATED', 401)
    const { data, error, status } = await client.from('teachers').select('display_name').eq('id', session.user.id).maybeSingle()
    if (error) throw failure(status === 0 ? 'NETWORK' : 'UNAUTHENTICATED', status)
    if (!data) {
      await client.auth.signOut({ scope: 'local' })
      throw failure('FORBIDDEN', 403)
    }
    return {
      accessToken: session.access_token,
      expiresAt: new Date((session.expires_at ?? 0) * 1000).toISOString(),
      teacher: { id: session.user.id, email: session.user.email ?? '', displayName: data.display_name },
    }
  }

  async function rpc<T>(name: string, args: object = {}): Promise<T> {
    const { data, error, status } = await client.rpc(name, { ...args })
    if (error) {
      let details = {}
      try { details = JSON.parse(error.details) ?? {} } catch { /* Non-JSON PostgREST error */ }
      const code = error.code === 'P0001' ? error.message
        : status === 0 ? 'NETWORK' : status === 401 ? 'UNAUTHENTICATED' : status === 403 ? 'FORBIDDEN' : 'INTERNAL'
      throw failure(code, status, details)
    }
    return data
  }

  async function edge<T>(name: string, body: Record<string, unknown>): Promise<T> {
    const { data, error } = await client.functions.invoke(name, { body })
    if (error) {
      const response = error.context
      if (!(response instanceof Response)) throw failure('NETWORK', 0)
      const info = (await response.json().catch(() => null))?.error
      throw failure(info?.code ?? (response.status === 401 ? 'UNAUTHENTICATED' : 'INTERNAL'), response.status, info?.details)
    }
    return data
  }

  const write = <T,>(name: string, input: object) => rpc<T>(name, { p: { ...input, idempotencyKey: newIdempotencyKey() } })
  return {
    mode: 'supabase',
    async signIn(email, password) {
      const { data, error } = await client.auth.signInWithPassword({ email, password })
      if (error) throw failure(error.status === 429 ? 'RATE_LIMITED' : error.status === 400 ? 'INVALID_CREDENTIALS' : 'NETWORK', error.status ?? 0)
      return sessionOf(data.session)
    },
    async signOut() {
      const { error } = await client.auth.signOut({ scope: 'local' })
      if (error) throw failure('NETWORK', error.status ?? 0)
    },
    async getSession() {
      const { data, error } = await client.auth.getSession()
      return error || !data.session ? null : sessionOf(data.session)
    },
    getMyClasses: () => rpc('get_my_classes'),
    getClass: (classId) => rpc('get_class', { classId }),
    createClass: (input) => write('create_class', input),
    async getStudents(classId) {
      const rows = await rpc<StudentAccount[]>('get_class_students', { classId })
      return rows.map(({ studentId, displayName, username, status, online, lastSeenAt, islandName }) =>
        ({ studentId, displayName, username, status, online, lastSeenAt, islandName }))
    },
    createAccounts: (input) => edge('accounts-create', input),
    resetPin: (input) => edge('accounts-reset-pin', input),
    setStudentStatus: (input) => edge('accounts-set-status', { ...input, idempotencyKey: newIdempotencyKey() }),
    importContent: (input) => edge('content-import', input),
    async getSets() {
      const sets = await rpc<SetSummary[]>('get_sets')
      return sets.map((set) => ({ ...set, versions: set.versions.map((v) => ({
        ...v, status: v.synthetic ? 'synthetic' as const : 'approved' as const,
      })) }))
    },
    createAssignment: (input) => write('create_assignment', input),
    getAssignments: (classId) => rpc('get_class_assignments', { classId }),
    async getContest(contestId) {
      const { serverNow, counts, ...contest } = await rpc<ContestWire>('get_contest', { contestId })
      return { ...contest, serverTime: serverNow, studentCount: counts.notStarted + counts.inProgress + counts.submitted,
        inProgressCount: counts.inProgress, submittedCount: counts.submitted }
    },
    openContest: (input) => write('contest_open', input),
    closeContest: (input) => write('contest_close', input),
    getContestBoard: (contestId) => rpc('get_contest_board', { p_contest_id: contestId }),
    reportAssignment: (input) => rpc('report_assignment', input),
    async getRewards(classId) {
      const events = await rpc<RewardEvent[]>('get_class_rewards', { classId })
      const rows = new Map<string, RewardRow>()
      for (const { studentId, displayName, amount, medal, rank, contestTitle } of events) {
        const row: RewardRow = rows.get(studentId) ?? { studentId, displayName, materials: 0, badges: [] }
        row.materials += amount
        if (medal && rank && contestTitle) row.badges.push({ medal, rank, contestTitle })
        rows.set(studentId, row)
      }
      return [...rows.values()]
    },
  }
}
