import { useState } from 'react'
import { Link } from 'react-router'
import { BookOpenCheck, CheckCircle2, FileUp, FlaskConical, Send } from 'lucide-react'
import { useApi } from '@/api/context'
import { useAsync } from '@/hooks/useAsync'
import { PageHeader } from '@/components/page'
import { AssignDialog } from '@/components/AssignDialog'
import { Button, buttonVariants } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { Badge } from '@/components/ui/badge'
import { Table, TBody, TD, TH, THead, TR } from '@/components/ui/table'
import { TableSkeleton } from '@/components/ui/skeleton'
import { EmptyState, ErrorState } from '@/components/states'
import { formatDate, truncate } from '@/lib/format'

export function SetsPage() {
  const api = useApi()
  const { data, error, loading, reload } = useAsync(() => api.getSets(), [api])
  const [assign, setAssign] = useState<string | null>(null)

  return (
    <>
      <PageHeader
        title="Bộ đề"
        description="Bộ đề đã duyệt (PM duyệt ngoài web). Mỗi lần nhập là một phiên bản; không sửa đề trên web."
        crumbs={[{ label: 'Tổng quan', to: '/' }, { label: 'Bộ đề' }]}
        actions={<Link to="/sets/import" className={buttonVariants()}><FileUp className="size-4" /> Nhập file</Link>}
      />
      <Card>
        {error ? (
          <ErrorState error={error} onRetry={reload} />
        ) : loading || !data ? (
          <div className="p-5"><TableSkeleton rows={4} cols={6} /></div>
        ) : data.length === 0 ? (
          <EmptyState
            illustration="empty-sets"
            icon={BookOpenCheck}
            title="Chưa có bộ đề"
            description="Tải mẫu Excel, soạn đề, gửi PM duyệt rồi nhập file vào đây."
            action={<Link to="/sets/import" className={buttonVariants()}><FileUp className="size-4" /> Nhập file</Link>}
          />
        ) : (
          <Table>
            <THead>
              <TR className="hover:bg-transparent">
                <TH className="pl-5">Tên bộ đề</TH>
                <TH>Mã</TH>
                <TH>Phiên bản</TH>
                <TH className="text-right">Yêu cầu / câu</TH>
                <TH>Ngày nhập</TH>
                <TH>Trạng thái</TH>
                <TH className="pr-5 text-right">Thao tác</TH>
              </TR>
            </THead>
            <TBody>
              {data.flatMap((s) =>
                [...s.versions].sort((a, b) => b.versionNo - a.versionNo).map((v, i) => (
                  <TR key={v.setVersionId} className={i > 0 ? 'text-muted' : undefined}>
                    <TD className="pl-5 font-medium" title={s.title}>{i === 0 ? truncate(s.title, 32) : <span className="pl-4 text-[13px]">phiên bản cũ</span>}</TD>
                    <TD className="font-mono text-[13px]">{s.code}</TD>
                    <TD className="tabular">v{v.versionNo}</TD>
                    <TD className="tabular text-right">{v.requirementCount} / {v.questionCount}</TD>
                    <TD>{formatDate(v.importedAt)}</TD>
                    <TD>
                      {v.status === 'approved' ? (
                        <Badge tone="success" icon={<CheckCircle2 />}>Đã duyệt</Badge>
                      ) : (
                        <Badge tone="info" icon={<FlaskConical />} title="Bộ đề tổng hợp để dùng thử">Đề thử</Badge>
                      )}
                    </TD>
                    <TD className="pr-5 text-right">
                      <Button size="sm" variant={i === 0 ? 'primary' : 'outline'} onClick={() => setAssign(v.setVersionId)}>
                        <Send /> Giao
                      </Button>
                    </TD>
                  </TR>
                )),
              )}
            </TBody>
          </Table>
        )}
      </Card>
      <AssignDialog open={Boolean(assign)} onOpenChange={(v) => !v && setAssign(null)} setVersionId={assign ?? undefined} />
    </>
  )
}
