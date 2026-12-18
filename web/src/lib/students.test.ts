import { describe, expect, it } from 'vitest'
import { parseStudentList } from './students'

describe('danh sách học sinh', () => {
  it('mỗi dòng một tên, bỏ số thứ tự và dòng trống', () => {
    const r = parseStudentList('1. Trần Minh Khôi\n\n2) Lê Thu Trang\n  Hồ   Nhật  Minh  ')
    expect(r.errors).toEqual([])
    expect(r.students.map((s) => s.displayName)).toEqual(['Trần Minh Khôi', 'Lê Thu Trang', 'Hồ Nhật Minh'])
  })

  it('dán từ Excel (tab, cột STT)', () => {
    const r = parseStudentList('1\tTrần Minh Khôi\n2\tLê Thu Trang')
    expect(r.students.map((s) => s.displayName)).toEqual(['Trần Minh Khôi', 'Lê Thu Trang'])
  })

  it('CSV có tiêu đề ho_ten,ten_dang_nhap', () => {
    const r = parseStudentList('\uFEFFho_ten,ten_dang_nhap\nTrần Minh Khôi,khoi.tran\nLê Thu Trang,')
    expect(r.errors).toEqual([])
    expect(r.students).toEqual([
      { displayName: 'Trần Minh Khôi', username: 'khoi.tran', line: 2 },
      { displayName: 'Lê Thu Trang', username: undefined, line: 3 },
    ])
  })

  it('cảnh báo trùng tên, lỗi vượt 16', () => {
    const r = parseStudentList('An Bình\nan bình', 15)
    expect(r.warnings[0]).toContain('trùng tên')
    expect(r.errors[0]).toContain('vượt giới hạn 16')
  })

  it('tên đăng nhập sai định dạng, tên quá ngắn', () => {
    const r = parseStudentList('ho_ten,ten_dang_nhap\nA,X Y')
    expect(r.errors).toHaveLength(2)
  })
})
