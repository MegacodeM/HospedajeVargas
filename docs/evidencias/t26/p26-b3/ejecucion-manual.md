# P26-B3 · Ejecución manual comunicada por el responsable

El responsable informó el 15/12/2026 que ejecutó en PowerShell de Windows la restauración de Hv.IntegrationTests.csproj con `--locked-mode --force` y obtuvo `true` para IsTestProject. Con Docker Desktop Linux 29.5.3 y PostgreSQL efímero mediante Testcontainers, la compilación y estas pruebas pasaron:

- IdentityMigrationTests.Empty_database_migrates_identity_before_reporting_without_fake_tables
- CancellationTests.Cancellations_and_reversals_are_atomic_and_respect_policy_and_locks

Resultado comunicado: 2 aprobadas, 0 fallidas, 0 omitidas; 39,3 s de pruebas y 65,2 s totales. La ruta transcrita omite el separador antes de .p26b-work; la copia local identificada está bajo la raíz del repositorio. Codex no ejecutó esta tanda. La comprobación específica de privilegios y del trigger se registra por separado cuando se ejecute. T24, T25 y T26 continúan PARCIALES.

## Regresión ejecutada por Codex en la copia aislada

Hv.IntegrationTests.PaymentLockPermissionTests.Runtime_can_lock_an_approved_payment_but_cannot_rewrite_it pasó con PostgreSQL 18.1 efímero y el script de inicialización de roles del repositorio. Se compiló Hv.IntegrationTests sin advertencias ni errores y VSTest ejecutó solo ese caso: 1 aprobada, 0 fallidas, 0 omitidas, 21 s. El historial EF contenía la migración, hv_runtime bloqueó la fila con SELECT FOR UPDATE, PostgreSQL denegó cambiar el importe (42501) y el trigger rechazó cambiar el id (P0001). El importe y estado originales se conservaron. El TRX original queda fuera del checkpoint junto con las capturas y salidas de diagnóstico locales.
