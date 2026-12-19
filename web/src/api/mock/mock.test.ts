import { beforeEach, describe, expect, it } from 'vitest'
import { MockTeacherApi } from './index'
import { DEMO_TEACHER, usernameFor } from './seed'
import { ApiError } from '../types'
import operators from '../../../../content/examples/sets/demo-python-operators.json'
import type { QuestionSet } from '@/content/types'

let clock = new Date('2026-12-19T08:00:00Z')
const now = () => clock
const advance = (minutes: number) => { clock = new Date(clock.getTime() + minutes * 60_000) }

async function signedIn() {
  const api = new MockTeacherApi({ now, storage: null })
  await api.signIn(DEMO_TEACHER.email, DEMO_TEACHER.password)
  return api
}

async function code(p: Promise<unknown>) {
  try {
    await p
  } catch (e) {
    return (e as ApiError).code
  }
  return 'OK'
}

describe('MockTeacherApi', () => {
  beforeEach(() => { clock = new Date('2026-12-19T08:00:00Z') })

  it('đăng nhập sai → INVALID_CREDENTIALS; chưa đăng nhập → UNAUTHENTICATED', async () => {
    const api = new MockTeacherApi({ now, storage: null })
    expect(await code(api.signIn(DEMO_TEACHER.email, 'sai'))).toBe('INVALID_CREDENTIALS')
    expect(await code(api.getMyClasses())).toBe('UNAUTHENTICATED')
  })

  it('seed: 1 lớp 12 học sinh, 2 bộ đề', async () => {
    const api = await signedIn()
    const classes = await api.getMyClasses()
    expect(classes).toHaveLength(1)
    expect(classes[0].studentCount).toBe(12)
    expect(await api.getSets()).toHaveLength(2)
  })

  it('tạo tài khoản: idempotent, REGION_FULL > 16, USERNAME_TAKEN', async () => {
    localStorage.clear()
    const api = new MockTeacherApi({ now, storage: localStorage })
    await api.signIn(DEMO_TEACHER.email, DEMO_TEACHER.password)
    const { classId } = await api.createClass({ name: 'Lớp 7B' })
    const students = [{ displayName: 'Trần Minh Khôi' }, { displayName: 'Trần Minh Khôi' }]
    const a = await api.createAccounts({ classId, students, idempotencyKey: 'k1' })
    const b = await api.createAccounts({ classId, students, idempotencyKey: 'k1' })
    expect(b).toEqual(a)
    expect(JSON.stringify(localStorage)).not.toContain('"pin":')
    expect(a.map((x) => x.username)).toEqual(['khoi.tran', 'khoi.tran2'])
    expect(a.every((x) => /^\d{4}$/.test(x.pin))).toBe(true)
    expect(await code(api.createAccounts({ classId, students: [{ displayName: 'X Y' }], idempotencyKey: 'k1' }))).toBe('IDEMPOTENCY_MISMATCH')
    expect(await code(api.createAccounts({ classId, students: [{ displayName: 'Lê Na', username: 'khoi.tran' }], idempotencyKey: 'k2' }))).toBe('USERNAME_TAKEN')
    const many = Array.from({ length: 15 }, (_, i) => ({ displayName: `Học sinh ${i}` }))
    expect(await code(api.createAccounts({ classId, students: many, idempotencyKey: 'k3' }))).toBe('REGION_FULL')
    expect((await api.getStudents(classId))).toHaveLength(2)
  })

  it('usernameFor bỏ dấu, tên + họ', () => {
    expect(usernameFor('Nguyễn Minh An')).toBe('an.nguyen')
    expect(usernameFor('Đặng Quốc Bảo')).toBe('bao.dang')
  })

  it('đặt lại PIN và khóa/mở', async () => {
    const api = await signedIn()
    const [cls] = await api.getMyClasses()
    const [s] = await api.getStudents(cls.classId)
    expect((await api.resetPin({ studentId: s.studentId, idempotencyKey: 'p1' })).pin).toMatch(/^\d{4}$/)
    expect(await api.setStudentStatus({ studentId: s.studentId, status: 'locked' })).toEqual({ status: 'locked' })
    expect((await api.getStudents(cls.classId))[0].status).toBe('locked')
  })

  it('content-import: CONTENT_INVALID, NOT_APPROVED, phiên bản, created=false khi trùng', async () => {
    const api = await signedIn()
    const bad = { ...(operators as QuestionSet), passThreshold: 99 }
    const err = await api.importContent({ file: bad, idempotencyKey: 'i1' }).catch((e: ApiError) => e)
    expect(err).toBeInstanceOf(ApiError)
    expect((err as ApiError).code).toBe('CONTENT_INVALID')
    expect((err as ApiError).details.errors).toEqual([{ path: 'passThreshold', code: 'THRESHOLD_RANGE' }])
    expect(await code(api.importContent({ file: { ...(operators as QuestionSet), status: 'draft' }, idempotencyKey: 'i2' }))).toBe('NOT_APPROVED')
    const same = await api.importContent({ file: operators as QuestionSet, idempotencyKey: 'i3' })
    expect(same).toMatchObject({ created: false, versionNo: 1, warnings: ['SYNTHETIC_SET'] })
    const v2 = await api.importContent({ file: { ...(operators as QuestionSet), version: 2 }, idempotencyKey: 'i4' })
    expect(v2).toMatchObject({ created: true, versionNo: 2 })
    expect(await code(api.importContent({ file: { ...(operators as QuestionSet), version: 2, title: 'Khác' }, idempotencyKey: 'i5' }))).toBe('VERSION_CONFLICT')
  })

  it('giao bài + contest: INVALID_DURATION, mở/đóng, INVALID_STATE, tự đóng khi hết giờ', async () => {
    const api = await signedIn()
    const [cls] = await api.getMyClasses()
    const [set] = await api.getSets()
    const setVersionId = set.versions[0].setVersionId
    expect(await code(api.createAssignment({ classId: cls.classId, setVersionId, kind: 'contest', title: 'C', contestDurationMinutes: 2 }))).toBe('INVALID_DURATION')
    const { contestId } = await api.createAssignment({ classId: cls.classId, setVersionId, kind: 'contest', title: 'C', contestDurationMinutes: 10 })
    expect(contestId).toBeTruthy()
    expect((await api.getContest(contestId!)).state).toBe('scheduled')
    expect(await code(api.closeContest({ contestId: contestId! }))).toBe('INVALID_STATE')
    const opened = await api.openContest({ contestId: contestId! })
    expect(opened.state).toBe('open')
    expect(opened.closesAt).toBe('2026-12-19T08:10:00.000Z')
    advance(3)
    const mid = await api.getContest(contestId!)
    expect(mid.inProgressCount + mid.submittedCount).toBeGreaterThan(0)
    expect(await code(api.openContest({ contestId: contestId! }))).toBe('INVALID_STATE')
    advance(8)
    const after = await api.getContest(contestId!)
    expect(after.state).toBe('finalized')
    const board = await api.getContestBoard(contestId!)
    expect(board.rows[0]).toMatchObject({ rank: 1, badge: 'gold' })
    const assignments = await api.getAssignments(cls.classId)
    const report = await api.reportAssignment({ assignmentId: assignments.find((a) => a.contestId === contestId)!.assignmentId })
    expect(report.students.some((s) => s.attempts > 0)).toBe(true)
    const rewards = await api.getRewards(cls.classId)
    expect(rewards.some((r) => r.badges.length > 0)).toBe(true)
  })

  it('báo cáo bài mới chưa có lượt làm', async () => {
    const api = await signedIn()
    const [cls] = await api.getMyClasses()
    const [set] = await api.getSets()
    const { assignmentId } = await api.createAssignment({ classId: cls.classId, setVersionId: set.versions[0].setVersionId, kind: 'practice', title: 'P', dueAt: '2026-12-25T00:00:00Z' })
    const r = await api.reportAssignment({ assignmentId })
    expect(r.students.every((s) => s.attempts === 0)).toBe(true)
    expect(r.requirements).toHaveLength(8)
    expect(r.notAttemptedCount).toBe(cls.studentCount)
    expect(r.requirements[0]).toMatchObject({ firstTryPct: 0, afterRetryPct: 0, notMetPct: 0, notAttemptedCount: cls.studentCount })
    expect(await code(api.createAssignment({ classId: cls.classId, setVersionId: set.versions[0].setVersionId, kind: 'practice', title: 'P', dueAt: '2026-12-01T00:00:00Z' }))).toBe('VALIDATION_FAILED')
  })

  it('lưu localStorage và nạp lại', async () => {
    const api = new MockTeacherApi({ now, storage: localStorage })
    await api.signIn(DEMO_TEACHER.email, DEMO_TEACHER.password)
    await api.createClass({ name: 'Lớp lưu' })
    const again = new MockTeacherApi({ now, storage: localStorage })
    expect((await again.getMyClasses()).map((c) => c.name)).toContain('Lớp lưu')
  })
})
