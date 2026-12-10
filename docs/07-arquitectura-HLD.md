# FASE 05 — Arquitectura de alto nivel (HLD)

**Proyecto:** Hospedaje Vargas (HV-2026) · Curso: Arquitectura de Software  
**Fecha:** 10/12/2026 · **Versión:** 1.0 · **Estado:** propuesta para aprobación  
**Alcance:** diseño, no implementación, resultados ni configuración real de servicios.

## 0. Lectura y control de cambios

Fuentes normativas: [problemática](01-analisis-del-problema.md), [alcance](02-alcance-y-objetivos.md), [actores](03-actores-y-flujos.md), [RF](04-requerimientos-funcionales.md), [RNF](05-requerimientos-no-funcionales.md), [RN](06-reglas-de-negocio.md). Modelado: [índice F04](diagramas/00-indice-fase04.md), [CU](diagramas/01-casos-de-uso.md), [procesos](diagramas/02-procesos-as-is-to-be.md), [HU](diagramas/03-historias-de-usuario.md), [trazabilidad](diagramas/04-matriz-de-trazabilidad.md) y [hallazgos H-01–07](diagramas/05-revision-y-pendientes.md).

Los IDs y 38 RF P0 + 2 RF P1, 15 RNF P0, 20 RN, 52 AT funcionales/transversales, 40 CU y 20 HU permanecen intactos. Los ADR proponen decisiones, no sustituyen reglas ni aprueban DP-01–10. El archivo 06 gobierna políticas y el 03 permisos. Ante contradicción, detener la tarea afectada y solicitar decisión documentada. AS-IS hipotético, sin inventario real validado. SDD provisional. Este HLD avanza criterios 02/03, no certifica su cumplimiento final.

**Lectura para Codex:** este documento + [ADR](arquitectura/00-indice.md) + [pendientes y trazabilidad](arquitectura/01-trazabilidad-y-pendientes.md), y solo las secciones RF/RN/RNF de la tarea. No programar hasta completar LLD, datos, UI y especificaciones SDD y aprobar las decisiones afectadas.

## 1. Drivers arquitectónicos y elección

Objetivos OE01–06: reserva sin superposición, tarifas consistentes, ciclo recepción/limpieza, portal editable, modularidad/seguridad, calidad/despliegue. Restricciones: un establecimiento, cinco actores, cuatro roles, siete módulos, pago simulado, plazo objetivo cinco días, recursos limitados. Riesgos centrales: carrera entre reservas y bloqueos; confirmación vencida; check-out parcial; pérdida de avisos; sesión incompatible entre réplicas; cache obsoleta; filtración de información.

| Alternativa | Beneficio | Costo/riesgo | Evaluación para MVP |
|---|---|---|---|
| Monolito sin límites explícitos | Arranque rápido | Acoplamiento y cambios transversales difíciles de probar | Descartada por RNF-11 |
| Monolito modular | Un despliegue backend, transacciones locales, límites por contrato, escalamiento de la unidad | Comparte proceso y DB; disciplina de dependencias; escalar todo el backend | Seleccionada (ADR-001) |
| Microservicios | Despliegue y escala independientes | Red, mensajería, consistencia distribuida, operación y pruebas complejas | Fuera del alcance |

No se promete disponibilidad alta ni escalado infinito. La arquitectura se evalúa por invariantes, pruebas y métricas, no por cantidad de capas. No hay multitenancy, broker, Kubernetes ni bases separadas por módulo. Evolución futura solo por necesidades medidas.

## 2. Vistas C4 (nivel 1, 2, 3) y despliegue

C4 es un modelo de abstracciones jerárquicas, independiente de herramienta [T01]. Se usan figuras PlantUML autocontenidas con estereotipos C4; no requieren includes remotos de C4-PlantUML. Las vistas son coherentes pero no intercambiables: el contexto muestra personas y sistema, contenedores muestra unidades de ejecución/almacenes, componentes amplía una instancia backend, y despliegue muestra nodos físicos/lógicos y réplicas.

