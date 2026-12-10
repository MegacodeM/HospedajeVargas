# FASE 04E — Revisión, decisiones pendientes y Codex

**Proyecto:** Hospedaje Vargas (HV-2026) · Fase 04 · 10/12/2026  
**Estado:** propuesta de modelado para revisión; no es implementación ni evidencia de pruebas.  
**Base normativa:** `docs/01-analisis-del-problema.md` a `docs/06-reglas-de-negocio.md` (sin cambios). RF/RNF/RN y DP conservan sus IDs. Si existe contradicción, detener el incremento y resolver mediante control de cambios. DP-01–10 pendientes de aprobación/comprobación. Un hospedaje, cinco actores, cuatro roles, siete módulos.

## 1. Hallazgos y decisiones de modelado
Estas observaciones no cambian las fases 01–03. Resolver en el documento normativo y registrar aprobación antes de implementar el incremento afectado.

| ID | Hallazgo / origen | Propuesta para revisión | Momento / responsable |
|---|---|---|---|
| H-01 | RF-008/RN-014/016/FL-03 permiten limpieza inicial PENDIENTE, pero tarea automática solo se origina en check-out (RF-024). No se define cómo preparar una habitación nueva sucia. | Para MVP exigir alta inicial LIMPIA tras verificación física del ADMIN; alternativa: especificar una tarea de limpieza inicial adicional con origen distinto y su unicidad. No modelar esa creación como ya aprobada. | Antes de LLD/BD; estudiante y ADMIN si existe. |
| H-02 | RN-016 menciona entrada posterior a horario de limpieza esperado, sin definir una hora o duración estimada. | No inventar tiempo fijo; conservar búsqueda por intervalos y mostrar riesgo operativo; definir criterio de oferta del mismo día y prueba de estancia prolongada antes de implementar RF-016. | Fase 06 / aprobación operativa. |
| H-03 | RN-006/007/008 y DP-03 exigen hora UTC y expiración inclusiva bajo bloqueo. | En LLD elegir lectura de reloj efectivo después de adquirir control (no depender de tiempo congelado al inicio de una transacción larga); definir orden de locks e idempotencia entre módulos y réplicas. | Fase 06/07, estudiante. |
| H-04 | RN-015: bloqueo crítico inmediato desde hoy local, cierre efectivo UTC; reservas por fechas locales. | Precisar en LLD/BD cómo comparar bloqueo temporal con noches y cómo cerrar dentro del día sin impedir nuevas asignaciones válidas; retener historial. | Fase 06/07, estudiante y ADMIN si existe. |
| H-05 | RN-017/020 y RNF-06/15 requieren entrega durable y auditoría sin perder eventos ni acoplar módulos. | Elegir mecanismo transaccional local/reintento, estrategia de claves de sesión y medio persistente compartido en HLD/LLD; no añadir broker o microservicio sin necesidad. | Fase 05/06. |
| H-06 | RN-018 requiere historial de ocupación y bloqueos para denominador histórico, además de reversión por fecha propia. | Mantener granularidad temporal e historia suficientes en BD; incluir caso de N/D y neto negativo. | Fase 07. |
| H-07 | DP-01 y DP-10 continúan pendientes externos; SDD no confirmado, datos de campo y PDF regional original pendientes; recursos y plazo no garantizados. | Presentar como caso simulado mientras no haya validación; comprobar infraestructura, herramientas y cuota antes de despliegue. | Estudiante/docente. |

**Decisiones tomadas solo para el modelado:** se adopta un CU por RF para trazabilidad; se agrupan historias por resultado; se representan módulos como participantes lógicos; se añade un modelo conceptual sin entidades físicas y dos BPMN macro no ejecutables. Los permisos exactos y condiciones prevalecen sobre la vista general. No se aprueban automáticamente las propuestas DP.

## 2. Prompt para Codex (revisión documental, no implementar)

```text
Actúa como arquitecto de software senior. Proyecto Hospedaje Vargas.
Revisa docs/01-analisis-del-problema.md a docs/06-reglas-de-negocio.md
y docs/diagramas/00-indice-fase04.md, 01-casos-de-uso.md,
02-procesos-as-is-to-be.md, 03-historias-de-usuario.md,
04-matriz-de-trazabilidad.md y 05-revision-y-pendientes.md.
Verifica existencia de archivos de diagramas y sus IDs.
Comprueba cinco actores, cuatro roles, siete módulos, 40 RF (38 P0/2 P1),
15 RNF, 20 RN, 40 CU, 20 HU y 52 AT de Fase 03.
Prioriza concurrencia, vencimiento y pago, cancelación, check-in/out, tarea
única, permisos, mantenimiento e imágenes/caché. Comprueba H-01 a H-07.
Si Java/PlantUML ya está disponible, verifica sintaxis sin instalar ni modificar
archivos del proyecto; de lo contrario declara pendiente de render.
No inventes entrevistas, resultados, permisos ni políticas. No programes,
no crees proyectos, endpoints, migraciones, ni modifiques documentos.
Devuelve máximo 10 hallazgos con gravedad, archivo/ID y recomendación,
y señala si podemos continuar a HLD sin implementar.
```

## 3. Puerta de entrega
- Los 16 criterios se mantienen; criterio 02 avanza en análisis y modelado; ER y HLD/LLD no se completan aquí.
- Verificar los diagramas en el entorno de estudiante. Registrar las observaciones y las decisiones aprobadas antes de programar.
- No pedir a Codex reescribir todos los documentos; usar el prompt de auditoría una vez y resolver hallazgos concretos.

## 4. Huellas de los seis documentos de entrada

Cotejo con el ZIP Fases 01 a 03; útil para identificar la versión de partida, no certifica veracidad del caso de estudio.

| Archivo | SHA-256 |
|---|---|
| `01-analisis-del-problema.md` | `528bf31849408c5f308296f61ca00842d5623b6a16a6566af3d9002793a14e60` |
| `02-alcance-y-objetivos.md` | `4177d5956c53d26aa036f77881247a54f42c4b7f92e4443166a708d754ee5d04` |
| `03-actores-y-flujos.md` | `f25d08bcbfaa90012158539db4da6e2ec5b796340a157ef73832ffbbade6d305` |
| `04-requerimientos-funcionales.md` | `62a5bec149a9080db2a377f7ae1a54834c4ec0960f0f5f6acb7c4dbb96440f86` |
| `05-requerimientos-no-funcionales.md` | `ddda6475c4e3983bac518632bec97d1402e505e951e76c06343ad224284d89de` |
| `06-reglas-de-negocio.md` | `a7a7b1196d57643ce01bc50e43996dc4286330d85f49bb5493a7c8398baac6f6` |
