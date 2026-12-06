import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { AppLayout } from '../../app/AppLayout'
import {
  createStudyCategoryRequest,
  createStudyRequest,
  listStudiesRequest,
  listStudyCategoriesRequest,
} from './studies-api'

export function StudiesPage() {
  const queryClient = useQueryClient()
  const navigate = useNavigate()

  const [selectedCategoryId, setSelectedCategoryId] = useState('')
  const [search, setSearch] = useState('')
  const [isCreateOpen, setIsCreateOpen] = useState(false)
  const [newCategoryName, setNewCategoryName] = useState('')

  const [title, setTitle] = useState('')
  const [studyDate, setStudyDate] = useState(() => new Date().toISOString().slice(0, 10))
  const [categoryId, setCategoryId] = useState('')
  const [notes, setNotes] = useState('')
  const [tagsInput, setTagsInput] = useState('')

  const { data: categories = [] } = useQuery({
    queryKey: ['study-categories'],
    queryFn: listStudyCategoriesRequest,
  })

  const filters = {
    categoryId: selectedCategoryId || undefined,
    search: search || undefined,
  }

  const { data: studies = [], isLoading } = useQuery({
    queryKey: ['studies', filters],
    queryFn: () => listStudiesRequest(filters),
  })

  const createCategoryMutation = useMutation({
    mutationFn: createStudyCategoryRequest,
    onSuccess: () => {
      setNewCategoryName('')
      void queryClient.invalidateQueries({ queryKey: ['study-categories'] })
    },
  })

  const createStudyMutation = useMutation({
    mutationFn: createStudyRequest,
    onSuccess: (created) => {
      void queryClient.invalidateQueries({ queryKey: ['studies'] })
      navigate(`/studies/${created.id}`)
    },
  })

  function handleCreateStudy(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const resolvedCategory = categoryId || categories[0]?.id
    if (!resolvedCategory || !title.trim()) {
      return
    }

    const tags = tagsInput
      .split(',')
      .map((t) => t.trim())
      .filter(Boolean)

    createStudyMutation.mutate({
      categoryId: resolvedCategory,
      studyDate,
      title: title.trim(),
      notes: notes.trim() || null,
      tags,
    })
  }

  function handleCreateCategory(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!newCategoryName.trim()) return
    createCategoryMutation.mutate(newCategoryName.trim())
  }

  const categoryNameById = new Map(categories.map((c) => [c.id, c.name]))

  return (
    <AppLayout>
      <div className="mb-6 flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Estudios y Resultados</h1>
          <p className="mt-1 text-sm text-slate-600">
            Centralizá tus análisis, ecografías y PDFs multipágina en almacenamiento privado.
          </p>
        </div>

        <button
          type="button"
          onClick={() => setIsCreateOpen((open) => !open)}
          className="rounded-lg bg-teal-700 px-4 py-2 text-sm font-semibold text-white shadow-xs transition hover:bg-teal-800"
        >
          {isCreateOpen ? 'Cancelar' : '+ Nuevo estudio'}
        </button>
      </div>

      {isCreateOpen && (
        <form
          onSubmit={handleCreateStudy}
          className="mb-6 space-y-4 rounded-2xl border border-teal-200 bg-white p-5 shadow-xs"
        >
          <h2 className="text-base font-semibold text-slate-900">Registrar estudio</h2>
          <div className="grid gap-4 sm:grid-cols-2">
            <div>
              <label htmlFor="study-title" className="block text-sm font-medium text-slate-700">
                Título
              </label>
              <input
                id="study-title"
                type="text"
                required
                value={title}
                onChange={(e) => setTitle(e.target.value)}
                placeholder="Ej. Laboratorio hormonal completo"
                className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-teal-600 focus:outline-none"
              />
            </div>

            <div>
              <label htmlFor="study-date" className="block text-sm font-medium text-slate-700">
                Fecha del estudio
              </label>
              <input
                id="study-date"
                type="date"
                required
                value={studyDate}
                onChange={(e) => setStudyDate(e.target.value)}
                className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-teal-600 focus:outline-none"
              />
            </div>

            <div>
              <label htmlFor="study-category" className="block text-sm font-medium text-slate-700">
                Categoría
              </label>
              <select
                id="study-category"
                value={categoryId || categories[0]?.id || ''}
                onChange={(e) => setCategoryId(e.target.value)}
                className="mt-1 block w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-teal-600 focus:outline-none"
              >
                {categories.map((cat) => (
                  <option key={cat.id} value={cat.id}>
                    {cat.name}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label htmlFor="study-tags" className="block text-sm font-medium text-slate-700">
                Etiquetas (separadas por coma)
              </label>
              <input
                id="study-tags"
                type="text"
                value={tagsInput}
                onChange={(e) => setTagsInput(e.target.value)}
                placeholder="cortisol, 17-ohp, renina"
                className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-teal-600 focus:outline-none"
              />
            </div>

            <div className="sm:col-span-2">
              <label htmlFor="study-notes" className="block text-sm font-medium text-slate-700">
                Notas (opcional)
              </label>
              <textarea
                id="study-notes"
                rows={2}
                value={notes}
                onChange={(e) => setNotes(e.target.value)}
                className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-teal-600 focus:outline-none"
              />
            </div>
          </div>

          <div className="flex justify-end">
            <button
              type="submit"
              disabled={createStudyMutation.isPending}
              className="rounded-lg bg-teal-700 px-4 py-2 text-sm font-semibold text-white hover:bg-teal-800 disabled:opacity-60"
            >
              {createStudyMutation.isPending ? 'Creando...' : 'Crear y adjuntar archivos'}
            </button>
          </div>
        </form>
      )}

      <section className="mb-6 space-y-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-xs">
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => setSelectedCategoryId('')}
            className={`rounded-full px-3 py-1 text-xs font-medium transition ${
              selectedCategoryId === ''
                ? 'bg-teal-700 text-white'
                : 'bg-slate-100 text-slate-700 hover:bg-slate-200'
            }`}
          >
            Todas
          </button>
          {categories.map((cat) => (
            <button
              key={cat.id}
              type="button"
              onClick={() => setSelectedCategoryId(cat.id)}
              className={`rounded-full px-3 py-1 text-xs font-medium transition ${
                selectedCategoryId === cat.id
                  ? 'bg-teal-700 text-white'
                  : 'bg-slate-100 text-slate-700 hover:bg-slate-200'
              }`}
            >
              {cat.name}
            </button>
          ))}
        </div>

        <div className="flex flex-col gap-3 sm:flex-row">
          <input
            type="search"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Buscar por título, notas o etiquetas..."
            className="flex-1 rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-teal-600 focus:outline-none"
          />

          <form onSubmit={handleCreateCategory} className="flex gap-2">
            <input
              type="text"
              value={newCategoryName}
              onChange={(e) => setNewCategoryName(e.target.value)}
              placeholder="Nueva categoría"
              aria-label="Nueva categoría"
              className="w-40 rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-teal-600 focus:outline-none"
            />
            <button
              type="submit"
              disabled={createCategoryMutation.isPending}
              className="rounded-lg border border-slate-300 px-3 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-100"
            >
              Agregar
            </button>
          </form>
        </div>
      </section>

      {isLoading ? (
        <p className="text-sm text-slate-600">Cargando estudios...</p>
      ) : studies.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-8 text-center">
          <p className="text-sm text-slate-600">No se encontraron estudios con estos filtros.</p>
        </div>
      ) : (
        <ul className="space-y-3">
          {studies.map((study) => (
            <li
              key={study.id}
              className="rounded-2xl border border-slate-200 bg-white p-4 shadow-xs transition hover:border-teal-300"
            >
              <Link to={`/studies/${study.id}`} className="block">
                <div className="flex flex-wrap items-start justify-between gap-2">
                  <div>
                    <h2 className="text-base font-semibold text-slate-900">{study.title}</h2>
                    <p className="mt-0.5 text-xs text-slate-500">
                      {study.studyDate} · {categoryNameById.get(study.categoryId) ?? 'Estudio'} ·{' '}
                      {study.fileCount} archivo(s)
                    </p>
                  </div>
                  <span className="text-xs font-semibold text-teal-700">Ver detalle →</span>
                </div>

                {study.tags.length > 0 && (
                  <div className="mt-2 flex flex-wrap gap-1.5">
                    {study.tags.map((tag) => (
                      <span
                        key={tag}
                        className="rounded-md bg-slate-100 px-2 py-0.5 text-xs text-slate-600"
                      >
                        #{tag}
                      </span>
                    ))}
                  </div>
                )}
              </Link>
            </li>
          ))}
        </ul>
      )}
    </AppLayout>
  )
}
