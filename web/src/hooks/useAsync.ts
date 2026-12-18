import { useCallback, useEffect, useMemo, useRef, useState } from 'react'

export interface AsyncState<T> {
  data: T | undefined
  error: unknown
  loading: boolean
  reload: () => Promise<void>
}

interface Result<T> {
  for: object
  data?: T
  error?: unknown
}

/**
 * Tải dữ liệu khi deps đổi (loading = chưa có kết quả cho bộ deps hiện tại);
 * reload() tải lại mà giữ dữ liệu cũ (không nháy skeleton).
 */
export function useAsync<T>(fn: () => Promise<T>, deps: unknown[]): AsyncState<T> {
  // Định danh của bộ deps hiện tại.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  const version = useMemo(() => ({}), deps)
  const [result, setResult] = useState<Result<T> | null>(null)
  const fnRef = useRef(fn)
  const latest = useRef(version)
  useEffect(() => {
    fnRef.current = fn
  })

  const run = useCallback(async (forVersion: object) => {
    try {
      const data = await fnRef.current()
      if (latest.current === forVersion) setResult({ for: forVersion, data })
    } catch (error) {
      if (latest.current === forVersion) setResult((prev) => ({ for: forVersion, data: prev?.for === forVersion ? prev.data : undefined, error: error ?? new Error('unknown') }))
    }
  }, [])

  useEffect(() => {
    latest.current = version
    void run(version)
  }, [version, run])

  const reload = useCallback(() => run(latest.current), [run])
  const current = result?.for === version ? result : null
  return { data: current?.data, error: current?.error, loading: !current, reload }
}

/** Gọi fn mỗi intervalMs khi enabled (polling contest 3–5 s). */
export function useInterval(fn: () => void, intervalMs: number, enabled = true) {
  const ref = useRef(fn)
  useEffect(() => {
    ref.current = fn
  })
  useEffect(() => {
    if (!enabled) return
    const t = setInterval(() => ref.current(), intervalMs)
    return () => clearInterval(t)
  }, [intervalMs, enabled])
}
