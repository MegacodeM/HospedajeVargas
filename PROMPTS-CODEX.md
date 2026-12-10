# PROMPTS CODEX — Fase 09 y desarrollo posterior

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

**No pegar todo este archivo en Codex.** Abre la raíz del proyecto y ejecuta primero P00, sin escritura. Después de registrar aprobaciones, usa P01 (T01); elige una tarea por vez respetando el registro maestro. Los IDs Pxx corresponden a Txx de esta versión; los prompts históricos se guardan en `docs/sdd/historico/` y no prevalecen. No es obligatorio ejecutar todos en una única conversación.

Si no queda cuota, termina la tarea actual, guarda diff y estado, continúa desde STATUS.md en una sesión nueva. No hay promesa de consumo exacto. Para una tarea grande, pide subdivisión de esa tarea en entregas verificables; no genere código hasta aprobar el subplan. No adjuntar 140 archivos ni imágenes a cada petición. Consulta una referencia UI solo cuando corresponda.

## Índice
| Prompt | Tarea | Entrega | Dependencias |
| --- | --- | --- | --- |
| P00 | T00 | Auditoría y entorno (solo lectura) | — |
| P01 | T01 | Bootstrap del repositorio y host | T00 |
| P02 | T02 | Persistencia común y spike de integridad | T01 |
| P03 | T03 | Base de auditoría y contratos de errores | T02 |
| P04 | T04 | Infraestructura Outbox y versiones de proyección | T02, T03 |
| P05 | T05 | Identity P0 | T02, T03 |
| P06 | T06 | Tipos y habitaciones | T05, T04 |
| P07 | T07 | Website: política, contenido y medio | T05, T04 |
| P08 | T08 | Billing: tarifas y cotización | T06, T07 |
| P09 | T09 | Publicar habitaciones y catálogo | T06, T07, T08 |
| P10 | T10 | Reservas pendientes, disponibilidad y expiración | T05, T06, T07, T08, T04 |
| P11 | T11 | Pago simulado y confirmación atómica | T10, T08, T04 |
| P12 | T12 | Cancelación, no-show y reversión | T11 |
| P13 | T13 | Estancias: check-in y check-out | T11, T12, T06, T04 |
| P14 | T14 | Asignación y ejecución de limpieza | T13, T05 |
| P15 | T15 | Incidencias y mantenimiento | T10, T13, T14 |
| P16 | T16 | Tablero operativo | T10, T13, T14, T15 |
| P17 | T17 | Notifications: consumo y bandeja | T04, T11, T12, T13, T14, T15 |
| P18 | T18 | Reporting: informes y auditoría | T03, T12, T13, T15, T16, T17 |
| P19 | T19 | Frontend base, público y autenticación | T05, T07, T09 |
| P20 | T20 | Frontend cliente: reservas y pago | T19, T10, T11, T12, T17 |
| P21 | T21 | Frontend ADMIN | T19, T16, T17, T18, T08, T07 |
| P22 | T22 | Frontend recepción | T19, T13, T14, T15, T16, T17 |
| P23 | T23 | Frontend limpieza | T19, T14, T15, T17 |
| P24 | T24 | Regresión crítica, seguridad y QA UX | T18, T20, T21, T22, T23 |
| P25 | T25 | Redis versionado y rendimiento frontend | T24, T04 |
| P26 | T26 | Docker/Nginx, réplicas y recuperación | T25, T02 |
| P27 | T27 | CI y empaquetado reproducible | T24, T26 |
| P28 | T28 | Pruebas k6 y escalabilidad PostgreSQL | T25, T26 |
| P29 | T29 | CD, dominio, DNS, CDN y HTTPS | T27, T26, T24 |
| P30 | T30 | Auditoría final, informe y demostración | T24, T25, T26, T27, T28 |
| P31 | T31 | Perfil cliente P1 | T24 |
| P32 | T32 | Galería ampliada P1 | T24, T25 |

## P00 — Auditoría y entorno (solo lectura)

