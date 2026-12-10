# FASE 09 — Plan integral de pruebas y aceptación

**Proyecto:** HV-2026 · 10/12/2026 · Diseño propuesto. **Estado de todas las pruebas: NO EJECUTADA.** Fuente normativa: [RF/Gherkin](04-requerimientos-funcionales.md), [RNF](05-requerimientos-no-funcionales.md), [RN](06-reglas-de-negocio.md); [LLD](08-arquitectura-LLD.md), [BD](09-diseno-postgresql.md), [UX](10-diseno-UI-UX.md). Tareas T00–32 en [registro maestro](sdd/02-tareas-maestras.md). Usar versiones y herramientas verificadas, no prometer compatibilidad de paquetes sin spike.

## 1. Objetivo, alcance y estrategia
Verificar comportamiento y atributos de calidad del MVP, no solo existencia de pantallas. 38 RF P0 obligatorios y dos P1 opcionales (RF-006/040); detalles secundarios P1 diferidos. Cada RF tiene AT-RF-xxx original (40 escenarios), más AT-X01–12 y AT-NF-01–15. Los 52 escenarios Gherkin originales se conservan; los 15 AT-NF son verificaciones complementarias. Los 12 UX-T se conservan. Las pruebas nuevas se identifican con sufijo o ID separado, sin renumerar originales. La matriz de trazabilidad se amplía con `testId` real, archivo y ejecución al implementar, no sustituir texto Gherkin por una aserción trivial.

| Nivel | Herramienta y ubicación futura | Qué comprueba / límite |
|---|---|---|
| Unitaria | xUnit, `backend/tests/UnitTests/` | Entidades/VO, tarifas, estados, política, expiración con reloj, fórmulas, validadores. No sustituye transacciones reales. |
| Integración | xUnit + Testcontainers, `backend/tests/IntegrationTests/` | PostgreSQL 18 real, Redis, migraciones, HTTP host en proceso, locks, exclusiones, sesiones/CSRF, outbox/lease y rollback. No EF InMemory/SQLite para integridad. |
| Arquitectura | NetArchTest + grafo csproj | Siete módulos, contratos y capas sin dependencias prohibidas/ciclos; API en OpenAPI. |
| End to End | Playwright `tests/e2e/` | Navegador + backend + BD test real, 5 actores, navegación, permisos, flujo completo. |
| UX y accesibilidad | Playwright, revisión manual y axe compatible si aprobado, Lighthouse | Contraste, teclado, reflow, rendimiento de build; no certificación WCAG. |
| Rendimiento | k6, SQL EXPLAIN | 15 min/100 VU meta; comparar configuraciones, pruebas separadas de concurrencia. |
| Operación | Docker/Nginx, restore, CI/CD, DNS/CDN | Pruebas autorizadas de fallo, salud, persistencia, despliegue y HTTPS. |

### 1.1. Ambientes y datos
- Unidad: reloj inyectado, valores sintéticos, sin red ni datos reales. UTC para instantes, `America/Lima` para fechas/noches. Probar vencimiento exactamente T, justo antes/después; no `sleep` arbitrario para simular tiempo.
- Integración: Testcontainers con imágenes fijadas a versiones/patch compatibles; migrador de test real, DB y schema aislados por suite o fixture; transacciones de distintas conexiones para carreras y pruebas de rollback. No usar un único contexto/conexión para demostrar simultaneidad. Para fallos, introducir un adaptador o gancho únicamente de test; no dejar flags públicos en release.
- DEMO: F09-H01 pendiente: fixtures pequeños por caso; dataset funcional de referencia RNF 25 habitaciones, 5 tipos, >=4 empleados, >=10 clientes, todos sintéticos. PERF: 25 habitaciones/20 000 reservas históricas coherentes y actividad actual suficiente; semillas, conteos y reloj registrados. Nunca datos de huéspedes reales, credenciales fijas en Git ni cuentas demo privilegiadas en producción. Separar lecturas de carga y escrituras de test. Dominios `.test` y media autorizados.
- E2E: ejecutar servicios efímeros locales autorizados y usuarios aislados, cookies por browser context, limpiar solo bases de test expresamente autorizadas. Reloj determinista para estados; en demo manual usar fechas relativas. Pruebas en Chromium como mínimo, otros navegadores si tiempo. Capturas sin PII, traces solo ante fallo; revisar tokens/cookies antes de compartir.
- Producción/VPS: únicamente smoke y carga controlada en entorno autorizado de demo/test; nunca apuntar k6 a un tercero ni a huéspedes reales. Usar entorno aislado para restauración y pruebas de falla. Registrar perfil de red y hardware.

