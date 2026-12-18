import type { ReactNode } from 'react'
import { cn } from '@/lib/utils'

export type Tone = 'success' | 'warning' | 'danger' | 'info' | 'neutral' | 'primary'

const TONES: Record<Tone, string> = {
  success: 'bg-success-bg text-success',
  warning: 'bg-warning-bg text-warning',
  danger: 'bg-danger-bg text-danger',
  info: 'bg-info-bg text-info',
  neutral: 'bg-bg text-muted border border-border',
  primary: 'bg-accent text-accent-fg',
}

/** Chip trạng thái: luôn icon + chữ (UI_STYLE_GUIDE §8). */
export function Badge({ tone = 'neutral', icon, children, className, title }: { tone?: Tone; icon?: ReactNode; children: ReactNode; className?: string; title?: string }) {
  return (
    <span
      title={title}
      className={cn('inline-flex items-center gap-1 whitespace-nowrap rounded-full px-2.5 py-0.5 text-[12px] font-medium [&_svg]:size-3.5', TONES[tone], className)}
    >
      {icon}
      {children}
    </span>
  )
}
