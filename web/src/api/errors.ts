import { ApiError } from './types'

/** Mã lỗi → câu tiếng Việt cho giáo viên (không hiện message của server — API_CONTRACT §1.2). */
const MESSAGES: Record<string, string> = {
  NETWORK: 'Mất kết nối mạng. Kiểm tra mạng rồi thử lại.',
  UNAUTHENTICATED: 'Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.',
  FORBIDDEN: 'Tài khoản không có quyền với dữ liệu này.',
  NOT_FOUND: 'Không tìm thấy dữ liệu. Có thể nó đã bị xóa.',
  VALIDATION_FAILED: 'Thông tin chưa hợp lệ. Kiểm tra các ô được đánh dấu.',
  IDEMPOTENCY_MISMATCH: 'Yêu cầu bị trùng với một thao tác khác. Tải lại trang rồi thử lại.',
  VERSION_CONFLICT: 'Dữ liệu đã thay đổi. Tải lại để xem bản mới nhất.',
  RATE_LIMITED: 'Thao tác quá nhanh. Đợi vài giây rồi thử lại.',
  INTERNAL: 'Máy chủ đang gặp sự cố. Thử lại sau ít phút.',
  INVALID_CREDENTIALS: 'Email hoặc mật khẩu chưa đúng.',
  REGION_FULL: 'Lớp đã đủ 16 học sinh (giới hạn bản 0.1).',
  USERNAME_TAKEN: 'Tên đăng nhập đã có người dùng. Đổi tên đăng nhập khác.',
  CONTENT_INVALID: 'Bộ đề chưa hợp lệ. Xem danh sách lỗi theo dòng/cột.',
  NOT_APPROVED: 'Bộ đề chưa được duyệt (thiếu thông tin phê duyệt). Chỉ nhập file đã duyệt.',
  INVALID_DURATION: 'Thời lượng contest phải từ 5 đến 45 phút.',
  INVALID_STATE: 'Trạng thái contest đã thay đổi. Tải lại để xem trạng thái mới.',
  CLIENT_OUTDATED: 'Phiên bản web đã cũ. Vui lòng tải lại trang.',
}

export function errorMessage(error: unknown): string {
  if (error instanceof ApiError) return Object.hasOwn(MESSAGES, error.code) ? MESSAGES[error.code] : MESSAGES.INTERNAL
  return 'Có lỗi không mong muốn. Thử lại sau.'
}

export function errorCode(error: unknown): string | undefined {
  return error instanceof ApiError ? error.code : undefined
}
