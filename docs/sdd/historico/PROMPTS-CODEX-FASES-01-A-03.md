# Prompts para Codex — Hospedaje Vargas (hasta Fase 03)

Copia solo el contenido de un bloque de texto a la vez en el panel de Codex de VS Code. Trabaja con la carpeta principal HospedajeVargas abierta. Todas las revisiones de este archivo son de **solo lectura**; no se autoriza modificar archivos ni implementar funcionalidades. Si falta acceso a un documento, Codex debe indicarlo y no deducir su contenido.

**Para ahorrar cuota:** ejecuta 00 y 04. Los prompts 01, 02 y 03 son una alternativa de revisión detallada, no pasos obligatorios adicionales. Usa 05 únicamente si se detectó un hallazgo que necesita aclaración.

## Prompt 00 — Comprobar carpeta y documentos (primero)

```text
Proyecto: Hospedaje Vargas. Estamos en la fase documental.

Inspecciona únicamente la carpeta docs/ del workspace actual y comprueba si existen estos seis archivos:
01-analisis-del-problema.md
02-alcance-y-objetivos.md
03-actores-y-flujos.md
04-requerimientos-funcionales.md
05-requerimientos-no-funcionales.md
06-reglas-de-negocio.md

Indica la ruta relativa de cada archivo encontrado y cuáles faltan. No leas todavía todo su contenido. No escribas código, no crees carpetas, no instales herramientas, no modifiques archivos ni accedas a servicios externos. Responde brevemente con el inventario y el resultado 6/6 o el conteo real. Detente al terminar.
```

**Qué revisar:** que los seis archivos aparezcan directamente en `docs/`. Si falta alguno, corrige la ubicación en el explorador antes de continuar.

## Prompt 01 — Revisar Fase 01: problemática (opcional)

```text
Actúa como arquitecto de software y analista de requerimientos. Proyecto académico Hospedaje Vargas.

Lee exclusivamente docs/01-analisis-del-problema.md. Comprueba:
- Relación entre causas, efectos, PG, PE y OE.
- Alcance de un hospedaje, cinco actores, cuatro roles autenticados y siete módulos.
- Monolito modular y PostgreSQL como decisiones iniciales.
- Diferencia entre cifras del sector, hipótesis del hospedaje y hechos verificados.
- Referencias citadas, limitaciones declaradas y relación con los 16 criterios docentes.

No inventes entrevistas, datos internos, fuentes ni resultados. Evalúa la presencia y coherencia documental de las referencias; no declares comprobados enlaces externos que no hayas consultado. No uses Internet en esta revisión. No escribas código ni modifiques archivos.

Devuelve un máximo de 10 hallazgos numerados con gravedad (bloqueante, importante o menor), sección o ID afectado, evidencia breve y corrección propuesta. Si no detectas problemas, indícalo sin certificar validación de campo. Finaliza indicando qué falta para aprobar esta fase.
```

## Prompt 02 — Revisar Fase 02: alcance y objetivos (opcional)

```text
Actúa como arquitecto de software senior. Proyecto Hospedaje Vargas.

Lee docs/01-analisis-del-problema.md y docs/02-alcance-y-objetivos.md. Comprueba coherencia de objetivos, alcance funcional/técnico/organizacional, un establecimiento, cinco actores, cuatro roles autenticados, siete módulos, PostgreSQL, monolito modular, procesos automatizados/manuales, prioridades P0/P1/P2, exclusiones y MVP de cinco días.

Revisa la matriz de permisos, criterios de aceptación generales, restricciones, supuestos, limitaciones, decisiones DP-01 a DP-10 y correspondencia con los 16 criterios docentes. Identifica contradicciones, dependencias y riesgos; conserva como propuestas las políticas pendientes de aprobación. No asumas infraestructura disponible ni calificación garantizada.

No escribas código, no generes proyectos, no modifiques archivos, no inventes datos y no accedas a servicios externos. Entrega como máximo 10 hallazgos con gravedad, documento/sección/ID, evidencia breve y recomendación. Termina indicando si puede continuar el diseño documental y qué debe aprobarse antes de implementar.
```

## Prompt 03 — Revisar Fase 03: requerimientos (opcional)

