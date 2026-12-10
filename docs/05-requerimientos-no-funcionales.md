# FASE 03C — Requerimientos no funcionales medibles

**Proyecto:** Hospedaje Vargas (HV-2026)  
**Curso:** Arquitectura de Software  
**Fecha:** 9 de diciembre de 2026  
**Versión:** 1.0 — propuesta para aprobación; sin implementación ni resultados de pruebas.
**Ruta:** `docs/05-requerimientos-no-funcionales.md`

Antecedentes: [Fase 01](01-analisis-del-problema.md), [Fase 02](02-alcance-y-objetivos.md).
Paquete Fase 03: [actores y flujos](03-actores-y-flujos.md) · [RF y trazabilidad](04-requerimientos-funcionales.md) · [RNF](05-requerimientos-no-funcionales.md) · [reglas y decisiones](06-reglas-de-negocio.md).

## 0. Alcance y método de medición

Estos 15 RNF concretan atributos de calidad del MVP y los objetivos OE05/OE06, CA-06–10, RST-03/06/08/09/10 de Fase 02. Todos son P0 como criterios técnicos académicos. Las metas son propuestas para aprobación, no resultados ni garantías de capacidad. Si una meta no se alcanza, conservar el resultado y justificar ajustes; no cambiar umbrales retroactivamente para simular éxito. Cada prueba registra fecha, commit, entorno, hardware, versiones, dataset, configuración, duración, resultado y limitaciones. Los estados iniciales de todas las verificaciones son PENDIENTE. Ver RN-001–020 y matriz RF del archivo 04.

**Entorno de referencia propuesto:** datos sintéticos deterministas, zona America/Lima para estancia; reloj UTC controlado para pruebas temporales. Dataset funcional mínimo: 25 habitaciones físicas de cinco tipos, al menos 4 usuarios de personal y 10 clientes ficticios; no son cifras de Hospedaje Vargas. Dataset de rendimiento separado: 25 habitaciones y 20 000 reservas históricas coherentes (sin superposición activa, generadas a lo largo de varios años) y datos actuales suficientes para búsquedas. Para carga, disponer de usuarios de prueba adicionales solo si el escenario lo necesita. Registrar cantidades reales y semilla. Usar entorno aislado autorizado; no atacar servicios de terceros ni generar reservas en producción real. Comparar configuraciones con mismo dataset, hardware, versión, parámetros y distribución de solicitudes. Ejecutar k6 desde otro equipo si es posible; documentar si comparte recursos con servidor.

**Métricas:** p95 es el valor bajo el cual cae el 95 % de duraciones observadas; VU = usuarios virtuales, no personas únicas ni solicitudes/segundo. Los conflictos esperados deben etiquetarse y verificarse según el caso; no contar como éxito un error no previsto. Comparar métricas con su mismo denominador. No hacer afirmaciones de disponibilidad anual ni de incremento de ingresos.

## 1. Requerimientos no funcionales medibles

### RNF-01 — Seguridad de autenticación y autorización (P0)

- **Requisito:** ASP.NET Core Identity y autorización por rol y recurso en backend. Propuesta para LLD: sesión de mismo origen con cookie HttpOnly, Secure bajo HTTPS y SameSite=Lax; protección CSRF en mutaciones, claves de protección compartidas por réplicas, revocación persistente de sesión (logout/desactivación) y limitación de intentos de login. No usar tokens sensibles en localStorage. La estrategia concreta de sesión debe aprobarse en LLD sin debilitar estas condiciones.
- **Métrica/umbral:** 0 accesos indebidos aceptados de la batería de permisos; 100 % de mutaciones protegidas prueban 401 anónimo y denegación de rol ajeno; probar todos los accesos por propietario/asignado. Probar logout y desactivación en ambas réplicas. Probar rechazo de petición sin protección CSRF válida si se usan cookies. Propuesta: 5 intentos fallidos por cuenta en 15 minutos activan bloqueo temporal de 15 minutos; limitar además abuso por origen sin revelar existencia de cuentas. Contraseña propuesta: mínimo 12 y máximo 128 caracteres, permitir frases; aplicar hash mediante Identity, nunca texto plano.
- **Verificación AT-NF-01:** xUnit/Testcontainers/Playwright, revisar cabeceras cookie, casos positivos y negativos de matriz de roles de archivo 03; no exponer contraseñas demo públicas en repositorio ni usar cuentas de ejemplo en eventual producción.
- **Trazabilidad:** OE05; CA-06; RN-001,002,011,020; criterios 5,6,7.