| Vista | Archivo | Alcance |
|---|---|---|
| HLD-D01 | [Contexto](arquitectura/diagramas/01-c4-contexto.puml) | 5 actores y único sistema, sin pasarela real |
| HLD-D02 | [Contenedores](arquitectura/diagramas/02-c4-contenedores.puml) | SPA, API, PostgreSQL, Redis, medio persistente y edge/proxy |
| HLD-D03 | [Componentes backend](arquitectura/diagramas/03-c4-componentes-backend.puml) | 7 módulos, host y adaptadores técnicos |
| HLD-D04 | [Despliegue](arquitectura/diagramas/04-despliegue.puml) | Cloudflare, VPS, redes, 2 réplicas, volúmenes, CI |
| HLD-D05 | [Dependencias](arquitectura/diagramas/05-dependencias-modulares.puml) | Host, contratos y propietarios, sin ciclos de proyectos |
| HLD-D06 | [Transacción de reserva/pago](arquitectura/diagramas/06-transaccion-reserva-pago.puml) | exclusión, reloj y commit |
| HLD-D07 | [Check-out](arquitectura/diagramas/07-transaccion-checkout.puml) | tarea, auditoría y outbox en transacción |
| HLD-D08 | [Eventos durables](arquitectura/diagramas/08-outbox.puml) | entrega al menos una vez y deduplicación |
| HLD-D09 | [Seguridad](arquitectura/diagramas/09-seguridad-sesion.puml) | cookies, CSRF, sesión revocable |
| HLD-D10 | [Cache](arquitectura/diagramas/10-cache-aside.puml) | lectura versionada, fallback e invalidación |
| HLD-D11 | [CI/CD](arquitectura/diagramas/11-ci-cd.puml) | pruebas, autorización, migración, salud, rollback |
| HLD-D12 | [Frontend](arquitectura/diagramas/12-frontend.puml) | portal y paneles lazy, mismo origen |

### 2.1. Contexto y actores

ADMIN gestiona negocio y Website, puede operar recepción pero no ejecutar tareas como trabajador; RECEPTIONIST gestiona atención, reservas, pagos de prueba y asignación; HOUSEKEEPING solo tareas asignadas e incidencias autorizadas; CUSTOMER reservas/pagos/avisos propios dentro del portal; VISITANTE anónimo consulta y registra cuenta CUSTOMER. El job de expiración y el relay de eventos son componentes internos, no sexto actor. Cloudflare y GitHub son proveedores técnicos, no roles del negocio.

### 2.2. Contenedores lógicos

| Contenedor / infraestructura | Responsabilidad | Comunicación |
|---|---|---|
| SPA React/TypeScript/Vite/Tailwind | Portal público y cliente, paneles de personal | Navegador a origen único por HTTPS, REST /api |
| API ASP.NET Core .NET 10 | Monolito modular, autorización, casos de uso, hosted services | HTTP JSON desde Nginx; contratos en proceso; SQL/Redis internos |
| PostgreSQL 18 | Fuente de verdad y persistencia de 7 esquemas | Npgsql/EF Core, red privada |
| Redis | Cache-aside de proyecciones públicas descartables | Protocolo Redis interno; fallo degrada rendimiento, no integridad |
| Almacén media y claves | Volúmenes persistentes distintos, compartidos por réplicas | Media autorizada/versionada; claves no públicas |
| Nginx | TLS origen, entrega build SPA, proxy /api y balanceo | HTTPS desde Cloudflare; HTTP interno a réplicas en red aislada |
| Cloudflare | DNS proxied, TLS y CDN de recursos públicos versionados | HTTPS navegador y origen |

Nginx sirve el build SPA (no hay servidor Node en producción). React corre en el navegador; /api no lo procesa React ni se redirige a index.html. En desarrollo Vite puede usar proxy del mismo origen lógico. No se cachean respuestas de disponibilidad, precio acordado, sesión, usuario ni paneles privados en CDN. La CDN no es la caché Redis.

## 3. Componentes y comunicación modular

