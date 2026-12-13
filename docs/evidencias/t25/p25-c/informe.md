# P25-C — LCP e invalidación Redis

Estado: PARCIAL. Base `7117bfe63695effbe39cdab9ccc73e5585744c78`; se conservan cambios previos, incluidos rediseños frontend sin confirmar; las mediciones corresponden a ese árbol y no se verificó un checkout limpio. PostgreSQL 18.1 y Redis 8.2.3 efímeros, `hv_runtime`, HTTPS y un único host; sin base de demostración ni despliegue. Se reutilizan las evidencias de AT-X08, RF-037, E2E-05 y métricas Redis de P25-B/P25-A.

## Diagnóstico y cambio focalizado

Lighthouse P25-B identifica `img.hero-backdrop` como LCP. Primera corrida previa: TTFB 457,21 ms; retraso antes de cargar imagen 4.447,51 ms; descarga 369,63 ms; retraso de render 672,28 ms. El CSS `index-C-8lBSm1.css` aparece como bloqueo de render, ahorro estimado 607 ms. La imagen estaba marcada `fetchPriority=high` y no era lazy, pero su URL se conocía después de React y la respuesta Website.

`frontend/index.html` inicia en `/` una consulta pública sin almacenamiento, valida que la URL sea exclusivamente `/media/website/<id>.png` del mismo origen y crea preload de imagen de alta prioridad. No cambia foto ni distribución y conserva la obtención normal de datos, incluso ante error de la consulta temprana. Contrapartida: una consulta adicional al endpoint público en la portada; no se elimina ni sustituye la lectura de React. No se agregaron fuentes, formatos ni transformaciones no justificadas. Si se impone una CSP que prohíba scripts inline, habrá que adaptarla o extraer el script sin relajar la política.

## Lighthouse antes y después

Lighthouse 12.8.2, Chrome headless, móvil 412×823, DPR 1,75, CPU 4× y red simulada RTT 150 ms / 1.638,4 Kbit/s, mismo build de producción salvo cambio y mismos datos, archivo de portada sintético de P25-B, API real, Redis caliente y almacenamiento del navegador reiniciado. Previo: 5.946,625 / 5.951,277 / 5.849,762 ms; mediana **5.946,625 ms**. Posterior: 5.875,440 / 5.789,499 / 5.789,008 ms; mediana **5.789,499 ms**. Las tres corridas finales están en los JSON de esta carpeta. La mediana mejoró 157,126 ms (2,64 %) pero no cumple el objetivo de 2.500 ms; no se modificó perfil ni umbral.

En la segunda corrida posterior (mediana): TTFB 457,25 ms; retraso de carga 340,43 ms; descarga 267,34 ms; retraso de render **4.724,48 ms**. Lighthouse atribuye al CSS bloqueante un ahorro estimado de 607 ms. La imagen empezó antes pero permaneció invisible hasta el render de React; ese retraso de render es el principal problema residual observado, no una causa definitivamente aislada. No se hizo otra ronda de optimización o medición.

Portada de la prueba 339.536 bytes (<600 KiB); miniaturas de referencia 106.964–162.538 bytes (<200 KiB), sin asegurar archivos administrados arbitrarios. Los cuatro JS iniciales suman 85.970 bytes gzip calculados localmente; Lighthouse/CDP sigue mostrando ~264.498 bytes de transferencia de scripts, por lo que no se afirma compresión del servidor de producción. Se conservan chunks de ADMIN/recepción/limpieza (9.060/9.098/4.818 bytes gzip calculados) y assets versionados. CDN real pendiente de T29.

## Fallo de invalidación — VERIFICADO local

`dotnet test backend/tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore --filter FullyQualifiedName~P25C_redis_invalidation_failure_retries_after_commit -m:1`: 1/1 (`invalidacion-reintento.txt`). Se calentó `website:1`, Redis siguió atendiendo GET/SET y se denegaron exclusivamente DEL/UNLINK mediante ACL en el contenedor efímero; se verificó que KeyDelete fallaba. Una edición autenticada confirmó la versión 2 en PostgreSQL. Se observó entrega `PENDING`, intentos ≥1 y `HANDLER_FAILURE`, con la clave anterior aún presente; una nueva lectura devolvió el título actualizado desde la versión 2. Al reponer DEL/UNLINK, outbox reintentó, marcó `DELIVERED` con intentos ≥2 y eliminó la clave antigua. La primera prueba, que denegó solo DEL, no indujo el fallo y se conserva en `invalidacion.txt`. No se detuvo Redis ni se acreditan dos réplicas.

## Validación y estados

Build `npm run build -- --outDir .p25c-build --emptyOutDir false`, `npm run typecheck`, `npm run lint`, prueba de navegador `node frontend/tests/p25c-preload.cjs` y ambas pruebas específicas xUnit: aprobados. La prueba del navegador cubre URL válida, rechazo de URL externa y ausencia de consulta temprana en otra ruta. La medición Lighthouse usa el arnés `P25C_three_lighthouse_measurements`, con la herramienta temporal de P25-B; las tres corridas no son una prueba de aceptación exitosa del LCP. No se repitió la regresión general.

AT-NF-08: PARCIAL, objetivo LCP incumplido y CDN real T29 pendiente. AT-NF-10: criterio local de fallo/reintento acreditado junto a AT-X08 P25-B; aprobación integral pendiente de variantes de dos réplicas T26. T25 y T24 continúan PARCIALES. T26 exige autorización propia y completar T25 o una excepción explícita T25→T26; continúan los pendientes de seguridad/OpenAPI de T24.
