# Demo académica en Azure

La ejecución privada documentada para T29 utilizó una release basada en el commit `776dc4451ff878c41b40c989f2ac8490fbd6a8ff` junto con archivos locales. Se comprobaron migración, cuentas y datos sintéticos, HTTPS mediante túnel privado, respaldo y restauración aislada. En el origen se registraron Nginx, dos API, PostgreSQL y Redis saludables.

El titular comunicó posteriormente la verificación externa del catálogo, las fotografías, Cloudflare Access y la caché del borde. El control negativo efectivo de Access, la inspección actual del origen y el despliegue reproducible de la versión final siguen pendientes. [Registro de T29](../../docs/evidencias/t29/verificacion-manual.md).

La guía operativa privada se conserva localmente y contiene datos de acceso al entorno. Los scripts de esta carpeta requieren revisión y autorización explícita antes de ejecutarse contra recursos reales.
