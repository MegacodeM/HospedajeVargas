# BD-07 — Revisión, decisiones y auditoría Codex

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 07** · **Estado:** propuesta documental para aprobación. No hay migraciones ejecutadas, base creada ni resultados de pruebas.

## 1. Revisión de fuentes y decisiones pendientes
Fuentes exactas de conversación: seis archivos Markdown F01–03 y ZIP F04–06 extraídos en copia de trabajo; los originales no se modifican. Se inventariaron todos los documentos Markdown y se cotejaron las secciones de alcance/objetivos, permisos, reglas, modelos, API y transacciones pertinentes al diseño. No se verificó nuevamente la fuente estadística regional original ni se aprobó política del hospedaje. 

| Hallazgo original | Solución de diseño F07 | Estado |
|---|---|---|
| H-01 | room.cleaning al alta; tarea única por stay, no tarea inicial implícita; propuesta alta LIMPIA previa inspección | pendiente aprobación; si alta sucia, especificar nueva tarea/origen y actualizar RF/RN/AT |
| H-02 | separación estado actual/rango; mismo día solo preparada como propuesta conservadora | requiere aprobación vs RN-016/AT-RF-016, no aplicar silenciosamente |
| H-03 | lock ordenado, clock_timestamp post-lock, expiry en UoW, K | diseño propuesto, prueba real pendiente |
| H-04 | room_blocks rango local y marcas reales; crítico cierre inmediato; propuesta corte de noche planificada BD-04 | pendiente aprobación de semántica y cierre anticipado |
| H-05 | outbox por productor, lease/ACK, dedupe, audit, sesiones/claves compartidas | diseño propuesto, spike y pruebas pendientes |
| H-06 | inventory_history, estancia real, bloqueos UTC, versiones tarifas/política, reversión por fecha | diseño físico propuesto, verificar fixtures |
| H-07 | caso académico/real, fuentes regionales, herramientas, cuota, SDD, VPS/dominio | pendiente externo, no simular validación |

## 2. Nuevas decisiones físicas para aprobación
| ID | Decisión propuesta y motivo | Validación / alternativa |
|---|---|---|
| BD-DP01 | asignación con PK reservation_id y FK espejo ON UPDATE CASCADE + active generado; conserva tabla LLD y elimina divergencia de estado hijo | spike PostgreSQL/EF; alternativa EXCLUDE en reservas o FK diferible + UoW si se acuerda ADR sucesor |
| BD-DP02 | versión física de tarifa base y festiva (id físico, series_id estable festiva); política versionada inmutable y texto separado; historial sin sobreescritura | pruebas de cotización y congelado; no cambiar reglas vía texto |
| BD-DP03 | siete tablas estándar Identity + role único, sesiones, HMAC throttle y guardia admin; K técnica del host en identity | confirmar mapeo exacto del proveedor .NET 10 y schema version, no duplicar credenciales ni roles; aprobar ubicación K |
| BD-DP04 | cuatro productores outbox actuales, dos tablas por schema, UUID global; consumir con dedupe | confirmar catálogo evento/destinos, test lease, caída y replay; si nuevo productor, revisar diseño |
| BD-DP05 | índice único de tarea abierta por habitación y FK estancia/cuarto; H-01 alta inspeccionada | aprobar H-01/AT antes de implementar, adaptar si se agrega tarea inicial |
| BD-DP06 | normalización con redundancias físicas protegidas, total y ocupación materializados, informes calculados sin tablas de agregados | pruebas de invariantes, verificar FK/cascada y snapshot |
| BD-DP07 | Q3 corte planificado por noche, no retroeditar historia; H-04 | aprobación de precisión RN-015/018 y H-02, fixture exacto medianoche |
| BD-DP08 | propuesta de grants, pool 20/replica si max 100 y 20 reservadas, retención backup 7 diarias, restores aislados | medir VPS; no prometer cifras ni política real, revisar permisos y cifrado |
| BD-DP09 | K transitoria en una UoW, completar antes commit; constraint trigger diferido recomendado si viable; snapshots mínimos | prueba commit incompleto/retorno original/autorización; no almacenar PII ni tokens |
| BD-DP10 | límites técnicos físicos, campos media checksum, versiones y diff audit allowlist; plan M00–09 | revisar DTO y constraints generadas; si cambia RF/RN, actualizar previo a código |

Las propuestas anteriores no constituyen aprobación de DP-01–10 ni LLD-DP01–10. Documentar responsable, fecha, decisión y cambios de RF/RN/AT/ADR si aplica. Cotejar que la API no recibe campos directos de pago, estado, disponibilidad ni rol público. Definir exactamente los códigos de estado y auditoría al implementar sin inventar nuevos estados de negocio. El caso demo permanece rotulado.

