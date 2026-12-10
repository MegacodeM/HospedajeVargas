# FASE 09 — Plan DevOps, escalabilidad, caché y carga

**Proyecto:** HV-2026 · 10/12/2026. **Diseño, no implementación:** no se han creado Dockerfiles, Compose, workflows, servidores, DNS, certificados, Redis ni scripts k6. Fuente: [HLD](07-arquitectura-HLD.md), [LLD](08-arquitectura-LLD.md), [ADR](arquitectura/00-indice.md), [BD-04](base-de-datos/04-indices-reportes.md), [BD-05](base-de-datos/05-migraciones-seeds-backups.md), [RNF](05-requerimientos-no-funcionales.md). G-DEP pendiente. No ejecutar operaciones remotas sin permiso concreto del titular; trabajo local de test separado.

## 1. Estrategia de entornos

| Entorno | Topología | Datos | Objetivo |
|---|---|---|---|
| Dev Windows | VS Code/Codex, .NET/Node en host; PostgreSQL/Redis Compose local, API 1 réplica | sintéticos; DB/Redis sólo loopback si host requiere puerto, nunca red pública | desarrollo y pruebas rápidas |
| Test/CI | contenedores efímeros, PostgreSQL real/Redis, host test, browser | fixture aislado | U/I/Arch/E2E reproducibles |
| Demo local | Nginx + misma imagen api-1/api-2 + Postgres + Redis + migrate | DEMO | probar réplicas, salud, restore |
| PERF | mismo entorno dedicado por configuración A/B/C/D, generador aparte si viable | PERF idéntico, no PII | medir 100 VU y tres consultas |
| Demo VPS | Docker Compose, Nginx 80/443, API privada, PG/Redis privados; Cloudflare | demo autorizado, nunca datos reales sin proceso de seguridad | evidencia de despliegue/DNS/CDN |

VPS único y PostgreSQL único = puntos de fallo; no prometer HA ni capacidad real. Infraestructura depende de recursos, presupuesto y permiso. Si laptop 16 GB o disco limitado, trabajar con una réplica en dev y ejecutar dos solo en ensayo, vigilar RAM/SSD; no instalar DB/Redis nativos y duplicados si Docker basta. No instalar WSL/Docker ni descargar imágenes automáticamente durante P00. 

## 2. Docker, Nginx y gestión de configuraciones

| Servicio futuro | Imagen / configuración | Persistencia / red |
|---|---|---|
| `postgres` | PostgreSQL 18 patch aprobado, health `pg_isready`, roles separados admin/migrate/runtime | volumen DB, red privada, no puerto público |
| `redis` | versión compatible verificada, timeout corto, memoria limitada y política de eviction revisada | solo caché pública recuperable; privada, auth si aplica; sin sesión de negocio |
| `migrate` | misma imagen API en modo migrador CLI, ejecución one-shot | permiso migrador, lock de release exclusivo, sale con error si falla |
| `api-1`,`api-2` | idéntica imagen Release por SHA/digest, usuario no-root si viable | red interna; conexión DB con pool limitado, shared Data Protection keyring privado y media persistente compartida |
| `nginx` | imagen aprobada, build frontend multi-stage servido estático; rutas proxy /api, /media | red expuesta solo 80/443, TLS origen, no monta claves privadas ni DB |

Configurar por entorno: DB host/name/user/password via secretos externos, Redis conexión privada, modo demo (bloquear real), origen permitido, keyring, media root, límites de carga, logging, TTLs y pool. Nombres definitivos se documentan en `.env.example` sin valores secretos tras T02. Mantener versiones explícitas y lockfiles: `global.json`, Directory.Packages.props, package-lock, digest de imagen para release. No usar etiquetas flotantes en despliegue evaluado. Verificar `docker compose config` local sin mostrar secretos en evidencias; `docker compose ps`, health y logs redactados. En dev usar `127.0.0.1` para servicios publicados solo si backend está en host. No exponer puertos 5432/6379 en VPS.

Nginx: raíz SPA con fallback `index.html` solo rutas frontend; `/api/` encaminada a upstream de API sin fallback SPA, encabezados proxy de confianza, timeouts y body max coherente con 5 MiB más overhead multipart; limitar rutas de health/proxy; no reenviar mutaciones a otra réplica automáticamente si hay ambigüedad, K estable/reconsulta. `/media/` servir únicamente archivos públicos inmutables autorizados, sin listing ni acceso al keyring/temporales. Usar proxy headers únicamente desde Nginx/Cloudflare confiable, no confiar IP forjada de Internet; limitar abuso. CDN no aplica a API ni sesiones. Build frontend en CI, no Node en servidor runtime. Health liveness no depende de Redis; readiness verifica DB; no publicar detalles internos. Para caída usar detección de Nginx/health (no asumir health check activo de edición OSS); prueba real y documentar recuperación. No prometer que el balanceador reparte exactamente 50/50.