```text
Proyecto Hospedaje Vargas. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y docs/sdd/02-tareas-maestras.md. Verifica los archivos de fases 01–09 y los comandos de versión de la guía LEEME-PRIMERO.md, sin instalar ni ejecutar migraciones. Comprueba 40 RF, 15 RNF, 20 RN, 68 EP originales y 11 ADR. Si hay PlantUML instalado, comprueba sintaxis sin modificar el proyecto. Identifica máximo 10 hallazgos con archivo/ID, impacto y recomendación. No escribas ni cambies archivos, no ejecutes código de implementación, no apruebes decisiones. Devuelve qué herramientas faltan, qué puertas están pendientes y si es posible empezar T01 después de aprobación humana.
```

## P01 — Bootstrap del repositorio y host

```text
Proyecto Hospedaje Vargas. Tarea única T01 — Bootstrap del repositorio y host. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T01 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T00. Puerta requerida: G-BASE. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: backend/, frontend/ (solo scaffold), .gitignore, .env.example, tests de arquitectura, README/STATUS.
Implementa exclusivamente: Crear solución, proyectos según LLD, grafo acíclico y host mínimo; pin versiones compatibles tras consultar documentación; SPA shell vacío sin simular negocio; CI de build local y health base. Crear .gitignore antes del primer commit.
Verifica: Compilación limpia .NET/TS, test NetArchTest de límites y 7 módulos; sin rutas que simulen RF ni secrets. RNF-11.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P02 — Persistencia común y spike de integridad

```text
Proyecto Hospedaje Vargas. Tarea única T02 — Persistencia común y spike de integridad. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T02 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T01. Puerta requerida: G-BASE; G-BD para aplicar diseño físico. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: backend/src/BuildingBlocks/, Api/MigrationRunner, database/postgresql/, docker-compose.yml, pruebas integración.
Implementa exclusivamente: Definir conexión/UoW y reloj, ejecutor único migrador, roles DB, Compose dev PostgreSQL/Redis. Verificar en DB de test el mapeo Identity, btree_gist, FK espejo/cascada, active generado y exclusión, índices parciales, transacción multi-contexto. Registrar incompatibilidades antes de M01–M08; migrar solo tablas del incremento.
Verifica: Prueba real FK y 23P01, rollback multi-contexto y conexión; configuración sin publicar DB/Redis; registrar decisión del spike. RNF-03/07/11/14.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P03 — Base de auditoría y contratos de errores

```text
Proyecto Hospedaje Vargas. Tarea única T03 — Base de auditoría y contratos de errores. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T03 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T02. Puerta requerida: G-BASE; G-BD. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Reporting (AppendAudit y tabla), Api/Middleware, BuildingBlocks, tests.
Implementa exclusivamente: Definir ProblemDetails y correlación, allowlist audit sin PII, append en UoW y registro seguro de rechazo cuando DB disponible. Preparar test de rollback. No declarar RF-035 completo hasta T18.
Verifica: AT-NF-15 parcial, audit reversible con transacción, errores 400/401/403/409/500 en casos disponibles.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P04 — Infraestructura Outbox y versiones de proyección

```text
Proyecto Hospedaje Vargas. Tarea única T04 — Infraestructura Outbox y versiones de proyección. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T04 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T02, T03. Puerta requerida: G-BASE; G-BD. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Api/Jobs, BuildingBlocks/Events, módulos productores según BD; tests.
Implementa exclusivamente: Persistir evento/entregas con negocio; claim por lote, lease token y ack seguro, dedupe, reintentos sin pérdida; proyecciones versionadas en DB. Completar destino Notifications en T17; no registrar avisos ficticios.
Verifica: Test fallo entre commit y ACK, lease vencido, caída de réplica, ausencia de eventos si rollback. RNF-03/06/10/15; H-05.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P05 — Identity P0

