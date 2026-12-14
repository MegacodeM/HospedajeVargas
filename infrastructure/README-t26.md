# T26 — Candidato local de infraestructura

Este conjunto requiere validación de ejecución y revisión antes de cualquier despliegue. T26 permanece parcial. No ejecutar contra la demo ni reutilizar su proyecto o volúmenes. Un solo servidor no proporciona alta disponibilidad ante fallo del equipo o disco.

## Archivos y secretos externos

`docker-compose.t26.yml` usa las imágenes de `backend/Dockerfile` y `frontend/Dockerfile`; api-1, api-2 y el migrador usan la misma referencia de imagen. Nginx termina TLS y sirve el build SPA; `/api/` y `/media/` van a las réplicas. Solo `127.0.0.1:8443` se publica por defecto. PostgreSQL/Redis están en red interna sin puertos publicados. El log Nginx registra dirección upstream y estado sin URL, cookies ni cuerpos. `proxy_next_upstream off` evita reintentos automáticos de escrituras; el primer pedido durante un fallo puede recibir error. Si un contenedor se recrea y cambia de IP, comprobar resolución y recargar Nginx; no se ha probado resolución dinámica.

La red `access` conecta únicamente Nginx para publicar el puerto en loopback; `edge` y `data` siguen siendo internas. Nginx utiliza la dirección privada fija `HV_NGINX_PROXY_IP` (por defecto `172.30.77.2`) dentro de `HV_EDGE_SUBNET` (por defecto `172.30.77.0/24`), fuera del rango dinámico `HV_EDGE_DYNAMIC_RANGE` (por defecto `172.30.77.128/25`). Las APIs solo aceptan `X-Forwarded-Proto` de esa dirección; no aceptan dirección de cliente reenviada. Cada proyecto Compose simultáneo debe elegir una subred libre distinta, un rango dinámico contenido en ella y una IP de Nginx fuera de ese rango, definiendo las tres variables en su archivo externo. No conectar otros servicios a `access` ni publicar puertos PostgreSQL o Redis.

Prepare un directorio externo al repositorio con permisos restringidos. El archivo externo pasado a `--env-file` debe definir rutas absolutas `HV_POSTGRES_ENV_FILE`, `HV_MIGRATOR_ENV_FILE`, `HV_RUNTIME_ENV_FILE`, `HV_DP_PFX_PATH`, `HV_TLS_CERT_PATH`, `HV_TLS_KEY_PATH`, además de un `HV_COMPOSE_PROJECT` aislado. Los certificados y claves TLS deben corresponder entre sí. Nginx monta la clave TLS; solo las APIs montan el PFX de Data Protection. Confirme que el usuario `app` de la imagen pueda leer el PFX y escribir los volúmenes, sin conceder acceso amplio.

El archivo PostgreSQL requiere `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB`, `HV_MIGRATOR_PASSWORD` y `HV_RUNTIME_PASSWORD`. Los scripts de inicialización crean `hv_migrator` y `hv_runtime`; solo se ejecutan en un volumen PostgreSQL nuevo. El archivo del migrador define `ConnectionStrings__Migrator`; el runtime define `ConnectionStrings__Database` para `hv_runtime`, `ConnectionStrings__Redis=redis:6379`, `DataProtection__CertificatePassword` e `Identity__ThrottleKey` Base64 de al menos 32 bytes aleatorios, compartidos por ambas réplicas. Activar el pago académico solo mediante `Billing__AcademicDemoEnabled=true` cuando corresponda. No registrar estos valores en Git, logs o capturas. Para limitar conexiones, configurar el pool por cadena y contabilizar los dos pools potenciales por réplica y la reserva administrativa; la configuración de pruebas propuesta usa máximo 15 por pool, pendiente de medición real.

Con archivos externos preparados, validar sin imprimir valores y levantar **solo un proyecto de pruebas aislado**:

```sh
docker compose --env-file /ruta/externa/compose.env -f docker-compose.t26.yml config --quiet
docker compose --env-file /ruta/externa/compose.env -f docker-compose.t26.yml up --build -d
```

Las APIs esperan el job migrador de una sola ejecución y su lock consultivo existente. El entrypoint comprueba conexión, clave de throttling, PFX, keyring y media antes de iniciar; la API rechaza un PFX inválido. El readiness actual consulta PostgreSQL (`SELECT 1`), no acredita por sí solo la compatibilidad del esquema. Los health endpoints quedan bloqueados por Nginx. No use estas instrucciones como autorización de publicación.

Los límites declarados son PostgreSQL 768 MiB/1 CPU, Redis 128 MiB/0,5 CPU, cada API 384 MiB/1 CPU, Nginx 128 MiB/0,5 CPU y migrador temporal 384 MiB/1 CPU. El presupuesto nominal de servicios persistentes es 1.792 MiB; no incluye sistema operativo, Docker, page cache ni picos y no es medición real. Redis es descartable, con límite 96 MB y política `allkeys-lru`.

