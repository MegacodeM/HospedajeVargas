# STATUS — Estado verificable del proyecto

**10/12/2026 · T00 revisada; T01 autorizada de forma provisional.** La validación académica de caso, alcance y SDD sigue pendiente. G-BASE está parcialmente aprobada; no hay aprobación docente inferida.

## Estado de hoy
- Tarea activa: T04 aceptada técnicamente; preparar T05 según autorización expresa; confirmación académica pendiente.
- Repositorio/commit: Git local; checkpoint de T01 identificado por el historial Git.
- Entorno: Git 2.51.0, SDK .NET 10.0.204/10.0.402, Node 24.15.0, npm 11.12.1; Docker Engine 29.5.3 y Compose 5.1.4 responden fuera del aislamiento, contexto desktop-linux y WSL docker-desktop activo, comprobado el 10/12/2026.
- Decisiones: G-BASE parcial (permiso local provisional ampliado a T04); G-BD aprobada técnicamente y spike aceptado; G-POL/G-OPS/G-API/G-UI/G-DEP pendientes; ver [registro](docs/sdd/01-auditoria-y-decisiones.md).
- Pruebas software: T01 arquitectura 4/4 aprobadas; RF P0 verificados: 0/38; P1 no implementados; RNF no medidos integralmente. No adjudicar nota.
- Siguiente paso: T05 según autorización expresa; snapshots y consumidores Outbox permanecen pendientes.

## Seguimiento de tareas
| ID | Entrega | Estado | Commit / evidencia | Bloqueo / siguiente acción |
|---|---|---|---|---|
| T00 | Auditoría y entorno (solo lectura) | VERIFICADA | P00, P00-A y P00-B revisados por responsable en conversación 10/12/2026 | Sin commit para auditoría; validación docente permanece pendiente |
| T01 | Bootstrap del repositorio y host | VERIFICADA | 75bc38033fdee325c3efd857879c7652ffdf4cce; build backend/frontend; 4 pruebas arquitectura; health HTTP 200 | G-BASE parcial y confirmación docente pendiente |
| T02 | Persistencia común y spike de integridad | VERIFICADA | 28fcab5cc5de211ad1e68d7c16ad2efa5f75eb7c; spike 1/1; unitarias 1/1; arquitectura 4/4; build PASS; Compose healthy | Grants DML por migración; confirmación académica pendiente |
| T03 | Base de auditoría y contratos de errores | VERIFICADA | ff3fdaa65802cf28573a902ac1055c77e68d6bab; build PASS; unit 9/9; arquitectura 4/4; integración 1/1 | 401/403 y rechazos reales con Identity pendientes; FK real en T05; RF-035 completo en T18 |
| T04 | Infraestructura Outbox y versiones de proyección | VERIFICADA | Build PASS; unitarias 15/15; arquitectura 4/4; integración 2/2; revisión aceptada 10/12/2026 | Checkpoint en historial; snapshots, alertas, dedupe real Notifications T17 y Redis T25 pendientes; H-05 no cerrado integralmente |
| T05 | Identity P0 | PENDIENTE | — | G-BASE; G-BD; G-POL (DP-09) |
| T06 | Tipos y habitaciones | PENDIENTE | — | G-BASE; G-BD; G-POL; G-OPS (H-01) |
| T07 | Website: política, contenido y medio | PENDIENTE | — | G-BASE; G-BD; G-POL; G-API (UI-H06) |
| T08 | Billing: tarifas y cotización | PENDIENTE | — | G-BASE; G-BD; G-POL; G-API (UI-H06) |
| T09 | Publicar habitaciones y catálogo | PENDIENTE | — | G-BASE; G-POL; G-UI |
| T10 | Reservas pendientes, disponibilidad y expiración | PENDIENTE | — | G-BASE; G-BD; G-POL; G-OPS (H-02/H-04); G-API |
| T11 | Pago simulado y confirmación atómica | PENDIENTE | — | G-POL; G-BD; G-API |
| T12 | Cancelación, no-show y reversión | PENDIENTE | — | G-POL; G-OPS |
| T13 | Estancias: check-in y check-out | PENDIENTE | — | G-POL; G-OPS; G-BD |
| T14 | Asignación y ejecución de limpieza | PENDIENTE | — | G-POL; G-OPS; G-API (UI-H01); G-UI |
| T15 | Incidencias y mantenimiento | PENDIENTE | — | G-OPS (H-04); G-BD; G-POL |
| T16 | Tablero operativo | PENDIENTE | — | G-UI |
| T17 | Notifications: consumo y bandeja | PENDIENTE | — | G-BASE; G-BD; G-UI |
| T18 | Reporting: informes y auditoría | PENDIENTE | — | G-OPS (corte H-04/06); G-BD |
| T19 | Frontend base, público y autenticación | PENDIENTE | — | G-UI; G-API (UI-H02) |
| T20 | Frontend cliente: reservas y pago | PENDIENTE | — | G-API (UI-H06); G-UI; G-POL |
| T21 | Frontend ADMIN | PENDIENTE | — | G-UI; G-API |
| T22 | Frontend recepción | PENDIENTE | — | G-API (UI-H01); G-UI; G-OPS |
| T23 | Frontend limpieza | PENDIENTE | — | G-UI (UI-H03/05) |
| T24 | Regresión crítica, seguridad y QA UX | PENDIENTE | — | G-BASE; G-POL; G-OPS; G-API; G-UI |
| T25 | Redis versionado y rendimiento frontend | PENDIENTE | — | G-BASE; G-UI |
| T26 | Docker/Nginx, réplicas y recuperación | PENDIENTE | — | G-BASE; G-BD; entorno local autorizado |
| T27 | CI y empaquetado reproducible | PENDIENTE | — | G-BASE; GitHub autorizado para ejecutar workflow remoto |
| T28 | Pruebas k6 y escalabilidad PostgreSQL | PENDIENTE | — | G-BASE; G-BD; entorno aislado autorizado y dataset PERF |
| T29 | CD, dominio, DNS, CDN y HTTPS | PENDIENTE | — | G-DEP (explícita, por acción) |
| T30 | Auditoría final, informe y demostración | PENDIENTE | — | Revisar T29 si pendiente; no inventar evidencia |
| T31 | Perfil cliente P1 | PENDIENTE (P1) | — | Aprobación adicional P1; P0 primero |
| T32 | Galería ampliada P1 | PENDIENTE (P1) | — | Aprobación adicional P1; P0 primero |