```text
Proyecto Hospedaje Vargas. Tarea única T05 — Identity P0. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T05 de docs/sdd/02-tareas-maestras.md. Consulta specs/001-identity/spec.md, plan.md y tasks.md. RF: RF-001, RF-002, RF-003, RF-004, RF-005. Dependencias: T02, T03. Puerta requerida: G-BASE; G-BD; G-POL (DP-09). Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Identity, Api/Security, frontend aún no conectado, pruebas.
Implementa exclusivamente: Identity con registro CUSTOMER, login/logout, CSRF incluso login/registro, cookie revocable DB, hash, bloqueo, última cuenta ADMIN, rol único y permisos por recurso. Validar desactivación con dependencia de tareas (contrato y fixture; integración real T14); bootstrap admin desde secreto.
Verifica: AT-RF-001–005, AT-NF-01/02; roles/propiedad, CSRF, sesión cruzada, último ADMIN y trabajador con tarea.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P06 — Tipos y habitaciones

```text
Proyecto Hospedaje Vargas. Tarea única T06 — Tipos y habitaciones. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T06 de docs/sdd/02-tareas-maestras.md. Consulta specs/002-rooms/spec.md, plan.md y tasks.md. RF: RF-007, RF-008. Dependencias: T05, T04. Puerta requerida: G-BASE; G-BD; G-POL; G-OPS (H-01). Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Rooms, contratos, migrations Rooms, tests.
Implementa exclusivamente: Inventario físico, tipo/capacidad, números únicos, edición versionada, alta según decisión H-01, desactivación con comprobaciones de compromisos/estancias/tareas. Preparar historia, contrato de bloqueo y esquema mínimo de tareas/estancias para vínculos futuros; no exponer mutaciones de ocupación directas.
Verifica: AT-RF-007/008, fixtures de alta/baja y límites. Comprobar invariantes de desactivación de nuevo tras T10/T13/T14.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P07 — Website: política, contenido y medio

```text
Proyecto Hospedaje Vargas. Tarea única T07 — Website: política, contenido y medio. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T07 de docs/sdd/02-tareas-maestras.md. Consulta specs/007-website/spec.md, plan.md y tasks.md. RF: RF-036, RF-037, RF-038, RF-039. Dependencias: T05, T04. Puerta requerida: G-BASE; G-BD; G-POL; G-API (UI-H06). Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Website, adaptador medio persistente, tests.
Implementa exclusivamente: Crear versiones inmutables de política ejecutable aprobada y texto, lectura pública, edición ADMIN, portada, servicios/contacto; validar raster y versionar nombres; cache/version en commit. No galería P1. Cotización debe consumir versión/revisión coherente.
Verifica: AT-RF-036–039, AT-X12; público/privado, CSRF, tamaño/formato, falla de publicación; contrato política.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P08 — Billing: tarifas y cotización

```text
Proyecto Hospedaje Vargas. Tarea única T08 — Billing: tarifas y cotización. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T08 de docs/sdd/02-tareas-maestras.md. Consulta specs/004-billing/spec.md, plan.md y tasks.md. RF: RF-025, RF-026, RF-027. Dependencias: T06, T07. Puerta requerida: G-BASE; G-BD; G-POL; G-API (UI-H06). Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Billing, Api/Orchestration, tests.
Implementa exclusivamente: Tarifa base/festiva por tipo con versión y solape GiST; suma decimal por noche, guarda versiones de tarifas; token protegido con alcance, vencimiento y revisión de política aprobada. No bloquear inventario con GET ni confiar en importe del cliente.
Verifica: AT-RF-025–027; decimal exacto, intervalos contiguos, cambio de precio/política, no alterar historia.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P09 — Publicar habitaciones y catálogo

