# T26 — Infraestructura local parcial

Fecha: 13/12/2026. Base `1e2bcb44ca5fbad775b5af9cd7d5c2e1a8a90736`. El responsable autorizó T26 local con excepción exclusiva T25→T26. T02 está verificada; G-BASE/G-BD técnicas locales se reutilizan, sin inferir aprobación docente o G-DEP. T24/T25 siguen parciales. El árbol contiene cambios preexistentes sin confirmar, incluidos rediseños frontend y una migración Billing; no se verificó una construcción desde checkout limpio. No hubo despliegue ni acceso a la base persistente.

## Implementación preparada

`docker-compose.t26.yml` define nginx, api-1, api-2, postgres, redis y migrate. Las dos APIs y migrate comparten una referencia de imagen; migrate tiene el modo CLI existente y las APIs esperan su éxito. PostgreSQL y Redis están en red interna sin puertos publicados, Nginx publica HTTPS solo en loopback local, media y keyring tienen volúmenes separados y compartidos, y los archivos de variables y certificados se proporcionan externamente. El entrypoint comprueba las configuraciones esenciales; se preserva el lock consultivo de migración ya existente. No se modificaron los contratos de negocio. Nginx sirve SPA, usa round-robin, limita timeouts, no reintenta upstream automáticamente, habilita gzip, TLS y cabeceras de seguridad, prohíbe health/OpenAPI público, conserva la política de media y marca API no-store; el log indica upstream sin URL/cookies. La resolución tras recrear un upstream no está probada y puede requerir recargar Nginx.

Dockerfiles multietapa preparados para SDK .NET 10.0.405 / runtime 10.0.16 y Node 24.15.0 / Nginx 1.28.0; contextos excluyen secretos y artefactos. Límite nominal de servicios persistentes: PostgreSQL 768 MiB, Redis 128 MiB, dos APIs de 384 MiB y Nginx 128 MiB = 1.792 MiB; migrador temporal 384 MiB adicional. No incluye Docker, SO ni page cache y no es consumo medido. Runtime usa `hv_runtime`; máximo ilustrativo 15 por pool y reserva administrativa, sujeto a medición real. `/health/ready` existente comprueba conexión DB, no todas las migraciones. No se ha probado la rotación de certificados anteriores de Data Protection.

## Verificaciones obtenidas

- `docker compose ... config --quiet` y `validate-t26.ps1`: sintaxis Compose y controles estructurales aprobados (`compose-validacion.txt`, `compose-estructura-final.txt`). Comprueban declaraciones, no arranque ni `nginx -t`.
- Sintaxis Bash de entrypoint/backup/restore correcta; comprobación de entrypoint con fixture 6/6 para configuración ausente o inválida (`entrypoint-final.txt`). Host .NET aislado con PFX sintético inválido falló con excepción criptográfica antes de iniciar (`pfx-invalido.txt`); no demuestra protección/rotación entre contenedores.
- Cifrado/descifrado de texto sintético y prueba de orquestación simulada 1/1 (`crypto-smoke.txt`, `backup-simulado-completo.txt`); la simulación sustituye Docker por un ejecutable ficticio y no es un dump ni restore real. Se conservan los fallos intermedios de ruta Windows del arnés en `backup-simulado.txt`.
- Manifiestos oficiales de PostgreSQL 18.1, Redis 8.2.3, Nginx 1.28.0-alpine, Node 24.15.0-bookworm-slim, .NET SDK 10.0.405 y ASP.NET 10.0.16 declaran `linux/arm64`. El builder anuncia arm64 y SkiaSharp.NativeAssets.Linux.NoDependencies 4.159.0 contiene binario arm64 (`arm64-*.txt`). Las imágenes PostgreSQL/Redis locales son `linux/amd64`; no se construyó ni ejecutó el proyecto en arm64.

## Bloqueo reproducido y pruebas pendientes

La descarga inicial del SDK falló al extraer y el daemon Docker respondió `read-only file system`; un pull de Nginx y el build de Compose reprodujeron el error (`docker-pull-bloqueo.txt`, `build-bloqueado.txt`). La unidad C: reportó 1.310.720 bytes disponibles en la comprobación elevada (`espacio-host-verificado.txt`; la lectura anterior sin elevación dio 0). D: tenía aproximadamente 634 GB disponibles. No se eliminaron contenedores o volúmenes existentes. Se requiere liberar espacio suficiente o reubicar el almacenamiento Docker mediante administración del usuario y recuperar el daemon antes de continuar.

Por este bloqueo no se construyeron imágenes ni se levantaron los seis servicios. NO EJECUTADOS: `nginx -t`, health real, 20 solicitudes y distribución, sesión/logout/revocación entre réplicas, failover y tiempo de recuperación, reserva/pago, outbox, Redis y media entre réplicas, AT-X12 y variantes T24/T25; gzip real y Lighthouse por Nginx; medición real de CPU/RAM/disco; prueba de claves protegidas/rotación entre réplicas; backup real, restauración aislada, tres lecturas, integridad, RPO y RTO. No se afirman resultados ni alta disponibilidad.

## Respaldo: límites de seguridad

Los scripts preparan pausa de escrituras, `pg_dump`, archivos/keyring y configuración/secretos externos; cifran cada flujo AES-256-CBC con PBKDF2 y protegen el directorio por permisos, con checksum para corrupción accidental. El checksum no autenticado y AES-CBC no aseguran integridad frente a manipulación: falta autenticación criptográfica para uso productivo. Restore rechaza mismo proyecto/base existente y exige un destino aislado con volúmenes vacíos. Sintaxis y simulación no validan consistencia PostgreSQL, archivos, roles ni claves reales. No se crearon copias reales ni calendario de respaldo.

**AT-NF-06: NO EJECUTADO. AT-NF-13: NO EJECUTADO. T26: PARCIAL/BLOQUEADA POR ENTORNO.** LCP de T25 sigue fuera de objetivo; CDN corresponde a T29. Los pendientes de seguridad y OpenAPI de T24 no cambian. Ver `infrastructure/README-t26.md` antes de cualquier prueba posterior.
