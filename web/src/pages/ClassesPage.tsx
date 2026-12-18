import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { toast } from 'sonner'
import { Plus, School, Users } from 'lucide-react'
import { useApi } from '@/api/context'
import { errorMessage } from '@/api/errors'
import { useAsync } from '@/hooks/useAsync'
import { PageHeader } from '@/components/page'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { Dialog } from '@/components/ui/dialog'
import { FieldError, FieldHint, Input, Label, Select } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { EmptyState, ErrorState } from '@/components/states'
import { formatDate, truncate } from '@/lib/format'

const TIMEZONES = [
  { value: 'Asia/Ho_Chi_Minh', label: 'Giờ Việt Nam (UTC+7)' },
  { value: 'Asia/Bangkok', label: 'Bangkok (UTC+7)' },
  { value: 'Asia/Singapore', label: 'Singapore (UTC+8)' },
]

export function ClassesPage() {
  const api = useApi()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const [open, setOpen] = useState(params.get('create') === '1')
  const { data, error, loading, reload } = useAsync(async () => {
    const list = await api.getMyClasses()
    return Promise.all(list.map((c) => api.getClass(c.classId)))
  }, [api])

  const [name, setName] = useState('')
  const [timezone, setTimezone] = useState(TIMEZONES[0].value)
  const [pending, setPending] = useState(false)
  const [touched, setTouched] = useState(false)
  const nameError = touched && !name.trim() ? 'Nhập tên lớp.' : touched && [...name.trim()].length > 40 ? 'Tên lớp tối đa 40 ký tự.' : null

  function setDialog(v: boolean) {
    setOpen(v)
    if (!v && params.get('create')) setParams({}, { replace: true })
    if (!v) {
      setName('')
      setTouched(false)
    }
  }

  async function onCreate(e: FormEvent) {
    e.preventDefault()
    setTouched(true)
    if (!name.trim() || [...name.trim()].length > 40) return
    setPending(true)
    try {
      const res = await api.createClass({ name: name.trim(), timezone })
      toast.success(`Đã tạo lớp ${name.trim()} (mã ${res.slug}).`)
      setDialog(false)
      navigate(`/classes/${res.classId}/students`)
    } catch (err) {
      toast.error(errorMessage(err))
    } finally {
      setPending(false)
    }
  }

  return (
    <>
      <PageHeader
        title="Lớp học"
        description="Mỗi lớp là một vùng biển trong game; tối đa 16 học sinh ở bản 0.1."
        crumbs={[{ label: 'Tổng quan', to: '/' }, { label: 'Lớp học' }]}
        actions={<Button onClick={() => setDialog(true)}><Plus /> Tạo lớp</Button>}
      />
      {error ? (
        <Card><ErrorState error={error} onRetry={reload} /></Card>
      ) : loading || !data ? (
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3" role="status" aria-label="Đang tải">
          {Array.from({ length: 3 }, (_, i) => <Skeleton key={i} className="h-36 rounded-card" />)}
        </div>
      ) : data.length === 0 ? (
        <Card>
          <EmptyState illustration="empty-classes" icon={School} title="Chưa có lớp nào" description="Tạo lớp đầu tiên để thêm học sinh và giao bộ đề." action={<Button onClick={() => setDialog(true)}><Plus /> Tạo lớp</Button>} />
        </Card>
      ) : (
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
          {data.map((c) => (
            <Link key={c.classId} to={`/classes/${c.classId}/students`} className="group rounded-card focus-visible:outline-2">
              <Card className="h-full p-5 transition-shadow group-hover:shadow-md">
                <div className="flex items-start justify-between gap-3">
                  <h2 className="text-lg font-semibold group-hover:text-primary" title={c.name}>{truncate(c.name, 24)}</h2>
                  <span className="rounded-full bg-accent px-2.5 py-0.5 font-mono text-[12px] text-accent-fg" title="Mã lớp">{c.slug}</span>
                </div>
                <p className="mt-4 flex items-center gap-2 text-sm text-muted">
                  <Users className="size-4" aria-hidden />
                  <span className="tabular">{c.studentCount}/16 học sinh</span>
                </p>
                <p className="mt-1 text-[13px] text-muted">Tạo ngày {formatDate(c.createdAt)} · {c.timezone}</p>
              </Card>
            </Link>
          ))}
        </div>
      )}

      <Dialog
        open={open}
        onOpenChange={setDialog}
        title="Tạo lớp"
        description="Lớp mới sẽ có một vùng biển riêng trong game."
        footer={
          <>
            <Button variant="outline" onClick={() => setDialog(false)} disabled={pending}>Hủy</Button>
            <Button type="submit" form="create-class" pending={pending} pendingText="Đang tạo…">TẠO LỚP</Button>
          </>
        }
      >
        <form id="create-class" onSubmit={onCreate} noValidate className="space-y-4">
          <div>
            <Label htmlFor="class-name">Tên lớp</Label>
            <Input id="class-name" value={name} onChange={(e) => setName(e.target.value)} placeholder="Ví dụ: Lớp 8A2" aria-invalid={Boolean(nameError)} autoFocus />
            <FieldError>{nameError}</FieldError>
          </div>
          <div>
            <Label htmlFor="class-tz">Múi giờ</Label>
            <Select id="class-tz" value={timezone} onChange={(e) => setTimezone(e.target.value)}>
              {TIMEZONES.map((t) => <option key={t.value} value={t.value}>{t.label}</option>)}
            </Select>
            <FieldHint>Dùng cho hạn chót và giờ contest.</FieldHint>
          </div>
        </form>
      </Dialog>
    </>
  )
}
