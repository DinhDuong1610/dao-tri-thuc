/**
 * Bảng tính soạn đề (Excel .xlsx hoặc CSV UTF-8) → file bộ đề JSON.
 * Cột và quy tắc giống tools/content/csv_to_set.py (T-601): một dòng một câu,
 * dòng đầu của yêu cầu ghi ma_yeu_cau/ten_yeu_cau/dot/thu_tu, các dòng sau để trống.
 * Khác bản Python: gom mọi lỗi theo dòng thay vì dừng ở lỗi đầu, và đọc thêm sheet "thong_tin".
 */
import * as XLSX from '@e965/xlsx'
import Papa from 'papaparse'
import type { ContentIssue, Question, QuestionSet, Requirement, SetStatus } from './types'
import { validateQuestionSet } from './validate'

export const SHEET_COLUMNS = [
  'ma_yeu_cau', 'ten_yeu_cau', 'dot', 'thu_tu', 'ma_cau', 'vai_tro', 'dang_cau',
  'de_bai', 'ma_python', 'lua_chon_a', 'lua_chon_b', 'lua_chon_c', 'lua_chon_d',
  'dap_an', 'hien_thi_dap_an', 'loi_giai', 'bo_qua_hoa_thuong', 'gop_khoang_trang',
] as const
export type SheetColumn = (typeof SHEET_COLUMNS)[number]
const REQUIRED_COLUMNS: SheetColumn[] = ['ma_yeu_cau', 'ma_cau', 'vai_tro', 'dang_cau', 'de_bai', 'dap_an', 'loi_giai']
const IGNORED_PREFIX = 'ghi_chu'
export const QUESTION_SHEET = 'cau_hoi'
export const META_SHEET = 'thong_tin'
export const GUIDE_SHEET = 'huong_dan'

const ROLES: Record<string, Question['role']> = { goc: 'original', original: 'original', bienthe: 'variant', variant: 'variant' }
const KINDS: Record<string, Question['kind']> = {
  chon: 'singleChoice', chon1: 'singleChoice', chonmot: 'singleChoice', tracnghiem: 'singleChoice', singlechoice: 'singleChoice',
  dungsai: 'trueFalse', truefalse: 'trueFalse',
  ngan: 'shortAnswer', traloingan: 'shortAnswer', shortanswer: 'shortAnswer',
}
const TRUE_FALSE: Record<string, boolean> = { dung: true, d: true, true: true, sai: false, s: false, false: false }
const FLAGS: Record<string, boolean> = { '': false, khong: false, false: false, '0': false, co: true, x: true, true: true, '1': true }
const STATUSES: Record<string, SetStatus> = {
  draft: 'draft', nhap: 'draft', synthetic: 'synthetic', tonghop: 'synthetic', thu: 'synthetic',
  approved: 'approved', daduyet: 'approved', duyet: 'approved',
}

/** Bỏ dấu, khoảng trắng, gạch để so giá trị người dùng gõ: 'Biến thể' → 'bienthe'. */
export function key(text: string): string {
  const t = text.trim().toLowerCase().replaceAll('đ', 'd').normalize('NFD').replace(/\p{M}/gu, '')
  return t.replace(/[\s_/-]+/g, '')
}

/** NFC, bỏ khoảng trắng hai đầu, đổi xuống dòng Windows thành \n. */
export function clean(text: string): string {
  return text.replace(/\r\n?/g, '\n').normalize('NFC').trim()
}

/** Giữ thụt lề Python; chỉ bỏ dòng trống đầu và khoảng trắng cuối. */
export function cleanCode(text: string): string {
  const lines = text.replace(/\r\n?/g, '\n').normalize('NFC').split('\n').map((l) => l.trimEnd())
  while (lines.length && !lines[0]) lines.shift()
  return lines.join('\n').trimEnd()
}

