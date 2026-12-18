import * as XLSX from '@e965/xlsx'

export type Cell = string | number | boolean | null | undefined
const BOM = '\uFEFF'

function escapeCsv(value: Cell): string {
  const text = value == null ? '' : String(value)
  return /[",\r\n]/.test(text) || /^\s|\s$/.test(text) ? `"${text.replaceAll('"', '""')}"` : text
}

/** CSV UTF-8 có BOM để Excel đọc đúng tiếng Việt; xuống dòng CRLF. */
export function toCsv(rows: Cell[][]): string {
  return BOM + rows.map((r) => r.map(escapeCsv).join(',')).join('\r\n') + '\r\n'
}

export function csvBlob(rows: Cell[][]): Blob {
  return new Blob([toCsv(rows)], { type: 'text/csv;charset=utf-8' })
}

export function xlsxBytes(rows: Cell[][], sheetName = 'bao_cao'): Uint8Array {
  const wb = XLSX.utils.book_new()
  const ws = XLSX.utils.aoa_to_sheet(rows.map((r) => r.map((c) => (c == null ? '' : c))))
  XLSX.utils.book_append_sheet(wb, ws, sheetName.slice(0, 31))
  return XLSX.write(wb, { type: 'array', bookType: 'xlsx' }) as Uint8Array
}

export function downloadBlob(blob: Blob, fileName: string) {
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = fileName
  document.body.appendChild(a)
  a.click()
  a.remove()
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}

export function downloadCsv(rows: Cell[][], baseName: string) {
  downloadBlob(csvBlob(rows), `${baseName}.csv`)
}

export function downloadXlsx(rows: Cell[][], baseName: string) {
  downloadBlob(
    new Blob([xlsxBytes(rows) as BlobPart], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }),
    `${baseName}.xlsx`,
  )
}

/** Tên file an toàn: bỏ dấu, ký tự lạ. */
export function fileSlug(text: string): string {
  return text.toLowerCase().replaceAll('đ', 'd').normalize('NFD').replace(/\p{M}/gu, '').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '') || 'bao-cao'
}