| Módulo (esquema) | Propietario de datos y conducta | RF | Contrato ofrecido (capacidad, no firma) |
|---|---|---|---|
| Identity (identity) | cuentas, roles, sesión revocable, perfil y elegibilidad de personal | 001–006 | identidad y rol activo, validar sesión, elegibilidad trabajador |
| Rooms (rooms) | inventario físico/tipos, publicación y fotos de habitación, ocupación, limpieza, incidencias/bloqueos e historia | 007–015 | leer elegibilidad/inventario, adquirir control por habitación, aplicar ocupación/tarea y bloqueos, hechos históricos |
| Reservations (reservations) | reservas, huéspedes, asignaciones, canal, historial y estancia real, expiración | 016–024 | disponibilidad/compromisos activos, estado y propiedad, hechos de estancia y reservas |
| Billing (billing) | tarifas por tipo, festivas, intentos, aprobación y reversión simuladas | 025–029 | cotizar por noches, registrar pago/reversión una vez, hechos de caja |
| Notifications (notifications) | avisos destinatario, lectura y deduplicación | 030–031 | consumir evento y crear aviso idempotente, consulta propia |
| Reporting (reporting) | auditoría, consultas agregadas de hechos autorizados | 032–035 | anexar auditoría, reportes ADMIN, sin modificar fuentes |
| Website (website) | portada, servicios, contacto, textos de políticas, galería P1 | 036–040 | contenido público y edición ADMIN, versión de publicación |

**Patrón de dependencias (ADR-002):** host API/composición y orquestación técnica invocan contratos públicos; cada módulo mantiene Domain, Application, Infrastructure y Presentation (separación lógica; proyectos concretos en LLD). Application depende de Domain y puertos, Infrastructure implementa puertos y Presentation llama Application. Domain no conoce EF, ASP.NET, Redis ni otro módulo interno. BuildingBlocks mínimos (reloj, transacción, envelope, errores, correlación) no son octavo módulo. Usar contratos separados/invertidos y host como raíz de composición; las referencias de proyectos deben ser acíclicas. No importar DbContext, repositorio ni entidades internas de otro módulo. Los flujos pueden necesitar datos en ambos sentidos sin que ello implique una referencia circular: orquestador reúne contratos y devuelve resultados; no hay callback recursivo Rooms↔Reservations. Las llamadas internas son en proceso, no HTTP entre módulos.

| Flujo / coordinador lógico | Participación | Tipo/resultado |
|---|---|---|
| Buscar/cotizar/crear — Reservations | Rooms (elegibilidad, publicación, bloqueos), Billing (precio) | Lectura y escritura sincrónica; PostgreSQL revalida precio/intervalo |
| Pago y cancelación — Reservations | Billing, Rooms si aplica control por habitación, Reporting | Transacción común; aprobación/reversión, estado, asignación, auditoría/outbox |
| Expirar — Reservations | Rooms (control habitación), Reporting | job persistente idempotente, no Redis TTL |
| Check-in/out — Reservations | Rooms, Reporting | transacción común; estancia, ocupación, tarea única |
| Cambio inventario/mantenimiento — Rooms | Reservations (compromisos afectados), Reporting | orquestación mediante host, mismo control habitación; no borrar/cancelar silenciosamente |
| Asignar o desactivar personal — Rooms/Identity | Identity/Rooms por host | elegibilidad y tareas abiertas; impedir carreras de desactivación/arranque |
| Reportes — Reporting | Rooms, Reservations y Billing | contratos de lectura por lotes, snapshot consistente cuando aplique; no leer entidades internas |
| Web y catálogo — Website/Rooms | Billing si se muestra precio orientativo; Reporting | versión e invalidación tras commit; no duplicar tarifas ni políticas ejecutables |
| Avisos — relay interno | productor por outbox → Notifications | asíncrono local durable, sin broker; destinatario + evento únicos |

La matriz es flujo de información, no grafo de referencias. El host orquesta solo casos transversales; reglas de cada módulo siguen en propietario. Reporting recibe hechos mínimos tipados, no acceso ilimitado a tablas ajenas. Para reportes, contratos aceptan rango y agregan por lote; una transacción read-only con snapshot coherente es propuesta LLD, no N+1 de consultas por noche.

## 4. Persistencia y concurrencia (ADR-003/004)

Una base PostgreSQL con 7 esquemas homónimos. EF Core/Npgsql, migraciones versionadas con historial y orden explícitos; una sola ejecución controlada por release y rol migrador separado. Las tablas, DDL, índices y DbContext definitivos quedan en Fase 07/06. Identidades de registros, FKs apropiadas e historia sin borrado indebido. Fechas de estancia `date` local, marcas de eventos `timestamptz` UTC, dinero decimal PEN 2 posiciones, precio y política congelados. Restricciones no negociables según RN-003–008,012–016.

