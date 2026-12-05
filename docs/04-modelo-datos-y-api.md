# 04 — Modelo de Datos y Contratos de API

Este documento especifica el esquema relacional en **PostgreSQL**, las restricciones de integridad y los contratos REST de la API en **ASP.NET Core**.

---

## 1. Diagrama Entidad-Relación (ERD)

```mermaid
erDiagram
    users ||--o| medical_profiles : has
    users ||--o{ appointments : logs
    users ||--o{ studies : owns
    users ||--o{ study_categories : defines
    users ||--o{ medications : takes
    users ||--o{ vital_measurements : records
    users ||--o{ menstrual_entries : tracks

    study_categories ||--o{ studies : classifies
    appointments ||--o{ studies : links_to
    appointments ||--o{ vital_measurements : records_during
    studies ||--o{ study_files : contains
    medications ||--o{ medication_regimens : has_history
    medication_regimens ||--o{ medication_intakes : tracks_daily
```

---

## 2. Tablas e invariantes en PostgreSQL

| Tabla | Columnas principales | Restricciones e índices |
| :--- | :--- | :--- |
| `users` | `id (uuid PK)`, `email (varchar unique)`, `password_hash (text)`, `created_at (timestamptz)` | Índice único en `lower(email)`. |
| `refresh_tokens` | `id (uuid PK)`, `user_id (FK)`, `token_hash (text unique)`, `expires_at (timestamptz)`, `revoked_at (timestamptz nullable)` | Permite rotación y revocación en logout. |
| `medical_profiles` | `id (uuid PK)`, `user_id (FK unique)`, `insurance_name`, `insurance_plan`, `insurance_member_id`, `insurance_phone`, `primary_doctor_name`, `primary_doctor_specialty`, `primary_doctor_contact`, `diagnosis`, `emergency_notes`, `updated_at` | Relación 1:1 estricta con `users`. |
| `study_categories` | `id (uuid PK)`, `user_id (FK)`, `name`, `slug` | Único `(user_id, slug)`. Seed inicial: `bloodwork`, `ultrasound`, `urine`, `other`. |
| `appointments` | `id (uuid PK)`, `user_id (FK)`, `appointment_date (date)`, `doctor_name`, `specialty`, `summary`, `instructions`, `created_at` | Índice `(user_id, appointment_date DESC)`. |
| `studies` | `id (uuid PK)`, `user_id (FK)`, `category_id (FK)`, `appointment_id (FK nullable)`, `study_date (date)`, `title`, `notes`, `tags (text[])`, `created_at` | Índices `(user_id, study_date DESC)` y `category_id`. |
| `study_files` | `id (uuid PK)`, `study_id (FK cascade)`, `storage_key (text unique)`, `file_name`, `content_type`, `size_bytes (bigint)`, `uploaded_at` | `CHECK (size_bytes > 0 AND size_bytes <= 26214400)` (máx. 25 MB). |
| `medications` | `id (uuid PK)`, `user_id (FK)`, `name`, `is_active (bool)`, `notes`, `created_at` | Índice `(user_id, is_active)`. |
| `medication_regimens` | `id (uuid PK)`, `medication_id (FK cascade)`, `dose`, `frequency`, `schedule_slots (text[])`, `start_date (date)`, `end_date (date nullable)`, `change_reason` | Índice parcial único `(medication_id) WHERE end_date IS NULL` (garantiza un solo esquema vigente por medicamento). |
| `medication_intakes` | `id (uuid PK)`, `regimen_id (FK cascade)`, `intake_date (date)`, `slot_label`, `status (varchar)`, `taken_at (timestamptz nullable)` | Único `(regimen_id, intake_date, slot_label)`. `CHECK (status IN ('taken', 'skipped'))`. |
| `vital_measurements` | `id (uuid PK)`, `user_id (FK)`, `appointment_id (FK nullable)`, `measured_at (timestamptz)`, `systolic_bp (int nullable)`, `diastolic_bp (int nullable)`, `weight_kg (numeric(5,2) nullable)`, `height_cm (numeric(5,2) nullable)`, `notes` | `CHECK` exige al menos un campo de medición no nulo y presión en pares válidos (`(systolic_bp IS NULL) = (diastolic_bp IS NULL)`). |
| `menstrual_entries` | `id (uuid PK)`, `user_id (FK)`, `start_date (date)`, `end_date (date nullable)`, `intensity (varchar)`, `notes` | `CHECK (end_date IS NULL OR end_date >= start_date)` y `CHECK (intensity IN ('light', 'moderate', 'heavy'))`. |

---

## 3. Contratos REST de la API

Todas las rutas bajo `/api/*` requieren encabezado `Authorization: Bearer <token>`, excepto `/api/health`, `/api/auth/login`, `/api/auth/refresh` y `/api/auth/logout` (estas dos últimas se autentican mediante la cookie `HttpOnly` de refresh para operar incluso con `accessToken` expirado). Los errores siguen el estándar **RFC 7807 (`ProblemDetails`)**.