```text
Proyecto Hospedaje Vargas. Tarea única T09 — Publicar habitaciones y catálogo. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T09 de docs/sdd/02-tareas-maestras.md. Consulta specs/002-rooms/spec.md, plan.md y tasks.md. RF: RF-009, RF-010. Dependencias: T06, T07, T08. Puerta requerida: G-BASE; G-POL; G-UI. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Rooms, frontend público se integra en T19, almacenamiento compartido.
Implementa exclusivamente: Foto principal, publicar solo elegible, catálogo/detalle con tipo, precio referencial y contenido permitido. No cachear disponibilidad; resolver UI-H02 conforme decisión. Reusar medio de T07.
Verifica: AT-RF-009/010; acceso anónimo, filtrado, publicación/version y archivo inválido.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P10 — Reservas pendientes, disponibilidad y expiración

```text
Proyecto Hospedaje Vargas. Tarea única T10 — Reservas pendientes, disponibilidad y expiración. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T10 de docs/sdd/02-tareas-maestras.md. Consulta specs/003-reservations/spec.md, plan.md y tasks.md. RF: RF-016, RF-017, RF-018, RF-020, RF-021. Dependencias: T05, T06, T07, T08, T04. Puerta requerida: G-BASE; G-BD; G-POL; G-OPS (H-02/H-04); G-API. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Reservations, orquestación, Jobs, contratos Rooms/Billing, pruebas PostgreSQL.
Implementa exclusivamente: Consultar rangos/capacidad/bloqueos y tarifa. Crear WEB o PRESENCIAL/TELEFONICO, cotización aceptada y K, lock ordenado, reloj post-lock, asignación GiST, vencimiento persistente bajo demanda y job, lectura por dueño/staff. Los bloqueos históricos y activos se leen de contratos; T15 completa mutaciones.
Verifica: AT-RF-016/017/018/020/021; AT-X02/03/09, 10 rondas 2 solicitudes y una 20; consultas SQL de invariantes. Completar AT-X05 con T15.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P11 — Pago simulado y confirmación atómica

```text
Proyecto Hospedaje Vargas. Tarea única T11 — Pago simulado y confirmación atómica. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T11 de docs/sdd/02-tareas-maestras.md. Consulta specs/003-reservations/spec.md, plan.md y tasks.md; specs/004-billing/spec.md, plan.md y tasks.md. RF: RF-019, RF-028, RF-029. Dependencias: T10, T08, T04. Puerta requerida: G-POL; G-BD; G-API. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Billing + Reservations + Api/Orchestration + tests.
Implementa exclusivamente: EP-49 único paso de aprobación: K, importe congelado, modo demo allowlist, rechazos sin prórroga, reloj post-lock inclusivo, confirmación y pago en un commit, recibo interno. Consultas privadas EP-50/51.
Verifica: AT-RF-019/028/029, AT-X01; rechazo/duplicación y carrera con vencimiento; conteos DB.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P12 — Cancelación, no-show y reversión

```text
Proyecto Hospedaje Vargas. Tarea única T12 — Cancelación, no-show y reversión. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T12 de docs/sdd/02-tareas-maestras.md. Consulta specs/003-reservations/spec.md, plan.md y tasks.md. RF: RF-022. Dependencias: T11. Puerta requerida: G-POL; G-OPS. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Reservations, Billing, Rooms, audit/outbox.
Implementa exclusivamente: Aplicar política congelada, dueño/staff, no-show desde día posterior, excepción crítica ADMIN; K, liberar asignación, reversión simulada única si aprobada, terminales irreversibles.
Verifica: AT-RF-022, AT-X07/11; límites horarios, rol, reversión por fecha, carrera pago/cancelación.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P13 — Estancias: check-in y check-out

```text
Proyecto Hospedaje Vargas. Tarea única T13 — Estancias: check-in y check-out. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T13 de docs/sdd/02-tareas-maestras.md. Consulta specs/003-reservations/spec.md, plan.md y tasks.md. RF: RF-023, RF-024. Dependencias: T11, T12, T06, T04. Puerta requerida: G-POL; G-OPS; G-BD. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Reservations + Rooms + Api/Orchestration.
Implementa exclusivamente: Ingreso solo confirmada, fecha/hora, verificación física, libre/limpia/operativa, estancia única. Salida real finaliza, libera, marca PENDIENTE, crea tarea única por stay, audit/outbox y K atómicos. No ajustar precio histórico.
Verifica: AT-RF-023/024, AT-X04/06/10; fallo inducido antes de tarea y rollback completo; prolongación bloquea nuevo ingreso.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P14 — Asignación y ejecución de limpieza

```text
Proyecto Hospedaje Vargas. Tarea única T14 — Asignación y ejecución de limpieza. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T14 de docs/sdd/02-tareas-maestras.md. Consulta specs/002-rooms/spec.md, plan.md y tasks.md. RF: RF-012, RF-013. Dependencias: T13, T05. Puerta requerida: G-POL; G-OPS; G-API (UI-H01); G-UI. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Rooms, contrato mínimo Identity aprobado, Api/Orchestration.
Implementa exclusivamente: Asignar/reasignar PENDIENTE a personal activo con version; candidato mínimo autorizado si se aprueba contrato, nunca ampliar EP-05. Inicio/fin solo HOUSEKEEPING asignado, sin datos de huésped; preservar incidencias, no suplantar; test desactivación real.
Verifica: AT-RF-012/013 y cierre de RF-004; una tarea, permisos y versiones, denegar reasignación en curso; UX-T06/07 en T24.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P15 — Incidencias y mantenimiento

