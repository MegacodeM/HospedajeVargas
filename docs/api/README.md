# OpenAPI local — borrador P24-C4

`openapi.json` contiene esquemas de respuesta para las 66 operaciones, pero el cotejo exhaustivo de campos obligatorios y errores aún está pendiente. No usarlo como contrato completo ni para generar clientes. RF-006 y RF-040 están diferidos.

Para regenerar desde la raíz, con .NET 10 y Node.js instalados:

```powershell
dotnet build backend/src/HospedajeVargas.Api/HospedajeVargas.Api.csproj --no-restore -m:1
node docs/api/extraer-openapi.cjs
node docs/api/generar-openapi.cjs
node docs/api/comparar-rutas.cjs
node docs/api/verificar-completitud.cjs
```

La extracción inicia un host Development de corta duración en loopback, sin conectar a PostgreSQL y sin workers, con datos de configuración sintéticos. `extraer-openapi.cjs` guarda el documento bruto y las rutas registradas en `docs/evidencias/t24/p24-c4-b/`; el enriquecedor usa el LLD y el documento bruto. La comprobación de completitud comprueba estructura, no sustituye la revisión de semántica de cada operación. `comprobar-entornos.cjs` verifica que la ruta dinámica responda en Development y no exista en Production.

La ruta dinámica `/openapi/v1.json` solo se registra en Development y solo atiende conexiones de loopback. Devuelve el documento generado directamente por ASP.NET Core, que no incluye el enriquecimiento del JSON versionable. No se instaló una interfaz Swagger UI.