### RNF-02 — Privacidad y protección de información (P0)

- **Requisito:** minimizar datos personales, aplicar HTTPS al acceso público, secretos por variables/secret manager, no exponer PostgreSQL ni Redis; el pago simulado no recolecta tarjeta, CVV ni credenciales bancarias. Imágenes limitadas a formatos raster permitidos, máximo 5 MiB por archivo, nombres generados y validación del contenido real; evitar SVG/HTML ejecutable y traversal.
- **Métrica/umbral:** 0 secretos o datos personales reales detectados en archivos versionados, seeds, logs y reportes compartidos; 0 campos privados en respuestas anónimas o de limpieza fuera de su tarea; 100 % de casos de archivo inválido/oversize rechazados. Solo puertos públicos necesarios (HTTPS/HTTP redirección y SSH administrativo restringido); no acceso público a puertos de DB/Redis.
- **Verificación AT-NF-02:** inspección de repositorio e historial de publicación, respuestas de API, logs, escaneo autorizado de exposición, pruebas de carga de archivos y permisos; verificar que no haya datos de huéspedes en notificaciones de limpieza.
- **Trazabilidad:** OE05; CA-06,10; RN-008,011,019,020; criterios 5,6,10,14.

### RNF-03 — Consistencia transaccional y concurrencia (P0)

- **Requisito:** PostgreSQL es autoridad de reservas, pagos, ocupación y tareas; rangos [entrada,salida), exclusión de asignaciones activas, bloqueos/orden de transacción para carreras de pago, mantenimiento y check-in/out. Coordinar operaciones entre módulos de forma atómica o con mecanismo persistente explícitamente aprobado que preserve invariantes; para el MVP se propone transacción única local para confirmación y check-out.
- **Métrica/umbral:** 0 pares de reservas activas solapadas para misma habitación; 0 doble ocupación; máximo 1 pago aprobado y 1 reversión simulada por reserva; exactamente 1 tarea por check-out; 0 ingresos indebidos. Repetir al menos 10 rondas con 2 solicitudes concurrentes y una ronda con 20 solicitudes sobre la misma habitación/noches; ejecutar contra dos réplicas y confirmar mediante consultas de BD. Expiración persistente verificable sin Redis.
- **Verificación AT-NF-03:** AT-RF-017,019,020,022–024,028 y AT-X01–07,09–11, inyección de fallo en transacción; contar filas e invariantes, no solo códigos HTTP.
- **Trazabilidad:** OE01,03,05; CA-02–04; RN-003–009,012–016; criterios 3,5,9,13.

### RNF-04 — Rendimiento de búsqueda (P0)

- **Requisito:** consultas por fechas/capacidad y precio con paginación (20 resultados por defecto, máximo 50 por página como propuesta); evitar N+1 y respuestas innecesarias.
- **Métrica/umbral:** p95 de duración HTTP de solicitudes de búsqueda válidas (etiqueta `search`) menor de 2 000 ms, en la meseta de 100 VU del escenario RNF-05; registrar p50, p95, p99 y throughput. Medir desde cliente k6, incluida red y API; no mezclar con páginas estáticas o conflictos de reserva.
- **Verificación AT-NF-04:** k6 con dataset y fechas reproducibles, salida JSON/resumen y configuración versionados; si el entorno no sostiene 100 VU, reportar capacidad medida y objetivo incumplido, ejecutar escalones menores con misma metodología.
- **Trazabilidad:** OE01,06; CA-09; RF-016,027; criterios 8,9,13.