- Rango `daterange` [entrada,salida); exclusión GiST con igualdad de habitación (`btree_gist`) y solape de rango para asignaciones activas PENDIENTE/CONFIRMADA/CHECK_IN. Exclusión independiente del reloj (no predicado `now()`). Estados terminales liberan asignación; histórico se conserva. PostgreSQL ofrece constraints de exclusión de rangos [T02]. No combinar bloqueo crítico y reserva previa en una única exclusión que impida registrar la incidencia; RN-015 permite coexistencia.
- Propuesta técnica: control transaccional por fila de habitación, obtenido por puerto Rooms, común a las operaciones que cambian elegibilidad/ocupación/asignación. Orden habitación (IDs ordenados si lote), reserva, recursos dependientes, idempotencia y efectos; LLD formaliza recursos de cuenta/tarea/tarifa y orden global. Identificar primero sin lock, volver a leer bajo lock; para cambios por tipo/tarifas que afecten varios recursos, ordenar/adquirir y revalidar o usar versión de cotización con serialización definida. Evitar locks durante espera humana/red/archivos. Reintentos acotados de transacción completa con misma clave; conflictos de negocio no se reintentan automáticamente. PostgreSQL documenta locks de fila y orden contra deadlocks [T03].
- Propuesta de UoW: una conexión y transacción relacional por operación crítica, contextos de módulos participantes enlistados en la misma `DbConnection`/`DbTransaction` [T04]. Cada módulo escribe su esquema mediante contrato; el host decide commit/rollback; ningún participante confirma por su cuenta. Alternativa si complejidad: un DbContext físico compartido con mapeos y repositorios internos por módulo, sujeto a ADR y prueba arquitectónica; no dos commits independientes. No usar TransactionScope distribuido ni un segundo servidor.
- Reserva: bajo control, resolver vencidas pertinentes, revalidar publicación/capacidad/tarifa/intervalos, insertar asignación y reserva + idempotencia + auditoría, commit; conflicto HTTP 409. Lecturas pueden mostrar un estado que cambia antes del POST; nunca garantizan la reserva. Una estancia prolongada bloquea nuevo ingreso y se señala a recepción sin cambiar silenciosamente intervalos históricos.
- Pago: obtener control y revalidar estado y reloj UTC efectivo inmediatamente antes de decidir pago; ahora >= vencimiento significa expirada. `clock_timestamp()` devuelve instante actual, a diferencia de `now()` que se fija al inicio transaccional [T05]. Definir reloj inyectable de pruebas coherente con fuente productiva. Aprobación simulada única, confirmación y auditoría/outbox en el mismo commit; rechazo de pago no amplía plazo. Reintento idéntico retorna resultado original solo tras revalidar autorización; misma clave distinto contenido se rechaza. No recolectar datos de tarjeta.
- Expiración: hosted service en ambas réplicas consulta candidatos en lotes al menos cada 60 s en condiciones normales; toma control en orden, revalida y transiciona una vez. No bloquear primero reserva y después habitación. Propuesta de cola de trabajo sin broker: candidatos sin lock, control por habitación y segunda comprobación; trabajo duplicado puede competir pero no duplicar efectos. Falla DB: no confirmar nada, registrar y reintentar; medir atraso.
- Check-in: validar fecha/hora local, reserva confirmada, habitación libre, limpia y operativa, más control de identidad por recepción. Check-out: estado FINALIZADA, liberar asignación/ocupación, limpieza PENDIENTE y exactamente una tarea por estancia, auditoría y eventos en una transacción. Si cualquier escritura falla, rollback de todo. Protección adicional de ocupación única, unicidad tarea por estancia y aprobación/reversión por reserva. Ninguna limpieza modifica ocupación.
- RN-015: mantenimiento planificado por fechas se rechaza si se cruza con compromiso activo; crítico inmediato conserva reservas anteriores afectadas y las señala. Cerrar bloqueo crítico en el instante UTC de resolución; historia permanece. H-04 pendiente de especificar comparación de fechas/timestamps en LLD (propuesta en matriz de pendientes).

**Validación:** AT-NF-03, AT-RF-017/019/020/022/023/024/028 y AT-X aplicables, base PostgreSQL real con Testcontainers, 10 rondas de 2 y una de 20 solicitudes, dos réplicas, fallo inyectado y conteo de filas. No deshabilitar exclusión en baseline de rendimiento.

## 5. Entrega durable y auditoría (ADR-005)

