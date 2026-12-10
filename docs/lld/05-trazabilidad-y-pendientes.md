# LLD-05 — Matriz de trazabilidad y decisiones pendientes

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 06** · 10/12/2026 · **Estado:** diseño propuesto, pendiente de aprobación y verificación. No es código ejecutable ni evidencia de pruebas.

Se conserva la matriz RF/CU/HU/RN/RNF/ADR/AT de F05, incorporando los endpoints EP y procesos internos de F06. La fuente normativa de pruebas es F03; no se reescriben Gherkin. Los vínculos no prueban implementación.

| RF / prioridad | CU / HU | Módulo | RN de origen | RNF de origen | ADR de soporte | Aceptación original | LLD-01 / LLD-04 |
|---|---|---|---|---|---|---|---|
| RF-001 / P0 | CU-001 / HU-02 | Identity | RN-001, RN-002, RN-020 | RNF-01, RNF-02 | ADR-002, ADR-006 | AT-RF-001 (I/E) | EP-01 |
| RF-002 / P0 | CU-002 / HU-02 | Identity | RN-001, RN-002 | RNF-01, RNF-02 | ADR-002, ADR-006 | AT-RF-002 (I/E) | EP-02, EP-03 |
| RF-003 / P0 | CU-003 / HU-02 | Identity | RN-002 | RNF-01 | ADR-002, ADR-006 | AT-RF-003 (I/E) | EP-04 |
| RF-004 / P0 | CU-004 / HU-03 | Identity | RN-001, RN-002, RN-020 | RNF-01, RNF-02, RNF-15 | ADR-002, ADR-006 | AT-RF-004 (I) | EP-05, EP-06, EP-07 |
| RF-005 / P0 | CU-005 / HU-03 | Identity | RN-001, RN-011, RN-020 | RNF-01, RNF-02, RNF-11 | ADR-002, ADR-006 | AT-RF-005 (I/E) | EP-03, EP-68, Políticas LLD-03 en toda ruta |
| RF-006 / P1 | CU-006 / HU-04 | Identity | RN-002, RN-011, RN-020 | RNF-01, RNF-02 | ADR-002, ADR-006 | AT-RF-006 (I) | EP-08 |
| RF-007 / P0 | CU-007 / HU-05 | Rooms | RN-004, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-007 (I) | EP-09, EP-10, EP-11 |
| RF-008 / P0 | CU-008 / HU-05 | Rooms | RN-004, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-008 (I) | EP-12, EP-13, EP-14 |
| RF-009 / P0 | CU-009 / HU-06 | Rooms | RN-004, RN-019, RN-020 | RNF-02, RNF-08, RNF-10 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-009 (I/E) | EP-15, EP-16 |
| RF-010 / P0 | CU-010 / HU-01 | Rooms | RN-004, RN-005, RN-019 | RNF-08, RNF-09, RNF-10 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-010 (I/E) | EP-17, EP-18 |
| RF-011 / P0 | CU-011 / HU-13 | Rooms | RN-012, RN-014, RN-015, RN-016 | RNF-01, RNF-03, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-011 (I/E) | EP-19 |
| RF-012 / P0 | CU-012 / HU-14 | Rooms | RN-013, RN-014, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-012 (I) | EP-20, EP-21 |
| RF-013 / P0 | CU-013 / HU-15 | Rooms | RN-011, RN-014, RN-016 | RNF-01, RNF-03, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-013 (I/E) | EP-22, EP-23, EP-24 |
| RF-014 / P0 | CU-014 / HU-16 | Rooms | RN-011, RN-015, RN-016, RN-020 | RNF-01, RNF-03, RNF-15 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-014 (I/E) | EP-25 |
| RF-015 / P0 | CU-015 / HU-16 | Rooms | RN-015, RN-016, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-015 (I) | EP-26, EP-27, EP-28, EP-29, EP-30 |
| RF-016 / P0 | CU-016 / HU-01 | Reservations | RN-003, RN-004, RN-005, RN-006, RN-015, RN-016 | RNF-03, RNF-04, RNF-05, RNF-07, RNF-10 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-016 (I/E/K) | EP-31, EP-32 |
| RF-017 / P0 | CU-017 / HU-07 | Reservations | RN-003, RN-004, RN-005, RN-006, RN-007, RN-011, RN-020 | RNF-01, RNF-03, RNF-04 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-017 (I/E) | EP-33 |
| RF-018 / P0 | CU-018 / HU-08 | Reservations | RN-003, RN-004, RN-005, RN-006, RN-007, RN-010, RN-020 | RNF-01, RNF-02, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-018 (I/E) | EP-34 |
| RF-019 / P0 | CU-019 / HU-09 | Reservations | RN-006, RN-007, RN-008, RN-017 | RNF-03, RNF-12 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-019 (I/E) | EP-49, TX-02 confirmación interna |
| RF-020 / P0 | CU-020 / HU-10 | Reservations | RN-006, RN-007, RN-008 | RNF-03, RNF-06, RNF-12 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-020 (I) | TX-02 ExpiryJob (interno) |
| RF-021 / P0 | CU-021 / HU-11 | Reservations | RN-001, RN-010, RN-011, RN-020 | RNF-01, RNF-02, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-021 (I/E) | EP-35, EP-36 |
| RF-022 / P0 | CU-022 / HU-11 | Reservations | RN-008, RN-009, RN-011, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-022 (I/E) | EP-37, EP-38, EP-39 |
| RF-023 / P0 | CU-023 / HU-13 | Reservations | RN-003, RN-012, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-023 (I/E) | EP-40 |
| RF-024 / P0 | CU-024 / HU-14 | Reservations | RN-013, RN-014, RN-016, RN-017, RN-020 | RNF-03, RNF-12 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-024 (I/E) | EP-41 |
| RF-025 / P0 | CU-025 / HU-12 | Billing | RN-005, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-025 (U/I) | EP-42, EP-43 |
| RF-026 / P0 | CU-026 / HU-12 | Billing | RN-003, RN-005, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-026 (U/I) | EP-44, EP-45, EP-46 |
| RF-027 / P0 | CU-027 / HU-01 | Billing | RN-003, RN-004, RN-005 | RNF-03, RNF-04 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-027 (U/I) | EP-47, EP-48 |
| RF-028 / P0 | CU-028 / HU-09 | Billing | RN-007, RN-008, RN-011, RN-020 | RNF-01, RNF-02, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-028 (I/E) | EP-49 |
| RF-029 / P0 | CU-029 / HU-09 | Billing | RN-008, RN-011, RN-018 | RNF-01, RNF-02, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-029 (I/E) | EP-50, EP-51 |
| RF-030 / P0 | CU-030 / HU-17 | Notifications | RN-013, RN-014, RN-015, RN-017 | RNF-03, RNF-12, RNF-15 | ADR-002, ADR-005, ADR-006 | AT-RF-030 (I) | LLD-04 §6 OutboxRelay (interno) |
| RF-031 / P0 | CU-031 / HU-17 | Notifications | RN-011, RN-017 | RNF-01, RNF-02, RNF-09 | ADR-002, ADR-005, ADR-006 | AT-RF-031 (I/E) | EP-52, EP-53 |
| RF-032 / P0 | CU-032 / HU-18 | Reporting | RN-016, RN-018, RN-020 | RNF-01, RNF-07, RNF-12 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | AT-RF-032 (U/I) | EP-54 |
| RF-033 / P0 | CU-033 / HU-18 | Reporting | RN-008, RN-018, RN-020 | RNF-01, RNF-07 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | AT-RF-033 (U/I) | EP-55 |
| RF-034 / P0 | CU-034 / HU-18 | Reporting | RN-010, RN-018 | RNF-01, RNF-07 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | AT-RF-034 (I) | EP-56 |
| RF-035 / P0 | CU-035 / HU-18 | Reporting | RN-001, RN-020 | RNF-01, RNF-02, RNF-15 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | AT-RF-035 (I) | EP-57, AppendAudit interno + GET |
| RF-036 / P0 | CU-036 / HU-01 | Website | RN-019 | RNF-08, RNF-09, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-036 (I/E) | EP-58 |
| RF-037 / P0 | CU-037 / HU-19 | Website | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-037 (I/E) | EP-59, EP-60, EP-61 |
| RF-038 / P0 | CU-038 / HU-19 | Website | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-038 (I/E) | EP-59, EP-62, EP-63, EP-64 |
| RF-039 / P0 | CU-039 / HU-19 | Website | RN-003, RN-007, RN-009, RN-019, RN-020 | RNF-01, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-039 (I) | EP-59, EP-65 |
| RF-040 / P1 | CU-040 / HU-20 | Website | RN-019, RN-020 | RNF-01, RNF-02, RNF-08, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-040 (I/E) | EP-59, EP-66, EP-67 |

