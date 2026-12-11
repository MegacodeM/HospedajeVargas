# Website — Especificación SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** incremento técnico local T07 verificado; evidencia y pendientes en tasks.md y STATUS.md.

## Intención y alcance
Portada, servicios, contacto, política textual e imágenes.

Solo ADMIN edita con versión. Portada P0, galería P1. UI-H06/CR-02 aprobada para conservar la revisión inmutable del texto de cada política. El contrato de Billing devuelve juntos versión ejecutable, texto y revisión vigente. La cotización y la reserva consumirán ese snapshot en T08 y T10. Ante ausencia de política aprobada, el contenido público devuelve policy nula y la consulta de política vigente indica indisponibilidad.

El responsable autorizó que las condiciones operativas se generen desde la política ejecutable y que el administrador solo seleccione frases complementarias predefinidas sin afirmaciones operativas. T08 debe vincular al token exactamente el resumen operativo y la frase presentados.

**Pantallas previstas:** PUB-01/04, ADM-07/08, ADM-09 P1. Las fichas y permisos exactos prevalecen sobre esta orientación.

## Fuente de verdad
[RF/Gherkin](../../docs/04-requerimientos-funcionales.md), [RN](../../docs/06-reglas-de-negocio.md), [RNF](../../docs/05-requerimientos-no-funcionales.md), [matriz LLD](../../docs/lld/05-trazabilidad-y-pendientes.md), [API](../../docs/lld/01-api-rest.md), [pantallas](../../docs/ui/04-trazabilidad.md), [decisiones](../../docs/sdd/01-auditoria-y-decisiones.md). No sustituir reglas originales por esta vista.

## Requerimientos y aceptación
Cada extracto conserva literalmente la descripción y escenario Gherkin del RF fuente. Los 12 AT-X se consultan en el original.

### RF-036 — Consultar contenido público del hospedaje

**Prioridad:** P0 · **Actor:** ACT-004,005 (público) · **Verificación:** I/E  
**Objetivos:** OE04 · **Capacidades:** AF-01 · **Reglas:** RN-019

**Comportamiento requerido:** Mostrar portada, nombre, descripción, servicios, contacto, políticas y catálogo publicado mediante contratos de módulos; datos demo señalados; si se incluye galería P1, solo contenido publicado.

```gherkin
# language: es
Característica: RF-036 Consultar contenido público del hospedaje
  Escenario: AT-RF-036 - criterio de aceptación
    Dado un contenido guardado y publicado por administrador
    Cuando un visitante abre el portal
    Entonces se muestran los datos públicos actuales
    Y no se incluye configuración interna ni PII
```

**Caso e historia:** CU-036 / HU-01. **RNF:** RNF-08, RNF-09, RNF-10. **API/proceso:** EP-58. **UI:** ADM-07, CLI-01, OPS-03, PUB-01, PUB-03, PUB-04. **Tarea:** T07.

### RF-037 — Editar portada e información general

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** I/E  
**Objetivos:** OE04 · **Capacidades:** AF-17 · **Reglas:** RN-019, RN-020

**Comportamiento requerido:** Editar título, descripción, nombre comercial e imagen de portada con validación; guardar en Website y almacenamiento persistente compartido; invalidar caché después de confirmar cambios.

```gherkin
# language: es
Característica: RF-037 Editar portada e información general
  Escenario: AT-RF-037 - criterio de aceptación
    Dado una portada publicada con título anterior
    Cuando el administrador guarda un título nuevo válido
    Entonces la página pública muestra el nuevo título después de guardar e invalidar caché
    Y una edición inválida conserva el contenido anterior
```

**Caso e historia:** CU-037 / HU-19. **RNF:** RNF-01, RNF-02, RNF-10. **API/proceso:** EP-59, EP-60, EP-61. **UI:** ADM-07, ADM-08, ADM-09. **Tarea:** T07.

### RF-038 — Administrar servicios y contacto

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** I/E  
**Objetivos:** OE04 · **Capacidades:** AF-17 · **Reglas:** RN-019, RN-020

**Comportamiento requerido:** Editar servicios, contacto y ubicación textual autorizados; publicar solo datos aprobados, sin inventar dirección ni afirmar servicios reales de caso simulado; validar entradas y enlaces.

```gherkin
# language: es
Característica: RF-038 Administrar servicios y contacto
  Escenario: AT-RF-038 - criterio de aceptación
    Dado un servicio publicado y un dato de contacto de demostración
    Cuando el administrador actualiza ambos con valores válidos
    Entonces se reflejan en el portal
    Y un enlace de protocolo ejecutable es rechazado
```

**Caso e historia:** CU-038 / HU-19. **RNF:** RNF-01, RNF-02, RNF-10. **API/proceso:** EP-59, EP-62, EP-63, EP-64. **UI:** ADM-07, ADM-08, ADM-09. **Tarea:** T07.

### RF-039 — Administrar textos de políticas

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** I  
**Objetivos:** OE04, OE05 · **Capacidades:** AF-17 · **Reglas:** RN-003, RN-007, RN-009, RN-019, RN-020

**Comportamiento requerido:** Editar textos públicos consistentes con políticas ejecutables aprobadas; campos de horario, expiración y cancelación se generan de configuración vigente, no de texto libre. Cambiar reglas requiere aprobación/versionado; no alterar reservas existentes.

```gherkin
# language: es
Característica: RF-039 Administrar textos de políticas
  Escenario: AT-RF-039 - criterio de aceptación
    Dado una política ejecutable de cancelación aprobada
    Cuando el administrador guarda texto informativo y pretende cambiar el plazo operativo solo mediante texto
    Entonces se guarda solo texto permitido consistente con la regla o se rechaza
    Y la lógica de cancelación y política histórica de reservas no cambian
```

**Caso e historia:** CU-039 / HU-19. **RNF:** RNF-01, RNF-10. **API/proceso:** EP-59, EP-65. **UI:** ADM-07, ADM-08, ADM-09. **Tarea:** T07.

### RF-040 — Administrar galería ampliada

**Prioridad:** P1 · **Actor:** ACT-001 · **Verificación:** I/E  
**Objetivos:** OE04 · **Capacidades:** AF-18 · **Reglas:** RN-019, RN-020

**Comportamiento requerido:** Agregar, ordenar, publicar y retirar imágenes autorizadas de galería, validar formato/tamaño y almacenamiento compartido; no borrar archivos todavía referenciados. Portada y foto por habitación siguen P0.

```gherkin
# language: es
Característica: RF-040 Administrar galería ampliada
  Escenario: AT-RF-040 - criterio de aceptación
    Dado dos imágenes de galería autorizadas y una no publicada
    Cuando el administrador reordena las dos publicadas
    Entonces el portal presenta el orden guardado
    Y la no publicada no aparece y la portada no se altera
```

**Caso e historia:** CU-040 / HU-20. **RNF:** RNF-01, RNF-02, RNF-08, RNF-10. **API/proceso:** EP-59, EP-66, EP-67. **UI:** ADM-07, ADM-08, ADM-09. **Tarea:** T32.

## Salida del incremento
Los RF P0 deben pasar sus AT originales, negativos de permisos y RNF aplicables. P1 solo con autorización. No confundir backend verificado con aceptación E2E. La tarea se registra en STATUS.md con commit, resultados y limitaciones.
