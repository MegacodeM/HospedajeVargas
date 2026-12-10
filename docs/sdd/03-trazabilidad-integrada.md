# Matriz integrada Fase 09 — RF a tarea y evidencia

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

Fuente: matriz LLD, UI y RF originales. Asignación de tarea propuesta; 40 filas, 38 P0 y 2 P1. No es registro de aprobación.

| RF / prioridad | Módulo | CU/HU | RN | RNF | ADR | EP/proceso | Pantalla | Tarea | AT |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| RF-001 / P0 | Identity | CU-001 / HU-02 | RN-001, RN-002, RN-020 | RNF-01, RNF-02 | ADR-002, ADR-006 | EP-01 | AUTH-02 | T05 | AT-RF-001 (I/E) |
| RF-002 / P0 | Identity | CU-002 / HU-02 | RN-001, RN-002 | RNF-01, RNF-02 | ADR-002, ADR-006 | EP-02, EP-03 | AUTH-01, CLI-05, COM-01 | T05 | AT-RF-002 (I/E) |
| RF-003 / P0 | Identity | CU-003 / HU-02 | RN-002 | RNF-01 | ADR-002, ADR-006 | EP-04 | COM-01 | T05 | AT-RF-003 (I/E) |
| RF-004 / P0 | Identity | CU-004 / HU-03 | RN-001, RN-002, RN-020 | RNF-01, RNF-02, RNF-15 | ADR-002, ADR-006 | EP-05, EP-06, EP-07 | ADM-02, OPS-06 | T05 | AT-RF-004 (I) |
| RF-005 / P0 | Identity | CU-005 / HU-03 | RN-001, RN-011, RN-020 | RNF-01, RNF-02, RNF-11 | ADR-002, ADR-006 | EP-03, EP-68, Políticas LLD-03 en toda ruta | AUTH-01, AUTH-02, CLI-05, COM-01 | T05 | AT-RF-005 (I/E) |
| RF-006 / P1 | Identity | CU-006 / HU-04 | RN-002, RN-011, RN-020 | RNF-01, RNF-02 | ADR-002, ADR-006 | EP-08 | CLI-05 | T31 | AT-RF-006 (I) |
| RF-007 / P0 | Rooms | CU-007 / HU-05 | RN-004, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | EP-09, EP-10, EP-11 | ADM-03, ADM-04, ADM-05 | T06 | AT-RF-007 (I) |
| RF-008 / P0 | Rooms | CU-008 / HU-05 | RN-004, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | EP-12, EP-13, EP-14 | ADM-04 | T06 | AT-RF-008 (I) |
| RF-009 / P0 | Rooms | CU-009 / HU-06 | RN-004, RN-019, RN-020 | RNF-02, RNF-08, RNF-10 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | EP-15, EP-16 | ADM-04 | T09 | AT-RF-009 (I/E) |
| RF-010 / P0 | Rooms | CU-010 / HU-01 | RN-004, RN-005, RN-019 | RNF-08, RNF-09, RNF-10 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | EP-17, EP-18 | PUB-01, PUB-02, PUB-03 | T09 | AT-RF-010 (I/E) |
| RF-011 / P0 | Rooms | CU-011 / HU-13 | RN-012, RN-014, RN-015, RN-016 | RNF-01, RNF-03, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | EP-19 | ADM-01, OPS-01, OPS-02, OPS-05, OPS-07 | T16 | AT-RF-011 (I/E) |
| RF-012 / P0 | Rooms | CU-012 / HU-14 | RN-013, RN-014, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | EP-20, EP-21 | OPS-06 | T14 | AT-RF-012 (I) |
| RF-013 / P0 | Rooms | CU-013 / HU-15 | RN-011, RN-014, RN-016 | RNF-01, RNF-03, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | EP-22, EP-23, EP-24 | LIM-01, LIM-02, LIM-03 | T14 | AT-RF-013 (I/E) |
| RF-014 / P0 | Rooms | CU-014 / HU-16 | RN-011, RN-015, RN-016, RN-020 | RNF-01, RNF-03, RNF-15 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | EP-25 | LIM-03, OPS-07 | T15 | AT-RF-014 (I/E) |
| RF-015 / P0 | Rooms | CU-015 / HU-16 | RN-015, RN-016, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | EP-26, EP-27, EP-28, EP-29, EP-30 | OPS-07 | T15 | AT-RF-015 (I) |
| RF-016 / P0 | Reservations | CU-016 / HU-01 | RN-003, RN-004, RN-005, RN-006, RN-015, RN-016 | RNF-03, RNF-04, RNF-05, RNF-07, RNF-10 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | EP-31, EP-32 | OPS-01, OPS-03, PUB-01, PUB-02 | T10 | AT-RF-016 (I/E/K) |
| RF-017 / P0 | Reservations | CU-017 / HU-07 | RN-003, RN-004, RN-005, RN-006, RN-007, RN-011, RN-020 | RNF-01, RNF-03, RNF-04 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | EP-33 | CLI-01 | T10 | AT-RF-017 (I/E) |
| RF-018 / P0 | Reservations | CU-018 / HU-08 | RN-003, RN-004, RN-005, RN-006, RN-007, RN-010, RN-020 | RNF-01, RNF-02, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | EP-34 | OPS-03 | T10 | AT-RF-018 (I/E) |
| RF-019 / P0 | Reservations | CU-019 / HU-09 | RN-006, RN-007, RN-008, RN-017 | RNF-03, RNF-12 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | EP-49, TX-02 confirmación interna | CLI-02, OPS-04 | T11 | AT-RF-019 (I/E) |
| RF-020 / P0 | Reservations | CU-020 / HU-10 | RN-006, RN-007, RN-008 | RNF-03, RNF-06, RNF-12 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | TX-02 ExpiryJob (interno) | CLI-02/03/04, OPS-04: releer EXPIRADA (interno) | T10 | AT-RF-020 (I) |
| RF-021 / P0 | Reservations | CU-021 / HU-11 | RN-001, RN-010, RN-011, RN-020 | RNF-01, RNF-02, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | EP-35, EP-36 | CLI-02, CLI-03, CLI-04, OPS-02, OPS-04, OPS-05 | T10 | AT-RF-021 (I/E) |
| RF-022 / P0 | Reservations | CU-022 / HU-11 | RN-008, RN-009, RN-011, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | EP-37, EP-38, EP-39 | CLI-04, OPS-04 | T12 | AT-RF-022 (I/E) |
| RF-023 / P0 | Reservations | CU-023 / HU-13 | RN-003, RN-012, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | EP-40 | OPS-05 | T13 | AT-RF-023 (I/E) |
| RF-024 / P0 | Reservations | CU-024 / HU-14 | RN-013, RN-014, RN-016, RN-017, RN-020 | RNF-03, RNF-12 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | EP-41 | OPS-05 | T13 | AT-RF-024 (I/E) |
| RF-025 / P0 | Billing | CU-025 / HU-12 | RN-005, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-006 | EP-42, EP-43 | ADM-05 | T08 | AT-RF-025 (U/I) |
| RF-026 / P0 | Billing | CU-026 / HU-12 | RN-003, RN-005, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-006 | EP-44, EP-45, EP-46 | ADM-05 | T08 | AT-RF-026 (U/I) |
| RF-027 / P0 | Billing | CU-027 / HU-01 | RN-003, RN-004, RN-005 | RNF-03, RNF-04 | ADR-002, ADR-003, ADR-004, ADR-006 | EP-47, EP-48 | CLI-01, OPS-03, PUB-02, PUB-03 | T08 | AT-RF-027 (U/I) |
| RF-028 / P0 | Billing | CU-028 / HU-09 | RN-007, RN-008, RN-011, RN-020 | RNF-01, RNF-02, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-006 | EP-49 | CLI-02, OPS-04 | T11 | AT-RF-028 (I/E) |
| RF-029 / P0 | Billing | CU-029 / HU-09 | RN-008, RN-011, RN-018 | RNF-01, RNF-02, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-006 | EP-50, EP-51 | CLI-02, CLI-04, OPS-04 | T11 | AT-RF-029 (I/E) |
| RF-030 / P0 | Notifications | CU-030 / HU-17 | RN-013, RN-014, RN-015, RN-017 | RNF-03, RNF-12, RNF-15 | ADR-002, ADR-005, ADR-006 | LLD-04 §6 OutboxRelay (interno) | COM-02: aviso generado después de commit (interno) | T17 | AT-RF-030 (I) |
| RF-031 / P0 | Notifications | CU-031 / HU-17 | RN-011, RN-017 | RNF-01, RNF-02, RNF-09 | ADR-002, ADR-005, ADR-006 | EP-52, EP-53 | COM-02 | T17 | AT-RF-031 (I/E) |
| RF-032 / P0 | Reporting | CU-032 / HU-18 | RN-016, RN-018, RN-020 | RNF-01, RNF-07, RNF-12 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | EP-54 | ADM-01, ADM-06 | T18 | AT-RF-032 (U/I) |
| RF-033 / P0 | Reporting | CU-033 / HU-18 | RN-008, RN-018, RN-020 | RNF-01, RNF-07 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | EP-55 | ADM-01, ADM-06 | T18 | AT-RF-033 (U/I) |
| RF-034 / P0 | Reporting | CU-034 / HU-18 | RN-010, RN-018 | RNF-01, RNF-07 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | EP-56 | ADM-01, ADM-06 | T18 | AT-RF-034 (I) |
| RF-035 / P0 | Reporting | CU-035 / HU-18 | RN-001, RN-020 | RNF-01, RNF-02, RNF-15 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | EP-57, AppendAudit interno + GET | ADM-06 | T18 | AT-RF-035 (I) |
| RF-036 / P0 | Website | CU-036 / HU-01 | RN-019 | RNF-08, RNF-09, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | EP-58 | ADM-07, CLI-01, OPS-03, PUB-01, PUB-03, PUB-04 | T07 | AT-RF-036 (I/E) |
| RF-037 / P0 | Website | CU-037 / HU-19 | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | EP-59, EP-60, EP-61 | ADM-07, ADM-08, ADM-09 | T07 | AT-RF-037 (I/E) |
| RF-038 / P0 | Website | CU-038 / HU-19 | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | EP-59, EP-62, EP-63, EP-64 | ADM-07, ADM-08, ADM-09 | T07 | AT-RF-038 (I/E) |
| RF-039 / P0 | Website | CU-039 / HU-19 | RN-003, RN-007, RN-009, RN-019, RN-020 | RNF-01, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | EP-59, EP-65 | ADM-07, ADM-08, ADM-09 | T07 | AT-RF-039 (I) |
| RF-040 / P1 | Website | CU-040 / HU-20 | RN-019, RN-020 | RNF-01, RNF-02, RNF-08, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | EP-59, EP-66, EP-67 | ADM-07, ADM-08, ADM-09 | T32 | AT-RF-040 (I/E) |

