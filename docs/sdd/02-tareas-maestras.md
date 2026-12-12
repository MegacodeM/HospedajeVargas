# Registro maestro de tareas SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

Orden lógico: dependencias, no solo número de tarea. T19 puede empezar tras T09 aunque T10–T18 sigan pendientes. T30 puede documentar bloqueos aun cuando T29 esté pendiente; no implica aprobación final. T31/T32 son opcionales después de P0. Cada tarea tiene un único dueño de entrega; los RF compartidos están en la misma tarea. T00 no programa.

| ID | Día objetivo | Entrega | RF asignados | Depende de | Puerta |
| --- | --- | --- | --- | --- | --- |
| T00 | 1 | Auditoría y entorno (solo lectura) | Transversal | — | Ninguna para leer |
| T01 | 1 | Bootstrap del repositorio y host | Transversal | T00 | G-BASE |
| T02 | 1 | Persistencia común y spike de integridad | Transversal | T01 | G-BASE; G-BD para aplicar diseño físico |
| T03 | 1 | Base de auditoría y contratos de errores | Transversal | T02 | G-BASE; G-BD |
| T04 | 1 | Infraestructura Outbox y versiones de proyección | Transversal | T02, T03 | G-BASE; G-BD |
| T05 | 1 | Identity P0 | RF-001, RF-002, RF-003, RF-004, RF-005 | T02, T03 | G-BASE; G-BD; G-POL (DP-09) |
| T06 | 2 | Tipos y habitaciones | RF-007, RF-008 | T05, T04 | G-BASE; G-BD; G-POL; G-OPS (H-01) |
| T07 | 2 | Website: política, contenido y medio | RF-036, RF-037, RF-038, RF-039 | T05, T04 | G-BASE; G-BD; G-POL; G-API (UI-H06) |
| T08 | 2 | Billing: tarifas y cotización | RF-025, RF-026, RF-027 | T06, T07 | G-BASE; G-BD; G-POL; G-API (UI-H06) |
| T09 | 2 | Publicar habitaciones y catálogo | RF-009, RF-010 | T06, T07, T08 | G-BASE; G-POL; G-UI |
| T10 | 2 | Reservas pendientes, disponibilidad y expiración | RF-016, RF-017, RF-018, RF-020, RF-021 | T05, T06, T07, T08, T04 | G-BASE; G-BD; G-POL; G-OPS (H-02/H-04); G-API |
| T11 | 2 | Pago simulado y confirmación atómica | RF-019, RF-028, RF-029 | T10, T08, T04 | G-POL; G-BD; G-API |
| T12 | 2 | Cancelación, no-show y reversión | RF-022 | T11 | G-POL; G-OPS |
| T13 | 3 | Estancias: check-in y check-out | RF-023, RF-024 | T11, T12, T06, T04 | G-POL; G-OPS; G-BD |
| T14 | 3 | Asignación y ejecución de limpieza | RF-012, RF-013 | T13, T05 | G-POL; G-OPS; G-API (UI-H01); G-UI |
| T15 | 3 | Incidencias y mantenimiento | RF-014, RF-015 | T10, T13, T14 | G-OPS (H-04); G-BD; G-POL |
| T16 | 3 | Tablero operativo | RF-011 | T10, T13, T14, T15 | G-UI |
| T17 | 3 | Notifications: consumo y bandeja | RF-030, RF-031 | T04, T11, T12, T13, T14, T15 | G-BASE; G-BD; G-UI |
| T18 | 3 | Reporting: informes y auditoría | RF-032, RF-033, RF-034, RF-035 | T03, T12, T13, T15, T16, T17 | G-OPS (corte H-04/06); G-BD |
| T19 | 2 | Frontend base, público y autenticación | Transversal | T05, T07, T09 | G-UI; G-API (UI-H02) |
| T20 | 3 | Frontend cliente: reservas y pago | Transversal | T19, T10, T11, T12, T17 | G-API (UI-H06); G-UI; G-POL |
| T21 | 3 | Frontend ADMIN | Transversal | T19, T16, T17, T18, T08, T07 | G-UI; G-API |
| T22 | 3 | Frontend recepción | Transversal | T19, T13, T14, T15, T16, T17 | G-API (UI-H01); G-UI; G-OPS |
| T23 | 3 | Frontend limpieza | Transversal | T19, T14, T15, T17 | G-UI (UI-H03/05) |
| T24 | 4 | Regresión crítica, seguridad y QA UX | Transversal | T18, T20, T21, T22, T23 | G-BASE; G-POL; G-OPS; G-API; G-UI |
| T25 | 4 | Redis versionado y rendimiento frontend | Transversal | T24, T04 | G-BASE; G-UI |
| T26 | 4 | Docker/Nginx, réplicas y recuperación | Transversal | T25, T02 | G-BASE; G-BD; entorno local autorizado |
| T27 | 4 | CI y empaquetado reproducible | Transversal | T24, T26 | G-BASE; GitHub autorizado para ejecutar workflow remoto |
| T28 | 5 | Pruebas k6 y escalabilidad PostgreSQL | Transversal | T25, T26 | G-BASE; G-BD; entorno aislado autorizado y dataset PERF |
| T29 | 5 | CD, dominio, DNS, CDN y HTTPS | Transversal | T27, T26, T24 | G-DEP (explícita, por acción) |
| T30 | 5 | Auditoría final, informe y demostración | Transversal | T24, T25, T26, T27, T28 | Revisar T29 si pendiente; no inventar evidencia |
| T31 | Posterior | Perfil cliente P1 | RF-006 | T24 | Aprobación adicional P1; P0 primero |
| T32 | Posterior | Galería ampliada P1 | RF-040 | T24, T25 | Aprobación adicional P1; P0 primero |

