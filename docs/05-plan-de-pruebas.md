# 05 — Plan de Pruebas y Hoja de Ruta (MVP)

Este documento define la estrategia de verificación automatizada, los casos de prueba críticos por módulo y el plan de entregas incrementales.

---

## 1. Estrategia y pirámide de pruebas

El enfoque prioriza pruebas de **integración reales contra PostgreSQL** en el backend (donde viven las invariantes críticas) y pruebas unitarias sobre reglas de negocio puras, evitando tests frágiles acoplados a detalles de implementación.

| Capa | Qué se prueba | Herramientas |
| :--- | :--- | :--- |
| **Unit Tests (Backend)** | Reglas puras: cálculo de duración e intervalos menstruales, validadores (FluentValidation), reglas de cambio de esquema de medicación y validación de archivos. | `xUnit`, `FluentAssertions` |
| **Integration Tests (Backend)** | Endpoints REST completos (routing, Auth/JWT, validación, transacciones EF Core, constraints de PostgreSQL) usando `IFileStorageService` doble/mock para R2. | `WebApplicationFactory<Program>`, `Testcontainers.PostgreSql` |
| **Component / Logic Tests (Frontend)** | Validación de formularios (Zod), estados de carga/error, flujos críticos de UI (login, alta de estudio, check de toma diaria, registro menstrual). | `Vitest`, `React Testing Library`, `MSW` |
| **Verificación manual / PWA** | Instalación PWA en celular, responsividad (360px y escritorio), subida/descarga real de PDF multipágina contra R2 y comportamiento ante *cold start*. | Navegador móvil + DevTools Lighthouse |

---

## 2. Matriz de casos de prueba críticos

| ID | Módulo | Caso de prueba | Resultado esperado |
| :--- | :--- | :--- | :--- |
| **TC-01** | Auth | Acceder a una ruta protegida (`/api/auth/me` en Fase 0; `/api/studies` desde Fase 1) sin token o con token expirado | `401 Unauthorized` en formato `ProblemDetails`. |
| **TC-02** | Auth | Login válido → refresh → logout → reintentar refresh con token revocado | Refresh tras logout rechazado con `401`. |
| **TC-03** | Estudios | Solicitar `upload-url` con archivo `.exe` o tamaño > 25 MB | `400 Bad Request`; no se genera URL ni registro en DB. |
| **TC-04** | Estudios | Crear estudio + adjuntar 2 PDFs + consultar detalle + pedir `download-url` | Ambos archivos persisten; `download-url` expira en ≤ 300 s. |
| **TC-05** | Estudios | Filtrar estudios por categoría y texto en `tags` | Devuelve solo estudios coincidentes ordenados por fecha descendente. |
| **TC-06** | Medicación | Registrar cambio de dosis sobre un medicamento activo | El esquema anterior recibe `end_date` y solo el nuevo queda con `end_date = NULL` (verificado en transacción). |
| **TC-07** | Medicación | Marcar toma diaria como `taken` y luego actualizarla a `skipped` en la misma fecha/franja | Upsert exitoso sin duplicar filas (`UNIQUE (regimen_id, intake_date, slot_label)`). |
| **TC-08** | Consultas | Registrar 3 consultas en fechas distintas y consultar `/api/appointments/latest` | Devuelve la consulta con `appointment_date` más reciente. |
| **TC-09** | Mediciones | Intentar guardar medición sin ningún valor, o solo con sistólica sin diastólica | `400 Bad Request` (validación + constraint SQL). |
| **TC-10** | Mediciones | Guardar medición válida vinculada a una consulta existente | Persiste correctamente y aparece al filtrar por `appointmentId`. |
| **TC-11** | Menstrual | Registrar período con `end_date < start_date` | `400 Bad Request`. |
| **TC-12** | Menstrual | Registrar 2 períodos separados por 47 días y consultar listado | `daysSincePrevious = 47`, `durationDays` exacto y ausencia total de campos de predicción. |

---

## 3. Hoja de ruta de entregas (MVP por fases)

Cada fase debe cerrar con pruebas verdes, migraciones limpias y despliegue verificado antes de abrir la siguiente.

| Fase | Alcance | Criterio de salida (Definition of Done) |
| :--- | :--- | :--- |
| **Fase 0 — Fundación** | Estructura de repositorio (`backend/` + `frontend/`), solución .NET 11, EF Core + PostgreSQL, Auth completo, Dockerfile, cliente Vite + PWA base. | Login funcional local y deployado; `TC-01` y `TC-02` en verde; `/api/health` OK. |
| **Fase 1 — Dolor principal** | Ficha Médica Rápida (M1) + Estudios y Resultados con categorías y carga/lectura de PDFs vía R2 (M2). | Se pueden subir y abrir PDFs multipágina reales desde celular y PC; `TC-03` a `TC-05` en verde. |
| **Fase 2 — Seguimiento diario** | Medicación con historial de dosis y tomas diarias (M3) + Registro Menstrual irregular (M6). | Cambio de dosis conserva historial, tomas diarias persisten y ciclo irregular calcula intervalos reales; `TC-06`, `TC-07`, `TC-11`, `TC-12` en verde. |
| **Fase 3 — Contexto clínico** | Consultas Médicas (M4) + Mediciones de presión, peso y altura (M5) + Dashboard resumen unificado. | Última consulta, ficha rápida, tomas del día y evolución de signos vitales visibles en el inicio; `TC-08` a `TC-10` en verde; auditoría PWA móvil aprobada. |