/** Tách đáp án ngắn bằng '|'; viết '\|' khi đáp án chứa dấu '|'. */
export function splitAnswers(text: string): string[] {
  return text.split(/(?<!\\)\|/).map((p) => clean(p.replaceAll('\\|', '|')))
}

export function columnLetter(index: number): string {
  let n = index + 1
  let s = ''
  while (n > 0) {
    const r = (n - 1) % 26
    s = String.fromCharCode(65 + r) + s
    n = Math.floor((n - 1) / 26)
  }
  return s
}

export interface SheetRow {
  line: number
  values: Record<SheetColumn, string>
}

export interface SheetIssue {
  /** 'SHEET' = lỗi đọc bảng tính; còn lại là mã của validator (giống validate.py). */
  code: 'SHEET' | ContentIssue['code']
  message: string
  line?: number
  column?: string
  /** Chữ cột Excel (A, B, …) nếu biết. */
  cell?: string
  path?: string
}

export interface SetMeta {
  code: string
  title: string
  grade: string
  passThreshold: string
  version: string
  rewardScopeId: string
  status: SetStatus
  mandatory: string
  approvedBy: string
  approvedAt: string
}

export const EMPTY_META: SetMeta = {
  code: '', title: '', grade: '', passThreshold: '', version: '1', rewardScopeId: '',
  status: 'approved', mandatory: '', approvedBy: '', approvedAt: '',
}

export interface ParsedSheet {
  headers: string[]
  rows: SheetRow[]
  meta: Partial<SetMeta>
  issues: SheetIssue[]
}

const META_KEYS: Record<string, keyof SetMeta> = {
  mabode: 'code', code: 'code', tenbode: 'title', title: 'title', khoi: 'grade', grade: 'grade',
  nguongdat: 'passThreshold', passthreshold: 'passThreshold', phienban: 'version', version: 'version',
  maphamvithuong: 'rewardScopeId', rewardscopeid: 'rewardScopeId', trangthai: 'status', status: 'status',
  yeucaubatbuoc: 'mandatory', mandatory: 'mandatory', nguoiduyet: 'approvedBy', approvedby: 'approvedBy',
  ngayduyet: 'approvedAt', approvedat: 'approvedAt',
}

function cellText(value: unknown): string {
  if (value instanceof Date) {
    const p = (n: number) => String(n).padStart(2, '0')
    return `${value.getFullYear()}-${p(value.getMonth() + 1)}-${p(value.getDate())}`
  }
  return value == null ? '' : String(value)
}

function fromGrid(grid: unknown[][], issues: SheetIssue[]): Pick<ParsedSheet, 'headers' | 'rows'> {
  const headers = (grid[0] ?? []).map((h) => cellText(h).replace(/^\uFEFF/, '').trim())
  const unknown = headers.filter((h) => h && !(SHEET_COLUMNS as readonly string[]).includes(h) && !h.startsWith(IGNORED_PREFIX))
  if (unknown.length) {
    issues.push({ code: 'SHEET', line: 1, message: `Dòng 1: cột lạ ${unknown.join(', ')}. Cột hợp lệ: ${SHEET_COLUMNS.join(', ')} (cột bắt đầu bằng '${IGNORED_PREFIX}' được bỏ qua).` })
  }
  const missing = REQUIRED_COLUMNS.filter((c) => !headers.includes(c)).sort()
  if (missing.length) issues.push({ code: 'SHEET', line: 1, message: `Dòng 1: thiếu cột ${missing.join(', ')}.` })
  const rows: SheetRow[] = []
  grid.slice(1).forEach((cells, i) => {
    const values = Object.fromEntries(SHEET_COLUMNS.map((c) => {
      const idx = headers.indexOf(c)
      return [c, idx >= 0 ? cellText(cells[idx]) : '']
    })) as Record<SheetColumn, string>
    if (Object.values(values).some((v) => v.trim())) rows.push({ line: i + 2, values })
  })
  if (!rows.length && !issues.length) issues.push({ code: 'SHEET', message: 'Bảng tính không có câu nào.' })
  return { headers, rows }
}

