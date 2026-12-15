# P26-E — tarea programada local: PARCIAL

Fecha: 14/12/2026, hora de Lima. Base conservada `7a7f75535c3b6a37b232671a4a8ee48ea64e3e2d`. Se utilizó exclusivamente el proyecto sintético `hvp26crecovery`, con PostgreSQL, Redis, dos APIs y Nginx propios; la demo persistente no se usó. Inicio: C: 10.413.260.800 bytes y D: 606.135.476.224 bytes libres. El usuario autorizó tareas únicas, locales, temporales y su eliminación; no se configuró ninguna tarea diaria permanente.

## Primer intento

La tarea `HV-P26E-Once-ef7ace285db34e28af80f8badd3f7f4a` se registró con disparador único, identidad interactiva y `RunLevel Limited`. Se ejecutó automáticamente el 14/12/2026 a las 00:07:20 locales. El proceso produjo un backup completo con `created_utc=2026-12-14T05:07:55Z` y `duration_seconds=23`. La autenticación GnuPG del manifiesto y la comprobación SHA-256 de los 11 archivos pasaron; el dump descifrado fue legible mediante `pg_restore --list`, sin restaurar ni escribir ninguna base. Los cinco servicios del proyecto se reanudaron y quedaron saludables.

**La tarea informó fallo:** `LastTaskResult=1`, resultado del worker 1. El archivo `worker-error.txt` contenía únicamente `System.Management.Automation.RemoteException` y `worker.log` estaba vacío. Se reprodujo por separado que Windows PowerShell 5, con `$ErrorActionPreference='Stop'` y redirección de la salida nativa, convierte stderr en esa excepción aun cuando el comando nativo termine con código 0. Por ello no se presenta la ejecución programada como exitosa pese a la integridad de la copia. La tarea se eliminó en `finally`; seis procesos observados, cero activos al terminar.

## Segundo intento y limpieza

Se ajustó el arnés para capturar stderr sin convertirlo en excepción y conservar `$LASTEXITCODE`. La tarea distinta `HV-P26E-Once-2ea187584adf4ccdb990b9f543280d81`, también de una sola ejecución y nivel limitado, se disparó el 14/12/2026 a las 00:09:55 locales. Terminó con `LastTaskResult=3221225786` (`0xC000013A`), sin `worker-result.txt` ni copia generada; la causa de esa terminación no se determinó. No se simuló éxito ni se volvió a intentar.

La segunda tarea estaba en estado `Ready`, sin worker activo; se eliminó explícitamente por su nombre exacto. El monitor inicial intentó posteriormente eliminarla de nuevo y terminó con error de objeto no encontrado: esa salida corresponde a la limpieza redundante, no a una tarea remanente. Se ajustó el arnés para tolerar una eliminación previa y detectar un worker que termina sin resultado. La comprobación independiente posterior encontró ambas tareas ausentes, ambos workers inactivos, cero procesos con las rutas únicas de prueba y cero shells activos de `backup-t26.sh`. No se eliminaron ni modificaron tareas preexistentes. No se guardaron contraseñas, cookies ni claves en tareas o evidencias.

## Estado y límites

El respaldo del primer intento es íntegro según manifiesto y legible como archivo PostgreSQL, pero **ninguna ejecución de tarea programada terminó con resultado 0**. La prueba local de programación y la validación de logs operativos quedan PARCIALES; la causa del segundo fallo requiere diagnóstico. El RPO operativo sigue sin acreditar: una prueba puntual en Windows no demuestra la programación diaria, alertas ni continuidad en Oracle Cloud. Se conserva el RTO integral anterior de 72,89 s con su dataset reducido y AT-NF-13 permanece PARCIAL. No se repitieron las demás pruebas de P26-D, no se ejecutó T27 y no se publicó el sistema.
