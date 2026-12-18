import { useState } from 'react'
import { Link } from 'react-router'
import { BarChart3, ClipboardList, Send, Timer, Trophy } from 'lucide-react'
import { useApi } from '@/api/context'
import { useAsync } from '@/hooks/useAsync'
import { useClassOutlet } from './ClassLayout'
import { AssignDialog } from '@/components/AssignDialog'
import { Button, buttonVariants } from '@/components/ui/button'
import { Card, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Badge } from '@/components/ui/badge'
import { Progress } from '@/components/ui/progress'
import { Table, TBody, TD, TH, THead, TR } from '@/components/ui/table'
import { TableSkeleton } from '@/components/ui/skeleton'
import { EmptyState, ErrorState } from '@/components/states'
import { formatDateTime, truncate } from '@/lib/format'

export function AssignmentsPage() {
  const api = useApi()
  const { cls } = useClassOutlet()
  const { data, error, loading, reload } = useAsync(() => api.getAssignments(cls.classId), [api, cls.classId])
  const [open, setOpen] = useState(false)

  return (
    <Card>
      <CardHeader>
        <div>
          <CardTitle>Bộ đề đã giao</CardTitle>
          <CardDescription>Tiến độ = số em đã làm ít nhất một lượt; “Đạt” theo ngưỡng của bộ đề.</CardDescription>
        </div>
        <Button onClick={() => setOpen(true)}><Send /> Giao bộ đề</Button>
      </CardHeader>
      {error ? (
        <ErrorState error={error} onRetry={reload} />
      ) : loading || !data ? (
        <div className="p-5 pt-0"><TableSkeleton rows={3} cols={5} /></div>
      ) : data.length === 0 ? (
        <EmptyState illustration="empty-sets" icon={ClipboardList} title="Chưa giao bộ đề nào" description="Chọn một bộ đề trong kho và đặt hạn chót cho lớp." action={<Button onClick={() => setOpen(true)}><Send /> Giao bộ đề</Button>} />
      ) : (
        <Table>
          <THead>
            <TR className="hover:bg-transparent">
              <TH className="pl-5">Bài giao</TH>
              <TH>Loại</TH>
              <TH>Bộ đề</TH>
              <TH>Hạn chót</TH>
              <TH className="w-56">Tiến độ</TH>
              <TH className="pr-5 text-right">Xem</TH>
            </TR>
          </THead>
          <TBody>
            {data.map((a) => (
              <TR key={a.assignmentId}>
                <TD className="pl-5 font-medium" title={a.title}>{truncate(a.title, 32)}</TD>
                <TD>{a.kind === 'contest' ? <Badge tone="primary" icon={<Trophy />}>Contest</Badge> : <Badge tone="info" icon={<Timer />}>Luyện tập</Badge>}</TD>
                <TD className="text-muted">{a.setTitle} · v{a.versionNo}</TD>
                <TD>{a.kind === 'contest' ? '—' : formatDateTime(a.dueAt)}</TD>
                <TD>
                  <div className="flex items-center gap-2">
                    <Progress value={(100 * a.startedCount) / Math.max(1, a.studentCount)} label={`Tiến độ ${a.title}`} />
                    <span className="tabular whitespace-nowrap text-[13px] text-muted">{a.startedCount}/{a.studentCount} · {a.passedCount} đạt</span>
                  </div>
                </TD>
                <TD className="pr-5">
                  <div className="flex justify-end gap-1">
                    {a.contestId ? (
                      <Link to={`../contests/${a.contestId}`} relative="path" className={buttonVariants({ variant: 'ghost', size: 'sm' })}><Trophy className="size-4" /> Contest</Link>
                    ) : null}
                    <Link to={`../reports?assignment=${a.assignmentId}`} relative="path" className={buttonVariants({ variant: 'ghost', size: 'sm' })}><BarChart3 className="size-4" /> Báo cáo</Link>
                  </div>
                </TD>
              </TR>
            ))}
          </TBody>
        </Table>
      )}
      <AssignDialog open={open} onOpenChange={setOpen} classId={cls.classId} onAssigned={reload} />
    </Card>
  )
}
