# BD-06 — Matriz de trazabilidad de datos

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 07** · **Estado:** propuesta documental para aprobación. No hay migraciones ejecutadas, base creada ni resultados de pruebas.

## 1. Trazabilidad funcional (40 RF)
Conserva las referencias CU/HU/RN/RNF/ADR/AT y EP de LLD-05. Cada fila añade persistencia y mecanismo principal. Los detalles de campos están en BD-02; K = identity.idempotency_records; audit = reporting.audit_entries; history = reservations.reservation_history si se trata de reserva; outbox = par events/deliveries del productor. Los nombres abreviados en esta columna se resuelven por contexto de módulo. Las pruebas son referencias existentes, no ejecuciones.

| RF / prioridad | CU / HU | Módulo | RN de origen | RNF de origen | ADR | Aceptación original | LLD / EP | Diseño BD |
|---|---|---|---|---|---|---|---|---|
| RF-001 / P0 | CU-001 / HU-02 | Identity | RN-001, RN-002, RN-020 | RNF-01, RNF-02 | ADR-002, ADR-006 | AT-RF-001 (I/E) | EP-01 | identity.users, roles, user_roles; admin_guard; audit_entries |
| RF-002 / P0 | CU-002 / HU-02 | Identity | RN-001, RN-002 | RNF-01, RNF-02 | ADR-002, ADR-006 | AT-RF-002 (I/E) | EP-02, EP-03 | identity.users, user_roles, login_throttles, sessions |
| RF-003 / P0 | CU-003 / HU-02 | Identity | RN-002 | RNF-01 | ADR-002, ADR-006 | AT-RF-003 (I/E) | EP-04 | identity.sessions (revoked_at) |
| RF-004 / P0 | CU-004 / HU-03 | Identity | RN-001, RN-002, RN-020 | RNF-01, RNF-02, RNF-15 | ADR-002, ADR-006 | AT-RF-004 (I) | EP-05, EP-06, EP-07 | identity.admin_guard, users, user_roles, sessions; rooms.cleaning_tasks; audit_entries |
| RF-005 / P0 | CU-005 / HU-03 | Identity | RN-001, RN-011, RN-020 | RNF-01, RNF-02, RNF-11 | ADR-002, ADR-006 | AT-RF-005 (I/E) | EP-03, EP-68, Políticas LLD-03 en toda ruta | identity.sessions, users, user_roles; ownership in reservations/cleaning_tasks/notifications |
| RF-006 / P1 | CU-006 / HU-04 | Identity | RN-002, RN-011, RN-020 | RNF-01, RNF-02 | ADR-002, ADR-006 | AT-RF-006 (I) | EP-08 | identity.users (name,phone_number,version) |
| RF-007 / P0 | CU-007 / HU-05 | Rooms | RN-004, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-007 (I) | EP-09, EP-10, EP-11 | rooms.room_types, inventory_history; billing.base_rates; audit_entries |
| RF-008 / P0 | CU-008 / HU-05 | Rooms | RN-004, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-008 (I) | EP-12, EP-13, EP-14 | rooms.rooms, room_types, inventory_history, room_blocks; reservations.stays/allocations; audit_entries |
| RF-009 / P0 | CU-009 / HU-06 | Rooms | RN-004, RN-019, RN-020 | RNF-02, RNF-08, RNF-10 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-009 (I/E) | EP-15, EP-16 | rooms.rooms, room_photos, projection_versions, outbox; audit_entries |
| RF-010 / P0 | CU-010 / HU-01 | Rooms | RN-004, RN-005, RN-019 | RNF-08, RNF-09, RNF-10 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-010 (I/E) | EP-17, EP-18 | rooms.rooms, room_types, room_photos; billing.base_rates, projection_versions |
| RF-011 / P0 | CU-011 / HU-13 | Rooms | RN-012, RN-014, RN-015, RN-016 | RNF-01, RNF-03, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-011 (I/E) | EP-19 | rooms.rooms, cleaning_tasks, room_blocks; reservations.stays/reservations |
| RF-012 / P0 | CU-012 / HU-14 | Rooms | RN-013, RN-014, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-012 (I) | EP-20, EP-21 | rooms.cleaning_tasks; identity.users/user_roles; rooms.outbox |
| RF-013 / P0 | CU-013 / HU-15 | Rooms | RN-011, RN-014, RN-016 | RNF-01, RNF-03, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-013 (I/E) | EP-22, EP-23, EP-24 | rooms.cleaning_tasks, rooms; K and history/audit |
| RF-014 / P0 | CU-014 / HU-16 | Rooms | RN-011, RN-015, RN-016, RN-020 | RNF-01, RNF-03, RNF-15 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-014 (I/E) | EP-25 | rooms.room_incidents, room_blocks, cleaning_tasks; outbox, K |
| RF-015 / P0 | CU-015 / HU-16 | Rooms | RN-015, RN-016, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-015 (I) | EP-26, EP-27, EP-28, EP-29, EP-30 | rooms.room_blocks, room_incidents, inventory_history; allocations; K |
| RF-016 / P0 | CU-016 / HU-01 | Reservations | RN-003, RN-004, RN-005, RN-006, RN-015, RN-016 | RNF-03, RNF-04, RNF-05, RNF-07, RNF-10 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-016 (I/E/K) | EP-31, EP-32 | rooms.rooms/blocks/types; reservations.room_allocations/reservations/stays; billing rates; policy versions |
| RF-017 / P0 | CU-017 / HU-07 | Reservations | RN-003, RN-004, RN-005, RN-006, RN-007, RN-011, RN-020 | RNF-01, RNF-03, RNF-04 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-017 (I/E) | EP-33 | reservations.reservations, room_allocations, guest_contacts, price_nights, history; K |
| RF-018 / P0 | CU-018 / HU-08 | Reservations | RN-003, RN-004, RN-005, RN-006, RN-007, RN-010, RN-020 | RNF-01, RNF-02, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-018 (I/E) | EP-34 | same as RF-017; channel/owner/registered_by/contact |
| RF-019 / P0 | CU-019 / HU-09 | Reservations | RN-006, RN-007, RN-008, RN-017 | RNF-03, RNF-12 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-019 (I/E) | EP-49, TX-02 confirmación interna | billing.payment_attempts; reservations.reservations/allocations/history; outbox and K |
| RF-020 / P0 | CU-020 / HU-10 | Reservations | RN-006, RN-007, RN-008 | RNF-03, RNF-06, RNF-12 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-020 (I) | TX-02 ExpiryJob (interno) | reservations.reservations (expires_at), allocations, history, outbox |
| RF-021 / P0 | CU-021 / HU-11 | Reservations | RN-001, RN-010, RN-011, RN-020 | RNF-01, RNF-02, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-021 (I/E) | EP-35, EP-36 | reservations.reservations, guest_contacts, price_nights, stays; authorized read |
| RF-022 / P0 | CU-022 / HU-11 | Reservations | RN-008, RN-009, RN-011, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-022 (I/E) | EP-37, EP-38, EP-39 | reservations.reservations/allocations/history; billing.payment_reversals; outbox/K |
| RF-023 / P0 | CU-023 / HU-13 | Reservations | RN-003, RN-012, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-023 (I/E) | EP-40 | reservations.stays/reservations/allocations/history; rooms.rooms/blocks; K |
| RF-024 / P0 | CU-024 / HU-14 | Reservations | RN-013, RN-014, RN-016, RN-017, RN-020 | RNF-03, RNF-12 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-024 (I/E) | EP-41 | reservations.stays/reservations/allocations; rooms.rooms/cleaning_tasks; history/outbox/K |
| RF-025 / P0 | CU-025 / HU-12 | Billing | RN-005, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-025 (U/I) | EP-42, EP-43 | billing.base_rates, projection_versions, outbox |
| RF-026 / P0 | CU-026 / HU-12 | Billing | RN-003, RN-005, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-026 (U/I) | EP-44, EP-45, EP-46 | billing.festive_rates (series_id/version, EXCLUDE), projection_versions, outbox |
| RF-027 / P0 | CU-027 / HU-01 | Billing | RN-003, RN-004, RN-005 | RNF-03, RNF-04 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-027 (U/I) | EP-47, EP-48 | billing.base_rates/festive_rates; Rooms/Reservations/Website facts; Quote not table |
| RF-028 / P0 | CU-028 / HU-09 | Billing | RN-007, RN-008, RN-011, RN-020 | RNF-01, RNF-02, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-028 (I/E) | EP-49 | billing.payment_attempts, reversals; frozen total; K |
| RF-029 / P0 | CU-029 / HU-09 | Billing | RN-008, RN-011, RN-018 | RNF-01, RNF-02, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-029 (I/E) | EP-50, EP-51 | billing.payment_attempts/reversals; owner check via reservations |
| RF-030 / P0 | CU-030 / HU-17 | Notifications | RN-013, RN-014, RN-015, RN-017 | RNF-03, RNF-12, RNF-15 | ADR-002, ADR-005, ADR-006 | AT-RF-030 (I) | LLD-04 §6 OutboxRelay (interno) | producer outbox_events/deliveries; notifications.notifications/consumed_events |
| RF-031 / P0 | CU-031 / HU-17 | Notifications | RN-011, RN-017 | RNF-01, RNF-02, RNF-09 | ADR-002, ADR-005, ADR-006 | AT-RF-031 (I/E) | EP-52, EP-53 | notifications.notifications recipient_id/read_at |
| RF-032 / P0 | CU-032 / HU-18 | Reporting | RN-016, RN-018, RN-020 | RNF-01, RNF-07, RNF-12 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | AT-RF-032 (U/I) | EP-54 | rooms.inventory_history/room_blocks; reservations.stays; calculated report |
| RF-033 / P0 | CU-033 / HU-18 | Reporting | RN-008, RN-018, RN-020 | RNF-01, RNF-07 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | AT-RF-033 (U/I) | EP-55 | billing.payment_attempts/reversals recorded_at; calculated report |
| RF-034 / P0 | CU-034 / HU-18 | Reporting | RN-010, RN-018 | RNF-01, RNF-07 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | AT-RF-034 (I) | EP-56 | reservations.reservations created_at/status/channel; calculated report |
| RF-035 / P0 | CU-035 / HU-18 | Reporting | RN-001, RN-020 | RNF-01, RNF-02, RNF-15 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | AT-RF-035 (I) | EP-57, AppendAudit interno + GET | reporting.audit_entries append-only |
| RF-036 / P0 | CU-036 / HU-01 | Website | RN-019 | RNF-08, RNF-09, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-036 (I/E) | EP-58 | website.site_settings/services/contact_info/policies/policy_texts/media; projection_versions |
| RF-037 / P0 | CU-037 / HU-19 | Website | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-037 (I/E) | EP-59, EP-60, EP-61 | website.site_settings/media; projection_versions, outbox, audit |
| RF-038 / P0 | CU-038 / HU-19 | Website | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-038 (I/E) | EP-59, EP-62, EP-63, EP-64 | website.services/contact_info; projection_versions, outbox, audit |
| RF-039 / P0 | CU-039 / HU-19 | Website | RN-003, RN-007, RN-009, RN-019, RN-020 | RNF-01, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-039 (I) | EP-59, EP-65 | website.policies/policy_texts immutable revisions; reservations policy FK |
| RF-040 / P1 | CU-040 / HU-20 | Website | RN-019, RN-020 | RNF-01, RNF-02, RNF-08, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-040 (I/E) | EP-59, EP-66, EP-67 | website.gallery_items/media/projection_versions (P1) |

