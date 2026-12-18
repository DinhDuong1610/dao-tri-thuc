import { defineConfig } from 'vitest/config'
import react from '@vitejs/plugin-react'
import tailwind from '@tailwindcss/vite'
import { resolve } from 'node:path'

export default defineConfig({
  plugins: [react(), tailwind()],
  resolve: { alias: { '@': resolve(import.meta.dirname, 'src') } },
  // Schema, config và vector bộ đề nằm ở ../content (chỉ đọc).
  server: { fs: { allow: [resolve(import.meta.dirname, '.'), resolve(import.meta.dirname, '../content')] } },
  test: {
    environment: 'jsdom',
    include: ['src/**/*.test.{ts,tsx}'],
    setupFiles: ['src/test/setup.ts'],
    css: false,
  },
})
