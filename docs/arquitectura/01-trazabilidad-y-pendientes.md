# FASE 05 — Trazabilidad arquitectónica y decisiones pendientes

**Estado:** propuesta; no cambia RF/RN/RNF originales. 10/12/2026.

## 1. Hallazgos de Fase 04: tratamiento en arquitectura

| Hallazgo | Decisión/propuesta HLD | Estado y acción para LLD/BD |
|---|---|---|
| H-01 | Preferir alta inicial LIMPIA solo después de inspección física ADMIN para MVP. RF-008 permite limpieza PENDIENTE; restringirlo sería cambio de regla. Alternativa si se conserva PENDIENTE: tarea inicial con origen INVENTARIO, sin estancia, única por alta. No elegir silenciosamente. | Pendiente aprobación ADMIN/estudiante; actualizar RF-008/RN-014/016/AT y CU antes de implementar. |
| H-02 | No inventar duración de limpieza. Propuesta conservadora MVP: para llegada hoy, no ofrecer habitación aún ocupada o sucia hasta salida y preparación efectivas; las reservas futuras siguen permitidas. RN-016 permite oferta previa a salida si se conoce horario esperado; diferir ese caso o definir un criterio operativo aprobado. | Pendiente política y escenarios RF-016/023, estancia prolongada; no aplicar como requisito vigente. |
| H-03 | Reloj UTC efectivo después de adquirir control común, vencimiento inclusivo, proceso persistente cada <=60s; transacción compartida y clave idempotente (ADR-003/004). | Solución técnica propuesta; LLD define orden global (habitación, reserva y demás recursos), prueba de espera atravesando T y reintento. |
| H-04 | Separar noches locales de historia UTC. Mantenimiento planificado intersecta daterange local. Crítico abierto desde hoy bloquea nuevas asignaciones afectadas; comparar contra bloqueos actualmente abiertos para nuevas reservas y revalidar check-in; cierre UTC libera inmediatamente, aunque misma fecha local. Los bloqueos cerrados se conservan para historia, no bloquear nuevas asignaciones por todo el día. | Propuesta a precisar con intervalos y casos de mismo día, múltiples bloqueos, medianoche, llegada/checkout, cierre concurrente y estancia prolongada. No modificar RN-015. |
| H-05 | Outbox persistente local, lease/reintento y deduplicación por consumidor/destinatario; auditoría de mutaciones en commit; sesión revocable DB y claves/media compartidas. | ADR-005/006/009 propuestos; LLD diseñar mecanismo, FK/constraints, prueba de fallo entre commit/ack y logout alternando réplicas. |
| H-06 | Reporting usa hechos históricos de Rooms/Reservations/Billing por contratos; conservar alta/baja, inicio/fin bloqueo, estancia efectiva, pago/reversión y canal. | BD diseñará historia, cálculo RN-018 con noche cerrada a medianoche local, ocupada cuenta en numerador y denominador aunque incidente, N/D si denominador 0, neto puede ser negativo. |
| H-07 | No se confirma caso real ni entrevistas; fuentes regionales pendientes de cotejo en F01; VPS/dominio/cuenta/permiso/cuota y acepción SDD pendientes. | Externo; estudiante/docente/ADMIN si existe. No desplegar ni inventar datos. |

## 2. Cobertura RF → módulo y ADR

Se copian IDs de la matriz F04 sin renumerar. La asignación ADR es cobertura arquitectónica primaria, no reemplaza vínculos RN/RNF originales. Los 40 CU y AT-RF mantienen correspondencia 1:1; los AT-X se vinculan abajo. La tabla no implica requisitos implementados.

| RF / prioridad | CU / HU | Componente propietario | RN de origen | RNF de origen | ADR de soporte | Aceptación original |
|---|---|---|---|---|---|---|

