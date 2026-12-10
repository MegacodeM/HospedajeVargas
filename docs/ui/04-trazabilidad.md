# UI-04 — Trazabilidad de pantallas
**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 08** · 10/12/2026 · **Estado:** diseño propuesto, no código ni pruebas ejecutadas.

Fuente: catálogo exacto [LLD-01](../lld/01-api-rest.md) y [LLD-05](../lld/05-trazabilidad-y-pendientes.md). 68 EP y 40 RF conservados; asociación documental, no implementación. En pantallas con acceso mixto aplicar el rol de cada endpoint, no la unión de roles. EP-05 en OPS-06 exclusivamente ADMIN; RECEPTIONIST tiene brecha UI-H01. EP-39 y EP-27–30 exclusivamente ADMIN. EP-25 para HOUSEKEEPING solo tarea propia activa. Todas las mutaciones requieren CSRF aun cuando EP-68 se liste como transversal y no se repita en cada fila.
## Matriz de endpoints (68)
| EP | RF original | Método / ruta bajo /api/v1 | Acceso original | Éxito | K | Pantallas |
|---|---|---|---|---|---|---|
| EP-01 | RF-001 | `POST /auth/register` | Anónimo | 201 | No | AUTH-02 |
| EP-02 | RF-002 | `POST /auth/login` | Anónimo | 200 | No | AUTH-01 |
| EP-03 | RF-002, RF-005 | `GET /auth/me` | Autenticado | 200 | No | AUTH-01, COM-01, CLI-05 |
| EP-04 | RF-003 | `POST /auth/logout` | Autenticado | 204 | No | COM-01 |
| EP-05 | RF-004 | `GET /admin/users` | ADMIN | 200 | No | ADM-02, OPS-06 |
| EP-06 | RF-004 | `POST /admin/users` | ADMIN | 201 | No | ADM-02 |
| EP-07 | RF-004 | `PATCH /admin/users/{id}` | ADMIN | 200 | No | ADM-02 |
| EP-08 | RF-006 | `PATCH /me/profile` | CUSTOMER propio | 200 | No | CLI-05 |
| EP-09 | RF-007 | `GET /admin/room-types` | ADMIN | 200 | No | ADM-03, ADM-04, ADM-05 |
| EP-10 | RF-007 | `POST /admin/room-types` | ADMIN | 201 | No | ADM-03 |
| EP-11 | RF-007 | `PATCH /admin/room-types/{id}` | ADMIN | 200 | No | ADM-03 |
| EP-12 | RF-008 | `GET /admin/rooms` | ADMIN | 200 | No | ADM-04 |
| EP-13 | RF-008 | `POST /admin/rooms` | ADMIN | 201 | No | ADM-04 |
| EP-14 | RF-008 | `PATCH /admin/rooms/{id}` | ADMIN | 200 | No | ADM-04 |
| EP-15 | RF-009 | `PUT /admin/rooms/{id}/photo` | ADMIN | 200 | No | ADM-04 |
| EP-16 | RF-009 | `PUT /admin/rooms/{id}/publication` | ADMIN | 200 | No | ADM-04 |
| EP-17 | RF-010 | `GET /public/rooms` | Público | 200 | No | PUB-01, PUB-02 |
| EP-18 | RF-010 | `GET /public/rooms/{id}` | Público | 200 | No | PUB-03 |
| EP-19 | RF-011 | `GET /operations/board` | ADMIN/RECEPTIONIST | 200 | No | ADM-01, OPS-01, OPS-02, OPS-05, OPS-07 |
| EP-20 | RF-012 | `GET /operations/cleaning-tasks` | ADMIN/RECEPTIONIST | 200 | No | OPS-06 |
| EP-21 | RF-012 | `PUT /operations/cleaning-tasks/{id}/assignee` | ADMIN/RECEPTIONIST | 200 | No | OPS-06 |
| EP-22 | RF-013 | `GET /housekeeping/tasks` | HOUSEKEEPING asignado | 200 | No | LIM-01, LIM-02, LIM-03 |
| EP-23 | RF-013 | `POST /housekeeping/tasks/{id}/start` | HOUSEKEEPING asignado | 200 | Sí | LIM-02 |
| EP-24 | RF-013 | `POST /housekeeping/tasks/{id}/complete` | HOUSEKEEPING asignado | 200 | Sí | LIM-02 |
| EP-25 | RF-014 | `POST /operations/rooms/{id}/incidents` | ADMIN/RECEPTIONIST o HOUSEKEEPING asignado | 201 | Sí | OPS-07, LIM-03 |
| EP-26 | RF-015 | `GET /operations/incidents` | ADMIN/RECEPTIONIST | 200 | No | OPS-07 |
| EP-27 | RF-015 | `GET /admin/rooms/{id}/blocks` | ADMIN | 200 | No | OPS-07 |
| EP-28 | RF-015 | `POST /admin/rooms/{id}/maintenance` | ADMIN | 201 | Sí | OPS-07 |
| EP-29 | RF-015 | `POST /admin/incidents/{id}/resolve` | ADMIN | 200 | Sí | OPS-07 |
| EP-30 | RF-015 | `POST /admin/maintenance/{id}/close` | ADMIN | 200 | Sí | OPS-07 |
| EP-31 | RF-016 | `GET /public/availability` | Público | 200 | No | PUB-01, PUB-02 |
| EP-32 | RF-016 | `GET /operations/availability` | ADMIN/RECEPTIONIST | 200 | No | OPS-01, OPS-03 |
| EP-33 | RF-017 | `POST /reservations` | CUSTOMER propio | 201 | Sí | CLI-01 |
| EP-34 | RF-018 | `POST /operations/reservations` | ADMIN/RECEPTIONIST | 201 | Sí | OPS-03 |
| EP-35 | RF-021 | `GET /reservations` | ADMIN/RECEPTIONIST o CUSTOMER propio | 200 | No | CLI-03, OPS-02 |
| EP-36 | RF-021 | `GET /reservations/{id}` | ADMIN/RECEPTIONIST o CUSTOMER propio | 200 | No | CLI-02, CLI-04, OPS-02, OPS-04, OPS-05 |
| EP-37 | RF-022 | `POST /reservations/{id}/cancel` | ADMIN/RECEPTIONIST o CUSTOMER propio | 200 | Sí | CLI-04, OPS-04 |
| EP-38 | RF-022 | `POST /operations/reservations/{id}/no-show` | ADMIN/RECEPTIONIST | 200 | Sí | OPS-04 |
| EP-39 | RF-022 | `POST /admin/reservations/{id}/critical-cancellation` | ADMIN | 200 | Sí | OPS-04 |
| EP-40 | RF-023 | `POST /operations/reservations/{id}/check-in` | ADMIN/RECEPTIONIST | 200 | Sí | OPS-05 |
| EP-41 | RF-024 | `POST /operations/reservations/{id}/check-out` | ADMIN/RECEPTIONIST | 200 | Sí | OPS-05 |
| EP-42 | RF-025 | `GET /admin/rates/base` | ADMIN | 200 | No | ADM-05 |
| EP-43 | RF-025 | `PUT /admin/room-types/{id}/base-rate` | ADMIN | 200 | No | ADM-05 |
| EP-44 | RF-026 | `GET /admin/rates/festive` | ADMIN | 200 | No | ADM-05 |
| EP-45 | RF-026 | `POST /admin/rates/festive` | ADMIN | 201 | No | ADM-05 |
| EP-46 | RF-026 | `PATCH /admin/rates/festive/{id}` | ADMIN | 200 | No | ADM-05 |
| EP-47 | RF-027 | `GET /public/quote` | Público | 200 | No | PUB-02, PUB-03, CLI-01 |
| EP-48 | RF-027 | `GET /operations/quote` | ADMIN/RECEPTIONIST | 200 | No | OPS-03 |
| EP-49 | RF-019, RF-028 | `POST /reservations/{id}/payments` | ADMIN/RECEPTIONIST o CUSTOMER propio | 201 | Sí | CLI-02, OPS-04 |
| EP-50 | RF-029 | `GET /reservations/{id}/payments` | ADMIN/RECEPTIONIST o CUSTOMER propio | 200 | No | CLI-02, CLI-04, OPS-04 |
| EP-51 | RF-029 | `GET /reservations/{id}/payments/{paymentId}` | ADMIN/RECEPTIONIST o CUSTOMER propio | 200 | No | CLI-04, OPS-04 |
| EP-52 | RF-031 | `GET /me/notifications` | Autenticado propio | 200 | No | COM-02 |
| EP-53 | RF-031 | `PUT /me/notifications/{id}/read` | Autenticado propio | 200 | No | COM-02 |
| EP-54 | RF-032 | `GET /admin/reports/occupancy` | ADMIN | 200 | No | ADM-01, ADM-06 |
| EP-55 | RF-033 | `GET /admin/reports/revenue` | ADMIN | 200 | No | ADM-01, ADM-06 |
| EP-56 | RF-034 | `GET /admin/reports/reservations` | ADMIN | 200 | No | ADM-01, ADM-06 |
| EP-57 | RF-035 | `GET /admin/audit` | ADMIN | 200 | No | ADM-06 |
| EP-58 | RF-036 | `GET /public/website` | Público | 200 | No | PUB-01, PUB-03, PUB-04, CLI-01, ADM-07, OPS-03 |
| EP-59 | RF-037, RF-038, RF-039, RF-040 | `GET /admin/website` | ADMIN | 200 | No | ADM-07, ADM-08, ADM-09 |
| EP-60 | RF-037 | `PUT /admin/website/general` | ADMIN | 200 | No | ADM-07 |
| EP-61 | RF-037 | `PUT /admin/website/cover` | ADMIN | 200 | No | ADM-07 |
| EP-62 | RF-038 | `POST /admin/website/services` | ADMIN | 201 | No | ADM-08 |
| EP-63 | RF-038 | `PATCH /admin/website/services/{id}` | ADMIN | 200 | No | ADM-08 |
| EP-64 | RF-038 | `PUT /admin/website/contact` | ADMIN | 200 | No | ADM-08 |
| EP-65 | RF-039 | `PUT /admin/website/policy-text` | ADMIN | 200 | No | ADM-08 |
| EP-66 | RF-040 | `POST /admin/website/gallery` | ADMIN | 201 | No | ADM-09 |
| EP-67 | RF-040 | `PATCH /admin/website/gallery/{id}` | ADMIN | 200 | No | ADM-09 |
| EP-68 | RF-005 | `GET /auth/csrf` | Público | 200 | No | AUTH-01, AUTH-02, COM-01 |

