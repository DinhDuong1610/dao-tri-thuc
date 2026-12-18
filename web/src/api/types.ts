/**
 * Lớp API web giáo viên — theo docs/tech/API_CONTRACT.md §7 (+ §4 get_contest_board).
 * Mọi màn chỉ gọi qua interface này; bản mock (web/src/api/mock) và bản Supabase (web/src/api/supabase).
 * Các hàm đánh dấu "GAP" chưa có trong hợp đồng — cần CL-1 bổ sung RPC đọc (ghi trong báo cáo T-501).
 */
import type { QuestionSet } from '@/content/types'

export type Uuid = string
export type IsoTime = string

export interface TeacherSession {
  accessToken: string
  expiresAt: IsoTime
  teacher: { id: Uuid; email: string; displayName: string }
}

export interface ClassSummary {
  classId: Uuid
  name: string
  studentCount: number
}

/** GAP: `get_class` — chi tiết một lớp (mã lớp/slug, múi giờ). */
export interface ClassDetail extends ClassSummary {
  regionId: Uuid
  slug: string
  timezone: string
  createdAt: IsoTime
}

export type StudentStatus = 'active' | 'locked'

/** GAP: `get_class_students` — danh sách tài khoản học sinh của lớp. */
export interface StudentAccount {
  studentId: Uuid
  displayName: string
  username: string
  status: StudentStatus
  online: boolean
  lastSeenAt: IsoTime | null
}

/** Phản hồi EF đặt lại PIN. Khi gửi lại cùng khóa, không mở hộp thoại in PIN mới. */
export type AccountPinResponse = { pin: string; alreadyCreated?: false } | { pin: null; alreadyCreated: true }

export type CreatedAccount = AccountPinResponse & {
  studentId: Uuid
  username: string
}

export interface SetVersionSummary {
  setVersionId: Uuid
  versionNo: number
  importedAt: IsoTime
  /** GAP: số yêu cầu/câu (hợp đồng chỉ có setVersionId, versionNo, importedAt). */
  requirementCount: number
  questionCount: number
  status: QuestionSet['status']
}

export interface SetSummary {
  setId: Uuid
  title: string
  /** GAP: mã bộ đề. */
  code: string
  versions: SetVersionSummary[]
}

export interface ImportResult {
  setId: Uuid
  setVersionId: Uuid
  versionNo: number
  created: boolean
  warnings: string[]
}

export type AssignmentKind = 'practice' | 'contest'

export interface CreateAssignmentInput {
  classId: Uuid
  setVersionId: Uuid
  kind: AssignmentKind
  title: string
  dueAt?: IsoTime
  contestDurationMinutes?: number
}

/** GAP: `get_class_assignments` — bài đã giao + tiến độ. */
export interface AssignmentSummary {
  assignmentId: Uuid
  classId: Uuid
  setVersionId: Uuid
  setTitle: string
  versionNo: number
  kind: AssignmentKind
  title: string
  dueAt: IsoTime | null
  createdAt: IsoTime
  contestId: Uuid | null
  studentCount: number
  startedCount: number
  passedCount: number
}

export type ContestState = 'draft' | 'scheduled' | 'open' | 'closed' | 'finalized'

export interface ContestStateResult {
  state: ContestState
  openedAt: IsoTime | null
  closesAt: IsoTime | null
}

/** GAP: `get_contest` — trạng thái contest cho màn theo dõi (polling 3–5 s). */
export interface ContestDetail extends ContestStateResult {
  contestId: Uuid
  assignmentId: Uuid
  classId: Uuid
  title: string
  durationMinutes: number
  closedAt: IsoTime | null
  serverTime: IsoTime
  studentCount: number
  inProgressCount: number
  submittedCount: number
}

export interface ContestBoardRow {
  rank: number
  studentId: Uuid
  displayName: string
  islandName: string
  score: number
  badge: 'gold' | 'silver' | 'bronze' | null
}

export interface ContestBoard {
  state: ContestState
  rows: ContestBoardRow[]
}

export type RequirementOutcome = 'firstTry' | 'afterRetry' | 'notMet' | 'notAttempted'

export interface AssignmentReport {
  students: {
    studentId: Uuid
    displayName: string
    attempts: number
    learningPassed: boolean
    combatWon: boolean
    requirements: { code: string; outcome: RequirementOutcome }[]
  }[]
  requirements: { code: string; title: string; firstTryPct: number; afterRetryPct: number; notMetPct: number }[]
}

/** GAP: `get_class_rewards` — thưởng đã phát (vật liệu, huy hiệu) theo học sinh. */
export interface RewardRow {
  studentId: Uuid
  displayName: string
  materials: number
  badges: { contestTitle: string; medal: 'gold' | 'silver' | 'bronze'; rank: number }[]
}

export interface TeacherApi {
  readonly mode: 'mock' | 'supabase'
  signIn(email: string, password: string): Promise<TeacherSession>
  signOut(): Promise<void>
  getSession(): Promise<TeacherSession | null>

  getMyClasses(): Promise<ClassSummary[]>
  getClass(classId: Uuid): Promise<ClassDetail>
  createClass(input: { name: string; timezone?: string }): Promise<{ classId: Uuid; regionId: Uuid; slug: string }>

  getStudents(classId: Uuid): Promise<StudentAccount[]>
  createAccounts(input: { classId: Uuid; students: { displayName: string; username?: string }[]; idempotencyKey: string }): Promise<CreatedAccount[]>
  resetPin(input: { studentId: Uuid; idempotencyKey: string }): Promise<{ pin: string }>
  setStudentStatus(input: { studentId: Uuid; status: StudentStatus; idempotencyKey?: string }): Promise<{ status: StudentStatus }>

  importContent(input: { file: QuestionSet; idempotencyKey: string }): Promise<ImportResult>
  getSets(): Promise<SetSummary[]>

  createAssignment(input: CreateAssignmentInput): Promise<{ assignmentId: Uuid; contestId?: Uuid }>
  getAssignments(classId: Uuid): Promise<AssignmentSummary[]>

  getContest(contestId: Uuid): Promise<ContestDetail>
  openContest(input: { contestId: Uuid }): Promise<ContestStateResult>
  closeContest(input: { contestId: Uuid }): Promise<ContestStateResult>
  getContestBoard(contestId: Uuid): Promise<ContestBoard>

  reportAssignment(input: { assignmentId: Uuid }): Promise<AssignmentReport>
  getRewards(classId: Uuid): Promise<RewardRow[]>
}

/** Lỗi theo body `{error:{code,message,details}}` (API_CONTRACT §1.2). UI hiển thị chữ theo `code`. */
export class ApiError extends Error {
  constructor(
    public readonly code: string,
    message = code,
    public readonly details: Record<string, unknown> = {},
    public readonly status = 400,
  ) {
    super(message)
    this.name = 'ApiError'
  }
}