### RNF-05 — Carga y estabilidad bajo demanda (P0)

- **Requisito:** aplicar escenario de 15 minutos propuesto, 0→10 VU (2 min), 10→25 (2 min), 25→50 (2 min), 50→100 (2 min), mantener 100 (4 min), descenso a 0 (3 min). Mezcla inicial: 70 % búsqueda/cotización, 20 % contenido/catálogo, 10 % consulta autorizada de reservas propias; usar cuentas sintéticas y pausas de 1–3 s, registrar distribución real. Ejecutar aparte escenario de escritura/concurrencia AT-NF-03 para no alterar el dataset comparativo de lectura.
- **Métrica/umbral:** errores inesperados <1 % de solicitudes del escenario, sin reinicios no planificados ni corrupción; reportar RPS, VU, p95, CPU, RAM y conexiones DB. HTTP 409 esperado solo se excluye si se etiqueta y comprueba como conflicto válido en escenario de concurrencia; 5xx, timeout o respuestas incorrectas cuentan como errores. La prueba de escritura verifica además cero superposiciones. 100 VU es objetivo de prueba, no capacidad comercial.
- **Verificación AT-NF-05:** k6 smoke de 1 VU antes de carga, escalones/meseta y resumen exportado; repetir comparación con mismos parámetros. Si es posible, tres repeticiones por configuración; si no, declarar número y limitación.
- **Trazabilidad:** OE06; CA-09,10; criterios 8,9,13.

### RNF-06 — Escalabilidad horizontal del backend (P0)

- **Requisito:** una unidad desplegable ASP.NET Core con siete módulos y dos réplicas idénticas detrás de Nginx; sin depender de memoria local para sesiones, bloqueos, expiración, imágenes ni estado de negocio. Usar claves de sesión compartidas y migración única controlada; health checks.
- **Métrica/umbral:** dos instancias saludables; verificar distribución de al menos 20 solicitudes independientes entre ambas (identificadores diagnósticos sin secretos). Sesión y reserva consultables por ambas; detención controlada de una instancia no pierde datos confirmados y la otra atiende tras detección de fallo. Comparar 1 vs 2 réplicas a carga idéntica, informar throughput y p95; no exigir ganancia si el VPS es cuello de botella. Límite propuesto para recuperación de enrutamiento: 30 s bajo prueba controlada; no equivale a alta disponibilidad.
- **Verificación AT-NF-06:** Docker/Nginx, pruebas alternando instancias, logs/health, interrupción en entorno autorizado, k6 con recursos documentados. Validar expiración y media compartida.
- **Trazabilidad:** OE05,06; CA-02,08–10; criterios 3,8,13.

### RNF-07 — Escalabilidad y optimización PostgreSQL (P0)

- **Requisito:** una base con esquemas por módulo, migraciones versionadas, exclusión GiST y B-tree/compuestos según consultas; pool de conexiones Npgsql con límite explícito por réplica, paginación, evitar consultas repetitivas. Definir presupuesto de conexiones en LLD según `max_connections` y reserva administrativa; no instalar PgBouncer sin necesidad medida.
- **Métrica/umbral:** 3 consultas críticas (disponibilidad, reservas por usuario/fecha, reportes por periodo) evaluadas antes/después de índices adicionales con EXPLAIN (ANALYZE, BUFFERS) en entorno de prueba. Registrar tiempo, filas, buffers, plan y tamaño del dataset; meta propuesta: al menos una consulta mejora en tiempo mediano o buffers sin regresión >20 % en las demás bajo condiciones comparables, o documentar por qué no se alcanza. Mantener invariantes y conexiones dentro del presupuesto acordado; no quitar restricciones de integridad para crear baseline.
- **Verificación AT-NF-07:** scripts y planes versionados, mínimo 5 ejecuciones por consulta/configuración después de calentamiento, mediana y notas. Mostrar migraciones y datos sintéticos. Particionamiento/réplicas de lectura se documentan como futuro, no como implementado.
- **Trazabilidad:** OE05,06; CA-02,09,10; criterios 3,9,13,14.

