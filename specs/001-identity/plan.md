# Identity — Plan técnico SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

## Diseño y límites
- Módulo MOD-01 (según inventario F03); esquema `identity`, contrato `IIdentityFacade`. RN-001/002/011/020, ADR-006; cuentas, sesión, throttle, guardia ADMIN, K del host; claves compartidas.
- Proyectos `backend/src/Modules/Identity/Contracts/Hv.Identity.Contracts.csproj` e `Implementation/Hv.Identity.csproj` según LLD, capas internas Domain/Application/Infrastructure/Presentation. El host orquesta contratos y UoW. Sin referencia a implementación ajena. No crear servicio independiente.
- Mapeo de tablas/constraints: [diccionario físico](../../docs/base-de-datos/02-diccionario-de-datos.md) y [transacciones](../../docs/base-de-datos/03-integridad-transacciones.md). Aplicar migraciones del incremento en orden con migrador único; no `EnsureCreated` como sustituto. Cotejar catálogo de [migraciones](../../docs/base-de-datos/05-migraciones-seeds-backups.md). Si una FK depende de un módulo no migrado, diferir la FK hasta M07 dentro de release controlada y no publicar datos incongruentes. No saltarse constraints para dar por completo un RF.
- API: [LLD-01](../../docs/lld/01-api-rest.md), [LLD-02](../../docs/lld/02-modulos-y-contratos.md), [seguridad](../../docs/lld/03-seguridad-errores.md), [algoritmos](../../docs/lld/04-transacciones-y-procesos.md); DTO explícito, REST mismo origen, CSRF, ProblemDetails, K donde está indicado. No revelar existencia de cuenta ni permitir rol público. Desactivar trabajador con tarea en curso se rechaza; pendientes reasignadas previamente.
- UI: AUTH-01/02, COM-01, ADM-02; CLI-05 solo P1. Usar [sistema de diseño](../../docs/ui/01-sistema-de-diseno.md) y [fichas](../../docs/ui/02-navegacion-y-pantallas.md), nunca extras de las maquetas.
- Pruebas: [plan](../../docs/11-plan-de-pruebas.md), Gherkin del spec y las suites compartidas. La prueba de integración requiere PostgreSQL real (Testcontainers), no SQLite ni EF InMemory para invariantes.

## Entregas ordenadas
| ID único | Entregable | Predecesores | Puerta | Prueba |
| --- | --- | --- | --- | --- |
| T05 | Identity P0 | T02, T03 | G-BASE; G-BD; G-POL (DP-09) | AT-RF-001–005, AT-NF-01/02; roles/propiedad, CSRF, sesión cruzada, último ADMIN y trabajador con tarea. |
| T31 | Perfil cliente P1 | T24 | Aprobación adicional P1; P0 primero | AT-RF-006; prueba dueño/ajeno, no PII. |

La tarea global tiene una sola ejecución, aunque aparezca en varios módulos (p. ej. T11 integra Billing y Reservations). Los detalles y otras tareas transversales están en [registro maestro](../../docs/sdd/02-tareas-maestras.md). Si una prueba necesita otro módulo, conservar estado parcial y verificar en T24 antes de declarar RF completo.
