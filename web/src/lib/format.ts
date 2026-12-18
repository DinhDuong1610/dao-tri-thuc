const TZ = 'Asia/Ho_Chi_Minh'

export function formatDateTime(iso: string | null | undefined, timeZone = TZ): string {
  if (!iso) return '—'
  return new Intl.DateTimeFormat('vi-VN', { dateStyle: 'short', timeStyle: 'short', timeZone }).format(new Date(iso))
}

export function formatDate(iso: string | null | undefined, timeZone = TZ): string {
  if (!iso) return '—'
  return new Intl.DateTimeFormat('vi-VN', { dateStyle: 'short', timeZone }).format(new Date(iso))
}

/** "5 phút trước", "2 giờ trước", … (so với giờ server nếu có). */
export function formatRelative(iso: string | null | undefined, now: Date = new Date()): string {
  if (!iso) return 'Chưa vào'
  const diff = Math.round((now.getTime() - new Date(iso).getTime()) / 60000)
  if (diff < 1) return 'Vừa xong'
  if (diff < 60) return `${diff} phút trước`
  if (diff < 60 * 24) return `${Math.floor(diff / 60)} giờ trước`
  return `${Math.floor(diff / 1440)} ngày trước`
}

/** mm:ss hoặc h:mm:ss, không âm. */
export function formatCountdown(ms: number): string {
  const total = Math.max(0, Math.floor(ms / 1000))
  const h = Math.floor(total / 3600)
  const m = Math.floor((total % 3600) / 60)
  const s = total % 60
  const pad = (n: number) => String(n).padStart(2, '0')
  return h ? `${h}:${pad(m)}:${pad(s)}` : `${pad(m)}:${pad(s)}`
}

/** Cắt chữ dài theo UX_SPEC §4.4 (UI hiện thêm tooltip bằng title). */
export function truncate(text: string, max: number): string {
  const chars = [...text]
  return chars.length > max ? `${chars.slice(0, max - 1).join('')}…` : text
}

/** Giá trị cho <input type="datetime-local"> theo giờ máy. */
export function toLocalInput(date: Date): string {
  const p = (n: number) => String(n).padStart(2, '0')
  return `${date.getFullYear()}-${p(date.getMonth() + 1)}-${p(date.getDate())}T${p(date.getHours())}:${p(date.getMinutes())}`
}
