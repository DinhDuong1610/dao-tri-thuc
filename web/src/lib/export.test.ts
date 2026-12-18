import { describe, expect, it } from 'vitest'
import * as XLSX from '@e965/xlsx'
import { csvBlob, fileSlug, toCsv, xlsxBytes } from './export'

describe('xuất CSV/Excel', () => {
  it('CSV bắt đầu bằng BOM UTF-8, CRLF, thoát dấu phẩy/ngoặc kép', () => {
    const csv = toCsv([['Học sinh', 'Ghi chú'], ['Nguyễn Minh An', 'a, "b"'], ['Lê Gia Huy', null]])
    expect(csv.charCodeAt(0)).toBe(0xfeff)
    expect(csv).toBe('\uFEFFHọc sinh,Ghi chú\r\nNguyễn Minh An,"a, ""b"""\r\nLê Gia Huy,\r\n')
  })

  it('Blob CSV có đúng 3 byte BOM EF BB BF ở đầu', async () => {
    const buf = new Uint8Array(await csvBlob([['Đảo']]).arrayBuffer())
    expect([...buf.slice(0, 3)]).toEqual([0xef, 0xbb, 0xbf])
    expect(new TextDecoder().decode(buf.slice(3))).toBe('Đảo\r\n')
  })

  it('Excel đọc lại đúng chữ tiếng Việt', () => {
    const wb = XLSX.read(xlsxBytes([['Học sinh', 'Điểm'], ['Phạm Thu Hà', 98]]), { type: 'array' })
    const rows = XLSX.utils.sheet_to_json<unknown[]>(wb.Sheets[wb.SheetNames[0]], { header: 1 })
    expect(rows).toEqual([['Học sinh', 'Điểm'], ['Phạm Thu Hà', 98]])
  })

  it('tên file bỏ dấu', () => {
    expect(fileSlug('Lớp 8A1 (demo) — Ôn tập')).toBe('lop-8a1-demo-on-tap')
  })
})