## 2. Cobertura de RNF y criterios medibles

La tabla conserva los 15 AT-NF y sus metas de F03; el detalle exacto está en [RNF](../05-requerimientos-no-funcionales.md). Todos no ejecutados.

| RNF | Diseño LLD | Evidencia futura |
|---|---|---|
| RNF-01 | LLD-03, D11 | AT-NF-01; 401/403/404, CSRF, sesión en 2 réplicas y permisos por propietario |
| RNF-02 | LLD-01/03/04 | AT-NF-02; 0 secretos/PII real en repo/logs, uploads y puertos privados |
| RNF-03 | LLD-04 D09/D10/D13 | AT-NF-03; 10x2 y 1x20 concurrencia, 0 solapes, 1 pago/reversión/tarea |
| RNF-04 | LLD-01/04 TX-01 | AT-NF-04; p95 búsqueda <2s bajo 100 VU objetivo, paginación |
| RNF-05 | HLD ADR-011, LLD-04 | AT-NF-05; 15 min y <1% errores inesperados, RPS/CPU/RAM |
| RNF-06 | LLD-03/04, D11/D12 | AT-NF-06; dos réplicas, 20 solicitudes y continuidad, objetivo <=30s |
| RNF-07 | LLD-04 §3/8 | AT-NF-07; tres EXPLAIN ANALYZE BUFFERS, cinco ejecuciones, pool |
| RNF-08 | LLD principal §4, D14 | AT-NF-08; JS inicial <=350 KiB gzip, portada <=600 KiB, miniaturas <=200 KiB, LCP <=2.5s |
| RNF-09 | LLD principal §4 | AT-NF-09; 360/768/1440 px, teclado, contraste 4.5:1/3:1 |
| RNF-10 | LLD-04 §7, D14 | AT-NF-10; dos miss/hit, invalidación, caída, sin autoridad de reservas |
| RNF-11 | LLD principal §1/2, D08 | AT-NF-11; 7 módulos, grafo acíclico, 0 dependencias prohibidas, OpenAPI |
| RNF-12 | LLD-06 | AT-NF-12; 38 RF P0, seis E2E mínimos, cobertura crítica objetivo 80% |
| RNF-13 | LLD principal §5, HLD | AT-NF-13; backup/restore DB/media/claves; RPO <=24h, RTO <=60min |
| RNF-14 | LLD principal §5, HLD | AT-NF-14; CI/CD, Docker, DNS/HTTPS/CDN reales |
| RNF-15 | LLD-03/04 | AT-NF-15; auditoría muestra 100%, errores, health, métricas |