function readMeta(grid: unknown[][]): Partial<SetMeta> {
  const meta: Partial<SetMeta> = {}
  for (const [k, v] of grid) {
    const field = META_KEYS[key(cellText(k))]
    if (!field) continue
    const text = clean(cellText(v))
    if (field === 'status') {
      const status = STATUSES[key(text)]
      if (status) meta.status = status
    } else {
      meta[field] = text
    }
  }
  return meta
}

/** Đọc CSV UTF-8 (có/không BOM, dấu phẩy hoặc chấm phẩy như Excel vùng Việt Nam). */
export function parseCsv(bytes: ArrayBuffer | Uint8Array): ParsedSheet {
  const issues: SheetIssue[] = []
  let text: string
  try {
    text = new TextDecoder('utf-8', { fatal: true }).decode(bytes)
  } catch {
    return { headers: [], rows: [], meta: {}, issues: [{ code: 'SHEET', message: "File không phải UTF-8. Trong Excel chọn Lưu thành 'CSV UTF-8 (Comma delimited)'." }] }
  }
  text = text.replace(/^\uFEFF/, '')
  const first = text.split('\n', 1)[0]
  const delimiter = (first.match(/;/g)?.length ?? 0) > (first.match(/,/g)?.length ?? 0) ? ';' : ','
  const parsed = Papa.parse<string[]>(text, { delimiter, skipEmptyLines: false })
  const grid = parsed.data.filter((r, i) => i === 0 || r.length > 1 || (r[0] ?? '') !== '')
  return { ...fromGrid(grid, issues), meta: {}, issues }
}

/** Đọc workbook Excel: sheet "cau_hoi" (hoặc sheet đầu), sheet "thong_tin" (nếu có). */
export function parseWorkbook(bytes: ArrayBuffer | Uint8Array): ParsedSheet {
  const issues: SheetIssue[] = []
  let wb: XLSX.WorkBook
  try {
    wb = XLSX.read(bytes, { type: 'array', cellDates: true })
  } catch {
    return { headers: [], rows: [], meta: {}, issues: [{ code: 'SHEET', message: 'Không đọc được file Excel. Em lưu lại dạng .xlsx rồi thử lại.' }] }
  }
  const byKey = (name: string) => wb.SheetNames.find((n) => key(n) === key(name))
  const questionName = byKey(QUESTION_SHEET) ?? wb.SheetNames.find((n) => ![key(META_SHEET), key(GUIDE_SHEET)].includes(key(n)))
  if (!questionName) {
    return { headers: [], rows: [], meta: {}, issues: [{ code: 'SHEET', message: `Không thấy sheet "${QUESTION_SHEET}".` }] }
  }
  const grid = XLSX.utils.sheet_to_json<unknown[]>(wb.Sheets[questionName], { header: 1, raw: false, defval: '', blankrows: true })
  const metaName = byKey(META_SHEET)
  const meta = metaName ? readMeta(XLSX.utils.sheet_to_json<unknown[]>(wb.Sheets[metaName], { header: 1, raw: true, defval: '' })) : {}
  return { ...fromGrid(grid, issues), meta, issues }
}

export function parseSheetFile(name: string, bytes: ArrayBuffer | Uint8Array): ParsedSheet {
  return /\.csv$/i.test(name) ? parseCsv(bytes) : parseWorkbook(bytes)
}

class RowError extends Error {
  constructor(public line: number, public column: SheetColumn | undefined, message: string) {
    super(message)
  }
}

function toInt(text: string, line: number, column: SheetColumn): number {
  const t = clean(text)
  if (!/^[+-]?\d+$/.test(t)) throw new RowError(line, column, `Dòng ${line}, cột ${column}: phải là số nguyên, đang là '${text}'.`)
  return Number.parseInt(t, 10)
}