## T00 — Auditoría y entorno (solo lectura)

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Sin modificaciones; AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md.
- **Trabajo:** Inventariar workspace, herramientas, cuota y dependencias; contrastar P0, contratos y discrepancias. No instalar ni programar.
- **Verificación de salida:** Informe real de versiones/rutas y hallazgos; aprobación humana registrada después de la revisión.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T01 — Bootstrap del repositorio y host

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** backend/, frontend/ (solo scaffold), .gitignore, .env.example, tests de arquitectura, README/STATUS.
- **Trabajo:** Crear solución, proyectos según LLD, grafo acíclico y host mínimo; pin versiones compatibles tras consultar documentación; SPA shell vacío sin simular negocio; CI de build local y health base. Crear .gitignore antes del primer commit.
- **Verificación de salida:** Compilación limpia .NET/TS, test NetArchTest de límites y 7 módulos; sin rutas que simulen RF ni secrets. RNF-11.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T02 — Persistencia común y spike de integridad

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** backend/src/BuildingBlocks/, Api/MigrationRunner, database/postgresql/, docker-compose.yml, pruebas integración.
- **Trabajo:** Definir conexión/UoW y reloj, ejecutor único migrador, roles DB, Compose dev PostgreSQL/Redis. Verificar en DB de test el mapeo Identity, btree_gist, FK espejo/cascada, active generado y exclusión, índices parciales, transacción multi-contexto. Registrar incompatibilidades antes de M01–M08; migrar solo tablas del incremento.
- **Verificación de salida:** Prueba real FK y 23P01, rollback multi-contexto y conexión; configuración sin publicar DB/Redis; registrar decisión del spike. RNF-03/07/11/14.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T03 — Base de auditoría y contratos de errores

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Reporting (AppendAudit y tabla), Api/Middleware, BuildingBlocks, tests.
- **Trabajo:** Definir ProblemDetails y correlación, allowlist audit sin PII, append en UoW y registro seguro de rechazo cuando DB disponible. Preparar test de rollback. No declarar RF-035 completo hasta T18.
- **Verificación de salida:** AT-NF-15 parcial, audit reversible con transacción, errores 400/401/403/409/500 en casos disponibles.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T04 — Infraestructura Outbox y versiones de proyección

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Api/Jobs, BuildingBlocks/Events, módulos productores según BD; tests.
- **Trabajo:** Persistir evento/entregas con negocio; claim por lote, lease token y ack seguro, dedupe, reintentos sin pérdida; proyecciones versionadas en DB. Completar destino Notifications en T17; no registrar avisos ficticios.
- **Verificación de salida:** Test fallo entre commit y ACK, lease vencido, caída de réplica, ausencia de eventos si rollback. RNF-03/06/10/15; H-05.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T05 — Identity P0

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Identity, Api/Security, frontend aún no conectado, pruebas.
- **Trabajo:** Identity con registro CUSTOMER, login/logout, CSRF incluso login/registro, cookie revocable DB, hash, bloqueo, última cuenta ADMIN, rol único y permisos por recurso. Validar desactivación con dependencia de tareas (contrato y fixture; integración real T14); bootstrap admin desde secreto.
- **Verificación de salida:** AT-RF-001–005, AT-NF-01/02; roles/propiedad, CSRF, sesión cruzada, último ADMIN y trabajador con tarea.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T06 — Tipos y habitaciones

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Rooms, contratos, migrations Rooms, tests.
- **Trabajo:** Inventario físico, tipo/capacidad, números únicos, edición versionada, alta según decisión H-01, desactivación con comprobaciones de compromisos/estancias/tareas. Preparar historia, contrato de bloqueo y esquema mínimo de tareas/estancias para vínculos futuros; no exponer mutaciones de ocupación directas.
- **Verificación de salida:** AT-RF-007/008, fixtures de alta/baja y límites. Comprobar invariantes de desactivación de nuevo tras T10/T13/T14.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T07 — Website: política, contenido y medio

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Website, adaptador medio persistente, tests.
- **Trabajo:** Crear versiones inmutables de política ejecutable aprobada y texto, lectura pública, edición ADMIN, portada, servicios/contacto; validar raster y versionar nombres; cache/version en commit. No galería P1. Cotización debe consumir versión/revisión coherente.
- **Verificación de salida:** AT-RF-036–039, AT-X12; público/privado, CSRF, tamaño/formato, falla de publicación; contrato política.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T08 — Billing: tarifas y cotización

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Billing, Api/Orchestration, tests.
- **Trabajo:** Tarifa base/festiva por tipo con versión y solape GiST; suma decimal por noche, guarda versiones de tarifas; token protegido con alcance, vencimiento y revisión de política aprobada. No bloquear inventario con GET ni confiar en importe del cliente.
- **Verificación de salida:** AT-RF-025–027; decimal exacto, intervalos contiguos, cambio de precio/política, no alterar historia.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T09 — Publicar habitaciones y catálogo

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Rooms, frontend público se integra en T19, almacenamiento compartido.
- **Trabajo:** Foto principal, publicar solo elegible, catálogo/detalle con tipo, precio referencial y contenido permitido. No cachear disponibilidad; resolver UI-H02 conforme decisión. Reusar medio de T07.
- **Verificación de salida:** AT-RF-009/010; acceso anónimo, filtrado, publicación/version y archivo inválido.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T10 — Reservas pendientes, disponibilidad y expiración

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Reservations, orquestación, Jobs, contratos Rooms/Billing, pruebas PostgreSQL.
- **Trabajo:** Consultar rangos/capacidad/bloqueos y tarifa. Crear WEB o PRESENCIAL/TELEFONICO, cotización aceptada y K, lock ordenado, reloj post-lock, asignación GiST, vencimiento persistente bajo demanda y job, lectura por dueño/staff. Los bloqueos históricos y activos se leen de contratos; T15 completa mutaciones.
- **Verificación de salida:** AT-RF-016/017/018/020/021; AT-X02/03/09, 10 rondas 2 solicitudes y una 20; consultas SQL de invariantes. Completar AT-X05 con T15.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T11 — Pago simulado y confirmación atómica

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Billing + Reservations + Api/Orchestration + tests.
- **Trabajo:** EP-49 único paso de aprobación: K, importe congelado, modo demo allowlist, rechazos sin prórroga, reloj post-lock inclusivo, confirmación y pago en un commit, recibo interno. Consultas privadas EP-50/51.
- **Verificación de salida:** AT-RF-019/028/029, AT-X01; rechazo/duplicación y carrera con vencimiento; conteos DB.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T12 — Cancelación, no-show y reversión

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Reservations, Billing, Rooms, audit/outbox.
- **Trabajo:** Aplicar política congelada, dueño/staff, no-show desde día posterior, excepción crítica ADMIN; K, liberar asignación, reversión simulada única si aprobada, terminales irreversibles.
- **Verificación de salida:** AT-RF-022, AT-X07/11; límites horarios, rol, reversión por fecha, carrera pago/cancelación.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T13 — Estancias: check-in y check-out

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Reservations + Rooms + Api/Orchestration.
- **Trabajo:** Ingreso solo confirmada, fecha/hora, verificación física, libre/limpia/operativa, estancia única. Salida real finaliza, libera, marca PENDIENTE, crea tarea única por stay, audit/outbox y K atómicos. No ajustar precio histórico.
- **Verificación de salida:** AT-RF-023/024, AT-X04/06/10; fallo inducido antes de tarea y rollback completo; prolongación bloquea nuevo ingreso.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T14 — Asignación y ejecución de limpieza

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Rooms, contrato mínimo Identity aprobado, Api/Orchestration.
- **Trabajo:** Asignar/reasignar PENDIENTE a personal activo con version; candidato mínimo autorizado si se aprueba contrato, nunca ampliar EP-05. Inicio/fin solo HOUSEKEEPING asignado, sin datos de huésped; preservar incidencias, no suplantar; test desactivación real.
- **Verificación de salida:** AT-RF-012/013 y cierre de RF-004; una tarea, permisos y versiones, denegar reasignación en curso; UX-T06/07 en T24.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T15 — Incidencias y mantenimiento

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Rooms, Reservations, Api/Orchestration, pruebas.
- **Trabajo:** Incidencia asignada o staff, crítico bloquea inmediato y señala compromisos sin cancelarlos; planificado sin solape activo, cierre ADMIN tras inspección, historial UTC, cálculo de noches locales y bloqueos restantes.
- **Verificación de salida:** AT-RF-014/015, AT-X05; cerrar mismo día, medianoche, múltiples bloqueos, verificar entrada y oferta hoy.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T16 — Tablero operativo

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Rooms, proyecciones por contratos, tests.
- **Trabajo:** Mostrar inventario paginado y 3 estados independientes con llegadas/salidas/tareas/alertas según contrato EP-19. No inferir agregados globales de una página.
- **Verificación de salida:** AT-RF-011; comprobar estados actuales vs rango y autorización.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T17 — Notifications: consumo y bandeja

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Notifications, relay del host, productores, tests.
- **Trabajo:** Implementar destinos de eventos acordados, dedupe eventId/recipientId y consumed_events transaccional, lectura propia/marcar leída. Verificar todos los productores reales.
- **Verificación de salida:** AT-RF-030/031, redelivery después de commit antes ACK, fallo/reinicio, visibilidad por destinatario, no PII.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T18 — Reporting: informes y auditoría

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Reporting, contratos de hechos, consultas y tests.
- **Trabajo:** Reportes ADMIN por periodo: noches cerradas/corte medianoche, ocupación elegible con historia, N/D cero denominador, pagos/reversiones por propia fecha, neto negativo posible, canal/estado y auditoría completa. Verificar todas las mutaciones críticas.
- **Verificación de salida:** AT-RF-032–035, fixtures 25%, N/D, reversión posterior/negativa; auditoría con correlación; sin KPI ficticio.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T19 — Frontend base, público y autenticación

