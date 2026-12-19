import { useMemo, useRef, useState } from 'react'
import { useNavigate } from 'react-router'
import { toast } from 'sonner'
import { AlertTriangle, KeyRound, Lock, Printer, Unlock, Upload, UserPlus, Users } from 'lucide-react'
import { useApi } from '@/api/context'
import { errorCode, errorMessage } from '@/api/errors'
import type { CreatedAccount, StudentAccount } from '@/api/types'
import { useAsync } from '@/hooks/useAsync'
import { useSlips } from '@/auth/SlipStore'
import { useClassOutlet } from './ClassLayout'
import { Button } from '@/components/ui/button'
import { Card, CardHeader, CardTitle, CardDescription } from '@/components/ui/card'
import { ConfirmDialog } from '@/components/ui/confirm-dialog'
import { Dialog } from '@/components/ui/dialog'
import { FieldHint, Label, Textarea } from '@/components/ui/input'
import { Table, TBody, TD, TH, THead, TR } from '@/components/ui/table'
import { TableSkeleton } from '@/components/ui/skeleton'
import { EmptyState, ErrorState } from '@/components/states'
import { OnlineChip, StudentStatusChip } from '@/components/status'
import { formatRelative, truncate } from '@/lib/format'
import { newIdempotencyKey } from '@/lib/id'
import { parseStudentList } from '@/lib/students'

