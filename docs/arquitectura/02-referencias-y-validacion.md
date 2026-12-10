# FASE 05 — Referencias, validación y prompt de Codex

**Estado:** documento de arquitectura propuesto; no contiene resultados del sistema. Fecha: 10/12/2026.

## 1. Referencias técnicas

Consultadas el 10/12/2026. Son documentación técnica de apoyo, no evidencias de implementación ni datos del hospedaje. Se conserva el stack decidido en fases anteriores; la compatibilidad de versiones y disponibilidad de infraestructura se verificará en Fase 00/06/14.

| ID | Fuente | Aplicación |
|---|---|---|
| T01 | [C4 model, Simon Brown](https://c4model.com/) | Abstracciones y vistas jerárquicas, notación libre |
| T02 | [PostgreSQL 18: Range Types](https://www.postgresql.org/docs/18/rangetypes.html) | Rango discreto y restricción GiST con btree_gist |
| T03 | [PostgreSQL 18: Explicit Locking](https://www.postgresql.org/docs/18/explicit-locking.html) | Bloqueos de fila y orden consistente |
| T04 | [Microsoft: Transacciones EF Core](https://learn.microsoft.com/es-es/ef/core/saving/transactions) | Compartir DbConnection y DbTransaction |
| T05 | [PostgreSQL 18: Date/Time Functions](https://www.postgresql.org/docs/18/functions-datetime.html) | clock_timestamp efectivo frente a timestamp de transacción |
| T06 | [Microsoft: ASP.NET Core web farm](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/web-farm?view=aspnetcore-10.0) | Claves y configuración compartidas |
| T07 | [Redis: Cache-aside](https://redis.io/docs/latest/develop/use-cases/cache-aside/) | Miss, hit, TTL, invalidación y fallback |
| T08 | [Cloudflare: Origin Cache Control](https://developers.cloudflare.com/cache/concepts/cache-control/) | Cache-Control y políticas edge |
| T09 | [Docker: Compose startup order](https://docs.docker.com/compose/how-tos/startup-order/) | Healthcheck y servicio migrador finalizado |
| T10 | [Nginx: upstream module](https://nginx.org/en/docs/http/ngx_http_upstream_module.html) | Balanceo y fallos pasivos |
| T11 | [Nginx: proxy module](https://nginx.org/en/docs/http/ngx_http_proxy_module.html) | Reintentos y solicitudes no idempotentes |
| T12 | [Cloudflare: Full (strict)](https://developers.cloudflare.com/ssl/origin-configuration/ssl-modes/full-strict/) | Cifrado y certificado de origen válido |
| T13 | [GitHub: deployment environments](https://docs.github.com/en/actions/concepts/workflows-and-actions/deployment-environments) | Entorno, protección y secretos de despliegue |

## 2. Cómo integrar y visualizar

Extraer el ZIP en la raíz de `HospedajeVargas/`, fusionando `docs/` sin reemplazar fases 01–04. Este paquete solo añade `docs/07-arquitectura-HLD.md` y `docs/arquitectura/`. El ZIP no contiene backend, frontend, SQL, Dockerfiles ni workflows ejecutables. Los `.puml` son código de diagramación, no código de aplicación.

Abrir archivos `.puml` en VS Code con renderizador local PlantUML. Los modelos C4 usan PlantUML estándar y estereotipos, sin macros/includes remotos. Para comprobar sintaxis y generar SVG, si ya tienes Java, Graphviz y un JAR de PlantUML confiable:

```powershell
java -jar C:\ruta\plantuml.jar -checkonly -charset UTF-8 -r docs/arquitectura/diagramas
java -jar C:\ruta\plantuml.jar -tsvg -charset UTF-8 -r docs/arquitectura/diagramas
```

Ajustar ruta y versión según instalación. Validar legibilidad, flechas y límites en la vista previa. No enviar información privada a renderizadores públicos. Los diagramas tienen 12 archivos fuente, sin necesidad de copiar macros C4 de internet.

## 3. Alcance de verificación

- Cotejar seis documentos de F01–03 contra ZIP y huellas F04. Cotejar los 40 archivos F04 con el ZIP original. Conservar sus bytes; este paquete no los modifica.
- Verificar 11 ADR, 12 diagramas con delimitadores y sin includes externos, 40 filas RF, 15 RNF, 20 RN, 12 AT-X, 7 hallazgos, 16 criterios y enlaces Markdown internos relativos al proyecto combinado.
- Java y Graphviz disponibles en el entorno de elaboración, pero no se encontró motor/JAR PlantUML instalado. No se ha ejecutado comprobación sintáctica completa ni renderizado visual. Se verificará en VS Code. Tampoco hay pruebas unitarias, integración, E2E, k6, CI/CD, DNS o CDN ejecutadas.
- Aprobación de decisiones y revisión de Codex pendientes. Verificar H-01/H-02/H-04 y DP afectados antes de programar. H-07 requiere comprobación externa. Las propuestas ADR no cambian documentos previos.

## 4. Prompt de auditoría para Codex (Fase 05)

```text
Actúa como arquitecto de software senior. Proyecto Hospedaje Vargas.
Revisa docs/07-arquitectura-HLD.md, docs/arquitectura/00-indice.md,
01-trazabilidad-y-pendientes.md y los ADR relevantes.
Consulta los archivos 01–06 y docs/diagramas/04-matriz-de-trazabilidad.md
/05-revision-y-pendientes.md solo para contrastar IDs y hallazgos.
Comprueba:
- 1 establecimiento, 5 actores, 4 roles, 7 módulos, 40 RF (38 P0/2 P1),
  15 RNF, 20 RN y 16 criterios. No cambies identificadores ni alcance.
- Monolito modular .NET 10, SPA React, PostgreSQL 18 y Redis; C4 y ADR.
- Contratos sin ciclos, propiedad de datos, transacciones compartidas,
  exclusión GiST, orden de locks y reloj efectivo tras bloqueo.
- Pago simulado, vencimiento, cancelación, check-in/out y tarea única.
- Outbox durable, deduplicación, auditoría, revocación de sesiones,
  claves y media persistentes compartidas, Redis no autoridad.
- Docker/Nginx/Cloudflare, redes privadas, CI/CD, migrador único,
  rollback compatible, métricas y límites de VPS único.
- H-01 a H-07 y decisiones DP aún pendientes; no apruebes políticas tú solo.
Si PlantUML ya está disponible, valida sintaxis sin cambiar archivos de
proyecto; si no, indica pendiente. No descargues herramientas ni publiques.
No escribas implementación, migraciones, workflows, ni modifiques documentos.
No inventes pruebas, aprobaciones ni datos de campo.
Devuelve máximo 10 hallazgos priorizados con gravedad, archivo/ID, motivo
 y recomendación, e indica si se puede pasar a LLD como diseño.
```

Para reducir consumo, ejecutar esta auditoría una sola vez, y revisar después solo los hallazgos concretos. No reenviar todo el repositorio en cada tarea.

## 5. Registro de comprobación documental

Se comprobó igualdad de bytes de los seis Markdown respecto del ZIP F01–03 y de los 40 archivos del ZIP F04 respecto de las copias de trabajo. Se verificaron los conteos de la matriz HLD, los delimitadores y ausencia de includes remotos en 12 PUML y 65 enlaces Markdown relativos en el árbol combinado. No se ejecutó motor PlantUML; no equivale a una validación de sintaxis o visual.

| Documento original | SHA-256 |
|---|---|
| `01-analisis-del-problema.md` | `528bf31849408c5f308296f61ca00842d5623b6a16a6566af3d9002793a14e60` |
| `02-alcance-y-objetivos.md` | `4177d5956c53d26aa036f77881247a54f42c4b7f92e4443166a708d754ee5d04` |
| `03-actores-y-flujos.md` | `f25d08bcbfaa90012158539db4da6e2ec5b796340a157ef73832ffbbade6d305` |
| `04-requerimientos-funcionales.md` | `62a5bec149a9080db2a377f7ae1a54834c4ec0960f0f5f6acb7c4dbb96440f86` |
| `05-requerimientos-no-funcionales.md` | `ddda6475c4e3983bac518632bec97d1402e505e951e76c06343ad224284d89de` |
| `06-reglas-de-negocio.md` | `a7a7b1196d57643ce01bc50e43996dc4286330d85f49bb5493a7c8398baac6f6` |
| `HospedajeVargas_FASE04.zip` | `bf265fc7a9ce04b4326d478ea6d2f5bfd68b0fdc5502c0bdd2d6967d979ab99c` |