Propuesta H-05: transactional outbox en esquemas propietarios de productores (no octavo módulo ni servidor nuevo). En la misma transacción de cambio de negocio, persistir envelope con eventId, tipo/versión, UTC, recurso/correlación y payload mínimo; audit exitoso se anexa mediante contrato Reporting en esa transacción. Rechazos relevantes se registran en una transacción separada cuando DB disponible (sin falsificar commit); si DB está caída, log estructurado y alerta, reintento según política LLD. No incluir datos bancarios, credenciales ni PII innecesaria.

Relay hosted en cada réplica: reclamar lote de eventos mediante lease persistente o `FOR UPDATE SKIP LOCKED` en transacción corta; commit de claim; entregar a Notifications y/o invalidación cache fuera de lock de negocio; confirmar consumo por consumidor solo tras éxito. Si cae antes del ack, vence lease y se reentrega. Dedupe por (evento,destinatario), y consumidores con marca por evento/consumidor o efecto idempotente; no prometer exactly-once transporte. Cada destino tiene progreso independiente. Backoff acotado, métricas de edad de pendiente, intentos, error sin datos sensibles y alerta para reintento manual autorizado. No descartar evento silenciosamente al agotar intentos. Destinatarios según RN-017 y elegibilidad; no exponer huésped a limpieza. Un fallo de notificación no revierte una reserva ya confirmada. Pruebas de caída antes/después de commit, lease vencido, consumidor caído, duplicado y reinicio de réplicas.

## 6. Seguridad y privacidad (ADR-006)

- Identity con hash de contraseña, correo único normalizado, rol principal por cuenta, alta pública CUSTOMER, protección último ADMIN, control de trabajador con tarea activa. Propuesta de cookie de sesión mismo origen HttpOnly/Secure/SameSite=Lax, no token en localStorage, 30 min inactiva, 8 h absoluta, 12–128 caracteres, bloqueo de intentos según RNF-01. Sesión persistida en PostgreSQL (id opaco o ticket referenciado, estado, expiración y revocación); verificar vigencia, cuenta activa y rol actual por petición autenticada, no solo cada cierto intervalo. Logout invalida sesión y desactivación/rol revoca sesiones correspondientes; en operaciones críticas definir revalidación bajo control con LLD. Si DB no disponible, fallar cerrado, no confiar en cookie antigua.
- Claves ASP.NET Data Protection compartidas en volumen persistente exclusivo de backend, mismo ApplicationName y configuración, acceso mínimo; cifrar claves en reposo con certificado/secret fuera de repo y respaldarlo por canal restringido. Microsoft explica los problemas de cookies/antiforgery cuando réplicas no comparten claves [T06]. No usar Redis como única fuente de sesión revocable.
- CSRF token en login, registro, logout y mutaciones según mecanismo LLD; ninguna mutación en GET. CORS cerrado al origen previsto; validación de retorno local, policy por rol y por recurso (propio/asignado), no confiar en roles/importe/id del navegador. 401 sin sesión; 403 para operación no autorizada; 404 cuando proteger existencia según contrato LLD; 409 conflictos; 400 validación; ProblemDetails sin secretos. Límite de intentos persistente por cuenta y protección por origen; no revelar existencia de cuenta. HTTP 429 para limitación explícita.
- TLS externo y hacia Nginx origen; red privada backend; cabeceras reenviadas confiables solo desde proxy conocido, descartar spoofing de cliente; limitar exposición del origen al proxy autorizado y SSH administrativo restringido. Políticas CSP, anti-sniffing y protección framing, límites de cuerpo y timeouts; configuración final LLD/DevOps. Logs correlacionados sin cookies/tokens/cuerpos sensibles.
- Imágenes ADMIN: autorización y CSRF, JPG/PNG/WebP real raster, máximo 5 MiB de subida, nombre generado, validar dimensiones y decodificar/re-encode seguro, sin SVG/HTML, sin traversal. Publicar únicamente variantes optimizadas y autorizadas. No usar datos reales ni fotos sin derechos; portal marcado demo si aplica.

### Amenazas y controles