Migraciones: respetar M00–09 de BD-05. T02 prueba extensión/rango/FK/cascada/Identity/UoW; secuencia de migraciones por módulo en T03–18 con padres primero, referencias cruzadas en M07 cuando sea necesario. Construir una release inicial coherente M00–08; no desplegar frontend/servicio parcial con constraints pendientes. En cada incremento las FKs necesarias se prueban en DB real, dependencias aún no completas se validan con fixtures explícitos y revalidan T24. No ignorar FK ni usar EnsureCreated. `migrate` exclusivo por release, backup antes de aplicar, detener escritura incompatible, verificar schema y salud. M09 añade solo índices adicionales tras baseline, no elimina constraints. Ante fallo, detener, rollback de binario solo si compatible; corrección hacia delante o restore aprobado si no. No Down destructivo automático.

## 3. PostgreSQL: índices, conexiones, historiales
- Usar GiST EXCLUDE para asignaciones activas por cuarto y festivas por tipo; mantener índices únicos de estancia abierta, pago aprobado, tarea abierta/por stay, tarifa vigente, foto vigente. Bloqueo ordenado y reloj efectivo, constraints no sustituibles por Redis.
- Paginación 20/50, proyección DTO, índices B-tree compuestos según BD-04 IDX-01–31; evitar N+1, medir antes/después. Mantener versionado de tarifa/política y estado temporal de inventario/bloqueos. Mismos datos/estadísticas para comparación.
- Presupuesto de conexiones: propuesta BD-DP08 `max_connections=100`, reserva 20 admin/migrate y pool 20 por API (dos réplicas → hasta 40, comprobar pools distintos por connection string y jobs). Ajustar a memoria/capacidad real. Registrar número total de pools, conexiones activas y saturación; no aumentar sin evidencia. No introducir PgBouncer, particionamiento ni read replicas sin necesidad medida.
- Q1 disponibilidad por intervalo/capacidad/publicación/bloqueo, Q2 reservas por dueño y fecha, Q3 reportes históricos por periodo: al menos cinco ejecuciones después de calentamiento, `EXPLAIN (ANALYZE, BUFFERS)` en test y datos reproducibles; mediana, filas/buffers, plan, tamaño. `ANALYZE` estadísticas previo de forma comparable. Si no mejora, conservar resultado y explicar. No retirar restricción para baseline.

## 4. Redis y escalabilidad del frontend

| Proyección | Clave conceptual de LLD | TTL |
|---|---|---:|
| Portada/público | `hv:<env>:website:<version>` | 600 s |
| Servicios | `hv:<env>:services:<version>` | 900 s |
| Catálogo | `hv:<env>:catalog:<roomsVersion>:<billingVersion>:<filterHash>` | 300 s |
| Galería P1 | `hv:<env>:gallery:<version>` | 900 s |

Cache-aside: consultar versión vigente en PostgreSQL, GET Redis; hit retorna proyección de misma versión, miss consulta datos+versión coherentes en snapshot y llena esa clave. Mutación incrementa versión en commit; Outbox notifica invalidación de claves previas y reintenta. Si carrera llena clave antigua, futuras lecturas no la usan; TTL la elimina. No `KEYS` masivo. Fallback a PostgreSQL ante timeout Redis (100–300ms propuesta LLD, medir); si DB falla, no servir versión vieja como verdad de disponibilidad. Prohibido cachear disponibilidad/cotización/pago/permiso/sesión/reporte P0; sin credenciales ni PII. Medir hit/miss >=2 claves y hit rate H/(H+M) con denominador, actualización normal y Redis caído/invalidación; no prometer mejora de búsqueda, que siempre consulta BD.

SPA React: chunks lazy de paneles, no descargar admin/recepción/limpieza en portal inicial; minificar, tree-shaking, imágenes WebP o raster optimizado, tamaño/aspect ratio, hero no lazy, demás lazy. Medir build producción: 350 KiB gzip JS inicial, >=3 chunks, portada <=600 KiB, miniatura <=200 KiB, mediana de 3 LCP móvil <=2.5s meta RNF-08. Glassmorfismo solo elementos previstos; fallback sólido. No copiar maquetas PNG enteras como recursos del runtime. CDN para activos con hash/nombre inmutable; HTML shell no cache duradero para evitar versión vieja. No cachear respuesta con cookie/Set-Cookie ni información privada. 

## 5. Protocolo k6 y evaluación comparativa (T28)

### 5.1. Diseño del experimento