```text
Actúa como ingeniero de requerimientos y arquitecto de software. Proyecto Hospedaje Vargas.

Consulta los seis documentos de docs/ de las fases 01 a 03. Usa 03-actores-y-flujos.md para permisos y flujos, 04-requerimientos-funcionales.md para RF/Gherkin/trazabilidad, 05-requerimientos-no-funcionales.md para calidad y 06-reglas-de-negocio.md para reglas y decisiones DP. Usa 01 y 02 como antecedentes.

Comprueba:
1. Cinco actores, cuatro roles y siete módulos.
2. 40 RF (38 P0 y 2 P1), 15 RNF, 20 RN, 52 escenarios Gherkin, y existencia de las referencias cruzadas y matrices de trazabilidad.
3. Autorización por rol y recurso, registro público de clientes, protección de datos y sesiones.
4. Reserva de una habitación física, rangos de fechas, prevención de solapes concurrentes en PostgreSQL, expiración y pago simulado idempotente.
5. Cancelaciones, inasistencias, tarifas y conservación del precio acordado.
6. Check-in, check-out, tarea única de limpieza, estados independientes e incidencias/mantenimiento.
7. Publicación web, almacenamiento de imágenes e invalidación de caché sin usar Redis como fuente oficial de reservas.
8. Metas RNF medibles, pruebas previstas, escalabilidad, CI/CD, k6 y los 16 criterios docentes.
9. DP-01 a DP-10: distinguir propuestas de decisiones aprobadas y bloqueos externos.

No inventes nuevos requisitos, no generes código, no crees migraciones, no modifiques documentos, no ejecutes pruebas ficticias ni uses servicios externos. Devuelve máximo 10 hallazgos ordenados por gravedad, cada uno con archivos/IDs afectados, evidencia breve, consecuencia y recomendación. Identifica referencias huérfanas o contradicciones concretas; no marques pruebas como aprobadas. Indica qué impediría avanzar a la Fase 04 y qué debe resolverse antes de implementar.
```

## Prompt 04 — Auditoría conjunta de fases 01, 02 y 03 (recomendado para ahorrar cuota)

```text
Actúa como arquitecto de software senior e ingeniero de requerimientos. Estamos en el proyecto académico Hospedaje Vargas; todavía no existe implementación.

Revisa solo estos archivos:
- docs/01-analisis-del-problema.md
- docs/02-alcance-y-objetivos.md
- docs/03-actores-y-flujos.md
- docs/04-requerimientos-funcionales.md
- docs/05-requerimientos-no-funcionales.md
- docs/06-reglas-de-negocio.md

Realiza una auditoría documental de solo lectura. Verifica coherencia problema-objetivos-alcance-requisitos; un hospedaje, cinco actores, cuatro roles, siete módulos, monolito modular y PostgreSQL; 40 RF (38 P0 y 2 P1), 15 RNF, 20 RN, 52 escenarios Gherkin y trazabilidad con los 16 criterios docentes. Contrasta permisos y propiedad de recursos; concurrencia de reservas; expiración y pago idempotente; cancelaciones y tarifas; check-in/out, limpieza y mantenimiento; gestión web; Redis y metas RNF. Distingue hechos, hipótesis, DP pendientes y evidencia todavía no obtenida.

Detecta contradicciones, IDs huérfanos y riesgos críticos. No repitas la documentación. No implementes código, no crees carpetas, no generes migraciones, no edites archivos, no instales nada, no consultes Internet ni inventes resultados. Si un archivo no es accesible, decláralo.

Entrega:
A. Inventario y conteos encontrados (no supuestos).
B. Máximo 10 hallazgos priorizados: gravedad | archivo/sección/ID | evidencia breve | recomendación.
C. Decisiones que requieren aprobación humana y pendientes externos.
D. Dictamen: puede continuar el modelado de Fase 04 / requiere corregir documentación primero. No equivale a aprobar implementación, pruebas ni fuentes externas.

Sé conciso y detente al finalizar. No realices cambios.
```

## Prompt 05 — Profundizar en un hallazgo puntual (solo si hace falta)

Sustituye el texto entre corchetes por el hallazgo real antes de enviarlo.

```text
Proyecto Hospedaje Vargas. Analiza únicamente este hallazgo de la auditoría documental:
[pegar un hallazgo concreto y sus IDs]

Consulta únicamente las secciones necesarias de los archivos afectados. Explica en términos simples por qué existe el problema, cuáles son las especificaciones incompatibles y qué cambio mínimo propones. Indica qué RF, RNF, RN, DP o escenarios Gherkin habría que actualizar y qué decisión humana se necesita. No cambies archivos ni escribas código. No inventes hechos. Devuelve máximo 5 puntos y detente.
```

## Control de resultados

| Revisión | Estado inicial | Qué conservar |
|---|---|---|
| 00 Inventario | Pendiente | Lista real de seis archivos |
| 01 Problemática | Opcional | Hallazgos y limitaciones |
| 02 Alcance | Opcional | Riesgos y decisiones pendientes |
| 03 Requerimientos | Opcional | Hallazgos por ID y trazabilidad |
| 04 Auditoría conjunta | Pendiente, recomendada | Diagnóstico y dictamen de modelado |
| 05 Hallazgo puntual | Solo si se necesita | Propuesta de cambio para aprobación |

No ejecutes todos los prompts si la revisión conjunta es suficiente. El resultado de Codex aún debe revisarse: puede omitir problemas o interpretar requisitos de forma incorrecta. Conserva el diagnóstico y compártelo en ChatGPT para decidir los cambios. Aún no hemos comenzado la Fase 04 ni la programación.
