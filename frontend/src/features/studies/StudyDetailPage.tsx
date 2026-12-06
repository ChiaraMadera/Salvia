import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type ChangeEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { AppLayout } from '../../app/AppLayout'
import {
  deleteStudyFileRequest,
  deleteStudyRequest,
  getStudyDetailRequest,
  getStudyFileDownloadUrlRequest,
  uploadStudyFileRequest,
  validateStudyFile,
} from './studies-api'

function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`
}

export function StudyDetailPage() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [uploadError, setUploadError] = useState<string | null>(null)
  const [isOpeningFileId, setIsOpeningFileId] = useState<string | null>(null)

  const { data: study, isLoading } = useQuery({
    queryKey: ['study-detail', id],
    queryFn: () => getStudyDetailRequest(id),
    enabled: Boolean(id),
  })

  const uploadMutation = useMutation({
    mutationFn: (file: File) => uploadStudyFileRequest(id, file),
    onSuccess: () => {
      setUploadError(null)
      void queryClient.invalidateQueries({ queryKey: ['study-detail', id] })
      void queryClient.invalidateQueries({ queryKey: ['studies'] })
    },
    onError: (error: unknown) => {
      setUploadError(error instanceof Error ? error.message : 'Error al subir el archivo.')
    },
  })

  const deleteFileMutation = useMutation({
    mutationFn: (fileId: string) => deleteStudyFileRequest(id, fileId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['study-detail', id] })
      void queryClient.invalidateQueries({ queryKey: ['studies'] })
    },
  })

  const deleteStudyMutation = useMutation({
    mutationFn: () => deleteStudyRequest(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['studies'] })
      navigate('/studies', { replace: true })
    },
  })

  function handleFileChange(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file) return

    const validationError = validateStudyFile(file)
    if (validationError) {
      setUploadError(validationError)
      return
    }

    setUploadError(null)
    uploadMutation.mutate(file)
  }

  async function handleOpenFile(fileId: string) {
    setIsOpeningFileId(fileId)
    try {
      const downloadUrl = await getStudyFileDownloadUrlRequest(id, fileId)
      window.open(downloadUrl, '_blank', 'noopener,noreferrer')
    } catch (error: unknown) {
      setUploadError(error instanceof Error ? error.message : 'No se pudo abrir el archivo.')
    } finally {
      setIsOpeningFileId(null)
    }
  }

  return (
    <AppLayout>
      <div className="mb-4">
        <Link to="/studies" className="text-sm font-medium text-teal-700 hover:underline">
          ← Volver a Estudios
        </Link>
      </div>

      {isLoading || !study ? (
        <p className="text-sm text-slate-600">Cargando estudio...</p>
      ) : (
        <div className="space-y-6">
          <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
            <div className="flex flex-wrap items-start justify-between gap-4">
              <div>
                <h1 className="text-xl font-bold text-slate-900">{study.title}</h1>
                <p className="mt-1 text-sm text-slate-500">Fecha: {study.studyDate}</p>
              </div>
              <button
                type="button"
                onClick={() => deleteStudyMutation.mutate()}
                disabled={deleteStudyMutation.isPending}
                className="rounded-lg border border-rose-200 px-3 py-1.5 text-xs font-semibold text-rose-700 hover:bg-rose-50"
              >
                Eliminar estudio
              </button>
            </div>

            {study.notes && <p className="mt-3 text-sm text-slate-700">{study.notes}</p>}

            {study.tags.length > 0 && (
              <div className="mt-3 flex flex-wrap gap-1.5">
                {study.tags.map((tag) => (
                  <span key={tag} className="rounded-md bg-slate-100 px-2 py-0.5 text-xs text-slate-600">
                    #{tag}
                  </span>
                ))}
              </div>
            )}
          </section>

          <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <div>
                <h2 className="text-base font-semibold text-slate-900">Archivos adjuntos</h2>
                <p className="text-xs text-slate-500">PDF, JPEG, PNG o WebP hasta 25 MB.</p>
              </div>

              <label className="cursor-pointer rounded-lg bg-teal-700 px-4 py-2 text-sm font-semibold text-white transition hover:bg-teal-800">
                <span>{uploadMutation.isPending ? 'Subiendo...' : 'Adjuntar archivo'}</span>
                <input
                  type="file"
                  accept="application/pdf,image/jpeg,image/png,image/webp"
                  aria-label="Adjuntar archivo"
                  onChange={handleFileChange}
                  disabled={uploadMutation.isPending}
                  className="sr-only"
                />
              </label>
            </div>

            {uploadError && (
              <div
                role="alert"
                className="mt-4 rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-sm text-rose-800"
              >
                {uploadError}
              </div>
            )}

            {study.files.length === 0 ? (
              <p className="mt-4 text-sm text-slate-500">
                Este estudio todavía no tiene archivos adjuntos.
              </p>
            ) : (
              <ul className="mt-4 divide-y divide-slate-100">
                {study.files.map((file) => (
                  <li key={file.id} className="flex flex-wrap items-center justify-between gap-3 py-3">
                    <div>
                      <p className="text-sm font-medium text-slate-900">{file.fileName}</p>
                      <p className="text-xs text-slate-500">
                        {file.contentType} · {formatFileSize(file.sizeBytes)}
                      </p>
                    </div>
                    <div className="flex items-center gap-2">
                      <button
                        type="button"
                        onClick={() => void handleOpenFile(file.id)}
                        disabled={isOpeningFileId === file.id}
                        className="rounded-lg border border-teal-200 bg-teal-50 px-3 py-1.5 text-xs font-semibold text-teal-800 hover:bg-teal-100"
                      >
                        {isOpeningFileId === file.id ? 'Abriendo...' : 'Ver archivo'}
                      </button>
                      <button
                        type="button"
                        onClick={() => deleteFileMutation.mutate(file.id)}
                        disabled={deleteFileMutation.isPending}
                        className="rounded-lg border border-slate-200 px-2.5 py-1.5 text-xs text-slate-600 hover:bg-slate-100"
                      >
                        Quitar
                      </button>
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>
      )}
    </AppLayout>
  )
}