export function StudentsPage() {
  const api = useApi()
  const navigate = useNavigate()
  const { cls, reloadClass } = useClassOutlet()
  const { setBatch } = useSlips()
  const { data, error, loading, reload } = useAsync(() => api.getStudents(cls.classId), [api, cls.classId])

  const [bulkOpen, setBulkOpen] = useState(false)
  const [created, setCreated] = useState<{ accounts: CreatedAccount[]; names: Record<string, string> } | null>(null)
  const [pinTarget, setPinTarget] = useState<StudentAccount | null>(null)
  const [pinResult, setPinResult] = useState<{ student: StudentAccount; pin: string } | null>(null)
  const [lockTarget, setLockTarget] = useState<StudentAccount | null>(null)
  const [pending, setPending] = useState(false)
  const pinKey = useRef<string | null>(null)

  const count = data?.length ?? cls.studentCount

  function printSlips(items: { displayName: string; username: string; pin: string | null }[]) {
    setBatch({ classId: cls.classId, className: cls.name, classSlug: cls.slug, items })
    navigate(`/classes/${cls.classId}/slips`)
  }

  async function confirmResetPin() {
    if (!pinTarget) return
    pinKey.current ??= newIdempotencyKey()
    setPending(true)
    try {
      const { pin } = await api.resetPin({ studentId: pinTarget.studentId, idempotencyKey: pinKey.current })
      setPinResult({ student: pinTarget, pin })
      setPinTarget(null)
      pinKey.current = null
    } catch (err) {
      toast.error(errorMessage(err))
    } finally {
      setPending(false)
    }
  }

  async function confirmLock() {
    if (!lockTarget) return
    const next = lockTarget.status === 'active' ? 'locked' : 'active'
    setPending(true)
    try {
      await api.setStudentStatus({ studentId: lockTarget.studentId, status: next })
      toast.success(next === 'locked' ? `Đã khóa tài khoản ${lockTarget.displayName}.` : `Đã mở khóa tài khoản ${lockTarget.displayName}.`)
      setLockTarget(null)
      await reload()
    } catch (err) {
      toast.error(errorMessage(err))
    } finally {
      setPending(false)
    }
  }

  return (
    <Card>
      <CardHeader className="flex-wrap">
        <div>
          <CardTitle>Tài khoản học sinh</CardTitle>
          <CardDescription>
            <span className="tabular">{count}/{cls.maxStudents}</span> học sinh. PIN chỉ hiện một lần khi tạo hoặc đặt lại — in phiếu ngay lúc đó.
          </CardDescription>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button variant="outline" disabled={!data?.length} onClick={() => data && printSlips(data.map((s) => ({ displayName: s.displayName, username: s.username, pin: null })))}>
            <Printer /> In phiếu (không PIN)
          </Button>
          <Button onClick={() => setBulkOpen(true)} disabled={count >= cls.maxStudents} title={count >= cls.maxStudents ? `Lớp đã đủ ${cls.maxStudents} học sinh` : undefined}>
            <UserPlus /> Tạo hàng loạt
          </Button>
        </div>
      </CardHeader>
      {error ? (
        <ErrorState error={error} onRetry={reload} />
      ) : loading || !data ? (
        <div className="p-5 pt-0"><TableSkeleton rows={6} cols={6} /></div>
      ) : data.length === 0 ? (
        <EmptyState
          illustration="empty-students"
          icon={Users}
          title="Lớp chưa có học sinh"
          description="Dán danh sách tên (mỗi dòng một em) hoặc tải file CSV để tạo tài khoản và in phiếu đăng nhập."
          action={<Button onClick={() => setBulkOpen(true)}><UserPlus /> Tạo hàng loạt</Button>}
        />
      ) : (
        <Table>
          <THead>
            <TR className="hover:bg-transparent">
              <TH className="pl-5">Họ tên</TH>
              <TH>Tên đăng nhập</TH>
              <TH>Trạng thái</TH>
              <TH>Online</TH>
              <TH>Lần vào cuối</TH>
              <TH className="pr-5 text-right">Thao tác</TH>
            </TR>
          </THead>
          <TBody>
            {data.map((s) => (
              <TR key={s.studentId}>
                <TD className="pl-5 font-medium" title={s.displayName}>{truncate(s.displayName, 20)}</TD>
                <TD className="font-mono text-[13px]">{s.username}</TD>
                <TD><StudentStatusChip status={s.status} /></TD>
                <TD><OnlineChip online={s.online} /></TD>
                <TD className="text-muted">{formatRelative(s.lastSeenAt)}</TD>
                <TD className="pr-5">
                  <div className="flex justify-end gap-1">
                    <Button variant="ghost" size="sm" onClick={() => setPinTarget(s)} aria-label={`Đặt lại PIN cho ${s.displayName}`}>
                      <KeyRound /> Đặt lại PIN
                    </Button>
                    <Button variant="ghost" size="sm" onClick={() => setLockTarget(s)} aria-label={`${s.status === 'active' ? 'Khóa' : 'Mở khóa'} ${s.displayName}`}>
                      {s.status === 'active' ? <><Lock /> Khóa</> : <><Unlock /> Mở khóa</>}
                    </Button>
                  </div>
                </TD>
              </TR>
            ))}
          </TBody>
        </Table>
      )}

      <BulkCreateDialog
        open={bulkOpen}
        onOpenChange={setBulkOpen}
        classId={cls.classId}
        existingCount={count}
        maxStudents={cls.maxStudents}
        onCreated={async (accounts, names) => {
          setBulkOpen(false)
          setCreated({ accounts, names })
          await Promise.all([reload(), reloadClass()])
        }}
      />

      <Dialog
        open={Boolean(created)}
        onOpenChange={(v) => !v && setCreated(null)}
        title={`Đã tạo ${created?.accounts.length ?? 0} tài khoản`}
        description="PIN chỉ hiện một lần. In phiếu ngay; sau khi đóng hộp này chỉ có thể đặt lại PIN."
        footer={
          <>
            <Button variant="outline" onClick={() => setCreated(null)}>Đóng</Button>
            <Button onClick={() => created && printSlips(created.accounts.map((a) => ({ displayName: created.names[a.studentId] ?? a.username, username: a.username, pin: a.pin })))}>
              <Printer /> IN PHIẾU ĐĂNG NHẬP
            </Button>
          </>
        }
      >
        <Table>
          <THead><TR><TH>Họ tên</TH><TH>Tên đăng nhập</TH><TH>PIN</TH></TR></THead>
          <TBody>
            {created?.accounts.map((a) => (
              <TR key={a.studentId}>
                <TD>{created.names[a.studentId]}</TD>
                <TD className="font-mono text-[13px]">{a.username}</TD>
                <TD className="tabular font-mono font-semibold">{a.pin}</TD>
              </TR>
            ))}
          </TBody>
        </Table>
      </Dialog>

      <ConfirmDialog
        open={Boolean(pinTarget)}
        onOpenChange={(v) => { if (!v) { setPinTarget(null); pinKey.current = null } }}
        title={`Đặt lại PIN cho ${pinTarget?.displayName ?? ''}?`}
        consequence={<p>PIN cũ hết hiệu lực ngay. Em phải đăng nhập bằng PIN mới; bài đã nộp và đảo của em không bị ảnh hưởng.</p>}
        confirmLabel="Đặt lại PIN"
        pendingText="Đang đặt lại…"
        pending={pending}
        onConfirm={confirmResetPin}
      />

      <Dialog
        open={Boolean(pinResult)}
        onOpenChange={(v) => !v && setPinResult(null)}
        title="PIN mới"
        description="PIN chỉ hiện một lần. Ghi lại hoặc in phiếu cho em."
        footer={
          <>
            <Button variant="outline" onClick={() => setPinResult(null)}>Đóng</Button>
            <Button onClick={() => pinResult && printSlips([{ displayName: pinResult.student.displayName, username: pinResult.student.username, pin: pinResult.pin }])}>
              <Printer /> In phiếu
            </Button>
          </>
        }
      >
        <p className="text-sm text-muted">{pinResult?.student.displayName} · <span className="font-mono">{pinResult?.student.username}</span></p>
        <p className="tabular mt-3 font-mono text-4xl font-bold tracking-[0.3em]" aria-label="PIN mới">{pinResult?.pin}</p>
      </Dialog>

      <ConfirmDialog
        open={Boolean(lockTarget)}
        onOpenChange={(v) => !v && setLockTarget(null)}
        title={lockTarget?.status === 'active' ? `Khóa tài khoản ${lockTarget?.displayName}?` : `Mở khóa tài khoản ${lockTarget?.displayName ?? ''}?`}
        consequence={
          lockTarget?.status === 'active' ? (
            <p>Em sẽ bị đăng xuất và không vào game được cho đến khi mở khóa. Bài đã nộp và đảo vẫn được giữ nguyên.</p>
          ) : (
            <p>Em đăng nhập lại được bằng PIN hiện tại.</p>
          )
        }
        confirmLabel={lockTarget?.status === 'active' ? 'Khóa tài khoản' : 'Mở khóa'}
        pendingText="Đang lưu…"
        danger={lockTarget?.status === 'active'}
        pending={pending}
        onConfirm={confirmLock}
      />
    </Card>
  )
}

