import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createSupabaseTeacherApi } from './index'
import { errorMessage } from '../errors'
import type { TeacherApi } from '../types'

const send = vi.fn<typeof fetch>()
let api: TeacherApi
const json = (value: unknown, status = 200) => Response.json(value, { status })
const body = (index: number) => JSON.parse(String(send.mock.calls[index][1]?.body))

beforeEach(() => {
  vi.stubGlobal('fetch', send)
  send.mockReset()
  api = createSupabaseTeacherApi({ url: 'https://teacher-test.invalid', anonKey: 'test' })
})
afterEach(() => {
  vi.useRealTimers()
  vi.unstubAllGlobals()
  localStorage.clear()
})

describe('Supabase teacher adapter', () => {
  it('signs in through Auth, verifies teacher profile and restores the session', async () => {
    const user = { id: 'owner', email: 'teacher@example.invalid' }
    send.mockResolvedValueOnce(json({ access_token: 'test', refresh_token: 'test', expires_in: 3600, user }))
      .mockResolvedValueOnce(json([{ display_name: 'Teacher' }]))
      .mockResolvedValueOnce(json([{ display_name: 'Teacher' }]))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
    const session = await api.signIn(user.email, 'test')
    expect(session.teacher).toEqual({ ...user, displayName: 'Teacher' })
    expect(await api.getSession()).toEqual(session)
    expect(String(send.mock.calls[0][0])).toContain('/auth/v1/token?grant_type=password')
    expect(new Headers(send.mock.calls[1][1]?.headers).get('authorization')).toBe('Bearer test')
    await api.signOut()
    expect(await api.getSession()).toBeNull()
  })

  it('translates PostgREST and function errors without displaying server messages', async () => {
    send.mockResolvedValueOnce(json({ code: 'P0001', message: 'FORBIDDEN', details: '{}' }, 400))
      .mockResolvedValueOnce(json({ error: { code: 'VERSION_CONFLICT', message: 'private' } }, 409))
    expect(errorMessage(await api.getClass('other').catch((e) => e))).toContain('không có quyền')
    await expect(api.resetPin({ studentId: 's', idempotencyKey: 'key' })).rejects.toMatchObject({
      code: 'VERSION_CONFLICT', status: 409, message: expect.stringContaining('đã thay đổi'),
    })
    expect(send).toHaveBeenCalledTimes(2)
  })

  it('retries after 1, 2 and 4 seconds with the same UUID and creates a new key for a new intent', async () => {
    vi.useFakeTimers()
    send.mockRejectedValueOnce(new TypeError()).mockRejectedValueOnce(new TypeError()).mockRejectedValueOnce(new TypeError())
      .mockResolvedValueOnce(json({ classId: 'a' })).mockResolvedValueOnce(json({ classId: 'b' }))
    const result = api.createClass({ name: 'Test' })
    for (const delay of [1000, 2000, 4000]) await vi.advanceTimersByTimeAsync(delay)
    expect(await result).toEqual({ classId: 'a' })
    expect(send).toHaveBeenCalledTimes(4)
    expect(body(0).p.idempotencyKey).toMatch(/^[\da-f]{8}-[\da-f]{4}-4[\da-f]{3}-[89ab]/)
    for (const i of [1, 2, 3]) expect(body(i)).toEqual(body(0))
    await api.createClass({ name: 'Test' })
    expect(body(4).p.idempotencyKey).not.toBe(body(0).p.idempotencyKey)
    expect(new Headers(send.mock.calls[0][1]?.headers).get('x-dtt-client')).toBe('web/0.1.0')
  })

  it('passes the supplied operation key and never exposes PINs in the roster or storage', async () => {
    const account = { studentId: 's', username: 'demo', pin: 'test-pin' }
    send.mockResolvedValueOnce(json([account])).mockResolvedValueOnce(json([{ ...account, displayName: 'Student' }]))
    const input = { classId: 'c', students: [{ displayName: 'Student' }], idempotencyKey: crypto.randomUUID() }
    expect(await api.createAccounts(input)).toEqual([account])
    expect(body(0)).toEqual(input)
    expect((await api.getStudents('c'))[0]).not.toHaveProperty('pin')
    expect(JSON.stringify(localStorage)).not.toContain(account.pin)
  })

  it('maps contest counts, board arguments, version labels and reward events', async () => {
    send.mockResolvedValueOnce(json({ serverNow: 'now', counts: { submitted: 2, inProgress: 1, notStarted: 3 } }))
      .mockResolvedValueOnce(json({ rows: [] }))
      .mockResolvedValueOnce(json([{ versions: [{ synthetic: true }] }]))
      .mockResolvedValueOnce(json([{ studentId: 's', amount: 5 }, { studentId: 's', amount: 10, medal: 'gold', rank: 1, contestTitle: 'Quiz' }]))
    expect(await api.getContest('c')).toMatchObject({ studentCount: 6, submittedCount: 2, serverTime: 'now' })
    await api.getContestBoard('c')
    expect(body(1)).toEqual({ p_contest_id: 'c' })
    expect((await api.getSets())[0].versions[0].status).toBe('synthetic')
    expect(await api.getRewards('class')).toMatchObject([{ materials: 15, badges: [{ rank: 1 }] }])
  })
})
