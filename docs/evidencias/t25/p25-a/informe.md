# P25-A — Caché del catálogo y verificaciones locales

Estado: PARCIAL. Base `e01dd7d513491f1ce7d0d99089167f4d756c224e`; cambios anteriores conservados. La excepción T24→T25 previamente autorizada no cambia los requisitos ni autoriza T26. Sin despliegue ni uso de la base persistente.

## Implementación

Las lecturas públicas de listado y detalle usan caché opcional cache-aside, con TTL de 300 s y clave `hv:<entorno>:catalog:<versión Rooms>:<versión Billing>:<hash filtro>`. Ambas versiones se leen en PostgreSQL. El DTO contiene únicamente datos públicos e importe indicativo; disponibilidad, cotización, reserva, pagos, sesión y permisos no se guardan. El catálogo consulta un snapshot REPEATABLE READ; si cambia una versión durante la lectura no se repuebla la clave. Si el commit ocurre posteriormente, la nueva versión nunca consulta la clave vieja. El relay procesa invalidaciones Rooms/Billing después del commit; índices Redis por versión permiten borrar claves conocidas sin KEYS global y TTL elimina remanentes de carreras. Fallo Redis lleva a PostgreSQL y registra aviso. Los índices se guardan atómicamente con el valor usando Lua. No se modificó la caché Website preexistente.

## Pruebas y límites

`dotnet test backend/tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore --filter FullyQualifiedName~T25_public_website_uses_versioned_redis_and_falls_back_to_postgres -m:1`: PostgreSQL 18.1 y Redis 8.2.3 efímeros, HTTPS y `hv_runtime`; sin réplica adicional. `catalog-consistencia-final.txt`, `medicion-test.txt` y `recuperacion-catalogo.txt` muestran 1/1: misses/hits, TTL configurado 300/600/900 s, expiración efectiva inducida con EXPIRE de un segundo aplicada solo a claves de prueba, cambios administrativos reales de tipo, tarifa, fotografía y publicación, borrado postcommit, rollback de publicación sin incremento ni evento, caída y recuperación de Redis. Una lectura real se bloqueó en PostgreSQL mientras se confirmaba una tarifa nueva: devolvió snapshot anterior y la siguiente consulta, el precio nuevo. La prueba no acredita confirmaciones de reservas ni todos los filtros/variantes de error. La primera carrera falló por la contraseña omitida al reutilizar una conexión ya abierta; se corrigió el arnés y pasó (`catalog-race-test.txt`, `catalog-race-retry.txt`).

API build aprobado (`build.txt`); arquitectura recompilada 10/10 (`arquitectura-compilada.txt`). Build frontend `npm run build -- --outDir .p25a-build --emptyOutDir false` aprobado (`frontend-build.txt`). No se ejecutó la regresión T24. No se descartaron artefactos o cambios previos.

## Medición de catálogo

`latencias-4a7afcb0cf7d4e578e2c864eb80a8e13.json`: una habitación sintética publicada, HTTPS local, un host, mismo PostgreSQL y equipo, seis rondas con secuencia activado/desactivado/desactivado/activado/activado/desactivado; cinco calentamientos y 50 solicitudes secuenciales por ronda. Las seis rondas se conservan. Por ronda, Redis p50/p95 ms: 5,99/20,96; 3,55/5,66; 3,70/5,05. Sin Redis: 18,27/57,06; 15,86/76,32; 11,04/14,83. Agregado: 150 solicitudes por configuración, p50/p95 4,24/15,08 ms y 14,74/54,42 ms respectivamente. Redis: 150 hits y 0 misses en muestras calientes; misses iniciales verificados por separado. Es una muestra local pequeña y secuencial, no carga k6 ni garantía de mejora en producción.

## Frontend

Chrome headless local cargó cuatro JS iniciales en un servidor de prueba; este registró cuerpos gzip de 83.251 + 1.512 + 552 + 796 = 86.111 bytes, menos de 350 KiB. La API respondió 503 simulada; `frontend-red-servidor.json` conserva también el tamaño informado por CDP, que difiere del tamaño comprimido registrado por el servidor. La medición no acredita gzip del servidor final. Los paneles ADMIN, recepción y limpieza tienen chunks dinámicos separados; fuentes identifican lazy loading. El build genera nombres de assets con hash. Portada WebP de referencia: 303.562 bytes; miniaturas de referencia: 106.964–162.538 bytes (`frontend-medidas.json`). La carga diferida está presente en RoomCard y Availability; no se verificaron todas las imágenes administradas por API. No se modificaron los rediseños.

Lighthouse y LCP: NO EJECUTADOS; el paquete y ejecutable Lighthouse no están instalados localmente. No se instaló ni descargó herramienta. La verificación de CDN real queda para T29.

## Aceptación y pendientes

AT-NF-08 PARCIAL: faltan Lighthouse móvil tres veces, mediana LCP, validación completa de imágenes y CDN T29. AT-NF-10 PARCIAL: faltan AT-X08 completo, confirmaciones con caché antigua, fallo de invalidación y variante de dos réplicas T26. AT-X08 PENDIENTE: no se ejecutó reserva solapada con caché antigua y caída simultánea; no se infiere de la carrera de tarifas. RF-037 tiene prueba de invalidación Website local previa y repetida; E2E-05 con Redis sigue pendiente de verificación de navegador. T25 y T24 continúan PARCIALES. T26 depende de T25 y requiere autorización propia; iniciarla antes exigiría excepción explícita T25→T26. T29 no fue iniciado.
