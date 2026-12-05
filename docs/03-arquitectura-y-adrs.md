# 03 — Arquitectura y Decisiones Técnicas (ADRs)

Este documento define el patrón arquitectónico del backend y del frontend, la estructura de carpetas del monorepo y los **Architecture Decision Records (ADRs)** que justifican cada elección tecnológica.

---

## 1. Vista general del sistema

```mermaid
flowchart LR
    User["Usuario (PC / Celular PWA)"] -->|HTTPS| FE["Frontend SPA/PWA<br/>React + Vite + TS<br/>(Cloudflare Pages / Vercel)"]
    FE -->|REST JSON + JWT| API["Backend API<br/>ASP.NET Core (.NET 8/9)<br/>(Render Docker)"]
    API -->|EF Core / SQL| DB[("PostgreSQL 16<br/>(Neon / Supabase DB)")]
    API -->|Genera Presigned URL| R2[("Cloudflare R2<br/>Bucket Privado")]
    FE -.->|PUT/GET directo<br/>URL firmada <= 5 min| R2
```

---

## 2. Patrón arquitectónico y Patrones de Diseño

### 2.1 Backend (.NET): Clean Architecture + Screaming Architecture
Se adopta **Clean Architecture** estricta con regla de dependencia hacia el centro (`Api` / `Infrastructure` → `Application` → `Domain`), organizando internamente cada capa por módulo del dominio (*Screaming Architecture*: `Studies`, `Medications`, `Appointments`, `Vitals`, `Menstrual`, `Profile`) para que la estructura exprese el negocio y no el framework.

```mermaid
flowchart TB
    Api["GestorSalud.Api<br/>(Endpoints, Middlewares, Auth, DI)"] --> App["GestorSalud.Application<br/>(Use Cases, DTOs, Validators, Puertos/Interfaces)"]
    Infra["GestorSalud.Infrastructure<br/>(EF Core, PostgreSQL, Cloudflare R2, JWT)"] --> App
    App --> Domain["GestorSalud.Domain<br/>(Entidades, Value Objects, Reglas e Invariantes Puras)"]
```

**Responsabilidad de cada capa:**
- **`GestorSalud.Domain` (cero dependencias externas):** Entidades ricas con invariantes protegidas (ej. `Medication.ChangeRegimen(...)`), Value Objects (`BloodPressure`, `MenstrualPeriod`) y excepciones/errores de dominio.
- **`GestorSalud.Application` (depende solo de `Domain`):** Casos de uso (Commands/Queries por feature), validadores (`FluentValidation`), DTOs inmutables (`record`) e interfaces de salida/puertos (`IStudyRepository`, `IFileStorageService`, `IUnitOfWork`, `ITokenService`, `IClock`).
- **`GestorSalud.Infrastructure` (depende de `Application`):** Implementaciones concretas: `AppDbContext` y repositorios con EF Core + Npgsql, `CloudflareR2StorageService`, `JwtTokenService`, `Argon2PasswordHasher`.
- **`GestorSalud.Api` (Composition Root):** Endpoints HTTP livianos (Minimal APIs o Controllers sin lógica de negocio), mapeo de `Result` a HTTP/`ProblemDetails`, configuración de CORS, Swagger/OpenAPI e inyección de dependencias.

```text
backend/
├── GestorSalud.sln
├── src/
│   ├── GestorSalud.Domain/
│   │   ├── Common/                 # Entity base, Result/DomainError, ValueObject
│   │   ├── Profile/
│   │   ├── Studies/
│   │   ├── Medications/
│   │   ├── Appointments/
│   │   ├── Vitals/                 # BloodPressure Value Object, VitalMeasurement
│   │   └── Menstrual/              # MenstrualEntry, cálculo de duración/intervalos
│   ├── GestorSalud.Application/
│   │   ├── Abstractions/           # IUnitOfWork, IFileStorageService, ITokenService, IClock
│   │   └── Features/
│   │       ├── Auth/
│   │       ├── Profile/
│   │       ├── Studies/
│   │       ├── Medications/
│   │       ├── Appointments/
│   │       ├── Vitals/
│   │       └── Menstrual/
│   ├── GestorSalud.Infrastructure/
│   │   ├── Persistence/            # AppDbContext, Configurations, Repositories, Migrations
│   │   ├── Storage/                # CloudflareR2StorageService
│   │   └── Auth/                   # JwtTokenService, PasswordHasher
│   └── GestorSalud.Api/
│       ├── Program.cs
│       ├── Endpoints/              # Agrupados por módulo
│       └── Middlewares/            # ExceptionHandling -> ProblemDetails (RFC 7807)
└── tests/
    ├── GestorSalud.Domain.UnitTests/
    ├── GestorSalud.Application.UnitTests/
    └── GestorSalud.Api.IntegrationTests/
```

### 2.2 Frontend (React): Feature-Based + Container/Presentational
Organizado por módulo funcional con separación clara entre lógica de datos (hooks de TanStack Query + clientes HTTP + esquemas Zod) y componentes de presentación puros:

```text
frontend/
├── public/                         # Íconos PWA y assets estáticos
└── src/
    ├── app/                        # Router, QueryClientProvider, AuthProvider, layouts
    ├── shared/                     # Cliente HTTP, componentes UI base (Atomic), tipos comunes
    └── features/
        ├── auth/
        ├── dashboard/
        ├── profile/
        ├── studies/
        ├── medications/
        ├── appointments/
        ├── vitals/
        └── menstrual/
```

