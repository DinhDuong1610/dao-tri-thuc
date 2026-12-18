import { describe, expect, it } from 'vitest'
import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { renderApp } from '@/test/render'
import { DEMO_TEACHER } from '@/api/mock/seed'

const VECTORS = resolve(import.meta.dirname, '../../../../content/test-vectors/content-validation')
const CLASS_ID = 'c0000000-0000-4000-8000-000000000001'

describe('WEB-LOGIN', () => {
  it('kiểm form, báo sai thông tin, đăng nhập vào Tổng quan', async () => {
    const user = userEvent.setup()
    await renderApp('/', { signedIn: false })
    await user.click(await screen.findByRole('button', { name: 'ĐĂNG NHẬP' }))
    expect(screen.getByText('Nhập email hợp lệ.')).toBeInTheDocument()
    expect(screen.getByText('Nhập mật khẩu.')).toBeInTheDocument()
    await user.type(screen.getByLabelText('Email'), DEMO_TEACHER.email)
    await user.type(screen.getByLabelText('Mật khẩu'), 'sai-mat-khau')
    await user.click(screen.getByRole('button', { name: 'ĐĂNG NHẬP' }))
    expect(await screen.findByText('Email hoặc mật khẩu chưa đúng.')).toBeInTheDocument()
    await user.clear(screen.getByLabelText('Mật khẩu'))
    await user.type(screen.getByLabelText('Mật khẩu'), DEMO_TEACHER.password)
    await user.click(screen.getByRole('button', { name: 'ĐĂNG NHẬP' }))
    expect(await screen.findByRole('heading', { name: 'Tổng quan' })).toBeInTheDocument()
    expect(await screen.findByText('Bộ đề đã giao')).toBeInTheDocument()
  })
})

describe('WEB-CLASSES / WEB-CLASS-STUDENTS', () => {
  it('tạo lớp → tạo hàng loạt → hiện PIN → in phiếu', async () => {
    const user = userEvent.setup()
    await renderApp('/classes')
    await user.click(await screen.findByRole('button', { name: /Tạo lớp/ }))
    await user.click(screen.getByRole('button', { name: 'TẠO LỚP' }))
    expect(screen.getByText('Nhập tên lớp.')).toBeInTheDocument()
    await user.type(screen.getByLabelText('Tên lớp'), 'Lớp 7C')
    await user.click(screen.getByRole('button', { name: 'TẠO LỚP' }))
    expect(await screen.findByRole('heading', { name: 'Lớp 7C' })).toBeInTheDocument()
    expect(await screen.findByText('Lớp chưa có học sinh')).toBeInTheDocument()

    await user.click(screen.getAllByRole('button', { name: /Tạo hàng loạt/ })[0])
    const dialog = await screen.findByRole('dialog')
    await user.type(within(dialog).getByLabelText('Danh sách tên'), 'Trần Minh Khôi{enter}Lê Thu Trang{enter}Lê Thu Trang')
    expect(within(dialog).getByText(/trùng tên với dòng 2/)).toBeInTheDocument()
    await user.click(within(dialog).getByRole('button', { name: 'TẠO 3 TÀI KHOẢN' }))
    const result = await screen.findByRole('dialog', { name: 'Đã tạo 3 tài khoản' })
    expect(within(result).getByText('trang.le2')).toBeInTheDocument()
    expect(within(result).getAllByText(/^\d{4}$/)).toHaveLength(3)
    await user.click(within(result).getByRole('button', { name: /IN PHIẾU ĐĂNG NHẬP/ }))
    const slips = await screen.findByTestId('slips')
    expect(within(slips).getAllByRole('region')).toHaveLength(3)
    expect(within(slips).getByText('khoi.tran')).toBeInTheDocument()
  })

  it('vượt 16 học sinh bị chặn trước khi gửi', async () => {
    const user = userEvent.setup()
    await renderApp(`/classes/${CLASS_ID}/students`)
    await user.click(await screen.findByRole('button', { name: /Tạo hàng loạt/ }))
    const dialog = await screen.findByRole('dialog')
    await user.type(within(dialog).getByLabelText('Danh sách tên'), 'An Một{enter}An Hai{enter}An Ba{enter}An Bốn{enter}An Năm')
    expect(within(dialog).getByText(/vượt giới hạn 16/)).toBeInTheDocument()
    expect(within(dialog).getByRole('button', { name: /TẠO 5 TÀI KHOẢN/ })).toBeDisabled()
  })

  it('khóa tài khoản có xác nhận nêu hậu quả', async () => {
    const user = userEvent.setup()
    await renderApp(`/classes/${CLASS_ID}/students`)
    await user.click(await screen.findByRole('button', { name: 'Khóa Nguyễn Minh An' }))
    const alert = await screen.findByRole('alertdialog')
    expect(within(alert).getByText(/không vào game được/)).toBeInTheDocument()
    await user.click(within(alert).getByRole('button', { name: 'Khóa tài khoản' }))
    await waitFor(() => expect(screen.getByRole('button', { name: 'Mở khóa Nguyễn Minh An' })).toBeInTheDocument())
  })
})

