import { useMemo, useState } from 'react'
import { useAsync } from '@/hooks/useAsync'
import { useNavigate } from 'react-router'
import { toast } from 'sonner'
import { useApi } from '@/api/context'
import { errorMessage } from '@/api/errors'
import type { AssignmentKind, ClassSummary, SetSummary } from '@/api/types'
import { Button } from './ui/button'
import { ConfirmDialog } from './ui/confirm-dialog'
import { Dialog } from './ui/dialog'
import { FieldError, FieldHint, Input, Label, Select } from './ui/input'
import { Skeleton } from './ui/skeleton'
import { formatDateTime, toLocalInput } from '@/lib/format'
import { cn } from '@/lib/utils'

export interface AssignDialogProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  classId?: string
  setVersionId?: string
  kind?: AssignmentKind
  onAssigned?: () => void
}

function defaultDue(): string {
  const d = new Date()
  d.setDate(d.getDate() + 7)
  d.setHours(23, 59, 0, 0)
  return toLocalInput(d)
}

/** WEB-ASSIGN: chọn bộ đề (phiên bản) → lớp → loại → hạn chót/thời lượng → xác nhận. */
export function AssignDialog(props: AssignDialogProps) {
  // Mỗi lần mở là một form mới (state khởi tạo lại).
  return props.open ? <AssignFlow {...props} /> : null
}

