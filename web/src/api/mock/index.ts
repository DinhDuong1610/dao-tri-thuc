import { canonicalJson } from '@/content/canonical'
/**
 * API giả cho web giáo viên: lưu trong bộ nhớ + localStorage, dữ liệu hư cấu (seed.ts).
 * Mô phỏng hành vi server theo API_CONTRACT §1.3 (idempotency), §7 (lỗi riêng) để UI xử lý như thật.
 */
import { validateQuestionSet } from '@/content/validate'
import type { QuestionSet } from '@/content/types'
import {
  ApiError,
  type AssignmentReport,
  type AssignmentSummary,
  type ClassDetail,
  type ContestBoard,
  type ContestBoardRow,
  type ContestDetail,
  type ContestStateResult,
  type CreateAssignmentInput,
  type RequirementOutcome,
  type RewardRow,
  type SetSummary,
  type StudentAccount,
  type TeacherApi,
  type TeacherSession,
} from '../types'
import {
  createSeed,
  DEMO_TEACHER,
  ISLAND_WORDS,
  MAX_STUDENTS_PER_CLASS,
  usernameFor,
  type DbAssignment,
  type DbContest,
  type DbStudent,
  type MockDb,
} from './seed'

export const STORAGE_KEY = 'dtt.mock.v1'
export const SESSION_KEY = 'dtt.mock.session'

export interface MockOptions {
  /** Đồng hồ "server" (test truyền đồng hồ giả). */
  now?: () => Date
  /** Độ trễ giả lập (ms) để thấy skeleton/pending. */
  latencyMs?: number
  storage?: Storage | null
}

/** Băm FNV-1a → [0, 1): kết quả mẫu ổn định, không dùng Math.random. */
export function hash01(text: string): number {
  let h = 0x811c9dc5
  for (let i = 0; i < text.length; i++) {
    h ^= text.charCodeAt(i)
    h = Math.imul(h, 0x01000193)
  }
  return (h >>> 0) / 0x1_0000_0000
}

function uuid(): string {
  return crypto.randomUUID()
}

function randomPin(): string {
  const n = new Uint32Array(1)
  crypto.getRandomValues(n)
  return String(1000 + (n[0] % 9000))
}

function slugify(name: string): string {
  return name.toLowerCase().replaceAll('đ', 'd').normalize('NFD').replace(/\p{M}/gu, '')
    .replace(/\(.*?\)/g, '').replace(/^lop\s+/, '').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '').slice(0, 12) || 'lop'
}

const MEDALS = ['gold', 'silver', 'bronze'] as const
const RANK_MATERIALS = [60, 40, 30]

export class MockTeacherApi implements TeacherApi {
  readonly mode = 'mock' as const
  private readonly replay = new Map<string, { request: string; response: unknown }>()
  private db: MockDb
  private readonly now: () => Date
  private readonly latency: number
  private readonly storage: Storage | null

  constructor(options: MockOptions = {}) {
    this.now = options.now ?? (() => new Date())
    this.latency = options.latencyMs ?? 0
    this.storage = options.storage === undefined ? (typeof localStorage === 'undefined' ? null : localStorage) : options.storage
    this.db = this.load()
  }

  // ---------- hạ tầng ----------
  private load(): MockDb {
    const raw = this.storage?.getItem(STORAGE_KEY)
    if (raw) {
      try {
        const parsed = JSON.parse(raw) as MockDb
        if (parsed.version === 1) return { ...parsed, idempotency: {} }
      } catch {
        /* dữ liệu hỏng → seed lại */
      }
    }
    return createSeed(this.now())
  }

  private save() {
    this.storage?.setItem(STORAGE_KEY, JSON.stringify(this.db))
  }

  /** Xóa dữ liệu demo, nạp lại seed. */
  reset() {
    this.replay.clear()
    this.db = createSeed(this.now())
    this.save()
  }

  private async call<T>(fn: () => T, needAuth = true): Promise<T> {
    if (this.latency) await new Promise((r) => setTimeout(r, this.latency))
    if (typeof navigator !== 'undefined' && navigator.onLine === false) throw new ApiError('NETWORK', 'offline', {}, 0)
    if (needAuth && !this.readSession()) throw new ApiError('UNAUTHENTICATED', 'no session', {}, 401)
    const result = fn()
    this.save()
    // Trả bản sao để UI không sửa trực tiếp "server".
    return structuredClone(result)
  }

