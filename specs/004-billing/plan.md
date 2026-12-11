# Billing — Plan técnico SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

## Diseño y límites
- Política académica local preparada en `backend/src/HospedajeVargas.Api/Orchestration/AcademicPolicyFixture.sql`: ingreso 14:00–23:59, salida 12:00, retención 15 minutos y cancelación ordinaria antes del ingreso. El script rechaza bases cuyo nombre no sea `hv_academic_local`, exige ausencia de política activa y guarda revisión, auditoría, proyección y Outbox en una transacción. No se ejecuta en migraciones ni se atribuye al hospedaje real.
- Módulo MOD-04 (según inventario F03); esquema `billing`, contrato `IBillingFacade`. RN-005/007/008/018; decimal PEN, rangos, versiones, snapshot, intento y reversión únicos.
- Proyectos `backend/src/Modules/Billing/Contracts/Hv.Billing.Contracts.csproj` e `Implementation/Hv.Billing.csproj` según LLD, capas internas Domain/Application/Infrastructure/Presentation. El host orquesta contratos y UoW. Sin referencia a implementación ajena. No crear servicio independiente.
- Mapeo de tablas/constraints: [diccionario físico](../../docs/base-de-datos/02-diccionario-de-datos.md) y [transacciones](../../docs/base-de-datos/03-integridad-transacciones.md). Aplicar migraciones del incremento en orden con migrador único; no `EnsureCreated` como sustituto. Cotejar catálogo de [migraciones](../../docs/base-de-datos/05-migraciones-seeds-backups.md). Si una FK depende de un módulo no migrado, diferir la FK hasta M07 dentro de release controlada y no publicar datos incongruentes. No saltarse constraints para dar por completo un RF.
- API: [LLD-01](../../docs/lld/01-api-rest.md), [LLD-02](../../docs/lld/02-modulos-y-contratos.md), [seguridad](../../docs/lld/03-seguridad-errores.md), [algoritmos](../../docs/lld/04-transacciones-y-procesos.md); DTO explícito, REST mismo origen, CSRF, ProblemDetails, K donde está indicado. Sin tarjeta, pasarela, cobro ni reembolso real; el cliente no determina importe ni aprobación. Pago coordinado con Reservations. UI-H06 aprobada; T10 consumirá la revisión exacta.
- UI: ADM-05, CLI-01/02/04, OPS-03/04. Usar [sistema de diseño](../../docs/ui/01-sistema-de-diseno.md) y [fichas](../../docs/ui/02-navegacion-y-pantallas.md), nunca extras de las maquetas.
- Pruebas: [plan](../../docs/11-plan-de-pruebas.md), Gherkin del spec y las suites compartidas. La prueba de integración requiere PostgreSQL real (Testcontainers), no SQLite ni EF InMemory para invariantes.

## Entregas ordenadas
| ID único | Entregable | Predecesores | Puerta | Prueba |
| --- | --- | --- | --- | --- |
| T08 | Billing: tarifas y cotización | T06, T07 | G-BASE; G-BD; G-POL; G-API (UI-H06) | AT-RF-025–027; decimal exacto, intervalos contiguos, cambio de precio/política, no alterar historia. |
| T11 | Pago simulado y confirmación atómica | T10, T08, T04 | G-POL; G-BD; G-API | AT-RF-019/028/029, AT-X01; rechazo/duplicación y carrera con vencimiento; conteos DB. |

La tarea global tiene una sola ejecución, aunque aparezca en varios módulos (p. ej. T11 integra Billing y Reservations). Los detalles y otras tareas transversales están en [registro maestro](../../docs/sdd/02-tareas-maestras.md). Si una prueba necesita otro módulo, conservar estado parcial y verificar en T24 antes de declarar RF completo.
