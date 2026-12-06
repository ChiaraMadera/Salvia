import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { AppLayout } from '../../app/AppLayout'
import {
  getMedicalProfileRequest,
  upsertMedicalProfileRequest,
  type MedicalProfile,
  type UpsertMedicalProfileInput,
} from './profile-api'

interface ProfileFormProps {
  initialProfile: MedicalProfile
  isSaving: boolean
  isSaved: boolean
  errorMessage: string | null
  onSave: (input: UpsertMedicalProfileInput) => void
}

function ProfileForm({
  initialProfile,
  isSaving,
  isSaved,
  errorMessage,
  onSave,
}: ProfileFormProps) {
  const [insuranceName, setInsuranceName] = useState(initialProfile.insuranceName ?? '')
  const [insurancePlan, setInsurancePlan] = useState(initialProfile.insurancePlan ?? '')
  const [insuranceMemberId, setInsuranceMemberId] = useState(initialProfile.insuranceMemberId ?? '')
  const [insurancePhone, setInsurancePhone] = useState(initialProfile.insurancePhone ?? '')
  const [primaryDoctorName, setPrimaryDoctorName] = useState(initialProfile.primaryDoctorName ?? '')
  const [primaryDoctorSpecialty, setPrimaryDoctorSpecialty] = useState(initialProfile.primaryDoctorSpecialty ?? '')
  const [primaryDoctorContact, setPrimaryDoctorContact] = useState(initialProfile.primaryDoctorContact ?? '')
  const [diagnosis, setDiagnosis] = useState(initialProfile.diagnosis ?? '')
  const [emergencyNotes, setEmergencyNotes] = useState(initialProfile.emergencyNotes ?? '')

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    onSave({
      insuranceName: insuranceName || null,
      insurancePlan: insurancePlan || null,
      insuranceMemberId: insuranceMemberId || null,
      insurancePhone: insurancePhone || null,
      primaryDoctorName: primaryDoctorName || null,
      primaryDoctorSpecialty: primaryDoctorSpecialty || null,
      primaryDoctorContact: primaryDoctorContact || null,
      diagnosis: diagnosis || null,
      emergencyNotes: emergencyNotes || null,
    })
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-6">
      <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
        <h2 className="text-base font-semibold text-slate-900">Diagnóstico y Emergencia</h2>
        <div className="mt-4 space-y-4">
          <div>
            <label htmlFor="diagnosis" className="block text-sm font-medium text-slate-700">
              Diagnóstico principal
            </label>
            <input
              id="diagnosis"
              type="text"
              value={diagnosis}
              onChange={(e) => setDiagnosis(e.target.value)}
              placeholder="Ej. Hiperplasia Suprarrenal Congénita (perdedora de sal)"
              className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-teal-600 focus:ring-2 focus:ring-teal-600/20 focus:outline-none"
            />
          </div>
          <div>
            <label htmlFor="emergencyNotes" className="block text-sm font-medium text-slate-700">
              Notas de emergencia
            </label>
            <textarea
              id="emergencyNotes"
              rows={3}
              value={emergencyNotes}
              onChange={(e) => setEmergencyNotes(e.target.value)}
              placeholder="Indicaciones clave ante fiebre, estrés agudo o urgencias"
              className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-teal-600 focus:ring-2 focus:ring-teal-600/20 focus:outline-none"
            />
          </div>
        </div>
      </section>

      <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
        <h2 className="text-base font-semibold text-slate-900">Obra Social / Prepaga</h2>
        <div className="mt-4 grid gap-4 sm:grid-cols-2">
          <div>
            <label htmlFor="insuranceName" className="block text-sm font-medium text-slate-700">
              Obra social
            </label>
            <input
              id="insuranceName"
              type="text"
              value={insuranceName}
              onChange={(e) => setInsuranceName(e.target.value)}
              className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-teal-600 focus:ring-2 focus:ring-teal-600/20 focus:outline-none"
            />
          </div>
          <div>
            <label htmlFor="insurancePlan" className="block text-sm font-medium text-slate-700">
              Plan
            </label>
            <input
              id="insurancePlan"
              type="text"
              value={insurancePlan}
              onChange={(e) => setInsurancePlan(e.target.value)}
              className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-teal-600 focus:ring-2 focus:ring-teal-600/20 focus:outline-none"
            />
          </div>
          <div>
            <label htmlFor="insuranceMemberId" className="block text-sm font-medium text-slate-700">
              Número de afiliado
            </label>
            <input
              id="insuranceMemberId"
              type="text"
              value={insuranceMemberId}
              onChange={(e) => setInsuranceMemberId(e.target.value)}
              className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-teal-600 focus:ring-2 focus:ring-teal-600/20 focus:outline-none"
            />
          </div>
          <div>
            <label htmlFor="insurancePhone" className="block text-sm font-medium text-slate-700">
              Teléfono de urgencias
            </label>
            <input
              id="insurancePhone"
              type="tel"
              value={insurancePhone}
              onChange={(e) => setInsurancePhone(e.target.value)}
              className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-teal-600 focus:ring-2 focus:ring-teal-600/20 focus:outline-none"
            />
          </div>
        </div>
      </section>

      <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
        <h2 className="text-base font-semibold text-slate-900">Médica de Cabecera</h2>
        <div className="mt-4 grid gap-4 sm:grid-cols-2">
          <div>
            <label htmlFor="primaryDoctorName" className="block text-sm font-medium text-slate-700">
              Nombre
            </label>
            <input
              id="primaryDoctorName"
              type="text"
              value={primaryDoctorName}
              onChange={(e) => setPrimaryDoctorName(e.target.value)}
              className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-teal-600 focus:ring-2 focus:ring-teal-600/20 focus:outline-none"
            />
          </div>
          <div>
            <label htmlFor="primaryDoctorSpecialty" className="block text-sm font-medium text-slate-700">
              Especialidad
            </label>
            <input
              id="primaryDoctorSpecialty"
              type="text"
              value={primaryDoctorSpecialty}
              onChange={(e) => setPrimaryDoctorSpecialty(e.target.value)}
              className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-teal-600 focus:ring-2 focus:ring-teal-600/20 focus:outline-none"
            />
          </div>
          <div className="sm:col-span-2">
            <label htmlFor="primaryDoctorContact" className="block text-sm font-medium text-slate-700">
              Centro de atención y contacto
            </label>
            <input
              id="primaryDoctorContact"
              type="text"
              value={primaryDoctorContact}
              onChange={(e) => setPrimaryDoctorContact(e.target.value)}
              className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-teal-600 focus:ring-2 focus:ring-teal-600/20 focus:outline-none"
            />
          </div>
        </div>
      </section>

      {errorMessage && (
        <div role="alert" className="rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-sm text-rose-800">
          {errorMessage}
        </div>
      )}

      {isSaved && (
        <div role="status" className="rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-2 text-sm text-emerald-800">
          Ficha médica guardada correctamente.
        </div>
      )}

      <div className="flex justify-end">
        <button
          type="submit"
          disabled={isSaving}
          className="rounded-lg bg-teal-700 px-5 py-2.5 text-sm font-semibold text-white shadow-xs transition hover:bg-teal-800 disabled:opacity-60"
        >
          {isSaving ? 'Guardando...' : 'Guardar ficha'}
        </button>
      </div>
    </form>
  )
}

export function ProfilePage() {
  const queryClient = useQueryClient()
  const { data: profile, isLoading } = useQuery({
    queryKey: ['medical-profile'],
    queryFn: getMedicalProfileRequest,
  })

  const mutation = useMutation({
    mutationFn: upsertMedicalProfileRequest,
    onSuccess: (updated) => {
      queryClient.setQueryData(['medical-profile'], updated)
    },
  })

  return (
    <AppLayout>
      <div className="mb-6">
        <h1 className="text-2xl font-bold text-slate-900">Ficha Médica Rápida</h1>
        <p className="mt-1 text-sm text-slate-600">
          Datos clave de obra social, médica de cabecera y emergencia siempre a mano.
        </p>
      </div>

      {isLoading || !profile ? (
        <p className="text-sm text-slate-600">Cargando ficha médica...</p>
      ) : (
        <ProfileForm
          key={profile.updatedAt ?? 'empty'}
          initialProfile={profile}
          isSaving={mutation.isPending}
          isSaved={mutation.isSuccess}
          errorMessage={mutation.error instanceof Error ? mutation.error.message : null}
          onSave={(input) => mutation.mutate(input)}
        />
      )}
    </AppLayout>
  )
}