### RNF-08 — Escalabilidad y carga del frontend (P0)

- **Requisito:** React/Vite con build de producción, lazy loading por rutas de personal, imágenes optimizadas, recursos estáticos versionados y CDN; no cachear respuestas privadas ni escrituras en CDN.
- **Métrica/umbral:** build inicial de portal JavaScript ≤350 KiB gzip (objetivo), al menos 3 chunks de paneles cargados por ruta sin descargar todos al inicio; imágenes de portada ≤600 KiB y miniaturas ≤200 KiB en recursos optimizados (límite de subida RNF-02 diferente). LCP objetivo ≤2,5 s en mediana de 3 mediciones Lighthouse móvil simulado en build de producción con perfil registrado. Verificar un recurso estático público cacheable servido por CDN tras calentamiento, y no caché de respuesta privada.
- **Verificación AT-NF-08:** informe de build, Network/devtools/Lighthouse, cabeceras reales CDN y prueba de recursos privados. Si no hay infraestructura, CDN queda pendiente aunque build sea correcto.
- **Trazabilidad:** OE04,06; CA-01,05,09,10; criterios 7,8,10.

### RNF-09 — Usabilidad y accesibilidad básica (P0)

- **Requisito:** portal compartido visitante/cliente; paneles por rol; granate/blanco, glassmorfismo selectivo solo en barras superiores, modales y paneles flotantes; tablas/formularios opacos y legibles. Estados incluyen texto, no solo color; etiquetas, foco visible y mensajes claros.
- **Métrica/umbral:** probar 360, 768 y 1440 px de ancho en flujos principales sin scroll horizontal de página (tablas pueden tener contenedor desplazable); completar búsqueda/reserva y tareas de limpieza con teclado; contraste mínimo 4,5:1 para texto normal y 3:1 para texto grande; 0 violaciones críticas detectadas por análisis automatizado en vistas críticas, más revisión manual de foco y etiquetas. No declarar certificación integral WCAG.
- **Verificación AT-NF-09:** Playwright/inspección responsive, capturas por ancho, comprobación de contraste y teclado. Registrar resultados y defectos.
- **Trazabilidad:** OE03,04; CA-01,04,05,06; criterios 6,7.

### RNF-10 — Caché distribuida e invalidación (P0)

- **Requisito:** Redis Cache-Aside para contenido público, servicios, catálogo/descripciones y galería, con TTL inicial 10/15/5/15 minutos respectivamente. No cachear disponibilidad final ni precio acordado de reserva; búsqueda valida PostgreSQL; no guardar sesiones privadas o permisos en caché pública. Reportes de MVP se consultan desde BD (caché de reportes P1 si se especifica). Invalidar después de commit, con mecanismo para reintento o expiración si falla; CDN solo estáticos con nombres versionados.
- **Métrica/umbral:** demostrar miss inicial y hit repetido para al menos 2 claves públicas; 100 % de casos de cambio normal reflejan nueva versión en siguiente lectura verificada tras invalidación; en fallo de invalidación, obsolescencia acotada por TTL y fallback/alerta documentada. 0 reservas confirmadas por datos antiguos de Redis. Con Redis indisponible, API de lectura usa PostgreSQL sin cambiar reservas. Medir tasa hit = hits/(hits+misses) y p95 con/sin caché, sin prometer mejora.
- **Verificación AT-NF-10:** Testcontainers/Redis, métricas de hit/miss, actualización en dos réplicas, AT-X08 y fallo inducido; comparar escenario público equivalente.
- **Trazabilidad:** OE06; CA-05,09; RF-009,010,036–040; criterios 8,11,13.

### RNF-11 — Mantenibilidad y límites modulares (P0)

