import { z } from 'zod'
import { ApiError, apiRequest } from '../../shared/api/http-client'

export const MAX_STUDY_FILE_BYTES = 26_214_400 // 25 MB

export const ALLOWED_STUDY_MIME_TYPES = new Set([
  'application/pdf',
  'image/jpeg',
  'image/png',
  'image/webp',
])

const ALLOWED_STUDY_EXTENSIONS = new Set(['.pdf', '.jpg', '.jpeg', '.png', '.webp'])

export const studyCategorySchema = z.object({
  id: z.string().min(1),
  name: z.string().min(1),
  slug: z.string().min(1),
})

export type StudyCategory = z.infer<typeof studyCategorySchema>

export const studyFileSchema = z.object({
  id: z.string().min(1),
  fileName: z.string().min(1),
  contentType: z.string().min(1),
  sizeBytes: z.number().int().positive(),
  uploadedAt: z.string(),
})

export type StudyFile = z.infer<typeof studyFileSchema>

export const studySummarySchema = z.object({
  id: z.string().min(1),
  categoryId: z.string().min(1),
  appointmentId: z.string().nullable(),
  studyDate: z.string(),
  title: z.string().min(1),
  notes: z.string().nullable(),
  tags: z.array(z.string()),
  fileCount: z.number().int().nonnegative(),
  createdAt: z.string(),
})

export type StudySummary = z.infer<typeof studySummarySchema>

export const studyDetailSchema = z.object({
  id: z.string().min(1),
  categoryId: z.string().min(1),
  appointmentId: z.string().nullable(),
  studyDate: z.string(),
  title: z.string().min(1),
  notes: z.string().nullable(),
  tags: z.array(z.string()),
  files: z.array(studyFileSchema),
  createdAt: z.string(),
})

export type StudyDetail = z.infer<typeof studyDetailSchema>

const uploadUrlResponseSchema = z.object({
  uploadUrl: z.string().url(),
  storageKey: z.string().min(1),
  expiresInSeconds: z.number().int().positive(),
})

const downloadUrlResponseSchema = z.object({
  downloadUrl: z.string().url(),
  expiresInSeconds: z.number().int().positive(),
})

export interface StudyFilters {
  categoryId?: string
  search?: string
  from?: string
  to?: string
}

export interface CreateStudyInput {
  categoryId: string
  studyDate: string
  title: string
  notes: string | null
  tags: string[]
}

export function validateStudyFile(file: File): string | null {
  const dotIndex = file.name.lastIndexOf('.')
  const ext = dotIndex >= 0 ? file.name.slice(dotIndex).toLowerCase() : ''

  if (!ALLOWED_STUDY_MIME_TYPES.has(file.type) || !ALLOWED_STUDY_EXTENSIONS.has(ext)) {
    return 'Solo se permiten archivos PDF o imágenes (JPEG, PNG, WebP).'
  }

  if (file.size <= 0 || file.size > MAX_STUDY_FILE_BYTES) {
    return 'El archivo debe pesar entre 1 byte y 25 MB.'
  }

  return null
}

export async function listStudyCategoriesRequest(): Promise<StudyCategory[]> {
  const response = await apiRequest('/api/study-categories')
  if (!response.ok) {
    throw new ApiError(response.status, 'No se pudieron cargar las categorías.')
  }
  const data: unknown = await response.json()
  return z.array(studyCategorySchema).parse(data)
}

export async function createStudyCategoryRequest(name: string): Promise<StudyCategory> {
  const response = await apiRequest('/api/study-categories', {
    method: 'POST',
    body: { name },
  })
  if (!response.ok) {
    throw new ApiError(response.status, 'No se pudo crear la categoría.')
  }
  const data: unknown = await response.json()
  return studyCategorySchema.parse(data)
}

export async function listStudiesRequest(filters: StudyFilters): Promise<StudySummary[]> {
  const params = new URLSearchParams()
  if (filters.categoryId) params.set('categoryId', filters.categoryId)
  if (filters.search?.trim()) params.set('search', filters.search.trim())
  if (filters.from) params.set('from', filters.from)
  if (filters.to) params.set('to', filters.to)

  const query = params.toString()
  const response = await apiRequest(`/api/studies${query ? `?${query}` : ''}`)
  if (!response.ok) {
    throw new ApiError(response.status, 'No se pudieron cargar los estudios.')
  }
  const data: unknown = await response.json()
  return z.array(studySummarySchema).parse(data)
}

export async function createStudyRequest(input: CreateStudyInput): Promise<StudyDetail> {
  const response = await apiRequest('/api/studies', {
    method: 'POST',
    body: { ...input, appointmentId: null },
  })
  if (!response.ok) {
    throw new ApiError(response.status, 'No se pudo crear el estudio.')
  }
  const data: unknown = await response.json()
  return studyDetailSchema.parse(data)
}

export async function getStudyDetailRequest(studyId: string): Promise<StudyDetail> {
  const response = await apiRequest(`/api/studies/${studyId}`)
  if (!response.ok) {
    throw new ApiError(response.status, 'No se pudo cargar el detalle del estudio.')
  }
  const data: unknown = await response.json()
  return studyDetailSchema.parse(data)
}

export async function deleteStudyRequest(studyId: string): Promise<void> {
  const response = await apiRequest(`/api/studies/${studyId}`, { method: 'DELETE' })
  if (!response.ok) {
    throw new ApiError(response.status, 'No se pudo eliminar el estudio.')
  }
}

export async function uploadStudyFileRequest(studyId: string, file: File): Promise<StudyFile> {
  const validationError = validateStudyFile(file)
  if (validationError) {
    throw new ApiError(400, validationError)
  }

  const urlResponse = await apiRequest(`/api/studies/${studyId}/files/upload-url`, {
    method: 'POST',
    body: {
      fileName: file.name,
      contentType: file.type,
      sizeBytes: file.size,
    },
  })
  if (!urlResponse.ok) {
    throw new ApiError(urlResponse.status, 'No se pudo generar la URL de carga.')
  }

  const { uploadUrl, storageKey } = uploadUrlResponseSchema.parse(await urlResponse.json())

  const putResponse = await fetch(uploadUrl, {
    method: 'PUT',
    headers: { 'Content-Type': file.type },
    body: file,
  })
  if (!putResponse.ok) {
    throw new ApiError(putResponse.status, 'Falló la subida del archivo al almacenamiento.')
  }

  const confirmResponse = await apiRequest(`/api/studies/${studyId}/files/confirm`, {
    method: 'POST',
    body: {
      storageKey,
      fileName: file.name,
      contentType: file.type,
      sizeBytes: file.size,
    },
  })
  if (!confirmResponse.ok) {
    throw new ApiError(confirmResponse.status, 'No se pudo confirmar la carga del archivo.')
  }

  return studyFileSchema.parse(await confirmResponse.json())
}

export async function getStudyFileDownloadUrlRequest(
  studyId: string,
  fileId: string,
): Promise<string> {
  const response = await apiRequest(`/api/studies/${studyId}/files/${fileId}/download-url`)
  if (!response.ok) {
    throw new ApiError(response.status, 'No se pudo generar el enlace seguro de descarga.')
  }
  const parsed = downloadUrlResponseSchema.parse(await response.json())
  return parsed.downloadUrl
}

export async function deleteStudyFileRequest(studyId: string, fileId: string): Promise<void> {
  const response = await apiRequest(`/api/studies/${studyId}/files/${fileId}`, {
    method: 'DELETE',
  })
  if (!response.ok) {
    throw new ApiError(response.status, 'No se pudo eliminar el archivo.')
  }
}
