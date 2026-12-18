import Papa from 'papaparse'

export interface StudentDraft {
  displayName: string
  username?: string
  line: number
}

export interface StudentListResult {
  students: StudentDraft[]
  errors: string[]
  warnings: string[]
}

const NAME_HEADERS = ['ho_ten', 'hoten', 'ho va ten', 'họ và tên', 'họ tên', 'ten', 'tên', 'displayname', 'name']
const USER_HEADERS = ['ten_dang_nhap', 'tên đăng nhập', 'username']
const USERNAME_RE = /^[a-z0-9][a-z0-9._]{2,23}$/

/**
 * Đọc danh sách học sinh dán vào (mỗi dòng một tên, có thể có số thứ tự hoặc dán từ Excel)
 * hoặc CSV có tiêu đề ho_ten[,ten_dang_nhap]. Không gửi gì lên server ở bước này.
 */
export function parseStudentList(text: string, existingCount = 0, max = 16): StudentListResult {
  const errors: string[] = []
  const warnings: string[] = []
  const clean = text.replace(/^\uFEFF/, '').replace(/\r\n?/g, '\n')
  const firstLine = clean.split('\n', 1)[0] ?? ''
  const delimiter = firstLine.includes('\t') ? '\t' : (firstLine.match(/;/g)?.length ?? 0) > (firstLine.match(/,/g)?.length ?? 0) ? ';' : ','
  const rows = Papa.parse<string[]>(clean, { delimiter, skipEmptyLines: false }).data
  const header = (rows[0] ?? []).map((h) => h.trim().toLowerCase())
  const nameCol = header.findIndex((h) => NAME_HEADERS.includes(h))
  const userCol = header.findIndex((h) => USER_HEADERS.includes(h))
  const hasHeader = nameCol >= 0
  const students: StudentDraft[] = []
  rows.forEach((cells, i) => {
    if (hasHeader && i === 0) return
    const line = i + 1
    let name: string
    let username: string | undefined
    if (hasHeader) {
      name = cells[nameCol] ?? ''
      username = userCol >= 0 ? cells[userCol]?.trim().toLowerCase() || undefined : undefined
    } else {
      // Bỏ cột số thứ tự khi dán từ Excel ("1<TAB>Nguyễn An") hoặc "1. Nguyễn An".
      const nonEmpty = cells.map((c) => c.trim()).filter(Boolean)
      name = (nonEmpty.length > 1 && /^\d+$/.test(nonEmpty[0]) ? nonEmpty.slice(1) : nonEmpty).join(' ')
      name = name.replace(/^\d+\s*[.)-]\s*/, '')
    }
    name = name.normalize('NFC').replace(/\s+/g, ' ').trim()
    if (!name && !username) return
    if ([...name].length < 2) errors.push(`Dòng ${line}: tên quá ngắn.`)
    else if ([...name].length > 40) errors.push(`Dòng ${line}: tên dài quá 40 ký tự.`)
    else if (/[<>{}\\/@#$%^*=+|~`]/.test(name)) errors.push(`Dòng ${line}: tên có ký tự không hợp lệ.`)
    if (username && !USERNAME_RE.test(username)) errors.push(`Dòng ${line}: tên đăng nhập "${username}" chỉ gồm chữ thường không dấu, số, dấu chấm/gạch dưới (3–24 ký tự).`)
    students.push({ displayName: name, username, line })
  })
  const seen = new Map<string, number>()
  for (const s of students) {
    const k = s.displayName.toLocaleLowerCase('vi')
    if (seen.has(k)) warnings.push(`Dòng ${s.line}: trùng tên với dòng ${seen.get(k)} — hệ thống sẽ thêm số vào tên đăng nhập.`)
    else seen.set(k, s.line)
  }
  const users = students.map((s) => s.username).filter(Boolean)
  if (new Set(users).size !== users.length) errors.push('Có tên đăng nhập bị lặp trong danh sách.')
  if (students.length === 0) errors.push('Chưa có tên học sinh nào.')
  if (existingCount + students.length > max) {
    errors.push(`Lớp có ${existingCount} học sinh; thêm ${students.length} sẽ vượt giới hạn ${max}. Bớt ${existingCount + students.length - max} tên.`)
  }
  return { students, errors, warnings }
}
