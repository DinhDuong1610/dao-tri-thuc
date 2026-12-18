import { useState, type ReactNode } from 'react'
import { AlertTriangle, type LucideIcon } from 'lucide-react'
import { Button } from './ui/button'
import { errorMessage } from '@/api/errors'

export type IllustrationName =
  | 'login-hero' | 'empty-classes' | 'empty-students' | 'empty-sets' | 'empty-report' | 'empty-contest' | 'error' | 'import-drop'

/** Ảnh minh họa của designer (/illustrations/*.svg); chưa có file thì hiện icon lucide thay thế. */
export function Illustration({ name, fallback: Fallback, className = 'h-28' }: { name: IllustrationName; fallback: LucideIcon; className?: string }) {
  const [failed, setFailed] = useState(false)
  if (failed) {
    return (
      <div className="flex size-20 items-center justify-center rounded-full bg-accent text-accent-fg" aria-hidden>
        <Fallback className="size-9" />
      </div>
    )
  }
  return <img src={`/illustrations/${name}.svg`} alt="" aria-hidden className={className} onError={() => setFailed(true)} />
}

export function EmptyState({ illustration, icon, title, description, action }: { illustration: IllustrationName; icon: LucideIcon; title: string; description?: ReactNode; action?: ReactNode }) {
  return (
    <div className="flex flex-col items-center justify-center gap-3 px-6 py-12 text-center">
      <Illustration name={illustration} fallback={icon} />
      <h3 className="text-base font-semibold">{title}</h3>
      {description ? <p className="max-w-md text-sm text-muted">{description}</p> : null}
      {action}
    </div>
  )
}

export function ErrorState({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  return (
    <div role="alert" className="flex flex-col items-center gap-3 px-6 py-12 text-center">
      <Illustration name="error" fallback={AlertTriangle} />
      <h3 className="text-base font-semibold">Không tải được dữ liệu</h3>
      <p className="max-w-md text-sm text-muted">{errorMessage(error)}</p>
      {onRetry ? (
        <Button variant="outline" onClick={onRetry}>
          Thử lại
        </Button>
      ) : null}
    </div>
  )
}
