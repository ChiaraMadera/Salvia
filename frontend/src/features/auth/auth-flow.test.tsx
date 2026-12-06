import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import { afterAll, afterEach, beforeAll, describe, expect, it } from 'vitest'
import { MemoryRouter } from 'react-router'
import { AppProviders } from '../../app/AppProviders'
import { AppRouter } from '../../app/AppRouter'

const API_BASE = 'http://localhost:5000'

const server = setupServer(
  http.post(`${API_BASE}/api/auth/refresh`, () => {
    return HttpResponse.json(
      { title: 'Unauthorized', status: 401, detail: 'Refresh token is invalid, expired, or revoked.' },
      { status: 401 },
    )
  }),
  http.get(`${API_BASE}/api/profile`, () =>
    HttpResponse.json({
      insuranceName: null,
      insurancePlan: null,
      insuranceMemberId: null,
      insurancePhone: null,
      primaryDoctorName: null,
      primaryDoctorSpecialty: null,
      primaryDoctorContact: null,
      diagnosis: null,
      emergencyNotes: null,
      updatedAt: null,
    }),
  ),
  http.get(`${API_BASE}/api/studies`, () => HttpResponse.json([])),
)

beforeAll(() => server.listen())
afterEach(() => server.resetHandlers())
afterAll(() => server.close())

function renderApp(initialEntries: string[] = ['/']) {
  return render(
    <MemoryRouter initialEntries={initialEntries}>
      <AppProviders>
        <AppRouter />
      </AppProviders>
    </MemoryRouter>,
  )
}

describe('Auth flow', () => {
  it('redirects unauthenticated users from protected route to login with no public register link', async () => {
    renderApp(['/'])

    expect(await screen.findByRole('heading', { name: /iniciar sesión/i })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: /registr/i })).not.toBeInTheDocument()
  })

  it('shows a generic error message when login credentials are invalid', async () => {
    server.use(
      http.post(`${API_BASE}/api/auth/login`, () => {
        return HttpResponse.json(
          { title: 'Unauthorized', status: 401, detail: 'Invalid email or password.' },
          { status: 401 },
        )
      }),
    )

    renderApp(['/login'])

    const emailInput = await screen.findByLabelText(/correo electrónico/i)
    const passwordInput = screen.getByLabelText(/contraseña/i)

    fireEvent.change(emailInput, { target: { value: 'owner@salvia.local' } })
    fireEvent.change(passwordInput, { target: { value: 'WrongPassword!' } })
    fireEvent.click(screen.getByRole('button', { name: /iniciar sesión/i }))

    expect(await screen.findByRole('alert')).toHaveTextContent(/credenciales inválidas/i)
  })

  it('logs in, renders the dashboard with user email, and logs out back to login', async () => {
    server.use(
      http.post(`${API_BASE}/api/auth/login`, () => {
        return HttpResponse.json({ accessToken: 'valid-jwt-token' })
      }),
      http.get(`${API_BASE}/api/auth/me`, ({ request }) => {
        if (request.headers.get('authorization') === 'Bearer valid-jwt-token') {
          return HttpResponse.json({ id: 'user-1', email: 'owner@salvia.local' })
        }
        return HttpResponse.json({ status: 401 }, { status: 401 })
      }),
      http.post(`${API_BASE}/api/auth/logout`, () => {
        return new HttpResponse(null, { status: 204 })
      }),
    )

    renderApp(['/login'])

    fireEvent.change(await screen.findByLabelText(/correo electrónico/i), {
      target: { value: 'owner@salvia.local' },
    })
    fireEvent.change(screen.getByLabelText(/contraseña/i), {
      target: { value: 'ValidPassword123!' },
    })
    fireEvent.click(screen.getByRole('button', { name: /iniciar sesión/i }))

    expect(await screen.findByText('owner@salvia.local')).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: /cerrar sesión/i }))

    await waitFor(() => {
      expect(screen.getByRole('heading', { name: /iniciar sesión/i })).toBeInTheDocument()
    })
  })

  it('restores session automatically via refresh cookie on app startup', async () => {
    server.use(
      http.post(`${API_BASE}/api/auth/refresh`, () => {
        return HttpResponse.json({ accessToken: 'refreshed-jwt-token' })
      }),
      http.get(`${API_BASE}/api/auth/me`, ({ request }) => {
        if (request.headers.get('authorization') === 'Bearer refreshed-jwt-token') {
          return HttpResponse.json({ id: 'user-1', email: 'owner@salvia.local' })
        }
        return HttpResponse.json({ status: 401 }, { status: 401 })
      }),
    )

    renderApp(['/'])

    expect(await screen.findByText('owner@salvia.local')).toBeInTheDocument()
  })
})
