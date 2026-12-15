# T29 · Acceso externo y caché de la demo académica

**Estado PARCIAL.** Registro del titular recibido en el seguimiento de la auditoría del 15/12/2026. Host observado: `hospedajevargas.site`. La hora de las solicitudes y el identificador exacto de la imagen desplegada no fueron aportados. La instalación privada anterior documenta una base `776dc44` más archivos locales. [Resumen de instalación](../../../infrastructure/azure/README-publico.md).

| Control | Observación | Procedencia |
|---|---|---|
| Dominio, DNS y TLS | El dominio resuelve y acepta HTTPS con certificado válido. La portada carga desde Internet. | Titular. La captura compartida en la conversación muestra la portada y el dominio. Codex verificó DNS y TLS por separado en la auditoría anterior. |
| Aplicación y fotografías | El frontend y la API son accesibles. El catálogo contiene 25 habitaciones y se visualizan las fotos tanto desde la aplicación como por acceso directo. | Verificación manual del titular. |
| CDN de estáticos | HTTP 200. En el recurso observado, `CF-Cache-Status: HIT`, `Age: 208` y `Cache-Control: public, max-age=31536000, immutable`. | Verificación manual del titular. |
| Catálogo · EP-17 | HTTP 200, `Cache-Control: no-store` y `CF-Cache-Status: DYNAMIC`. | Verificación manual del titular. |
| Sesión de aplicación · EP-03 | `/api/v1/auth/me` devuelve 401 sin sesión de la aplicación y 200 con sesión ADMIN. Ambas respuestas presentan `no-store` y `DYNAMIC`. Panel ADMIN accesible. | Verificación manual del titular. La sesión de Hospedaje y la identidad de Access son controles distintos. |
| Access positivo | Aplicación Self-hosted. Política «Hospedaje Vargas Access», acción Allow, una identidad autorizada. Policy Tester mostró «Access granted». | Titular, desde Cloudflare. |
| Access negativo | La segunda identidad obtuvo «Access denied», `invalid_user_id`, cero políticas evaluadas. | Intento manual del titular. Denegación por política **PENDIENTE**. |
| Borde anónimo | La portada respondió 302 hacia el login de Cloudflare Access y el catálogo anónimo respondió 302 con validación TLS correcta. | Comprobación directa de Codex durante la auditoría del 15/12. |
| Servicios en Azure y túnel | La bitácora privada recoge Nginx, dos API, PostgreSQL y Redis saludables y Nginx publicado en loopback. La auditoría de Codex recibió rechazo de autenticación SSH. Estado actual del conector, ruta, servicios y exposición del origen pendientes de inspección. | [Resumen de instalación](../../../infrastructure/azure/README-publico.md). |

La única captura recibida aquí muestra la portada. Las cabeceras, el catálogo y el Policy Tester quedan registrados como observaciones comunicadas por el titular. No se adjuntaron trazas de red, capturas del panel ni una prueba que identifique el SHA servido. En esta actualización Codex revisó documentos locales y registró el testimonio.

## Evidencia que falta para el criterio 10

1. Titular: con una identidad de prueba reconocida por Access y excluida de Allow, acreditar que la política para este host fue evaluada y el acceso efectivo fue denegado en sesión privada. Guardar fecha/hora de Lima, decisión y política evaluada con identificadores personales ocultos.
2. Titular: comprobar en modo de lectura el conector Healthy, la ruta del dominio hacia el origen previsto, la validación TLS de origen y las reglas de exposición en Azure. Registrar el estado de los cinco servicios permanentes y los puertos publicados. [Guía del conector](../../../infrastructure/cloudflare/README.md).
3. Conservar, si están disponibles, las capturas originales del estático, catálogo y ambas variantes de sesión. Anotar ruta sin parámetros sensibles, hora, estado HTTP y solo las cabeceras seleccionadas. Para T29 definitivo, vincular el smoke externo y el CD al SHA probado. Los controles manuales anteriores mantienen su alcance histórico.