- **Estado inicial:** PENDIENTE.
- **Seguimiento T19:** PARCIAL; portal y autenticación implementados y probados localmente. Reservas/pagos T20, paneles posteriores y validación docente siguen pendientes; ver STATUS.md y evidencias.
- **Archivos permitidos:** frontend/src/app, layouts, services, components, pages/public + AUTH, tests/e2e.
- **Trabajo:** Una SPA Vite React TS Tailwind. PublicLayout, StaffLayout, router/guards, HTTP mismo origen y CSRF, ProblemDetails, sesión y retorno seguro. Portal y catálogo con maquetas; lazy paneles; datos reales. No implementar pasos de reserva aún.
- **Verificación de salida:** UX-T01/02/03/04/07/08 parcial; E2E login; AT-RF-001/002/003/009/010/036 en UI.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T20 — Frontend cliente: reservas y pago

- **Estado inicial:** PENDIENTE.
- **Seguimiento T20:** PARCIAL; incremento local conectado a backend y probado con datos sintéticos. La aceptación docente y la validación integral de accesibilidad/RNF siguen pendientes; ver `STATUS.md` y `docs/evidencias/t20/`.
- **Archivos permitidos:** frontend/src/features/reservations,billing,notifications; pages/customer/public.
- **Trabajo:** Búsqueda, quote y política exacta, pago demo, countdown informativo, K estable por intención, consultar tras timeout, nueva aceptación 409, mis reservas y cancelación. Cliente permanece en portal.
- **Verificación de salida:** UX-T04/05; E2E reserva/pago/cancelación y propiedad, AT-X03/07; ningún número financiero calculado como autoridad por JS.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T21 — Frontend ADMIN