  private idempotent<T>(key: string, request: unknown, fn: () => T): T {
    const body = canonicalJson(request)
    const hit = this.replay.get(key)
    if (hit) {
      if (hit.request !== body) throw new ApiError('IDEMPOTENCY_MISMATCH', 'same key, different body', {}, 409)
      return hit.response as T
    }
    const response = fn()
    this.replay.set(key, { request: body, response })
    return response
  }

  private iso(offsetMs = 0) {
    return new Date(this.now().getTime() + offsetMs).toISOString()
  }

  private readSession(): TeacherSession | null {
    const raw = this.storage?.getItem(SESSION_KEY)
    if (!raw) return this.memorySession
    try {
      const s = JSON.parse(raw) as TeacherSession
      return new Date(s.expiresAt).getTime() > this.now().getTime() ? s : null
    } catch {
      return null
    }
  }

  private memorySession: TeacherSession | null = null

  private classOrThrow(classId: string) {
    const cls = this.db.classes.find((c) => c.classId === classId)
    if (!cls) throw new ApiError('NOT_FOUND', 'class', {}, 404)
    return cls
  }

  private studentsOf(classId: string) {
    return this.db.students.filter((s) => s.classId === classId)
  }

  private versionOrThrow(setVersionId: string) {
    for (const set of this.db.sets) {
      const version = set.versions.find((v) => v.setVersionId === setVersionId)
      if (version) return { set, version }
    }
    throw new ApiError('NOT_FOUND', 'set version', {}, 404)
  }

  /** Contest hết giờ thì server tự đóng và chốt ngay (UX_SPEC §3.1 bước 6). */
  private tick(contest: DbContest) {
    if (contest.state === 'open' && contest.closesAt && this.now().getTime() >= new Date(contest.closesAt).getTime()) {
      this.finalize(contest, contest.closesAt)
    }
  }

  private finalize(contest: DbContest, at: string) {
    contest.state = 'finalized'
    contest.closedAt = at
    const assignment = this.db.assignments.find((a) => a.assignmentId === contest.assignmentId)
    if (assignment) assignment.hasResults = true
  }

  /** Kết quả mẫu ổn định theo (học sinh, bài, yêu cầu). */
  private outcome(student: DbStudent, assignment: DbAssignment, code: string): RequirementOutcome {
    if (this.attempts(student, assignment) === 0) return 'notAttempted'
    const x = hash01(`${student.studentId}|${assignment.assignmentId}|${code}`)
    if (x < 0.55) return 'firstTry'
    if (x < 0.75) return 'afterRetry'
    if (x < 0.92) return 'notMet'
    return 'notAttempted'
  }

  private attempts(student: DbStudent, assignment: DbAssignment): number {
    if (!assignment.hasResults) return 0
    const x = hash01(`${student.studentId}|${assignment.assignmentId}|attempts`)
    if (x < 0.15) return 0
    return assignment.kind === 'contest' ? 1 : 1 + Math.floor(x * 3)
  }

  private contestScore(student: DbStudent, contest: DbContest): number {
    return 40 + Math.floor(hash01(`${student.studentId}|${contest.contestId}|score`) * 61)
  }

  private progress(contest: DbContest) {
    const students = this.studentsOf(contest.classId).filter((s) => s.status === 'active')
    const n = students.length
    if (contest.state === 'draft' || contest.state === 'scheduled' || !contest.openedAt) return { n, started: 0, submitted: 0, students, frac: 0 }
    const end = contest.closedAt ? new Date(contest.closedAt).getTime() : this.now().getTime()
    const elapsedSec = Math.max(0, (end - new Date(contest.openedAt).getTime()) / 1000)
    const frac = Math.min(1, elapsedSec / (contest.durationMinutes * 60))
    const done = contest.state === 'closed' || contest.state === 'finalized'
    const started = done ? Math.round(n * 0.85) : Math.min(n, Math.floor(elapsedSec / 4) + 1)
    const submitted = done ? started : Math.min(started, Math.floor(n * frac * 0.9))
    return { n, started, submitted, students, frac }
  }