| Configuración | Backend | Redis | Índices adicionales |
|---|---:|---|---|
| A | 1 | no | baseline, constraints e índices de integridad presentes |
| B | 1 | no | adicionales medidos |
| C | 1 | sí | mismos de B |
| D | 2 | sí | mismos de C |

Restaurar dataset PERF idéntico/semilla y configuración no secreta, mismo hardware/red/imagen/versión, recursos y calentamiento documentados; si caché C/D caliente, establecer calentamiento idéntico y registrar fría/caliente por separado. No comparar tiempos de CDN con Redis: para backend usar Nginx/origen test autorizado sin CDN o regla bypass. Prueba CDN separada. Si runner comparte VPS/laptop, declarar sesgo. Dataset histórico 25 cuartos/20k reservas coherentes, búsqueda actual válida y suficientes cuentas de test para 100 VU; no crear reservas reales. Login de test por cookie/CSRF y cuentas sintéticas en setup o preparación; no mezclar login en la distribución sin declararlo. No compartir credenciales demo públicamente.

### 5.2. Carga escalonada original

| Tramo | Duración | VU al final |
|---|---:|---:|
| Inicio → 10 | 2 min | 10 |
| 10 → 25 | 2 min | 25 |
| 25 → 50 | 2 min | 50 |
| 50 → 100 | 2 min | 100 |
| Meseta | 4 min | 100 |
| Descenso | 3 min | 0 |
| Total | 15 min | — |

Smoke 1 VU previo, validar schema/estado de respuesta. 70% búsqueda/cotización (EP-31/47), 20% público catálogo/website (EP-17/58), 10% consulta autorizada de reservas propias (EP-35/36); pausas 1–3 s. Definir mezcla por solicitudes/iteraciones y reportar distribución real; elegir fechas y datos de fixture, no medir solicitudes inválidas como éxito. Registrar etiqueta `search` de búsqueda y etiqueta `phase=plateau` (o métrica/tramo equivalente para meseta 100 VU; verificar cálculo por tiempo y logs). p95 búsqueda en meseta <2000ms, errores inesperados <1% de escenario, no corrupción/reinicio inesperado. k6 checks de status y contenido; contador/tasa de errores inesperados, no excluir 5xx/timeout o 2xx incorrectos. 409 solo esperado si fixture de carrera lo permite y valida resultado. Medir p50/p95/p99 por endpoint, RPS, VU, latencia, CPU, RAM, conexiones, DB plan, hit/miss. Los VU no son usuarios únicos ni RPS. 

### 5.3. Escenario de escritura separado
10 rondas de 2 solicitudes simultáneas, una de 20, misma habitación/intervalo, K diferentes, fixture independiente por ronda; dos réplicas. Exactamente una asignación válida en cada ronda si demás condiciones satisfacen; 409 esperado, contar filas con consulta de solapes. Repetir misma K → resultado original, nueva K mismo intento no duplicar pago/tarea. Carrera pago/expiry, check-in, check-out/rollback y crítica/creación con suite integración aparte. No contaminar dataset A/B/C/D. Tras ensayo consultar cero pares de intervalos solapados, cero doble ocupación, <=1 pago/reversión y 1 tarea por estancia finalizada. Detener ante corrupción, exposición de datos o sobrecarga no autorizada.

### 5.4. Resultados y comparación
Tres repeticiones/configuración si viable (4 × 3 × 15 min de carga efectiva más setup; prever tiempo, no reducir arbitrariamente). Si solo una, declarar n y no inferir robustez. Registrar hardware, red, SHA, imagen, pool, dataset/semilla, logs, tiempos, versión k6, métricas por run y mediana. Comparar A→B (índices), B→C (Redis), C→D (réplicas); reportar porcentaje de diferencia de p95/RPS con denominador explícito, no asegurar causalidad si cambian condiciones. Si no alcanza 100 VU, documentar capacidad observada y meta incumplida, probar escalón menor sin cambiar objetivo. Guardar raw JSON y resumen sin tokens, planes EXPLAIN, queries, resultados. No inventar gráficas. Usar [plantillas](sdd/05-plantillas-evidencia.md).

## 6. CI/CD con GitHub Actions

T27 crea CI tras pruebas funcionales. T29 crea y ejecuta CD solo G-DEP. Repo privado inicialmente por propuesta, titular revisa contenido/visibilidad y autoriza push; nunca backups reales, `.env`, tokens, archivos privados ni credenciales. GitHub contiene código, migraciones, scripts/semillas ficticias, docs, pruebas y pipeline. No subir DB dump real. Registrar versiones de dependencias/actions aprobadas y usar permisos mínimos; no ejecutar secrets en PR no confiable, no interpolar input externo como shell. Secretos de despliegue en environment/secret manager, acceso SSH restringido y host key conocida. 