function BulkCreateDialog({ open, onOpenChange, classId, existingCount, maxStudents, onCreated }: {
  open: boolean
  onOpenChange: (v: boolean) => void
  classId: string
  existingCount: number
  maxStudents: number
  onCreated: (accounts: CreatedAccount[], names: Record<string, string>) => void | Promise<void>
}) {
  const api = useApi()
  const [text, setText] = useState('')
  const [pending, setPending] = useState(false)
  const [serverError, setServerError] = useState<string | null>(null)
  const key = useRef<{ text: string; key: string } | null>(null)
  const parsed = useMemo(() => (text.trim() ? parseStudentList(text, existingCount, maxStudents) : null), [text, existingCount, maxStudents])

  function close(v: boolean) {
    if (pending) return
    onOpenChange(v)
    if (!v) {
      setText('')
      setServerError(null)
      key.current = null
    }
  }

  async function onFile(file: File) {
    setText(await file.text())
  }

  async function submit() {
    if (!parsed || parsed.errors.length) return
    // Một ý định = một khóa; sửa danh sách thì sinh khóa mới.
    if (key.current?.text !== text) key.current = { text, key: newIdempotencyKey() }
    setPending(true)
    setServerError(null)
    try {
      const students = parsed.students.map(({ displayName, username }) => (username ? { displayName, username } : { displayName }))
      const accounts = await api.createAccounts({ classId, students, idempotencyKey: key.current.key })
      const names = Object.fromEntries(accounts.map((a, i) => [a.studentId, students[i].displayName]))
      setText('')
      key.current = null
      await onCreated(accounts, names)
    } catch (err) {
      const code = errorCode(err)
      setServerError(code === 'USERNAME_TAKEN' ? `${errorMessage(err)} (${((err as { details?: { usernames?: string[] } }).details?.usernames ?? []).join(', ')})` : errorMessage(err))
    } finally {
      setPending(false)
    }
  }

  return (
    <Dialog
      side
      open={open}
      onOpenChange={close}
      title="Tạo tài khoản hàng loạt"
      description={`Còn ${maxStudents - existingCount} chỗ trong lớp (tối đa ${maxStudents}).`}
      footer={
        <>
          <Button variant="outline" onClick={() => close(false)} disabled={pending}>Hủy</Button>
          <Button onClick={submit} disabled={!parsed || parsed.errors.length > 0} pending={pending} pendingText="Đang tạo…">
            TẠO {parsed?.students.length ? `${parsed.students.length} TÀI KHOẢN` : 'TÀI KHOẢN'}
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        <div>
          <Label htmlFor="student-list">Danh sách tên</Label>
          <Textarea
            id="student-list"
            rows={10}
            value={text}
            onChange={(e) => setText(e.target.value)}
            placeholder={'Mỗi dòng một học sinh, ví dụ:\nTrần Minh Khôi\nLê Thu Trang\n\nHoặc CSV có tiêu đề: ho_ten,ten_dang_nhap'}
          />
          <FieldHint>Dán từ Excel được (bỏ qua cột số thứ tự). Tên đăng nhập tự sinh nếu để trống.</FieldHint>
        </div>
        <label className="flex cursor-pointer items-center gap-2 text-sm text-primary hover:underline">
          <Upload className="size-4" aria-hidden />
          Chọn file CSV
          <input type="file" accept=".csv,.txt,text/csv" className="sr-only" onChange={(e) => e.target.files?.[0] && void onFile(e.target.files[0])} />
        </label>
        {serverError ? (
          <p role="alert" className="flex items-start gap-2 rounded-control bg-danger-bg px-3 py-2 text-sm text-danger">
            <AlertTriangle className="mt-0.5 size-4 shrink-0" aria-hidden /> {serverError}
          </p>
        ) : null}
        {parsed ? (
          <div className="space-y-2">
            {parsed.errors.map((e) => (
              <p key={e} role="alert" className="flex items-start gap-2 text-[13px] text-danger"><AlertTriangle className="mt-0.5 size-3.5 shrink-0" aria-hidden />{e}</p>
            ))}
            {parsed.warnings.map((w) => (
              <p key={w} className="flex items-start gap-2 text-[13px] text-warning"><AlertTriangle className="mt-0.5 size-3.5 shrink-0" aria-hidden />{w}</p>
            ))}
            <p className="text-[13px] font-medium">Xem trước ({parsed.students.length} em)</p>
            <ol className="max-h-56 list-decimal space-y-0.5 overflow-y-auto rounded-control border border-border p-3 pl-8 text-sm">
              {parsed.students.map((s) => (
                <li key={s.line}>{s.displayName}{s.username ? <span className="ml-2 font-mono text-[12px] text-muted">{s.username}</span> : null}</li>
              ))}
            </ol>
          </div>
        ) : null}
      </div>
    </Dialog>
  )
}