- **Estado inicial:** PENDIENTE.
- **Seguimiento T21:** incremento técnico local VERIFICADO; pruebas específicas y regresión ejecutadas. Accesibilidad integral y regresión transversal corresponden a T24; RNF y aceptación académica siguen pendientes. Ver `STATUS.md` y `docs/evidencias/t21/`.
- **Archivos permitidos:** frontend/src/pages/admin, features/identity,rooms,billing,website,reporting.
- **Trabajo:** CRUD autorizado, tarifas, publicación, servicios y políticas, reportes desde API, historial/alertas; reutilizar operaciones de T22 sin duplicar permisos. Glass topbar/modales/drawer solo.
- **Verificación de salida:** UX-T01/03/08/09/12, E2E editar web y denegación de rol; KPIs reales con periodo.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T22 — Frontend recepción

- **Estado inicial:** PENDIENTE.
- **Seguimiento T22:** incremento técnico local VERIFICADO; recorrido operativo y regresiones locales ejecutados. UX/accesibilidad integral y regresión transversal se reservan para T24; RNF y aceptación académica siguen pendientes. Ver `STATUS.md` y `docs/evidencias/t22/`.
- **Archivos permitidos:** frontend/src/pages/receptionist y componentes operativos compartidos.
- **Trabajo:** Disponibilidad, agenda, reserva presencial/telefónica, pago, cancelación, check-in/out, asignación por candidato autorizado, incidencias. ADMIN comparte vistas con permisos propios.
- **Verificación de salida:** UX-T06/07/12, E2E ciclo operativo; sin acceso a EP-05 ni cambiar roles/tarifas.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T23 — Frontend limpieza