| RF-001 / P0 | CU-001 / HU-02 | Identity | RN-001, RN-002, RN-020 | RNF-01, RNF-02 | ADR-002, ADR-006 | AT-RF-001 (I/E) |
| RF-002 / P0 | CU-002 / HU-02 | Identity | RN-001, RN-002 | RNF-01, RNF-02 | ADR-002, ADR-006 | AT-RF-002 (I/E) |
| RF-003 / P0 | CU-003 / HU-02 | Identity | RN-002 | RNF-01 | ADR-002, ADR-006 | AT-RF-003 (I/E) |
| RF-004 / P0 | CU-004 / HU-03 | Identity | RN-001, RN-002, RN-020 | RNF-01, RNF-02, RNF-15 | ADR-002, ADR-006 | AT-RF-004 (I) |
| RF-005 / P0 | CU-005 / HU-03 | Identity | RN-001, RN-011, RN-020 | RNF-01, RNF-02, RNF-11 | ADR-002, ADR-006 | AT-RF-005 (I/E) |
| RF-006 / P1 | CU-006 / HU-04 | Identity | RN-002, RN-011, RN-020 | RNF-01, RNF-02 | ADR-002, ADR-006 | AT-RF-006 (I) |
| RF-007 / P0 | CU-007 / HU-05 | Rooms | RN-004, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-007 (I) |
| RF-008 / P0 | CU-008 / HU-05 | Rooms | RN-004, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-008 (I) |
| RF-009 / P0 | CU-009 / HU-06 | Rooms | RN-004, RN-019, RN-020 | RNF-02, RNF-08, RNF-10 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-009 (I/E) |
| RF-010 / P0 | CU-010 / HU-01 | Rooms | RN-004, RN-005, RN-019 | RNF-08, RNF-09, RNF-10 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-010 (I/E) |
| RF-011 / P0 | CU-011 / HU-13 | Rooms | RN-012, RN-014, RN-015, RN-016 | RNF-01, RNF-03, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-011 (I/E) |
| RF-012 / P0 | CU-012 / HU-14 | Rooms | RN-013, RN-014, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-012 (I) |
| RF-013 / P0 | CU-013 / HU-15 | Rooms | RN-011, RN-014, RN-016 | RNF-01, RNF-03, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-013 (I/E) |
| RF-014 / P0 | CU-014 / HU-16 | Rooms | RN-011, RN-015, RN-016, RN-020 | RNF-01, RNF-03, RNF-15 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-014 (I/E) |
| RF-015 / P0 | CU-015 / HU-16 | Rooms | RN-015, RN-016, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006, ADR-007, ADR-009 | AT-RF-015 (I) |
| RF-016 / P0 | CU-016 / HU-01 | Reservations | RN-003, RN-004, RN-005, RN-006, RN-015, RN-016 | RNF-03, RNF-04, RNF-05, RNF-07, RNF-10 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-016 (I/E/K) |
| RF-017 / P0 | CU-017 / HU-07 | Reservations | RN-003, RN-004, RN-005, RN-006, RN-007, RN-011, RN-020 | RNF-01, RNF-03, RNF-04 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-017 (I/E) |
| RF-018 / P0 | CU-018 / HU-08 | Reservations | RN-003, RN-004, RN-005, RN-006, RN-007, RN-010, RN-020 | RNF-01, RNF-02, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-018 (I/E) |
| RF-019 / P0 | CU-019 / HU-09 | Reservations | RN-006, RN-007, RN-008, RN-017 | RNF-03, RNF-12 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-019 (I/E) |
| RF-020 / P0 | CU-020 / HU-10 | Reservations | RN-006, RN-007, RN-008 | RNF-03, RNF-06, RNF-12 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-020 (I) |
| RF-021 / P0 | CU-021 / HU-11 | Reservations | RN-001, RN-010, RN-011, RN-020 | RNF-01, RNF-02, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-021 (I/E) |
| RF-022 / P0 | CU-022 / HU-11 | Reservations | RN-008, RN-009, RN-011, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-022 (I/E) |
| RF-023 / P0 | CU-023 / HU-13 | Reservations | RN-003, RN-012, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-023 (I/E) |
| RF-024 / P0 | CU-024 / HU-14 | Reservations | RN-013, RN-014, RN-016, RN-017, RN-020 | RNF-03, RNF-12 | ADR-002, ADR-003, ADR-004, ADR-005, ADR-006 | AT-RF-024 (I/E) |
| RF-025 / P0 | CU-025 / HU-12 | Billing | RN-005, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-025 (U/I) |
| RF-026 / P0 | CU-026 / HU-12 | Billing | RN-003, RN-005, RN-020 | RNF-01, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-026 (U/I) |
| RF-027 / P0 | CU-027 / HU-01 | Billing | RN-003, RN-004, RN-005 | RNF-03, RNF-04 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-027 (U/I) |
| RF-028 / P0 | CU-028 / HU-09 | Billing | RN-007, RN-008, RN-011, RN-020 | RNF-01, RNF-02, RNF-03 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-028 (I/E) |
| RF-029 / P0 | CU-029 / HU-09 | Billing | RN-008, RN-011, RN-018 | RNF-01, RNF-02, RNF-09 | ADR-002, ADR-003, ADR-004, ADR-006 | AT-RF-029 (I/E) |
| RF-030 / P0 | CU-030 / HU-17 | Notifications | RN-013, RN-014, RN-015, RN-017 | RNF-03, RNF-12, RNF-15 | ADR-002, ADR-005, ADR-006 | AT-RF-030 (I) |
| RF-031 / P0 | CU-031 / HU-17 | Notifications | RN-011, RN-017 | RNF-01, RNF-02, RNF-09 | ADR-002, ADR-005, ADR-006 | AT-RF-031 (I/E) |
| RF-032 / P0 | CU-032 / HU-18 | Reporting | RN-016, RN-018, RN-020 | RNF-01, RNF-07, RNF-12 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | AT-RF-032 (U/I) |
| RF-033 / P0 | CU-033 / HU-18 | Reporting | RN-008, RN-018, RN-020 | RNF-01, RNF-07 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | AT-RF-033 (U/I) |
| RF-034 / P0 | CU-034 / HU-18 | Reporting | RN-010, RN-018 | RNF-01, RNF-07 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | AT-RF-034 (I) |
| RF-035 / P0 | CU-035 / HU-18 | Reporting | RN-001, RN-020 | RNF-01, RNF-02, RNF-15 | ADR-002, ADR-003, ADR-005, ADR-006, ADR-011 | AT-RF-035 (I) |
| RF-036 / P0 | CU-036 / HU-01 | Website | RN-019 | RNF-08, RNF-09, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-036 (I/E) |
| RF-037 / P0 | CU-037 / HU-19 | Website | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-037 (I/E) |
| RF-038 / P0 | CU-038 / HU-19 | Website | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-038 (I/E) |
| RF-039 / P0 | CU-039 / HU-19 | Website | RN-003, RN-007, RN-009, RN-019, RN-020 | RNF-01, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-039 (I) |
| RF-040 / P1 | CU-040 / HU-20 | Website | RN-019, RN-020 | RNF-01, RNF-02, RNF-08, RNF-10 | ADR-002, ADR-005, ADR-006, ADR-007, ADR-008, ADR-009 | AT-RF-040 (I/E) |

