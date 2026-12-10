# UI-07 — Validación y pendientes
**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 08** · 10/12/2026 · **Estado:** diseño propuesto, no código ni pruebas ejecutadas.

## 1. Hallazgos de interfaz frente a contratos
| ID | Hallazgo | Decisión propuesta / acción antes de implementar |
|---|---|---|
| UI-H01 (alta, P0) | RF-012 permite a recepción asignar; EP-21 requiere assigneeId, pero EP-05 listado usuarios es solo ADMIN; EP-19/20 no ofrecen candidatos. | Aprobar contrato mínimo de trabajadores activos HOUSEKEEPING para ADMIN/RECEPTIONIST, solo id y nombre, paginado/filtrado; actualizar LLD y trazabilidad si se añade EP. No exponer usuarios completos, no ampliar EP-05, no pedir UUID manual. Bloquea implementación completa de asignación en recepción. |
| UI-H02 (media) | EP-17 admite typeId pero PublicRoomView solo typeName; no endpoint público de tipos. | MVP usa fechas/huéspedes y catálogo sin filtro de tipo; si se requiere, aprobar DTO/contrato mínimo. No hacer filtro incompleto sobre una página ni consumir EP-09. |
| UI-H03 (media, P0) | EP-22 lista tareas propias paginadas, sin GET detalle por ID. El deep link puede no estar en la página cargada. | Mantener detalle como drawer desde tarjeta propia, resolver ruta desde listado autorizado si accesible; si no, volver a listado. Aprobar GET propio por ID solo si necesario para deep links. No usar endpoints de recepción. |
| UI-H04 (media) | EP-19 tablero paginado no define agregados globales; EP-54/55/56 son reportes ADMIN, sin serie temporal por día/mes. Maquetas muestran KPIs/curvas globales. | Usar métricas de reportes por periodo ADMIN y contar solo elementos visibles con etiqueta de alcance; no mostrar series inventadas. Recepción agenda paginada, limpieza tareas propias. Si requieren KPIs globales, ampliar contrato por aprobación. |
| UI-H05 (media) | Maquetas de recepción/limpieza ofrecen búsqueda por DNI/nombre, pausa, porcentaje, cambio directo de habitación, fotos y reportes de limpieza; no contratos. | Excluir controles. Solo filtros exactos EP-35 y tareas/incidencia de LLD. No usar nombre en URL ni suplir trabajador. |
| UI-H06 (media) | QuoteView ofrece policyVersion, no snapshot textual; EP-58 entrega política vigente y reserva preserva revisión. Debe quedar claro qué texto acepta cliente si cambia entre lecturas. | Mostrar política vigente y versión antes de aceptar, revalidación servidor; precisar en F09 token/snapshot/revisión y consentimiento, si hace falta ajustar contrato. No asumir que version ejecutable implica misma revisión textual. |

No se agrega EP-69 ni se modifica el catálogo de 68 EP en esta entrega. H-01 (alta inicial), H-02 (oferta mismo día), H-04 (bloqueos) continúan abiertos. H-03/H-05/H-06 tienen diseños anteriores pendientes de prueba, H-07 externo. UI-H01 requiere resolución prioritaria para RF-012. No aprobar políticas reales sin validación.
## 2. Decisiones visuales propuestas
| ID | Propuesta para aprobación |
|---|---|
| UI-DP01 | Paleta, tipografía y medidas de UI-01; comprobar contraste efectivo |
| UI-DP02 | 32 fichas, portal compartido, StaffLayout y rutas UI propuestas |
| UI-DP03 | Topbar/modal/drawer glass y fallback opaco; sin fondo fotográfico interno; móvil-first limpieza |
| UI-DP04 | P1 perfil/galería ocultables, no recuperación contraseña ficticia ni otros controles sin contrato |
| UI-DP05 | Librerías concretas de router/icons/query y estrategias de componentes por decidir F09; presupuestos RNF intactos |

## 3. Plan de QA visual y funcional (no ejecutado)
| ID | Escenario y prueba prevista | Criterio |
|---|---|---|
| UX-T01 | 360/768/1440: inicio, búsqueda, cotización, pago, paneles y limpieza | sin scroll global; CTA accesible y contenido completo |
| UX-T02 | teclado: búsqueda/reserva, login, inicio/final de tarea, modal | tab ordenado, Escape, foco restaurado, sin trampas |
| UX-T03 | contraste, nombres, zoom, lector de pantalla | >=4.5:1 normal/3:1 grande; 0 violaciones críticas automatizadas; revisión manual |
| UX-T04 | visitante → registro/login → selección preservada → reserva/pago | mismo portal, importe API, confirmación real; AT-RF-001/017/028 |
| UX-T05 | cambio de precio, disponibilidad 409, pago rechazado, expiración, timeout | consentimiento nuevo, reintento misma K, estado consultado; AT-X01/03/07/09 |
| UX-T06 | recepción → ingreso → salida → asignación → limpieza → incidencia | no doble tarea, bloqueo correcto; UI-H01 aprobado; AT-X04/05/06 |
| UX-T07 | permisos por rol y propietario, logout en otra réplica | no acceso privado; API 401/403/404, no PII; AT-NF-01/02 |
| UX-T08 | ADMIN edita portal/foto y reconsulta público | guardado real, fallback, no archivo roto; AT-X08/12 |
| UX-T09 | reportes sin datos, neto negativo, fechas semiabiertas | N/D y etiquetas demo; no KPI fijo |
| UX-T10 | Lighthouse móvil 3 veces, build gzip, chunks, tamaños de imagen, CDN | metas RNF-08; guardar perfil y mediciones reales |
| UX-T11 | zoom, reduced motion, fallback sin blur | información y contraste intactos |
| UX-T12 | estados 400/401/403/404/409/413/415/422/429/500/503 | mensajes y reintentos, sin excepción interna |

