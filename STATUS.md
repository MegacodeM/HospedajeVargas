# STATUS — Estado verificable del proyecto

**10/12/2026 · T00 revisada; T01 autorizada de forma provisional.** La validación académica de caso, alcance y SDD sigue pendiente. G-BASE está parcialmente aprobada; no hay aprobación docente inferida.

## Estado de hoy
- Tarea activa: T01 técnicamente verificada y aprobada; preparar T02 según autorización específica.
- Repositorio/commit: Git local; checkpoint de T01 identificado por el historial Git.
- Entorno: Git 2.51.0, SDK .NET 10.0.204/10.0.402, Node 24.15.0, npm 11.12.1; Docker Engine 29.5.3 y Compose 5.1.4 responden fuera del aislamiento, contexto desktop-linux y WSL docker-desktop activo, comprobado el 10/12/2026.
- Decisiones: G-BASE parcial (componente técnico local aprobado; validación académica pendiente); G-BD/G-POL/G-OPS/G-API/G-UI/G-DEP pendientes; ver [registro](docs/sdd/01-auditoria-y-decisiones.md).
- Pruebas software: T01 arquitectura 4/4 aprobadas; RF P0 verificados: 0/38; P1 no implementados; RNF no medidos integralmente. No adjudicar nota.
- Siguiente paso: revisar G-BD y autorización específica T02; confirmación académica pendiente.

## Seguimiento de tareas
| ID | Entrega | Estado | Commit / evidencia | Bloqueo / siguiente acción |
|---|---|---|---|---|
| T00 | Auditoría y entorno (solo lectura) | VERIFICADA | P00, P00-A y P00-B revisados por responsable en conversación 10/12/2026 | Sin commit para auditoría; validación docente permanece pendiente |
| T01 | Bootstrap del repositorio y host | VERIFICADA | Build backend/frontend; 4 pruebas arquitectura; health HTTP 200; revisión humana aprobada 10/12/2026 | Checkpoint local en historial Git; G-BASE parcial y confirmación docente pendiente |
| T02 | Persistencia común y spike de integridad | PENDIENTE | — | G-BASE; G-BD para aplicar diseño físico |
| T03 | Base de auditoría y contratos de errores | PENDIENTE | — | G-BASE; G-BD |
| T04 | Infraestructura Outbox y versiones de proyección | PENDIENTE | — | G-BASE; G-BD |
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

## Bitácora de ejecución (agregar una fila por tarea)
| Fecha | Tarea | Commit | Archivos | Comando y resultado real | Pruebas fallidas/no ejecutadas | Próximo paso |
|---|---|---|---|---|---|---|
| 10/12/2026 | T01 | Primer checkpoint local: ver historial Git | backend/, frontend/, .gitignore, .env.example, STATUS.md, registro de decisiones, README.md | restore NuGet/npm fuera del aislamiento; dotnet build PASS; npm run build PASS; dotnet test arquitectura 4/4 PASS; GET /health 200; manifiesto 140/140 hashes coinciden | Suite de negocio e integración no ejecutadas | Preparar T02 con su autorización específica; confirmación académica pendiente |

Mantener breve. Detalle en docs/evidencias cuando se generen archivos reales. No pegar secretos ni PII. Si cambia una regla, registrar ID, decisión, aceptación actualizada y responsable.
