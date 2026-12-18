/**
 * Dữ liệu hư cấu cho API giả: 1 giáo viên demo, 1 lớp 12 học sinh tên giả, 2 bộ đề, kết quả mẫu.
 * Không có dữ liệu học sinh thật. Tài khoản demo chỉ tồn tại trong mock (không phải mật khẩu thật).
 */
import operators from '../../../../content/examples/sets/demo-python-operators.json'
import minimal from '../../../../content/test-vectors/content-validation/valid/approved-minimal.json'
import type { QuestionSet } from '@/content/types'
import type { AssignmentKind, ContestState, StudentStatus } from '../types'

export const DEMO_TEACHER = {
  id: 'a0000000-0000-4000-8000-000000000001',
  email: 'gv.demo@daotrithuc.test',
  password: 'demo-1234',
  displayName: 'Cô Minh Thư (demo)',
}

export const MAX_STUDENTS_PER_CLASS = 16

export interface DbClass {
  classId: string
  regionId: string
  name: string
  slug: string
  timezone: string
  createdAt: string
}

export interface DbStudent {
  studentId: string
  classId: string
  displayName: string
  username: string
  islandName: string
  status: StudentStatus
  online: boolean
  lastSeenAt: string | null
  createdAt: string
}

export interface DbSetVersion {
  setVersionId: string
  versionNo: number
  importedAt: string
  data: QuestionSet
}

export interface DbSet {
  setId: string
  code: string
  title: string
  versions: DbSetVersion[]
}

export interface DbAssignment {
  assignmentId: string
  classId: string
  setVersionId: string
  kind: AssignmentKind
  title: string
  dueAt: string | null
  createdAt: string
  contestId: string | null
  /** Có kết quả mẫu (bài luyện tập hạt giống, hoặc contest đã chốt). */
  hasResults: boolean
}

export interface DbContest {
  contestId: string
  assignmentId: string
  classId: string
  durationMinutes: number
  state: ContestState
  openedAt: string | null
  closesAt: string | null
  closedAt: string | null
}

export interface MockDb {
  version: 1
  classes: DbClass[]
  students: DbStudent[]
  sets: DbSet[]
  assignments: DbAssignment[]
  contests: DbContest[]
  idempotency: Record<string, { request: string; response: unknown }>
}

const NAMES = [
  'Nguyễn Minh An', 'Trần Bảo Châu', 'Lê Gia Huy', 'Phạm Thu Hà', 'Hoàng Đức Khang', 'Vũ Ngọc Lan',
  'Đặng Quốc Bảo', 'Bùi Khánh Linh', 'Đỗ Hải Nam', 'Hồ Mai Phương', 'Ngô Tuấn Kiệt', 'Dương Thảo Vy',
]

export const ISLAND_WORDS = ['Mây Lam', 'San Hô', 'Gió Biển', 'Hải Đăng', 'Cát Vàng', 'Sóng Bạc', 'Rừng Dừa', 'Trăng Non', 'Ngọc Trai', 'Bình Minh', 'Cầu Vồng', 'Sao Biển', 'Thủy Tinh', 'Hoa Gạo', 'Mặt Trời', 'Lá Xanh']

/** Tên đăng nhập kiểu "an.nguyen": tên + "." + họ, bỏ dấu, chữ thường. */
export function usernameFor(displayName: string): string {
  const plain = displayName.trim().toLowerCase().replaceAll('đ', 'd').normalize('NFD').replace(/\p{M}/gu, '').replace(/[^a-z0-9\s]/g, '')
  const parts = plain.split(/\s+/).filter(Boolean)
  if (parts.length === 0) return 'hocsinh'
  if (parts.length === 1) return parts[0]
  return `${parts[parts.length - 1]}.${parts[0]}`
}

const id = (prefix: string, n: number) => `${prefix}-0000-4000-8000-${String(n).padStart(12, '0')}`

export function createSeed(now: Date): MockDb {
  const iso = (offsetMinutes: number) => new Date(now.getTime() + offsetMinutes * 60_000).toISOString()
  const classId = id('c0000000', 1)
  const cls: DbClass = {
    classId, regionId: id('e0000000', 1), name: 'Lớp 8A1 (demo)', slug: '8a1-k7q', timezone: 'Asia/Ho_Chi_Minh', createdAt: iso(-60 * 24 * 14),
  }
  const students: DbStudent[] = NAMES.map((name, i) => ({
    studentId: id('50000000', i + 1),
    classId,
    displayName: name,
    username: usernameFor(name),
    islandName: `Đảo ${ISLAND_WORDS[i]}`,
    status: i === 11 ? 'locked' : 'active',
    online: i % 4 === 0,
    lastSeenAt: i === 10 ? null : iso(-(i * 97 + 30)),
    createdAt: iso(-60 * 24 * 14),
  }))
  const opsSet: DbSet = {
    setId: id('d0000000', 1), code: operators.code, title: operators.title,
    versions: [{ setVersionId: id('f0000000', 1), versionNo: 1, importedAt: iso(-60 * 24 * 10), data: operators as QuestionSet }],
  }
  const minSet: DbSet = {
    setId: id('d0000000', 2), code: minimal.code, title: minimal.title,
    versions: [{ setVersionId: id('f0000000', 2), versionNo: 1, importedAt: iso(-60 * 24 * 3), data: minimal as QuestionSet }],
  }
  const practice: DbAssignment = {
    assignmentId: id('a1000000', 1), classId, setVersionId: opsSet.versions[0].setVersionId, kind: 'practice',
    title: 'Ôn toán tử — tuần 1', dueAt: iso(60 * 24 * 4), createdAt: iso(-60 * 24 * 7), contestId: null, hasResults: true,
  }
  const contestAssignment: DbAssignment = {
    assignmentId: id('a1000000', 2), classId, setVersionId: opsSet.versions[0].setVersionId, kind: 'contest',
    title: 'Contest toán tử', dueAt: null, createdAt: iso(-60 * 24 * 2), contestId: id('b0000000', 1), hasResults: true,
  }
  const contest: DbContest = {
    contestId: id('b0000000', 1), assignmentId: contestAssignment.assignmentId, classId, durationMinutes: 30,
    state: 'finalized', openedAt: iso(-60 * 24 * 2 + 10), closesAt: iso(-60 * 24 * 2 + 40), closedAt: iso(-60 * 24 * 2 + 40),
  }
  return {
    version: 1,
    classes: [cls],
    students,
    sets: [opsSet, minSet],
    assignments: [practice, contestAssignment],
    contests: [contest],
    idempotency: {},
  }
}
