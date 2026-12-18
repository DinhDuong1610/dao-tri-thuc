import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes } from 'react-router'
import { Toaster } from 'sonner'
import { ApiProvider } from './api/context'
import type { TeacherApi } from './api/types'
import { AuthProvider, RequireAuth } from './auth/AuthContext'
import { SlipProvider } from './auth/SlipStore'
import { AppLayout } from './components/AppLayout'
import { LoginPage } from './pages/LoginPage'
import { HomePage } from './pages/HomePage'
import { ClassesPage } from './pages/ClassesPage'
import { ClassLayout } from './pages/ClassLayout'
import { StudentsPage } from './pages/StudentsPage'
import { SlipsPage } from './pages/SlipsPage'
import { AssignmentsPage } from './pages/AssignmentsPage'
import { ContestsPage } from './pages/ContestsPage'
import { SetsPage } from './pages/SetsPage'

// Trang dùng SheetJS tải riêng để bundle chính nhỏ.
const ContestPage = lazy(() => import('./pages/ContestPage').then((m) => ({ default: m.ContestPage })))
const ReportsPage = lazy(() => import('./pages/ReportsPage').then((m) => ({ default: m.ReportsPage })))
const ImportPage = lazy(() => import('./pages/ImportPage').then((m) => ({ default: m.ImportPage })))

export function App({ api }: { api: TeacherApi }) {
  return (
    <ApiProvider api={api}>
      <AuthProvider>
        <SlipProvider>
          <Suspense fallback={<div role="status" aria-label="Đang tải" className="p-8 text-sm text-muted">Đang tải…</div>}>
          <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route
              element={
                <RequireAuth>
                  <AppLayout />
                </RequireAuth>
              }
            >
              <Route index element={<HomePage />} />
              <Route path="classes" element={<ClassesPage />} />
              <Route path="classes/:classId/slips" element={<SlipsPage />} />
              <Route path="classes/:classId" element={<ClassLayout />}>
                <Route index element={<Navigate to="students" replace />} />
                <Route path="students" element={<StudentsPage />} />
                <Route path="assignments" element={<AssignmentsPage />} />
                <Route path="contests" element={<ContestsPage />} />
                <Route path="contests/:contestId" element={<ContestPage />} />
                <Route path="reports" element={<ReportsPage />} />
              </Route>
              <Route path="sets" element={<SetsPage />} />
              <Route path="sets/import" element={<ImportPage />} />
              <Route path="*" element={<Navigate to="/" replace />} />
            </Route>
          </Routes>
          </Suspense>
          <Toaster position="bottom-right" richColors closeButton />
        </SlipProvider>
      </AuthProvider>
    </ApiProvider>
  )
}