  // ---------- xác thực ----------
  async signIn(email: string, password: string): Promise<TeacherSession> {
    return this.call(() => {
      if (email.trim().toLowerCase() !== DEMO_TEACHER.email || password !== DEMO_TEACHER.password) {
        throw new ApiError('INVALID_CREDENTIALS', 'invalid', {}, 400)
      }
      const session: TeacherSession = {
        accessToken: `mock-${uuid()}`,
        expiresAt: this.iso(8 * 3600_000),
        teacher: { id: DEMO_TEACHER.id, email: DEMO_TEACHER.email, displayName: DEMO_TEACHER.displayName },
      }
      this.memorySession = session
      this.storage?.setItem(SESSION_KEY, JSON.stringify(session))
      return session
    }, false)
  }

  async signOut(): Promise<void> {
    this.replay.clear()
    this.memorySession = null
    this.storage?.removeItem(SESSION_KEY)
  }

  async getSession(): Promise<TeacherSession | null> {
    return this.readSession()
  }

  // ---------- lớp ----------
  async getMyClasses() {
    return this.call(() => this.db.classes.map((c) => ({ classId: c.classId, name: c.name, studentCount: this.studentsOf(c.classId).length })))
  }

  async getClass(classId: string): Promise<ClassDetail> {
    return this.call(() => {
      const c = this.classOrThrow(classId)
      return { ...c, maxStudents: 16, studentCount: this.studentsOf(classId).length }
    })
  }

  async createClass(input: { name: string; timezone?: string }) {
    return this.call(() => {
      const name = input.name.normalize('NFC').trim()
      if (!name) throw new ApiError('VALIDATION_FAILED', 'name', { fields: ['name'] })
      const suffix = uuid().slice(0, 3)
      const cls = {
        classId: uuid(), regionId: uuid(), name, slug: `${slugify(name)}-${suffix}`,
        timezone: input.timezone || 'Asia/Ho_Chi_Minh', createdAt: this.iso(),
      }
      this.db.classes.push(cls)
      return { classId: cls.classId, regionId: cls.regionId, slug: cls.slug }
    })
  }

  // ---------- học sinh ----------
  async getStudents(classId: string): Promise<StudentAccount[]> {
    return this.call(() => {
      this.classOrThrow(classId)
      return this.studentsOf(classId).map(({ studentId, displayName, username, status, online, lastSeenAt, islandName }) => ({
        studentId, displayName, username, status, online, lastSeenAt, islandName,
      }))
    })
  }

  async createAccounts(input: { classId: string; students: { displayName: string; username?: string }[]; idempotencyKey: string }) {
    return this.call(() =>
      this.idempotent(input.idempotencyKey, { op: 'accounts-create', classId: input.classId, students: input.students }, () => {
        this.classOrThrow(input.classId)
        const existing = this.studentsOf(input.classId).length
        if (existing + input.students.length > MAX_STUDENTS_PER_CLASS) {
          throw new ApiError('REGION_FULL', 'region full', { max: MAX_STUDENTS_PER_CLASS, current: existing }, 409)
        }
        const taken = new Set(this.db.students.map((s) => s.username))
        const wanted = input.students.map((s) => s.username?.trim().toLowerCase()).filter(Boolean) as string[]
        const clash = wanted.filter((u, i) => taken.has(u) || wanted.indexOf(u) !== i)
        if (clash.length) throw new ApiError('USERNAME_TAKEN', 'taken', { usernames: clash }, 409)
        return input.students.map((s, i) => {
          const displayName = s.displayName.normalize('NFC').trim()
          let username = s.username?.trim().toLowerCase() || usernameFor(displayName)
          if (taken.has(username)) {
            let k = 2
            while (taken.has(`${username}${k}`)) k++
            username = `${username}${k}`
          }
          taken.add(username)
          const student: DbStudent = {
            studentId: uuid(), classId: input.classId, displayName, username,
            islandName: `Đảo ${ISLAND_WORDS[(existing + i) % ISLAND_WORDS.length]}`,
            status: 'active', online: false, lastSeenAt: null, createdAt: this.iso(),
          }
          this.db.students.push(student)
          return { studentId: student.studentId, username, pin: randomPin() }
        })
      }),
    )
  }