```text
Proyecto Hospedaje Vargas. Tarea única T15 — Incidencias y mantenimiento. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T15 de docs/sdd/02-tareas-maestras.md. Consulta specs/002-rooms/spec.md, plan.md y tasks.md. RF: RF-014, RF-015. Dependencias: T10, T13, T14. Puerta requerida: G-OPS (H-04); G-BD; G-POL. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Rooms, Reservations, Api/Orchestration, pruebas.
Implementa exclusivamente: Incidencia asignada o staff, crítico bloquea inmediato y señala compromisos sin cancelarlos; planificado sin solape activo, cierre ADMIN tras inspección, historial UTC, cálculo de noches locales y bloqueos restantes.
Verifica: AT-RF-014/015, AT-X05; cerrar mismo día, medianoche, múltiples bloqueos, verificar entrada y oferta hoy.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P16 — Tablero operativo

```text
Proyecto Hospedaje Vargas. Tarea única T16 — Tablero operativo. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T16 de docs/sdd/02-tareas-maestras.md. Consulta specs/002-rooms/spec.md, plan.md y tasks.md. RF: RF-011. Dependencias: T10, T13, T14, T15. Puerta requerida: G-UI. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Rooms, proyecciones por contratos, tests.
Implementa exclusivamente: Mostrar inventario paginado y 3 estados independientes con llegadas/salidas/tareas/alertas según contrato EP-19. No inferir agregados globales de una página.
Verifica: AT-RF-011; comprobar estados actuales vs rango y autorización.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P17 — Notifications: consumo y bandeja

```text
Proyecto Hospedaje Vargas. Tarea única T17 — Notifications: consumo y bandeja. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T17 de docs/sdd/02-tareas-maestras.md. Consulta specs/005-notifications/spec.md, plan.md y tasks.md. RF: RF-030, RF-031. Dependencias: T04, T11, T12, T13, T14, T15. Puerta requerida: G-BASE; G-BD; G-UI. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Notifications, relay del host, productores, tests.
Implementa exclusivamente: Implementar destinos de eventos acordados, dedupe eventId/recipientId y consumed_events transaccional, lectura propia/marcar leída. Verificar todos los productores reales.
Verifica: AT-RF-030/031, redelivery después de commit antes ACK, fallo/reinicio, visibilidad por destinatario, no PII.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P18 — Reporting: informes y auditoría

```text
Proyecto Hospedaje Vargas. Tarea única T18 — Reporting: informes y auditoría. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T18 de docs/sdd/02-tareas-maestras.md. Consulta specs/006-reporting/spec.md, plan.md y tasks.md. RF: RF-032, RF-033, RF-034, RF-035. Dependencias: T03, T12, T13, T15, T16, T17. Puerta requerida: G-OPS (corte H-04/06); G-BD. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Reporting, contratos de hechos, consultas y tests.
Implementa exclusivamente: Reportes ADMIN por periodo: noches cerradas/corte medianoche, ocupación elegible con historia, N/D cero denominador, pagos/reversiones por propia fecha, neto negativo posible, canal/estado y auditoría completa. Verificar todas las mutaciones críticas.
Verifica: AT-RF-032–035, fixtures 25%, N/D, reversión posterior/negativa; auditoría con correlación; sin KPI ficticio.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P19 — Frontend base, público y autenticación

