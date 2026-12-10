# FASE 04D — Trazabilidad del análisis

**Proyecto:** Hospedaje Vargas (HV-2026) · Fase 04 · 10/12/2026  
**Estado:** propuesta de modelado para revisión; no es implementación ni evidencia de pruebas.  
**Base normativa:** `docs/01-analisis-del-problema.md` a `docs/06-reglas-de-negocio.md` (sin cambios). RF/RNF/RN y DP conservan sus IDs. Si existe contradicción, detener el incremento y resolver mediante control de cambios. DP-01–10 pendientes de aprobación/comprobación. Un hospedaje, cinco actores, cuatro roles, siete módulos.

## 1. Matriz RF → modelos → pruebas
Se conserva el objetivo, RN, RNF, CA y AT-RF de la matriz de Fase 03B. Las columnas de secuencia (SD) y estado (ED) son referencias a modelos que cubren parte o todo el comportamiento; no prueban por sí solas que el RF esté implementado. CU-xxx y HU se detallan en documentos 01 y 03; AD-xx corresponde a FL-xx. P0/P1 original. `—` significa que el RF se especifica en CU/HU y no necesita diagrama de ese tipo.

| RF / prioridad | PE/OE | CU | HU | AD / SD / ED | RN | RNF | CA | Prueba |
|---|---|---|---|---|---|---|---|---|
| RF-001 / P0 | PE04/OE04, PE05/OE05 | CU-001 | HU-02 | AD-04, AD-05, SD-01 | RN-001, RN-002, RN-020 | RNF-01, RNF-02 | CA-01, CA-06 | AT-RF-001 (I/E) |
| RF-002 / P0 | PE04/OE04, PE05/OE05 | CU-002 | HU-02 | AD-01, AD-02, AD-03, AD-04, AD-05, SD-01 | RN-001, RN-002 | RNF-01, RNF-02 | CA-01, CA-06 | AT-RF-002 (I/E) |
| RF-003 / P0 | PE05/OE05 | CU-003 | HU-02 | AD-01, AD-02, AD-03, AD-04, SD-01 | RN-002 | RNF-01 | CA-06 | AT-RF-003 (I/E) |
| RF-004 / P0 | PE05/OE05 | CU-004 | HU-03 | AD-01 | RN-001, RN-002, RN-020 | RNF-01, RNF-02, RNF-15 | CA-06, CA-07 | AT-RF-004 (I) |
| RF-005 / P0 | PE05/OE05 | CU-005 | HU-03 | AD-01, AD-02, AD-03, AD-04, SD-01 | RN-001, RN-011, RN-020 | RNF-01, RNF-02, RNF-11 | CA-06 | AT-RF-005 (I/E) |
| RF-006 / P1 | PE04/OE04, PE05/OE05 | CU-006 | HU-04 | — | RN-002, RN-011, RN-020 | RNF-01, RNF-02 | CA-06 | AT-RF-006 (I) |
| RF-007 / P0 | PE01/OE01, PE04/OE04 | CU-007 | HU-05 | AD-01 | RN-004, RN-020 | RNF-01, RNF-03 | CA-05, CA-07 | AT-RF-007 (I) |
| RF-008 / P0 | PE01/OE01, PE03/OE03 | CU-008 | HU-05 | AD-01, ED-05 | RN-004, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | CA-02, CA-04, CA-05 | AT-RF-008 (I) |
| RF-009 / P0 | PE04/OE04 | CU-009 | HU-06 | AD-01, SD-09 | RN-004, RN-019, RN-020 | RNF-02, RNF-08, RNF-10 | CA-05 | AT-RF-009 (I/E) |
| RF-010 / P0 | PE01/OE01, PE04/OE04 | CU-010 | HU-01 | AD-04, AD-05, SD-02, SD-09 | RN-004, RN-005, RN-019 | RNF-08, RNF-09, RNF-10 | CA-01, CA-05 | AT-RF-010 (I/E) |
| RF-011 / P0 | PE03/OE03 | CU-011 | HU-13 | AD-01, AD-02, SD-06, ED-04, ED-05, ED-06 | RN-012, RN-014, RN-015, RN-016 | RNF-01, RNF-03, RNF-09 | CA-04 | AT-RF-011 (I/E) |
| RF-012 / P0 | PE03/OE03 | CU-012 | HU-14 | AD-01, AD-02, SD-07, ED-03 | RN-013, RN-014, RN-020 | RNF-01, RNF-03 | CA-04, CA-06 | AT-RF-012 (I) |
| RF-013 / P0 | PE03/OE03 | CU-013 | HU-15 | AD-03, SD-07, ED-03, ED-05 | RN-011, RN-014, RN-016 | RNF-01, RNF-03, RNF-09 | CA-04, CA-06 | AT-RF-013 (I/E) |
| RF-014 / P0 | PE03/OE03 | CU-014 | HU-16 | AD-01, AD-02, AD-03, SD-08, ED-06 | RN-011, RN-015, RN-016, RN-020 | RNF-01, RNF-03, RNF-15 | CA-04, CA-06 | AT-RF-014 (I/E) |
| RF-015 / P0 | PE03/OE03 | CU-015 | HU-16 | AD-01, SD-08, ED-06 | RN-015, RN-016, RN-020 | RNF-01, RNF-03 | CA-04, CA-06 | AT-RF-015 (I) |
| RF-016 / P0 | PE01/OE01, PE04/OE04 | CU-016 | HU-01 | AD-02, AD-04, AD-05, SD-02, SD-08, ED-06 | RN-003, RN-004, RN-005, RN-006, RN-015, RN-016 | RNF-03, RNF-04, RNF-05, RNF-07, RNF-10 | CA-01, CA-02 | AT-RF-016 (I/E/K) |
| RF-017 / P0 | PE01/OE01, PE05/OE05 | CU-017 | HU-07 | AD-04, SD-03, ED-01 | RN-003, RN-004, RN-005, RN-006, RN-007, RN-011, RN-020 | RNF-01, RNF-03, RNF-04 | CA-01, CA-02, CA-03 | AT-RF-017 (I/E) |
| RF-018 / P0 | PE01/OE01, PE03/OE03 | CU-018 | HU-08 | AD-01, AD-02, SD-03, ED-01 | RN-003, RN-004, RN-005, RN-006, RN-007, RN-010, RN-020 | RNF-01, RNF-02, RNF-03 | CA-01, CA-02, CA-04 | AT-RF-018 (I/E) |
| RF-019 / P0 | PE01/OE01, PE02/OE02 | CU-019 | HU-09 | AD-01, AD-02, AD-04, SD-04, ED-01, ED-02 | RN-006, RN-007, RN-008, RN-017 | RNF-03, RNF-12 | CA-01, CA-03 | AT-RF-019 (I/E) |
| RF-020 / P0 | PE01/OE01, PE05/OE05 | CU-020 | HU-10 | SD-03, SD-04, ED-01 | RN-006, RN-007, RN-008 | RNF-03, RNF-06, RNF-12 | CA-02, CA-03 | AT-RF-020 (I) |
| RF-021 / P0 | PE01/OE01, PE04/OE04, PE05/OE05 | CU-021 | HU-11 | AD-01, AD-02, AD-04, ED-01 | RN-001, RN-010, RN-011, RN-020 | RNF-01, RNF-02, RNF-09 | CA-01, CA-06 | AT-RF-021 (I/E) |
| RF-022 / P0 | PE01/OE01, PE02/OE02 | CU-022 | HU-11 | AD-01, AD-02, AD-04, SD-05, ED-01, ED-02 | RN-008, RN-009, RN-011, RN-020 | RNF-01, RNF-03 | CA-03, CA-06 | AT-RF-022 (I/E) |
| RF-023 / P0 | PE03/OE03 | CU-023 | HU-13 | AD-01, AD-02, SD-06, SD-08, ED-01, ED-04, ED-06 | RN-003, RN-012, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | CA-04, CA-06 | AT-RF-023 (I/E) |
| RF-024 / P0 | PE03/OE03 | CU-024 | HU-14 | AD-01, AD-02, SD-07, ED-01, ED-03, ED-04, ED-05 | RN-013, RN-014, RN-016, RN-017, RN-020 | RNF-03, RNF-12 | CA-04 | AT-RF-024 (I/E) |
| RF-025 / P0 | PE02/OE02 | CU-025 | HU-12 | AD-01 | RN-005, RN-020 | RNF-01, RNF-03 | CA-05, CA-07 | AT-RF-025 (U/I) |
| RF-026 / P0 | PE02/OE02 | CU-026 | HU-12 | AD-01 | RN-003, RN-005, RN-020 | RNF-01, RNF-03 | CA-05 | AT-RF-026 (U/I) |
| RF-027 / P0 | PE01/OE01, PE02/OE02 | CU-027 | HU-01 | AD-02, AD-04, AD-05, SD-02, SD-03 | RN-003, RN-004, RN-005 | RNF-03, RNF-04 | CA-01, CA-03, CA-05 | AT-RF-027 (U/I) |
| RF-028 / P0 | PE02/OE02, PE05/OE05 | CU-028 | HU-09 | AD-01, AD-02, AD-04, SD-04, SD-05, ED-01, ED-02 | RN-007, RN-008, RN-011, RN-020 | RNF-01, RNF-02, RNF-03 | CA-01, CA-03, CA-06 | AT-RF-028 (I/E) |
| RF-029 / P0 | PE02/OE02, PE04/OE04 | CU-029 | HU-09 | AD-01, AD-02, AD-04, ED-02 | RN-008, RN-011, RN-018 | RNF-01, RNF-02, RNF-09 | CA-03, CA-07 | AT-RF-029 (I/E) |
| RF-030 / P0 | PE03/OE03, PE04/OE04 | CU-030 | HU-17 | SD-07, SD-10 | RN-013, RN-014, RN-015, RN-017 | RNF-03, RNF-12, RNF-15 | CA-01, CA-04 | AT-RF-030 (I) |
| RF-031 / P0 | PE03/OE03, PE04/OE04, PE05/OE05 | CU-031 | HU-17 | AD-01, AD-02, AD-03, AD-04, SD-10 | RN-011, RN-017 | RNF-01, RNF-02, RNF-09 | CA-06 | AT-RF-031 (I/E) |
| RF-032 / P0 | PE02/OE02, PE03/OE03 | CU-032 | HU-18 | AD-01, SD-10 | RN-016, RN-018, RN-020 | RNF-01, RNF-07, RNF-12 | CA-07 | AT-RF-032 (U/I) |
| RF-033 / P0 | PE02/OE02 | CU-033 | HU-18 | AD-01, SD-10 | RN-008, RN-018, RN-020 | RNF-01, RNF-07 | CA-07 | AT-RF-033 (U/I) |
| RF-034 / P0 | PE02/OE02, PE03/OE03 | CU-034 | HU-18 | AD-01, SD-10 | RN-010, RN-018 | RNF-01, RNF-07 | CA-07 | AT-RF-034 (I) |
| RF-035 / P0 | PE05/OE05 | CU-035 | HU-18 | AD-01, SD-10 | RN-001, RN-020 | RNF-01, RNF-02, RNF-15 | CA-06, CA-07 | AT-RF-035 (I) |
| RF-036 / P0 | PE04/OE04 | CU-036 | HU-01 | AD-04, AD-05, SD-09 | RN-019 | RNF-08, RNF-09, RNF-10 | CA-01, CA-05 | AT-RF-036 (I/E) |
| RF-037 / P0 | PE04/OE04 | CU-037 | HU-19 | AD-01, SD-09 | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | CA-05 | AT-RF-037 (I/E) |
| RF-038 / P0 | PE04/OE04 | CU-038 | HU-19 | AD-01, SD-09 | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | CA-05 | AT-RF-038 (I/E) |
| RF-039 / P0 | PE04/OE04, PE05/OE05 | CU-039 | HU-19 | AD-01, SD-09 | RN-003, RN-007, RN-009, RN-019, RN-020 | RNF-01, RNF-10 | CA-05 | AT-RF-039 (I) |
| RF-040 / P1 | PE04/OE04 | CU-040 | HU-20 | SD-09 | RN-019, RN-020 | RNF-01, RNF-02, RNF-08, RNF-10 | CA-05 | AT-RF-040 (I/E) |

