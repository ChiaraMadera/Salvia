# Gestor Salud — Documentación Técnica y Funcional

Documentación base del sistema personal de gestión de historial médico orientado al seguimiento de **Hiperplasia Suprarrenal Congénita (HSC) perdedora de sal**. El objetivo es centralizar estudios, medicación, consultas médicas, signos vitales y registro menstrual irregular en una aplicación web instalable (PWA) de uso privado y costo operativo cero.

> **Nombre de trabajo:** `gestor-salud` (pendiente de confirmar nombre comercial/personal definitivo).

## Mapa de documentación

Leer en orden para obtener contexto progresivo desde el problema hasta la verificación:

| Documento | Propósito |
| :--- | :--- |
| [01-alcance-y-requerimientos.md](./01-alcance-y-requerimientos.md) | Alcance (incluido y excluido), restricciones, Requerimientos Funcionales (RF) y No Funcionales (RNF). |
| [02-historias-de-usuario.md](./02-historias-de-usuario.md) | Historias de Usuario (HU) agrupadas por módulo con criterios de aceptación verificables. |
| [03-arquitectura-y-adrs.md](./03-arquitectura-y-adrs.md) | Patrón arquitectónico (Backend .NET y Frontend React), estructura de carpetas y ADRs con la justificación de cada decisión técnica. |
| [04-modelo-datos-y-api.md](./04-modelo-datos-y-api.md) | Modelo relacional PostgreSQL (ERD, tablas, restricciones) y contratos REST incluyendo el flujo de archivos con Cloudflare R2. |
| [05-plan-de-pruebas.md](./05-plan-de-pruebas.md) | Estrategia de pruebas, herramientas (.NET y React), matriz de casos críticos y plan de entregas por fases (MVP). |
| [06-estandares-y-flujo-de-trabajo.md](./06-estandares-y-flujo-de-trabajo.md) | Metodologías (TDD y ODD), convenciones de variables y código (C#, TS, SQL), estrategia de ramas, Conventional Commits y plantilla de PR. |

## Resumen ejecutivo de decisiones

| Eje | Decisión |
| :--- | :--- |
| **Tipo de aplicación** | Web App responsive + PWA (uso en computadora y teléfono móvil). |
| **Frontend** | React + TypeScript + Vite + Tailwind CSS + TanStack Query + Zod. |
| **Backend** | ASP.NET Core (.NET 8/9) + Entity Framework Core + FluentValidation. |
| **Base de datos** | PostgreSQL 16 (capa gratuita en Neon o Supabase DB). |
| **Almacenamiento de archivos** | Cloudflare R2 (bucket privado, 10 GB gratuitos) vía URLs firmadas temporales. |
| **Patrón arquitectónico** | Clean Architecture + Screaming Architecture en .NET; Feature-based (Container/Presentational) en React. |
| **Metodología y flujo** | TDD + ODD, ramas cortas, Conventional Commits y PRs acotados (≤ 400 líneas). |
| **Modelo de acceso** | Usuario único privado (registro público deshabilitado). |

## Próximo paso

Revisar y aprobar los 6 documentos antes de inicializar el repositorio y comenzar la **Fase 0 (Fundación)** definida en [05-plan-de-pruebas.md](./05-plan-de-pruebas.md).