## 3. Atributos de calidad (15 RNF)

Los umbrales y método exactos siguen en [RNF](../05-requerimientos-no-funcionales.md); todos no ejecutados. AT-NF-xx corresponde al mismo RNF-xx.

| RNF | Decisión/diagrama | Evidencia requerida (futura) |
|---|---|---|
| RNF-01 | ADR-006 / D09 | pruebas por rol/propietario, 401/403, CSRF, logout y revocación en dos réplicas |
| RNF-02 | ADR-006/009 / D04/D09 | escaneo de secretos/PII, uploads, TLS y puertos privados |
| RNF-03 | ADR-003/004 / D06/D07 | 0 solapes/doble ocupación; pago/reversión máximos 1; tarea exacta; 10x2 y 1x20 concurrentes |
| RNF-04 | ADR-003/011 / D02 | búsqueda p95 <2s en meseta 100 VU, p50/p99/RPS |
| RNF-05 | ADR-011 / D04 | 15min 100 VU objetivo, <1% errores inesperados, CPU/RAM/conexiones |
| RNF-06 | ADR-004/006/009 / D04 | dos réplicas, 20 solicitudes distribuidas, sesión, fallo controlado <=30s objetivo |
| RNF-07 | ADR-003/011 / D04 | 3 EXPLAIN ANALYZE BUFFERS, 5 ejecuciones por configuración, pool medido |
| RNF-08 | ADR-007/008/009 / D12 | JS <=350KiB gzip, 3 chunks, portada <=600KiB, miniatura <=200KiB, LCP <=2.5s mediana, CDN |
| RNF-09 | ADR-008 / D12 | 360/768/1440, teclado, contraste 4.5:1/3:1, revisión accesibilidad |
| RNF-10 | ADR-007 / D10 | 2 claves miss/hit, invalidación tras commit y fallo/fallback, no confirmación por cache |
| RNF-11 | ADR-001/002 / D03/D05 | 7 módulos y contratos, 0 dependencias prohibidas/ciclos, OpenAPI documentado |
| RNF-12 | ADR-010/011 / D11 | 38 RF P0 trazados y ejecutados, 6 E2E, 80% cobertura crítica objetivo |
| RNF-13 | ADR-003/009/011 / D04 | backup y restore aislado cronometrado DB/media, RPO <=24h, RTO <=60min |
| RNF-14 | ADR-009/010 / D04/D11 | clon limpio, CI aprobado y bloqueado en fallo, CD real, DNS/HTTPS/CDN |
| RNF-15 | ADR-005/006/011 / D08/D09 | 100% muestra auditoría, errores consistentes, health y métricas |

