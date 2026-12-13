# T25 — avance local parcial

Fecha: 13/12/2026. Base: `3a59ac304db2e179236475d16843864916cbc34a`, árbol con cambios previos conservados. El responsable autorizó la excepción limitada a la dependencia T24→T25. T24 y AT-NF-01/11 permanecen parciales; 62 cotejos OpenAPI se reprogramaron a T27. La demo persistente no se utilizó.

## Implementación y alcance

El lector público de Website consulta las versiones de PostgreSQL antes de Redis y usa claves `hv:<entorno>:website:<versión>` y `hv:<entorno>:services:<versión>`, con TTL de 600 y 900 segundos. Una lectura que atraviesa una actualización no escribe bajo la versión nueva. Los eventos Website del outbox invalidan claves anteriores después del commit; se preservan eventos de otros productores. Si Redis falla, la lectura procede desde PostgreSQL. La conexión opcional se configura mediante `ConnectionStrings__Redis`; sin ella se consulta PostgreSQL directamente. StackExchange.Redis ya estaba en la caché local de paquetes y la restauración no requirió descarga.

La caché del catálogo de habitaciones y su invalidación no están implementadas. No se acredita el alcance completo de AT-NF-08, AT-NF-10 ni AT-X08. La cobertura de datos privados comprobada se limita al contenido sintético de las claves de Website, no es una auditoría global.

## Verificaciones

- Integración `T25_public_website_uses_versioned_redis_and_falls_back_to_postgres`: 1/1, compilación incluida, HTTPS, PostgreSQL 18.1 y Redis 8.2.3 efímeros y `hv_runtime`. Comprueba misses iniciales y hits, rangos de TTL, cambios administrativos reales, invalidación por outbox, rollback provocado sin evento ni invalidación, fallback y recuperación. La escritura tardía de una versión obsoleta se simuló; no sustituye una prueba concurrente. No se esperó la expiración efectiva. Resultado: `website-redis-rollback-final.txt`.
- `Transaction_leases_retries_deduplication_and_versions_survive_failures`: 1/1 (`outbox.txt`). Arquitectura: 10/10 (`arquitectura.txt`). Compilación de API y `npm run typecheck`: aprobados; build Vite aprobado (`frontend-typecheck.txt` y `frontend-medidas.json`). No se ejecutó regresión general.
- Los primeros ensayos registran una configuración de cliente de prueba sin permiso INFO y un reinicio de Redis que quedó esperando; se corrigieron en el arnés. Los logs anteriores se conservan y la verificación final pasó.

## Medición exploratoria

`website-latencias-8c9b791475a14b808ec5fc46627dec33.json`: HTTPS local secuencial sobre los mismos datos sintéticos, tres calentamientos y 20 muestras por configuración. Redis p50/p95 9,0689/15,1906 ms; sin caché 24,2223/85,5358 ms. Hubo 46 hits y 0 misses en la ventana caliente, incluidos los calentamientos (dos lecturas por petición). Otra ejecución registró 10,5944/31,4349 ms con caché y 9,6419/11,6019 ms sin ella; la variación y muestra pequeña impiden afirmar una mejora estable o cumplimiento de rendimiento. No es prueba de carga.

El build conserva la división previa de paneles. El JavaScript principal mide 83.109 bytes gzip local; ADMIN 9.059, recepción 9.097 y limpieza 4.818. La portada WebP de referencia pesa 303.562 bytes y las fotos de habitaciones de referencia entre 106.964 y 162.538 bytes. Son tamaños de archivos, no transferencias reales, y no cubren imágenes administradas por API. Lighthouse y LCP no se midieron: la herramienta no estaba disponible localmente y no se instalaron herramientas por red.

## Pendientes

Implementar y probar catálogo, invalidaciones aplicables, expiración efectiva y carreras reales; medir rendimiento con metodología suficiente y Lighthouse, CDN y experiencia real. RF-037/E2E-05/AT-X08 no se declaran completos por este avance. Dos réplicas corresponden a T26; seguridad restante y revisión visual siguen pendientes. No hubo despliegue ni publicación. Los archivos de seguimiento compartidos permanecen sin confirmar para conservar sus cambios previos.