### 3.1 Salud y Autenticación
| Método | Ruta | Descripción |
| :--- | :--- | :--- |
| `GET` | `/api/health` | Verifica estado de la API y conectividad con PostgreSQL. |
| `POST` | `/api/auth/login` | Valida credenciales; devuelve `accessToken` y setea cookie `HttpOnly` de refresh. |
| `POST` | `/api/auth/refresh` | Emite nuevo `accessToken` rotando el refresh token vía cookie `HttpOnly`. |
| `POST` | `/api/auth/logout` | Revoca el refresh token actual y limpia la cookie `HttpOnly`. |
| `GET` | `/api/auth/me` | Devuelve los datos básicos del usuario autenticado (requiere Bearer válido). |

### 3.2 Ficha Médica Rápida
| Método | Ruta | Descripción |
| :--- | :--- | :--- |
| `GET` | `/api/profile` | Devuelve la ficha médica y de emergencia del usuario. |
| `PUT` | `/api/profile` | Crea o actualiza los datos de obra social, médica de cabecera y diagnóstico. |

### 3.3 Estudios y Archivos (Flujo Presigned URL con R2)
| Método | Ruta | Descripción |
| :--- | :--- | :--- |
| `GET` | `/api/study-categories` | Lista categorías disponibles. |
| `POST` | `/api/study-categories` | Crea una categoría personalizada. |
| `GET` | `/api/studies` | Lista estudios con filtros opcionales `categoryId`, `search`, `from`, `to`. |
| `POST` | `/api/studies` | Crea el registro de un estudio (metadatos). |
| `GET` / `PUT` / `DELETE` | `/api/studies/{id}` | Consulta detalle (con lista de archivos), edita o elimina un estudio y sus objetos en R2. |
| `POST` | `/api/studies/{id}/files/upload-url` | Valida nombre, `contentType` y `sizeBytes`; devuelve `{ uploadUrl, storageKey, expiresInSeconds }`. |
| `POST` | `/api/studies/{id}/files/confirm` | Confirma que el archivo fue subido a R2 y persiste el registro en `study_files`. |
| `GET` | `/api/studies/{id}/files/{fileId}/download-url` | Devuelve `{ downloadUrl, expiresInSeconds }` (TTL ≤ 300 s). |
| `DELETE` | `/api/studies/{id}/files/{fileId}` | Elimina el archivo de R2 y su registro en base de datos. |

```mermaid
sequenceDiagram
    participant FE as Frontend PWA
    participant API as ASP.NET Core API
    participant R2 as Cloudflare R2
    participant DB as PostgreSQL

    FE->>API: POST /api/studies/{id}/files/upload-url (fileName, contentType, sizeBytes)
    API-->>FE: 200 OK { uploadUrl, storageKey }
    FE->>R2: PUT uploadUrl (PDF binario directo)
    R2-->>FE: 200 OK
    FE->>API: POST /api/studies/{id}/files/confirm (storageKey, fileName, contentType, sizeBytes)
    API->>DB: INSERT INTO study_files
    API-->>FE: 201 Created
```

### 3.4 Medicación y Tomas Diarias
| Método | Ruta | Descripción |
| :--- | :--- | :--- |
| `GET` | `/api/medications` | Lista medicamentos (`?activeOnly=true` por defecto) incluyendo su esquema vigente. |
| `POST` | `/api/medications` | Crea un medicamento junto con su esquema inicial. |
| `POST` | `/api/medications/{id}/regimens` | Registra cambio de dosis/frecuencia cerrando automáticamente el esquema anterior en una transacción. |
| `GET` | `/api/medications/{id}/history` | Devuelve la línea de tiempo completa de regímenes del medicamento. |
| `PATCH` | `/api/medications/{id}/archive` | Marca el medicamento como inactivo y cierra su esquema vigente. |
| `GET` | `/api/intakes?date=YYYY-MM-DD` | Devuelve la lista de tomas esperadas para esa fecha con su estado actual. |
| `PUT` | `/api/intakes` | Crea o actualiza el estado (`taken` / `skipped`) de una toma diaria. |

### 3.5 Consultas Médicas
| Método | Ruta | Descripción |
| :--- | :--- | :--- |
| `GET` | `/api/appointments` | Lista consultas ordenadas por `appointment_date DESC`. |
| `GET` | `/api/appointments/latest` | Devuelve la última consulta registrada (`204 No Content` si no hay ninguna). |
| `POST` / `PUT` / `DELETE` | `/api/appointments/{id?}` | Alta, edición y baja de consultas. |

### 3.6 Mediciones (Signos Vitales)
| Método | Ruta | Descripción |
| :--- | :--- | :--- |
| `GET` | `/api/vitals` | Lista mediciones con filtros opcionales `from`, `to`, `appointmentId`. |
| `POST` / `PUT` / `DELETE` | `/api/vitals/{id?}` | Alta, edición y baja de mediciones. |

### 3.7 Registro Menstrual (Modo Irregular)
| Método | Ruta | Descripción |
| :--- | :--- | :--- |
| `GET` | `/api/menstrual-entries` | Lista períodos ordenados por `start_date DESC` con campos calculados `durationDays` y `daysSincePrevious`. |
| `POST` / `PUT` / `DELETE` | `/api/menstrual-entries/{id?}` | Alta, edición y baja de períodos. |
