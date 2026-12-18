import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { toast } from 'sonner'
import { ArrowLeft, BarChart3, Download, Medal, Play, Square, Trophy, Users } from 'lucide-react'
import { useApi } from '@/api/context'
import { errorCode, errorMessage } from '@/api/errors'
import type { ContestBoard, ContestDetail } from '@/api/types'
import { useAsync, useInterval } from '@/hooks/useAsync'
import { useClassOutlet } from './ClassLayout'
import { Button, buttonVariants } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { ConfirmDialog } from '@/components/ui/confirm-dialog'
import { Progress } from '@/components/ui/progress'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TBody, TD, TH, THead, TR } from '@/components/ui/table'
import { EmptyState, ErrorState } from '@/components/states'
import { ContestStateChip } from '@/components/status'
import { formatCountdown, formatDateTime } from '@/lib/format'
import { downloadCsv, downloadXlsx, fileSlug, type Cell } from '@/lib/export'

export const POLL_MS = 4000

const MEDAL_LABEL = { gold: 'Vàng', silver: 'Bạc', bronze: 'Đồng' } as const
const MEDAL_TONE = { gold: 'text-amber-500', silver: 'text-slate-400', bronze: 'text-orange-700' } as const

export function boardRows(board: ContestBoard): Cell[][] {
  return [
    ['Hạng', 'Học sinh', 'Đảo', 'Điểm', 'Huy hiệu'],
    ...board.rows.map((r) => [r.rank, r.displayName, r.islandName, r.score, r.badge ? MEDAL_LABEL[r.badge] : '']),
  ]
}