### 1.2. Pirámide y tareas
En cada T05–18 agregar tests del dominio e integración de su RF antes o junto al código; en T19–23 conectar E2E a API real. T24 ejecuta regresión funcional local, no es el primer momento de probar. AT-X08 se completa en T25 y variantes de dos réplicas en T26; la regresión integral y su evidencia se consolidan T27/T30, sin crear una dependencia circular. Una tarea backend puede quedar PARCIAL si la aceptación depende de UI/otro módulo; solo VERIFICADA cuando pase AT y negativos relevantes. P1 separado. T25/26/27/28/29 cubren calidad operativa. No contar una salida exitosa de compilación como prueba funcional.

## 2. Matriz de los 15 RNF (metas originales; no resultados)

| ID | Condición medible | Técnica / caso y evidencia | Tarea |
|---|---|---|---|
| AT-NF-01 | 0 accesos indebidos; 100% mutaciones protegidas con prueba anónimo/rol ajeno, propiedad/asignación, CSRF, sesión revocada entre réplicas | Matriz rol×EP y recurso ajeno; Identity/Playwright, cookie flags, revocación, 5 intentos/15min y bloqueo 15min si DP aprobado | T05/T24/T26 |
| AT-NF-02 | 0 secretos/PII reales expuestos, 0 campos privados a anónimo/limpieza, 100% archivos inválidos rechazados; DB/Redis privados | inspección Git/logs/DTO, límites 5 MiB/raster, prueba traversal, puertos/red y HTTPS | T07/T24/T26/T29 |
| AT-NF-03 | 0 superposiciones, doble ocupación o ingreso indebido; <=1 aprobado/reversión, 1 tarea por checkout | 10 rondas de 2 solicitudes y 1 de 20 sobre mismo cuarto/fechas; dos réplicas, SQL conteos; AT-X01–07/09–11; rollback | T10–15/T24/T26/T28 |
| AT-NF-04 | p95 búsqueda válida `search` <2000 ms en meseta 100 VU | k6 métrica search, p50/p95/p99, throughput; etiquetar meseta | T28 |
| AT-NF-05 | 15 min, 100 VU objetivo; errores inesperados <1%, sin corrupción/reinicio inesperado | mezcla 70/20/10, pausas 1–3s, smoke previo, JSON/summary, CPU/RAM/conexiones; 3 repeticiones si posible | T28 |
| AT-NF-06 | dos réplicas saludables, >=20 solicitudes independientes distribuidas; recuperación de enrutamiento objetivo <=30s tras caída, datos persisten | Nginx, logs instance sin secrets, sesión/consulta cruzadas, media compartida, fallo autorizado | T26/T28 |
| AT-NF-07 | 3 consultas (disponibilidad, reservas propias, reportes) antes/después; 5 ejecuciones/config tras calentamiento; mejora de tiempo mediano o buffers en >=1 y sin regresión >20% en otras como meta | EXPLAIN (ANALYZE, BUFFERS), planes, medianas, pool y conexiones; no quitar constraints | T02/T28 |
| AT-NF-08 | JS inicial <=350 KiB gzip, >=3 chunks paneles lazy; portada <=600 KiB/miniaturas <=200 KiB; LCP <=2.5s mediana 3 Lighthouse móvil; recurso CDN cacheable | build prod y tamaños, perfil Lighthouse, red; CDN se prueba T29 sin confundir backend | T25/T29 |
| AT-NF-09 | 360/768/1440 sin scroll global; teclado flujos; contraste 4.5:1 normal/3:1 grande; 0 violaciones críticas automatizadas + revisión manual | UX-T01–03/11; capturas, teclado/foco, reduced motion, estados con texto | T19–24 |
| AT-NF-10 | >=2 claves miss/hit, nueva versión tras cambio, caída Redis sin comprometer reservas, TTL/alerta; 0 confirmaciones por datos antiguos | Redis real, dos réplicas, carrera lectura/publicación, AT-X08; hit rate y p95 cacheable on/off | T25/T28 |
| AT-NF-11 | 7/7 módulos, 0 dependencias prohibidas/ciclos; 100% EP MVP OpenAPI/roles/errores | NetArchTest + csproj graph, contrato EP, revisión ADR/SDD | T01/T24/T27 |
| AT-NF-12 | 100% RF P0 con AT ejecutado, todas críticas aprobadas, cobertura líneas >=80% dominio Reservations/Billing/limpieza; 6 E2E | reportes xUnit/cobertura y Playwright, CI; alcance y exclusiones de cobertura explícitos | T24/T27 |
| AT-NF-13 | objetivo RPO <=24h y RTO <=60min; restore real aislado con conteos, media y 3 lecturas/flujo; reinicio sin pérdida | backup antes migración/diario, logs restore, edad/cifrado, imagen/llaves | T26 |
| AT-NF-14 | clon limpio reproducible, CI exitosa + bloqueo controlado, CD automatizado real, URL HTTPS/DNS/CDN con evidencia | logs de build/deploy SHA, smoke y headers CDN, certificado, red; si faltan recursos, pendiente | T27/T29 |
| AT-NF-15 | 100% mutaciones críticas de muestra con audit/correlación; 100% errores probados 400/401/403/409/500 con formato y sin secretos; métricas en carga | audit DB, ProblemDetails, logs estructurados/health, métricas CPU/RAM/conexiones | T03/T18/T24/T28 |

