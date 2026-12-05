# Salvia

![.NET](https://img.shields.io/badge/.NET-8%2F9-512BD4?logo=dotnet&logoColor=white)
![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-Strict-3178C6?logo=typescript&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![PWA](https://img.shields.io/badge/PWA-Ready-5A0FC8?logo=pwa&logoColor=white)
![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)

Aplicación web progresiva (PWA) privada para centralizar el historial médico personal orientado al seguimiento de **Hiperplasia Suprarrenal Congénita (HSC) perdedora de sal**. Reúne estudios y PDFs multipágina, medicación e historial de dosis, consultas médicas, signos vitales y registro menstrual irregular en una sola herramienta usable desde computadora y teléfono, con costo operativo cero.

---

## Tabla de contenidos

- [Funcionalidades principales](#funcionalidades-principales)
- [Arquitectura y stack tecnológico](#arquitectura-y-stack-tecnológico)
- [Estructura del proyecto](#estructura-del-proyecto)
- [Primeros pasos](#primeros-pasos)
  - [Prerrequisitos](#prerrequisitos)
  - [Variables de entorno](#variables-de-entorno)
  - [Instalación y ejecución local](#instalación-y-ejecución-local)
- [Pruebas (TDD)](#pruebas-tdd)
- [Seguridad y privacidad](#seguridad-y-privacidad)
- [Flujo de trabajo y convenciones](#flujo-de-trabajo-y-convenciones)
- [Hoja de ruta (Roadmap)](#hoja-de-ruta-roadmap)
- [Documentación](#documentación)
- [Licencia](#licencia)

---

## Funcionalidades principales

- **Ficha médica rápida:** Obra social, médica de cabecera y diagnóstico/notas de emergencia accesibles en un toque.
- **Estudios y resultados:** Organización por categorías, carga de uno o más PDFs multipágina o imágenes por estudio y búsqueda por fecha, título o etiquetas.
- **Medicación e historial de dosis:** Esquema actual, historial inmutable de cambios de dosis y registro de tomas diarias.
- **Consultas médicas:** Destacado automático de la última consulta e historial completo con indicaciones.
- **Signos vitales:** Seguimiento de presión arterial, peso y altura entre consultas o asociados a una visita médica.
- **Registro menstrual (modo irregular):** Registro de inicio, fin e intensidad con cálculo de duración e intervalos reales, sin predicciones engañosas.

---

## Arquitectura y stack tecnológico

El backend sigue **Clean Architecture** (`Domain` ← `Application` ← `Infrastructure` / `Api`) organizada por módulos (*Screaming Architecture*), y el frontend sigue una arquitectura **Feature-Based** con separación *Container / Presentational*.

| Capa | Tecnologías | Hosting (Capa gratuita) |
| :--- | :--- | :--- |
| **Frontend (PWA)** | React, TypeScript (`strict`), Vite, Tailwind CSS, TanStack Query, Zod, `vite-plugin-pwa` | Cloudflare Pages / Vercel |
| **Backend API** | ASP.NET Core (.NET 11), Entity Framework Core (Npgsql), FluentValidation | Render (Docker) |
| **Base de datos** | PostgreSQL 16 | Neon / Supabase DB |
| **Archivos privados** | Cloudflare R2 (API S3, URLs firmadas temporales) | Cloudflare R2 (10 GB gratis) |
| **Testing** | xUnit, FluentAssertions, Testcontainers, Vitest, React Testing Library | Local / CI |

---

## Estructura del proyecto

```text
salvia/
├── .github/                  # Plantilla de Pull Requests y workflows de CI
├── docs/                     # Especificaciones, ADRs, modelo de datos, pruebas y estándares
├── backend/
│   ├── Salvia.slnx
│   ├── src/
│   │   ├── Salvia.Domain/          # Entidades, Value Objects e invariantes puras
│   │   ├── Salvia.Application/     # Casos de uso, DTOs, validadores y puertos
│   │   ├── Salvia.Infrastructure/  # EF Core, PostgreSQL, Cloudflare R2 y JWT
│   │   └── Salvia.Api/             # Endpoints, middlewares y composición DI
│   └── tests/
│       ├── Salvia.Domain.UnitTests/
│       ├── Salvia.Application.UnitTests/
│       └── Salvia.Api.IntegrationTests/
└── frontend/
    └── src/
        ├── app/              # Router, providers y layouts
        ├── shared/           # Cliente HTTP, componentes UI base y utilidades
        └── features/         # Módulos funcionales (studies, medications, menstrual, etc.)
```

---

## Primeros pasos

### Prerrequisitos

- [.NET SDK 8.0 o 9.0](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/) y `npm`
- [Docker](https://www.docker.com/) (para PostgreSQL local y pruebas de integración con Testcontainers)

### Variables de entorno

Copiar los archivos de ejemplo antes de ejecutar el proyecto (nunca commitear archivos `.env` reales):

**Backend (`backend/src/Salvia.Api/.env` o User Secrets):**

| Variable | Descripción | Ejemplo |
| :--- | :--- | :--- |
| `ConnectionStrings__Default` | Cadena de conexión a PostgreSQL | `Host=localhost;Port=5432;Database=salvia;Username=postgres;Password=postgres` |
| `Jwt__Secret` | Clave secreta para firmar tokens (mín. 32 bytes) | `change-me-in-development-only` |
| `Jwt__Issuer` | Emisor del JWT | `salvia-api` |
| `Jwt__Audience` | Audiencia del JWT | `salvia-web` |
| `R2__AccountId` | Account ID de Cloudflare R2 | `your-account-id` |
| `R2__AccessKeyId` | Access Key del bucket privado | `your-access-key` |
| `R2__SecretAccessKey` | Secret Key del bucket privado | `your-secret-key` |
| `R2__BucketName` | Nombre del bucket privado | `salvia-medical-files` |
| `Cors__AllowedOrigin` | Origen permitido del frontend | `http://localhost:5173` |

**Frontend (`frontend/.env`):**

| Variable | Descripción | Ejemplo |
| :--- | :--- | :--- |
| `VITE_API_BASE_URL` | URL base del backend API | `http://localhost:5000/api` |

### Instalación y ejecución local

**1. Clonar el repositorio**
```bash
git clone <URL_DEL_REPOSITORIO>
cd salvia
```

**2. Levantar el backend**
```bash
cd backend
dotnet restore
dotnet ef database update --project src/Salvia.Infrastructure --startup-project src/Salvia.Api
dotnet run --project src/Salvia.Api
```

**3. Levantar el frontend**
```bash
cd frontend
npm install
npm run dev
```

---

## Pruebas (TDD)

El proyecto se desarrolla siguiendo **TDD (Red → Green → Refactor)**.

```bash
# Backend (unitarias + integración con PostgreSQL vía Testcontainers)
cd backend
dotnet test

# Frontend (unitarias + componentes con Vitest)
cd frontend
npm test
```

---

## Seguridad y privacidad

- **Acceso privado de usuario único:** Registro público deshabilitado en producción; contraseñas protegidas con hash seguro (Argon2id/BCrypt) y sesiones mediante JWT de corta duración + refresh cookie `HttpOnly`.
- **Archivos médicos nunca públicos:** El bucket de Cloudflare R2 tiene el acceso público bloqueado; la subida y descarga se realiza mediante URLs firmadas con expiración máxima de 5 minutos.
- **Validación estricta:** Solo se aceptan archivos `PDF`, `JPEG`, `PNG` y `WebP` hasta 25 MB, validados en backend.

---

## Flujo de trabajo y convenciones

- **Metodologías:** TDD + ODD (Organic Driven Development).
- **Ramas:** `main` siempre estable; trabajo en ramas cortas (`feat/*`, `fix/*`, `docs/*`, `refactor/*`, `test/*`, `chore/*`).
- **Commits:** [Conventional Commits](https://www.conventionalcommits.org/) en inglés e imperativo (`feat(studies): add presigned upload url endpoint`).
- **Pull Requests:** Unidades revisables de hasta ~400 líneas utilizando la plantilla de `.github/pull_request_template.md`.

Detalle completo en [docs/06-estandares-y-flujo-de-trabajo.md](./docs/06-estandares-y-flujo-de-trabajo.md).

---

## Hoja de ruta (Roadmap)

- [x] **Especificaciones y arquitectura** (`docs/`)
- [ ] **Fase 0 — Fundación:** Scaffolding, PostgreSQL + EF Core, Auth privado, Docker y shell PWA
- [ ] **Fase 1 — Dolor principal:** Ficha médica rápida + Estudios y subida/lectura de PDFs con R2
- [ ] **Fase 2 — Seguimiento diario:** Medicación (historial de dosis + tomas diarias) + Registro menstrual irregular
- [ ] **Fase 3 — Contexto clínico:** Consultas médicas + Signos vitales + Dashboard unificado

---

## Documentación

- [Índice general](./docs/README.md)
- [01 — Alcance y Requerimientos (RF / RNF)](./docs/01-alcance-y-requerimientos.md)
- [02 — Historias de Usuario (HU)](./docs/02-historias-de-usuario.md)
- [03 — Arquitectura, Patrones de Diseño y ADRs](./docs/03-arquitectura-y-adrs.md)
- [04 — Modelo de Datos y Contratos de API](./docs/04-modelo-datos-y-api.md)
- [05 — Plan de Pruebas y Hoja de Ruta](./docs/05-plan-de-pruebas.md)
- [06 — Estándares de Ingeniería y Flujo de Trabajo](./docs/06-estandares-y-flujo-de-trabajo.md)

---

## Licencia

Uso personal / privado. *(Definir licencia si en el futuro se publica como código abierto.)*