## Matriz funcional (40)
Se mantienen asociaciones de RN, RNF, CU, HU, AT de LLD; RF-019 confirma vía EP-49; RF-020/030 no tienen ruta HTTP, se observan sus efectos. RF-035 escribe auditoría internamente y lee EP-57.
| RF/prioridad | CU/HU | RN | RNF | Prueba original | EP o proceso | Pantallas/observación |
|---|---|---|---|---|---|---|
| RF-001 / P0 | CU-001 / HU-02 | RN-001, RN-002, RN-020 | RNF-01, RNF-02 | AT-RF-001 (I/E) | EP-01 | AUTH-02 |
| RF-002 / P0 | CU-002 / HU-02 | RN-001, RN-002 | RNF-01, RNF-02 | AT-RF-002 (I/E) | EP-02, EP-03 | AUTH-01, CLI-05, COM-01 |
| RF-003 / P0 | CU-003 / HU-02 | RN-002 | RNF-01 | AT-RF-003 (I/E) | EP-04 | COM-01 |
| RF-004 / P0 | CU-004 / HU-03 | RN-001, RN-002, RN-020 | RNF-01, RNF-02, RNF-15 | AT-RF-004 (I) | EP-05, EP-06, EP-07 | ADM-02, OPS-06 |
| RF-005 / P0 | CU-005 / HU-03 | RN-001, RN-011, RN-020 | RNF-01, RNF-02, RNF-11 | AT-RF-005 (I/E) | EP-03, EP-68, Políticas LLD-03 en toda ruta | AUTH-01, AUTH-02, CLI-05, COM-01 |
| RF-006 / P1 | CU-006 / HU-04 | RN-002, RN-011, RN-020 | RNF-01, RNF-02 | AT-RF-006 (I) | EP-08 | CLI-05 |
| RF-007 / P0 | CU-007 / HU-05 | RN-004, RN-020 | RNF-01, RNF-03 | AT-RF-007 (I) | EP-09, EP-10, EP-11 | ADM-03, ADM-04, ADM-05 |
| RF-008 / P0 | CU-008 / HU-05 | RN-004, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | AT-RF-008 (I) | EP-12, EP-13, EP-14 | ADM-04 |
| RF-009 / P0 | CU-009 / HU-06 | RN-004, RN-019, RN-020 | RNF-02, RNF-08, RNF-10 | AT-RF-009 (I/E) | EP-15, EP-16 | ADM-04 |
| RF-010 / P0 | CU-010 / HU-01 | RN-004, RN-005, RN-019 | RNF-08, RNF-09, RNF-10 | AT-RF-010 (I/E) | EP-17, EP-18 | PUB-01, PUB-02, PUB-03 |
| RF-011 / P0 | CU-011 / HU-13 | RN-012, RN-014, RN-015, RN-016 | RNF-01, RNF-03, RNF-09 | AT-RF-011 (I/E) | EP-19 | ADM-01, OPS-01, OPS-02, OPS-05, OPS-07 |
| RF-012 / P0 | CU-012 / HU-14 | RN-013, RN-014, RN-020 | RNF-01, RNF-03 | AT-RF-012 (I) | EP-20, EP-21 | OPS-06 |
| RF-013 / P0 | CU-013 / HU-15 | RN-011, RN-014, RN-016 | RNF-01, RNF-03, RNF-09 | AT-RF-013 (I/E) | EP-22, EP-23, EP-24 | LIM-01, LIM-02, LIM-03 |
| RF-014 / P0 | CU-014 / HU-16 | RN-011, RN-015, RN-016, RN-020 | RNF-01, RNF-03, RNF-15 | AT-RF-014 (I/E) | EP-25 | LIM-03, OPS-07 |
| RF-015 / P0 | CU-015 / HU-16 | RN-015, RN-016, RN-020 | RNF-01, RNF-03 | AT-RF-015 (I) | EP-26, EP-27, EP-28, EP-29, EP-30 | OPS-07 |
| RF-016 / P0 | CU-016 / HU-01 | RN-003, RN-004, RN-005, RN-006, RN-015, RN-016 | RNF-03, RNF-04, RNF-05, RNF-07, RNF-10 | AT-RF-016 (I/E/K) | EP-31, EP-32 | OPS-01, OPS-03, PUB-01, PUB-02 |
| RF-017 / P0 | CU-017 / HU-07 | RN-003, RN-004, RN-005, RN-006, RN-007, RN-011, RN-020 | RNF-01, RNF-03, RNF-04 | AT-RF-017 (I/E) | EP-33 | CLI-01 |
| RF-018 / P0 | CU-018 / HU-08 | RN-003, RN-004, RN-005, RN-006, RN-007, RN-010, RN-020 | RNF-01, RNF-02, RNF-03 | AT-RF-018 (I/E) | EP-34 | OPS-03 |
| RF-019 / P0 | CU-019 / HU-09 | RN-006, RN-007, RN-008, RN-017 | RNF-03, RNF-12 | AT-RF-019 (I/E) | EP-49, TX-02 confirmación interna | CLI-02, OPS-04 |
| RF-020 / P0 | CU-020 / HU-10 | RN-006, RN-007, RN-008 | RNF-03, RNF-06, RNF-12 | AT-RF-020 (I) | TX-02 ExpiryJob (interno) | CLI-02/03/04, OPS-04: releer EXPIRADA (interno) |
| RF-021 / P0 | CU-021 / HU-11 | RN-001, RN-010, RN-011, RN-020 | RNF-01, RNF-02, RNF-09 | AT-RF-021 (I/E) | EP-35, EP-36 | CLI-02, CLI-03, CLI-04, OPS-02, OPS-04, OPS-05 |
| RF-022 / P0 | CU-022 / HU-11 | RN-008, RN-009, RN-011, RN-020 | RNF-01, RNF-03 | AT-RF-022 (I/E) | EP-37, EP-38, EP-39 | CLI-04, OPS-04 |
| RF-023 / P0 | CU-023 / HU-13 | RN-003, RN-012, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | AT-RF-023 (I/E) | EP-40 | OPS-05 |
| RF-024 / P0 | CU-024 / HU-14 | RN-013, RN-014, RN-016, RN-017, RN-020 | RNF-03, RNF-12 | AT-RF-024 (I/E) | EP-41 | OPS-05 |
| RF-025 / P0 | CU-025 / HU-12 | RN-005, RN-020 | RNF-01, RNF-03 | AT-RF-025 (U/I) | EP-42, EP-43 | ADM-05 |
| RF-026 / P0 | CU-026 / HU-12 | RN-003, RN-005, RN-020 | RNF-01, RNF-03 | AT-RF-026 (U/I) | EP-44, EP-45, EP-46 | ADM-05 |
| RF-027 / P0 | CU-027 / HU-01 | RN-003, RN-004, RN-005 | RNF-03, RNF-04 | AT-RF-027 (U/I) | EP-47, EP-48 | CLI-01, OPS-03, PUB-02, PUB-03 |
| RF-028 / P0 | CU-028 / HU-09 | RN-007, RN-008, RN-011, RN-020 | RNF-01, RNF-02, RNF-03 | AT-RF-028 (I/E) | EP-49 | CLI-02, OPS-04 |
| RF-029 / P0 | CU-029 / HU-09 | RN-008, RN-011, RN-018 | RNF-01, RNF-02, RNF-09 | AT-RF-029 (I/E) | EP-50, EP-51 | CLI-02, CLI-04, OPS-04 |
| RF-030 / P0 | CU-030 / HU-17 | RN-013, RN-014, RN-015, RN-017 | RNF-03, RNF-12, RNF-15 | AT-RF-030 (I) | LLD-04 §6 OutboxRelay (interno) | COM-02: aviso generado después de commit (interno) |
| RF-031 / P0 | CU-031 / HU-17 | RN-011, RN-017 | RNF-01, RNF-02, RNF-09 | AT-RF-031 (I/E) | EP-52, EP-53 | COM-02 |
| RF-032 / P0 | CU-032 / HU-18 | RN-016, RN-018, RN-020 | RNF-01, RNF-07, RNF-12 | AT-RF-032 (U/I) | EP-54 | ADM-01, ADM-06 |
| RF-033 / P0 | CU-033 / HU-18 | RN-008, RN-018, RN-020 | RNF-01, RNF-07 | AT-RF-033 (U/I) | EP-55 | ADM-01, ADM-06 |
| RF-034 / P0 | CU-034 / HU-18 | RN-010, RN-018 | RNF-01, RNF-07 | AT-RF-034 (I) | EP-56 | ADM-01, ADM-06 |
| RF-035 / P0 | CU-035 / HU-18 | RN-001, RN-020 | RNF-01, RNF-02, RNF-15 | AT-RF-035 (I) | EP-57, AppendAudit interno + GET | ADM-06 |
| RF-036 / P0 | CU-036 / HU-01 | RN-019 | RNF-08, RNF-09, RNF-10 | AT-RF-036 (I/E) | EP-58 | ADM-07, CLI-01, OPS-03, PUB-01, PUB-03, PUB-04 |
| RF-037 / P0 | CU-037 / HU-19 | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | AT-RF-037 (I/E) | EP-59, EP-60, EP-61 | ADM-07, ADM-08, ADM-09 |
| RF-038 / P0 | CU-038 / HU-19 | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | AT-RF-038 (I/E) | EP-59, EP-62, EP-63, EP-64 | ADM-07, ADM-08, ADM-09 |
| RF-039 / P0 | CU-039 / HU-19 | RN-003, RN-007, RN-009, RN-019, RN-020 | RNF-01, RNF-10 | AT-RF-039 (I) | EP-59, EP-65 | ADM-07, ADM-08, ADM-09 |
| RF-040 / P1 | CU-040 / HU-20 | RN-019, RN-020 | RNF-01, RNF-02, RNF-08, RNF-10 | AT-RF-040 (I/E) | EP-59, EP-66, EP-67 | ADM-07, ADM-08, ADM-09 |

