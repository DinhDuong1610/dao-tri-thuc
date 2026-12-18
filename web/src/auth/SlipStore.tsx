import { createContext, useContext, useMemo, useState, type ReactNode } from 'react'

export interface SlipItem {
  displayName: string
  username: string
  /** PIN chỉ có ngay sau khi tạo/đặt lại (server trả một lần); không lưu xuống máy. */
  pin: string | null
}

export interface SlipBatch {
  classId: string
  className: string
  classSlug: string
  items: SlipItem[]
}

interface SlipValue {
  batch: SlipBatch | null
  setBatch: (b: SlipBatch | null) => void
}

const SlipContext = createContext<SlipValue | null>(null)

/** Giữ PIN vừa tạo trong bộ nhớ để in phiếu; đóng tab là mất (không dùng localStorage). */
export function SlipProvider({ children }: { children: ReactNode }) {
  const [batch, setBatch] = useState<SlipBatch | null>(null)
  const value = useMemo(() => ({ batch, setBatch }), [batch])
  return <SlipContext.Provider value={value}>{children}</SlipContext.Provider>
}

export function useSlips(): SlipValue {
  const v = useContext(SlipContext)
  if (!v) throw new Error('useSlips phải nằm trong SlipProvider')
  return v
}
