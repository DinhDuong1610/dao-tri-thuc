import { useMemo, useRef, useState, type DragEvent } from 'react'
import { Link } from 'react-router'
import { toast } from 'sonner'
import { AlertTriangle, CheckCircle2, Download, FileSpreadsheet, FileUp, Loader2, Send, XCircle } from 'lucide-react'
import { useApi } from '@/api/context'
import { ApiError, type ImportResult } from '@/api/types'
import { errorCode, errorMessage } from '@/api/errors'
import { PageHeader } from '@/components/page'
import { AssignDialog } from '@/components/AssignDialog'
import { Button, buttonVariants } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Badge } from '@/components/ui/badge'
import { FieldHint, Input, Label, Select } from '@/components/ui/input'
import { Table, TBody, TD, TH, THead, TR } from '@/components/ui/table'
import { Illustration } from '@/components/states'
import { buildTemplateWorkbook, checkSheet, EMPTY_META, parseSheetFile, type ImportCheck, type ParsedSheet, type SetMeta, type SheetIssue } from '@/content/sheet'
import { parseSetJson, validateQuestionSet } from '@/content/validate'
import type { QuestionSet } from '@/content/types'
import { downloadBlob } from '@/lib/export'
import { newIdempotencyKey } from '@/lib/id'

type Source =
  | { kind: 'sheet'; name: string; parsed: ParsedSheet }
  | { kind: 'json'; name: string; data: unknown }
  | { kind: 'error'; name: string; message: string }

const KIND_LABEL = { singleChoice: 'chọn', trueFalse: 'đúng sai', shortAnswer: 'ngắn' } as const
const STATUS_LABEL = { draft: 'Nháp (chưa duyệt)', synthetic: 'Tổng hợp (dùng thử)', approved: 'Đã duyệt' } as const

export function checkJson(data: unknown): ImportCheck {
  const issues = validateQuestionSet(data)
  return { set: issues.some((i) => i.code === 'SCHEMA') ? undefined : (data as QuestionSet), issues }
}

export async function readSource(file: File): Promise<Source> {
  const bytes = new Uint8Array(await file.arrayBuffer())
  if (/\.json$/i.test(file.name)) {
    try {
      return { kind: 'json', name: file.name, data: parseSetJson(new TextDecoder('utf-8').decode(bytes)) }
    } catch {
      return { kind: 'error', name: file.name, message: 'File JSON hỏng hoặc không đúng định dạng.' }
    }
  }
  if (!/\.(xlsx|xls|csv)$/i.test(file.name)) return { kind: 'error', name: file.name, message: 'Chỉ nhận file .xlsx, .csv hoặc .json.' }
  return { kind: 'sheet', name: file.name, parsed: parseSheetFile(file.name, bytes) }
}