  async resetPin(input: { studentId: string; idempotencyKey: string }) {
    return this.call(() =>
      this.idempotent(input.idempotencyKey, { op: 'reset-pin', studentId: input.studentId }, () => {
        if (!this.db.students.some((s) => s.studentId === input.studentId)) throw new ApiError('NOT_FOUND', 'student', {}, 404)
        return { pin: randomPin() }
      }),
    )
  }

  async setStudentStatus(input: { studentId: string; status: 'active' | 'locked' }) {
    return this.call(() => {
      const s = this.db.students.find((x) => x.studentId === input.studentId)
      if (!s) throw new ApiError('NOT_FOUND', 'student', {}, 404)
      s.status = input.status
      if (input.status === 'locked') s.online = false
      return { status: s.status }
    })
  }

  // ---------- bộ đề ----------
  async importContent(input: { file: QuestionSet; idempotencyKey: string }) {
    return this.call(() =>
      this.idempotent(input.idempotencyKey, { op: 'content-import', file: input.file }, () => {
        const file = input.file
        if (file.status === 'draft' || (file.status === 'approved' && !file.approval)) throw new ApiError('NOT_APPROVED')
        const errors = validateQuestionSet(input.file)
        if (errors.length) {
          throw new ApiError('CONTENT_INVALID', 'invalid', { errors: errors.map(({ path, code }) => ({ path, code })) }, 400)
        }
        const warnings = file.status === 'synthetic' ? ['SYNTHETIC_SET'] : []
        let set = this.db.sets.find((s) => s.code === file.code)
        if (set) {
          const same = set.versions.find((v) => v.data.version === file.version)
          if (same) {
            if (canonicalJson(same.data) !== canonicalJson(file)) {
              throw new ApiError('VERSION_CONFLICT', 'version exists with different content', { versionNo: same.versionNo }, 409)
            }
            return { setId: set.setId, setVersionId: same.setVersionId, versionNo: same.versionNo, created: false, warnings }
          }
        } else {
          set = { setId: uuid(), code: file.code, title: file.title, versions: [] }
          this.db.sets.push(set)
        }
        set.title = file.title
        const versionNo = file.version
        const version = { setVersionId: uuid(), versionNo, importedAt: this.iso(), data: file }
        set.versions.push(version)
        return { setId: set.setId, setVersionId: version.setVersionId, versionNo, created: true, warnings }
      }),
    )
  }

  async getSets(): Promise<SetSummary[]> {
    return this.call(() =>
      this.db.sets.map((s) => ({
        setId: s.setId, title: s.title, code: s.code,
        versions: s.versions.map((v) => ({
          setVersionId: v.setVersionId, versionNo: v.versionNo, importedAt: v.importedAt, status: v.data.status,
          code: s.code, synthetic: v.data.status === 'synthetic', approvedBy: v.data.approval?.approvedBy,
          requirementCount: v.data.requirements.length,
          questionCount: v.data.requirements.reduce((n, r) => n + r.questions.length, 0),
        })),
      })),
    )
  }

  // ---------- giao bài / contest ----------
  async createAssignment(input: CreateAssignmentInput) {
    return this.call(() => {
      this.classOrThrow(input.classId)
      this.versionOrThrow(input.setVersionId)
      const title = input.title.normalize('NFC').trim()
      if (!title) throw new ApiError('VALIDATION_FAILED', 'title', { fields: ['title'] })
      if (input.kind === 'contest') {
        const d = input.contestDurationMinutes
        if (!Number.isInteger(d) || (d as number) < 5 || (d as number) > 45) throw new ApiError('INVALID_DURATION', 'duration', { min: 5, max: 45 })
      } else if (input.dueAt && new Date(input.dueAt).getTime() <= this.now().getTime()) {
        throw new ApiError('VALIDATION_FAILED', 'dueAt', { fields: ['dueAt'] })
      }
      const assignment: DbAssignment = {
        assignmentId: uuid(), classId: input.classId, setVersionId: input.setVersionId, kind: input.kind, title,
        dueAt: input.kind === 'practice' ? input.dueAt ?? null : null, createdAt: this.iso(), contestId: null, hasResults: false,
      }
      if (input.kind === 'contest') {
        const contest: DbContest = {
          contestId: uuid(), assignmentId: assignment.assignmentId, classId: input.classId,
          durationMinutes: input.contestDurationMinutes as number, state: 'scheduled', openedAt: null, closesAt: null, closedAt: null,
        }
        assignment.contestId = contest.contestId
        this.db.contests.push(contest)
      }
      this.db.assignments.push(assignment)
      return assignment.contestId ? { assignmentId: assignment.assignmentId, contestId: assignment.contestId } : { assignmentId: assignment.assignmentId }
    })
  }

