# T24 — Evidencia local de regresión

**Actualización T24-A, 12/12/2026:** la sesión instrumentada exitosa, la matriz individual de los 38 RF P0, los E2E originales y el registro de defectos están en `t24-a/cobertura.md`, `t24-a/matriz-rf.md`, `t24-a/matriz-e2e.md` y `t24-a/defectos-y-accesibilidad.md`. Estas referencias actualizan los resultados históricos de abajo sin borrar los fallos anteriores. T24 permanece PARCIAL.

Fecha: 12/12/2026. Base: `8ccb6d4d8c988b594af6ae93a410e4a9a73b0c66`. Datos sintéticos, HTTPS y PostgreSQL 18.1 efímero; reloj de estancia de fixture para T22–T23. La aceptación académica está pendiente.

| ID | Prueba | Resultado | Evidencia | Pendiente |
|---|---|---|---|---|
| BUILD | Backend `dotnet build --no-restore -v:q` | VERIFICADA: 0 errores, 0 advertencias | Salida local | — |
| FRONT | `npm run typecheck`, `npm run lint`, `npm run build` | VERIFICADA | Salida local tras añadir axe como dependencia de pruebas | — |
| UNIT | `dotnet test tests/UnitTests/Hv.UnitTests.csproj --no-build --no-restore --collect:'XPlat Code Coverage'` | 52/52 | `cobertura-unitaria-final/`; incluye rechazo de reutilización de cotización por otro actor o reserva | — |
| ARCH | `dotnet test tests/ArchitectureTests/Hv.ArchitectureTests.csproj --no-build --no-restore -v:q` | 10/10 | Salida local | La suite no demuestra por sí sola todos los contratos OpenAPI |
| INTEG | `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-build --no-restore` | 33/33 tras corrección; antes 32/33 en ambas ejecuciones inicial e instrumentada | En la segunda, `PostgresRedisSpikeTests.Real_services_enforce_constraints_and_shared_rollback` agotó el timeout HTTP de 2 s al esperar `/health/ready`. Repetición aislada antes y después de corregir el reintento: 1/1 cada vez. Cobertura de integración en `cobertura-integracion/` | La corrida 33/33 no fue instrumentada; cobertura corresponde a la corrida anterior 32/33 |
| E2E-PORTAL | `frontend/scripts/e2e-t20.ps1` | Primera ejecución 12/13: timeout en `/registro`; repetición aislada 13/13 y desconexión 1/1; repetición con búsqueda de fechas liberadas 13/13 y 1/1 | `portal/`, `cliente-repeticion/`, `cliente-fechas/` | El fallo inicial no tiene causa confirmada |
| E2E-ADMIN | `frontend/scripts/e2e-t21.ps1` | 8/8 | `frontend/tests/e2e/admin.spec.ts` y `t21-validation.spec.ts` | Contrastar todos los criterios E2E-05 |
| E2E-RECEP | `frontend/scripts/e2e-t22.ps1` | 5/5 | `frontend/tests/e2e/t22.spec.ts` | Reloj fixture; no equivale a validación de dos réplicas |
| E2E-LIMPIEZA | `frontend/scripts/e2e-t23.ps1` | 1/1 | `frontend/tests/e2e/t23.spec.ts` | Reloj fixture |
| UX-AUTO | axe-core/Playwright, cinco vistas y 360/768/1440 | 15 análisis sin violaciones tras esperar H1 | `accesibilidad/axe-vistas-listas.json`; `frontend/tests/e2e/t24-accessibility.spec.ts` | Son cinco vistas, no todos los estados, formularios y diálogos. Revisión manual de foco, contraste y teclado pendiente |
| SECRETOS | Búsqueda limitada de firmas privadas RSA/EC/OpenSSH, AKIA, ghp y github_pat en archivos rastreados | Sin coincidencias para esas firmas; `.env.example` es el único archivo `.env` rastreado | `git grep -Il` y `git ls-files` | No equivale a inspección exhaustiva de secretos, historial o logs |

## E2E originales

Los nombres y criterios completos están en `docs/11-plan-de-pruebas.md` §4. Las suites ejecutadas aportan evidencia, pero una suite verde no certifica automáticamente todos los criterios del escenario.

| ID | Evidencia observada | Estado y pendiente |
|---|---|---|
| E2E-01 | `public.spec.ts`, `customer.spec.ts`, acceso de personal en T21–T23 | PARCIAL: contrastar revocación y preservación de selección en el recorrido íntegro. |
| E2E-02 | Reserva/pago y pruebas de reintento de `customer.spec.ts` | PARCIAL: verificar cada criterio original, incluyendo importe, código y recarga sin duplicación. |
| E2E-03 | Cancelación, reversión, búsqueda de las mismas fechas liberadas y acceso ajeno en `customer.spec.ts` | PARCIAL: verificar la unicidad de reversión en el recorrido. |
| E2E-04 | `t22.spec.ts` y `t23.spec.ts` recorren estancia y limpieza | PARCIAL: contrastar todos los negativos originales con los resultados de integración. |
| E2E-05 | `admin.spec.ts` modifica portada y servicio y comprueba vista pública | PARCIAL: invalidación Redis T25 y archivo en ambas réplicas T26 pendientes. |
| E2E-06 | Permisos y propiedad en suites UI e integración | PARCIAL: matriz completa 401/403/404 y logout entre réplicas pendiente. |

