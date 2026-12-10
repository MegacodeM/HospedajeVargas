# LLD-06 — Revisión, pruebas futuras y guía para Codex

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 06** · 10/12/2026 · **Estado:** diseño propuesto, pendiente de aprobación y verificación. No es código ejecutable ni evidencia de pruebas.

## 1. Puerta de aprobación antes de programar

- Aprobación de las reglas DP-01–10, hallazgos H-01/02/04 y propuestas LLD-DP01–10 por responsables según impacto. Mantener caso académico simulado mientras no haya validación. Confirmar SDD con docente, herramientas, VPS/dominio y cuota; no prometer cinco días ni inventar datos de campo.
- Auditar API, DTO, permisos y diagramas; comprobar fuentes contra fases anteriores. No iniciar implementación antes de modelo físico F07, UX/UI F08 y especificaciones F09. No alterar RF/RNF/RN sin control de cambios.
- En el primer incremento de implementación, spike de enlistamiento EF Core/Npgsql con DB real, NetArchTest y prueba de restricción de asignaciones. Si no pasa, detener reserva/pago/check-out y decidir variante documentada (no commits separados).

## 2. Plan de prueba futuro (no ejecución)

| Grupo | Herramienta | Casos y evidencia |
|---|---|---|
| Dominio | xUnit | DateRange, Money, precios festivos/contiguos, transición inválida, regla no-show, reloj límite, fórmulas RN-018 |
| Persistencia | Testcontainers PostgreSQL | exclusión GiST real, unique, UoW compartida y rollback de fallo inyectado, 10x2 y 1x20 carreras dos réplicas, expiración en frontera y sin tráfico |
| Idempotencia | xUnit + Testcontainers | misma clave/huella, clave distinta, permiso revocado, timeout postcommit, 409 por vencimiento persistido, pago/reversión/tarea únicos |
| Seguridad | integración + Playwright | login anónimo CSRF, 401/403/404, IDOR, rol ajeno, último ADMIN, trabajador en curso, cookie en 2 réplicas, revocación y logout, carga raster inválida |
| Eventos/cache | Testcontainers PostgreSQL/Redis | caída tras commit/antes ack, lease vencido, dedupe, dos consumidores independientes, versión cache antigua, fallo Redis, publicación media compartida |
| Arquitectura | NetArchTest y grafo de csproj | cero refs implementación→implementación ajena, Domain no EF/ASP.NET/Redis, contratos sin persistencia, grafo acíclico |
| E2E | Playwright | (1) registro/login/logout, (2) búsqueda/reserva/pago, (3) consulta/cancelación, (4) recepción check-in/out y limpieza, (5) admin contenido visible público, (6) accesos indebidos; usar datos sintéticos y API real |
| Rendimiento | k6 | HLD A/B/C/D, 100 VU objetivo 15min, p95 búsqueda <2s, <1% errores inesperados, medir latencias y DB/CPU/RAM; escritura aparte |
| Operación | Docker, GitHub Actions, Cloudflare | dos réplicas y sesión, smoke/health, CI positivo y bloqueo en fallo, CD autorizado, DNS/HTTPS/CDN, restore aislado |

La batería normativa sigue AT-RF-001..040, AT-X01..12, AT-NF-01..15. 38 RF P0 y 2 P1; cobertura lógica crítica objetivo 80% según RNF-12. No sustituir pruebas de integridad por EF InMemory. Guardar evidencia real en docs/evidencias, commit/config/dataset/fecha, pass/fail y limitaciones; no declarar aprobado lo omitido.

## 3. Incorporación de la fase en Visual Studio Code

Extraer el ZIP en la carpeta raíz HospedajeVargas existente. Copiar/combinar `docs/08-arquitectura-LLD.md` y `docs/lld/`; no reemplazar documentos F01–05. No crear backend, frontend, csproj, migraciones, Docker ni scripts todavía. Abrir docs/08-arquitectura-LLD.md y verificar enlaces relativos. PlantUML: si ya existe renderizador, comprobar sintaxis y vista previa de los 14 diagramas, sin descargar includes remotos. No instalar herramientas ni modificar archivos desde el prompt de auditoría. Registrar observaciones.