```text
Proyecto Hospedaje Vargas. Tarea única T19 — Frontend base, público y autenticación. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T19 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T05, T07, T09. Puerta requerida: G-UI; G-API (UI-H02). Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: frontend/src/app, layouts, services, components, pages/public + AUTH, tests/e2e.
Implementa exclusivamente: Una SPA Vite React TS Tailwind. PublicLayout, StaffLayout, router/guards, HTTP mismo origen y CSRF, ProblemDetails, sesión y retorno seguro. Portal y catálogo con maquetas; lazy paneles; datos reales. No implementar pasos de reserva aún.
Verifica: UX-T01/02/03/04/07/08 parcial; E2E login; AT-RF-001/002/003/009/010/036 en UI.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P20 — Frontend cliente: reservas y pago

```text
Proyecto Hospedaje Vargas. Tarea única T20 — Frontend cliente: reservas y pago. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T20 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T19, T10, T11, T12, T17. Puerta requerida: G-API (UI-H06); G-UI; G-POL. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: frontend/src/features/reservations,billing,notifications; pages/customer/public.
Implementa exclusivamente: Búsqueda, quote y política exacta, pago demo, countdown informativo, K estable por intención, consultar tras timeout, nueva aceptación 409, mis reservas y cancelación. Cliente permanece en portal.
Verifica: UX-T04/05; E2E reserva/pago/cancelación y propiedad, AT-X03/07; ningún número financiero calculado como autoridad por JS.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P21 — Frontend ADMIN

```text
Proyecto Hospedaje Vargas. Tarea única T21 — Frontend ADMIN. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T21 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T19, T16, T17, T18, T08, T07. Puerta requerida: G-UI; G-API. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: frontend/src/pages/admin, features/identity,rooms,billing,website,reporting.
Implementa exclusivamente: CRUD autorizado, tarifas, publicación, servicios y políticas, reportes desde API, historial/alertas; reutilizar operaciones de T22 sin duplicar permisos. Glass topbar/modales/drawer solo.
Verifica: UX-T01/03/08/09/12, E2E editar web y denegación de rol; KPIs reales con periodo.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P22 — Frontend recepción

```text
Proyecto Hospedaje Vargas. Tarea única T22 — Frontend recepción. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T22 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T19, T13, T14, T15, T16, T17. Puerta requerida: G-API (UI-H01); G-UI; G-OPS. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: frontend/src/pages/receptionist y componentes operativos compartidos.
Implementa exclusivamente: Disponibilidad, agenda, reserva presencial/telefónica, pago, cancelación, check-in/out, asignación por candidato autorizado, incidencias. ADMIN comparte vistas con permisos propios.
Verifica: UX-T06/07/12, E2E ciclo operativo; sin acceso a EP-05 ni cambiar roles/tarifas.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P23 — Frontend limpieza

```text
Proyecto Hospedaje Vargas. Tarea única T23 — Frontend limpieza. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T23 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T19, T14, T15, T17. Puerta requerida: G-UI (UI-H03/05). Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: frontend/src/pages/housekeeping y features Rooms/notifications.
Implementa exclusivamente: Móvil primero, tareas propias paginadas, detalle desde tarjeta/drawer, inicio/final e incidencia, avisos sin PII. No URL ajena ni funciones extras.
Verifica: UX-T01/02/06/07/11, E2E HOUSEKEEPING; teclado y celular; impedir tarea ajena.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P24 — Regresión crítica, seguridad y QA UX

```text
Proyecto Hospedaje Vargas. Tarea única T24 — Regresión crítica, seguridad y QA UX. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T24 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T18, T20, T21, T22, T23. Puerta requerida: G-BASE; G-POL; G-OPS; G-API; G-UI. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: backend/tests/, tests/e2e/, evidencia, correcciones mínimas aprobadas.
Implementa exclusivamente: Ejecutar regresión funcional local: unitarias, integración PostgreSQL real, arquitectura y 6 E2E obligatorios; AT-RF P0, AT-X locales (AT-X08 se cierra en T25 y las variantes de dos réplicas en T26), pruebas 401/403/404 CSRF y UI accesible; corregir por caso, repetir. Registrar pendientes operativos sin aprobarlos.
Verifica: RNF-01/02/03/09/11/12/15 en su alcance local; cobertura >=80% dominio crítico, AT-RF P0 locales y críticos locales aprobados; AT-X08, Redis, variantes dos réplicas y RNF operativos pendientes hasta T25–29. Cierre integral T27/T30; fallos explícitos.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P25 — Redis versionado y rendimiento frontend

