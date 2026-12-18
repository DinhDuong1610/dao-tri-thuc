import { Link, useParams } from 'react-router'
import { ArrowLeft, Printer, Scissors } from 'lucide-react'
import { useSlips } from '@/auth/SlipStore'
import { Button, buttonVariants } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { EmptyState } from '@/components/states'
import { Logo } from '@/components/AppLayout'

/** Phiếu đăng nhập: in bằng trình duyệt (chọn "Lưu thành PDF" để có file PDF), mỗi em một phiếu cắt được. */
export function SlipsPage() {
  const { classId = '' } = useParams()
  const { batch, setBatch } = useSlips()
  const back = `/classes/${classId}/students`

  if (!batch || batch.classId !== classId || batch.items.length === 0) {
    return (
      <Card>
        <EmptyState
          illustration="empty-students"
          icon={Printer}
          title="Chưa có phiếu để in"
          description="Tạo tài khoản hoặc đặt lại PIN, rồi bấm In phiếu ngay lúc đó (PIN chỉ hiện một lần)."
          action={<Link to={back} className={buttonVariants({ variant: 'outline' })}><ArrowLeft className="size-4" /> Về danh sách học sinh</Link>}
        />
      </Card>
    )
  }
  const withPin = batch.items.some((i) => i.pin)

  return (
    <div>
      <div className="no-print mb-6 flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-[28px] font-bold">Phiếu đăng nhập</h1>
          <p className="text-sm text-muted">
            {batch.className} · {batch.items.length} phiếu. Bấm “In / Lưu PDF”, chọn máy in hoặc “Lưu thành PDF”.
            {withPin ? ' Phiếu có PIN — cất giữ cẩn thận, không để lộ.' : ''}
          </p>
        </div>
        <div className="flex gap-2">
          <Link to={back} className={buttonVariants({ variant: 'outline' })}><ArrowLeft className="size-4" /> Quay lại</Link>
          {withPin ? (
            <Button variant="outline" onClick={() => setBatch(null)}>Xóa PIN khỏi màn hình</Button>
          ) : null}
          <Button onClick={() => window.print()}><Printer /> IN / LƯU PDF</Button>
        </div>
      </div>
      <div className="grid grid-cols-1 gap-0 md:grid-cols-2 print:grid-cols-2" data-testid="slips">
        {batch.items.map((s) => (
          <section key={s.username} className="slip relative border border-dashed border-muted/60 bg-surface p-5" aria-label={`Phiếu của ${s.displayName}`}>
            <Scissors className="absolute -left-2 -top-2 size-4 rotate-90 bg-surface text-muted" aria-hidden />
            <div className="flex items-center justify-between gap-3">
              <Logo />
              <span className="rounded-full bg-accent px-2.5 py-0.5 font-mono text-[12px] text-accent-fg">Lớp {batch.classSlug}</span>
            </div>
            <h2 className="mt-3 text-base font-semibold">PHIẾU ĐĂNG NHẬP · {batch.className}</h2>
            <dl className="mt-3 grid grid-cols-[auto_1fr] gap-x-4 gap-y-1.5 text-sm">
              <dt className="text-muted">Họ tên</dt>
              <dd className="font-semibold">{s.displayName}</dd>
              <dt className="text-muted">Tên đăng nhập</dt>
              <dd className="font-mono text-base font-semibold">{s.username}</dd>
              <dt className="text-muted">PIN</dt>
              <dd className="tabular font-mono text-xl font-bold tracking-[0.25em]">{s.pin ?? '_ _ _ _'}</dd>
            </dl>
            <p className="mt-3 text-[12px] leading-relaxed text-muted">
              Mở game Đảo Tri Thức, nhập tên đăng nhập và PIN. Em giữ phiếu cẩn thận, không cho bạn xem PIN nhé.
              {s.pin ? '' : ' (PIN do thầy cô ghi tay sau khi đặt lại.)'}
            </p>
          </section>
        ))}
      </div>
    </div>
  )
}
