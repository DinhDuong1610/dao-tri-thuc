import { CheckCircle2, CircleDot, Clock, Lock, MinusCircle, RotateCcw, Trophy, Unlock, XCircle, FileEdit, CalendarClock } from 'lucide-react'
import { Badge } from './ui/badge'
import type { ContestState, RequirementOutcome, StudentStatus } from '@/api/types'

export function StudentStatusChip({ status }: { status: StudentStatus }) {
  return status === 'active' ? (
    <Badge tone="success" icon={<Unlock />}>Đang hoạt động</Badge>
  ) : (
    <Badge tone="danger" icon={<Lock />}>Đã khóa</Badge>
  )
}

export function OnlineChip({ online }: { online: boolean }) {
  return online ? (
    <Badge tone="success" icon={<CircleDot />}>Trực tuyến</Badge>
  ) : (
    <Badge tone="neutral" icon={<MinusCircle />}>Ngoại tuyến</Badge>
  )
}

export const CONTEST_STATE_LABEL: Record<ContestState, string> = {
  draft: 'Nháp',
  scheduled: 'Theo lịch',
  open: 'Đang mở',
  closed: 'Đã đóng',
  finalized: 'Đã chốt',
}

export function ContestStateChip({ state }: { state: ContestState }) {
  switch (state) {
    case 'draft':
      return <Badge tone="neutral" icon={<FileEdit />}>{CONTEST_STATE_LABEL.draft}</Badge>
    case 'scheduled':
      return <Badge tone="info" icon={<CalendarClock />}>{CONTEST_STATE_LABEL.scheduled}</Badge>
    case 'open':
      return <Badge tone="success" icon={<Clock />}>{CONTEST_STATE_LABEL.open}</Badge>
    case 'closed':
      return <Badge tone="warning" icon={<Lock />}>{CONTEST_STATE_LABEL.closed}</Badge>
    case 'finalized':
      return <Badge tone="primary" icon={<Trophy />}>{CONTEST_STATE_LABEL.finalized}</Badge>
  }
}

export const OUTCOME_META: Record<RequirementOutcome, { symbol: string; short: string; label: string; tone: string }> = {
  firstTry: { symbol: '✓', short: 'Đạt', label: 'Đạt ngay', tone: 'bg-success-bg text-success' },
  afterRetry: { symbol: '↻', short: 'Sau sửa', label: 'Đạt sau sửa', tone: 'bg-warning-bg text-warning' },
  notMet: { symbol: '✕', short: 'Chưa', label: 'Chưa đạt', tone: 'bg-danger-bg text-danger' },
  notAttempted: { symbol: '—', short: 'Chưa làm', label: 'Chưa làm', tone: 'bg-bg text-muted' },
}

const OUTCOME_ICON = { firstTry: CheckCircle2, afterRetry: RotateCcw, notMet: XCircle, notAttempted: MinusCircle }

/** Ô ma trận báo cáo: icon + chữ viết tắt + tooltip (UI_STYLE_GUIDE §8). */
export function OutcomeCell({ outcome, requirementTitle }: { outcome: RequirementOutcome; requirementTitle: string }) {
  const meta = OUTCOME_META[outcome]
  const Icon = OUTCOME_ICON[outcome]
  return (
    <span title={`${requirementTitle}: ${meta.label}`} className={`inline-flex min-w-[76px] items-center justify-center gap-1 rounded-full px-2 py-0.5 text-[12px] font-medium ${meta.tone}`}>
      <Icon className="size-3.5" aria-hidden />
      {meta.short}
    </span>
  )
}
