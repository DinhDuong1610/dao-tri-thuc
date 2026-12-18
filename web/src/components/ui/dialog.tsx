import type { ReactNode } from 'react'
import { Dialog as D } from 'radix-ui'
import { X } from 'lucide-react'
import { cn } from '@/lib/utils'

export interface DialogProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  title: string
  description?: ReactNode
  children?: ReactNode
  footer?: ReactNode
  className?: string
  /** Panel phải 420 px (Sheet) thay vì hộp giữa màn. */
  side?: boolean
}

export function Dialog({ open, onOpenChange, title, description, children, footer, className, side }: DialogProps) {
  return (
    <D.Root open={open} onOpenChange={onOpenChange}>
      <D.Portal>
        <D.Overlay className="fixed inset-0 z-40 bg-text/30 data-[state=open]:animate-in data-[state=open]:fade-in-0" />
        <D.Content
          className={cn(
            'fixed z-50 flex flex-col bg-surface shadow-lg focus:outline-none',
            side
              ? 'inset-y-0 right-0 w-full max-w-[420px] border-l border-border data-[state=open]:animate-in data-[state=open]:slide-in-from-right'
              : 'left-1/2 top-1/2 max-h-[90vh] w-[calc(100%-2rem)] max-w-lg -translate-x-1/2 -translate-y-1/2 rounded-card border border-border data-[state=open]:animate-in data-[state=open]:zoom-in-95',
            className,
          )}
        >
          <div className="flex items-start justify-between gap-4 border-b border-border p-5">
            <div>
              <D.Title className="text-lg font-semibold">{title}</D.Title>
              {description ? (
                <D.Description className="mt-1 text-sm text-muted">{description}</D.Description>
              ) : (
                <D.Description className="sr-only">{title}</D.Description>
              )}
            </div>
            <D.Close className="rounded-control p-1 text-muted hover:bg-accent" aria-label="Đóng">
              <X className="size-5" />
            </D.Close>
          </div>
          <div className="flex-1 overflow-y-auto p-5">{children}</div>
          {footer ? <div className="flex justify-end gap-2 border-t border-border p-4">{footer}</div> : null}
        </D.Content>
      </D.Portal>
    </D.Root>
  )
}