  async getAssignments(classId: string): Promise<AssignmentSummary[]> {
    return this.call(() => {
      this.classOrThrow(classId)
      this.db.contests.forEach((c) => this.tick(c))
      const students = this.studentsOf(classId)
      return this.db.assignments
        .filter((a) => a.classId === classId)
        .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
        .map((a) => {
          const { set, version } = this.versionOrThrow(a.setVersionId)
          const contest = a.contestId ? this.contestOrThrow(a.contestId) : null
          const progress = contest && this.progress(contest)
          const started = students.filter((s) => this.attempts(s, a) > 0)
          const passed = started.filter((s) => {
            const met = version.data.requirements.filter((r) => ['firstTry', 'afterRetry'].includes(this.outcome(s, a, r.code))).length
            return met >= version.data.passThreshold
          })
          return {
            assignmentId: a.assignmentId, classId: a.classId, setVersionId: a.setVersionId, setTitle: set.title, versionNo: version.versionNo,
            kind: a.kind, title: a.title, dueAt: a.dueAt, createdAt: a.createdAt, contestId: a.contestId,
            contestState: contest?.state ?? null,
            submittedCount: progress?.submitted ?? started.length,
            studentCount: students.length, startedCount: progress?.started ?? started.length, passedCount: passed.length,
          }
        })
    })
  }

  private contestOrThrow(contestId: string) {
    const c = this.db.contests.find((x) => x.contestId === contestId)
    if (!c) throw new ApiError('NOT_FOUND', 'contest', {}, 404)
    this.tick(c)
    return c
  }

  async getContest(contestId: string): Promise<ContestDetail> {
    return this.call(() => {
      const c = this.contestOrThrow(contestId)
      const a = this.db.assignments.find((x) => x.assignmentId === c.assignmentId)
      const p = this.progress(c)
      return {
        contestId: c.contestId, assignmentId: c.assignmentId, classId: c.classId, title: a?.title ?? 'Contest',
        durationMinutes: c.durationMinutes, state: c.state, openedAt: c.openedAt, closesAt: c.closesAt, closedAt: c.closedAt,
        serverTime: this.iso(), studentCount: p.n, inProgressCount: p.started - p.submitted, submittedCount: p.submitted,
      }
    })
  }

  async openContest(input: { contestId: string }): Promise<ContestStateResult> {
    return this.call(() => {
      const c = this.contestOrThrow(input.contestId)
      if (c.state !== 'draft' && c.state !== 'scheduled') throw new ApiError('INVALID_STATE', c.state, { state: c.state }, 409)
      c.state = 'open'
      c.openedAt = this.iso()
      c.closesAt = this.iso(c.durationMinutes * 60_000)
      return { state: c.state, openedAt: c.openedAt, closesAt: c.closesAt }
    })
  }

  async closeContest(input: { contestId: string }): Promise<ContestStateResult> {
    return this.call(() => {
      const c = this.contestOrThrow(input.contestId)
      if (c.state !== 'open') throw new ApiError('INVALID_STATE', c.state, { state: c.state }, 409)
      this.finalize(c, this.iso())
      return { state: c.state, openedAt: c.openedAt, closesAt: c.closesAt }
    })
  }

