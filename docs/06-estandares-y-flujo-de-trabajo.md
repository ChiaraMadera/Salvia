# 06 — Estándares de Ingeniería y Flujo de Trabajo

Este documento establece las prácticas obligatorias de desarrollo para **Gestor Salud**: metodologías (TDD y ODD), convenciones de código y declaración de variables, estrategia de ramas, formato de commits y plantilla de Pull Requests.

---

## 1. Metodologías de desarrollo

### 1.1 TDD (Test-Driven Development)
Todo comportamiento de negocio nuevo o corrección de bug sigue el ciclo estricto **Red → Green → Refactor**:

1. **Red:** Escribir una prueba automatizada que falle por la razón correcta (comportamiento faltante o bug reproducido), antes de escribir el código de producción.
2. **Green:** Escribir la implementación mínima y limpia necesaria para que la prueba pase.
3. **Refactor:** Mejorar nombres, cohesión y diseño sin cambiar comportamiento, manteniendo toda la suite en verde.

**Reglas prácticas:**
- Las pruebas validan **comportamiento observable** (salidas, estado persistido, códigos HTTP, reglas de dominio), nunca detalles privados de implementación.
- Priorizar pruebas unitarias rápidas en la capa `Domain` y pruebas de integración reales (`WebApplicationFactory` + `Testcontainers.PostgreSql`) sobre los casos de uso de `Application`/`Api`.

### 1.2 ODD (Organic Driven Development)
El proyecto evoluciona de forma orgánica por incrementos pequeños, completos y verificables:

- Ninguna funcionalidad se codifica sin estar respaldada por sus especificaciones (`RF`, `HU` y `TC`).
- Cada unidad de trabajo entrega **código + pruebas + documentación actualizada** en conjunto, nunca en entregas separadas.
- Si cambia un requisito durante el desarrollo, se actualiza primero el documento correspondiente en `docs/` antes de modificar el código.

---

## 2. Convenciones de código y declaración de variables

### 2.1 Backend — C# / .NET

| Elemento | Convención | Ejemplo |
| :--- | :--- | :--- |
| Clases, `record`, métodos, propiedades | `PascalCase` | `MedicationRegimen`, `CloseActiveRegimen()` |
| Interfaces (Puertos) | `I` + `PascalCase` | `IFileStorageService`, `IStudyRepository` |
| Variables locales y parámetros | `camelCase` | `studyDate`, `presignedUrl` |
| Campos privados de instancia | `_camelCase` (`readonly` por defecto) | `private readonly IStudyRepository _studyRepository;` |
| Constantes (`const` / `static readonly`) | `PascalCase` | `MaxFileSizeBytes` |
| Métodos asíncronos | Sufijo `Async` + `CancellationToken` | `GetByIdAsync(Guid id, CancellationToken ct)` |
| Booleanos | Prefijo semántico (`Is`, `Has`, `Can`, `Should`) | `IsActive`, `HasAttachments` |

**Reglas de declaración en C#:**
- Habilitar `<Nullable>enable</Nullable>` y `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` en todos los proyectos.
- Usar `var` **solo** cuando el tipo sea explícito en el lado derecho (`var study = new Study(...);`); declarar el tipo explícito si el retorno no es obvio.
- Preferir objetos inmutables (`record`, `init`, `IReadOnlyList<T>`) para DTOs, Value Objects y comandos/consultas.
- Evitar cadenas o números mágicos: encapsular en constantes, `enum` o Value Objects (ej. `BloodPressure`, `MenstrualIntensity`).

### 2.2 Frontend — TypeScript / React

| Elemento | Convención | Ejemplo |
| :--- | :--- | :--- |
| Componentes React, tipos e interfaces | `PascalCase` | `StudyUploadForm.tsx`, `type StudyDetail` |
| Funciones, variables y propiedades | `camelCase` | `fetchStudies`, `selectedCategoryId` |
| Custom hooks | Prefijo `use` en `camelCase` | `useStudiesQuery`, `useDailyIntakes` |
| Constantes globales / configuración | `UPPER_SNAKE_CASE` | `MAX_UPLOAD_SIZE_BYTES`, `API_BASE_URL` |
| Booleanos | Prefijo semántico (`is`, `has`, `can`, `should`) | `isLoading`, `hasActiveRegimen` |
| Archivos no-componente (servicios, schemas, utils) | `kebab-case` | `study-api.ts`, `menstrual-schema.ts` |