Todos los umbrales deben contrastarse con el RNF original antes de programar; esta matriz operacionaliza sin cambiar umbrales. No mezclar k6 lectura y pruebas de escritura. Errores HTTP esperados solo se excluyen de métrica de inesperados si se comprueba exactamente el resultado esperado.

## 3. Pruebas críticas de consistencia y seguridad

| Prueba | Caso de fallo/alterno obligatorio | Invariante a consultar en BD |
|---|---|---|
| AT-X01 | pago espera control hasta T de vencimiento; dos réplicas; pago en T rechazado | EXPIRADA, asignación liberada, ningún aprobado; evento único |
| AT-X02 | [10,12) y [12,14), mismo cuarto | ambas válidas si demás reglas; [11,13) no |
| AT-X03 | tarifa o texto/política aceptada cambia; revalidar token (CR-02 si aprobada) | sin reserva con importe/condición distinta sin nueva aceptación |
| AT-X04 | dos ingresos, una reserva; huésped previo prolonga estancia | una estancia abierta y marca original, no doble ocupación |
| AT-X05 | reserva vs incidente crítico simultáneo | según orden confirmado: bloqueo primero rechaza; reserva primero afectada, no cancelada silenciosamente |
| AT-X06 | inyectar falla antes de crear tarea en checkout | rollback de estancia, ocupación, asignación, tarea, audit/outbox/K; reintento crea 1 |
| AT-X07 | pago vs cancelación | consistente, máximo 1 reversión, CANCELADA sin asignación activa |
| AT-X08 | Redis antiguo/caído | ninguna confirmación depende de caché; lectura pública DB fallback |
| AT-X09 | expiry job dos réplicas, sin usuario | una transición/evento, asignación liberada |
| AT-X10 | salida anticipada | libera noches futuras, importe histórico no cambia; sucia bloquea ingreso |
| AT-X11 | cancelación tardía/no-show | cliente fuera de política rechazado; personal autorizado, motivo y reversión única |
| AT-X12 | falla media al publicar en dos réplicas | portada vigente accesible, sin DB apuntando archivo ausente |

Además de AT-RF-xxx: verificar H-01 alta inicial según política aprobada; H-02 llegada hoy vs futura sucia; H-04 cierre inmediato mismo día, varios bloqueos, corte medianoche e historial; H-05 relay cae tras consumo antes de ack, recuperación de lease, destinatario no autorizado, revocar sesión en segunda réplica; H-06 ocupación 25%, N/D, ingreso neto negativo por reversión en periodo distinto; UI-H01 candidato activo/role/propiedad y revalidación al asignar; UI-H06 texto cambiado aun con mismo importe. Añadir caso para cada CR aprobada y enlazar a AT fuente.