- **Requisito:** monolito modular, siete módulos exactos, Clean Architecture simplificada, contratos explícitos, esquemas propios, sin acceso a entidades internas ajenas ni referencias circulares entre módulos. API REST documentada OpenAPI. Usar una fuente de verdad para migraciones y RF/RN.
- **Métrica/umbral:** 7/7 módulos definidos con responsabilidad/contrato y límites verificables; 0 dependencias prohibidas detectadas por pruebas NetArchTest o análisis equivalente, y 0 ciclos de referencias de proyectos. 100 % de endpoints del MVP documentados con roles y errores; HLD/LLD/ADR y spec/plan/tasks enlazan IDs aplicables.
- **Verificación AT-NF-11:** compilación, pruebas de arquitectura, revisión de dependencias/contratos, comparación OpenAPI con endpoints, revisión de ADR y trazabilidad. No confundir carpetas con límites efectivos.
- **Trazabilidad:** OE05,06; CA-08; criterios 2,3,4,14.

### RNF-12 — Testabilidad y regresión (P0)

- **Requisito:** xUnit para reglas, Testcontainers para PostgreSQL/Redis, Playwright para navegador y pruebas de arquitectura; CI ejecuta suites críticas. Mapear AT-RF y AT-X a casos reales, diferir P1 explícitamente.
- **Métrica/umbral:** 100 % de RF P0 con al menos un caso de aceptación trazado y ejecutado antes de marcar completo; 100 % de pruebas críticas previstas aprobadas (incluidas negativas); cobertura de líneas objetivo ≥80 % en lógica de dominio de Reservations/Billing/limpieza (excluir código generado, registrar alcance). E2E mínimo 6 flujos: login, reserva/pago, cancelación, ingreso/salida/limpieza, edición web, denegación por rol/propiedad. No sustituir DB real por solo mocks para concurrencia.
- **Verificación AT-NF-12:** reportes de ejecución y cobertura, evidencia Playwright, logs CI. Fallidas y no ejecutadas se registran separadas; no declarar aprobación sin evidencia.
- **Trazabilidad:** OE05,06; CA-08,10; criterios 4,5,6,12,15.

### RNF-13 — Recuperabilidad y persistencia (P0)

- **Requisito:** respaldos PostgreSQL y archivos publicados persistentes, procedimiento de restauración en entorno aislado; documentar RPO/RTO iniciales. No publicar backups reales en GitHub. Propuesta: copia diaria y antes de migración, acceso restringido y almacenamiento separado del volumen de datos.
- **Métrica/umbral:** objetivo RPO ≤24 h y RTO ≤60 min para dataset MVP; realizar al menos una restauración cronometrada de copia de BD e imágenes a entorno nuevo, verificar conteos y 3 operaciones de lectura/flujo. Reiniciar contenedores sin pérdida de datos persistidos. Si falla, informar incumplimiento; no prometer recuperación ante todos los incidentes.
- **Verificación AT-NF-13:** logs de backup/restore, fecha/edad copia, tiempo restauración, integridad, captura de imágenes y consultas. Registrar límites de un VPS.
- **Trazabilidad:** OE05,06; CA-08,10; RN-019,020; criterios 9,14,15.

### RNF-14 — Reproducibilidad, CI/CD y despliegue (P0)

- **Requisito:** GitHub con código, migraciones y seeds ficticios, Docker Compose, Nginx, GitHub Actions; CI compila, ejecuta pruebas y bloquea despliegue si fallan; CD autorizado construye versión identificable, ejecuta migración una vez, despliega y verifica salud. DNS/subdominio, HTTPS y CDN reales en Cloudflare cuando exista infraestructura. Secretos fuera del repositorio.
- **Métrica/umbral:** al menos 1 instalación limpia reproducible desde README y .env.example sin secretos, 1 ejecución CI exitosa y 1 prueba controlada de bloqueo ante fallo, 1 despliegue automatizado verificable con commit/versión y smoke test. URL real responde HTTPS con certificado válido, DNS resuelve a configuración autorizada y evidencia CDN en estáticos. Documentar rollback compatible con migración y red privada. Si falta VPS/dominio/permiso, estado pendiente de criterio, no sustituir por captura ficticia.
- **Verificación AT-NF-14:** logs de GitHub Actions, docker ps/health, pruebas HTTPS y DNS, cabeceras CDN, clon limpio, registro de versión y procedimiento de reversión. No desplegar sin autorización.
- **Trazabilidad:** OE06; CA-08,10; criterios 4,8,10,12,14,15.