## 4. Cobertura inversa RN y escenarios transversales

| RN | ADR relevantes |
|---|---|

| RN-001 | ADR-002, ADR-006 |
| RN-002 | ADR-006 |
| RN-003 | ADR-003, ADR-004 |
| RN-004 | ADR-002, ADR-003, ADR-004 |
| RN-005 | ADR-003, ADR-004 |
| RN-006 | ADR-003, ADR-004, ADR-007 |
| RN-007 | ADR-004, ADR-005 |
| RN-008 | ADR-003, ADR-004 |
| RN-009 | ADR-003, ADR-004 |
| RN-010 | ADR-002, ADR-006 |
| RN-011 | ADR-006 |
| RN-012 | ADR-003, ADR-004 |
| RN-013 | ADR-003, ADR-004, ADR-005 |
| RN-014 | ADR-002, ADR-004, ADR-005 |
| RN-015 | ADR-003, ADR-004 |
| RN-016 | ADR-003, ADR-004 |
| RN-017 | ADR-005, ADR-006 |
| RN-018 | ADR-003, ADR-011 |
| RN-019 | ADR-007, ADR-008, ADR-009 |
| RN-020 | ADR-003, ADR-005, ADR-006, ADR-011 |

| Escenario original | Decisión y evidencia prevista |
|---|---|
| AT-X01 | ADR-004: carrera pago/expiración entre réplicas y reasignación |
| AT-X02 | ADR-003: rangos contiguos válidos |
| AT-X03 | ADR-004: precio nuevo requiere aceptación |
| AT-X04 | ADR-003/004: ocupación única y marca original |
| AT-X05 | ADR-004: serializar incidencia y reserva |
| AT-X06 | ADR-004/005: rollback check-out y tarea única |
| AT-X07 | ADR-003/004: pago/cancelación/reversión única |
| AT-X08 | ADR-007: Redis antiguo o caído no confirma |
| AT-X09 | ADR-004/005: expiración sin tráfico y evento único |
| AT-X10 | ADR-003/004: salida anticipada libera fechas, conserva importe |
| AT-X11 | ADR-004/006: no-show por personal y política |
| AT-X12 | ADR-007/009: media compartida y no referenciar archivo fallido |

## 5. Rúbrica (16 criterios, no calificación)

| N.º | Criterio del docente | Aporte HLD / pendiente verificable |
|---:|---|---|
| 1 | Identificación del problema y requerimientos | F01–03 conservadas, validación campo pendiente |
| 2 | Análisis y diseño del sistema | F04 + HLD, ER/LLD pendientes |
| 3 | Arquitectura de bajo y alto nivel | HLD y ADR redactados; LLD pendiente |
| 4 | Desarrollo basado en SDD | ADR y RF para specs/plan/tasks; confirmar acepción y ejecutar |
| 5 | Pruebas unitarias e integración | estrategias xUnit/Testcontainers, sin ejecución |
| 6 | Pruebas End to End | seis flujos mínimos Playwright, sin ejecución |
| 7 | Interfaz y experiencia de usuario | SPA y restricciones RNF-08/09; diseño UI e implementación pendientes |
| 8 | Escalabilidad del Frontend y backend | dos réplicas, CDN y chunks; medir realmente |
| 9 | Escalabilidad de Base de datos | exclusión/índices/pool y EXPLAIN; BD y medidas pendientes |
| 10 | Configuración de dominio y/o subdominio DNS y CDN | estrategia Full strict y cache estática; infraestructura pendiente |
| 11 | Implementación Cache | Redis versionado; implementar y medir |
| 12 | CI/CD | flujo GitHub Actions; ejecutar y conservar logs |
| 13 | Pruebas de Carga k6 | A/B/C/D y AT-NF-04/05; resultados pendientes |
| 14 | Código fuente y base de datos en Github | repo/migraciones/seeds planeados, no secretos |
| 15 | Informe Final | HLD/ADR para informe; evidencias e informe final pendientes |
| 16 | Presentación y dominio del Tema | justificar arquitectura y demostrar flujo completo con resultados reales |

No asignar puntajes sin rúbrica ponderada ni certificar criterios sin pruebas. Continuar con LLD como diseño; aprobación de las políticas antes de su implementación.
