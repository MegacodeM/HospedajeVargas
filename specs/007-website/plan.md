# Website — Plan técnico SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** backend P0 implementado en T07. La evidencia por escenario figura en tasks.md.

## Diseño y límites
- Módulo MOD-07 (según inventario F03); esquema `website`, contrato `IWebsiteFacade`. RN-019/020; versiones, medio persistente, contenido público, política ejecutable y revisión textual.
- Proyectos `backend/src/Modules/Website/Contracts/Hv.Website.Contracts.csproj` e `Implementation/Hv.Website.csproj` según LLD, capas internas Domain/Application/Infrastructure/Presentation. El host orquesta contratos y UoW. Sin referencia a implementación ajena. No crear servicio independiente.
- Mapeo de tablas/constraints: [diccionario físico](../../docs/base-de-datos/02-diccionario-de-datos.md) y [transacciones](../../docs/base-de-datos/03-integridad-transacciones.md). Aplicar migraciones del incremento en orden con migrador único; no `EnsureCreated` como sustituto. Cotejar catálogo de [migraciones](../../docs/base-de-datos/05-migraciones-seeds-backups.md). Si una FK depende de un módulo no migrado, diferir la FK hasta M07 dentro de release controlada y no publicar datos incongruentes. No saltarse constraints para dar por completo un RF.
- API: [LLD-01](../../docs/lld/01-api-rest.md), [LLD-02](../../docs/lld/02-modulos-y-contratos.md), [seguridad](../../docs/lld/03-seguridad-errores.md), [algoritmos](../../docs/lld/04-transacciones-y-procesos.md); DTO explícito, REST mismo origen, CSRF, ProblemDetails, K donde está indicado. Texto no modifica política ejecutable. Solo ADMIN edita, con versión. Galería P1, foto de portada P0. UI-H06 aprobada para T07, con consumo posterior en T08/T10.
- UI: PUB-01/04, ADM-07/08, ADM-09 P1. Usar [sistema de diseño](../../docs/ui/01-sistema-de-diseno.md) y [fichas](../../docs/ui/02-navegacion-y-pantallas.md), nunca extras de las maquetas.
- Pruebas: [plan](../../docs/11-plan-de-pruebas.md), Gherkin del spec y las suites compartidas. La prueba de integración requiere PostgreSQL real (Testcontainers), no SQLite ni EF InMemory para invariantes.

## Entregas ordenadas

Para EP-61, configurar `Website__MediaDirectory` con una ruta absoluta externa al código y al árbol servido por el servidor web. Montar el mismo directorio persistente en cada réplica. Conceder lectura y escritura a la identidad del servicio y restringir la modificación por otros usuarios mediante ACL del volumen. Las réplicas Linux deben compartir UID. El endpoint de medios solo lee claves generadas con metadatos confirmados en PostgreSQL.

El archivo temporal se sincroniza y renombra en el mismo volumen antes del commit. Un fallo de escritura revierte metadatos, versión, auditoría y Outbox. Una caída entre el renombrado y el commit puede dejar un archivo sin referencia, inaccesible por la ruta pública. Conservar archivos de revisiones anteriores. Para activar una política ejecutable aprobada, el migrador debe bloquear la fila de proyección `website`, cambiar la versión activa e insertar su primera revisión y su resumen operativo generado en una misma transacción. Usar revisiones crecientes entre activaciones para que una edición pendiente de EP-65 detecte el cambio de versión.
| ID único | Entregable | Predecesores | Puerta | Prueba |
| --- | --- | --- | --- | --- |
| T07 | Website: política, contenido y medio | T05, T04 | G-BASE; G-BD; G-POL; G-API (UI-H06) | AT-RF-036–039, AT-X12; público/privado, CSRF, tamaño/formato, falla de publicación; contrato política. |
| T32 | Galería ampliada P1 | T24, T25 | Aprobación adicional P1; P0 primero | AT-RF-040, invalidación, falla de media; P1 no bloquea P0. |

La tarea global tiene una sola ejecución, aunque aparezca en varios módulos (p. ej. T11 integra Billing y Reservations). Los detalles y otras tareas transversales están en [registro maestro](../../docs/sdd/02-tareas-maestras.md). Si una prueba necesita otro módulo, conservar estado parcial y verificar en T24 antes de declarar RF completo.
