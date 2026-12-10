# FASE 07 — Diseño de la base de datos PostgreSQL

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 07** · **Estado:** propuesta documental para aprobación. No hay migraciones ejecutadas, base creada ni resultados de pruebas.

## 1. Propósito y fuentes internas
Diseño para un hospedaje con múltiples habitaciones, cinco actores y cuatro roles autenticados, siete módulos en un monolito modular, PostgreSQL 18 como fuente de verdad, EF Core/Npgsql, Redis exclusivamente caché. El diseño responde a OE01–OE06, 40 RF, 15 RNF y 20 RN. No agrega empresa, sucursal, pasarela real, ni almacén analítico independiente.

Se cotejaron las fuentes locales de las fases 01–06: [problema](01-analisis-del-problema.md), [alcance](02-alcance-y-objetivos.md), [actores](03-actores-y-flujos.md), [RF](04-requerimientos-funcionales.md), [RNF](05-requerimientos-no-funcionales.md), [RN](06-reglas-de-negocio.md), [modelado y hallazgos](diagramas/05-revision-y-pendientes.md), [HLD](07-arquitectura-HLD.md), [11 ADR](arquitectura/00-indice.md), [LLD](08-arquitectura-LLD.md), [API](lld/01-api-rest.md), [contratos](lld/02-modulos-y-contratos.md), [seguridad](lld/03-seguridad-errores.md), [transacciones](lld/04-transacciones-y-procesos.md), [trazabilidad](lld/05-trazabilidad-y-pendientes.md). Inventario reproducible de las fuentes en BD-07. Los documentos previos conservan sus identificadores y precedencia normativa; H-01/02/04, DP y LLD-DP siguen pendientes de aprobación. El diseño no valida datos del hospedaje real ni sustituye pruebas.

## 2. Decisión y alcance físico
Una base `hospedaje_vargas` por entorno (dev/test/demo), no una base por módulo. Siete schemas como propiedad de escrituras, no como microservicios. Tablas de infraestructura dentro del schema propietario. Los módulos intercambian IDs y DTO a través de contratos; las FK físicas entre schemas protegen integridad, no autorizan navegación EF o escrituras cruzadas. El host coordina una conexión/transacción compartida; todas las mutaciones críticas con auditoría y outbox cuando aplica.

| Schema | Tablas propuestas | Propietario / RF |
|---|---:|---|
| `identity` | 11 | Identity 001–006; infraestructura K |
| `rooms` | 10 | Rooms 007–015 |
| `reservations` | 8 | Reservations 016–024 |
| `billing` | 7 | Billing 025–029 |
| `notifications` | 2 | Notifications 030–031 |
| `reporting` | 1 | Reporting 032–035 |
| `website` | 10 | Website 036–040 |
| **Total** | **49** | Incluye ocho tablas Outbox y siete tablas estándar Identity; galería P1 |

El diccionario define 359 atributos (no cuenta tablas de historial EF, extensiones o metadatos del motor). Se han separado hechos históricos y proyecciones de lectura; no se crean tablas para `Money`, `Quote`, `OccupancyReport`, `RevenueReport` ni `ReservationReport`. No duplicar almacén de sesiones ni fuente de verdad en Redis.

## 3. Modelos y normalización
[BD-01](base-de-datos/01-modelos-normalizacion.md): entidades conceptuales, relaciones y cardinalidades, modelo relacional e identificación de dependencias funcionales, 1FN/2FN/3FN y redundancias físicas deliberadas con controles. [BD-02](base-de-datos/02-diccionario-de-datos.md): cada tabla, atributo, tipo, nulos, PK, FK, CHECK, UNIQUE. [BD-03](base-de-datos/03-integridad-transacciones.md): diseño de restricciones y transacciones. [BD-04](base-de-datos/04-indices-reportes.md): índices, consultas, historial y evaluación. [BD-05](base-de-datos/05-migraciones-seeds-backups.md): migraciones, datos sintéticos, seguridad operacional, recuperación. [BD-06](base-de-datos/06-trazabilidad.md): trazabilidad completa. [BD-07](base-de-datos/07-revision-y-codex.md): hallazgos, fuentes técnicas, instrucciones de revisión y verificación. [BD-08](base-de-datos/08-indice-diagramas.md): 11 diagramas PlantUML editables.

## 4. Invariantes de mayor prioridad
1. Una habitación física por reserva y una asignación por reserva. Fechas [entrada,salida), exclusión GiST de asignaciones activas usando btree_gist, estado persistente; vencimiento se resuelve transaccionalmente, nunca predicado con now().
2. Estado de asignación espejado por FK compuesta con ON UPDATE CASCADE y `active` calculado; no se crean reservas sin asignación, contacto, detalle nocturno e historial mediante UoW. Validación de existencia/consistencia intertabla mediante comandos, pruebas e invariantes postcommit, no atribuirlo solo a CHECK.
3. Un pago aprobado máximo, reversión completa máxima, ambos sin datos bancarios; precio y política congelados por referencias inmutables y detalle nocturno. Pago/aprobación y confirmación, cancelación y reversión: atómicos.
4. Una estancia activa por habitación aun si su rango previsto venció. Check-out libera y crea una única tarea por estancia, dentro de misma transacción. No mezclar ocupación, limpieza y operatividad.
5. Mantenimiento planificado y crítica abierta se evalúan bajo mismo lock de habitación que reserva; una incidencia crítica puede afectar reserva previa y no la borra. No usar una exclusión conjunta bloqueos/reservas.
6. Sesiones revocables compartidas; último ADMIN protegido; autorización por rol/propiedad en backend, no solo FK. Reintentos con K y huella; outbox local por productor con lease y consumidor deduplicado, auditoría append-only. Las restricciones no prueban seguridad ni sustituyen pruebas.
7. Historial temporal para ocupación nocturna, ingresos por caja simulada, inventario y bloqueos. No editar historia para liberar fechas. Identificar datos ficticios y no publicar información real.

## 5. Flujo de implementación posterior
No crear tablas manualmente ahora. Aprobar políticas y decisiones físicas → spike EF/Npgsql y PostgreSQL real → migraciones en orden y FKs cruzadas → seeds sintéticos → Testcontainers, pruebas de invariantes y planes de consulta → restauración aislada → despliegue autorizado. El modelo inicial es una especificación: cualquier ajuste de EF/Identity que cambie la semántica requiere registro y actualización de las referencias.

## 6. Estado de la entrega y próxima fase
Fases 01–07 redactadas, no aprobadas de forma automática. Pendientes: validación de caso, fuentes regionales, infraestructura/SDD, H-01/02/04, diseño físico y pruebas. Fase 08 UX/UI; Fase 09 SDD + plan pruebas/DevOps y consolidación de las nueve fases en un ZIP raíz con instrucciones y prompts para Codex. No hay implementación, SQL aplicado, benchmarks, backup ejecutado ni evidencia de producción.