## 2. RNF (15) y mecanismos / evidencia
| RNF | Cobertura F07 | Verificación futura |
|---|---|---|
| RNF-01 | Sesiones y roles, owner/assignee/recipient; seguridad BD-03/05 | AT-NF-01, pruebas negativas y 2 réplicas |
| RNF-02 | Datos sintéticos, acceso restringido, hashes/secretos, media | AT-NF-02, escaneo repo/logs |
| RNF-03 | C-01–09, UoW/locks, EXCLUDE, índices únicos parciales | AT-NF-03, 10x2 y 1x20, cero solapes/ocupación doble/duplicados |
| RNF-04 | Q1/Q2, índices y paginación | AT-NF-04 p95 <2s bajo carga objetivo |
| RNF-05 | Dataset PERF y presupuesto de conexiones | AT-NF-05, 100 VU, <1% error inesperado |
| RNF-06 | DB común, sesión y K persistentes, relay multi réplica | AT-NF-06 continuidad y alternancia |
| RNF-07 | BD-04, 3 consultas, 5 ejecuciones y comparación | AT-NF-07 EXPLAIN ANALYZE BUFFERS |
| RNF-08 | Media versionada, metadatos raster, CDN estático | AT-NF-08; frontend posterior |
| RNF-09 | Tipos y campos compatibles con DTO, estados separados, errores | AT-NF-09; UI posterior, no certifica accesibilidad |
| RNF-10 | projection_versions, outbox invalidación, Redis no autoridad | AT-NF-10 miss/hit, caída, carrera |
| RNF-11 | 7 schemas dueños, FK físicas sin dependencia C# prohibida | AT-NF-11 arquitectura y migrations |
| RNF-12 | Fixtures y checks postcommit, trazabilidad | AT-NF-12 38 P0, E2E y cobertura |
| RNF-13 | Runbook backup/restore DB/media/claves | AT-NF-13 RPO<=24h, RTO<=60min objetivos |
| RNF-14 | Orden M00–09, migrador y seeds, CI/CD | AT-NF-14 instalación limpia, despliegue real pendiente |
| RNF-15 | audit, correlación, métricas de pool/outbox/expiry | AT-NF-15 logs y evidencias sanitizados |

