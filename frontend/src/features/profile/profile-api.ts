import { z } from 'zod'
import { ApiError, apiRequest } from '../../shared/api/http-client'

export const medicalProfileSchema = z.object({
  insuranceName: z.string().nullable(),
  insurancePlan: z.string().nullable(),
  insuranceMemberId: z.string().nullable(),
  insurancePhone: z.string().nullable(),
  primaryDoctorName: z.string().nullable(),
  primaryDoctorSpecialty: z.string().nullable(),
  primaryDoctorContact: z.string().nullable(),
  diagnosis: z.string().nullable(),
  emergencyNotes: z.string().nullable(),
  updatedAt: z.string().nullable(),
})

export type MedicalProfile = z.infer<typeof medicalProfileSchema>

export type UpsertMedicalProfileInput = Omit<MedicalProfile, 'updatedAt'>

export async function getMedicalProfileRequest(): Promise<MedicalProfile> {
  const response = await apiRequest('/api/profile')
  if (!response.ok) {
    throw new ApiError(response.status, 'No se pudo cargar la ficha médica.')
  }
  const data: unknown = await response.json()
  return medicalProfileSchema.parse(data)
}

export async function upsertMedicalProfileRequest(
  input: UpsertMedicalProfileInput,
): Promise<MedicalProfile> {
  const response = await apiRequest('/api/profile', {
    method: 'PUT',
    body: input,
  })
  if (!response.ok) {
    throw new ApiError(response.status, 'No se pudo guardar la ficha médica.')
  }
  const data: unknown = await response.json()
  return medicalProfileSchema.parse(data)
}
