import { fireEvent, render, screen } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import { MemoryRouter } from 'react-router'
import { afterAll, afterEach, beforeAll, describe, expect, it } from 'vitest'
import { AppProviders } from '../../app/AppProviders'
import { AppRouter } from '../../app/AppRouter'

const API_BASE = 'http://localhost:5000'

let storedProfile = {
  insuranceName: 'OSDE',
  insurancePlan: '310',
  insuranceMemberId: '6080123456',
  insurancePhone: '0810-888-7788',
  primaryDoctorName: 'Dra. García',
  primaryDoctorSpecialty: 'Endocrinología',
  primaryDoctorContact: 'Hospital Italiano',
  diagnosis: 'HSC perdedora de sal',
  emergencyNotes: 'Hidrocortisona ante estrés agudo',
  updatedAt: '2026-12-05T20:00:00Z',
}

const server = setupServer(
  http.post(`${API_BASE}/api/auth/refresh`, () => HttpResponse.json({ accessToken: 'valid-token' })),
  http.get(`${API_BASE}/api/auth/me`, () => HttpResponse.json({ id: 'u1', email: 'owner@salvia.local' })),
  http.get(`${API_BASE}/api/profile`, () => HttpResponse.json(storedProfile)),
  http.put(`${API_BASE}/api/profile`, async ({ request }) => {
    const body = (await request.json()) as Partial<typeof storedProfile>
    storedProfile = { ...storedProfile, ...body, updatedAt: '2026-12-05T21:00:00Z' }
    return HttpResponse.json(storedProfile)
  }),
  http.get(`${API_BASE}/api/studies`, () => HttpResponse.json([])),
)

beforeAll(() => server.listen())
afterEach(() => server.resetHandlers())
afterAll(() => server.close())

function renderApp(initialEntries: string[]) {
  return render(
    <MemoryRouter initialEntries={initialEntries}>
      <AppProviders>
        <AppRouter />
      </AppProviders>
    </MemoryRouter>,
  )
}

describe('Medical Profile flow (M1)', () => {
  it('displays the emergency card on the dashboard in one glance', async () => {
    renderApp(['/'])

    expect(await screen.findByText(/HSC perdedora de sal/i)).toBeInTheDocument()
    expect(screen.getByText(/OSDE/)).toBeInTheDocument()
    expect(screen.getByText(/Dra\. García/)).toBeInTheDocument()
  })

  it('allows editing and saving the medical profile', async () => {
    renderApp(['/profile'])

    const planInput = await screen.findByLabelText(/plan/i)
    fireEvent.change(planInput, { target: { value: '410' } })
    fireEvent.click(screen.getByRole('button', { name: /guardar ficha/i }))

    expect(await screen.findByText(/ficha médica guardada/i)).toBeInTheDocument()
    expect(storedProfile.insurancePlan).toBe('410')
  })
})
