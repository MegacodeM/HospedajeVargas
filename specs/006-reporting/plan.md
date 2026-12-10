# Reporting — Plan técnico SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

## Diseño y límites
- Módulo MOD-06 (según inventario F03); esquema `reporting`, contrato `IReportingFacade`. RN-018/020; hechos de inventario, estancia efectiva, bloqueos, pagos/reversiones y auditoría.
- Proyectos `backend/src/Modules/Reporting/Contracts/Hv.Reporting.Contracts.csproj` e `Implementation/Hv.Reporting.csproj` según LLD, capas internas Domain/Application/Infrastructure/Presentation. El host orquesta contratos y UoW. Sin referencia a implementación ajena. No crear servicio independiente.
- Mapeo de tablas/constraints: [diccionario físico](../../docs/base-de-datos/02-diccionario-de-datos.md) y [transacciones](../../docs/base-de-datos/03-integridad-transacciones.md). Aplicar migraciones del incremento en orden con migrador único; no `EnsureCreated` como sustituto. Cotejar catálogo de [migraciones](../../docs/base-de-datos/05-migraciones-seeds-backups.md). Si una FK depende de un módulo no migrado, diferir la FK hasta M07 dentro de release controlada y no publicar datos incongruentes. No saltarse constraints para dar por completo un RF.
- API: [LLD-01](../../docs/lld/01-api-rest.md), [LLD-02](../../docs/lld/02-modulos-y-contratos.md), [seguridad](../../docs/lld/03-seguridad-errores.md), [algoritmos](../../docs/lld/04-transacciones-y-procesos.md); DTO explícito, REST mismo origen, CSRF, ProblemDetails, K donde está indicado. No calcular desde estados actuales solamente, ni inventar KPIs; H-04/H-06 y corte histórico aprobados antes del informe.
- UI: ADM-06 y ADM-01 indicadores respaldados. Usar [sistema de diseño](../../docs/ui/01-sistema-de-diseno.md) y [fichas](../../docs/ui/02-navegacion-y-pantallas.md), nunca extras de las maquetas.
- Pruebas: [plan](../../docs/11-plan-de-pruebas.md), Gherkin del spec y las suites compartidas. La prueba de integración requiere PostgreSQL real (Testcontainers), no SQLite ni EF InMemory para invariantes.

## Entregas ordenadas
| ID único | Entregable | Predecesores | Puerta | Prueba |
| --- | --- | --- | --- | --- |
| T18 | Reporting: informes y auditoría | T03, T12, T13, T15, T16, T17 | G-OPS (corte H-04/06); G-BD | AT-RF-032–035, fixtures 25%, N/D, reversión posterior/negativa; auditoría con correlación; sin KPI ficticio. |

La tarea global tiene una sola ejecución, aunque aparezca en varios módulos (p. ej. T11 integra Billing y Reservations). Los detalles y otras tareas transversales están en [registro maestro](../../docs/sdd/02-tareas-maestras.md). Si una prueba necesita otro módulo, conservar estado parcial y verificar en T24 antes de declarar RF completo.