describe('WEB-IMPORT', () => {
  it('file JSON sai → hiện mã lỗi giống validator Python; file đúng → lưu', async () => {
    const user = userEvent.setup()
    await renderApp('/sets/import')
    const input = await screen.findByTestId('import-file')
    const bad = readFileSync(resolve(VECTORS, 'invalid/CORRECT_OPTION-1.json'), 'utf-8')
    await user.upload(input, new File([bad], 'CORRECT_OPTION-1.json', { type: 'application/json' }))
    expect(await screen.findByText('CORRECT_OPTION')).toBeInTheDocument()
    expect(screen.getByText('requirements[0].questions[1].correctOptionId')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'LƯU BỘ ĐỀ' })).toBeDisabled()

    const good = readFileSync(resolve(VECTORS, 'valid/approved-minimal.json'), 'utf-8').replace('"version": 1', '"version": 3')
    await user.upload(input, new File([good], 'approved-minimal.json', { type: 'application/json' }))
    expect(await screen.findByText('Hợp lệ')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'LƯU BỘ ĐỀ' }))
    expect(await screen.findByText(/Đã lưu thành phiên bản 3/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /GIAO BỘ ĐỀ/ })).toBeInTheDocument()
  })
})

describe('WEB-CONTEST / WEB-REPORTS', () => {
  it('báo cáo ma trận của bài có kết quả mẫu, có nút xuất', async () => {
    await renderApp(`/classes/${CLASS_ID}/reports`)
    expect(await screen.findByRole('table', { name: 'Ma trận học sinh × yêu cầu' })).toBeInTheDocument()
    expect(screen.getByText('Yêu cầu hay sai nhất')).toBeInTheDocument()
    expect(screen.getAllByRole('button', { name: /Xuất CSV/ }).length).toBeGreaterThanOrEqual(3)
  })

  it('mở rồi đóng contest qua dialog xác nhận; đóng xong là Đã chốt', async () => {
    const user = userEvent.setup()
    await renderApp(async (api) => {
      const [set] = await api.getSets()
      const { contestId } = await api.createAssignment({ classId: CLASS_ID, setVersionId: set.versions[0].setVersionId, kind: 'contest', title: 'Contest thử', contestDurationMinutes: 15 })
      return `/classes/${CLASS_ID}/contests/${contestId}`
    })
    expect(await screen.findByText('Theo lịch')).toBeInTheDocument()
    expect(screen.getByTestId('contest-clock')).toHaveTextContent('15:00')
    await user.click(screen.getByRole('button', { name: /MỞ CONTEST/ }))
    const confirmOpen = await screen.findByRole('alertdialog')
    expect(within(confirmOpen).getByText(/không tạm dừng được/)).toBeInTheDocument()
    await user.click(within(confirmOpen).getByRole('button', { name: 'Mở contest' }))
    expect(await screen.findByText('Đang mở')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: /ĐÓNG CONTEST/ }))
    const confirmClose = await screen.findByRole('alertdialog')
    expect(within(confirmClose).getByText(/Không mở lại được/)).toBeInTheDocument()
    await user.click(within(confirmClose).getByRole('button', { name: 'Đóng contest' }))
    expect(await screen.findByText('Đã chốt')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Xem báo cáo/ })).toBeInTheDocument()
  })
})