Estados: PENDIENTE, BLOQUEADA (dependencia/decisión), EN CURSO, PARCIAL (implementado sin aceptación total), VERIFICADA (evidencia revisada), DIFERIDA P1. Para pruebas PASS/FAIL/NO EJECUTADA. No convertir PARCIAL a VERIFICADA por compilación ni por relato.

## Bitácora de aprobaciones
| ID | Decisión | Responsable/fecha | Fuente actualizada |
|---|---|---|---|
| T00 / G-BASE técnica / T01 | Revisión T00, ajuste de procedimiento, decisiones técnicas y T01 local provisional autorizados; confirmación académica pendiente | Responsable del proyecto / 10/12/2026 | docs/sdd/01-auditoria-y-decisiones.md |
| T01 checkpoint | Revisión técnica aprobada y primer checkpoint local autorizado | Responsable del proyecto / 10/12/2026 | Conversación; confirmación docente pendiente |
| T02 / G-BD | ADR-003/004/005/007, LLD-DP03/04/07 y BD-DP01–10 aprobados condicionados al spike; T02 local autorizado | Responsable del proyecto / 10/12/2026 | docs/sdd/01-auditoria-y-decisiones.md |
| T02 aceptación | Spike revisado y aceptado; checkpoint autorizado | Responsable del proyecto / 10/12/2026 | Conversación; H-01, H-02, H-04 pendientes |
| T03 | Autorización local provisional, incluidos Api/Program.cs y migración incremental solo en DB de prueba | Responsable del proyecto / 10/12/2026 | Conversación; validación docente pendiente |
| T03 aceptación | Revisión técnica y checkpoint local autorizados | Responsable del proyecto / 10/12/2026 | 401/403 reales e Identity pendientes |
| T04 | Autorización y extensión provisional local de G-BASE a T04 | Responsable del proyecto / 10/12/2026 | G-BD previa; confirmación docente pendiente |
| T04 aceptación | Revisión técnica y checkpoint autorizados; snapshots y consumidores reales pendientes | Responsable del proyecto / 10/12/2026 | Conversación; H-05 pendiente integral |