## 3. Referencias técnicas (documentación oficial)
- T01 PostgreSQL 18: [Range Types](https://www.postgresql.org/docs/18/rangetypes.html) — daterange y exclusión btree_gist.
- T02 PostgreSQL 18: [Constraints](https://www.postgresql.org/docs/18/ddl-constraints.html) — PK/FK/UNIQUE/EXCLUDE y límites CHECK.
- T03 PostgreSQL 18: [Explicit Locking](https://www.postgresql.org/docs/18/explicit-locking.html) — lock de fila/advisory y orden.
- T04 [Identity model customization](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-primary-key-configuration) — revisar mapeo exacto y migraciones del proveedor.
- T05 [EF Core transactions](https://learn.microsoft.com/en-us/ef/core/saving/transactions) — DbConnection/DbTransaction compartidas (referencia conservada de LLD).
- T06 PostgreSQL 18: [pg_dump](https://www.postgresql.org/docs/18/app-pgdump.html) y [pg_restore](https://www.postgresql.org/docs/18/app-pgrestore.html) — respaldo lógico y restauración; no reemplaza copia de media ni PITR.
- Referencias complementarias ya registradas en HLD/LLD. Las tablas, umbrales, políticas y decisiones específicas de Hospedaje Vargas son diseño propio propuesto, no resultados de dichas fuentes.

## 4. Validación para Codex (solo lectura, al final de F09)
No es necesario enviar el prompt ahora: el estudiante solicitó consolidar todo antes de iniciar Codex. Incluirlo en el paquete final junto con prompts de F08 y F09. Cuando proceda la auditoría:

```text
Actúa como arquitecto de datos senior especializado en PostgreSQL 18, EF Core/Npgsql y monolito modular.
Proyecto: Hospedaje Vargas. Audita docs/09-diseno-postgresql.md y docs/base-de-datos/.
Contrasta RF/RNF/RN, LLD (API y transacciones), los 11 ADR y los hallazgos previos.
Comprueba:
1. Siete schemas, propiedad de escritura y 49 tablas propuestas (incluye técnicas); no agregues multiempresa.
2. PK/FK y cardinalidades, UNIQUE parcial, EXCLUDE GiST, daterange finito, FK espejo con active generado y orden de migraciones.
3. Normalización, redundancias controladas, monto/política inmutables y reportes históricos.
4. Atomicidad y concurrencia de pago/expiry/cancelación/check-in/check-out/limpieza, orden de locks y reloj efectivo.
5. Sesiones Identity, role único, último ADMIN, K, outbox/lease/consumo y grants.
6. H-01/02/04 y BD-DP01–10; no aprobar políticas automáticamente.
7. Índices y experimentos Q1/Q2/Q3, seeds, migraciones, backup y recuperación; 40 RF/15 RNF/20 RN y rúbrica.
Si PlantUML ya está disponible, comprueba sintaxis sin modificar fuentes. Si no, marca pendiente.
No escribas código, no crees tablas, no ejecutes migraciones, no instales herramientas, no modifiques archivos, no inventes resultados.
Entrega hasta 10 hallazgos prioritarios con gravedad, archivo, ID afectado y recomendación. Indica qué debe aprobarse antes de implementar.
```

## 5. Inventario de fuentes revisadas (huellas)
Inventario de Markdown de F01–06, SHA-256 de los bytes de trabajo. Las rutas se interpretan desde docs/ del proyecto anterior. No repetir todo el contenido en cada prompt.

| Ruta | SHA-256 |
|---|---|
| `01-analisis-del-problema.md` | `528bf31849408c5f308296f61ca00842d5623b6a16a6566af3d9002793a14e60` |
| `02-alcance-y-objetivos.md` | `4177d5956c53d26aa036f77881247a54f42c4b7f92e4443166a708d754ee5d04` |
| `03-actores-y-flujos.md` | `f25d08bcbfaa90012158539db4da6e2ec5b796340a157ef73832ffbbade6d305` |
| `04-requerimientos-funcionales.md` | `62a5bec149a9080db2a377f7ae1a54834c4ec0960f0f5f6acb7c4dbb96440f86` |
| `05-requerimientos-no-funcionales.md` | `ddda6475c4e3983bac518632bec97d1402e505e951e76c06343ad224284d89de` |
| `06-reglas-de-negocio.md` | `a7a7b1196d57643ce01bc50e43996dc4286330d85f49bb5493a7c8398baac6f6` |
| `07-arquitectura-HLD.md` | `0f5d2d50b60d3c16167d9dbe5f3a00fc34f900c9c7bb5c7b7a3cc376e86fc5ee` |
| `08-arquitectura-LLD.md` | `44370007d4b0c1dd79f7ab4835ac8c430470daeefe07caf885a8787b7bc8c99c` |
| `arquitectura/00-indice.md` | `729bec7b61a9e3a926377843c80426e5fa85fd7a968e5fde81c1ac2d4a8a9855` |
| `arquitectura/01-trazabilidad-y-pendientes.md` | `1663073e4dc03a7fdde0237cdd703a551d6373169a8f9e6949d0f6f965a0b40f` |
| `arquitectura/02-referencias-y-validacion.md` | `9d2cbe62b5378581c8fe8993b9264f36319503295bb279665518335b28d482f4` |
| `arquitectura/adr/ADR-001-monolito-modular.md` | `3f0b1bd8f6a819cb251999a523972ad764cb449e7a1ab0d6e4dde4db275f21aa` |
| `arquitectura/adr/ADR-002-limites-y-contratos.md` | `5f5c934a32d4c19e7cb1aa2fa6e97eaa0de938f021727f7803fad93dc1fbc4e2` |
| `arquitectura/adr/ADR-003-postgresql.md` | `37aee266cd7c5bbc17bda9d1ea984007b97082707f6f5b56f7ef3fb7488f9149` |
| `arquitectura/adr/ADR-004-transacciones.md` | `9fc6e52879cf39ec71fe8a760c4096f28063501d5dc21646a566c9e5dd99962d` |
| `arquitectura/adr/ADR-005-outbox.md` | `d827ac002f788ac6e9d0620592922350df05b1b6105a35ac0d8dad7e6a82b991` |
| `arquitectura/adr/ADR-006-seguridad.md` | `2f0cab2c19ee166878518fc5fe8becdfee5b5229eab8214255fd44003b847433` |
| `arquitectura/adr/ADR-007-cache.md` | `bf553f789b5a48372878b8802fa9c17c41eaf47e20c8b12740bf938fe7f2705f` |
| `arquitectura/adr/ADR-008-frontend.md` | `461b0825718d71d3f54c2787654ddea9450ae79ee68b3eff2e556b12fb2eda56` |
| `arquitectura/adr/ADR-009-despliegue.md` | `1df5944db0366d1b2a06647c872e070d3ed52cc4dfe297b8ce9bc525d995c9e2` |
| `arquitectura/adr/ADR-010-ci-cd.md` | `ea05f9785184227241eb9903c96add09a94d1cd19fd30880965be90d4fa8fb98` |
| `arquitectura/adr/ADR-011-observabilidad-y-recuperacion.md` | `b4031ecb786f222fb9a607673e41ac92c5c07f829d3b45cae249ae4a32d822a7` |
| `diagramas/00-indice-fase04.md` | `4c23113454aca20cae283a0506c1544db982a221be479cf6c0ec60851b428c59` |
| `diagramas/01-casos-de-uso.md` | `87134907fef164c38b4aea602c184e3c7f9cf2bdee082fa5b638801f290a484a` |
| `diagramas/02-procesos-as-is-to-be.md` | `8d172860d5d42a874bb341b3c454d4f5241f65b78ebb53f24771ddc38da2827c` |
| `diagramas/03-historias-de-usuario.md` | `72b30b5fc1159f5163be3a1d7567fa4346cceee4d95b7bd34f3dd639df1bf61c` |
| `diagramas/04-matriz-de-trazabilidad.md` | `c4950f985839541676c993d42611f3443da4020f0b7eb475a29edb0de7d64d33` |
| `diagramas/05-revision-y-pendientes.md` | `f4932fb5a84f33b1b498dba84af313ee6adc5c3eb838245ecc41a467ff76f5b5` |
| `lld/01-api-rest.md` | `0176f2ac966c2f7364c7d491948cf23833c622a344e8919bdfaf33e88cb98504` |
| `lld/02-modulos-y-contratos.md` | `7dc16e2690441e572a73548768bbcc10cd747cc06df33f2499deea5802efef03` |
| `lld/03-seguridad-errores.md` | `01211f3cbf938e91dbdb040b73807ee5776358966c7f95e213f56b439bac0311` |
| `lld/04-transacciones-y-procesos.md` | `6e6c5030e289688a2beaeb3fa941ddb7b370e0565bff244335a2ce9402057288` |
| `lld/05-trazabilidad-y-pendientes.md` | `0a9e55777bb48049beca91ad458173b041660806169f2da3c067114a1009a3d7` |
| `lld/06-validacion-codex.md` | `0763959b072649d531a880fed43e128d25152bec06bd7a5ffca2e8333e0f4846` |
| `lld/07-indice-diagramas.md` | `165db01f35796f175fb01136094ac2be714227a5b21b67bdf5199ebd3f41f6aa` |

## 6. Límites de verificación documental
Comprobación automatizada de nombres, PK/FK de diccionario, tipos de columnas, claves destino declaradas, 40 filas de trazabilidad, 15 RNF, 20 RN, 12 AT-X, 16 criterios, enlaces relativos en proyecto combinado y estructura ZIP. PlantUML no se ha renderizado (no se encontró ejecutable/JAR local), y PostgreSQL/EF no se ha ejecutado; los fragmentos SQL son ilustrativos. Verificación de semántica real de FK espejo, EF tracking, restricciones, Identity, índices, restauración y reportes queda pendiente. Ninguna métrica de pruebas, ocupación real o carga está disponible.