## Respaldo y restauración aislada

`infrastructure/scripts/backup-t26.sh` exige GnuPG, las variables de rutas externas descritas arriba, `HV_COMPOSE_ENV`, `HV_COMPOSE_PROJECT`, `HV_BACKUP_DIR` absoluto fuera de Docker y `HV_BACKUP_PASSPHRASE_FILE` externo. Comprueba servicios, detiene Nginx y ambas APIs durante la captura, genera dump de PostgreSQL y tar de media/keyring, cifra cada flujo mediante OpenPGP simétrico AES-256 y reanuda las instancias mediante trap. El manifiesto OpenPGP protegido contiene el proyecto de origen y las huellas SHA-256 de los archivos cifrados; su autenticación vincula el conjunto. Los demás escritores deben permanecer detenidos; el proyecto debe ser exclusivo. Conserve la frase por separado del respaldo y controle el acceso. No programe purgas automáticas.

En un host Linux de pruebas, exporte las rutas de los seis archivos externos, el proyecto y la frase por separado, por ejemplo:

```sh
export HV_COMPOSE_PROJECT=hvprueba HV_COMPOSE_ENV=/secreto/compose.env
export HV_POSTGRES_ENV_FILE=/secreto/postgres.env HV_MIGRATOR_ENV_FILE=/secreto/migrator.env
export HV_RUNTIME_ENV_FILE=/secreto/runtime.env HV_DP_PFX_PATH=/secreto/dataprotection.pfx
export HV_TLS_CERT_PATH=/secreto/tls.crt HV_TLS_KEY_PATH=/secreto/tls.key
export HV_BACKUP_DIR=/respaldo/aislado HV_BACKUP_PASSPHRASE_FILE=/secreto/frase
bash infrastructure/scripts/backup-t26.sh
```

`infrastructure/scripts/restore-t26.sh /ruta/respaldo` requiere un proyecto Compose **diferente**, PostgreSQL de destino aislado activo, APIs/Nginx/migrador parados, volúmenes de media/keyring vacíos y `HV_RESTORE_DB` nuevo con prefijo `hv_restore_`. Autentica el manifiesto, verifica las huellas y descifra el dump y archivos en un directorio temporal privado antes de modificar el destino. Rechaza respaldos antiguos sin manifiesto autenticado. El operador debe ubicar el directorio temporal en almacenamiento protegido, restaurar secretos/certificados cifrados a un almacén externo y configurar la conexión del proyecto aislado con el nombre de la base restaurada antes de iniciar APIs. El acceso a archivos y la compatibilidad de claves deben verificarse antes de aceptar la restauración. **No considerar acreditado AT-NF-13 sin restore real y evidencia completa.**

Un PFX incorrecto hace fallar el arranque real. Para rotar, preparar fuera del repositorio un PFX que incluya las claves privadas del certificado nuevo y de todos los anteriores aún necesarios, protegido por una frase segura; establecer `DataProtection__CertificateThumbprint` con la huella del certificado activo y la frase del paquete en `DataProtection__CertificatePassword`. Actualizar ambas réplicas de forma coordinada y conservar el paquete anterior de forma protegida. Con un solo certificado no es obligatoria la huella; con varios, la ausencia o ambigüedad de huella impide el arranque. El backup existente cifra el PFX completo y el keyring. No retirar un certificado histórico mientras existan claves protegidas con él. La compatibilidad debe comprobarse mediante sesiones y restauración antes de cada cambio. No hay una copia externa ni una programación diaria configuradas: RPO ≤24 h y RTO ≤60 min son objetivos pendientes de validación operativa.

## Programación propuesta para un host Linux autorizado

Los archivos `infrastructure/systemd/hv-backup.service` y `hv-backup.timer` describen una tarea diaria a medianoche según la zona del host, con ejecución pendiente tras reinicio. Son una preparación: no instalan ni activan ningún servicio. El operador deberá revisar las rutas `/opt/hospedaje-vargas/current` y `/etc/hospedaje-vargas/backup.env`, aprovisionar `hospedaje-backup`, proteger el archivo de entorno y la frase, y usar almacenamiento de backup separado. El acceso al socket Docker confiere privilegios elevados sobre el host y requiere una decisión operativa explícita. Antes de activar, validar con `systemd-analyze verify`, revisar `systemctl list-timers`, ejecutar una copia real y probar fallo, alertas y restauración; inspeccionar `systemctl status hv-backup.service` y el journal. Un fallo del backup o de la reanudación devuelve salida no nula y requiere atención; no se hace purga automática.

Antes de cada migración autorizada, ejecutar y verificar manualmente una copia completa con el mismo servicio de respaldo antes de detener los escritores e iniciar el migrador; no continuar si falla. La ejecución diaria por sí sola no garantiza RPO de 24 horas: la duración de copia, interrupciones, fallos y la llegada de la siguiente copia deben supervisarse y corregirse. La programación real y la supervisión en Oracle Cloud requieren autorización y verificación posteriores.