## 2. Cobertura inversa de reglas de negocio (20)

| Regla | RF vinculados (matriz Fase 03B) | Pruebas base |
|---|---|---|
| RN-001 | RF-001, RF-002, RF-004, RF-005, RF-021, RF-035 | AT-RF-001, AT-RF-002, AT-RF-004, AT-RF-005, AT-RF-021, AT-RF-035 |
| RN-002 | RF-001, RF-002, RF-003, RF-004, RF-006 | AT-RF-001, AT-RF-002, AT-RF-003, AT-RF-004, AT-RF-006 |
| RN-003 | RF-016, RF-017, RF-018, RF-023, RF-026, RF-027, RF-039 | AT-RF-016, AT-RF-017, AT-RF-018, AT-RF-023, AT-RF-026, AT-RF-027, AT-RF-039 |
| RN-004 | RF-007, RF-008, RF-009, RF-010, RF-016, RF-017, RF-018, RF-027 | AT-RF-007, AT-RF-008, AT-RF-009, AT-RF-010, AT-RF-016, AT-RF-017, AT-RF-018, AT-RF-027 |
| RN-005 | RF-010, RF-016, RF-017, RF-018, RF-025, RF-026, RF-027 | AT-RF-010, AT-RF-016, AT-RF-017, AT-RF-018, AT-RF-025, AT-RF-026, AT-RF-027 |
| RN-006 | RF-016, RF-017, RF-018, RF-019, RF-020 | AT-RF-016, AT-RF-017, AT-RF-018, AT-RF-019, AT-RF-020 |
| RN-007 | RF-017, RF-018, RF-019, RF-020, RF-028, RF-039 | AT-RF-017, AT-RF-018, AT-RF-019, AT-RF-020, AT-RF-028, AT-RF-039 |
| RN-008 | RF-019, RF-020, RF-022, RF-028, RF-029, RF-033 | AT-RF-019, AT-RF-020, AT-RF-022, AT-RF-028, AT-RF-029, AT-RF-033 |
| RN-009 | RF-022, RF-039 | AT-RF-022, AT-RF-039 |
| RN-010 | RF-018, RF-021, RF-034 | AT-RF-018, AT-RF-021, AT-RF-034 |
| RN-011 | RF-005, RF-006, RF-013, RF-014, RF-017, RF-021, RF-022, RF-028, RF-029, RF-031 | AT-RF-005, AT-RF-006, AT-RF-013, AT-RF-014, AT-RF-017, AT-RF-021, AT-RF-022, AT-RF-028, AT-RF-029, AT-RF-031 |
| RN-012 | RF-011, RF-023 | AT-RF-011, AT-RF-023 |
| RN-013 | RF-012, RF-024, RF-030 | AT-RF-012, AT-RF-024, AT-RF-030 |
| RN-014 | RF-011, RF-012, RF-013, RF-024, RF-030 | AT-RF-011, AT-RF-012, AT-RF-013, AT-RF-024, AT-RF-030 |
| RN-015 | RF-008, RF-011, RF-014, RF-015, RF-016, RF-023, RF-030 | AT-RF-008, AT-RF-011, AT-RF-014, AT-RF-015, AT-RF-016, AT-RF-023, AT-RF-030 |
| RN-016 | RF-008, RF-011, RF-013, RF-014, RF-015, RF-016, RF-023, RF-024, RF-032 | AT-RF-008, AT-RF-011, AT-RF-013, AT-RF-014, AT-RF-015, AT-RF-016, AT-RF-023, AT-RF-024, AT-RF-032 |
| RN-017 | RF-019, RF-024, RF-030, RF-031 | AT-RF-019, AT-RF-024, AT-RF-030, AT-RF-031 |
| RN-018 | RF-029, RF-032, RF-033, RF-034 | AT-RF-029, AT-RF-032, AT-RF-033, AT-RF-034 |
| RN-019 | RF-009, RF-010, RF-036, RF-037, RF-038, RF-039, RF-040 | AT-RF-009, AT-RF-010, AT-RF-036, AT-RF-037, AT-RF-038, AT-RF-039, AT-RF-040 |
| RN-020 | RF-001, RF-004, RF-005, RF-006, RF-007, RF-008, RF-009, RF-012, RF-014, RF-015, RF-017, RF-018, RF-021, RF-022, RF-023, RF-024, RF-025, RF-026, RF-028, RF-032, RF-033, RF-035, RF-037, RF-038, RF-039, RF-040 | AT-RF-001, AT-RF-004, AT-RF-005, AT-RF-006, AT-RF-007, AT-RF-008, AT-RF-009, AT-RF-012, AT-RF-014, AT-RF-015, AT-RF-017, AT-RF-018, AT-RF-021, AT-RF-022, AT-RF-023, AT-RF-024, AT-RF-025, AT-RF-026, AT-RF-028, AT-RF-032, AT-RF-033, AT-RF-035, AT-RF-037, AT-RF-038, AT-RF-039, AT-RF-040 |