  async getContestBoard(contestId: string): Promise<ContestBoard> {
    return this.call(() => {
      const c = this.contestOrThrow(contestId)
      const p = this.progress(c)
      const final = c.state === 'finalized'
      const participants = final
        ? p.students.filter((s) => hash01(`${s.studentId}|${c.contestId}|joined`) < 0.85 || p.students.length < 4)
        : p.students.slice(0, p.started)
      const scored = participants
        .map((s) => ({ s, score: final ? this.contestScore(s, c) : Math.round(this.contestScore(s, c) * Math.min(1, 0.2 + p.frac)) }))
        .sort((x, y) => y.score - x.score || x.s.displayName.localeCompare(y.s.displayName, 'vi'))
      const rows: ContestBoardRow[] = scored.map(({ s, score }, i) => ({
        rank: i + 1, studentId: s.studentId, displayName: s.displayName, islandName: s.islandName, score,
        badge: final && i < 3 ? MEDALS[i] : null,
      }))
      return { state: c.state, rows }
    })
  }

  // ---------- báo cáo ----------
  async reportAssignment(input: { assignmentId: string }): Promise<AssignmentReport> {
    return this.call(() => {
      const a = this.db.assignments.find((x) => x.assignmentId === input.assignmentId)
      if (!a) throw new ApiError('NOT_FOUND', 'assignment', {}, 404)
      const { version } = this.versionOrThrow(a.setVersionId)
      const reqs = [...version.data.requirements].sort((x, y) => x.order - y.order)
      const students = this.studentsOf(a.classId).map((s) => {
        const requirements = reqs.map((r) => ({ code: r.code, outcome: this.outcome(s, a, r.code) }))
        const met = requirements.filter((r) => r.outcome === 'firstTry' || r.outcome === 'afterRetry').length
        const attempts = this.attempts(s, a)
        return {
          studentId: s.studentId, displayName: s.displayName, attempts,
          learningPassed: attempts > 0 && met >= version.data.passThreshold,
          combatWon: attempts > 0 && hash01(`${s.studentId}|${a.assignmentId}|combat`) > 0.3,
          requirements,
        }
      })
      const active = students.filter((s) => s.attempts > 0)
      return {
        students, notAttemptedCount: students.length - active.length,
        requirements: reqs.map((r, index) => {
          const outcomes = active.map((s) => s.requirements[index].outcome).filter((x) => x !== 'notAttempted')
          const pct = (outcome: RequirementOutcome) =>
            outcomes.length ? Math.round(100 * outcomes.filter((x) => x === outcome).length / outcomes.length) : 0
          return {
            code: r.code, title: r.title, firstTryPct: pct('firstTry'), afterRetryPct: pct('afterRetry'),
            notMetPct: pct('notMet'), notAttemptedCount: students.length - outcomes.length,
          }
        }),
      }
    })
  }

  async getRewards(classId: string): Promise<RewardRow[]> {
    const contests = this.db.contests.filter((c) => c.classId === classId)
    for (const c of contests) this.tick(c)
    const finalized = contests.filter((c) => c.state === 'finalized')
    const boards = await Promise.all(finalized.map((c) => this.getContestBoard(c.contestId)))
    return this.call(() => {
      this.classOrThrow(classId)
      const rows = new Map<string, RewardRow>()
      for (const s of this.studentsOf(classId)) rows.set(s.studentId, { studentId: s.studentId, displayName: s.displayName, materials: 0, badges: [] })
      for (const a of this.db.assignments.filter((x) => x.classId === classId && x.kind === 'practice')) {
        const { version } = this.versionOrThrow(a.setVersionId)
        for (const s of this.studentsOf(classId)) {
          const met = version.data.requirements.filter((r) => ['firstTry', 'afterRetry'].includes(this.outcome(s, a, r.code))).length
          const row = rows.get(s.studentId)
          if (row) row.materials += met * 10
        }
      }
      finalized.forEach((c, i) => {
        const title = this.db.assignments.find((a) => a.assignmentId === c.assignmentId)?.title ?? 'Contest'
        for (const r of boards[i].rows) {
          const row = rows.get(r.studentId)
          if (!row) continue
          row.materials += r.rank <= 3 ? RANK_MATERIALS[r.rank - 1] : 10
          if (r.badge) row.badges.push({ contestTitle: title, medal: r.badge, rank: r.rank })
        }
      })
      return [...rows.values()]
    })
  }
}