| Fase CI | Acción futura | Condición |
|---|---|---|
| checkout/restore | versión y dependencias fijadas .NET/Node, npm ci | fallo detiene |
| build | .NET Release + Vite prod, lint/typecheck | sin errores |
| unit/arch | xUnit, cobertura, NetArchTest | críticos pasan |
| integration | PostgreSQL/Redis efímeros, migraciones, AT negativos | invariantes pasan |
| E2E | stack test, browsers Playwright | seis flujos mínimos |
| package | imágenes SHA/artefactos, SBOM/escaneo si disponible, informes | solo tras éxito, sin secretos |
| gate | prueba controlada de fallo, no release | CI debe bloquear CD |

CD: trigger manual/tag/commit autorizado de CI verde; concurrency group por entorno (no dos migraciones), environment con aprobación; resolver SHA/digest de imágenes y verificar, backup antes de migración, ejecutar `migrate` único, arranque/rollout controlado, health, smoke de login público/availability y estado sin secretos, registrar URL/SHA. Si falla, detener, recuperar versión binaria anterior solo si schema compatible; si no, forward fix o restore aprobado en entorno aislado con análisis de pérdida. No `docker system prune -a`, `down -v`, Drop DB ni rollback destructivo automático. No exponer SSH indiscriminadamente. Validar una CI exitosa + una prueba fallo y un CD automatizado real; si no hay acceso remoto, plan local no satisface criterios 10/12 completamente.

## 7. DNS, CDN y HTTPS (solo recursos autorizados)

1. Confirmar dominio/subdominio que controla el estudiante, VPS/IP, cuenta Cloudflare y permiso de cambiar registros; no adquirir dominio o publicar sin aprobación/costo revisado. Revisar registros existentes, respaldar configuración, no alterar dominios ajenos.
2. Configurar DNS A/AAAA a origen autorizado solo para subdominio de demo; habilitar proxy Cloudflare si corresponde; asegurar certificado válido en origen y modo SSL/TLS Full (strict). No Flexible ni deshabilitar verificación TLS. Nginx redirige HTTP a HTTPS; confiar forwarded headers solo de proxies configurados; limitar acceso directo origen si posible sin romper administración.
3. Cache Rules: caché únicamente assets públicos versionados (CSS/JS/imagenes) y respetar headers; excluir `/api/*`, login, contenido autenticado y respuestas con cookie/sensibles. No cachear HTML de sesión. Probar sin sesión, con sesión y otro usuario; no mostrar datos ajenos. Cabeceras `Cache-Control` y `CF-Cache-Status` reales (HIT tras calentamiento del recurso elegible); no exigir HIT en /api. No guardar tokens de Cloudflare en repo.
4. Comprobar DNS real y HTTPS con navegador/`Resolve-DnsName` o `nslookup`, `curl.exe -I` a URL autorizada, cert válido edge/origen, IP origen privada de datos, rutas /api sin SPA fallback. Guardar solo resultados públicos y capturas de configuración sin secretos. Si falta VPS/dominio, mantener G-DEP y criterio 10 pendientes; localhost no demuestra DNS/CDN público.

## 8. Backups, recuperación y observabilidad
- Backup diario y antes de migración: `pg_dump` consistente + media pública autorizada/metadata y keyring privado protegido, coordinar snapshot/quiesce escritura para correspondencia DB/archivos. Retención propuesta 7 diarias, externa al volumen, cifrado y acceso restringido, registrar checksum, fecha/SHA/schema; no publicar backup en GitHub. Redis prescindible. Verificar restore `pg_restore` a DB nueva aislada, no sobre prod; recuperar media y claves, comprobar conteos/invariantes/archivos y tres lecturas/flujos; probar reinicio. RPO ≤24h y RTO ≤60min son objetivos, medir edad y duración. Si keyring cambia, documentar efecto de sesiones; nunca respaldar claves en web root. 
- Health `/health` interno según diseño, liveness/readiness, alertas por DB, atraso expiry/outbox, estado FAILED_REQUIRES_REVIEW, errores y pool. Logs estructurados con correlation/traceId, actor/acción/recurso permitido, hora UTC, no PII ni contraseñas/tokens; mostrar instance id diagnóstico seguro solo entorno de prueba. Métricas CPU/RAM, latencia, RPS, tasa de errores, conexiones, cache hit/miss, colas y leases. Registrar límites del VPS único, recuperación y rollback.
- Entregables futuros: Compose/Dockerfiles, nginx.conf, workflows, scripts k6, migraciones y seeds, reportes reales de pruebas y carga, logs restauración/CI/CD, evidencias DNS/CDN. Toda evidencia con SHA/fecha. No son archivos implementados en este ZIP.