| Riesgo | Control | Evidencia prevista |
|---|---|---|
| Escalada/IDOR | rol + propietario/asignado en backend, denegar por defecto | AT-NF-01, AT-RF-005, negativos por rol |
| CSRF/robo de sesión | cookie segura, antiforgery, sesión revocable y claves comunes | logout y CSRF en ambas réplicas |
| SQLi/XSS | parámetros EF/Npgsql, validación DTO y salida codificada, texto web sin HTML libre | entradas maliciosas controladas |
| Doble reserva/pago | exclusión, control común y unicidad idempotente | AT-NF-03 |
| Exposición de PII/archivos | DTO mínimos, autorización, validación raster y redes | AT-NF-02 |
| Abuso de tráfico | límites, paginación, timeouts, pool y recursos | AT-NF-04/05 |
| Fallo de dependencia | fallback Redis, fail-closed DB, copias y alarmas | AT-NF-10/13/15 |

## 7. Cache Redis y CDN (ADR-007)

Cache-aside [T07], solo representaciones públicas, con claves prefijadas por entorno y versión de proyección. TTL inicial de RNF-10:

| Proyección pública | TTL | Invalidar/versionar cuando |
|---|---:|---|
| Contenido portada/contacto/políticas | 10 min | edición Website |
| Catálogo/descripciones | 5 min | cambio Rooms/publicación/foto o tarifa visible Billing |
| Servicios | 15 min | edición Website |
| Galería P1 | 15 min | edición Website |

Lectura: consultar versión autoritativa de proyección en PostgreSQL (consulta ligera); buscar clave Redis de versión. Si miss, obtener datos y versión coherentes (snapshot/segunda lectura y reintento) y poblar únicamente esa versión con TTL; si Redis falla, leer DB directamente. Escritura: incrementar versión de proyección en mismo commit del cambio, invalidar claves previas después del commit mediante outbox/reintento; no repoblar versión actual con datos antiguos. Esta propuesta evita carrera lectura antigua→repoblación después de invalidar. Los cambios de tarifa que alteran catálogo se reflejan en versión dependiente; propuesta LLD de clave compuesta por versiones Rooms/Billing, no escritura cruzada. Costo: lectura de versión DB por request, medir efecto neto, no prometer mejora. Si DB falla no publicar datos como nuevos; error controlado. Limitar tiempo de Redis y stampede mediante coalescencia si se mide necesaria; ningún lock de cache protege reservas. Medir hit/miss de representaciones, no equiparar a ahorro total de DB.

Búsqueda RF-016, cotización RF-027, reservas, pagos, reportes MVP, permisos y estados operativos consultan PostgreSQL, no cache pública. CDN solo `/assets/` y media pública versionada; API completa, HTML de entrada y respuestas autenticadas no cacheadas en edge; `no-store` en API privada y dinámica, HTML revalidado. No activar Cache Everything. Bypass explícito de /api y cookies de sesión para respuestas dinámicas; comprobar que las reglas no invaliden política de estáticos. URLs de media inmutables versionadas, sin sobrescritura, y retiro de publicación no implica borrar bytes históricos sin política. Si material pasa a privado/no autorizado, purgar y revocar acceso; nunca publicar archivos privados. Cloudflare permite reglas y control de cache por origen [T08].

## 8. Frontend, rendimiento y experiencia (ADR-008)

Una SPA. Rutas propuestas: `/`, `/habitaciones`, `/reservar`, `/mis-reservas` dentro de portal cliente, `/admin`, `/receptionist`, `/housekeeping` con layouts propios. Los nombres son navegación de alto nivel, no contrato final. Guardas UI solo usabilidad; backend autoriza. Carga diferida de tres paneles, división por rutas, evitar payload innecesario, paginación (20 default, max 50 propuesta RNF-04), imágenes optimizadas con dimensiones y lazy loading bajo pliegue; portada prioritaria. React no replica reglas de negocio, presenta estados y errores. Mantener granate/blanco, glassmorfismo solo barra superior, modal y panel flotante; tablas opacas, foco/etiquetas/contraste y estado textual. Test a 360/768/1440 px, teclado y contraste según RNF-09. Metas RNF-08: JS inicial <=350 KiB gzip, portada <=600 KiB y miniaturas <=200 KiB, LCP <=2.5 s mediana de 3 mediciones móviles; evidencia Lighthouse, build y headers CDN. No declarar resultados.

## 9. Despliegue, DNS, CDN y escalabilidad (ADR-009)