## Cobertura RNF (15)
| RNF | Evidencia propuesta de UX o dependiente |
|---|---|
| RNF-01 | COM/AUTH y guardas; probar permisos, CSRF y sesión dos réplicas |
| RNF-02 | sin PII en URLs/logs/storage; fotos autorizadas y demo |
| RNF-03 | CLI/OPS reconsultar conflictos, prueba PostgreSQL real obligatoria |
| RNF-04 | PUB-02, OPS-01, medir p95 backend con carga acordada |
| RNF-05 | scripts k6 posteriores; no inferir capacidad por maqueta |
| RNF-06 | sesión y datos coherentes en 2 réplicas; no dependencia local |
| RNF-07 | paginación 1–50; consultas BD e índices verificados F07 |
| RNF-08 | lazy rutas, imágenes, build y CDN; metas UI-01 |
| RNF-09 | 360/768/1440, contraste, teclado, 0 críticos automatizados |
| RNF-10 | publicación, relectura vigente, búsqueda no cacheada, fallback |
| RNF-11 | organización feature/layer, grafo backend y OpenAPI posterior |
| RNF-12 | 38 P0, pruebas AT-RF, seis E2E mínimos, cobertura crítica objetivo |
| RNF-13 | restauración DB/media/claves y verificación portal posterior |
| RNF-14 | CI/CD, HTTPS, DNS/CDN; no existe despliegue en esta fase |
| RNF-15 | traceId, asOf, auditoría, métricas reales; no secretos |

