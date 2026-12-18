import { describe, expect, it } from 'vitest'
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import * as XLSX from '@e965/xlsx'
import { buildTemplateWorkbook, checkSheet, columnLetter, EMPTY_META, key, parseCsv, parseWorkbook, SHEET_COLUMNS, splitAnswers, type SetMeta } from './sheet'
import { validateQuestionSet } from './validate'

const FIX = resolve(import.meta.dirname, '__fixtures__')
const bytes = (name: string) => new Uint8Array(readFileSync(resolve(FIX, name)))

const listsMeta: SetMeta = {
  ...EMPTY_META, code: 'py-lists', title: 'Danh sách (list) trong Python', grade: '8', passThreshold: '4', version: '1', status: 'synthetic',
}

function workbook(rows: string[][], meta?: unknown[][]): Uint8Array {
  const wb = XLSX.utils.book_new()
  XLSX.utils.book_append_sheet(wb, XLSX.utils.aoa_to_sheet(rows), 'cau_hoi')
  if (meta) XLSX.utils.book_append_sheet(wb, XLSX.utils.aoa_to_sheet(meta), 'thong_tin')
  return XLSX.write(wb, { type: 'array', bookType: 'xlsx' }) as Uint8Array
}

describe('bảng tính → JSON (port csv_to_set.py)', () => {
  it('CSV demo-python-lists cho đúng file JSON mà csv_to_set.py đã sinh (T-601)', () => {
    const parsed = parseCsv(bytes('demo-python-lists.csv'))
    expect(parsed.issues).toEqual([])
    const result = checkSheet(parsed, listsMeta)
    expect(result.issues).toEqual([])
    expect(JSON.stringify(result.set)).toBe(JSON.stringify(JSON.parse(readFileSync(resolve(FIX, 'demo-python-lists.json'), 'utf-8'))))
  })

  it('CSV chấm phẩy (Excel vùng Việt Nam) cũng đọc được', () => {
    const text = new TextDecoder().decode(bytes('vi-du-5-cau.csv'))
    const rows = Papa_like_semicolon(text)
    const parsed = parseCsv(new TextEncoder().encode(rows))
    expect(parsed.issues).toEqual([])
    expect(parsed.rows).toHaveLength(5)
  })

  it('CSV không phải UTF-8 báo lỗi rõ ràng', () => {
    const parsed = parseCsv(new Uint8Array([0x6d, 0x61, 0xff, 0xfe, 0x0a]))
    expect(parsed.issues[0].message).toContain('UTF-8')
  })

  it('mẫu Excel tải về đọc lại được và hợp lệ (gồm sheet thong_tin)', () => {
    const parsed = parseWorkbook(buildTemplateWorkbook())
    expect(parsed.headers).toEqual([...SHEET_COLUMNS])
    expect(parsed.meta).toMatchObject({ code: 'py-lists', grade: '8', status: 'approved', approvedBy: 'PM', approvedAt: '2026-12-01' })
    const result = checkSheet(parsed, { ...EMPTY_META, ...parsed.meta })
    expect(result.issues).toEqual([])
    expect(result.set?.requirements[0].questions.map((q) => q.kind)).toEqual(['shortAnswer', 'singleChoice', 'trueFalse'])
    expect(result.set?.requirements[0].questions[0].codeBlock).toBe('a = [10, 20, 30]\nprint(a[1])')
    expect(validateQuestionSet(result.set)).toEqual([])
  })

  it('lỗi validator gắn dòng/cột/ô Excel', () => {
    const header = [...SHEET_COLUMNS]
    const row = (o: Partial<Record<(typeof SHEET_COLUMNS)[number], string>>) => SHEET_COLUMNS.map((c) => o[c] ?? '')
    const data = workbook(
      [
        header,
        row({ ma_yeu_cau: 'r01', ten_yeu_cau: 'Phép nhân', dot: '1', thu_tu: '1', ma_cau: 'q1', vai_tro: 'gốc', dang_cau: 'chọn', de_bai: 'Chọn', lua_chon_a: '6', lua_chon_b: '6', dap_an: 'c', loi_giai: 'Vì 2*3=6.' }),
        row({ ma_cau: 'q1v1', vai_tro: 'biến thể', dang_cau: 'đúng sai', de_bai: 'Đúng hay sai?', dap_an: 'Đúng', loi_giai: 'Đúng.' }),
      ],
      [['ma_bo_de', 'py-x'], ['ten_bo_de', 'Thử'], ['khoi', 7], ['nguong_dat', 1], ['trang_thai', 'tổng hợp']],
    )
    const parsed = parseWorkbook(data)
    const result = checkSheet(parsed, { ...EMPTY_META, ...parsed.meta })
    const byCode = Object.fromEntries(result.issues.map((i) => [i.code, i]))
    expect(byCode.CORRECT_OPTION).toMatchObject({ line: 2, column: 'dap_an', cell: `${columnLetter(SHEET_COLUMNS.indexOf('dap_an'))}2` })
    expect(byCode.DUPLICATE_OPTION_TEXT).toMatchObject({ line: 2, column: 'lua_chon_a' })
    expect(byCode.TOO_FEW_VARIANTS).toMatchObject({ line: 2, column: 'ma_yeu_cau' })
  })

  it('gom nhiều lỗi đọc dòng thay vì dừng ở lỗi đầu', () => {
    const header = [...SHEET_COLUMNS]
    const row = (o: Partial<Record<(typeof SHEET_COLUMNS)[number], string>>) => SHEET_COLUMNS.map((c) => o[c] ?? '')
    const parsed = parseWorkbook(workbook([
      header,
      row({ ma_yeu_cau: 'r01', ten_yeu_cau: 'A', dot: '1', thu_tu: '1', ma_cau: 'q1', vai_tro: 'gốc', dang_cau: 'ngắn', de_bai: 'x', dap_an: '1' }),
      row({ ma_cau: 'q2', vai_tro: 'lạ', dang_cau: 'ngắn', de_bai: 'x', dap_an: '1', loi_giai: 'y' }),
      row({ ma_yeu_cau: 'r02', ten_yeu_cau: 'B', dot: 'hai', thu_tu: '2', ma_cau: 'q3', vai_tro: 'gốc', dang_cau: 'ngắn', de_bai: 'x', dap_an: '1', loi_giai: 'y' }),
      row({ ma_cau: 'q4', vai_tro: 'gốc', dang_cau: 'ngắn', de_bai: 'x', dap_an: '1', loi_giai: 'y' }),
    ]))
    const result = checkSheet(parsed, { ...EMPTY_META, code: 'a', title: 'b', grade: '7', passThreshold: '1' })
    expect(result.set).toBeUndefined()
    expect(result.issues.map((i) => [i.line, i.column])).toEqual([[2, 'loi_giai'], [3, 'vai_tro'], [4, 'dot']])
  })

  it('thiếu cột bắt buộc / cột lạ', () => {
    const parsed = parseWorkbook(workbook([['ma_yeu_cau', 'cot_la'], ['r1', 'x']]))
    expect(parsed.issues.map((i) => i.message).join(' ')).toMatch(/cột lạ cot_la[\s\S]*thiếu cột/)
  })

  it('tiện ích giống Python', () => {
    expect(key(' Biến thể ')).toBe('bienthe')
    expect(key('Đúng sai')).toBe('dungsai')
    expect(splitAnswers('a|b\\|c| d ')).toEqual(['a', 'b|c', 'd'])
    expect(columnLetter(0)).toBe('A')
    expect(columnLetter(27)).toBe('AB')
  })
})

/** Đổi CSV phẩy → chấm phẩy (giữ ô có ngoặc kép) để mô phỏng Excel vùng Việt Nam. */
function Papa_like_semicolon(text: string): string {
  const wb = XLSX.read(text.replace(/^\uFEFF/, ''), { type: 'string', raw: true })
  return '\uFEFF' + XLSX.utils.sheet_to_csv(wb.Sheets[wb.SheetNames[0]], { FS: ';' })
}