## 3. Reglas de negocio (20)
| RN | Mecanismo físico / transacción |
|---|---|
| RN-001 | roles/user_roles, FK y autorización backend |
| RN-002 | email único, admin_guard, sessions/throttle, version y revocación |
| RN-003 | daterange finito, fechas locales, instantes UTC, C-01 |
| RN-004 | tipo/cuarto, número único, publicación, elegibilidad bajo locks |
| RN-005 | tarifas versionadas, EXCLUDE, price_nights y total congelado |
| RN-006 | allocation C-03, bloqueo cuarto, K |
| RN-007 | expires_at persistente, expiry y reloj post-lock |
| RN-008 | único aprobado/reversión, FK monto/moneda, UoW con reserva |
| RN-009 | política inmutable, historia y no-show como motivo, TX-03 |
| RN-010 | canal/owner/registered_by y contacto mínimo por reserva |
| RN-011 | propiedad y asignación, sesión, autorización, no solo FK |
| RN-012 | stay abierto único, cuarto preparado, hora efectiva, TX-04 |
| RN-013 | checkout y tarea por estancia atómicos, historia |
| RN-014 | cleaning_tasks C-07 y cuentas elegibles, locks |
| RN-015 | incidentes/bloqueos separados, C-08, historia y lock común |
| RN-016 | occupancy/cleaning y operability derivada; H-02 pendiente |
| RN-017 | outbox persistente por consumidor y dedupe |
| RN-018 | hechos históricos y fórmulas Q3, H-04 pendiente |
| RN-019 | media durable, política/texto inmutables, versiones caché |
| RN-020 | audit append-only, history, reservas/pagos versionados, datos ficticios |

