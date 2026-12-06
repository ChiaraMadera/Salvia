import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import { MemoryRouter } from 'react-router'
import { afterAll, afterEach, beforeAll, describe, expect, it } from 'vitest'
import { AppProviders } from '../../app/AppProviders'
import { AppRouter } from '../../app/AppRouter'

const API_BASE = 'http://localhost:5000'

const categories = [
  { id: 'cat-1', name: 'Análisis de sangre', slug: 'bloodwork' },
  { id: 'cat-2', name: 'Ecografía', slug: 'ultrasound' },
]

const studies = [
  {
    id: 'st-1',
    categoryId: 'cat-1',
    appointmentId: null,
    studyDate: '2026-11-20',
    title: 'Perfil hormonal completo',
    notes: 'Ayuno 8hs',
    tags: ['cortisol', '17-ohp'],
    fileCount: 1,
    createdAt: '2026-11-20T12:00:00Z',
  },
]

const server = setupServer(
  http.post(`${API_BASE}/api/auth/refresh`, () => HttpResponse.json({ accessToken: 'valid-token' })),
  http.get(`${API_BASE}/api/auth/me`, () => HttpResponse.json({ id: 'u1', email: 'owner@salvia.local' })),
  http.get(`${API_BASE}/api/study-categories`, () => HttpResponse.json(categories)),
  http.get(`${API_BASE}/api/studies`, ({ request }) => {
    const url = new URL(request.url)
    const search = url.searchParams.get('search')?.toLowerCase()
    const filtered = search
      ? studies.filter((s) => s.title.toLowerCase().includes(search) || s.tags.some((t) => t.includes(search)))
      : studies
    return HttpResponse.json(filtered)
  }),
  http.post(`${API_BASE}/api/studies`, async ({ request }) => {
    const body = (await request.json()) as { categoryId: string; studyDate: string; title: string; notes?: string; tags?: string[] }
    const created = {
      id: 'st-2',
      categoryId: body.categoryId,
      appointmentId: null,
      studyDate: body.studyDate,
      title: body.title,
      notes: body.notes ?? null,
      tags: body.tags ?? [],
      files: [],
      createdAt: '2026-12-05T21:00:00Z',
    }
    return HttpResponse.json(created, { status: 201 })
  }),
  http.get(`${API_BASE}/api/studies/st-1`, () =>
    HttpResponse.json({
      ...studies[0],
      files: [
        {
          id: 'file-1',
          fileName: 'analisis-noviembre.pdf',
          contentType: 'application/pdf',
          sizeBytes: 120000,
          uploadedAt: '2026-11-20T12:05:00Z',
        },
      ],
    }),
  ),
  http.post(`${API_BASE}/api/studies/st-1/files/upload-url`, () =>
    HttpResponse.json({
      uploadUrl: 'https://r2.test/presigned-put',
      storageKey: 'studies/u1/st-1/new.pdf',
      expiresInSeconds: 300,
    }),
  ),
  http.put('https://r2.test/presigned-put', () => new HttpResponse(null, { status: 200 })),
  http.post(`${API_BASE}/api/studies/st-1/files/confirm`, () =>
    HttpResponse.json(
      {
        id: 'file-2',
        fileName: 'segundo.pdf',
        contentType: 'application/pdf',
        sizeBytes: 4096,
        uploadedAt: '2026-12-05T21:10:00Z',
      },
      { status: 201 },
    ),
  ),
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

describe('Studies flow (M2)', () => {
  it('lists studies and filters by search text', async () => {
    renderApp(['/studies'])

    expect(await screen.findByText('Perfil hormonal completo')).toBeInTheDocument()

    const searchInput = screen.getByPlaceholderText(/buscar por título/i)
    fireEvent.change(searchInput, { target: { value: 'inexistente' } })

    await waitFor(() => {
      expect(screen.queryByText('Perfil hormonal completo')).not.toBeInTheDocument()
    })
  })

  it('rejects disallowed file extensions before requesting an upload URL', async () => {
    renderApp(['/studies/st-1'])

    expect(await screen.findByText('analisis-noviembre.pdf')).toBeInTheDocument()

    const fileInput = screen.getByLabelText(/adjuntar archivo/i)
    const exeFile = new File(['binary'], 'virus.exe', { type: 'application/x-msdownload' })
    fireEvent.change(fileInput, { target: { files: [exeFile] } })

    expect(await screen.findByRole('alert')).toHaveTextContent(/solo se permiten archivos pdf o imágenes/i)
  })
})