## 3. Cobertura inversa de reglas

| RN | LLD / mecanismo |
|---|---|
| RN-001 | LLD-03 políticas y matriz de roles |
| RN-002 | LLD-03 sesión revocable, último ADMIN |
| RN-003 | LLD-01 validación, TX-01/04 fechas Lima |
| RN-004 | LLD-02 Room/RoomType, TX-01 y locks de inventario |
| RN-005 | Billing/Quote, TX-01/06 y precio congelado |
| RN-006 | LLD-04 §1–4 exclusión, locks y K |
| RN-007 | TX-02 ExpiryJob y reloj efectivo |
| RN-008 | TX-02/03 pago único, reversión y confirmación |
| RN-009 | TX-03 cancelación/no-show/excepción crítica |
| RN-010 | LLD-01 reserva web/staff, GuestContact |
| RN-011 | LLD-03 propiedad/asignación |
| RN-012 | TX-04 check-in y estancia única |
| RN-013 | TX-04 check-out y tarea única |
| RN-014 | TX-05 limpieza y asignación |
| RN-015 | TX-05 mantenimiento, H-04 y locks |
| RN-016 | LLD-02 Room, TX-01/04, H-02 |
| RN-017 | LLD-04 §6 outbox y dedupe |
| RN-018 | LLD-04 §8 reportes y hechos históricos |
| RN-019 | TX-06 media, LLD-04 §7 caché y políticas |
| RN-020 | LLD-03 errores, LLD-04 auditoría e historia |

## 4. Escenarios críticos transversales originales

| AT | Diseño y prueba futura |
|---|---|
| AT-X01 | TX-02 carrera pago/expiración; reloj posterior al lock |
| AT-X02 | TX-01 fechas contiguas, GiST [inicio,fin) |
| AT-X03 | TX-01 cambio cotización y nuevo consentimiento |
| AT-X04 | TX-04 ocupación única y marca original |
| AT-X05 | TX-05 incidencia y reserva serializadas |
| AT-X06 | TX-04 rollback de check-out y tarea única |
| AT-X07 | TX-02/03 pago/cancelación/reversión única |
| AT-X08 | LLD-04 §7 Redis obsoleto/caído no confirma |
| AT-X09 | TX-02 expiración sin tráfico y evento único |
| AT-X10 | TX-04 salida anticipada libera sin ajuste de importe |
| AT-X11 | TX-03 no-show autorizado y política |
| AT-X12 | TX-06 media durable compartida, fallo antes de referencia |