function buildQuestion(line: number, row: Record<SheetColumn, string>): Question {
  const need = (column: SheetColumn) => {
    const value = clean(row[column])
    if (!value) throw new RowError(line, column, `Dòng ${line}: cột ${column} không được để trống.`)
    return value
  }
  const role = ROLES[key(row.vai_tro)]
  if (!role) throw new RowError(line, 'vai_tro', `Dòng ${line}, cột vai_tro: dùng 'gốc' hoặc 'biến thể'.`)
  const kind = KINDS[key(row.dang_cau)]
  if (!kind) throw new RowError(line, 'dang_cau', `Dòng ${line}, cột dang_cau: dùng 'chọn', 'đúng sai' hoặc 'ngắn'.`)
  const code = need('ma_cau')
  const prompt = need('de_bai')
  const codeBlock = cleanCode(row.ma_python)
  const answer = need('dap_an')
  const display = clean(row.hien_thi_dap_an)
  const extra = { ...(codeBlock ? { codeBlock } : {}) }
  let question: Question
  if (kind === 'singleChoice') {
    const options = (['a', 'b', 'c', 'd'] as const)
      .filter((l) => clean(row[`lua_chon_${l}`]))
      .map((l) => ({ id: l, text: clean(row[`lua_chon_${l}`]) }))
    question = { code, role, kind, prompt, ...extra, options, correctOptionId: answer.toLowerCase(), explanation: '' }
  } else if (kind === 'trueFalse') {
    const value = TRUE_FALSE[key(answer)]
    if (value === undefined) throw new RowError(line, 'dap_an', `Dòng ${line}, cột dap_an: câu đúng/sai chỉ ghi 'Đúng' hoặc 'Sai'.`)
    question = { code, role, kind, prompt, ...extra, correctAnswer: value, explanation: '' }
  } else {
    const flags: Record<string, boolean> = {}
    for (const column of ['bo_qua_hoa_thuong', 'gop_khoang_trang'] as const) {
      const flag = FLAGS[key(row[column])]
      if (flag === undefined) throw new RowError(line, column, `Dòng ${line}, cột ${column}: để trống hoặc ghi 'có'.`)
      flags[column] = flag
    }
    question = {
      code, role, kind, prompt, ...extra,
      acceptedAnswers: splitAnswers(row.dap_an), trimEdges: true,
      ignoreCase: flags.bo_qua_hoa_thuong, collapseSpaces: flags.gop_khoang_trang, explanation: '',
    }
  }
  // Giữ thứ tự khóa như csv_to_set.py: answerDisplay rồi explanation.
  const rest: Partial<Question> = { ...question }
  delete rest.explanation
  return { ...rest, ...(display ? { answerDisplay: display } : {}), explanation: need('loi_giai') } as Question
}

export interface BuildResult {
  set?: QuestionSet
  issues: SheetIssue[]
}

/** (i yêu cầu, j câu) → số dòng bảng tính. */
type LineMap = Map<string, number>