## Cobertura inversa RN (20)
| RN | Pantallas / restricción UX |
|---|---|
| RN-001 | COM-01, AUTH, menú y autorización por rol |
| RN-002 | AUTH-01/02, ADM-02, COM-01: sesión/último ADMIN |
| RN-003 | PUB-02/03, CLI-01, OPS-03/05: fechas Lima y rango |
| RN-004 | ADM-03/04, PUB-02: capacidad/publicación |
| RN-005 | ADM-05, CLI-01/02, OPS-03/04: precio congelado |
| RN-006 | CLI-01, OPS-03: K, 409, revalidación BD |
| RN-007 | CLI-02/04, OPS-04: expiración y reloj servidor |
| RN-008 | CLI-02/04, OPS-04: pago/reversión demo |
| RN-009 | CLI-04, OPS-04: cancelación/no-show/excepción ADMIN |
| RN-010 | CLI-01, OPS-03: contacto y canal |
| RN-011 | COM-02, CLI-03/04, LIM-01/02/03: propio/asignado |
| RN-012 | OPS-05: identidad física y cuarto preparado |
| RN-013 | OPS-05/06: salida atómica, tarea única |
| RN-014 | OPS-06, LIM-01/02: asignación y ejecución |
| RN-015 | OPS-07, LIM-03: incidencia y bloqueo |
| RN-016 | OPS-01/05, PUB-02: dimensiones independientes |
| RN-017 | COM-02: avisos propios persistentes |
| RN-018 | ADM-01/06: reportes de noches, ingresos simulados |
| RN-019 | PUB-01/04, ADM-04/07/08/09: contenido autorizado |
| RN-020 | ADM-06 y mutaciones: auditoría, historial no editable |