**Reglas de declaración en TypeScript:**
- Usar `const` por defecto; `let` solo cuando la reasignación sea estrictamente necesaria; **prohibido `var`**.
- Modo `strict: true` en `tsconfig.json`; **prohibido `any`** (usar `unknown` + validación con Zod cuando el origen sea externo).
- Separar componentes contenedores/páginas (que invocan hooks de datos) de componentes presentacionales puros (que reciben props tipadas).

### 2.3 Base de datos — PostgreSQL
- Todo en `snake_case` minúscula: tablas en plural (`vital_measurements`), columnas en singular (`systolic_bp`).
- Clave primaria siempre `id` (`uuid`); claves foráneas `<entidad_singular>_id` (`appointment_id`).
- Fechas sin hora como `date`; marcas temporales siempre en UTC como `timestamptz`.

---

## 3. Estrategia de ramas (Git Flow liviano / Trunk-Based)

- **`main`**: Rama principal siempre estable, con todas las pruebas en verde y lista para desplegar. Prohibido hacer *push* directo a `main` una vez iniciada la Fase 0.
- **Ramas de trabajo cortas** (creadas desde `main` y fusionadas vía Pull Request):

| Prefijo | Uso | Ejemplo |
| :--- | :--- | :--- |
| `feat/` | Nueva funcionalidad o módulo | `feat/studies-presigned-upload` |
| `fix/` | Corrección de bug | `fix/menstrual-interval-calculation` |
| `docs/` | Documentación y especificaciones | `docs/engineering-standards` |
| `refactor/` | Refactorización sin cambio funcional | `refactor/regimen-domain-rules` |
| `test/` | Pruebas adicionales o infraestructura de testing | `test/vitals-integration-suite` |
| `chore/` | Configuración, CI, Docker, dependencias | `chore/setup-dotnet-solution` |

---

## 4. Diseño de commits (Conventional Commits)

Se utiliza **Conventional Commits** en inglés, modo imperativo, en minúscula y sin punto final.

```text
<tipo>(<alcance>): <descripción corta en imperativo>

[cuerpo opcional explicando el POR QUÉ, no el qué]
```

**Tipos permitidos:** `feat`, `fix`, `docs`, `refactor`, `test`, `chore`, `ci`, `perf`, `style`.

**Ejemplos válidos:**
- `feat(medications): close previous active regimen on dose change`
- `fix(vitals): enforce paired systolic and diastolic validation`
- `test(menstrual): cover irregular interval calculation across months`
- `docs(architecture): document clean architecture layers and patterns`

**Reglas de higiene:**
- Cada commit representa una **unidad lógica revisable** (comportamiento + pruebas asociadas).
- No incluir líneas de atribución automática ni co-autoría artificial en los mensajes de commit.

---

## 5. Pull Requests (Tamaño y Plantilla)

### Regla de tamaño
- Mantener los PRs acotados (objetivo: **≤ 400 líneas modificadas** de código productivo). Si una fase es grande, dividirla en PRs encadenados por unidad funcional (ej. dominio → API + integración → UI).

### Plantilla estándar de PR (`.github/pull_request_template.md`)

```markdown
## Resumen
- Qué resuelve este PR y qué comportamiento agrega o modifica.

## Trazabilidad
- Historia(s) de Usuario: HU-XX
- Requerimiento(s): RF-XX / RNF-XX
- Casos de prueba: TC-XX

## Decisiones técnicas / Trade-offs
- Breve explicación si se introdujo un patrón, migración o cambio de contrato.

## Cómo verificar
1. Comandos ejecutados (`dotnet test`, `npm test`, etc.).
2. Pasos manuales si aplica.

## Checklist
- [ ] TDD aplicado (pruebas escritas y en verde).
- [ ] Sin warnings de compilación ni violaciones de linting/tipado estricto.
- [ ] Migraciones de EF Core revisadas (si hubo cambios en el modelo).
- [ ] Documentación en `docs/` actualizada si cambió el alcance o contrato.
```
