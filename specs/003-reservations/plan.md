# Reservations — Plan técnico SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

## Diseño y límites
- Módulo MOD-03 (según inventario F03); esquema `reservations`, contrato `IReservationsFacade`. RN-003/006/007/009/010/012/013/016; asignaciones activas, precio congelado, historial y estancia única.
- Proyectos `backend/src/Modules/Reservations/Contracts/Hv.Reservations.Contracts.csproj` e `Implementation/Hv.Reservations.csproj` según LLD, capas internas Domain/Application/Infrastructure/Presentation. El host orquesta contratos y UoW. Sin referencia a implementación ajena. No crear servicio independiente.
- Mapeo de tablas/constraints: [diccionario físico](../../docs/base-de-datos/02-diccionario-de-datos.md) y [transacciones](../../docs/base-de-datos/03-integridad-transacciones.md). Aplicar migraciones del incremento en orden con migrador único; no `EnsureCreated` como sustituto. Cotejar catálogo de [migraciones](../../docs/base-de-datos/05-migraciones-seeds-backups.md). Si una FK depende de un módulo no migrado, diferir la FK hasta M07 dentro de release controlada y no publicar datos incongruentes. No saltarse constraints para dar por completo un RF.
- API: [LLD-01](../../docs/lld/01-api-rest.md), [LLD-02](../../docs/lld/02-modulos-y-contratos.md), [seguridad](../../docs/lld/03-seguridad-errores.md), [algoritmos](../../docs/lld/04-transacciones-y-procesos.md); DTO explícito, REST mismo origen, CSRF, ProblemDetails, K donde está indicado. No confirmación HTTP independiente; no duplicar asignaciones; H-02/04 y UI-H06 pendientes. Pago y checkout en UoW con Billing/Rooms.
- UI: PUB-01/02, CLI-01–04, OPS-01–05. Usar [sistema de diseño](../../docs/ui/01-sistema-de-diseno.md) y [fichas](../../docs/ui/02-navegacion-y-pantallas.md), nunca extras de las maquetas.
- Pruebas: [plan](../../docs/11-plan-de-pruebas.md), Gherkin del spec y las suites compartidas. La prueba de integración requiere PostgreSQL real (Testcontainers), no SQLite ni EF InMemory para invariantes.

## Entregas ordenadas
| ID único | Entregable | Predecesores | Puerta | Prueba |
| --- | --- | --- | --- | --- |
| T10 | Reservas pendientes, disponibilidad y expiración | T05, T06, T07, T08, T04 | G-BASE; G-BD; G-POL; G-OPS (H-02/H-04); G-API | AT-RF-016/017/018/020/021; AT-X02/03/09, 10 rondas 2 solicitudes y una 20; consultas SQL de invariantes. Completar AT-X05 con T15. |
| T11 | Pago simulado y confirmación atómica | T10, T08, T04 | G-POL; G-BD; G-API | AT-RF-019/028/029, AT-X01; rechazo/duplicación y carrera con vencimiento; conteos DB. |
| T12 | Cancelación, no-show y reversión | T11 | G-POL; G-OPS | AT-RF-022, AT-X07/11; límites horarios, rol, reversión por fecha, carrera pago/cancelación. |
| T13 | Estancias: check-in y check-out | T11, T12, T06, T04 | G-POL; G-OPS; G-BD | AT-RF-023/024, AT-X04/06/10; fallo inducido antes de tarea y rollback completo; prolongación bloquea nuevo ingreso. |

La tarea global tiene una sola ejecución, aunque aparezca en varios módulos (p. ej. T11 integra Billing y Reservations). Los detalles y otras tareas transversales están en [registro maestro](../../docs/sdd/02-tareas-maestras.md). Si una prueba necesita otro módulo, conservar estado parcial y verificar en T24 antes de declarar RF completo.
