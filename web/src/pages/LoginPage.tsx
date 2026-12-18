import { useState, type FormEvent } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router'
import { toast } from 'sonner'
import { GraduationCap, WifiOff } from 'lucide-react'
import { useAuth } from '@/auth/AuthContext'
import { useApi } from '@/api/context'
import { errorCode, errorMessage } from '@/api/errors'
import { DEMO_TEACHER } from '@/api/mock/seed'
import { Button } from '@/components/ui/button'
import { FieldError, Input, Label } from '@/components/ui/input'
import { Illustration } from '@/components/states'
import { Logo } from '@/components/AppLayout'

export function LoginPage() {
  const { session, ready, signIn } = useAuth()
  const api = useApi()
  const navigate = useNavigate()
  const location = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [pending, setPending] = useState(false)
  const [error, setError] = useState<unknown>()
  const [touched, setTouched] = useState(false)

  if (ready && session) return <Navigate to="/" replace />

  const emailInvalid = touched && !/^\S+@\S+\.\S+$/.test(email.trim())
  const passwordInvalid = touched && password.length === 0

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setTouched(true)
    if (!/^\S+@\S+\.\S+$/.test(email.trim()) || !password) return
    setPending(true)
    setError(undefined)
    try {
      await signIn(email.trim(), password)
      const from = (location.state as { from?: string } | null)?.from
      navigate(from && from !== '/login' ? from : '/', { replace: true })
    } catch (err) {
      setError(err)
    } finally {
      setPending(false)
    }
  }

  const offline = errorCode(error) === 'NETWORK'

  return (
    <div className="grid min-h-screen lg:grid-cols-2">
      <div className="hidden flex-col justify-between bg-accent p-10 lg:flex">
        <Logo />
        <div className="flex flex-1 items-center justify-center">
          <Illustration name="login-hero" fallback={GraduationCap} className="max-h-[420px] w-full max-w-[520px]" />
        </div>
        <p className="text-sm text-accent-fg">Ôn Python qua phòng thủ và xây đảo — mỗi lớp là một vùng biển.</p>
      </div>
      <div className="flex items-center justify-center p-6">
        <form onSubmit={onSubmit} noValidate className="w-full max-w-sm space-y-5" aria-labelledby="login-title">
          <div className="lg:hidden">
            <Logo />
          </div>
          <div>
            <h1 id="login-title" className="text-[28px] font-bold">
              Đăng nhập giáo viên
            </h1>
            <p className="mt-1 text-sm text-muted">Quản lý lớp, giao bộ đề, mở contest và xem báo cáo.</p>
          </div>
          {error ? (
            <div role="alert" className="flex items-start gap-2 rounded-control border border-danger/30 bg-danger-bg px-3 py-2 text-sm text-danger">
              {offline ? <WifiOff className="mt-0.5 size-4 shrink-0" aria-hidden /> : null}
              <span>{errorMessage(error)}</span>
            </div>
          ) : null}
          <div>
            <Label htmlFor="email">Email</Label>
            <Input id="email" type="email" autoComplete="username" value={email} onChange={(e) => setEmail(e.target.value)} aria-invalid={emailInvalid} aria-describedby={emailInvalid ? 'email-err' : undefined} />
            <FieldError id="email-err">{emailInvalid ? 'Nhập email hợp lệ.' : null}</FieldError>
          </div>
          <div>
            <Label htmlFor="password">Mật khẩu</Label>
            <Input id="password" type="password" autoComplete="current-password" value={password} onChange={(e) => setPassword(e.target.value)} aria-invalid={passwordInvalid} aria-describedby={passwordInvalid ? 'pw-err' : undefined} />
            <FieldError id="pw-err">{passwordInvalid ? 'Nhập mật khẩu.' : null}</FieldError>
          </div>
          <Button type="submit" size="lg" className="w-full" pending={pending} pendingText="Đang đăng nhập…">
            ĐĂNG NHẬP
          </Button>
          <button type="button" className="text-sm text-primary hover:underline" onClick={() => toast.info('Khôi phục mật khẩu qua email sẽ có khi nối máy chủ thật.')}>
            Quên mật khẩu?
          </button>
          {api.mode === 'mock' ? (
            <p className="rounded-control border border-dashed border-border bg-surface p-3 text-[13px] text-muted">
              Chế độ demo (API giả): đăng nhập bằng <code className="font-mono">{DEMO_TEACHER.email}</code> / <code className="font-mono">{DEMO_TEACHER.password}</code>
            </p>
          ) : null}
        </form>
      </div>
    </div>
  )
}