## 5. Hallazgos H-01–H-07 y propuestas LLD

| ID | Tratamiento | Estado |
|---|---|---|
| H-01 | Alta inicialmente LIMPIA tras verificación ADMIN; alternativa tarea inicial con origen y unicidad propia. No se añade RF implícito. | Pendiente aprobación operativa y eventual ajuste RF-008/RN-014. |
| H-02 | Oferta conservadora del mismo día solo lista; fechas futuras no excluyen suciedad. RN-016 contempla salida prevista; aprobar cambio o especificar hora de preparación antes de activar RF-016. | Pendiente aprobación, no política definitiva. |
| H-03 | Reloj efectivo post-lock, orden global, K, expiración persistida aun si respuesta 409. | Diseño propuesto; test real de reloj y concurrencia pendiente. |
| H-04 | Comparar bloques planificados por fechas, crítico abierto por instante UTC y horizonte futuro; cierre inmediato, conservar historia, reporte en medianoche. | Propuesta para aprobación y modelo F07; confirmar cierre planificado anticipado. |
| H-05 | UoW, audit transaccional, outbox por consumidor, lease y dedupe, sesiones/claves/media compartidas. | Diseño propuesto; spike EF y pruebas pendientes. |
| H-06 | Hechos temporales de inventario, bloqueos y estancia, reversión por fecha; fórmula RN-018. | Diseño lógico, F07 física pendiente. |
| H-07 | Caso real/simulado, verificación fuente regional, SDD, herramientas, cuota, VPS/dominio/accesos. | Externo; no validado. |

Decisiones técnicas nuevas (propuestas para aprobación): LLD-DP01 dos csproj por módulo y controllers; LLD-DP02 cookie y CSRF explícito; LLD-DP03 orden total de locks con guardias tipo/cuenta y versión; LLD-DP04 K con fingerprint y resultado durable; LLD-DP05 token cotización 5 min; LLD-DP06 límite cuerpo/capacidad/importe y edición con version; LLD-DP07 lease/backoff de outbox; LLD-DP08 cierre de bloqueos y oferta hoy H-01/02/04; LLD-DP09 reasignación previa al desactivar trabajador; LLD-DP10 filtro de reportes máximo 366 días. No se modifican DP-01–10 originales ni se aprueba ninguna decisión automáticamente. Los límites técnicos pueden ajustarse con evidencia y control de cambios.

## 6. Rúbrica del docente (16 criterios)

| N.º | Criterio | Evidencia LLD / pendiente |
|---:|---|---|
| 1 | Identificación del problema y requerimientos | F01–03, RF conservados; validación caso pendiente |
| 2 | Análisis y diseño del sistema | F04 + modelos de clases; F07 ER pendiente |
| 3 | Arquitectura de bajo y alto nivel | F05 HLD/ADR + F06 LLD/diagramas; revisión pendiente |
| 4 | Desarrollo basado en SDD | Contratos para spec/plan/tasks F09; confirmar acepción |
| 5 | Pruebas unitarias e integración | casos de prueba y puertos, UoW Testcontainers; no ejecutadas |
| 6 | Pruebas End to End | contratos y seis flujos mínimos Playwright; no ejecutadas |
| 7 | Interfaz y experiencia de usuario | SPA, permisos, errores, layout; F08 e implementación |
| 8 | Escalabilidad del Frontend y backend | D08/D11, réplicas y chunks; mediciones pendientes |
| 9 | Escalabilidad de Base de datos | GiST, locks, hechos, consultas y pool; F07 y mediciones |
| 10 | Configuración de dominio y/o subdominio DNS y CDN | mismo origen, HTTPS/CDN según HLD; infraestructura no confirmada |
| 11 | Implementación Cache | LLD-04 §7/D14; implementar, verificar y medir |
| 12 | CI/CD | HLD pipeline y estructura; ejecutar más adelante |
| 13 | Pruebas de Carga k6 | RF-016/027 endpoints y objetivos RNF; scripts y resultados pendientes |
| 14 | Código fuente y base de datos en Github | estructura y migrador, sin secretos; repo/implementación pendientes |
| 15 | Informe Final | F06 para documentación; informe y evidencias pendientes |
| 16 | Presentación y dominio del Tema | explicar secuencias, locks, sesión y outbox; demo futura |

No asignar calificación ni certificar criterios sin evidencia.
