import { useSearchParams } from 'react-router'
import { BarChart3, Download, Medal } from 'lucide-react'
import { useApi } from '@/api/context'
import type { AssignmentReport, AssignmentSummary, ContestBoard, RewardRow } from '@/api/types'
import { useAsync } from '@/hooks/useAsync'
import { useClassOutlet } from './ClassLayout'
import { boardRows } from './ContestPage'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Label, Select } from '@/components/ui/input'
import { Skeleton, TableSkeleton } from '@/components/ui/skeleton'
import { Table, TBody, TD, TH, THead, TR } from '@/components/ui/table'
import { EmptyState, ErrorState } from '@/components/states'
import { OUTCOME_META, OutcomeCell } from '@/components/status'
import { downloadCsv, downloadXlsx, fileSlug, type Cell } from '@/lib/export'
import { truncate } from '@/lib/format'

const MEDAL_LABEL = { gold: 'Vàng', silver: 'Bạc', bronze: 'Đồng' } as const

export function matrixRows(report: AssignmentReport): Cell[][] {
  const titles = new Map(report.requirements.map((r) => [r.code, r.title]))
  return [
    ['Học sinh', 'Lượt làm', 'Đạt phần học', 'Thắng trận', ...report.requirements.map((r) => `${r.code} — ${titles.get(r.code)}`)],
    ...report.students.map((s) => [
      s.displayName,
      s.attempts,
      s.attempts ? (s.learningPassed ? 'Đạt' : 'Chưa đạt') : 'Chưa làm',
      s.attempts ? (s.combatWon ? 'Thắng' : 'Thua') : '',
      ...report.requirements.map((r) => OUTCOME_META[s.requirements.find((x) => x.code === r.code)?.outcome ?? 'notAttempted'].label),
    ]),
  ]
}

export function hardestRows(report: AssignmentReport): Cell[][] {
  return [
    ['Mã yêu cầu', 'Yêu cầu', 'Đạt ngay (%)', 'Đạt sau sửa (%)', 'Chưa đạt (%)', 'Chưa làm (em)'],
    ...hardest(report).map((r) => [r.code, r.title, r.firstTryPct, r.afterRetryPct, r.notMetPct, r.notAttemptedCount]),
  ]
}

export function rewardRows(rows: RewardRow[]): Cell[][] {
  return [
    ['Học sinh', 'Vật liệu đã nhận', 'Huy hiệu'],
    ...rows.map((r) => [r.displayName, r.materials, r.badges.map((b) => `${MEDAL_LABEL[b.medal]} — hạng ${b.rank} ${b.contestTitle}`).join('; ')]),
  ]
}

function hardest(report: AssignmentReport) {
  return [...report.requirements].sort((a, b) => b.notMetPct - a.notMetPct || a.firstTryPct - b.firstTryPct)
}

function ExportButtons({ rows, base, disabled }: { rows: () => Cell[][]; base: string; disabled?: boolean }) {
  return (
    <div className="flex gap-2">
      <Button variant="outline" size="sm" disabled={disabled} onClick={() => downloadCsv(rows(), base)}><Download /> Xuất CSV</Button>
      <Button variant="outline" size="sm" disabled={disabled} onClick={() => downloadXlsx(rows(), base)}><Download /> Excel</Button>
    </div>
  )
}