export function ImportPage() {
  const api = useApi()
  const [source, setSource] = useState<Source | null>(null)
  const [reading, setReading] = useState(false)
  const [meta, setMeta] = useState<SetMeta>(EMPTY_META)
  const [dragging, setDragging] = useState(false)
  const [saving, setSaving] = useState(false)
  const [saved, setSaved] = useState<ImportResult | null>(null)
  const [serverIssues, setServerIssues] = useState<SheetIssue[] | null>(null)
  const [assignOpen, setAssignOpen] = useState(false)
  const intent = useRef<{ body: string; key: string } | null>(null)
  const inputRef = useRef<HTMLInputElement>(null)

  const check: ImportCheck | null = useMemo(() => {
    if (!source || source.kind === 'error') return null
    return source.kind === 'json' ? checkJson(source.data) : checkSheet(source.parsed, meta)
  }, [source, meta])

  const valid = Boolean(check?.set && check.issues.length === 0)
  const issues: SheetIssue[] = serverIssues ?? check?.issues ?? []

  async function onFile(file: File | undefined) {
    if (!file) return
    setReading(true)
    setSaved(null)
    setServerIssues(null)
    try {
      const next = await readSource(file)
      setSource(next)
      if (next.kind === 'sheet') setMeta({ ...EMPTY_META, ...next.parsed.meta })
    } finally {
      setReading(false)
      if (inputRef.current) inputRef.current.value = ''
    }
  }

  function onDrop(e: DragEvent) {
    e.preventDefault()
    setDragging(false)
    void onFile(e.dataTransfer.files[0])
  }

  async function save() {
    if (!check?.set || !valid) return
    const body = JSON.stringify(check.set)
    if (intent.current?.body !== body) intent.current = { body, key: newIdempotencyKey() }
    setSaving(true)
    setServerIssues(null)
    try {
      const res = await api.importContent({ file: check.set, idempotencyKey: intent.current.key })
      setSaved(res)
      intent.current = null
      toast.success(res.created ? `Đã lưu bộ đề, phiên bản ${res.versionNo}.` : 'Bộ đề này đã có trong kho (không đổi).')
    } catch (err) {
      if (errorCode(err) === 'CONTENT_INVALID' && err instanceof ApiError) {
        const list = (err.details.errors as { path: string; code: SheetIssue['code'] }[] | undefined) ?? []
        setServerIssues(list.map((e) => ({ ...e, message: 'Máy chủ từ chối mục này.' })))
      }
      toast.error(errorMessage(err))
    } finally {
      setSaving(false)
    }
  }

  function downloadTemplate() {
    downloadBlob(new Blob([buildTemplateWorkbook() as BlobPart], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }), 'mau-bo-de-dao-tri-thuc.xlsx')
  }

  function downloadJson() {
    if (!check?.set) return
    downloadBlob(new Blob([JSON.stringify(check.set, null, 2) + '\n'], { type: 'application/json' }), `${check.set.code || 'bo-de'}.json`)
  }

  const set = check?.set
  const field = (k: keyof SetMeta, label: string, props: Record<string, unknown> = {}) => (
    <div>
      <Label htmlFor={`meta-${k}`}>{label}</Label>
      <Input id={`meta-${k}`} value={meta[k]} onChange={(e) => { setMeta({ ...meta, [k]: e.target.value }); setSaved(null) }} {...props} />
    </div>
  )

  return (
    <>
      <PageHeader
        title="Nhập file đề"
        description="Web chuyển Excel → JSON và kiểm tra ngay trong trình duyệt (cùng luật, cùng mã lỗi với máy chủ). Chỉ nhập file PM đã duyệt."
        crumbs={[{ label: 'Bộ đề', to: '/sets' }, { label: 'Nhập file' }]}
        actions={<Button variant="outline" onClick={downloadTemplate}><FileSpreadsheet /> Tải mẫu Excel</Button>}
      />

      <div className="space-y-6">
        <Card>
          <label
            onDragOver={(e) => { e.preventDefault(); setDragging(true) }}
            onDragLeave={() => setDragging(false)}
            onDrop={onDrop}
            className={`m-5 flex cursor-pointer flex-col items-center gap-3 rounded-card border-2 border-dashed px-6 py-10 text-center transition-colors ${dragging ? 'border-primary bg-accent' : 'border-border hover:border-primary/60'}`}
          >
            <Illustration name="import-drop" fallback={FileUp} className="h-24" />
            <span className="text-base font-semibold">Kéo thả file vào đây hoặc bấm để chọn</span>
            <span className="text-sm text-muted">.xlsx (theo mẫu) · .csv UTF-8 · .json bộ đề</span>
            <input ref={inputRef} type="file" accept=".xlsx,.xls,.csv,.json" className="sr-only" aria-label="Chọn file đề" onChange={(e) => void onFile(e.target.files?.[0])} data-testid="import-file" />
            {reading ? <span className="inline-flex items-center gap-2 text-sm text-primary"><Loader2 className="size-4 animate-spin" aria-hidden /> Đang đọc file…</span> : null}
            {source ? <span className="text-[13px] text-muted">Đã chọn: <strong className="text-text">{source.name}</strong></span> : null}
          </label>
        </Card>

        {source?.kind === 'error' ? (
          <p role="alert" className="flex items-center gap-2 rounded-control bg-danger-bg px-4 py-3 text-sm text-danger"><XCircle className="size-4" aria-hidden /> {source.message}</p>
        ) : null}

        {source?.kind === 'sheet' ? (
          <Card>
            <CardHeader>
              <div>
                <CardTitle>Thông tin bộ đề</CardTitle>
                <CardDescription>Đọc từ sheet “thong_tin” nếu có; sửa được ở đây. File CSV thì nhập tay.</CardDescription>
              </div>
            </CardHeader>
            <CardContent className="grid gap-4 md:grid-cols-3">
              {field('code', 'Mã bộ đề', { placeholder: 'py-lists' })}
              {field('title', 'Tên bộ đề')}
              {field('grade', 'Khối lớp', { inputMode: 'numeric' })}
              {field('passThreshold', 'Ngưỡng đạt (số yêu cầu)', { inputMode: 'numeric' })}
              {field('version', 'Phiên bản', { inputMode: 'numeric' })}
              <div>
                <Label htmlFor="meta-status">Trạng thái</Label>
                <Select id="meta-status" value={meta.status} onChange={(e) => setMeta({ ...meta, status: e.target.value as SetMeta['status'] })}>
                  {Object.entries(STATUS_LABEL).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
                </Select>
              </div>
              {field('mandatory', 'Yêu cầu bắt buộc (mã, cách nhau dấu phẩy)')}
              {field('approvedBy', 'Người duyệt')}
              <div>
                {field('approvedAt', 'Ngày duyệt', { type: 'date' })}
                <FieldHint>Bắt buộc khi “Đã duyệt”.</FieldHint>
              </div>
            </CardContent>
          </Card>
        ) : null}

        {check ? (
          <Card>
            <CardHeader>
              <div className="flex items-center gap-3">
                <CardTitle>Kết quả kiểm tra</CardTitle>
                {saved ? (
                  <Badge tone="primary" icon={<CheckCircle2 />}>Đã lưu</Badge>
                ) : issues.length === 0 && valid ? (
                  <Badge tone="success" icon={<CheckCircle2 />}>Hợp lệ</Badge>
                ) : (
                  <Badge tone="danger" icon={<XCircle />}>{issues.length} lỗi</Badge>
                )}
              </div>
              <div className="flex flex-wrap gap-2">
                <Button variant="outline" onClick={downloadJson} disabled={!set}><Download /> Tải JSON</Button>
                {saved ? (
                  <Button onClick={() => setAssignOpen(true)}><Send /> GIAO BỘ ĐỀ</Button>
                ) : (
                  <Button onClick={save} disabled={!valid} pending={saving} pendingText="Đang lưu…">LƯU BỘ ĐỀ</Button>
                )}
              </div>
            </CardHeader>
            <CardContent>
              {saved ? (
                <div role="status" className="mb-4 rounded-control bg-success-bg px-4 py-3 text-sm text-success">
                  {saved.created ? `Đã lưu thành phiên bản ${saved.versionNo}.` : `Bộ đề đã có (phiên bản ${saved.versionNo}), không tạo bản mới.`}{' '}
                  {saved.warnings.includes('SYNTHETIC_SET') ? 'Lưu ý: bộ đề tổng hợp, chỉ nên dùng thử. ' : ''}
                  <Link to="/sets" className="font-medium underline">Xem kho bộ đề</Link>
                </div>
              ) : null}
              {valid && set?.status === 'synthetic' && !saved ? (
                <p className="mb-4 flex items-center gap-2 text-[13px] text-warning"><AlertTriangle className="size-4" aria-hidden /> Bộ đề tổng hợp (chưa qua PM duyệt) — chỉ dùng thử.</p>
              ) : null}
              {issues.length ? (
                <Table aria-label="Danh sách lỗi">
                  <THead>
                    <TR className="hover:bg-transparent"><TH>Dòng</TH><TH>Cột</TH><TH>Ô</TH><TH>Mã lỗi</TH><TH>Mô tả</TH><TH>Đường dẫn</TH></TR>
                  </THead>
                  <TBody>
                    {issues.map((e, i) => (
                      <TR key={i}>
                        <TD className="tabular">{e.line ?? '—'}</TD>
                        <TD className="font-mono text-[12px]">{e.column ?? '—'}</TD>
                        <TD className="font-mono text-[12px]">{e.cell ?? '—'}</TD>
                        <TD><Badge tone="danger" icon={<XCircle />}>{e.code}</Badge></TD>
                        <TD>{e.message}</TD>
                        <TD className="font-mono text-[12px] text-muted">{e.path ?? ''}</TD>
                      </TR>
                    ))}
                  </TBody>
                </Table>
              ) : valid && !saved ? (
                <p className="flex items-center gap-2 text-sm text-success"><CheckCircle2 className="size-4" aria-hidden /> Không có lỗi. Kiểm tra phần xem trước rồi bấm Lưu bộ đề.</p>
              ) : null}
            </CardContent>
          </Card>
        ) : null}

        {set ? (
          <Card>
            <CardHeader>
              <div>
                <CardTitle>Xem trước: {set.title}</CardTitle>
                <CardDescription>
                  Mã <span className="font-mono">{set.code}</span> · phiên bản {set.version} · khối {set.grade} · {STATUS_LABEL[set.status] ?? set.status} · ngưỡng đạt {set.passThreshold}/{set.requirements.length} · đợt {set.waveGroupSizes.join(' + ')}
                </CardDescription>
              </div>
            </CardHeader>
            <Table>
              <THead>
                <TR className="hover:bg-transparent"><TH className="pl-5">Thứ tự</TH><TH>Mã</TH><TH>Yêu cầu</TH><TH>Đợt</TH><TH className="text-right">Số câu</TH><TH className="pr-5">Dạng câu</TH></TR>
              </THead>
              <TBody>
                {[...set.requirements].sort((a, b) => a.order - b.order).map((r) => (
                  <TR key={r.code}>
                    <TD className="tabular pl-5">{r.order}</TD>
                    <TD className="font-mono text-[12px]">{r.code}</TD>
                    <TD className="font-medium">{r.title}</TD>
                    <TD className="tabular">{r.waveGroup}</TD>
                    <TD className="tabular text-right">{r.questions.length}</TD>
                    <TD className="pr-5 text-[13px] text-muted">{[...new Set(r.questions.map((q) => KIND_LABEL[q.kind] ?? q.kind))].join(', ')}</TD>
                  </TR>
                ))}
              </TBody>
            </Table>
          </Card>
        ) : null}

        {!source ? (
          <p className="text-sm text-muted">
            Chưa có mẫu? <button type="button" className="text-primary hover:underline" onClick={downloadTemplate}>Tải mẫu Excel</button> — mỗi dòng một câu; xem hướng dẫn trong sheet “huong_dan”. <Link to="/sets" className={buttonVariants({ variant: 'link', size: 'sm' })}>Về kho bộ đề</Link>
          </p>
        ) : null}
      </div>
      <AssignDialog open={assignOpen} onOpenChange={setAssignOpen} setVersionId={saved?.setVersionId} />
    </>
  )
}
