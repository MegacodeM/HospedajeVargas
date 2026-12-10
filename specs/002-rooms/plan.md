# Rooms — Plan técnico SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

## Diseño y límites
- Módulo MOD-02 (según inventario F03); esquema `rooms`, contrato `IRoomsFacade`. RN-004/014/015/016/019; tipos, cuarto, tres estados independientes, tarea por estancia, bloqueos e historia.
- Proyectos `backend/src/Modules/Rooms/Contracts/Hv.Rooms.Contracts.csproj` e `Implementation/Hv.Rooms.csproj` según LLD, capas internas Domain/Application/Infrastructure/Presentation. El host orquesta contratos y UoW. Sin referencia a implementación ajena. No crear servicio independiente.
- Mapeo de tablas/constraints: [diccionario físico](../../docs/base-de-datos/02-diccionario-de-datos.md) y [transacciones](../../docs/base-de-datos/03-integridad-transacciones.md). Aplicar migraciones del incremento en orden con migrador único; no `EnsureCreated` como sustituto. Cotejar catálogo de [migraciones](../../docs/base-de-datos/05-migraciones-seeds-backups.md). Si una FK depende de un módulo no migrado, diferir la FK hasta M07 dentro de release controlada y no publicar datos incongruentes. No saltarse constraints para dar por completo un RF.
- API: [LLD-01](../../docs/lld/01-api-rest.md), [LLD-02](../../docs/lld/02-modulos-y-contratos.md), [seguridad](../../docs/lld/03-seguridad-errores.md), [algoritmos](../../docs/lld/04-transacciones-y-procesos.md); DTO explícito, REST mismo origen, CSRF, ProblemDetails, K donde está indicado. H-01/H-04/UI-H01 requieren aprobación; no actualizar ocupación/limpieza arbitrariamente ni exponer huésped a limpieza.
- UI: PUB-02/03, ADM-03/04, OPS-01/06/07, LIM-01/02/03. Usar [sistema de diseño](../../docs/ui/01-sistema-de-diseno.md) y [fichas](../../docs/ui/02-navegacion-y-pantallas.md), nunca extras de las maquetas.
- Pruebas: [plan](../../docs/11-plan-de-pruebas.md), Gherkin del spec y las suites compartidas. La prueba de integración requiere PostgreSQL real (Testcontainers), no SQLite ni EF InMemory para invariantes.

## Entregas ordenadas
| ID único | Entregable | Predecesores | Puerta | Prueba |
| --- | --- | --- | --- | --- |
| T06 | Tipos y habitaciones | T05, T04 | G-BASE; G-BD; G-POL; G-OPS (H-01) | AT-RF-007/008, fixtures de alta/baja y límites. Comprobar invariantes de desactivación de nuevo tras T10/T13/T14. |
| T09 | Publicar habitaciones y catálogo | T06, T07, T08 | G-BASE; G-POL; G-UI | AT-RF-009/010; acceso anónimo, filtrado, publicación/version y archivo inválido. |
| T16 | Tablero operativo | T10, T13, T14, T15 | G-UI | AT-RF-011; comprobar estados actuales vs rango y autorización. |
| T14 | Asignación y ejecución de limpieza | T13, T05 | G-POL; G-OPS; G-API (UI-H01); G-UI | AT-RF-012/013 y cierre de RF-004; una tarea, permisos y versiones, denegar reasignación en curso; UX-T06/07 en T24. |
| T15 | Incidencias y mantenimiento | T10, T13, T14 | G-OPS (H-04); G-BD; G-POL | AT-RF-014/015, AT-X05; cerrar mismo día, medianoche, múltiples bloqueos, verificar entrada y oferta hoy. |

La tarea global tiene una sola ejecución, aunque aparezca en varios módulos (p. ej. T11 integra Billing y Reservations). Los detalles y otras tareas transversales están en [registro maestro](../../docs/sdd/02-tareas-maestras.md). Si una prueba necesita otro módulo, conservar estado parcial y verificar en T24 antes de declarar RF completo.