export function ReportsPage() {
  const api = useApi()
  const { cls } = useClassOutlet()
  const [params, setParams] = useSearchParams()
  const assignments = useAsync(() => api.getAssignments(cls.classId), [api, cls.classId])
  const list = assignments.data ?? []
  const selectedId = params.get('assignment') ?? list.find((a) => a.startedCount > 0)?.assignmentId ?? list[0]?.assignmentId ?? ''
  const selected: AssignmentSummary | undefined = list.find((a) => a.assignmentId === selectedId)

  const report = useAsync(async () => {
    if (!selected) return null
    const [r, board] = await Promise.all([
      api.reportAssignment({ assignmentId: selected.assignmentId }),
      selected.contestId ? api.getContestBoard(selected.contestId) : Promise.resolve<ContestBoard | null>(null),
    ])
    return { report: r, board }
  }, [api, selected?.assignmentId])
  const rewards = useAsync(() => api.getRewards(cls.classId), [api, cls.classId])

  if (assignments.error) return <Card><ErrorState error={assignments.error} onRetry={assignments.reload} /></Card>
  if (assignments.loading) return <div role="status" aria-label="Đang tải" className="space-y-4"><Skeleton className="h-10 w-80" /><Skeleton className="h-72 rounded-card" /></div>
  if (!list.length) {
    return <Card><EmptyState illustration="empty-report" icon={BarChart3} title="Chưa có báo cáo" description="Giao bộ đề cho lớp; báo cáo hiện khi học sinh bắt đầu làm." /></Card>
  }

  const data = report.data
  const anyAttempt = data?.report.students.some((s) => s.attempts > 0)
  const base = `${fileSlug(cls.name)}-${fileSlug(selected?.title ?? 'bao-cao')}`

  return (
    <div className="space-y-6">
      <div className="max-w-md">
        <Label htmlFor="report-assignment">Bài giao</Label>
        <Select id="report-assignment" value={selectedId} onChange={(e) => setParams({ assignment: e.target.value }, { replace: true })}>
          {list.map((a) => (
            <option key={a.assignmentId} value={a.assignmentId}>{a.title} ({a.kind === 'contest' ? 'contest' : 'luyện tập'})</option>
          ))}
        </Select>
      </div>

      {report.error ? (
        <Card><ErrorState error={report.error} onRetry={report.reload} /></Card>
      ) : report.loading || !data ? (
        <Card className="p-5"><TableSkeleton rows={8} cols={8} /></Card>
      ) : !anyAttempt ? (
        <Card><EmptyState illustration="empty-report" icon={BarChart3} title="Chưa có lượt làm" description="Báo cáo sẽ hiện khi có học sinh làm bài này." /></Card>
      ) : (
        <>
          <Card>
            <CardHeader>
              <div>
                <CardTitle>Ma trận học sinh × yêu cầu</CardTitle>
                <CardDescription>
                  {Object.values(OUTCOME_META).map((m) => `${m.symbol} ${m.label}`).join(' · ')}
                </CardDescription>
              </div>
              <ExportButtons rows={() => matrixRows(data.report)} base={`ma-tran-${base}`} />
            </CardHeader>
            <Table className="min-w-max" aria-label="Ma trận học sinh × yêu cầu">
              <THead>
                <TR className="hover:bg-transparent">
                  <TH className="sticky left-0 bg-surface pl-5">Học sinh</TH>
                  <TH className="text-right">Lượt</TH>
                  <TH>Phần học</TH>
                  {data.report.requirements.map((r) => (
                    <TH key={r.code} className="text-center" title={r.title}>
                      <span className="block font-mono text-[12px]">{r.code}</span>
                      <span className="block max-w-[96px] truncate text-[12px] font-normal">{r.title}</span>
                    </TH>
                  ))}
                </TR>
              </THead>
              <TBody>
                {data.report.students.map((s) => (
                  <TR key={s.studentId}>
                    <TD className="sticky left-0 bg-surface pl-5 font-medium" title={s.displayName}>{truncate(s.displayName, 20)}</TD>
                    <TD className="tabular text-right">{s.attempts}</TD>
                    <TD className="text-[13px]">{s.attempts ? (s.learningPassed ? 'Đạt' : 'Chưa đạt') : '—'}</TD>
                    {data.report.requirements.map((r) => (
                      <TD key={r.code} className="text-center">
                        <OutcomeCell outcome={s.requirements.find((x) => x.code === r.code)?.outcome ?? 'notAttempted'} requirementTitle={r.title} />
                      </TD>
                    ))}
                  </TR>
                ))}
              </TBody>
            </Table>
          </Card>

          <div className="grid gap-6 xl:grid-cols-2">
            <Card>
              <CardHeader>
                <div>
                  <CardTitle>Yêu cầu hay sai nhất</CardTitle>
                  <CardDescription>Tỉ lệ tính trên số em đã làm từng yêu cầu. Có {data.report.notAttemptedCount} em chưa bắt đầu bài.</CardDescription>
                </div>
                <ExportButtons rows={() => hardestRows(data.report)} base={`yeu-cau-hay-sai-${base}`} />
              </CardHeader>
              <CardContent>
                <ol className="space-y-3">
                  {hardest(data.report).slice(0, 5).map((r) => (
                    <li key={r.code}>
                      <div className="flex items-baseline justify-between gap-3 text-sm">
                        <span className="font-medium">{r.title} <span className="font-mono text-[12px] text-muted">{r.code}</span></span>
                        <span className="tabular text-[13px] text-danger">{r.notMetPct}% chưa đạt · {r.notAttemptedCount} chưa làm</span>
                      </div>
                      <div className="mt-1 flex h-2.5 overflow-hidden rounded-full bg-bg" aria-label={`${r.firstTryPct}% đạt ngay, ${r.afterRetryPct}% đạt sau sửa, ${r.notMetPct}% chưa đạt`} role="img">
                        <div className="bg-success" style={{ width: `${r.firstTryPct}%` }} />
                        <div className="bg-warning" style={{ width: `${r.afterRetryPct}%` }} />
                        <div className="bg-danger" style={{ width: `${r.notMetPct}%` }} />
                      </div>
                    </li>
                  ))}
                </ol>
              </CardContent>
            </Card>

            <Card>
              <CardHeader>
                <div>
                  <CardTitle>Bảng contest</CardTitle>
                  <CardDescription>{data.board ? 'Xếp hạng contest của bài này.' : 'Bài luyện tập không có bảng contest.'}</CardDescription>
                </div>
                {data.board ? <ExportButtons rows={() => boardRows(data.board as ContestBoard)} base={`bang-contest-${base}`} disabled={!data.board.rows.length} /> : null}
              </CardHeader>
              <CardContent>
                {data.board && data.board.rows.length ? (
                  <Table>
                    <THead><TR className="hover:bg-transparent"><TH>Hạng</TH><TH>Học sinh</TH><TH className="text-right">Điểm</TH><TH>Huy hiệu</TH></TR></THead>
                    <TBody>
                      {data.board.rows.slice(0, 10).map((r) => (
                        <TR key={r.studentId}>
                          <TD className="tabular">{r.rank}</TD>
                          <TD>{r.displayName}</TD>
                          <TD className="tabular text-right">{r.score}</TD>
                          <TD>{r.badge ? MEDAL_LABEL[r.badge] : '—'}</TD>
                        </TR>
                      ))}
                    </TBody>
                  </Table>
                ) : (
                  <p className="py-6 text-center text-sm text-muted">Không có dữ liệu contest.</p>
                )}
              </CardContent>
            </Card>
          </div>
        </>
      )}

      <Card>
        <CardHeader>
          <div>
            <CardTitle>Thưởng đã phát</CardTitle>
            <CardDescription>Vật liệu và huy hiệu theo học sinh, cả lớp (do server phát).</CardDescription>
          </div>
          <ExportButtons rows={() => rewardRows(rewards.data ?? [])} base={`thuong-${fileSlug(cls.name)}`} disabled={!rewards.data?.length} />
        </CardHeader>
        {rewards.error ? (
          <ErrorState error={rewards.error} onRetry={rewards.reload} />
        ) : rewards.loading || !rewards.data ? (
          <div className="p-5 pt-0"><TableSkeleton rows={4} cols={3} /></div>
        ) : (
          <Table>
            <THead><TR className="hover:bg-transparent"><TH className="pl-5">Học sinh</TH><TH className="text-right">Vật liệu</TH><TH className="pr-5">Huy hiệu</TH></TR></THead>
            <TBody>
              {rewards.data.map((r) => (
                <TR key={r.studentId}>
                  <TD className="pl-5 font-medium">{r.displayName}</TD>
                  <TD className="tabular text-right">{r.materials} vật liệu</TD>
                  <TD className="pr-5">
                    {r.badges.length ? (
                      <span className="flex flex-wrap gap-2">
                        {r.badges.map((b) => (
                          <span key={b.contestTitle} className="inline-flex items-center gap-1 text-[13px]" title={b.contestTitle}><Medal className="size-4 text-primary" aria-hidden /> {MEDAL_LABEL[b.medal]} · hạng {b.rank}</span>
                        ))}
                      </span>
                    ) : <span className="text-muted">—</span>}
                  </TD>
                </TR>
              ))}
            </TBody>
          </Table>
        )}
      </Card>
    </div>
  )
}