## Bitácora de ejecución (agregar una fila por tarea)
| Fecha | Tarea | Commit | Archivos | Comando y resultado real | Pruebas fallidas/no ejecutadas | Próximo paso |
|---|---|---|---|---|---|---|
| 10/12/2026 | T01 | 75bc38033fdee325c3efd857879c7652ffdf4cce | backend/, frontend/, .gitignore, .env.example, STATUS.md, registro de decisiones, README.md | restore NuGet/npm fuera del aislamiento; dotnet build PASS; npm run build PASS; dotnet test arquitectura 4/4 PASS; GET /health 200; manifiesto 140/140 hashes coinciden | Suite de negocio e integración no ejecutadas | T02 autorizado; confirmación académica pendiente |
| 10/12/2026 | T02 | 28fcab5cc5de211ad1e68d7c16ad2efa5f75eb7c | docker-compose.yml, database/postgresql/init/, BuildingBlocks, Api/Program y MigrationRunner, tests, lockfiles, .env.example, STATUS y decisiones | compose config PASS; postgres/redis healthy; roles y 7 esquemas; dotnet build PASS 0 advertencias; unit 1/1, arquitectura 4/4, integración 1/1 PASS | No hay contextos de negocio registrados; grants DML futuros pendientes; no migraciones de negocio | T03 autorizado; confirmación académica pendiente |
| 10/12/2026 | T03 | ff3fdaa65802cf28573a902ac1055c77e68d6bab | Reporting Contracts/Implementation, Api/Middleware y Program, pruebas, lockfiles, STATUS y decisiones | build PASS; unit 9/9; arquitectura 4/4; integración 1/1: migración incremental, FK con fixture Identity, auditoría y rollback; HTTP real 404/503 ProblemDetails | 401/403 probados como estados sintéticos, autorización y conexión de rechazos reales pendientes de T05; RF-035 y auditoría de flujos reales pendientes T18/T24 | T04 autorizado; no avanzar a T05 |
| 10/12/2026 | T04 | Checkpoint local: ver historial Git | BuildingBlocks/Events, Api/Jobs y Program/MigrationRunner, Outbox de Rooms/Reservations/Billing/Website, tests, lockfiles, STATUS y decisiones | dotnet build PASS 0 advertencias; unit 15/15; arquitectura 4/4; integración 2/2 con migraciones incrementales en PostgreSQL Testcontainers | Dedupe comprobada con consumidor sintético, no implementada para Notifications; Redis real e integración de productores pendientes T17/T25 y tareas respectivas | T05 autorizado; confirmación académica pendiente |

La prueba integrada usa DB efímera, PostgreSQL 18.1 y Redis 8.2.3, y comprueba conexión API/DB, GiST/23P01, rangos contiguos, FK espejo/cascada, active generado, índice parcial, rollback y commit entre dos contextos, siete tablas del modelo Identity generado y migración experimental ejecutada una vez por dos migradores concurrentes. El comando `--migrate` rechaza ejecutarse sin contextos registrados; no se ejecutaron migraciones de negocio. Compose de prueba `hvt02check52a38e49` mantiene servicios y volúmenes aislados; sus contraseñas sintéticas se generaron para esa ejecución y no se escribieron en Git. No se eliminaron volúmenes existentes. El runtime ASP.NET Core instalado 10.0.13 está dentro del rango afectado por GHSA-47j5-f64q-w7xc; revisar actualización 10.0.16 antes de habilitar Identity/passkeys o exposición. El paquete de prueba Identity se fijó en 10.0.16; no se actualizó software del sistema.

T03: la migración de auditoría requiere `identity.users`; la prueba usó un fixture mínimo en DB efímera. La FK física se crea mediante SQL de migración y debe revisarse junto al modelo Identity real en T05; no se aplicó a DB persistente. `AppendRejectionAsync` usa transacción separada y reporta fallo sanitizado; su invocación desde autenticación/autorización real queda pendiente. El boletín oficial de Microsoft https://github.com/dotnet/announcements/issues/547 identifica ASP.NET Core 10.0.16 como versión corregida para CVE-2026-136581. No hay passkeys habilitadas ni se instaló un runtime del sistema.

T04: migraciones SQL de Outbox de los cuatro productores aplicadas solo a PostgreSQL efímero; se comprobaron commit/rollback, versiones, claims concurrentes, recuperación y renovación de lease, ACK caducado, reintentos y agotamiento. Un consumidor sintético verificó deduplicación y repetición tras commit sin ACK; el worker no reclama entregas si no hay consumidores reales registrados. Los contextos Outbox usan SQL explícito y aún no tienen modelo/snapshot EF para sus tablas; el migrador controlado rechaza migraciones adicionales de dichos contextos mientras no exista un snapshot, sin impedir DDL manual fuera de ese migrador. Las alertas operativas y deduplicación de Notifications, además de invalidación Redis, permanecen pendientes.

Mantener breve. Detalle en docs/evidencias cuando se generen archivos reales. No pegar secretos ni PII. Si cambia una regla, registrar ID, decisión, aceptación actualizada y responsable.