### 2.3 Patrones de Diseño aplicados (y por qué)
Solo se incorporan patrones que resuelven una tensión concreta del dominio o facilitan las pruebas (TDD):

| Patrón | Problema real que resuelve en `gestor-salud` | Dónde se aplica |
| :--- | :--- | :--- |
| **Ports & Adapters (Hexagonal)** | Desacoplar lógica de negocio de Cloudflare R2, PostgreSQL y JWT para poder testear en aislamiento y cambiar de proveedor sin tocar el dominio. | Interfaces en `Application/Abstractions` implementadas en `Infrastructure`. |
| **Repository + Unit of Work** | Encapsular consultas complejas (filtros de estudios, cierre transaccional de régimen anterior + alta del nuevo) y controlar límites transaccionales. | `Application` (interfaces) + `Infrastructure/Persistence`. |
| **Result Pattern** | Modelar errores de negocio esperables (archivo inválido, fecha fin < inicio, credenciales inválidas) sin usar excepciones como control de flujo. | Retorno estándar de `Domain` y `Application`, mapeado a `ProblemDetails` en `Api`. |
| **Value Object** | Garantizar invariantes al construir datos compuestos (ej. `BloodPressure` exige sistólica y diastólica válidas en par; `FileMetadata` valida MIME y tamaño). | `GestorSalud.Domain`. |
| **Factory Method (en Entidades)** | Impedir estados inválidos desde la creación de una entidad (constructores privados + `Create(...)` que retorna `Result<T>`). | Entidades en `GestorSalud.Domain`. |
| **CQRS liviano (por Use Case)** | Separar operaciones de lectura optimizadas (proyecciones sin tracking) de comandos que modifican estado y validan invariantes. | `GestorSalud.Application/Features/*`. |
| **Container / Presentational** | Mantener componentes React testeables y reutilizables separando fetching/estado de la vista. | `frontend/src/features/*`. |

---

## 3. Architecture Decision Records (ADRs)

### ADR-001: React + TypeScript + Vite (SPA/PWA) en lugar de Next.js
- **Decisión:** Usar Vite + React + TypeScript + Tailwind CSS + `vite-plugin-pwa`.
- **Justificación:** La aplicación es 100% privada detrás de autenticación. No requiere SEO ni Server-Side Rendering (SSR). Evitar Next.js elimina complejidad de cachés de servidor, Server Actions y acoplamiento al runtime de Node, produciendo archivos estáticos desplegables gratis en Cloudflare Pages o Vercel.
- **Trade-off aceptado:** No hay renderizado inicial en servidor; el bundle se descarga en el cliente (irrelevante para una app personal con caché PWA).

### ADR-002: Backend propio en ASP.NET Core (.NET 8/9) + EF Core
- **Decisión:** Construir una Web API en ASP.NET Core (Minimal APIs o Controllers livianos) con Entity Framework Core (proveedor Npgsql) y FluentValidation.
- **Justificación:** Combina el objetivo de aprendizaje de .NET con un ecosistema maduro, tipado fuerte, excelente rendimiento en contenedores livianos (Docker) y migraciones declarativas sobre PostgreSQL.
- **Trade-off aceptado:** Mayor tiempo inicial de desarrollo frente a usar un BaaS directo (como Supabase) y posible *cold start* en capas gratuitas de hosting de contenedores (mitigado en UX con indicador de carga en el frontend).

### ADR-003: PostgreSQL 16 en Neon o Supabase DB (capa gratuita)
- **Decisión:** Utilizar PostgreSQL gestionado en capa gratuita.
- **Justificación:** El dominio es relacional (estudios vinculados a categorías y consultas, medicamentos con historial de regímenes y tomas diarias, mediciones opcionalmente ligadas a consultas). Además, el usuario ya domina PostgreSQL y EF Core cuenta con soporte de primera clase vía `Npgsql`.
- **Trade-off aceptado:** Límites de almacenamiento y cómputo de la capa gratuita (~500 MB DB), ampliamente suficientes para décadas de registros de un solo usuario.

### ADR-004: Cloudflare R2 con Presigned URLs para archivos médicos
- **Decisión:** Almacenar PDFs e imágenes en un bucket privado de Cloudflare R2 y transferir archivos directamente entre el navegador y R2 mediante URLs firmadas generadas por la API.
- **Justificación:**
  1. Los hostings gratuitos de contenedores tienen disco efímero (se borra en cada deploy o reinicio).
  2. Cloudflare R2 ofrece 10 GB gratuitos y \$0 de costo de salida (*egress*) usando la API estándar de S3 (SDK oficial de AWS en .NET).
  3. Subir archivos directo con *presigned URLs* evita pasar PDFs grandes por la RAM limitada del contenedor .NET.
- **Trade-off aceptado:** Requiere configurar CORS en el bucket R2 y un flujo de subida en dos pasos (`upload-url` → `PUT` a R2 → `confirm`).

### ADR-005: Autenticación de usuario único (JWT + Refresh Cookie)
- **Decisión:** Implementar autenticación propia con un único usuario inicializado por seed/CLI, registro público deshabilitado, JWT de acceso de corta duración (15 min) y refresh token en cookie `HttpOnly`.
- **Justificación:** Minimiza la superficie de ataque para datos médicos personales y elimina dependencias de proveedores de identidad externos.
- **Trade-off aceptado:** La recuperación de contraseña se realiza manualmente vía consola/CLI o base de datos en lugar de un flujo automático por correo.