```text
Proyecto Hospedaje Vargas. Tarea única T25 — Redis versionado y rendimiento frontend. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T25 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T24, T04. Puerta requerida: G-BASE; G-UI. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: adaptadores Redis, proyecciones públicas, frontend build, tests.
Implementa exclusivamente: Cache-Aside versionado según LLD-04, TTL exactos, bypass corto en caída, invalidación postcommit, no sesiones/availability/quote en cache. Build producción con 3 chunks y medios optimizados.
Verifica: AT-NF-08/10 y AT-X08; hit/miss dos claves, carreras/fallo, p95 on/off, Lighthouse 3 corridas, gzip real.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P26 — Docker/Nginx, réplicas y recuperación

```text
Proyecto Hospedaje Vargas. Tarea única T26 — Docker/Nginx, réplicas y recuperación. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T26 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T25, T02. Puerta requerida: G-BASE; G-BD; entorno local autorizado. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Dockerfiles, compose dev/prod, infrastructure/nginx y backup, tests.
Implementa exclusivamente: Misma imagen api-1/api-2, Nginx mismo origen, red privada, migrador único, media y keyring separados compartidos; health, presupuesto pool; backup coordinado DB/archivos/claves fuera del volumen y restore aislado.
Verifica: AT-NF-06/13; >=20 peticiones distribuidas, logout cruzado, interrupción controlada <=30s objetivo, RPO/RTO, 3 lecturas y archivos.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P27 — CI y empaquetado reproducible

```text
Proyecto Hospedaje Vargas. Tarea única T27 — CI y empaquetado reproducible. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T27 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T24, T26. Puerta requerida: G-BASE; GitHub autorizado para ejecutar workflow remoto. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado:  .github/workflows/ci.yml, scripts de build/test, README, .gitignore.
Implementa exclusivamente: CI restore con lockfiles, build .NET/React, unit/integration/architecture/E2E, regresión de Redis y variantes de integración ya disponibles de dos réplicas, reportes y escaneo de secretos; falla bloquea publicación. Preparar imágenes por SHA solo tras tests. No enviar secretos ni publicar repo sin autorización.
Verifica: AT-NF-11/12/14; clon limpio, CI verde real y prueba controlada de bloqueo; si sin GitHub, pendiente remoto.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P28 — Pruebas k6 y escalabilidad PostgreSQL

```text
Proyecto Hospedaje Vargas. Tarea única T28 — Pruebas k6 y escalabilidad PostgreSQL. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T28 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T25, T26. Puerta requerida: G-BASE; G-BD; entorno aislado autorizado y dataset PERF. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: tests/k6/, database/postgresql/performance, docs/evidencias.
Implementa exclusivamente: Generar fixture PERF reproducible, Q1/Q2/Q3 antes/después, A/B/C/D con misma mezcla/semilla; k6 smoke y 15min escalones, escenarios de concurrencia separados; métricas por endpoint, CPU/RAM/conexiones. No modificar metas al fallar.
Verifica: AT-NF-03/04/05/06/07/08/10/15; 100 VU objetivo, p95 búsqueda <2s, error inesperado <1%; conservar planes, JSON y límites.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P29 — CD, dominio, DNS, CDN y HTTPS