function buildRequirements(rows: SheetRow[], lines: LineMap, issues: SheetIssue[]): Requirement[] {
  const requirements: Requirement[] = []
  let current: Requirement | undefined
  // Dòng mở yêu cầu bị lỗi → bỏ qua các dòng tiếp theo của yêu cầu đó (tránh lỗi dây chuyền).
  let skipping = false
  for (const { line, values } of rows) {
    const code = clean(values.ma_yeu_cau)
    const opening = Boolean(code) && (!current || code !== current.code || skipping)
    try {
      if (opening) {
        skipping = false
        if (requirements.some((r) => r.code === code)) {
          throw new RowError(line, 'ma_yeu_cau', `Dòng ${line}: yêu cầu '${code}' đã xuất hiện ở trên; các câu của một yêu cầu phải nằm liền nhau.`)
        }
        const title = clean(values.ten_yeu_cau)
        if (!title) throw new RowError(line, 'ten_yeu_cau', `Dòng ${line}: dòng đầu của yêu cầu phải có ten_yeu_cau.`)
        current = { code, title, waveGroup: toInt(values.dot, line, 'dot'), order: toInt(values.thu_tu, line, 'thu_tu'), questions: [] }
        requirements.push(current)
      } else if (skipping) {
        continue
      } else if (!current) {
        throw new RowError(line, 'ma_yeu_cau', `Dòng ${line}: dòng đầu tiên phải có ma_yeu_cau.`)
      } else {
        // Dòng sau của cùng yêu cầu để trống tên/đợt/thứ tự; nếu ghi thì phải khớp.
        for (const [column, field] of [['ten_yeu_cau', 'title'], ['dot', 'waveGroup'], ['thu_tu', 'order']] as const) {
          const text = clean(values[column])
          if (text && String(current[field]) !== text) {
            throw new RowError(line, column, `Dòng ${line}, cột ${column}: khác dòng đầu của yêu cầu '${current.code}'. Để trống hoặc ghi giống.`)
          }
        }
      }
      const req = current as Requirement
      lines.set(`${requirements.length - 1}:${req.questions.length}`, line)
      req.questions.push(buildQuestion(line, values))
    } catch (error) {
      if (!(error instanceof RowError)) throw error
      issues.push({ code: 'SHEET', line: error.line, column: error.column, message: error.message })
      if (!current || (opening && requirements[requirements.length - 1] !== current) || (opening && current.code !== code)) skipping = true
    }
  }
  return requirements
}

function metaIssue(message: string, column: string): SheetIssue {
  return { code: 'SHEET', column, message }
}

/** Ghép dòng câu hỏi + thông tin bộ đề thành QuestionSet. Có lỗi đọc thì không trả set. */
export function buildSet(parsed: ParsedSheet, meta: SetMeta): BuildResult & { lines: LineMap } {
  const lines: LineMap = new Map()
  const issues: SheetIssue[] = [...parsed.issues]
  if (issues.length) return { issues, lines }
  const requirements = buildRequirements(parsed.rows, lines, issues)
  const int = (text: string, label: string, column: string, min = 1): number | undefined => {
    const t = text.trim()
    if (!/^\d+$/.test(t) || Number(t) < min) {
      issues.push(metaIssue(`Thông tin bộ đề: ${label} phải là số nguyên từ ${min} trở lên.`, column))
      return undefined
    }
    return Number(t)
  }
  const code = clean(meta.code)
  const title = clean(meta.title)
  if (!code) issues.push(metaIssue('Thông tin bộ đề: thiếu mã bộ đề.', 'ma_bo_de'))
  if (!title) issues.push(metaIssue('Thông tin bộ đề: thiếu tên bộ đề.', 'ten_bo_de'))
  const grade = int(meta.grade, 'khối lớp', 'khoi')
  const passThreshold = int(meta.passThreshold, 'ngưỡng đạt', 'nguong_dat')
  const version = int(meta.version || '1', 'phiên bản', 'phien_ban')
  if (requirements.length) {
    const used = new Set(requirements.map((r) => r.waveGroup))
    const groups = Math.max(...used)
    const gaps = Array.from({ length: groups }, (_, i) => i + 1).filter((g) => !used.has(g))
    if (Math.min(...used) < 1) issues.push({ code: 'SHEET', column: 'dot', message: 'Cột dot phải từ 1 trở lên.' })
    else if (gaps.length) issues.push({ code: 'SHEET', column: 'dot', message: `Cột dot phải đánh số liên tục từ 1 (1, 2, 3…); đang thiếu đợt ${gaps.join(', ')}.` })
  }
  if (issues.length || grade === undefined || passThreshold === undefined || version === undefined) return { issues, lines }
  const groups = Math.max(...requirements.map((r) => r.waveGroup))
  const approval = meta.approvedBy.trim() || meta.approvedAt.trim()
    ? { approval: { approvedBy: clean(meta.approvedBy), approvedAt: clean(meta.approvedAt) } }
    : {}
  // Thứ tự khóa giống csv_to_set.py (approval trước requirements).
  const set: QuestionSet = {
    schemaVersion: 1,
    code,
    rewardScopeId: clean(meta.rewardScopeId) || code,
    title,
    subject: 'python',
    grade,
    version,
    passThreshold,
    waveGroupSizes: Array.from({ length: groups }, (_, g) => requirements.filter((r) => r.waveGroup === g + 1).length),
    mandatoryRequirementCodes: meta.mandatory.split(',').map((m) => m.trim()).filter(Boolean),
    status: meta.status,
    ...approval,
    requirements,
  }
  return { set, issues, lines }
}

