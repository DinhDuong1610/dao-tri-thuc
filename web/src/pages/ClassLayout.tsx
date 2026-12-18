import { NavLink, Outlet, useOutletContext, useParams } from 'react-router'
import { useApi } from '@/api/context'
import type { ClassDetail } from '@/api/types'
import { useAsync } from '@/hooks/useAsync'
import { PageHeader } from '@/components/page'
import { Card } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { ErrorState } from '@/components/states'
import { cn } from '@/lib/utils'

export interface ClassOutlet {
  cls: ClassDetail
  reloadClass: () => Promise<void>
}

export function useClassOutlet() {
  return useOutletContext<ClassOutlet>()
}

const TABS = [
  { to: 'students', label: 'Học sinh' },
  { to: 'assignments', label: 'Bộ đề đã giao' },
  { to: 'contests', label: 'Contest' },
  { to: 'reports', label: 'Báo cáo' },
]

export function ClassLayout() {
  const { classId = '' } = useParams()
  const api = useApi()
  const { data, error, loading, reload } = useAsync(() => api.getClass(classId), [api, classId])

  if (error) return <Card><ErrorState error={error} onRetry={reload} /></Card>
  if (loading || !data) {
    return (
      <div role="status" aria-label="Đang tải" className="space-y-4">
        <Skeleton className="h-10 w-72" />
        <Skeleton className="h-10 w-full" />
        <Skeleton className="h-64 w-full rounded-card" />
      </div>
    )
  }
  return (
    <>
      <PageHeader
        title={data.name}
        crumbs={[{ label: 'Lớp học', to: '/classes' }, { label: data.name }]}
        description={
          <>
            Mã lớp <span className="rounded-full bg-accent px-2 py-0.5 font-mono text-[12px] text-accent-fg">{data.slug}</span> ·{' '}
            <span className="tabular">{data.studentCount}/16 học sinh</span>
          </>
        }
      />
      <nav aria-label="Mục của lớp" className="no-print mb-6 flex gap-1 overflow-x-auto border-b border-border">
        {TABS.map((t) => (
          <NavLink
            key={t.to}
            to={t.to}
            className={({ isActive }) =>
              cn('-mb-px whitespace-nowrap border-b-2 border-transparent px-4 py-2.5 text-sm font-medium text-muted hover:text-text', isActive && 'border-primary text-primary')
            }
          >
            {t.label}
          </NavLink>
        ))}
      </nav>
      <Outlet context={{ cls: data, reloadClass: reload } satisfies ClassOutlet} />
    </>
  )
}
