# FASE 04B — Procesos AS-IS y TO-BE

**Proyecto:** Hospedaje Vargas (HV-2026) · Fase 04 · 10/12/2026  
**Estado:** propuesta de modelado para revisión; no es implementación ni evidencia de pruebas.  
**Base normativa:** `docs/01-analisis-del-problema.md` a `docs/06-reglas-de-negocio.md` (sin cambios). RF/RNF/RN y DP conservan sus IDs. Si existe contradicción, detener el incremento y resolver mediante control de cambios. DP-01–10 pendientes de aprobación/comprobación. Un hospedaje, cinco actores, cuatro roles, siete módulos.

## Método y límites
El AS-IS es una hipótesis derivada de Fase 01 §1.5 y no una observación del Hospedaje Vargas. No hay entrevista, inventario, tiempos base, volumen ni registros internos validados. El AS-IS debe contrastarse con el instrumento de Fase 01 §12 o presentarse como caso simulado. No afirmar mejoras medidas. Los procesos TO-BE concretan AF/PA/PM de Fase 02 y FL de Fase 03. El único establecimiento comparte inventario para WEB, PRESENCIAL y TELEFONICO.

| Proceso | AS-IS hipotético (entrada → salida) | TO-BE y responsable | Automatización / evidencia prevista |
|---|---|---|---|
| PR-01 Información pública | Pregunta por teléfono/mensaje → información proporcionada manualmente | Website/Rooms; visitante consulta, ADMIN actualiza | PA-11, RF-009,010,036–040; edición y publicación E2E |
| PR-02 Búsqueda, cotización y reserva | Solicitud de fechas → revisión de registro disperso y anotación | Cliente o recepción acepta precio; Reservations/Rooms/Billing validan y bloquean | PA-02/03; RF-016–018,027; AT-X01–03,05 |
| PR-03 Pago y vencimiento | Acuerdo manual → eventual anotación de pago (no comprobada) | Cliente/recepción solicita SIMULACIÓN; Billing/Reservations confirman o expiran | PA-04; RF-019,020,028,029; AT-X01,07,09 |
| PR-04 Cancelación y no-show | Aviso → modificar registro manual (supuesto) | Dueño o personal autorizado, política y motivo; reversión simulada | PA-05; RF-022; AT-X07,11 |
| PR-05 Ingreso y salida | Llegada/salida física → registro manual (supuesto) | Recepción verifica identidad, registra; sistema valida y finaliza atómicamente | PM-01 y PA-06/07; RF-023,024; AT-X04,06,10 |
| PR-06 Limpieza e incidencia | Aviso verbal → ejecución física y reporte (supuesto) | Recepción asigna; trabajador registra inicio/fin/incidencia; ADMIN resuelve | PM-02/03 y PA-08/09; RF-012–015; AT-X05,06 |
| PR-07 Personal y acceso | Accesos y responsabilidades no documentados | ADMIN gestiona cuentas; Identity autoriza y revoca | PA-01; RF-001–006; AT-NF-01 |
| PR-08 Control administrativo | Consolidación de registros → reporte manual (supuesto) | ADMIN consulta reportes calculados y auditoría | PA-10; RF-032–035; AT-NF-15 |
| PR-09 Comunicación | Avisos verbales/mensajes (supuesto) | Notifications genera avisos internos deduplicados | PA-12; RF-030,031; AT-RF-030 |

## Modelos de proceso
- [AS-IS PlantUML](procesos/01-as-is-hipotetico.puml) y [BPMN 2.0 editable](procesos/01-as-is-hipotetico.bpmn).
- [TO-BE PlantUML](procesos/02-to-be-integrado.puml) y [BPMN 2.0 editable](procesos/02-to-be-integrado.bpmn).
- Los `.puml` son diagramas de actividades UML con carriles; los `.bpmn` son modelos BPMN 2.0 no ejecutables, con pool y carriles de responsabilidad y DI (coordenadas). Representan un macroproceso en un único pool, no una colaboración de participantes con intercambio de mensajes. La tarea de pago del BPMN abstrae tanto solicitud del cliente como registro de recepción. Los caminos de salida por pago rechazado, ingreso impedido y conflicto son finales del intento, no estados terminales obligatorios de reserva: los reintentos, vencimiento y excepciones están detallados en CU, secuencias y RN. El macroflujo no modela espera temporal como evento BPMN; usar reglas y estados para ello. No se han importado en Bizagi/Camunda ni se afirma conformidad validada con XSD.

## Comparación y validación prevista
| Aspecto | Indicador a levantar AS-IS (sin línea base) | Meta/criterio TO-BE |
|---|---|---|
| Reserva | Solicitudes repetidas, conflictos, tiempo de atención | Cero solapes activos, RNF-03; p95 búsqueda <2 s bajo escenario RNF-04 |
| Limpieza | Tiempo desde salida hasta aviso, tareas omitidas | Una tarea por salida válida, 0 ingresos indebidos |
| Pago | Diferencias de registros y reintentos | Máximo un pago aprobado y una reversión por reserva; simulación |
| Contenido | Tiempo de actualización de página | Nueva versión visible tras invalidación normal, RNF-10 |
| Reportes | Tiempo de consolidación y discrepancias | Conteos y fórmulas reproducibles, RN-018 |

**No automatizados:** inspección y limpieza física, verificación de identidad, atención presencial/telefónica, mantenimiento real, decisiones de política/tarifas, cobro real y facturación fuera del MVP, configuración técnica autorizada. Los valores anteriores son metas, no resultados. No presentar este AS-IS como levantamiento de campo.
