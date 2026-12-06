import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { AppLayout } from '../../app/AppLayout'
import { useAuth } from '../auth/use-auth'
import { getMedicalProfileRequest } from '../profile/profile-api'
import { listStudiesRequest } from '../studies/studies-api'

export function DashboardPage() {
  const { user } = useAuth()
  const { data: profile } = useQuery({
    queryKey: ['medical-profile'],
    queryFn: getMedicalProfileRequest,
  })
  const { data: studies } = useQuery({
    queryKey: ['studies', {}],
    queryFn: () => listStudiesRequest({}),
  })

  const hasProfileData = Boolean(
    profile?.diagnosis || profile?.insuranceName || profile?.primaryDoctorName,
  )

  return (
    <AppLayout>
      <div className="space-y-6">
        <section className="rounded-2xl border border-teal-200 bg-white p-5 shadow-xs">
          <div className="flex items-start justify-between gap-4">
            <div>
              <p className="text-xs font-semibold tracking-wide text-teal-700 uppercase">
                Ficha de Emergencia
              </p>
              <h1 className="mt-1 text-xl font-bold text-slate-900">
                {profile?.diagnosis ?? 'Completá tu ficha médica rápida'}
              </h1>
            </div>
            <Link
              to="/profile"
              className="shrink-0 rounded-lg border border-teal-200 bg-teal-50 px-3 py-1.5 text-xs font-semibold text-teal-800 hover:bg-teal-100"
            >
              Editar ficha
            </Link>
          </div>

          {hasProfileData ? (
            <dl className="mt-4 grid gap-3 text-sm sm:grid-cols-2">
              {profile?.insuranceName && (
                <div className="rounded-xl bg-slate-50 p-3">
                  <dt className="text-xs font-medium text-slate-500">Obra Social</dt>
                  <dd className="mt-0.5 font-semibold text-slate-900">
                    {profile.insuranceName}
                    {profile.insurancePlan ? ` · Plan ${profile.insurancePlan}` : ''}
                  </dd>
                  {profile.insuranceMemberId && (
                    <dd className="text-xs text-slate-600">Afiliado: {profile.insuranceMemberId}</dd>
                  )}
                  {profile.insurancePhone && (
                    <dd className="text-xs text-slate-600">Urgencias: {profile.insurancePhone}</dd>
                  )}
                </div>
              )}

              {profile?.primaryDoctorName && (
                <div className="rounded-xl bg-slate-50 p-3">
                  <dt className="text-xs font-medium text-slate-500">Médica de Cabecera</dt>
                  <dd className="mt-0.5 font-semibold text-slate-900">{profile.primaryDoctorName}</dd>
                  {profile.primaryDoctorSpecialty && (
                    <dd className="text-xs text-slate-600">{profile.primaryDoctorSpecialty}</dd>
                  )}
                  {profile.primaryDoctorContact && (
                    <dd className="text-xs text-slate-600">{profile.primaryDoctorContact}</dd>
                  )}
                </div>
              )}

              {profile?.emergencyNotes && (
                <div className="rounded-xl border border-amber-200 bg-amber-50 p-3 sm:col-span-2">
                  <dt className="text-xs font-semibold text-amber-900">Notas de emergencia</dt>
                  <dd className="mt-0.5 text-amber-950">{profile.emergencyNotes}</dd>
                </div>
              )}
            </dl>
          ) : (
            <p className="mt-2 text-sm text-slate-600">
              Sesión iniciada como <strong className="text-slate-900">{user?.email}</strong>.
              Cargá tu obra social, médica de cabecera y diagnóstico para tenerlos a mano en un toque.
            </p>
          )}
        </section>

        <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
          <div className="flex items-center justify-between">
            <h2 className="text-base font-semibold text-slate-900">Estudios recientes</h2>
            <Link to="/studies" className="text-sm font-medium text-teal-700 hover:underline">
              Ver todos
            </Link>
          </div>

          {studies && studies.length > 0 ? (
            <ul className="mt-3 divide-y divide-slate-100">
              {studies.slice(0, 5).map((study) => (
                <li key={study.id} className="py-2.5">
                  <Link
                    to={`/studies/${study.id}`}
                    className="flex items-center justify-between gap-4 hover:text-teal-700"
                  >
                    <div>
                      <p className="text-sm font-medium text-slate-900">{study.title}</p>
                      <p className="text-xs text-slate-500">
                        {study.studyDate} · {study.fileCount} archivo(s)
                      </p>
                    </div>
                    <span className="text-xs font-medium text-teal-700">Abrir →</span>
                  </Link>
                </li>
              ))}
            </ul>
          ) : (
            <p className="mt-3 text-sm text-slate-500">
              Todavía no cargaste estudios. Podés subir tus PDFs desde la sección Estudios.
            </p>
          )}
        </section>
      </div>
    </AppLayout>
  )
}