## 4. Escenarios transversales (12, de 52 AT originales)
| ID | Soporte F07 |
|---|---|
| AT-X01 | TX-02 reloj post-lock, SEED-03 |
| AT-X02 | GiST [), SEED-02 |
| AT-X03 | precio/version/política y nueva aceptación, SEED-05 |
| AT-X04 | C-04 stay activo y K, TX-04 |
| AT-X05 | lock común cuarto, crítica no cancela, SEED-12 |
| AT-X06 | TX-04 rollback, SEED-06 |
| AT-X07 | C-06 reversión/pago y TX-03 |
| AT-X08 | versiones Redis, reserva DB, SEED-14 |
| AT-X09 | expiry persistente sin tráfico, outbox |
| AT-X10 | salida anticipada, liberar y conservar precio |
| AT-X11 | no-show después del día de llegada, motivo e historia |
| AT-X12 | media durable antes commit y backup coordinado |

## 5. Rúbrica del docente (16)
| Criterio | Diseño disponible en F07 / evidencia posterior |
|---|---|
| 1 Identificación y requerimientos | RF/RN/RNF trazados; problema y validación campo F01 |
| 2 Análisis y diseño | ER conceptual/lógico/físico, diccionario, normalización |
| 3 HLD y LLD | correspondencia 7 schemas, contratos, FK y UoW |
| 4 SDD | datos y reglas verificables para specs; F09 pendiente |
| 5 Unitarias/integración | Testcontainers y fixtures; ejecutar luego |
| 6 E2E | invariantes reserva-pago-checkout-limpieza; Playwright posterior |
| 7 UI/UX | persistencia estados y contenido; F08 pendiente |
| 8 Escalabilidad frontend/backend | DB común, pool, sesión/outbox; demostrar 2 réplicas |
| 9 Escalabilidad DB | GiST, índices y EXPLAIN; mediciones pendientes |
| 10 DNS/CDN | media estática y DB privada; infraestructura pendiente |
| 11 Caché | versiones y outbox; Redis pruebas pendientes |
| 12 CI/CD | migración única y backup previo; pipeline pendiente |
| 13 k6 | dataset y escenarios; resultados reales pendientes |
| 14 Código y BD GitHub | plan de migrations y seeds sanitizados, no dumps reales |
| 15 Informe final | diagramas y decisiones; evidencias pendientes |
| 16 Presentación y dominio | explicar invariantes, normalización, comparaciones y limitaciones |

Cobertura documental no equivale a aprobación de criterio, pruebas ni nota. Todas las evidencias de software se generan después de implementar.