```text
Proyecto Hospedaje Vargas. Tarea única T29 — CD, dominio, DNS, CDN y HTTPS. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T29 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T27, T26, T24. Puerta requerida: G-DEP (explícita, por acción). Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado:  .github/workflows/cd.yml, infrastructure/cloudflare, nginx, documentación release.
Implementa exclusivamente: Preparar CD por SHA con entorno protegido, backup/migrate único, despliegue y smoke; rollback compatible; configurar DNS/Full(strict)/CDN solo recursos estáticos inmutables. Ejecutar remoto solo tras autorización concreta y recursos reales.
Verifica: AT-NF-14/02; run CD, certificado origen/edge, URL HTTPS, DNS, headers CDN HIT, /api no cacheada, puertos privados. Si no hay recursos, bloquear criterio 10/12.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P30 — Auditoría final, informe y demostración

```text
Proyecto Hospedaje Vargas. Tarea única T30 — Auditoría final, informe y demostración. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T30 de docs/sdd/02-tareas-maestras.md. Consulta documentos técnicos relevantes de docs/ y las specs afectadas únicamente. RF: transversal. Dependencias: T24, T25, T26, T27, T28. Puerta requerida: Revisar T29 si pendiente; no inventar evidencia. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: docs/evidencias/, docs/informe-final.md futuro, CHECKLIST-DOCENTE.md, STATUS.md.
Implementa exclusivamente: Cruzar evidencias con 16 criterios, inventario real de pruebas, contratos y restricciones; preparar demo visitante→cliente→recepción→limpieza→admin y explicar arquitectura. Registrar resultados y bloqueos reales, separar maquetas del software.
Verifica: Cada criterio con evidencia y estado real; no declarar 16/16 si falta DNS/CD/CI o pruebas.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P31 — Perfil cliente P1

```text
Proyecto Hospedaje Vargas. Tarea única T31 — Perfil cliente P1. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T31 de docs/sdd/02-tareas-maestras.md. Consulta specs/001-identity/spec.md, plan.md y tasks.md. RF: RF-006. Dependencias: T24. Puerta requerida: Aprobación adicional P1; P0 primero. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Identity y frontend cliente, tests.
Implementa exclusivamente: Perfil propio autorizado, validación/versión según contrato, sin cambio de rol; no recuperación de contraseña sin requisito nuevo.
Verifica: AT-RF-006; prueba dueño/ajeno, no PII.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P32 — Galería ampliada P1

```text
Proyecto Hospedaje Vargas. Tarea única T32 — Galería ampliada P1. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y solo la sección T32 de docs/sdd/02-tareas-maestras.md. Consulta specs/007-website/spec.md, plan.md y tasks.md. RF: RF-040. Dependencias: T24, T25. Puerta requerida: Aprobación adicional P1; P0 primero. Si no consta aprobación o falta una dependencia, DETENTE sin editar y describe el bloqueo.
Alcance autorizado: Website + UI galería, tests.
Implementa exclusivamente: Administrar galería publicada con medio seguro, versión, caché TTL 900s, orden y visibilidad según EP-66/67.
Verifica: AT-RF-040, invalidación, falla de media; P1 no bloquea P0.
Antes de editar, muestra plan breve y archivos. Respeta RF/RN/RNF, contratos EP y ADR; no inventes endpoints, políticas o resultados. No cambies documentos normativos sin aprobación, no despliegues ni publiques sin permiso específico, no expongas secretos. Ejecuta solo las pruebas relevantes en entorno autorizado; informa comandos y resultados reales, errores, archivos modificados y próxima dependencia. Actualiza STATUS.md con evidencia y estado parcial/completo según aceptación. No ejecutes la siguiente tarea.
```

## P-ERROR — Diagnóstico sin cambio
```text
Lee AGENTS.md, STATUS.md y la tarea activa. Analiza solamente el error que adjunto. Identifica causa, evidencia, archivos/IDs afectados y corrección mínima; no modifiques archivos, no regeneres el proyecto ni instales paquetes. Si necesitas más datos, señala el comando diagnóstico seguro.
```
## P-FIX — Corrección aprobada
```text
Aplica únicamente la corrección que aprobé para el hallazgo indicado en la tarea activa. Lee el RF/RN/EP relacionado, conserva invariantes, modifica el mínimo, repite pruebas fallidas y regresión relevante. No cambies alcance ni metas; informa diff y STATUS.md.
```
## P-RESUME — Reanudar después de cerrar Codex
```text
Lee AGENTS.md, STATUS.md y el registro maestro. Resume tarea activa, último commit, pruebas faltantes, bloqueos y siguiente acción. No modifiques archivos ni continúes implementación hasta que autorice la tarea concreta.
```
