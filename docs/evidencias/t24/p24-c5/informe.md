# P24-C5 · Seguridad local — PARCIAL

Base `4cd3b71cdebf9d6f7aa854dc7c332efdee1234e5`, 13/12/2026. Se acreditan 7/34 mutaciones (20,59 %): EP-04, EP-06/07 y EP-10/11/13/14. AT-NF-01 y T24 permanecen PARCIALES; 27 mutaciones y los accesos de lectura por recurso aún requieren verificación. [Matriz](matriz.md).

La prueba está en `backend/tests/IntegrationTests/P24C5IdentitySecurityTests.cs`. Usa un PostgreSQL 18.1 nuevo de Testcontainers, migración sobre esa base efímera con `hv_migrator`, host HTTPS y conexiones `hv_runtime` sin superusuario, CREATEROLE ni CREATEDB. Los usuarios y contraseñas se generan para la prueba; no utiliza la base de demostración. La función `CheckDeniedMatrix` reutiliza solicitudes válidas y aplica anónimo con CSRF válido (401), CUSTOMER/RECEPTIONIST/HOUSEKEEPING (403) y ADMIN sin CSRF o con token inválido (400), comprobando SQL después de cada rechazo. ADMIN ejecuta el caso positivo. Se comparan filas completas de usuario/tipo/habitación para ediciones y altas inexistentes para creaciones. Las acciones auditables de rechazo y el toque de sesión no se confunden con cambios indebidos del recurso de negocio.

EP-04 no tiene rol autenticado prohibido ni identificador de sesión ajena en la solicitud: los cuatro roles ejecutaron logout propio, el anónimo recibió 401 con CSRF válido, y el ADMIN recibió 400 con CSRF ausente/inválido sin revocar su sesión. SQL comprobó revocación; la prueba también verifica cookie de sesión HttpOnly/Secure/SameSite=Lax, `/auth/me` tras logout y revocación de la sesión de CUSTOMER tras desactivación. Estos casos no acreditan el resto de accesos por propietario, trabajador asignado o destinatario ni revocación entre dos réplicas. No se identificó una vulnerabilidad en esta batería; no se cambió código productivo.

## Resultados

- `dotnet build backend/tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore -v:q -m:1`: PASS, cero errores/advertencias.
- Primera prueba de Identity con `--filter FullyQualifiedName~P24C5_Identity_mutations_enforce_roles_csrf_and_revocation_with_runtime_role`: 1/1. Se amplió después a inventario y SQL de revocación; [resultado anterior](identity.txt).
- `dotnet test backend/tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore --filter FullyQualifiedName~P24C5_Identity_and_inventory_enforce_roles_csrf_and_revocation_with_runtime_role -v:q -m:1`: PASS 1/1; incluye las siete operaciones, autenticación real y controles indicados. [Resultado](identity-inventario.txt).
- `node backend/tests/p24c5-rutas.cjs`: PASS; 34 mutaciones protegidas del LLD coinciden con la matriz P24-C3 y 34 rutas del EndpointDataSource capturado en `4cd3b71`; no es una extracción nueva de rutas. [Resultado](rutas-final.txt). La primera comparación señaló barras finales en tres rutas; se normalizaron y se repitió.
- No se ejecutó una regresión general, carga, T25 ni variantes de dos réplicas. La salida de pruebas no contiene contraseñas de fixture.

## Planificación y T25

El responsable reprogramó a T27 el cotejo semántico de las 62 operaciones OpenAPI pendientes. La decisión no cambia RNF-11 ni aprueba AT-NF-11; T27 conserva sus puertas y necesidad de autorización específica.

Docker estuvo disponible y la imagen local `redis:8.2.3` existe; PostgreSQL efímero pasó la prueba. No se ha ejecutado Redis ni verificado todos los requisitos técnicos de T25, por lo que no se afirma viabilidad integral. La tabla maestra establece T25 depende de T24 y T04: T24 sigue PARCIAL con 27 mutaciones sin acreditar, AT-NF-11 y revisión visual pendientes. Para empezar T25 antes del cierre de T24 se requiere aprobación expresa de una excepción a esa dependencia, además de autorización expresa de la tarea y sus puertas aplicables. La reprogramación de OpenAPI no otorga esas autorizaciones.