## Alcance pendiente

- Para cada grupo de RF P0 se identificaron pruebas candidatas en la regresión; el estado de cada AT es **PARCIAL**, no una declaración de aceptación integral:

| AT-RF | Evidencia candidata en `backend/tests/IntegrationTests` y `frontend/tests/e2e` | Pendiente |
|---|---|---|
| 001–005 | `HttpsCsrfTests`, `public.spec.ts`, `admin.spec.ts` | Completar matriz por endpoint, propiedad y variantes de sesión |
| 007–008 | `RoomInventoryTests`, `t21-validation.spec.ts` | Contrastar negativos originales por separado |
| 009–010 | `RoomCatalogTests`, `public.spec.ts`, `admin.spec.ts` | Variantes Redis y réplicas T25–T26 |
| 011 | `OperationsBoardBatchTests`, `t22.spec.ts` | Contrastar todos los estados originales |
| 012–013 | `CleaningTests`, `t22.spec.ts`, `t23.spec.ts` | Reconciliar todos los negativos y autorizaciones |
| 014–015 | `OperationalTests`, `OperationalConcurrencyTests`, `t21-validation.spec.ts`, `t23.spec.ts` | Contrastar todos los casos de bloqueo y cierre |
| 016–018 | `ReservationHttpConcurrencyTests`, `OperationalConcurrencyTests`, `customer.spec.ts`, `t22.spec.ts` | Contrastar cada Gherkin y negativos originales |
| 019–020 | `SimulatedPaymentTests`, `ReservationExpiryTests`, `customer.spec.ts` | Reconciliar tiempos y variantes de dos réplicas |
| 021–022 | `ReservationAccessTests`, `CancellationTests`, `customer.spec.ts` | Completar contraste de propiedad y escenarios de cancelación |
| 023–024 | `StayTests`, `t22.spec.ts`, `t23.spec.ts` | Contrastar cada fallo y variante original |
| 025–027 | `PricingTests`, `QuoteTests`, `admin.spec.ts`, `customer.spec.ts` | Completar contraste por criterio de tarifas y cotización |
| 028–029 | `SimulatedPaymentTests`, `customer.spec.ts`, `t22.spec.ts` | Contrastar todos los negativos y constancias |
| 030–031 | `NotificationsIntegrationTests`, `NotificationsHttpsTests`, `customer.spec.ts`, `t23.spec.ts` | Contrastar todos los productores y permisos |
| 032–035 | `ReportingIntegrationTests`, `ReportingHttpsTests`, `t21-validation.spec.ts` | Contrastar todos los filtros y acciones auditables |
| 036–039 | `WebsiteContentTests`, `public.spec.ts`, `admin.spec.ts` | Invalidación y réplicas pendientes; contrastar condiciones de política |

RF-006 y RF-040 son P1 diferidos.
- AT-X01–07 y AT-X09–12: existen pruebas locales de locks, rollback y SQL en `backend/tests/IntegrationTests/`; falta contrastar cada criterio y su ejecución individual. AT-X08 corresponde a T25; variantes de dos réplicas, T26.
- Consultas ejecutadas por pruebas que pasaron en la primera suite: `CancellationTests` comprueba cero reversiones duplicadas y asignaciones activas de canceladas; `CleaningTests` comprueba cero tareas duplicadas por estancia y tareas activas asignadas a trabajadores inactivos; `OperationalConcurrencyTests` comprueba ausencia de conflictos de mantenimiento y asignaciones; `NotificationsIntegrationTests` comprueba un consumo y un aviso tras reentrega. No sustituye la ejecución y el contraste de todas las consultas documentadas.
- RNF-01/02/03/09/11/12/15: PARCIAL; no se ha demostrado la matriz completa de permisos, cobertura, accesibilidad manual ni objetivos operativos. No se aprobaron RNF dependientes de T25–T29.
- El dataset funcional de 25 habitaciones, 5 tipos, al menos 4 empleados y 10 clientes no se acreditó con los fixtures pequeños usados aquí.
- Cobertura de líneas combinada: unión por ensamblado, archivo y número de línea de los informes Cobertura unitario final y de integración instrumentada. Una línea se considera cubierta si cualquiera de las dos ejecuciones la cubre. Integración terminó 32/33; el host iniciado como proceso externo no necesariamente está instrumentado. No se excluyeron archivos de los ensamblados listados:

| Ensamblado | Implementación completa | Solo carpeta Domain |
|---|---:|---:|
| Identity | 1502/1770 (84,86 %) | 11/26 (42,31 %) |
| Rooms | 486/806 (60,30 %) | 56/57 (98,25 %) |
| Reservations | 440/469 (93,82 %) | 7/7 (100 %) |
| Billing | 223/398 (56,03 %) | Sin líneas instrumentables |

Billing tiene reglas críticas en otras capas; Rooms incluye limpieza. No se afirma el 80 % del dominio crítico ni se equipara cobertura de líneas con RF completados. La prueba nueva comprueba el ámbito de la cotización, no elimina la brecha de cobertura global.
