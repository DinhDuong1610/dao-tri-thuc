import { useState } from 'react'
import { NavLink, Outlet } from 'react-router'
import { BookOpenCheck, FileUp, LayoutDashboard, LogOut, School, Sparkles } from 'lucide-react'
import { useAuth } from '@/auth/AuthContext'
import { useApi } from '@/api/context'
import { cn } from '@/lib/utils'

const NAV = [
  { to: '/', label: 'Tổng quan', icon: LayoutDashboard, end: true },
  { to: '/classes', label: 'Lớp học', icon: School, end: false },
  { to: '/sets', label: 'Bộ đề', icon: BookOpenCheck, end: true },
  { to: '/sets/import', label: 'Nhập file đề', icon: FileUp, end: true },
]

export function Logo({ compact = false }: { compact?: boolean }) {
  const [failed, setFailed] = useState(false)
  const src = compact ? '/brand/logo-mark.svg' : '/brand/logo.svg'
  if (!failed) return <img src={src} alt="Đảo Tri Thức" className={compact ? 'size-9' : 'h-9'} onError={() => setFailed(true)} />
  return (
    <span className="inline-flex items-center gap-2 font-bold text-text">
      <span className="flex size-9 items-center justify-center rounded-control bg-primary text-primary-fg">
        <Sparkles className="size-5" aria-hidden />
      </span>
      <span className={cn('text-base', compact && 'sr-only')}>Đảo Tri Thức</span>
    </span>
  )
}

export function AppLayout() {
  const { session, signOut } = useAuth()
  const api = useApi()
  return (
    <div className="flex min-h-screen">
      <aside className="no-print sticky top-0 flex h-screen w-[72px] shrink-0 flex-col border-r border-border bg-surface xl:w-[240px]">
        <div className="flex h-16 items-center justify-center px-4 xl:justify-start">
          <span className="xl:hidden"><Logo compact /></span>
          <span className="hidden xl:inline"><Logo /></span>
        </div>
        <nav aria-label="Điều hướng chính" className="flex-1 space-y-1 px-3 py-2">
          {NAV.map(({ to, label, icon: Icon, end }) => (
            <NavLink
              key={to}
              to={to}
              end={end}
              title={label}
              className={({ isActive }) =>
                cn(
                  'flex h-10 items-center justify-center gap-3 rounded-control px-3 text-sm font-medium text-muted hover:bg-accent hover:text-accent-fg xl:justify-start',
                  isActive && 'bg-accent text-accent-fg',
                )
              }
            >
              <Icon className="size-5 shrink-0" aria-hidden />
              <span className="sr-only xl:not-sr-only">{label}</span>
            </NavLink>
          ))}
        </nav>
        <div className="border-t border-border p-3">
          {api.mode === 'mock' ? (
            <p className="mb-2 hidden rounded-control bg-warning-bg px-2 py-1 text-[12px] text-warning xl:block">Dữ liệu demo (API giả)</p>
          ) : null}
          <p className="hidden truncate text-[13px] font-medium xl:block" title={session?.teacher.email}>
            {session?.teacher.displayName}
          </p>
          <button
            type="button"
            onClick={() => void signOut()}
            className="mt-1 flex h-10 w-full items-center justify-center gap-2 rounded-control px-2 text-sm text-muted hover:bg-accent hover:text-accent-fg xl:justify-start"
          >
            <LogOut className="size-4" aria-hidden />
            <span className="sr-only xl:not-sr-only">Đăng xuất</span>
          </button>
        </div>
      </aside>
      <main className="print-area min-w-0 flex-1 px-6 py-6 lg:px-8">
        <div className="mx-auto max-w-[1440px]">
          <Outlet />
        </div>
      </main>
    </div>
  )
}