## 3. Cobertura de atributos de calidad (15)

Los umbrales y protocolos están en Fase 03C. La ausencia de un RF directo para un RNF transversal no implica falta de cobertura: el AT-NF correspondiente exige evidencia propia en fases posteriores.

| RNF | RF de origen (si aplican) | Modelo/decisión o evidencia prevista | Verificación original |
|---|---|---|---|
| RNF-01 | RF-001, RF-002, RF-003, RF-004, RF-005, RF-006, RF-007, RF-008, RF-011, RF-012, RF-013, RF-014, RF-015, RF-017, RF-018, RF-021, RF-022, RF-023, RF-025, RF-026, RF-028, RF-029, RF-031, RF-032, RF-033, RF-034, RF-035, RF-037, RF-038, RF-039, RF-040 | CU-005, SD-01, matriz de permisos; pruebas de roles/propiedad, CSRF y revocación | AT-NF-01 — pendiente |
| RNF-02 | RF-001, RF-002, RF-004, RF-005, RF-006, RF-009, RF-018, RF-021, RF-028, RF-029, RF-031, RF-035, RF-037, RF-038, RF-040 | SD-01,04,09,10; minimización, secretos e imágenes | AT-NF-02 — pendiente |
| RNF-03 | RF-007, RF-008, RF-011, RF-012, RF-013, RF-014, RF-015, RF-016, RF-017, RF-018, RF-019, RF-020, RF-022, RF-023, RF-024, RF-025, RF-026, RF-027, RF-028, RF-030 | SD-03–08, ED-01–06; invariantes y carreras PostgreSQL | AT-NF-03 — pendiente |
| RNF-04 | RF-016, RF-017, RF-027 | SD-02; k6 p95 búsqueda, 100 VU | AT-NF-04 — pendiente |
| RNF-05 | RF-016 | SD-02/03; k6 escenario 15 min y errores | AT-NF-05 — pendiente |
| RNF-06 | RF-020 | SD-03/04/09; dos réplicas, salud, sesiones y media | AT-NF-06 — pendiente |
| RNF-07 | RF-016, RF-032, RF-033, RF-034 | SD-02/03/10; tres consultas, EXPLAIN ANALYZE, presupuesto de conexiones | AT-NF-07 — pendiente |
| RNF-08 | RF-009, RF-010, RF-036, RF-040 | AD-04/05 y SD-09; build y CDN estático | AT-NF-08 — pendiente |
| RNF-09 | RF-010, RF-011, RF-013, RF-021, RF-029, RF-031, RF-036 | AD-01–05; responsive, contraste, teclado | AT-NF-09 — pendiente |
| RNF-10 | RF-009, RF-010, RF-016, RF-036, RF-037, RF-038, RF-039, RF-040 | SD-09; hit/miss, invalidación y fallback | AT-NF-10 — pendiente |
| RNF-11 | RF-005 | CU por siete módulos, SD y modelo conceptual; HLD/LLD y dependencias | AT-NF-11 — pendiente |
| RNF-12 | RF-019, RF-020, RF-024, RF-030, RF-032 | 40 CU y 20 HU; AT-RF/AT-X, xUnit/Playwright, CI | AT-NF-12 — pendiente |
| RNF-13 | Transversal (sin RF directo en matriz original) | SD-09; backup/restore BD e imágenes; RPO/RTO | AT-NF-13 — pendiente |
| RNF-14 | Transversal (sin RF directo en matriz original) | HLD/DevOps posterior; instalación limpia, CI/CD y DNS/CDN reales | AT-NF-14 — pendiente |
| RNF-15 | RF-004, RF-014, RF-030, RF-035 | SD-10; auditoría, logs, salud y métricas | AT-NF-15 — pendiente |