## Escenarios transversales (12)
| AT | Vista / evidencia a probar |
|---|---|
| AT-X01 | CLI-02: expiración y pago concurrentes |
| AT-X02 | PUB-02/CLI-01: fechas contiguas |
| AT-X03 | CLI-01: nuevo consentimiento ante precio cambiado |
| AT-X04 | OPS-05: check-in único y marca original |
| AT-X05 | OPS-07/CLI-01: incidencia y reserva concurrentes |
| AT-X06 | OPS-05/06: rollback y tarea única |
| AT-X07 | CLI-04/OPS-04: cancelación/pago/reversión única |
| AT-X08 | PUB-02: Redis caído/obsoleto no confirma |
| AT-X09 | CLI-03/04: expiración sin tráfico |
| AT-X10 | OPS-05: salida anticipada sin cambio precio |
| AT-X11 | OPS-04: no-show con política |
| AT-X12 | ADM-04/07: upload durable, fallo conserva referencia |

## Rúbrica docente (16)
| N° | Criterio | Aporte F08 / evidencia pendiente |
|---|---|---|
|1| Identificación del problema y requerimientos | 40 RF trazados; validación caso pendiente |
|2| Análisis y diseño | fichas, navegación y wireframes; modelos F04/F07 |
|3| Arquitectura bajo/alto nivel | componentes React y REST; HLD/LLD previos |
|4| SDD | especificación UX, F09 spec/plan/tasks pendientes |
|5| Pruebas unitarias e integración | formularios/contratos y pruebas backend pendientes |
|6| End to End | recorridos, estados negativos y Playwright pendiente |
|7| Interfaz y UX | sistema de diseño, 32 fichas, referencias, pruebas accesibles pendientes |
|8| Escalabilidad frontend/backend | lazy, imágenes y CDN; medición posterior |
|9| Escalabilidad BD | paginación; índices y EXPLAIN F07 pendientes |
|10| Dominio DNS CDN | mismo origen; infraestructura pendiente |
|11| Caché | relectura pública, sin cachear disponibilidad; prueba posterior |
|12| CI/CD | build frontend y pruebas por pipeline, aún no ejecutado |
|13| k6 | búsquedas y flujos API, métricas reales pendientes |
|14| Código fuente y BD en GitHub | organización propuesta; no código ni migraciones |
|15| Informe final | diseño y futuras capturas reales, no confundir con maquetas |
|16| Presentación y dominio | guion de demo y recorridos; sustentación posterior |
