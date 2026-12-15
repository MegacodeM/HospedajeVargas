# T24 · Regresión local de notificaciones

**PARCIAL, 15/12/2026.** Base Git `776dc4451ff878c41b40c989f2ac8490fbd6a8ff`, árbol con cambios previos. En Windows, con motor Docker 29.5.3 y PostgreSQL 18.1 efímero, se ejecutó la prueba `Notifications_worker_and_https_inbox_enforce_ownership_and_csrf`. Dos procesos API comparten base y keyring de prueba. El cliente HTTP se conecta directamente al primer proceso.

Resultado: 1 aprobada, 0 fallidas y 0 omitidas. Inicio 16:11:53 y fin 16:12:25 en Lima. El caso comprueba 401 anónimo, sesión y CSRF, acceso a avisos propios, 404 al intentar marcar uno ajeno, deduplicación y reintento del consumo con PostgreSQL real. Sus verificaciones SQL incluyen que el aviso ajeno permanezca sin leer tras el rechazo. [Código de la prueba](../../../../backend/tests/IntegrationTests/NotificationsHttpsTests.cs) · [Copia sanitizada del TRX](notificaciones-sanitizado.trx).

Desde `backend`:

```powershell
dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore --filter "FullyQualifiedName~Notifications_worker_and_https_inbox_enforce_ownership_and_csrf" --logger "trx;LogFileName=notificaciones.trx" --results-directory "../docs/evidencias/t24/replicas-local" -m:1 -v:q
```

SHA-256 del TRX original, conservado localmente e ignorado por contener metadatos locales: `E7468AD5FB12390820EA0B089C526ABCFD3B825A4F679DDE5FAE16B1D8179448`. SHA-256 de la copia sanitizada: `BF8FAE4B0F33BDE7AE34FC33EE58E1D89EDC6EE5DAC5AF6D7487ACDFD2C6EE9E`. SHA-256 de la prueba `C67937C54CB93FFA3B967E9D81AF0ABEF9374D017F1AB70514C567CB0B566471`.

| Caso requerido | Estado | Evidencia disponible |
|---|---|---|
| Aviso ajeno, CSRF y estado SQL | VERIFICADO en conexión directa | Prueba anterior y TRX de esta ejecución. |
| Propietario, trabajador asignado y roles por Nginx | NO EJECUTADO | Falta un arnés que correlacione cada respuesta con el upstream y consulte el estado de negocio antes y después. |
| Sesión y revocación en ambas réplicas por Nginx | NO EJECUTADO en esta ejecución | La evidencia histórica de conexión cruzada se conserva en [P26-C](../../t26/p26-c/informe.md). |
| Revisión manual de UX | PENDIENTE | [Guía breve](revision-ux.md). |
| Cotejo semántico OpenAPI | PENDIENTE en T27 | Se conservan 62 operaciones. |

T24 permanece PARCIAL.
