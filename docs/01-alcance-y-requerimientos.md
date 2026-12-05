# 01 — Alcance y Requerimientos

Este documento define los límites exactos de la versión 1 (v1) de **Gestor Salud**, junto con sus Requerimientos Funcionales (RF) y Requerimientos No Funcionales (RNF).

---

## 1. Alcance del proyecto

### 1.1 Dentro del alcance (v1)
1. **Autenticación privada de usuario único:** Inicio de sesión protegido, renovación de sesión y cierre de sesión.
2. **Ficha médica rápida:** Obra social, médica de cabecera y nota de diagnóstico/emergencia accesible en un toque.
3. **Gestión de estudios y resultados:** Organización por categorías, carga de uno o más archivos (PDFs multipágina e imágenes) por estudio, búsqueda por título/etiquetas/fecha y visualización segura.
4. **Medicación e historial de dosis:** Registro del esquema actual, historial inmutable de cambios de dosis/frecuencia y registro diario de tomas (sin notificaciones).
5. **Consultas médicas:** Visualización destacada de la última consulta, historial cronológico completo y alta/edición de nuevas consultas.
6. **Mediciones (Signos vitales):** Registro de presión arterial (sistólica/diastólica), peso y altura con fecha, en forma independiente o asociados a una consulta.
7. **Registro menstrual (modo irregular):** Registro de fecha de inicio, fecha de fin e intensidad, con cálculo automático de duración e intervalo real entre períodos.

### 1.2 Fuera del alcance (v1)
- Registro público o soporte multiusuario / multi-tenant.
- Notificaciones push, correos o recordatorios automáticos de medicación.
- Extracción automática de valores de laboratorio mediante OCR o lectura de PDFs.
- Algoritmos de predicción de ciclo menstrual o ventanas de fertilidad.
- Integración directa con portales de obras sociales o laboratorios externos.
- Modo offline completo con sincronización de escritura (en v1 la PWA prioriza instalación y acceso rápido online).

### 1.3 Restricciones y supuestos
- **Costo operativo \$0:** Todos los servicios de infraestructura deben operar dentro de capas gratuitas estables.
- **Datos médicos sensibles:** Ningún archivo clínico puede almacenarse con URL pública.
- **Dispositivos objetivo:** Navegador de escritorio y navegador móvil (Android/iOS) instalable como PWA.

---

## 2. Requerimientos Funcionales (RF)

### Autenticación y Acceso
| ID | Requerimiento |
| :--- | :--- |
| **RF-01** | El sistema debe autenticar al usuario mediante correo electrónico y contraseña contra credenciales almacenadas con hash seguro. |
| **RF-02** | El sistema debe impedir el registro de nuevos usuarios desde la interfaz o API pública en entorno productivo. |
| **RF-03** | El sistema debe permitir renovar el token de acceso de forma transparente y cerrar sesión revocando la sesión activa. |

### Módulo 1 — Ficha Médica Rápida
| ID | Requerimiento |
| :--- | :--- |
| **RF-04** | El usuario debe poder registrar y editar los datos de su obra social (nombre, plan, número de afiliado y teléfono de urgencias). |
| **RF-05** | El usuario debe poder registrar y editar los datos de su médica de cabecera (nombre, especialidad, centro de atención y contacto). |
| **RF-06** | El usuario debe poder registrar su diagnóstico principal (HSC perdedora de sal) y notas breves de emergencia visibles desde la pantalla principal. |

### Módulo 2 — Estudios y Resultados
| ID | Requerimiento |
| :--- | :--- |
| **RF-07** | El sistema debe incluir categorías iniciales de estudios (`Análisis de sangre`, `Ecografía`, `Orina`, `Otros`) y permitir crear categorías personalizadas. |
| **RF-08** | El usuario debe poder crear, editar y eliminar registros de estudios con fecha, título, categoría, notas opcionales, etiquetas y vínculo opcional a una consulta. |
| **RF-09** | Cada estudio debe soportar adjuntar uno o más archivos en formato PDF o imagen (`JPEG`, `PNG`, `WebP`) para cubrir tanto PDFs consolidados multipágina como estudios individuales. |
| **RF-10** | El usuario debe poder filtrar y buscar estudios por categoría, rango de fechas y texto libre (título, notas o etiquetas). |
| **RF-11** | El usuario debe poder previsualizar o descargar cada archivo adjunto mediante una URL firmada temporal. |