### RNF-15 — Observabilidad, errores y trazabilidad (P0)

- **Requisito:** logs estructurados y correlación, health checks, auditoría crítica persistente, mensajes API consistentes (ProblemDetails o equivalente), sin stack traces ni PII en respuestas públicas; monitorear CPU/RAM/conexiones y excepciones durante carga.
- **Métrica/umbral:** 100 % de casos de muestra de mutaciones críticas (reserva, pago, cancelación, check-in/out, cambio de rol/tarifa, limpieza, incidencia y contenido) tienen auditoría con actor, acción, recurso, hora UTC, resultado y correlación; 100 % de errores de prueba 400/401/403/409/500 tienen formato documentado y sin secretos; endpoints de salud distinguen indisponibilidad de DB sin publicar información interna. Capturar métricas durante todos los experimentos k6.
- **Verificación AT-NF-15:** pruebas negativas, revisión de logs/auditoría, health checks con fallo controlado, exportación de métricas y revisión de datos sensibles. No registrar contraseñas, cookies, tarjetas ni cuerpos íntegros sensibles.
- **Trazabilidad:** OE05,06; CA-06–10; RF-035; criterios 5,8,9,12,13,15.

## 2. Experimentos de rendimiento y evidencias (plan, no resultados)

| Experimento | Backend | Redis | Índices adicionales | Propósito |
|---|---:|---|---|---|
| A | 1 | Deshabilitado | Baseline, conserva restricciones de integridad | Referencia |
| B | 1 | Deshabilitado | Optimizados | Aislar efecto de índices |
| C | 1 | Habilitado | Optimizados | Aislar efecto de caché en lectura pública |
| D | 2 | Habilitado | Optimizados | Aislar efecto de réplicas con mismo entorno |

Ejecutar la mezcla RNF-05 con el mismo dataset y semilla por experimento, mismo calentamiento y condiciones, registrar número de repeticiones. La búsqueda siempre consulta PostgreSQL, por lo que Redis puede afectar más al catálogo/contenido que al p95 de búsqueda. Medir hit/miss de consultas cacheables y no mezclar efecto CDN con Redis: para comparación de backend usar origen autorizado o desactivar caché CDN en ese ensayo; probar CDN por separado. Medir frontend con build y navegador, no con k6 HTTP como sustituto de experiencia visual. Reportar resultados por endpoint y globales. Las pruebas de concurrencia son independientes de la prueba de lectura. Si el VPS comparte recursos con carga, reconocer el sesgo.

## 3. Formato de evidencia sugerido

| Campo | Contenido |
|---|---|
| ID de prueba | AT-NF-xx o AT-RF-xxx / AT-Xxx |
| Commit/configuración | Hash, versión, variables no secretas, réplicas, caché, índices |
| Entorno/dataset | CPU/RAM, versión, volumen, semilla, fechas, infraestructura y red |
| Procedimiento | Comando o pasos reproducibles, duración, repeticiones |
| Resultado observado | Valor real, salida de herramienta o archivo, estado aprobado/fallido/no ejecutado |
| Limitación y acción | Defecto, causa pendiente, mejora o ajuste autorizado |

Guardar posteriormente en `docs/evidencias/` y `tests/k6/`; no inventar archivos de resultados. Los 15 RNF se vinculan a la rúbrica en el archivo 04. Las herramientas elegidas son las de Fase 02; comprobar compatibilidad en Fase 00/plan técnico. No se ha realizado ninguna prueba en esta fase.