E2E original mínimo: autenticación, búsqueda/reserva, pago/confirmación, check-in/out/limpieza, gestión web, autorización. Integración PostgreSQL verifica invariantes; UI no sustituye Testcontainers ni k6. Capturas de evidencia solo después de implementar; no presentar maquetas como software. No se ejecutó Playwright, Lighthouse, React ni Stitch. No se renderizó PlantUML (comprobar disponibilidad local).
## 4. Inventario de documentos de F01–07 consultados para diseño (huella de versión)
Los ZIP anteriores se abrieron y se inspeccionaron las especificaciones relevantes, catálogos, reglas, ADR, trazabilidad y pendientes. Este inventario identifica archivos de referencia; no implica una auditoría exhaustiva de cada línea o diagrama.
| Archivo original relativo a docs/ | SHA-256 |
|---|---|
| `01-analisis-del-problema.md` | `528bf31849408c5f308296f61ca00842d5623b6a16a6566af3d9002793a14e60` |
| `02-alcance-y-objetivos.md` | `4177d5956c53d26aa036f77881247a54f42c4b7f92e4443166a708d754ee5d04` |
| `03-actores-y-flujos.md` | `f25d08bcbfaa90012158539db4da6e2ec5b796340a157ef73832ffbbade6d305` |
| `04-requerimientos-funcionales.md` | `62a5bec149a9080db2a377f7ae1a54834c4ec0960f0f5f6acb7c4dbb96440f86` |
| `05-requerimientos-no-funcionales.md` | `ddda6475c4e3983bac518632bec97d1402e505e951e76c06343ad224284d89de` |
| `06-reglas-de-negocio.md` | `a7a7b1196d57643ce01bc50e43996dc4286330d85f49bb5493a7c8398baac6f6` |
| `07-arquitectura-HLD.md` | `0f5d2d50b60d3c16167d9dbe5f3a00fc34f900c9c7bb5c7b7a3cc376e86fc5ee` |
| `08-arquitectura-LLD.md` | `44370007d4b0c1dd79f7ab4835ac8c430470daeefe07caf885a8787b7bc8c99c` |
| `09-diseno-postgresql.md` | `a44c774d13a5758e4c532aa4dfaa71c22526ecbdd597b5bdaa70f11ae1bb4ce2` |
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
| `base-de-datos/01-modelos-normalizacion.md` | `5acd2f51ee1af490831df11cf6b63de6db063b20f43ca79bccea8cb67ebf4ce2` |
| `base-de-datos/02-diccionario-de-datos.md` | `dddcdeeda9b45ec5c73d22b1c95a78273c7ee26c03548217a2ac1f70acfc7109` |
| `base-de-datos/03-integridad-transacciones.md` | `cf2164f61efec83fb25446e62c537243a7f5fec6b1d8856111f81f3b482757df` |
| `base-de-datos/04-indices-reportes.md` | `d483d5c87efdf44c640b56bc0a75b811c2e643fbe5c2e6f0a00e6e055481cb97` |
| `base-de-datos/05-migraciones-seeds-backups.md` | `710256dcaeb790a913d34cf77f607ed3bad8d979241b06321f3fa7691788ccec` |
| `base-de-datos/06-trazabilidad.md` | `8a943082954a0cfa5ba4f19b09def660aa34871d9e099e36666177ffb5ce6436` |
| `base-de-datos/07-revision-y-codex.md` | `12c8b5e8be1934163cc1429d63dbcef405bcf2ffd1ae2a3f34482316ef4fb453` |
| `base-de-datos/08-indice-diagramas.md` | `952aebeae7331558576013d6ba743d65b9491f6cf8c569de3936c9ec5fd1a77e` |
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

## 5. Control de entrega
El paquete contiene solo documentación, PNG previos y fuentes de diagramas PlantUML; no código React, scripts ejecutables, proyectos, migraciones ni datos reales. Verificar 68 EP y 40 RF, 15 RNF, 20 RN y 16 criterios por presencia y asociación; revisar semántica de roles manualmente. La siguiente fase debe resolver brechas y consolidar los documentos 01–12, specs/AGENTS.md, prompts, plan de pruebas y DevOps. No abrir Codex todavía salvo decisión del estudiante.