export function ContestPage() {
  const { contestId = '' } = useParams()
  const { cls } = useClassOutlet()
  const api = useApi()
  const { data, error, loading, reload } = useAsync(async () => {
    const [detail, board] = await Promise.all([api.getContest(contestId), api.getContestBoard(contestId)])
    // Lệch giữa đồng hồ server và máy: client chỉ nội suy hiển thị (UX_SPEC §4.1).
    return { detail, board, offset: new Date(detail.serverTime).getTime() - Date.now() }
  }, [api, contestId])
  const [nowMs, setNowMs] = useState(() => Date.now())
  const [confirm, setConfirm] = useState<'open' | 'close' | null>(null)
  const [pending, setPending] = useState(false)

  const detail: ContestDetail | undefined = data?.detail
  const isOpen = detail?.state === 'open'
  const remaining = detail?.closesAt ? new Date(detail.closesAt).getTime() - (nowMs + (data?.offset ?? 0)) : 0

  useInterval(() => void reload(), POLL_MS, isOpen)
  useInterval(() => {
    setNowMs(Date.now())
    if (isOpen && remaining <= 0) void reload()
  }, 1000, isOpen)

  async function act(kind: 'open' | 'close') {
    setPending(true)
    try {
      if (kind === 'open') await api.openContest({ contestId })
      else await api.closeContest({ contestId })
      toast.success(kind === 'open' ? 'Contest đã mở. Đồng hồ bắt đầu chạy.' : 'Contest đã đóng và chốt kết quả. Thưởng hạng đã phát.')
      setConfirm(null)
    } catch (err) {
      toast.error(errorMessage(err))
      if (errorCode(err) === 'INVALID_STATE') setConfirm(null)
    } finally {
      setPending(false)
      await reload()
    }
  }

  if (error) return <Card><ErrorState error={error} onRetry={reload} /></Card>
  if (loading || !data || !detail) {
    return (
      <div className="space-y-4" role="status" aria-label="Đang tải">
        <Skeleton className="h-32 rounded-card" />
        <Skeleton className="h-64 rounded-card" />
      </div>
    )
  }
  const { board } = data
  const notStarted = Math.max(0, detail.studentCount - detail.inProgressCount - detail.submittedCount)
  const done = detail.state === 'closed' || detail.state === 'finalized'
  const base = `contest-${fileSlug(detail.title)}`

  return (
    <div className="space-y-6">
      <Link to=".." relative="path" className="inline-flex items-center gap-1 text-sm text-muted hover:text-primary">
        <ArrowLeft className="size-4" aria-hidden /> Tất cả contest
      </Link>
      <Card>
        <div className="flex flex-wrap items-center justify-between gap-6 p-5">
          <div>
            <div className="flex items-center gap-3">
              <h2 className="text-xl font-semibold">{detail.title}</h2>
              <ContestStateChip state={detail.state} />
            </div>
            <p className="mt-1 text-sm text-muted">
              {detail.durationMinutes} phút · Mở lúc {formatDateTime(detail.openedAt)} · {done ? `Đóng lúc ${formatDateTime(detail.closedAt)}` : `Đóng dự kiến ${formatDateTime(detail.closesAt)}`}
            </p>
          </div>
          <div className="flex items-center gap-6">
            <div className="text-right" aria-live="polite">
              <p className="text-[13px] text-muted">{isOpen ? 'Còn lại (giờ server)' : done ? 'Đã kết thúc' : 'Chưa mở'}</p>
              <p className="tabular font-mono text-4xl font-bold" data-testid="contest-clock">
                {isOpen ? formatCountdown(remaining) : done ? '00:00' : formatCountdown(detail.durationMinutes * 60_000)}
              </p>
            </div>
            {detail.state === 'draft' || detail.state === 'scheduled' ? (
              <Button size="lg" onClick={() => setConfirm('open')}><Play /> MỞ CONTEST</Button>
            ) : isOpen ? (
              <Button size="lg" variant="danger" onClick={() => setConfirm('close')}><Square /> ĐÓNG CONTEST</Button>
            ) : (
              <Link to={`../../reports?assignment=${detail.assignmentId}`} relative="path" className={buttonVariants({ variant: 'outline', size: 'lg' })}><BarChart3 className="size-4" /> Xem báo cáo</Link>
            )}
          </div>
        </div>
      </Card>

      <div className="grid gap-4 sm:grid-cols-3">
        {[
          { label: 'Chưa vào', value: notStarted, bg: 'bg-stat-1' },
          { label: 'Đang làm', value: detail.inProgressCount, bg: 'bg-stat-3' },
          { label: 'Đã nộp', value: detail.submittedCount, bg: 'bg-stat-2' },
        ].map((s) => (
          <Card key={s.label} className={`${s.bg} border-transparent p-5`}>
            <p className="text-[13px] font-medium text-muted">{s.label}</p>
            <p className="tabular mt-1 text-3xl font-bold" data-testid={`stat-${s.label}`}>{s.value}<span className="text-base font-medium text-muted">/{detail.studentCount}</span></p>
          </Card>
        ))}
      </div>
      <Progress value={(100 * detail.submittedCount) / Math.max(1, detail.studentCount)} label="Tỉ lệ đã nộp" />
      {isOpen ? <p className="text-[13px] text-muted">Tự cập nhật mỗi {POLL_MS / 1000} giây.</p> : null}

      <Card>
        <CardHeader>
          <div>
            <CardTitle>Bảng contest</CardTitle>
            <CardDescription>{detail.state === 'finalized' ? 'Kết quả đã chốt, huy hiệu đã phát.' : isOpen ? 'Điểm tạm tính, chỉ chốt khi contest đóng.' : 'Chưa có lượt làm.'}</CardDescription>
          </div>
          <div className="flex gap-2">
            <Button variant="outline" size="sm" disabled={!board.rows.length} onClick={() => downloadCsv(boardRows(board), base)}><Download /> CSV</Button>
            <Button variant="outline" size="sm" disabled={!board.rows.length} onClick={() => downloadXlsx(boardRows(board), base)}><Download /> Excel</Button>
          </div>
        </CardHeader>
        <CardContent>
          {board.rows.length === 0 ? (
            <EmptyState illustration="empty-contest" icon={Users} title="Chưa có học sinh nào vào contest" description={detail.state === 'draft' || detail.state === 'scheduled' ? 'Bấm Mở contest khi cả lớp đã sẵn sàng.' : 'Bảng sẽ cập nhật khi các em bắt đầu làm.'} />
          ) : (
            <Table>
              <THead><TR className="hover:bg-transparent"><TH>Hạng</TH><TH>Học sinh</TH><TH>Đảo</TH><TH className="text-right">Điểm</TH><TH>Huy hiệu</TH></TR></THead>
              <TBody>
                {board.rows.map((r) => (
                  <TR key={r.studentId}>
                    <TD className="tabular font-semibold">{r.rank}</TD>
                    <TD className="font-medium">{r.displayName}</TD>
                    <TD className="text-muted">{r.islandName}</TD>
                    <TD className="tabular text-right">{r.score}</TD>
                    <TD>{r.badge ? <span className="inline-flex items-center gap-1 text-[13px]"><Medal className={`size-4 ${MEDAL_TONE[r.badge]}`} aria-hidden /> {MEDAL_LABEL[r.badge]}</span> : '—'}</TD>
                  </TR>
                ))}
              </TBody>
            </Table>
          )}
        </CardContent>
      </Card>

      <ConfirmDialog
        open={confirm === 'open'}
        onOpenChange={(v) => !v && setConfirm(null)}
        title="Mở contest?"
        consequence={
          <>
            <p>{cls.studentCount} học sinh của {cls.name} sẽ thấy contest và vào làm ngay.</p>
            <p>Đồng hồ {detail.durationMinutes} phút bắt đầu chạy trên server và <strong className="text-text">không tạm dừng được</strong>. Hết giờ server tự đóng và chốt.</p>
          </>
        }
        confirmLabel="Mở contest"
        pendingText="Đang mở…"
        pending={pending}
        onConfirm={() => void act('open')}
      />
      <ConfirmDialog
        open={confirm === 'close'}
        onOpenChange={(v) => !v && setConfirm(null)}
        title="Đóng contest ngay?"
        danger
        consequence={
          <>
            <p>Còn {formatCountdown(remaining)}. {detail.inProgressCount} em đang làm sẽ dừng; kết quả giữ đến câu cuối cùng các em đã nộp.</p>
            <p>Kết quả được <strong className="text-text">chốt ngay</strong> và phát thưởng hạng. Không mở lại được.</p>
          </>
        }
        confirmLabel="Đóng contest"
        pendingText="Đang đóng…"
        pending={pending}
        onConfirm={() => void act('close')}
      >
        <p className="mt-3 flex items-center gap-2 text-[13px] text-muted"><Trophy className="size-4" aria-hidden /> Huy hiệu Vàng/Bạc/Đồng cho 3 hạng đầu.</p>
      </ConfirmDialog>
    </div>
  )
}
