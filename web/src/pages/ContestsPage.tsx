import { useState } from 'react'
import { Link } from 'react-router'
import { Plus, Trophy } from 'lucide-react'
import { useApi } from '@/api/context'
import { useAsync } from '@/hooks/useAsync'
import { useClassOutlet } from './ClassLayout'
import { AssignDialog } from '@/components/AssignDialog'
import { Button } from '@/components/ui/button'
import { Card, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Table, TBody, TD, TH, THead, TR } from '@/components/ui/table'
import { TableSkeleton } from '@/components/ui/skeleton'
import { EmptyState, ErrorState } from '@/components/states'
import { ContestStateChip } from '@/components/status'
import { formatDateTime } from '@/lib/format'

export function ContestsPage() {
  const api = useApi()
  const { cls } = useClassOutlet()
  const { data, error, loading, reload } = useAsync(async () => {
    const assignments = (await api.getAssignments(cls.classId)).filter((a) => a.contestId)
    return Promise.all(assignments.map((a) => api.getContest(a.contestId as string)))
  }, [api, cls.classId])
  const [open, setOpen] = useState(false)

  return (
    <Card>
      <CardHeader>
        <div>
          <CardTitle>Contest</CardTitle>
          <CardDescription>Tạo từ bộ đề + thời lượng; mở khi cả lớp sẵn sàng. Hết giờ server tự đóng và chốt.</CardDescription>
        </div>
        <Button onClick={() => setOpen(true)}><Plus /> Tạo contest</Button>
      </CardHeader>
      {error ? (
        <ErrorState error={error} onRetry={reload} />
      ) : loading || !data ? (
        <div className="p-5 pt-0"><TableSkeleton rows={3} cols={5} /></div>
      ) : data.length === 0 ? (
        <EmptyState illustration="empty-contest" icon={Trophy} title="Chưa có contest" description="Contest giúp cả lớp thi đua cùng một bộ đề trong thời gian giới hạn." action={<Button onClick={() => setOpen(true)}><Plus /> Tạo contest</Button>} />
      ) : (
        <Table>
          <THead>
            <TR className="hover:bg-transparent">
              <TH className="pl-5">Contest</TH>
              <TH>Trạng thái</TH>
              <TH>Thời lượng</TH>
              <TH>Mở lúc</TH>
              <TH className="pr-5">Đã nộp</TH>
            </TR>
          </THead>
          <TBody>
            {data.map((c) => (
              <TR key={c.contestId}>
                <TD className="pl-5 font-medium">
                  <Link to={c.contestId} className="hover:text-primary">{c.title}</Link>
                </TD>
                <TD><ContestStateChip state={c.state} /></TD>
                <TD className="tabular">{c.durationMinutes} phút</TD>
                <TD>{formatDateTime(c.openedAt)}</TD>
                <TD className="tabular pr-5">{c.submittedCount}/{c.studentCount}</TD>
              </TR>
            ))}
          </TBody>
        </Table>
      )}
      <AssignDialog open={open} onOpenChange={setOpen} classId={cls.classId} kind="contest" onAssigned={reload} />
    </Card>
  )
}
