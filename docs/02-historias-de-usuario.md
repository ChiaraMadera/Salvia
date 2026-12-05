# 02 — Historias de Usuario

Historias de Usuario (HU) priorizadas por módulo. Cada historia incluye criterios de aceptación en formato verificable (`Dado / Cuando / Entonces`) directamente trazables a los Requerimientos Funcionales y al Plan de Pruebas.

---

## Épica 0 — Acceso Privado

### HU-01: Inicio de sesión privado
**Como** usuario propietario del sistema  
**Quiero** iniciar sesión con mi correo y contraseña  
**Para** acceder de forma privada a mi información médica desde mi computadora o teléfono.

**Criterios de aceptación:**
- **Dado** un usuario registrado con credenciales válidas, **cuando** envía el formulario de login, **entonces** accede al panel principal y recibe una sesión válida.
- **Dado** credenciales inválidas, **cuando** intenta iniciar sesión, **entonces** el sistema devuelve un mensaje genérico de error sin revelar si el correo existe.
- **Dado** un usuario no autenticado, **cuando** intenta acceder a cualquier ruta de la API o pantalla privada, **entonces** es redirigido al login y la API responde `401 Unauthorized`.

---

## Épica 1 — Ficha Médica Rápida

### HU-02: Consultar y actualizar ficha de emergencia
**Como** paciente con HSC perdedora de sal  
**Quiero** ver y editar en un solo lugar mi obra social, mi médica de cabecera y mi diagnóstico  
**Para** tener esos datos a mano en una consulta o ante una urgencia.

**Criterios de aceptación:**
- **Dado** que cargué mi obra social, número de afiliado y médica de cabecera, **cuando** abro la ficha médica desde el celular, **entonces** visualizo todos los datos en menos de dos toques.
- **Dado** que cambia mi plan de obra social o teléfono de contacto, **cuando** edito y guardo el formulario, **entonces** los cambios persisten y se reflejan de inmediato.

---

## Épica 2 — Estudios y Resultados

### HU-03: Subir una tanda de estudios con PDF multipágina
**Como** paciente que recibe resultados de 10 a 20 análisis en uno o dos PDFs  
**Quiero** registrar un estudio indicando categoría, fecha, título y adjuntar uno o más PDFs o imágenes  
**Para** mantener centralizados todos mis análisis sin perder archivos entre chats o correos.

**Criterios de aceptación:**
- **Dado** que selecciono categoría `Análisis de sangre`, fecha, título y un PDF de 15 páginas (≤ 25 MB), **cuando** confirmo el alta, **entonces** el archivo se sube directamente al almacenamiento privado y el estudio aparece en el listado.
- **Dado** un estudio ya creado, **cuando** adjunto un segundo PDF correspondiente a la misma tanda, **entonces** ambos archivos quedan agrupados bajo el mismo estudio.
- **Dado** un archivo con formato no permitido (ej. `.exe`) o superior a 25 MB, **cuando** intento subirlo, **entonces** el sistema rechaza la operación con un mensaje claro.

### HU-04: Buscar y visualizar estudios frente al médico
**Como** paciente en una consulta médica  
**Quiero** filtrar mis estudios por categoría, fecha o palabra clave y abrir el PDF desde el teléfono  
**Para** mostrarle rápidamente a mi médica un resultado anterior.

**Criterios de aceptación:**
- **Dado** que tengo múltiples estudios cargados, **cuando** filtro por categoría `Ecografía` o busco una etiqueta en el buscador, **entonces** el listado muestra únicamente los estudios coincidentes ordenados del más reciente al más antiguo.
- **Dado** un estudio con archivos adjuntos, **cuando** toco "Ver archivo", **entonces** el backend genera una URL firmada temporal (≤ 5 min) y el navegador abre o descarga el documento.

---

## Épica 3 — Medicación y Tomas Diarias

### HU-05: Registrar esquema actual e historial de cambios de dosis
**Como** paciente con tratamiento crónico  
**Quiero** registrar mi medicación actual y guardar cada cambio de dosis sin perder lo que tomaba antes  
**Para** saber exactamente qué esquema seguía en cada etapa de mi tratamiento.

