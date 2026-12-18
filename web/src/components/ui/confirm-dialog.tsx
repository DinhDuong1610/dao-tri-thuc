import type { ReactNode } from 'react'
import { AlertDialog as A } from 'radix-ui'
import { Button } from './button'

export interface ConfirmDialogProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  title: string
  /** Nêu rõ hậu quả (UX_SPEC §3.2: Mở/Đóng contest, Giao, Khóa luôn có dialog nêu hậu quả). */
  consequence: ReactNode
  confirmLabel: string
  pendingText?: string
  danger?: boolean
  pending?: boolean
  onConfirm: () => void
  children?: ReactNode
}

export function ConfirmDialog({ open, onOpenChange, title, consequence, confirmLabel, pendingText, danger, pending, onConfirm, children }: ConfirmDialogProps) {
  return (
    <A.Root open={open} onOpenChange={(v) => !pending && onOpenChange(v)}>
      <A.Portal>
        <A.Overlay className="fixed inset-0 z-40 bg-text/30" />
        <A.Content className="fixed left-1/2 top-1/2 z-50 w-[calc(100%-2rem)] max-w-md -translate-x-1/2 -translate-y-1/2 rounded-card border border-border bg-surface p-6 shadow-lg">
          <A.Title className="text-lg font-semibold">{title}</A.Title>
          <A.Description asChild>
            <div className="mt-2 space-y-2 text-sm text-muted">{consequence}</div>
          </A.Description>
          {children}
          <div className="mt-6 flex justify-end gap-2">
            <A.Cancel asChild>
              <Button variant="outline" disabled={pending}>
                Hủy
              </Button>
            </A.Cancel>
            <Button
              variant={danger ? 'danger' : 'primary'}
              pending={pending}
              pendingText={pendingText}
              onClick={(e) => {
                e.preventDefault()
                onConfirm()
              }}
            >
              {confirmLabel}
            </Button>
          </div>
        </A.Content>
      </A.Portal>
    </A.Root>
  )
}