VPS único autorizado (CPU/RAM, proveedor y precio pendientes); Docker Compose con `nginx`, `api-1`, `api-2`, `postgres`, `redis` y job `migrate` de la misma release que termina una vez. En local una réplica suficiente para iterar; producción/demo para escala dos instancias idénticas. Frontend es build servido por Nginx. Healthchecks DB y API; Docker Compose puede ordenar dependencias por salud y finalización de migrador [T09], pero arranque ordenado no reemplaza tolerancia a fallos en ejecución. Nginx usa upstream round robin y detección pasiva de fallos con parámetros acotados; no asumir active health checks de Nginx Plus. Evitar reintentos transparentes de escrituras no idempotentes [T10/T11]; reintento cliente usa clave y verificación según LLD. Migración y DNS de origen deben considerar cambio de IP de contenedor/reload seguro. Probar alternancia de 20 solicitudes, continuidad de sesión y parada controlada; objetivo recuperación <=30 s RNF-06, no HA real. Health `/health/live` y `/health/ready` internos: readiness depende de DB y esquema compatible; Redis fallido marca degradación, no inutiliza API. No revelar diagnósticos internos públicos.

Red edge: Nginx y API; red data: API, PostgreSQL, Redis y migrador, sin puertos DB/Redis públicos; exponer solo HTTPS/HTTP redirección, SSH administrativo restringido. Volúmenes separados: PostgreSQL data, media RW compartida por APIs (Nginx RO para publicación), claves Data Protection RW solo APIs, certificados/secretos montados restringidos. Redis descartable. Montar media en ambas réplicas, guardar archivo temporal seguro, validar, escribir durable con nombre inmutable y publicar referencia en transacción después de archivo presente; si DB falla queda huérfano a limpiar de forma segura, no referencia rota. No eliminar archivo aún referenciado. No usar volumen de contenedor efímero. Diseñar backup consistente DB+media+claves/certificados mediante pausa de escrituras o protocolo de snapshot documentado; copiar fuera del volumen y restaurar aislado. RPO <=24h, RTO <=60min objetivo. Hacer una restauración real y verificar 3 lecturas/flujos. Un solo VPS/disco es punto único de fallo; no afirmar tolerancia a pérdida total sin respaldo externo.

### DNS y CDN (plan, no configuración realizada)

1. Confirmar titularidad de dominio o subdominio y autorización (no comprar/registrar sin permiso). Elegir nombre real en fase 14, no asumir `hospedajevargas.pe` disponible.
2. Configurar zona Cloudflare según proveedor DNS/registrador, registro A/AAAA solo si corresponde a IP real del VPS, proxy habilitado; usar origen HTTPS con certificado vigente y nombre correcto.
3. Habilitar Full (strict), redirección HTTPS, firewall del origen a redes Cloudflare autorizadas (mantener acceso administrativo restringido; considerar origin pulls si viable). Verificar el certificado del origen antes de activar [T12]. No usar Flexible.
4. Cache únicamente estáticos versionados conforme §7. Verificar resolución DNS, certificado público, cabeceras CDN (p.ej. CF-Cache-Status en recurso caliente), y API privada sin HIT. Registrar fecha, URL, commit y evidencia; nunca credenciales.

### PostgreSQL y escalabilidad de datos

Pool Npgsql explícito por réplica y número real de pools: presupuesto agregado <= `max_connections` menos reserva administración/migración; ilustración no configuración: si 100 conexiones, 20 reservadas y 2 réplicas con un pool cada una, máximo teórico 40 por réplica, iniciar menor según memoria y pruebas; si hay pools múltiples dividir presupuesto, medir y ajustar. Índices B-tree compuestos según consultas, GiST obligatorio, paginación y agregados sin N+1. Tres consultas RNF-07 con `EXPLAIN (ANALYZE, BUFFERS)` antes/después, 5 ejecuciones calientes por configuración, mediana; no ejecutar consultas de escritura destructivas. Meta al menos una mejora sin regresión >20% en las otras o declarar incumplimiento. Particionamiento/réplicas de lectura y almacenamiento distribuido son opciones futuras, no P0. No usar réplica de lectura para autoridad de reserva.

### Plan de medición

