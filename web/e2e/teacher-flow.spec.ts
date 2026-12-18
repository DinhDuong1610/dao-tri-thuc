import { expect, test, type Page } from '@playwright/test'
import { readFileSync } from 'node:fs'
import { mkdirSync } from 'node:fs'
import { resolve } from 'node:path'

/** Smoke toàn luồng giáo viên trên API giả + ảnh màn chính 1440×900 cho báo cáo T-501. */
const SHOTS = resolve(import.meta.dirname, '../../docs/ai/reports/T-501')
mkdirSync(SHOTS, { recursive: true })
const shot = (page: Page, name: string) => page.screenshot({ path: resolve(SHOTS, `${name}.png`) })
const DEMO = { email: 'gv.demo@daotrithuc.test', password: 'demo-1234' }

test('luồng giáo viên: đăng nhập → lớp → học sinh → phiếu → nhập đề → giao → contest → báo cáo → CSV', async ({ page }) => {
  await page.goto('/')
  await page.evaluate(() => localStorage.clear())
  await page.goto('/login')
  await expect(page.getByRole('heading', { name: 'Đăng nhập giáo viên' })).toBeVisible()
  await shot(page, '01-login')
  await page.getByLabel('Email').fill(DEMO.email)
  await page.getByLabel('Mật khẩu').fill(DEMO.password)
  await page.getByRole('button', { name: 'ĐĂNG NHẬP' }).click()
  await expect(page.getByRole('heading', { name: 'Tổng quan' })).toBeVisible()
  await expect(page.getByText('Bộ đề đã giao')).toBeVisible()
  await shot(page, '02-home')

  // Tạo lớp
  await page.getByRole('link', { name: 'Lớp học' }).click()
  await expect(page.getByText('Lớp 8A1 (demo)')).toBeVisible()
  await shot(page, '03-classes')
  await page.getByRole('button', { name: /Tạo lớp/ }).click()
  await page.getByLabel('Tên lớp').fill('Lớp 7C (thử)')
  await page.getByRole('button', { name: 'TẠO LỚP' }).click()
  await expect(page.getByRole('heading', { name: 'Lớp 7C (thử)' })).toBeVisible()

  // Tạo hàng loạt + in phiếu
  await page.getByRole('button', { name: /Tạo hàng loạt/ }).first().click()
  await page.getByLabel('Danh sách tên').fill('1\tTrần Minh Khôi\n2\tLê Thu Trang\n3\tHồ Nhật Minh\n4\tVõ An Nhiên\n5\tLý Gia Bảo\n6\tMai Khánh Vy')
  await shot(page, '04-bulk-create')
  await page.getByRole('button', { name: 'TẠO 6 TÀI KHOẢN' }).click()
  const created = page.getByRole('dialog', { name: 'Đã tạo 6 tài khoản' })
  await expect(created).toBeVisible()
  await created.getByRole('button', { name: /IN PHIẾU ĐĂNG NHẬP/ }).click()
  await expect(page.getByTestId('slips').getByRole('region')).toHaveCount(6)
  await shot(page, '05-login-slips')
  await page.emulateMedia({ media: 'print' })
  await page.pdf({ path: resolve(SHOTS, 'login-slips.pdf'), format: 'A4', printBackground: true }).catch(() => undefined)
  await page.emulateMedia({ media: 'screen' })
  await page.getByRole('link', { name: 'Quay lại' }).click()
  await expect(page.getByRole('cell', { name: 'khoi.tran' })).toBeVisible()
  await shot(page, '06-students')

  // Nhập đề từ Excel: tải mẫu rồi nhập lại chính file đó; thử trước một vector lỗi
  await page.getByRole('link', { name: 'Nhập file đề' }).click()
  const bad = resolve(import.meta.dirname, '../../content/test-vectors/content-validation/invalid/OPTION_COUNT-2.json')
  await page.getByTestId('import-file').setInputFiles(bad)
  await expect(page.getByText('OPTION_COUNT', { exact: true })).toBeVisible()
  await expect(page.getByText('OPTION_ID', { exact: true })).toBeVisible()
  await shot(page, '07-import-errors')
  const downloadPromise = page.waitForEvent('download')
  await page.getByRole('button', { name: /Tải mẫu Excel/ }).first().click()
  const template = await downloadPromise
  const templatePath = resolve(import.meta.dirname, '../test-results/mau-bo-de.xlsx')
  await template.saveAs(templatePath)
  await page.getByTestId('import-file').setInputFiles(templatePath)
  await expect(page.getByText('Hợp lệ', { exact: true })).toBeVisible()
  await expect(page.getByText('Xem trước: Danh sách trong Python')).toBeVisible()
  await shot(page, '08-import-valid')
  await page.getByRole('button', { name: 'LƯU BỘ ĐỀ' }).click()
  await expect(page.getByText(/Đã lưu thành phiên bản 1/)).toBeVisible()

  // Giao bộ đề với hạn chót
  await page.getByRole('button', { name: /GIAO BỘ ĐỀ/ }).click()
  const assign = page.getByRole('dialog', { name: 'Giao bộ đề' })
  await assign.getByLabel('Lớp', { exact: true }).selectOption({ label: 'Lớp 7C (thử) (6 học sinh)' })
  await assign.getByLabel('Hạn chót', { exact: true }).fill('2027-01-15T21:00')
  await shot(page, '09-assign')
  await assign.getByRole('button', { name: 'GIAO BỘ ĐỀ' }).click()
  const confirmAssign = page.getByRole('alertdialog')
  await expect(confirmAssign.getByText(/đóng băng/)).toBeVisible()
  await confirmAssign.getByRole('button', { name: 'Giao ngay' }).click()
  await expect(page.getByRole('cell', { name: 'Danh sách trong Python' }).first()).toBeVisible()
  await shot(page, '10-assignments')

  // Contest: tạo → mở → đóng
  await page.getByRole('link', { name: 'Contest' }).click()
  await page.getByRole('button', { name: /Tạo contest/ }).first().click()
  const contestDialog = page.getByRole('dialog', { name: 'Tạo contest' })
  await contestDialog.getByLabel('Bộ đề', { exact: true }).selectOption({ label: 'Danh sách trong Python · v1 · 1 yêu cầu' })
  await contestDialog.getByLabel('Thời lượng (phút)').fill('20')
  await contestDialog.getByRole('button', { name: 'TẠO CONTEST' }).click()
  await page.getByRole('alertdialog').getByRole('button', { name: 'Tạo contest' }).click()
  await expect(page.getByRole('button', { name: /MỞ CONTEST/ })).toBeVisible()
  await page.getByRole('button', { name: /MỞ CONTEST/ }).click()
  await page.getByRole('alertdialog').getByRole('button', { name: 'Mở contest' }).click()
  await expect(page.getByText('Đang mở')).toBeVisible()
  await page.waitForTimeout(9000) // ≥ 2 vòng polling 4 s
  await expect(page.getByTestId('contest-clock')).not.toHaveText('20:00')
  await shot(page, '11-contest-open')
  await page.getByRole('button', { name: /ĐÓNG CONTEST/ }).click()
  await shot(page, '12-contest-close-confirm')
  await page.getByRole('alertdialog').getByRole('button', { name: 'Đóng contest' }).click()
  await expect(page.getByText('Đã chốt', { exact: true })).toBeVisible()

  // Báo cáo + xuất CSV có BOM
  await page.getByRole('link', { name: /Xem báo cáo/ }).click()
  await expect(page.getByRole('table', { name: 'Ma trận học sinh × yêu cầu' })).toBeVisible()
  await shot(page, '13-reports')
  const csvPromise = page.waitForEvent('download')
  await page.getByRole('button', { name: 'Xuất CSV' }).first().click()
  const csv = await csvPromise
  const csvPath = resolve(import.meta.dirname, '../test-results/ma-tran.csv')
  await csv.saveAs(csvPath)
  const buf = readFileSync(csvPath)
  expect([...buf.subarray(0, 3)]).toEqual([0xef, 0xbb, 0xbf])
  expect(buf.toString('utf-8')).toContain('Trần Minh Khôi')

  // Kho bộ đề và báo cáo lớp demo
  await page.getByRole('link', { name: 'Bộ đề', exact: true }).click()
  await expect(page.getByRole('cell', { name: 'py-lists' })).toBeVisible()
  await shot(page, '14-sets')
  await page.goto('/classes/c0000000-0000-4000-8000-000000000001/reports')
  await expect(page.getByRole('table', { name: 'Ma trận học sinh × yêu cầu' })).toBeVisible()
  await shot(page, '15-reports-demo-class')
})