- **Estado:** VERIFICADA técnicamente en entorno local el 12/12/2026; aceptación académica y validación integral pendientes.
- **Archivos permitidos:** frontend/src/pages/housekeeping y features Rooms/notifications.
- **Trabajo:** Móvil primero, tareas propias paginadas, detalle desde tarjeta/drawer, inicio/final e incidencia, avisos sin PII. No URL ajena ni funciones extras.
- **Verificación de salida:** UX-T01/02/06/07/11, E2E HOUSEKEEPING; teclado y celular; impedir tarea ajena.
- **Evidencia local:** `frontend/scripts/e2e-t23.ps1` 1/1 con HTTPS y PostgreSQL efímero; tareas propias, 404 ajena, transiciones y 409 por estado obsoleto, incidencia crítica, bloqueo conservado, notificaciones, prevención de envío simultáneo y recuperación con la misma clave. Capturas en `docs/evidencias/t23/` a 360/768/1440. Typecheck, lint y build aprobados; regresiones T22 5/5, T21 8/8, portal/cliente 13/13 y desconexión 1/1. UX-T01/02/06/07/11 cuentan con evidencia local parcial; accesibilidad y regresión integrales en T24, RNF y aceptación académica pendientes.
- **Alcance contractual:** EP-22 solo ofrece paginación; EP-23/24 no reciben versión y el conflicto comprobado es por estado. EP-25 admite severidad y descripción; EP-26 no autoriza consulta de incidencias a HOUSEKEEPING. No se añadieron filtros ni endpoints no documentados.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T24 — Regresión crítica, seguridad y QA UX

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** backend/tests/, tests/e2e/, evidencia, correcciones mínimas aprobadas.
- **Trabajo:** Ejecutar regresión funcional local: unitarias, integración PostgreSQL real, arquitectura y 6 E2E obligatorios; AT-RF P0, AT-X locales (AT-X08 se cierra en T25 y las variantes de dos réplicas en T26), pruebas 401/403/404 CSRF y UI accesible; corregir por caso, repetir. Registrar pendientes operativos sin aprobarlos.
- **Verificación de salida:** RNF-01/02/03/09/11/12/15 en su alcance local; cobertura >=80% dominio crítico, AT-RF P0 locales y críticos locales aprobados; AT-X08, Redis, variantes dos réplicas y RNF operativos pendientes hasta T25–29. Cierre integral T27/T30; fallos explícitos.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T25 — Redis versionado y rendimiento frontend

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** adaptadores Redis, proyecciones públicas, frontend build, tests.
- **Trabajo:** Cache-Aside versionado según LLD-04, TTL exactos, bypass corto en caída, invalidación postcommit, no sesiones/availability/quote en cache. Build producción con 3 chunks y medios optimizados.
- **Verificación de salida:** AT-NF-08/10 y AT-X08; hit/miss dos claves, carreras/fallo, p95 on/off, Lighthouse 3 corridas, gzip real.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T26 — Docker/Nginx, réplicas y recuperación

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Dockerfiles, compose dev/prod, infrastructure/nginx y backup, tests.
- **Trabajo:** Misma imagen api-1/api-2, Nginx mismo origen, red privada, migrador único, media y keyring separados compartidos; health, presupuesto pool; backup coordinado DB/archivos/claves fuera del volumen y restore aislado.
- **Verificación de salida:** AT-NF-06/13; >=20 peticiones distribuidas, logout cruzado, interrupción controlada <=30s objetivo, RPO/RTO, 3 lecturas y archivos.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T27 — CI y empaquetado reproducible

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:**  .github/workflows/ci.yml, scripts de build/test, README, .gitignore.
- **Trabajo:** CI restore con lockfiles, build .NET/React, unit/integration/architecture/E2E, regresión de Redis y variantes de integración ya disponibles de dos réplicas, reportes y escaneo de secretos; falla bloquea publicación. Preparar imágenes por SHA solo tras tests. No enviar secretos ni publicar repo sin autorización.
- **Verificación de salida:** AT-NF-11/12/14; clon limpio, CI verde real y prueba controlada de bloqueo; si sin GitHub, pendiente remoto.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T28 — Pruebas k6 y escalabilidad PostgreSQL

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** tests/k6/, database/postgresql/performance, docs/evidencias.
- **Trabajo:** Generar fixture PERF reproducible, Q1/Q2/Q3 antes/después, A/B/C/D con misma mezcla/semilla; k6 smoke y 15min escalones, escenarios de concurrencia separados; métricas por endpoint, CPU/RAM/conexiones. No modificar metas al fallar.
- **Verificación de salida:** AT-NF-03/04/05/06/07/08/10/15; 100 VU objetivo, p95 búsqueda <2s, error inesperado <1%; conservar planes, JSON y límites.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T29 — CD, dominio, DNS, CDN y HTTPS

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:**  .github/workflows/cd.yml, infrastructure/cloudflare, nginx, documentación release.
- **Trabajo:** Preparar CD por SHA con entorno protegido, backup/migrate único, despliegue y smoke; rollback compatible; configurar DNS/Full(strict)/CDN solo recursos estáticos inmutables. Ejecutar remoto solo tras autorización concreta y recursos reales.
- **Verificación de salida:** AT-NF-14/02; run CD, certificado origen/edge, URL HTTPS, DNS, headers CDN HIT, /api no cacheada, puertos privados. Si no hay recursos, bloquear criterio 10/12.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T30 — Auditoría final, informe y demostración

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** docs/evidencias/, docs/informe-final.md futuro, CHECKLIST-DOCENTE.md, STATUS.md.
- **Trabajo:** Cruzar evidencias con 16 criterios, inventario real de pruebas, contratos y restricciones; preparar demo visitante→cliente→recepción→limpieza→admin y explicar arquitectura. Registrar resultados y bloqueos reales, separar maquetas del software.
- **Verificación de salida:** Cada criterio con evidencia y estado real; no declarar 16/16 si falta DNS/CD/CI o pruebas.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T31 — Perfil cliente P1

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Identity y frontend cliente, tests.
- **Trabajo:** Perfil propio autorizado, validación/versión según contrato, sin cambio de rol; no recuperación de contraseña sin requisito nuevo.
- **Verificación de salida:** AT-RF-006; prueba dueño/ajeno, no PII.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.

## T32 — Galería ampliada P1

- **Estado inicial:** PENDIENTE.
- **Archivos permitidos:** Website + UI galería, tests.
- **Trabajo:** Administrar galería publicada con medio seguro, versión, caché TTL 900s, orden y visibilidad según EP-66/67.
- **Verificación de salida:** AT-RF-040, invalidación, falla de media; P1 no bloquea P0.
- **Regla de cierre:** informe real, commit local revisado por estudiante, no cambios ajenos. Si falta dependencia o aprobación, registrar BLOQUEADA; no inventar una implementación provisional.
