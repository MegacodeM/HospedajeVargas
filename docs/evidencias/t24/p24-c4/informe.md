# P24-C4 · OpenAPI — PARCIAL

Fecha 13/12/2026; base `8ccb6d4`, árbol con cambios previos sin confirmar. El estudiante autorizó únicamente OpenAPI. T24 y AT-NF-11 continúan PARCIALES; no hay checkpoint.

Se incorporó `Microsoft.AspNetCore.OpenApi` 10.0.9 desde caché local; el host genera OpenAPI 3.1.1 solo en Development y restringe esa ruta a loopback. En modo de extracción no se inician los workers. [Generación y límites](../../../api/README.md). El artefacto [openapi.json](../../../api/openapi.json) contiene 66 operaciones API identificadas EP y cuatro rutas de infraestructura; sus descripciones integran el LLD, los roles, cookie, CSRF e idempotencia. Es un borrador y sus ejemplos y códigos no están contrastados por completo con cada handler.

La comparación automática del catálogo LLD, `EndpointDataSource` y OpenAPI pasó: 66 operaciones API P0, 4 rutas de infraestructura (dos de salud y dos de medios), sin faltantes, extras ni duplicados. EP-08, EP-66 y EP-67 son P1 diferidos. El documento bruto de ASP.NET y las rutas reales están en `openapi-generado.json` y `rutas-registradas.json`. El generador devuelve respuestas genéricas; en el borrador se usan los códigos de éxito del LLD, aún sin verificación completa frente a implementación.

La comprobación de completitud devuelve fallo: las 65 respuestas exitosas con cuerpo carecen de esquema tipado. También falta el cotejo de parámetros, códigos de error, DTO de entrada, propiedad y campos obligatorios para todas las operaciones. Por ello 66/66 rutas presentes no equivale a 100 % de documentación acreditada ni a AT-NF-11 aprobado. La URL dinámica devuelve el documento bruto, no el borrador enriquecido.

## Comandos y resultados

- Restauración inicial aislada con fuente de caché parcial: FALLÓ, NU1101; la caché predeterminada del sandbox carecía de paquetes existentes. Se repitió con acceso autorizado a la caché local del usuario y la misma fuente local: PASS, sin red.
- `dotnet build backend/HospedajeVargas.sln --no-restore -v:q`: PASS, 0 advertencias y errores. Tras ajustar extracción: `dotnet build backend/src/HospedajeVargas.Api/HospedajeVargas.Api.csproj --no-restore -v:q -m:1`: PASS, 0 advertencias y errores.
- `node docs/api/extraer-openapi.cjs`: PASS; host de metadatos en loopback, sin DB ni workers.
- `node docs/api/generar-openapi.cjs`: PASS; JSON parseable.
- `node docs/api/comparar-rutas.cjs`: PASS, 66 API y 4 infraestructura, sin diferencias de ruta/método.
- `node docs/api/verificar-completitud.cjs`: FALLA por 65 esquemas de respuesta ausentes; no se ignora el fallo.
- `dotnet test backend/tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore --filter FullyQualifiedName~OpenApiDocumentTests -v:q -m:1`: PASS 1/1. La primera compilación de la prueba falló por un argumento omitido en `Validate`; se corrigió y repitió. El lector y las reglas predeterminadas de Microsoft aceptaron el documento; esto no acredita que la información sea completa o fiel.
- `node docs/api/comprobar-entornos.cjs`: PASS, Development 200 y Production 404 para `/openapi/v1.json` desde loopback. La restricción de acceso no loopback existe en código y no se probó desde otra máquina.
- `dotnet test backend/tests/ArchitectureTests/Hv.ArchitectureTests.csproj --no-restore -v:q -m:1`: 10/10.

No se ejecutaron las pruebas de AT-NF-01, T25, regresión completa, despliegue ni migraciones. Pendiente: completar las 65 respuestas tipadas, asegurar el resto de metadatos solicitados y ejecutar de nuevo las comprobaciones. Conservados los pendientes de P24-C3 y la revisión humana.