function AssignFlow({ onOpenChange, classId: presetClass, setVersionId: presetVersion, kind: presetKind = 'practice', onAssigned }: AssignDialogProps) {
  const api = useApi()
  const navigate = useNavigate()
  const loaded = useAsync(() => Promise.all([api.getMyClasses(), api.getSets()]), [api])
  const classes: ClassSummary[] | undefined = loaded.data?.[0]
  const sets: SetSummary[] | undefined = loaded.data?.[1]
  const loadError = loaded.error ? errorMessage(loaded.error) : null
  const [pickedClass, setClassId] = useState('')
  const [pickedVersion, setVersionId] = useState('')
  const [kind, setKind] = useState<AssignmentKind>(presetKind)
  const [title, setTitle] = useState('')
  const [titleTouched, setTitleTouched] = useState(false)
  const [due, setDue] = useState(defaultDue)
  const [duration, setDuration] = useState('30')
  const [confirm, setConfirm] = useState(false)
  const [pending, setPending] = useState(false)
  const [touched, setTouched] = useState(false)
  const [openedAt] = useState(() => Date.now())
  const classId = pickedClass || presetClass || classes?.[0]?.classId || ''
  const versionId = pickedVersion || presetVersion || sets?.flatMap((x) => x.versions.slice(-1))[0]?.setVersionId || ''

  const versions = useMemo(
    () => (sets ?? []).flatMap((s) => s.versions.map((v) => ({ ...v, setTitle: s.title, code: s.code }))),
    [sets],
  )
  const version = versions.find((v) => v.setVersionId === versionId)
  const cls = classes?.find((c) => c.classId === classId)
  const autoTitle = version ? (kind === 'contest' ? `Contest ${version.setTitle}` : version.setTitle) : ''
  const effectiveTitle = titleTouched ? title : autoTitle

  const dueDate = due ? new Date(due) : null
  const errors = {
    classId: !classId ? 'Chọn lớp.' : null,
    versionId: !versionId ? 'Chọn bộ đề.' : null,
    title: !effectiveTitle.trim() ? 'Nhập tên bài giao.' : [...effectiveTitle.trim()].length > 60 ? 'Tối đa 60 ký tự.' : null,
    due: kind === 'practice' && dueDate && (Number.isNaN(dueDate.getTime()) || dueDate.getTime() <= openedAt) ? 'Hạn chót phải ở tương lai.' : null,
    duration: kind === 'contest' && !(/^\d+$/.test(duration) && Number(duration) >= 5 && Number(duration) <= 180) ? 'Thời lượng từ 5 đến 180 phút.' : null,
  }
  const hasError = Object.values(errors).some(Boolean)
  const show = (k: keyof typeof errors) => (touched ? errors[k] : null)

  async function submit() {
    setPending(true)
    try {
      const res = await api.createAssignment({
        classId,
        setVersionId: versionId,
        kind,
        title: effectiveTitle.trim(),
        ...(kind === 'practice' && dueDate ? { dueAt: dueDate.toISOString() } : {}),
        ...(kind === 'contest' ? { contestDurationMinutes: Number(duration) } : {}),
      })
      toast.success(kind === 'contest' ? 'Đã tạo contest (Nháp). Mở contest khi cả lớp sẵn sàng.' : `Đã giao “${effectiveTitle.trim()}” cho ${cls?.name ?? 'lớp'}.`)
      setConfirm(false)
      onOpenChange(false)
      onAssigned?.()
      navigate(res.contestId ? `/classes/${classId}/contests/${res.contestId}` : `/classes/${classId}/assignments`)
    } catch (err) {
      toast.error(errorMessage(err))
    } finally {
      setPending(false)
    }
  }

  return (
    <>
      <Dialog
        side
        open={!confirm}
        onOpenChange={(v) => !pending && onOpenChange(v)}
        title={kind === 'contest' ? 'Tạo contest' : 'Giao bộ đề'}
        description="Bài giao đóng băng phiên bản bộ đề đã chọn."
        footer={
          <>
            <Button variant="outline" onClick={() => onOpenChange(false)}>Hủy</Button>
            <Button
              onClick={() => {
                setTouched(true)
                if (!hasError) setConfirm(true)
              }}
              disabled={!classes || !sets}
            >
              {kind === 'contest' ? 'TẠO CONTEST' : 'GIAO BỘ ĐỀ'}
            </Button>
          </>
        }
      >
        {loadError ? (
          <p role="alert" className="text-sm text-danger">{loadError}</p>
        ) : !classes || !sets ? (
          <div className="space-y-3" role="status" aria-label="Đang tải"><Skeleton className="h-10" /><Skeleton className="h-10" /><Skeleton className="h-10" /></div>
        ) : (
          <div className="space-y-4">
            <fieldset>
              <legend className="mb-1.5 text-[13px] font-medium">Loại</legend>
              <div className="grid grid-cols-2 gap-2">
                {(['practice', 'contest'] as const).map((k) => (
                  <label key={k} className={cn('flex cursor-pointer items-center gap-2 rounded-control border border-border px-3 py-2 text-sm', kind === k && 'border-primary bg-accent text-accent-fg')}>
                    <input type="radio" name="kind" value={k} checked={kind === k} onChange={() => setKind(k)} className="accent-[var(--dtt-primary)]" />
                    {k === 'practice' ? 'Luyện tập (có hạn chót)' : 'Contest (tính giờ)'}
                  </label>
                ))}
              </div>
            </fieldset>
            <div>
              <Label htmlFor="assign-set">Bộ đề</Label>
              <Select id="assign-set" value={versionId} onChange={(e) => setVersionId(e.target.value)} aria-invalid={Boolean(show('versionId'))}>
                <option value="">— Chọn bộ đề —</option>
                {versions.map((v) => (
                  <option key={v.setVersionId} value={v.setVersionId}>
                    {v.setTitle} · v{v.versionNo} · {v.requirementCount} yêu cầu
                  </option>
                ))}
              </Select>
              <FieldError>{show('versionId')}</FieldError>
            </div>
            <div>
              <Label htmlFor="assign-class">Lớp</Label>
              <Select id="assign-class" value={classId} onChange={(e) => setClassId(e.target.value)} aria-invalid={Boolean(show('classId'))}>
                <option value="">— Chọn lớp —</option>
                {classes.map((c) => <option key={c.classId} value={c.classId}>{c.name} ({c.studentCount} học sinh)</option>)}
              </Select>
              <FieldError>{show('classId')}</FieldError>
            </div>
            <div>
              <Label htmlFor="assign-title">Tên hiển thị cho học sinh</Label>
              <Input id="assign-title" value={effectiveTitle} onChange={(e) => { setTitleTouched(true); setTitle(e.target.value) }} aria-invalid={Boolean(show('title'))} />
              <FieldError>{show('title')}</FieldError>
            </div>
            {kind === 'practice' ? (
              <div>
                <Label htmlFor="assign-due">Hạn chót</Label>
                <Input id="assign-due" type="datetime-local" value={due} onChange={(e) => setDue(e.target.value)} aria-invalid={Boolean(show('due'))} />
                <FieldError>{show('due')}</FieldError>
                <FieldHint>Để trống nếu không có hạn chót. Giờ theo máy của thầy cô.</FieldHint>
              </div>
            ) : (
              <div>
                <Label htmlFor="assign-duration">Thời lượng (phút)</Label>
                <Input id="assign-duration" type="number" min={5} max={180} inputMode="numeric" value={duration} onChange={(e) => setDuration(e.target.value)} aria-invalid={Boolean(show('duration'))} />
                <FieldError>{show('duration')}</FieldError>
                <FieldHint>Contest tạo ở trạng thái Nháp; bấm Mở trên lớp để bắt đầu tính giờ.</FieldHint>
              </div>
            )}
          </div>
        )}
      </Dialog>
      <ConfirmDialog
        open={confirm}
        onOpenChange={setConfirm}
        title={kind === 'contest' ? 'Tạo contest?' : 'Giao bộ đề?'}
        consequence={
          <>
            <p>
              <strong className="text-text">{effectiveTitle}</strong> — {version?.setTitle} phiên bản {version?.versionNo} cho <strong className="text-text">{cls?.name}</strong> ({cls?.studentCount} học sinh).
            </p>
            <p>Phiên bản bộ đề được đóng băng: nhập phiên bản mới sau này không đổi bài đã giao.</p>
            {kind === 'practice' ? (
              <p>Học sinh thấy nhiệm vụ ngay. Hạn chót: {dueDate ? formatDateTime(dueDate.toISOString()) : 'không có'}.</p>
            ) : (
              <p>Contest {duration} phút, chưa mở cho đến khi thầy cô bấm Mở.</p>
            )}
          </>
        }
        confirmLabel={kind === 'contest' ? 'Tạo contest' : 'Giao ngay'}
        pendingText="Đang giao…"
        pending={pending}
        onConfirm={submit}
      />
    </>
  )
}
