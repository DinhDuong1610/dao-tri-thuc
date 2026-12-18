import { render } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { App } from '@/App'
import { MockTeacherApi } from '@/api/mock'
import { DEMO_TEACHER } from '@/api/mock/seed'

export async function renderApp(path: string | ((api: MockTeacherApi) => Promise<string>), { signedIn = true } = {}) {
  const api = new MockTeacherApi({ storage: null })
  if (signedIn) await api.signIn(DEMO_TEACHER.email, DEMO_TEACHER.password)
  const initial = typeof path === 'string' ? path : await path(api)
  const utils = render(
    <MemoryRouter initialEntries={[initial]}>
      <App api={api} />
    </MemoryRouter>,
  )
  return { api, ...utils }
}
