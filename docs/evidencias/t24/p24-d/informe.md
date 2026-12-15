# P24-D — Verificación parcial de autorización

Base 566f8d90e5df72d782ea6a0c82d7019b8a7d9219. Cobertura ampliada en P24C5IdentitySecurityTests sobre las operaciones EP-60 (RF-037) y EP-64 (RF-038), RNF-01, AT-NF-01.

| Endpoint | Autorizados | Denegados | Resultado |
|---|---|---|---|
| PUT /api/v1/admin/website/general | ADMIN, 200 | Anónimo 401; CUSTOMER, RECEPTIONIST y HOUSEKEEPING 403 | Fila site_settings íntegra tras cada rechazo; ADMIN modifica la fila |
| PUT /api/v1/admin/website/contact | ADMIN, 200 | Anónimo 401; CUSTOMER, RECEPTIONIST y HOUSEKEEPING 403 | Fila contact_info íntegra tras cada rechazo; ADMIN modifica la fila |

Ambas operaciones requieren CSRF; ADMIN sin token o con token inválido recibió 400. Las pruebas usan cuentas y sesiones reales, HTTPS, PostgreSQL 18.1 efímero y rol hv_runtime. No hay propiedad individual de cliente en estos recursos globales. La comparación cubre filas principales y no acredita ausencia de todos los efectos secundarios posibles.

`dotnet build tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore -v:q -m:1`: 0 errores y advertencias. `dotnet vstest tests/IntegrationTests/bin/Debug/net10.0/Hv.IntegrationTests.dll --Tests:Hv.IntegrationTests.HttpsCsrfTests.P24C5_Identity_and_inventory_enforce_roles_csrf_and_revocation_with_runtime_role`: 1 aprobada, 0 fallidas, 0 omitidas, 26 s. La ejecución incluye la regresión previa P24-C5. El archivo TRX puede contener rutas locales y no debe publicarse sin revisión.

Pendientes: la matriz exhaustiva de las 27 mutaciones originales, incluidos los efectos secundarios completos de EP-60 y EP-64; lecturas por recurso, dos réplicas, revisión visual y cotejo semántico OpenAPI. No se detectaron ni corrigieron defectos productivos. AT-NF-01 y T24 siguen PARCIALES.