### Módulo 3 — Medicación y Tomas Diarias
| ID | Requerimiento |
| :--- | :--- |
| **RF-12** | El usuario debe poder registrar medicamentos con su esquema vigente (dosis, frecuencia y horarios/franjas del día). |
| **RF-13** | Al modificar la dosis o frecuencia de un medicamento, el sistema debe cerrar el esquema anterior con fecha de fin y crear un nuevo esquema vigente, conservando el historial completo de cambios. |
| **RF-14** | El usuario debe poder consultar el historial cronológico de cambios de dosis de cada medicamento y archivar medicamentos que ya no toma. |
| **RF-15** | El usuario debe poder marcar el estado de cada toma diaria (`tomada` u `omitida`) para los medicamentos activos en una fecha dada. |

### Módulo 4 — Consultas Médicas
| ID | Requerimiento |
| :--- | :--- |
| **RF-16** | El usuario debe poder registrar, editar y eliminar consultas médicas con fecha, profesional, especialidad, resumen/motivo e indicaciones o estudios solicitados. |
| **RF-17** | El sistema debe mostrar destacada la última consulta médica registrada tanto en el módulo de consultas como en el resumen inicial. |

### Módulo 5 — Mediciones (Signos Vitales)
| ID | Requerimiento |
| :--- | :--- |
| **RF-18** | El usuario debe poder registrar mediciones de presión arterial (sistólica y diastólica en mmHg), peso (kg) y altura (cm) con fecha/hora y notas opcionales. |
| **RF-19** | Cada medición debe exigir al menos un valor cargado y permitir vincularse opcionalmente a una consulta médica. |
| **RF-20** | El sistema debe mostrar el historial cronológico de mediciones para comparar su evolución entre consultas. |

### Módulo 6 — Registro Menstrual (Modo Irregular)
| ID | Requerimiento |
| :--- | :--- |
| **RF-21** | El usuario debe poder registrar períodos menstruales indicando fecha de inicio, fecha de fin (opcional mientras esté en curso), intensidad (`leve`, `moderada`, `abundante`) y notas opcionales. |
| **RF-22** | El sistema debe calcular automáticamente la duración en días de cada período cerrado y la cantidad real de días transcurridos desde el inicio del período anterior. |
| **RF-23** | El sistema no debe mostrar predicciones de próximo período ni alertas de atraso basadas en ciclos regulares. |

---

## 3. Requerimientos No Funcionales (RNF)

| Categoría | ID | Requerimiento | Criterio verificable |
| :--- | :--- | :--- | :--- |
| **Seguridad** | **RNF-01** | Protección de credenciales y sesiones | Contraseñas hasheadas con Argon2id o BCrypt; JWT de corta duración (≤ 15 min) y refresh token en cookie `HttpOnly`, `Secure`, `SameSite`. |
| **Seguridad** | **RNF-02** | Privacidad de archivos médicos | Bucket R2 sin acceso público; URLs firmadas con expiración máxima de 5 minutos. |
| **Seguridad** | **RNF-03** | Validación de archivos | Rechazo en backend de tipos MIME no permitidos y archivos mayores a 25 MB. |
| **Seguridad** | **RNF-04** | Transporte y CORS | Comunicación exclusiva por HTTPS en producción; CORS restringido al dominio del frontend. |
| **Usabilidad** | **RNF-05** | Diseño responsive y PWA | Usable en pantallas desde 360px (móvil) hasta escritorio; manifiesto PWA válido e instalable. |
| **Rendimiento** | **RNF-06** | Subida eficiente de PDFs | Subida directa navegador → R2 mediante presigned URL para evitar saturar la memoria del servidor API. |
| **Rendimiento** | **RNF-07** | Manejo de *cold start* | El frontend debe mostrar estado claro de "despertando servidor" si el backend en capa gratuita tarda en responder tras inactividad. |
| **Mantenibilidad** | **RNF-08** | Separación de responsabilidades | Código organizado por módulos/features con pruebas automatizadas sobre reglas de negocio y endpoints críticos. |
| **Portabilidad** | **RNF-09** | Contenerización y migraciones | Backend empaquetado en Docker y esquema de base de datos versionado exclusivamente mediante migraciones de EF Core. |
| **Costo** | **RNF-10** | Operación en capa gratuita | Despliegue completo dentro de los límites gratuitos de Cloudflare Pages/Vercel, Render, Neon/Supabase y Cloudflare R2. |