const PATH_COLUMNS: Record<string, SheetColumn> = {
  prompt: 'de_bai', explanation: 'loi_giai', codeBlock: 'ma_python', answerDisplay: 'hien_thi_dap_an',
  correctOptionId: 'dap_an', correctAnswer: 'dap_an', acceptedAnswers: 'dap_an', role: 'vai_tro', kind: 'dang_cau',
}

/** Đổi đường dẫn lỗi validator thành dòng/cột bảng tính (giống csv_line của Python, thêm cột). */
export function locate(path: string, lines: LineMap, headers: string[]): Pick<SheetIssue, 'line' | 'column' | 'cell'> {
  const m = /^requirements\[(\d+)\](?:\.questions\[(\d+)\])?(?:\.(\w+))?(?:\[(\d+)\])?(?:\.(\w+))?/.exec(path)
  if (!m) return {}
  const i = Number(m[1])
  const hasQuestion = m[2] !== undefined
  const line = lines.get(`${i}:${hasQuestion ? Number(m[2]) : 0}`)
  let column: SheetColumn | undefined
  const field = m[3]
  if (hasQuestion) {
    if (field === 'code') column = 'ma_cau'
    else if (field === 'options') {
      column = m[4] !== undefined ? (`lua_chon_${['a', 'b', 'c', 'd'][Number(m[4])] ?? 'a'}` as SheetColumn) : 'lua_chon_a'
    } else if (field) column = PATH_COLUMNS[field]
  } else if (field) {
    column = ({ code: 'ma_yeu_cau', title: 'ten_yeu_cau', waveGroup: 'dot', order: 'thu_tu', questions: 'ma_yeu_cau' } as Record<string, SheetColumn>)[field]
  }
  const idx = column ? headers.indexOf(column) : -1
  return { line, column, cell: idx >= 0 && line ? `${columnLetter(idx)}${line}` : undefined }
}

const META_PATH_COLUMNS: Record<string, string> = {
  passThreshold: 'nguong_dat', waveGroupSizes: 'dot', mandatoryRequirementCodes: 'yeu_cau_bat_buoc',
  approval: 'nguoi_duyet / ngay_duyet', title: 'ten_bo_de', code: 'ma_bo_de', grade: 'khoi', version: 'phien_ban',
}

export interface ImportCheck {
  set?: QuestionSet
  issues: SheetIssue[]
}