Conservar RNF-04/05/06/07/08/10 y dataset determinista: 25 habitaciones, cinco tipos, al menos 4 cuentas personal y 10 clientes sintéticos, 20 000 reservas históricas coherentes en dataset rendimiento, volumen real registrado. Smoke 1 VU, luego 15 min: 0→10→25→50→100 (2 min cada tramo), meseta 4 min, descenso 3 min; 70% búsqueda/cotización, 20% público, 10% reservas propias; pausas 1–3s. Separar carga de escritura y concurrencia. Escenarios A (1 réplica sin Redis, índices base conservando restricciones), B (índices optimizados), C (Redis), D (2 réplicas); mismo hardware, datos y mezcla. Medir p95 búsqueda <2s, errores inesperados <1%, p50/p99/RPS/CPU/RAM/DB conexiones, hit/miss; no contar conflicto esperado como éxito sin verificarlo. CDN aparte; Lighthouse aparte. No afirmar que dos réplicas duplican capacidad. Si no se logra meta, reportar medición real y limitación.

## 10. CI/CD, observabilidad y operación (ADR-010/011)

GitHub repo monorepo, migraciones y seeds sintéticos (no dumps reales, no `.env`, secretos ni datos de huésped). CI PR/push: restore/build .NET, lint/typecheck/build React, xUnit, Testcontainers, NetArchTest, Playwright; ejecutar flujos críticos en runner compatible con Docker; publicar reportes de ejecución y fallos, no marcar verde una suite omitida. CD solo de commit aprobado y CI verde, entorno protegido, secretos de entorno cuando estén disponibles y permisos mínimos [T13]. Imágenes reproducibles etiquetadas por commit/digest, dependencias fijadas y revisión de acciones de terceros. Backup antes de migración, migrador de ejecución única con lock persistente, esquema compatible; mantenimiento breve si cambios no compatibles, no prometer cero downtime. Actualizar release, readiness, smoke, versión y rollback documentado. Si smoke falla, detener tráfico/retornar versión compatible; restaurar backup solo mediante procedimiento autorizado y reconociendo pérdida posterior; no rollback ciego de DB. GitHub Actions no ejecutado aún.

Logs estructurados, request/correlation id, versión/instancia, duración, estado, sin datos sensibles. Métricas DB pool/conexiones, latencias/errores por endpoint, hits/misses, edad de outbox y expiraciones, CPU/RAM; health separados. Auditoría RN-020 con actor/rol/acción/recurso/UTC/resultado/correlación y acceso ADMIN sin edición. Problemas API normalizados, no stacktrace público. Evidencias en `docs/evidencias/`, pruebas en backend/tests y tests/e2e, tests/k6 según plan posterior. No agregar plataforma de observabilidad costosa sin necesidad; logs Docker y métricas básicas bastan como punto de partida.

## 11. Riesgos y escenarios arquitectónicos

| Riesgo/escenario | Respuesta propuesta | Verificación |
|---|---|---|
| Dos clientes y dos réplicas | uno gana, conflicto verificable, cero solapes | AT-NF-03 |
| Pago espera más de vencimiento | reloj efectivo post-lock y transición persistida; no confirmar | AT-RF-019/020/028, H-03 |
| Falla tarea al check-out | rollback completo; reintento idempotente | AT-RF-024 |
| Redis caído/lectura antigua | versión autoritativa, fallback; reserva intacta | AT-NF-10 |
| Proceso cae tras commit | evento durable reentregado, aviso único | AT-RF-030 |
| Réplica detenida | sesión válida en otra; datos confirmados conservados | AT-NF-06 |
| VPS/DB cae | fallo cerrado, respaldo externo y restore; sin HA garantizada | AT-NF-13/15 |
| Mantenimiento crítico con reserva previa | bloquear nuevas, señalar previas sin cancelación silenciosa | AT-RF-014/015/016/023 |
| Cuota, plazo o infraestructura insuficientes | diferir P1, medir alcance real; criterios no verificados pendientes | DP-10 |

## 12. Cierre y dependencias

Revisar [matriz HLD](arquitectura/01-trazabilidad-y-pendientes.md), ADR y [referencias](arquitectura/02-referencias-y-validacion.md). No afirmar que se ejecutaron pruebas o desplegó. Fase 06 definirá contratos, DTO, rutas REST, dependencias físicas, UoW/locks globales, idempotencia, reloj, sesión, outbox, errores y pruebas; Fase 07 diseñará ER, esquema físico, índices y migraciones en diseño; Fase 08 UI; Fase 09 SDD; implementación posterior. Resolver H-01/02/04 con políticas aprobadas y H-07 con comprobaciones externas. No ampliar alcance sin control de cambios.