## EP originales — 68 (sin sumar propuesta EP-69)
| EP | RF | Método/ruta | Acceso | Tarea(s) |
| --- | --- | --- | --- | --- |
| EP-01 | RF-001 | `POST /auth/register` | Anónimo | T05 |
| EP-02 | RF-002 | `POST /auth/login` | Anónimo | T05 |
| EP-03 | RF-002, RF-005 | `GET /auth/me` | Autenticado | T05 |
| EP-04 | RF-003 | `POST /auth/logout` | Autenticado | T05 |
| EP-05 | RF-004 | `GET /admin/users` | ADMIN | T05 |
| EP-06 | RF-004 | `POST /admin/users` | ADMIN | T05 |
| EP-07 | RF-004 | `PATCH /admin/users/{id}` | ADMIN | T05 |
| EP-08 | RF-006 | `PATCH /me/profile` | CUSTOMER propio | T31 |
| EP-09 | RF-007 | `GET /admin/room-types` | ADMIN | T06 |
| EP-10 | RF-007 | `POST /admin/room-types` | ADMIN | T06 |
| EP-11 | RF-007 | `PATCH /admin/room-types/{id}` | ADMIN | T06 |
| EP-12 | RF-008 | `GET /admin/rooms` | ADMIN | T06 |
| EP-13 | RF-008 | `POST /admin/rooms` | ADMIN | T06 |
| EP-14 | RF-008 | `PATCH /admin/rooms/{id}` | ADMIN | T06 |
| EP-15 | RF-009 | `PUT /admin/rooms/{id}/photo` | ADMIN | T09 |
| EP-16 | RF-009 | `PUT /admin/rooms/{id}/publication` | ADMIN | T09 |
| EP-17 | RF-010 | `GET /public/rooms` | Público | T09 |
| EP-18 | RF-010 | `GET /public/rooms/{id}` | Público | T09 |
| EP-19 | RF-011 | `GET /operations/board` | ADMIN/RECEPTIONIST | T16 |
| EP-20 | RF-012 | `GET /operations/cleaning-tasks` | ADMIN/RECEPTIONIST | T14 |
| EP-21 | RF-012 | `PUT /operations/cleaning-tasks/{id}/assignee` | ADMIN/RECEPTIONIST | T14 |
| EP-22 | RF-013 | `GET /housekeeping/tasks` | HOUSEKEEPING asignado | T14 |
| EP-23 | RF-013 | `POST /housekeeping/tasks/{id}/start` | HOUSEKEEPING asignado | T14 |
| EP-24 | RF-013 | `POST /housekeeping/tasks/{id}/complete` | HOUSEKEEPING asignado | T14 |
| EP-25 | RF-014 | `POST /operations/rooms/{id}/incidents` | ADMIN/RECEPTIONIST o HOUSEKEEPING asignado | T15 |
| EP-26 | RF-015 | `GET /operations/incidents` | ADMIN/RECEPTIONIST | T15 |
| EP-27 | RF-015 | `GET /admin/rooms/{id}/blocks` | ADMIN | T15 |
| EP-28 | RF-015 | `POST /admin/rooms/{id}/maintenance` | ADMIN | T15 |
| EP-29 | RF-015 | `POST /admin/incidents/{id}/resolve` | ADMIN | T15 |
| EP-30 | RF-015 | `POST /admin/maintenance/{id}/close` | ADMIN | T15 |
| EP-31 | RF-016 | `GET /public/availability` | Público | T10 |
| EP-32 | RF-016 | `GET /operations/availability` | ADMIN/RECEPTIONIST | T10 |
| EP-33 | RF-017 | `POST /reservations` | CUSTOMER propio | T10 |
| EP-34 | RF-018 | `POST /operations/reservations` | ADMIN/RECEPTIONIST | T10 |
| EP-35 | RF-021 | `GET /reservations` | ADMIN/RECEPTIONIST o CUSTOMER propio | T10 |
| EP-36 | RF-021 | `GET /reservations/{id}` | ADMIN/RECEPTIONIST o CUSTOMER propio | T10 |
| EP-37 | RF-022 | `POST /reservations/{id}/cancel` | ADMIN/RECEPTIONIST o CUSTOMER propio | T12 |
| EP-38 | RF-022 | `POST /operations/reservations/{id}/no-show` | ADMIN/RECEPTIONIST | T12 |
| EP-39 | RF-022 | `POST /admin/reservations/{id}/critical-cancellation` | ADMIN | T12 |
| EP-40 | RF-023 | `POST /operations/reservations/{id}/check-in` | ADMIN/RECEPTIONIST | T13 |
| EP-41 | RF-024 | `POST /operations/reservations/{id}/check-out` | ADMIN/RECEPTIONIST | T13 |
| EP-42 | RF-025 | `GET /admin/rates/base` | ADMIN | T08 |
| EP-43 | RF-025 | `PUT /admin/room-types/{id}/base-rate` | ADMIN | T08 |
| EP-44 | RF-026 | `GET /admin/rates/festive` | ADMIN | T08 |
| EP-45 | RF-026 | `POST /admin/rates/festive` | ADMIN | T08 |
| EP-46 | RF-026 | `PATCH /admin/rates/festive/{id}` | ADMIN | T08 |
| EP-47 | RF-027 | `GET /public/quote` | Público | T08 |
| EP-48 | RF-027 | `GET /operations/quote` | ADMIN/RECEPTIONIST | T08 |
| EP-49 | RF-019, RF-028 | `POST /reservations/{id}/payments` | ADMIN/RECEPTIONIST o CUSTOMER propio | T11 |
| EP-50 | RF-029 | `GET /reservations/{id}/payments` | ADMIN/RECEPTIONIST o CUSTOMER propio | T11 |
| EP-51 | RF-029 | `GET /reservations/{id}/payments/{paymentId}` | ADMIN/RECEPTIONIST o CUSTOMER propio | T11 |
| EP-52 | RF-031 | `GET /me/notifications` | Autenticado propio | T17 |
| EP-53 | RF-031 | `PUT /me/notifications/{id}/read` | Autenticado propio | T17 |
| EP-54 | RF-032 | `GET /admin/reports/occupancy` | ADMIN | T18 |
| EP-55 | RF-033 | `GET /admin/reports/revenue` | ADMIN | T18 |
| EP-56 | RF-034 | `GET /admin/reports/reservations` | ADMIN | T18 |
| EP-57 | RF-035 | `GET /admin/audit` | ADMIN | T18 |
| EP-58 | RF-036 | `GET /public/website` | Público | T07 |
| EP-59 | RF-037, RF-038, RF-039, RF-040 | `GET /admin/website` | ADMIN | T07, T32 |
| EP-60 | RF-037 | `PUT /admin/website/general` | ADMIN | T07 |
| EP-61 | RF-037 | `PUT /admin/website/cover` | ADMIN | T07 |
| EP-62 | RF-038 | `POST /admin/website/services` | ADMIN | T07 |
| EP-63 | RF-038 | `PATCH /admin/website/services/{id}` | ADMIN | T07 |
| EP-64 | RF-038 | `PUT /admin/website/contact` | ADMIN | T07 |
| EP-65 | RF-039 | `PUT /admin/website/policy-text` | ADMIN | T07 |
| EP-66 | RF-040 | `POST /admin/website/gallery` | ADMIN | T32 |
| EP-67 | RF-040 | `PATCH /admin/website/gallery/{id}` | ADMIN | T32 |
| EP-68 | RF-005 | `GET /auth/csrf` | Público | T05 |

## Escenarios transversales
| Prueba | Tareas de ejecución | Estado |
| --- | --- | --- |
| AT-X01 | T11/T24 | NO EJECUTADA |
| AT-X02 | T10/T24 | NO EJECUTADA |
| AT-X03 | T08/T10/T20/T24 | NO EJECUTADA |
| AT-X04 | T13/T24 | NO EJECUTADA |
| AT-X05 | T15/T24 | NO EJECUTADA |
| AT-X06 | T13/T24 | NO EJECUTADA |
| AT-X07 | T12/T24 | NO EJECUTADA |
| AT-X08 | T25/T28 | NO EJECUTADA |
| AT-X09 | T10/T26 | NO EJECUTADA |
| AT-X10 | T13/T24 | NO EJECUTADA |
| AT-X11 | T12/T24 | NO EJECUTADA |
| AT-X12 | T07/T26 | NO EJECUTADA |

RNF-01–15 y criterios 01–16: consultar [plan de pruebas](../11-plan-de-pruebas.md) y [checklist docente](../../CHECKLIST-DOCENTE.md). La cobertura de relaciones no garantiza conformidad funcional.
