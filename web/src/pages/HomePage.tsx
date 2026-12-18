import { Link } from 'react-router'
import { BookOpenCheck, ClipboardList, School, Trophy, Users } from 'lucide-react'
import { useApi } from '@/api/context'
import { useAsync } from '@/hooks/useAsync'
import { useAuth } from '@/auth/AuthContext'
import { PageHeader } from '@/components/page'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { EmptyState, ErrorState } from '@/components/states'
import { ContestStateChip } from '@/components/status'
import { buttonVariants } from '@/components/ui/button'
import { formatCountdown } from '@/lib/format'

export function HomePage() {
  const api = useApi()
  const { session } = useAuth()
  const state = useAsync(async () => {
    const classes = await api.getMyClasses()
    const [sets, perClass] = await Promise.all([api.getSets(), Promise.all(classes.map((c) => api.getAssignments(c.classId)))])
    const assignments = perClass.flat()
    const contests = await Promise.all(assignments.filter((a) => a.contestId).map((a) => api.getContest(a.contestId as string)))
    return { classes, sets, assignments, contests }
  }, [api])

  const { data, error, loading, reload } = state
  const stats = data
    ? [
        { label: 'Lớp học', value: data.classes.length, icon: School, bg: 'bg-stat-1' },
        { label: 'Học sinh', value: data.classes.reduce((n, c) => n + c.studentCount, 0), icon: Users, bg: 'bg-stat-2' },
        { label: 'Bộ đề đã giao', value: data.assignments.length, icon: ClipboardList, bg: 'bg-stat-3' },
        { label: 'Contest', value: data.contests.length, icon: Trophy, bg: 'bg-stat-4' },
      ]
    : []
  const open = data?.contests.filter((c) => c.state === 'open') ?? []

  return (
    <>
      <PageHeader title="Tổng quan" description={session ? `Xin chào, ${session.teacher.displayName}.` : undefined} />
      {error ? (
        <Card><ErrorState error={error} onRetry={reload} /></Card>
      ) : loading || !data ? (
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4" aria-label="Đang tải" role="status">
          {Array.from({ length: 4 }, (_, i) => <Skeleton key={i} className="h-28 rounded-card" />)}
        </div>
      ) : data.classes.length === 0 ? (
        <Card>
          <EmptyState
            illustration="empty-classes"
            icon={School}
            title="Tạo lớp đầu tiên"
            description="Mỗi lớp là một vùng biển, tối đa 16 học sinh. Tạo lớp rồi thêm tài khoản học sinh."
            action={<Link to="/classes?create=1" className={buttonVariants()}>Tạo lớp</Link>}
          />
        </Card>
      ) : (
        <div className="space-y-6">
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            {stats.map(({ label, value, icon: Icon, bg }) => (
              <Card key={label} className={`${bg} border-transparent`}>
                <div className="flex items-center justify-between p-5">
                  <div>
                    <p className="text-[13px] font-medium text-muted">{label}</p>
                    <p className="tabular mt-1 text-3xl font-bold">{value}</p>
                  </div>
                  <Icon className="size-8 text-primary" aria-hidden />
                </div>
              </Card>
            ))}
          </div>
          <div className="grid gap-6 lg:grid-cols-2">
            <Card>
              <CardHeader><CardTitle>Contest đang mở</CardTitle></CardHeader>
              <CardContent>
                {open.length === 0 ? (
                  <p className="py-6 text-center text-sm text-muted">Chưa có contest nào đang mở.</p>
                ) : (
                  <ul className="divide-y divide-border">
                    {open.map((c) => (
                      <li key={c.contestId} className="flex items-center justify-between gap-3 py-3">
                        <div>
                          <Link to={`/classes/${c.classId}/contests/${c.contestId}`} className="font-medium hover:text-primary">{c.title}</Link>
                          <p className="tabular text-[13px] text-muted">
                            Còn {formatCountdown(new Date(c.closesAt ?? c.serverTime).getTime() - new Date(c.serverTime).getTime())} · {c.submittedCount}/{c.studentCount} đã nộp
                          </p>
                        </div>
                        <ContestStateChip state={c.state} />
                      </li>
                    ))}
                  </ul>
                )}
              </CardContent>
            </Card>
            <Card>
              <CardHeader>
                <CardTitle>Lớp của tôi</CardTitle>
                <Link to="/classes" className={buttonVariants({ variant: 'outline', size: 'sm' })}>Xem tất cả</Link>
              </CardHeader>
              <CardContent>
                <ul className="divide-y divide-border">
                  {data.classes.map((c) => (
                    <li key={c.classId} className="flex items-center justify-between py-3">
                      <Link to={`/classes/${c.classId}/students`} className="font-medium hover:text-primary">{c.name}</Link>
                      <span className="tabular text-[13px] text-muted">{c.studentCount}/16 học sinh</span>
                    </li>
                  ))}
                </ul>
                <p className="mt-3 flex items-center gap-2 text-[13px] text-muted">
                  <BookOpenCheck className="size-4" aria-hidden /> {data.sets.length} bộ đề trong kho
                </p>
              </CardContent>
            </Card>
          </div>
        </div>
      )}
    </>
  )
}