## 4. Escenarios transversales (12)

| Prueba | Modelo principal | Invariante que se verificará |
|---|---|---|
| AT-X01 | SD-04 / ED-01 | Vencimiento inclusivo y no confirmación tardía |
| AT-X02 | SD-03 | Intervalos contiguos sin solape |
| AT-X03 | SD-03 / SD-02 | Reconsentimiento de precio |
| AT-X04 | SD-06 / ED-04 | Una estancia activa e ingreso original |
| AT-X05 | SD-08 / SD-03 | Serialización incidencia/reserva |
| AT-X06 | SD-07 / ED-03 | Rollback total de salida con fallo de tarea |
| AT-X07 | SD-05 / SD-04 | Pago/cancelación coherentes y reversión única |
| AT-X08 | SD-09 / SD-02 | Redis no es autoridad de reserva |
| AT-X09 | SD-04 / ED-01 | Expiración autónoma deduplicada |
| AT-X10 | SD-07 / ED-01 | Salida anticipada y liberación sin alterar precio |
| AT-X11 | SD-05 / ED-01 | No-show y rechazo de cancelación tardía |
| AT-X12 | SD-09 | Persistencia de imagen con dos réplicas |

## 5. Correspondencia con la rúbrica


| N.º | Criterio | Requisitos y documentos | Evidencia de aprobación requerida |
|---:|---|---|---|
| 1 | Problema y requerimientos | Fases 01–03, 40 RF, 15 RNF y 20 RN | Validación de hipótesis o declaración caso simulado, requisitos aprobados |
| 2 | Análisis y diseño | FL-01–05, RF, RN y trazabilidad | UML/BPMN TO-BE, AS-IS validado o hipotético, ER |
| 3 | Arquitectura HLD/LLD | RNF-03,06,07,11 | C4, ADR, LLD, contratos y pruebas de dependencia |
| 4 | SDD | RNF-11,12,14 | Constitución, spec/plan/tasks, commits y pruebas trazadas |
| 5 | Unitarias e integración | AT-RF y AT-X, RNF-03,12 | xUnit y Testcontainers, resultados reales |
| 6 | End to End | CA-01,04,05,06; RNF-12 | Playwright con portal y paneles reales |
| 7 | UI/UX | RF-010,016,021,036; FL-01–05; RNF-08,09 | Prototipos, responsive, teclado, flujos verificados |
| 8 | Escalabilidad frontend/backend | RNF-04,05,06,08 | CDN, división de rutas, Nginx y comparación 1 vs 2 réplicas |
| 9 | Escalabilidad BD | RNF-03,07 | Migraciones, GiST, índices, EXPLAIN ANALYZE y mediciones |
| 10 | Dominio, DNS y CDN | RNF-08,14 | DNS real, HTTPS, caché CDN de estáticos |
| 11 | Caché | RNF-10, AT-X08 | Redis hit/miss, invalidación y prueba de caída |
| 12 | CI/CD | RNF-12,14 | GitHub Actions exitoso y despliegue/health checks |
| 13 | Pruebas k6 | RNF-04,05,06,07 | Scripts, escenarios, métricas y resultados |
| 14 | Código/BD en GitHub | RNF-11,13,14 | Repositorio, migraciones, seeds y scripts sin secretos |
| 15 | Informe final | Todos; CA-08–10 | Informe con evidencias, fuentes, resultados y limitaciones |
| 16 | Presentación y dominio | FL-01–05 y CA-01–10 | Demo integral y justificación de decisiones |


**Estado Fase 04:** criterio 1 redactado (validación pendiente); criterio 2 con avance de análisis, UML y procesos, ER pendiente en Fase 07; criterio 3 aún preliminar (HLD/LLD pendientes); criterios 4–16 planificados, sin resultados reales. El criterio 7 cuenta con referencias visuales previas, no implementación. No se asigna nota ni se declara cumplimiento completo.