### 3.1. Matriz de permisos de prueba
Para cada EP protegido del catálogo, crear positivo del rol permitido y negativo por 401 sin sesión, 403 rol inválido, 404 ID ajeno cuando aplica; usuario inactivo o revocado rechazado. Para mutaciones sin CSRF, token ajeno o inválido, verificar rechazo sin escritura. Repetir login/logout y desactivación con dos instancias. POST registro con `role=ADMIN` rechazado. No desactivar último ADMIN. Trabajador en curso no desactivable ni reasignable arbitrariamente; reasignar pendientes antes de desactivar. Limpieza no obtiene contacto de huésped. Usar EP original, CR nuevos solo si aprobados. Guardar status+code+ausencia de mutación, no solo número HTTP.

## 4. E2E mínimo y pruebas UX

| ID E2E | Paso inicial y flujo | Aceptación verificable |
|---|---|---|
| E2E-01 | visitante consulta portal, registro/login/logout, personal login | cliente vuelve a portal, personal a panel correcto, sesión revocada, selección preservada |
| E2E-02 | cliente busca [10,12), selecciona, acepta quote, reserva, pago simulado | PENDIENTE→CONFIRMADA, código único, importe desde API, recarga y reintento no duplican |
| E2E-03 | cliente consulta y cancela antes de política | CANCELADA y fechas libres, si pagada reversión simulada única, otro dueño denegado |
| E2E-04 | recepción check-in/out; asigna limpieza; HOUSEKEEPING inicia/finaliza y registra incidencia | no ingreso sucia/ocupada, una tarea tras salida, permisos, estado limpieza independiente de operatividad |
| E2E-05 | ADMIN cambia título/portada y servicio | visitantes ven versión nueva tras invalidación; archivo válido en ambas réplicas; conservar anterior ante fallo |
| E2E-06 | probar URLs y API de otro rol/propietario/asignado, logout cruzado | 401/403/404, sin dato privado ni mutación, UI muestra error claro |

UX-T01–12 de F08 se mantienen (ver [UI-07](ui/07-validacion-y-pendientes.md)). Añadir prueba de viewport, scroll local de tabla, diálogo foco/escape y retorno, teclado y texto de estados, zoom/reduced motion/fallback sólido, contraste efectivo del glass, tiempos y mensajes ProblemDetails; no anunciar cada segundo del contador. No pedir tarjetas ni recolectar datos reales. Guardar una captura por flujo y tamaño relevante, no capturas de maquetas como prueba.

## 5. Comandos previstos (solo después de generar el proyecto)

Confirmar nombres y versiones reales en README tras T01. Estos son ejemplos de ejecución futura, no ejecutados ahora:

```powershell
dotnet test backend/HospedajeVargas.sln -c Release --logger trx
# Cobertura: configurar collector compatible y reportar solo dominio crítico.
dotnet test backend/tests/UnitTests/ -c Release --collect "XPlat Code Coverage"
# desde frontend/ una vez que exista package-lock.json:
npm ci
npm run build
# desde la carpeta de pruebas E2E, tras crear config/lockfile:
npx playwright test
# k6 solo en entorno test autorizado y con scripts aprobados:
k6 run tests/k6/search-mixed.js
```

No lanzar `npm ci` sobre el ZIP documental ni ejecutar k6 si falta script, base URL o permiso. Si no hay browser instalado, registrar dependencia y pedir autorización de instalación. CI debe hacer explícito qué suite se ejecuta; no usar `continue-on-error` para pruebas bloqueantes. Guardar reportes TRX, cobertura, Playwright y logs limpios. 

## 6. Registro y criterio de salida

Por cada prueba: ID, RF/RN/RNF/CU/HU, archivo/test name, commit, fecha/hora, entorno, versión y dataset, comando, esperado, observado, estado PASS/FAIL/NO EJECUTADA/BLOQUEADA, evidencia relativa, limitación y acción. Guardar en `docs/evidencias/` cuando exista. Plantilla en [evidencias](sdd/05-plantillas-evidencia.md). Al cierre revisar cero invariantes violadas, 38/38 RF P0 ejecutados con AT, todos críticos aprobados, 15 RNF medidos o incumplimiento documentado, E2E mínimo, 16 criterios con evidencia. P1 diferido se registra como tal. Si falla, no liberar versión como aprobada; corregir o declarar entrega parcial y pedir decisión. No registrar prueba documental como prueba software. 