/** Toàn bộ bước: đọc bảng tính → JSON → validate, lỗi gắn dòng/cột. */
export function checkSheet(parsed: ParsedSheet, meta: SetMeta): ImportCheck {
  const built = buildSet(parsed, meta)
  if (!built.set) return { issues: built.issues }
  const issues = validateQuestionSet(built.set).map<SheetIssue>((e) => {
    const where = locate(e.path, built.lines, parsed.headers)
    const top = e.path.split(/[.[]/)[0]
    return { ...e, ...where, column: where.column ?? META_PATH_COLUMNS[top] }
  })
  return { set: built.set, issues }
}

/** Mẫu Excel tải về: sheet câu hỏi, sheet thông tin bộ đề, sheet hướng dẫn. */
export function buildTemplateWorkbook(): Uint8Array {
  const wb = XLSX.utils.book_new()
  const rows: string[][] = [
    [...SHEET_COLUMNS],
    ['r01-index', 'Lấy phần tử theo chỉ số', '1', '1', 'q01', 'gốc', 'ngắn', 'Lệnh sau in ra giá trị nào?', 'a = [10, 20, 30]\nprint(a[1])', '', '', '', '', '20', '', 'Chỉ số bắt đầu từ 0 nên a[1] là phần tử thứ hai: 20.', '', ''],
    ['', '', '', '', 'q01v1', 'biến thể', 'chọn', 'Chọn kết quả được in ra.', 'b = [5, 6, 7]\nprint(b[0])', '6', '5', '7', '', 'b', '', 'b[0] là phần tử đầu tiên của danh sách: 5.', '', ''],
    ['', '', '', '', 'q01v2', 'biến thể', 'đúng sai', 'Lệnh sau in ra 9. Đúng hay sai?', 'c = [8, 9]\nprint(c[2])', '', '', '', '', 'Sai', '', 'Danh sách c chỉ có chỉ số 0 và 1; c[2] gây lỗi IndexError nên không in ra 9.', '', ''],
  ]
  const ws = XLSX.utils.aoa_to_sheet(rows)
  ws['!cols'] = SHEET_COLUMNS.map((c) => ({ wch: ['de_bai', 'ma_python', 'loi_giai'].includes(c) ? 40 : 14 }))
  XLSX.utils.book_append_sheet(wb, ws, QUESTION_SHEET)
  const meta = XLSX.utils.aoa_to_sheet([
    ['truong', 'gia_tri', 'ghi_chu'],
    ['ma_bo_de', 'py-lists', 'Chữ thường, không dấu, gạch nối'],
    ['ten_bo_de', 'Danh sách trong Python', 'Tối đa 24 ký tự cho dễ đọc'],
    ['khoi', '8', 'Khối lớp'],
    ['nguong_dat', '1', 'Số yêu cầu cần đạt để qua bộ đề'],
    ['phien_ban', '1', 'Tăng khi sửa đề đã giao'],
    ['trang_thai', 'đã duyệt', 'nháp / tổng hợp / đã duyệt'],
    ['yeu_cau_bat_buoc', '', 'Mã yêu cầu, cách nhau bằng dấu phẩy'],
    ['nguoi_duyet', 'PM', 'Bắt buộc khi đã duyệt'],
    ['ngay_duyet', '2026-12-01', 'YYYY-MM-DD'],
  ])
  meta['!cols'] = [{ wch: 18 }, { wch: 28 }, { wch: 40 }]
  XLSX.utils.book_append_sheet(wb, meta, META_SHEET)
  const guide = XLSX.utils.aoa_to_sheet([
    ['Hướng dẫn nhanh'],
    ['Mỗi dòng là một câu. Dòng đầu của mỗi yêu cầu ghi ma_yeu_cau, ten_yeu_cau, dot, thu_tu; các dòng sau để trống.'],
    ['vai_tro: gốc | biến thể. Mỗi yêu cầu đúng 1 câu gốc và ít nhất 2 biến thể.'],
    ['dang_cau: chọn (2–4 lựa chọn a–d, dap_an là chữ a–d) | đúng sai (dap_an Đúng/Sai) | ngắn (nhiều đáp án cách nhau bằng |).'],
    ['Cột bắt đầu bằng ghi_chu được bỏ qua. Lưu dạng .xlsx hoặc CSV UTF-8.'],
  ])
  guide['!cols'] = [{ wch: 110 }]
  XLSX.utils.book_append_sheet(wb, guide, GUIDE_SHEET)
  return XLSX.write(wb, { type: 'array', bookType: 'xlsx' }) as Uint8Array
}
