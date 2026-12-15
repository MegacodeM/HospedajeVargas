# P24-C3 · Avance parcial

Fecha: 13/12/2026. Base Git: `8ccb6d4`; árbol con cambios anteriores. Sin checkpoint. P24-C3 y T24 siguen PARCIALES.

## Permisos

[Inventario contractual](matriz-permisos.md): 36 mutaciones P0, de ellas dos anónimas y 34 protegidas. Este recuento se obtuvo del catálogo LLD, no de un cotejo automático con las rutas registradas. Ninguna se acredita todavía con todos los criterios de la matriz solicitada. AT-NF-01 local: PARCIAL.

Se amplió `WebsiteContentTests` para EP-62: cuerpo sintético válido, 401 anónimo con CSRF, 403 CUSTOMER con CSRF, 400 sin CSRF y consultas SQL que comprueban que los rechazos no crearon servicios. La prueba ya ejercitaba el alta ADMIN 201. Aún faltan los demás roles denegados, CSRF inválido y ejecución con `hv_runtime`; por ello EP-62 tampoco se considera completa. No se corrigió código productivo.

## OpenAPI y arquitectura

El proyecto del host no declara generador OpenAPI y no se ha generado ni validado un contrato versionable. El LLD cataloga 69 operaciones, de las cuales EP-08, EP-66 y EP-67 son P1 diferidas: quedan 66 operaciones contractuales candidatas, pendiente su comparación automática con rutas registradas. AT-NF-11 local: PARCIAL. El paquete `Microsoft.AspNetCore.OpenApi` tiene versiones disponibles en la caché local; no se instaló ni se agregó ninguna dependencia.

Las 10 pruebas de arquitectura existentes pasaron y comprueban siete módulos, contratos, referencias entre proyectos y ausencia de ciclos, dentro de sus aserciones. Se usó compilación existente (`--no-build`), no una compilación limpia para esa ejecución.

## Ejecuciones

- `dotnet test backend/tests/ArchitectureTests/Hv.ArchitectureTests.csproj --no-restore --no-build -v:q`: 10/10.
- `dotnet test backend/tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore --no-build --filter 'FullyQualifiedName~ReservationAccess_ownership_and_real_operational_dependency|FullyQualifiedName~Notifications_worker_and_https_inbox_enforce_ownership_and_csrf|FullyQualifiedName~Cleaning_and_identity_share_real_tasks_and_transactional_locks' -v:q`: 3/3, PostgreSQL 18.1 efímero.
- `dotnet test backend/tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore --filter 'FullyQualifiedName~WebsiteContent_migrations_publication_consent_and_shared_media' -v:q`: 1/1, PostgreSQL 18.1 efímero y HTTPS. El host usa la conexión del fixture, no se verificó `hv_runtime` en este caso.

Los comandos de integración se ejecutaron con acceso autorizado al motor Docker. No se realizó regresión consolidada completa en P24-C3. Las pruebas citadas no certifican todas las mutaciones ni su ausencia de efectos ante denegaciones.

## Pendientes

Completar la matriz y batería HTTP con todos los roles y recursos, verificar sin cambios de negocio y usar `hv_runtime`; generar OpenAPI y contrastarlo automáticamente con rutas y LLD; repetir pruebas pertinentes. Mantener RF-037/E2E-05 y AT-X08 en T25, variantes de dos réplicas en T26, revisión visual humana, RNF operativos y aceptación docente pendientes. No hay autorización de checkpoint aplicable mientras falten los criterios exigidos.