## 4. Prompt de auditoría (una ejecución para ahorrar cuota)

```text
Actúa como arquitecto de software senior especializado en C#, ASP.NET Core,
monolito modular, PostgreSQL, API REST y seguridad. Proyecto Hospedaje Vargas.
Audita únicamente la Fase 06 (docs/08-arquitectura-LLD.md y docs/lld/).
Contrasta los IDs y las políticas relevantes con docs/01 a 07, los 11 ADR
existentes en docs/arquitectura/adr/ y H-01 a H-07 de F04/F05.
Verifica 40 RF (38 P0/2 P1), 15 RNF, 20 RN, 40 CU, 20 HU, 52 AT y 16 criterios.
Revisa en particular:
- 7 módulos, contratos, proyectos y dependencias sin ciclos; único host.
- endpoints y DTO, roles/propiedad, cookies/CSRF, ProblemDetails.
- UoW compartida, orden de locks y reloj post-lock, GiST, idempotencia.
- pago/expiración/cancelación, check-in/out y tarea única, bloqueo crítico.
- outbox/lease/dedupe, cache versionada, historia y reporte RN-018.
- propuestas pendientes H-01/02/04/07, DP y límites nuevos; no las apruebes.
- trazabilidad EP/AT y compatibilidad con el futuro modelo físico F07.
Si PlantUML ya está disponible, valida los 14 diagramas sin modificar archivos;
si no, declara pendiente. No instales herramientas, no implementes, no generes
migraciones ni proyectos, no modifiques documentos ni inventes resultados.
Entrega máximo 10 hallazgos prioritarios: gravedad, archivo/sección, IDs,
problema y recomendación. Concluye si es posible avanzar a F07 como diseño,
y qué decisiones deben aprobarse antes de implementar.
```

## 5. Inventario y huellas de entrada

Archivos de los paquetes F01–03, F04 y F05 cotejados por nombre y contenido; abajo SHA-256 de los documentos fuente Markdown (incluye ADR). Sirven para reproducir versión, no validan hechos de campo. Los modelos PlantUML/BPMN anteriores se conservaron; se cotejaron sus inventarios. No se reescribe ningún archivo original.

| Archivo relativo a docs/ | SHA-256 |
|---|---|
| `01-analisis-del-problema.md` | `528bf31849408c5f308296f61ca00842d5623b6a16a6566af3d9002793a14e60` |
| `02-alcance-y-objetivos.md` | `4177d5956c53d26aa036f77881247a54f42c4b7f92e4443166a708d754ee5d04` |
| `03-actores-y-flujos.md` | `f25d08bcbfaa90012158539db4da6e2ec5b796340a157ef73832ffbbade6d305` |
| `04-requerimientos-funcionales.md` | `62a5bec149a9080db2a377f7ae1a54834c4ec0960f0f5f6acb7c4dbb96440f86` |
| `05-requerimientos-no-funcionales.md` | `ddda6475c4e3983bac518632bec97d1402e505e951e76c06343ad224284d89de` |
| `06-reglas-de-negocio.md` | `a7a7b1196d57643ce01bc50e43996dc4286330d85f49bb5493a7c8398baac6f6` |
| `07-arquitectura-HLD.md` | `0f5d2d50b60d3c16167d9dbe5f3a00fc34f900c9c7bb5c7b7a3cc376e86fc5ee` |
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

## 6. Validación del paquete

Verificación automatizada de estructura, IDs, rutas, JSON de ejemplo, enlaces internos y apertura ZIP; no ejecución de .NET/SQL/React ni pruebas de software. Render PlantUML pendiente si no se cuenta con motor.