**Criterios de aceptación:**
- **Dado** un medicamento nuevo (ej. Hidrocortisona), **cuando** cargo dosis, frecuencia y franjas del día, **entonces** aparece como activo en mi esquema vigente.
- **Dado** un medicamento activo cuya dosis cambia, **cuando** registro un cambio de dosis con fecha de inicio y motivo opcional, **entonces** el esquema anterior se cierra automáticamente con fecha de fin y pasa al historial, quedando vigente solo el nuevo esquema.

### HU-06: Marcar tomas diarias de medicación
**Como** paciente con varias tomas al día  
**Quiero** marcar cada toma realizada durante el día  
**Para** verificar si ya tomé mi dosis sin depender de la memoria.

**Criterios de aceptación:**
- **Dado** que tengo medicamentos activos con franjas definidas (ej. mañana, tarde, noche), **cuando** abro la vista del día actual, **entonces** veo la lista de tomas pendientes del día.
- **Dado** una toma pendiente, **cuando** la marco como tomada, **entonces** queda registrada con hora exacta y persiste al recargar la página.

---

## Épica 4 — Consultas Médicas

### HU-07: Ver la última consulta y registrar nuevas consultas
**Como** paciente que se controla periódicamente  
**Quiero** ver inmediatamente los detalles de mi última consulta y poder cargar una nueva cuando voy al médico  
**Para** recordar indicaciones, estudios pedidos y cuándo fue mi último control.

**Criterios de aceptación:**
- **Dado** que existen consultas registradas, **cuando** entro al inicio o al módulo de consultas, **entonces** se destaca la consulta de fecha más reciente.
- **Dado** que completo fecha, profesional, resumen e indicaciones, **cuando** guardo la nueva consulta, **entonces** pasa a figurar en el historial ordenado cronológicamente y actualiza el bloque de última consulta si es la más reciente.

---

## Épica 5 — Mediciones (Signos Vitales)

### HU-08: Registrar presión arterial, peso y altura entre consultas
**Como** paciente en control endocrinológico  
**Quiero** anotar mi presión arterial, peso y altura con fecha (en casa o en una consulta)  
**Para** seguir la evolución de mis signos vitales entre controles médicos.

**Criterios de aceptación:**
- **Dado** que cargo al menos una medición (ej. presión `110/70` y peso `62.5 kg`), **cuando** guardo el registro, **entonces** se almacena con fecha/hora y aparece en el historial de evolución.
- **Dado** que no completo ningún valor numérico, **cuando** intento guardar, **entonces** el sistema impide el registro e indica que debe cargarse al menos una medición.
- **Dado** que existe una consulta médica previa, **cuando** cargo una medición y la vinculo a esa consulta, **entonces** se muestra asociada tanto en el historial de mediciones como en el detalle de la consulta.

---

## Épica 6 — Registro Menstrual (Modo Irregular)

### HU-09: Registrar períodos menstruales irregulares sin predicciones
**Como** paciente con ciclos menstruales irregulares  
**Quiero** registrar fecha de inicio, fecha de fin e intensidad de cada período  
**Para** llevar un historial real para mi médica sin predicciones erróneas de apps convencionales.

**Criterios de aceptación:**
- **Dado** que inicio un período, **cuando** cargo fecha de inicio e intensidad (`leve`, `moderada` o `abundante`) dejando la fecha de fin vacía, **entonces** el registro se guarda como "en curso".
- **Dado** un período en curso, **cuando** completo su fecha de fin (mayor o igual a la fecha de inicio), **entonces** el sistema calcula y muestra su duración en días.
- **Dado** dos o más períodos registrados, **cuando** consulto el historial, **entonces** el sistema muestra los días reales transcurridos entre cada fecha de inicio y nunca muestra fechas estimadas de próximo período.
- **Dado** una fecha de fin anterior a la fecha de inicio, **cuando** intento guardar, **entonces** el sistema rechaza el registro con un error de validación.
