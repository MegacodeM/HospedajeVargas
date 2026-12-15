# T24-B — Demostración local

Fecha: 12/12/2026. El responsable autorizó una demostración persistente, migraciones y datos sintéticos locales. T24/T24-A continúan parciales y no se creó checkpoint.

| Comprobación | Resultado | Evidencia o límite |
|---|---|---|
| PostgreSQL | ACTIVO y persistente en volumen nuevo de Docker | `hv_academic_local`, bucle local puerto 60418; dos detenciones/reinicios conservaron 25 habitaciones. No se tocaron volúmenes existentes. |
| Esquema | VERIFICADO | 7 esquemas, 64 tablas, 64 PK, 60 FK, 26 restricciones UNIQUE, 120 índices y 13 tablas de historial de migración. Se aplicaron migraciones existentes a la base nueva. |
| Redis | ACTIVO | PING autenticado; solo loopback. La caché T25 no está implementada. |
| Backend y frontend | VERIFICADO | `https://127.0.0.1:60420/health/ready` y `https://127.0.0.1:60421/`; Chromium cargó portal, catálogo e imagen. Certificado autofirmado local. |
| Cuatro roles | VERIFICADO | `scripts/t24b-verificar.ps1` inició sesión de ADMIN, RECEPTIONIST, HOUSEKEEPING y CUSTOMER. |
| pgAdmin | USUARIO VERIFICADO | `hv_demo_viewer` leyó 25 habitaciones y un intento de UPDATE fue denegado; pgAdmin 4 está instalado. La conexión gráfica personal queda pendiente de revisión humana. |
| Reportes | RESPONDEN | Consultas ADMIN de ocupación y caja con periodos válidos devolvieron respuesta. Los datos son sintéticos; no existen noches históricas sembradas. |
| Privilegio local | AJUSTE LOCAL | `SELECT FOR UPDATE` de pagos falló porque la migración solo concede SELECT/INSERT; se concedió `UPDATE(id)` a `hv_runtime` únicamente en esta base. El trigger de inmutabilidad rechazó un UPDATE real. Pendiente resolver y probar el problema general fuera de esta actividad; no se cambió una migración. |
| Revisión visual | PENDIENTE | `docs/evidencias/t24/guia-revision-manual.md`; el responsable evalúa diseño, flujos y accesibilidad. |

Conteos observados después de reiniciar: 5 tipos, 25 habitaciones publicadas, 25 ilustraciones raster, 5 tarifas base, 5 festivas, 4 usuarios, 5 reservas, 4 pagos simulados, 1 reversión, 2 estancias, 1 tarea, 1 incidencia, 1 bloqueo, 9 avisos y 3 servicios. Al consultar: una reserva CANCELADA, una CHECK_IN, una CONFIRMADA, una FINALIZADA y una PENDIENTE. La reserva pendiente puede pasar a EXPIRADA automáticamente a los 15 minutos.

La estancia finalizada y la activa son de hoy. No se inventaron estancias de fechas anteriores ni ocupación histórica; esta parte del dataset solicitado sigue pendiente. Los reportes pueden mostrar N/D o cero hasta contar con noches realmente cerradas o una carga histórica sintética coherente y autorizada. Las ilustraciones son imágenes generadas para demostración, no fotografías del hospedaje real.

Credenciales cifradas con DPAPI en `.env.hv-demo`, carpeta ignorada por Git y restringida al usuario de Windows. El comando local `pwsh -NoProfile -File .\scripts\t24b-demo.ps1 credenciales` las muestra al responsable. Los contenedores llevan etiqueta única y escuchan en loopback. La base usa roles separados de migración, aplicación y consulta; las imágenes y claves se conservan en D:.
