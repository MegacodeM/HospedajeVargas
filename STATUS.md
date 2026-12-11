# STATUS — Estado verificable del proyecto

## Día 2 · T09 · Publicación y catálogo — incremento técnico local VERIFICADO, 11/12/2026

El responsable aceptó T08 `e495d7ebfc6aee220f5daec51ebf34d52bdf2978`, autorizó T09/G-BASE, reutilizó G-BD y G-POL/DP-05/08 y aprobó G-UI para T09. UI-H02 prioriza fechas y huéspedes/capacidad, sin endpoint nuevo de filtro por tipo; T10 implementará disponibilidad y T19 la interfaz. Confirmación docente pendiente.

EP-15–18 implementados: foto raster validada en volumen compartido, publicación ADMIN de habitación activa con tipo/descripción/foto y tarifa base, retirada con versión y catálogo/detalle públicos sin número interno ni promesa de disponibilidad. El precio referencial procede de Billing. Mutaciones de publicación, imagen y datos de inventario incrementan la versión de catálogo y registran Outbox/auditoría en la transacción; una publicación de foto fallida no modifica el estado anterior.

Migración `20261211000400_RoomCatalog` probada desde vacío y desde una base T08 reconstruida con el SQL de la migración histórica original y su historial EF; preservó la tabla Outbox y la versión anterior. En Windows, desde `backend`, base `e495d7e`: `dotnet build --no-restore -v:q` 0 errores/advertencias; `dotnet test tests/UnitTests/Hv.UnitTests.csproj --no-build --no-restore -v:q` 38/38; arquitectura 9/9; integración completa `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-build --no-restore` 10/10; prueba específica `--filter FullyQualifiedName~RoomCatalog_migrates` 1/1. HTTPS, PostgreSQL 18.1 y Redis efímeros. Dos intentos previos de preparar la base T08 fallaron porque EF no resolvía el identificador abreviado de la migración anterior como destino; se aplicó su SQL original y se repitió la prueba con éxito.

AT-RF-009/010 tienen evidencia backend: imágenes PNG/JPG/WebP en dos hosts, rechazo de formato/tamaño y rollback de auditoría, acceso anónimo a catálogo/detalle, exclusión de no publicados, precio referencial y 401/403/CSRF. Disponibilidad y compromisos reales requieren T10; UI/E2E y validación académica, T19 y revisión docente. RF-040 permanece diferido.

## Día 2 · T08 · Billing — incremento técnico local VERIFICADO, 11/12/2026

Checkpoint local T08: `e495d7ebfc6aee220f5daec51ebf34d52bdf2978` · `feat: implement room pricing and protected quotations`. Este registro del hash es posterior al commit y queda sin confirmar.

El responsable aceptó T07 `66a7c9dfb3ac99c61ee2270e2e2cedd8f85bb54d`, autorizó T08 y G-BASE para esta tarea, reutilizó G-BD/G-API y aprobó DP-02–06 exclusivamente para el caso académico simulado. Confirmación docente y validación de campo pendientes; ver el registro de decisiones.

EP-42–48 implementados: tarifas base y festivas con revisiones históricas, exclusión GiST para solapes activos, auditoría y versión de catálogo/Outbox en el mismo commit; cotización en PEN por noche con token Data Protection de cinco minutos, ámbito y snapshot textual de política. La lectura combina Rooms, Billing y Website en una transacción de snapshot; no bloquea ni garantiza disponibilidad. El contrato de revalidación puede utilizarse desde una transacción compartida; T10 deberá adquirir locks y revalidar antes de crear. `AcademicPolicyFixture.sql` prepara la versión académica y solo admite base `hv_academic_local`; se ejecutó únicamente en PostgreSQL efímero, no en una base de trabajo. Sin política activa la cotización devuelve indisponibilidad.

Migración incremental `20261211000300_BillingPricing`; verificada desde vacío y desde T07 conservando Outbox anterior. En Windows, desde `backend`, base `66a7c9d`: `dotnet build --no-restore -v:q` pasó sin errores ni advertencias; `dotnet test tests/UnitTests/Hv.UnitTests.csproj --no-restore -v:q` 38/38; arquitectura 9/9; `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore` 9/9, y `--filter FullyQualifiedName~Pricing_migrations` 1/1 tras actualizar el fixture. PostgreSQL 18.1 y Redis efímeros, HTTPS. Una repetición paralela falló por bloqueo de archivos de compilación; se repitió secuencialmente y pasó.

AT-RF-025–027 tienen evidencia de backend: alta, cambios, conflictos y rollback; solape y contigüidad; tres noches 100/150/100 = 350.00 PEN; token manipulado/vencido y cambios de tarifa/política; 401/403, CSRF, concurrencia y revisiones previas. La conservación del precio de una reserva real queda pendiente de T10; pago/reversión, publicación real, disponibilidad, UI/E2E y RNF integrales requieren tareas posteriores. No se ejecutaron T09–T13 ni se creó una reserva.

## Día 2 · T07 · Website — incremento técnico local VERIFICADO, 11/12/2026

Checkpoint local T07: `66a7c9dfb3ac99c61ee2270e2e2cedd8f85bb54d` · `feat: implement website content and versioned policies`. Este registro del hash es posterior al commit y queda sin confirmar.

El responsable aceptó T06 `01e1389b855cb193a7265dd3a72eb434a7705318`, autorizó T07 y amplió G-BASE provisional; reutilizó G-BD y aprobó DP-08/G-POL para contenido e imágenes y G-API/UI-H06/CR-02. Confirmación docente y políticas operativas restantes pendientes.

El árbol de trabajo ya contenía una implementación sin checkpoint de EP-58–65, fachada de política, revisión inmutable, migración incremental `20261211000200_WebsiteContent`, medios compartidos, auditoría y versiones transaccionales. SkiaSharp 4.159.0 y sus activos nativos Linux son nuevas dependencias usadas para decodificar y volver a codificar raster, necesarias para validar contenido y no servir bytes arbitrarios; su compatibilidad de despliegue aún debe verificarse. RF-040 P1 diferido. No se implementaron cotización ni reserva.

En Windows, desde `backend`, base `01e1389`, `dotnet build --no-restore -v:q`: 0 errores y 0 advertencias; `dotnet test tests/UnitTests/Hv.UnitTests.csproj --no-restore -v:q`: 35/35; arquitectura equivalente: 8/8; `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore --filter FullyQualifiedName~WebsiteContent`: 1/1 con PostgreSQL 18.1 efímero y HTTPS. Ejercita migración desde vacío y T06, lectura pública, 401/403, CSRF, edición, versiones, PNG/JPG/WebP, rechazo de imagen inválida y sobredimensionada, política histórica mediante fixture, fallo de publicación/auditoría y dos hosts. No acredita frontend, Redis de T25 ni aceptación integral.

La regresión `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-build --no-restore` pasó 8/8 en 1 min 35 s usando recursos efímeros locales, tras el último cambio. Compilación final: 0 errores y 0 advertencias.

Tras aprobación del responsable, EP-65 acepta únicamente frases complementarias predefinidas y genera las condiciones desde la política ejecutable; el resumen operativo y el complemento se guardan en cada revisión inmutable. La prueba Website repetida pasó 1/1 con ese cambio, incluyendo rechazo de texto ajeno a la lista y conservación del resumen anterior; unitarias 36/36 y arquitectura 8/8. AT-RF-036–039 tienen evidencia de backend. AT-X12 se contrastó con la prueba de fallo de almacenamiento y auditoría en dos hosts, que conservan la portada anterior y sus metadatos. UI/E2E y aceptación integral siguen pendientes; T08/T10 deben vincular y verificar el texto exacto mostrado en cotización y reserva. Sin política ejecutable aprobada no se activa una por defecto.

## Día 2 · T06 · Tipos y habitaciones

Checkpoint local T06 `01e1389b855cb193a7265dd3a72eb434a7705318` · `feat: implement room types and room inventory management`.

El responsable aceptó T05 en `fcfa850e9d0fcb5409bfe3a8c26238d613125d4b` y autorizó T06 con T04 (`ff6f908`) como segunda dependencia. Amplió **G-BASE** provisional local a T06, reutilizó **G-BD** técnica y aprobó **G-POL** solo para inventario, tipos, capacidad, numeración, estados, versión y desactivación de RF-007/008 (RN-004/015/016/020). Aprobó **G-OPS/H-01** para alta LIBRE, LIMPIA tras inspección física confirmada por ADMIN, OPERATIVA y sin publicar. Autorizó `Api/Program.cs` y `Api/Orchestration` para composición de T06. La confirmación docente sigue pendiente.

**Incremento técnico local T06 VERIFICADO.** EP-09–14 implementados. La migración `202612110001_RoomInventory` incorpora room_types, rooms e inventory_history con historial EF separado de Outbox. En PostgreSQL 18.1 efímero el migrador creó las tablas desde vacío y actualizó la base con los seis historiales previos de T05, conservando la tabla de eventos de Rooms y la versión de catálogo de prueba.

En Windows desde `backend`, con base `fcfa850`, `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-build --no-restore --filter FullyQualifiedName~RoomInventory` pasó 1/1 en 20 s. Regresión con `dotnet test` de cada proyecto y `--no-build --no-restore`: integración 7/7 (HTTPS, PostgreSQL y Redis efímeros), unitarias 29/29, arquitectura 7/7. El filtro InventoryRulesTests pasó 6/6. `dotnet build --no-restore -v:q` terminó con 0 errores y 0 advertencias.

AT-RF-007 verificó conflictos de capacidad, referencias y versión. AT-RF-008 verificó el rechazo de una baja con reserva futura representada mediante fixture, las restricciones por estancia y tarea y la baja con las tres dependencias despejadas. HTTPS verificó la alta inspeccionada sin publicar, 401/403, CSRF, numeración única y una edición concurrente ganadora. Un fallo de auditoría revirtió el cambio y su historial. Si el adaptador desconoce los compromisos se devuelve 503. Revalidar con datos de T10/T13/T14. La operatividad derivada de bloqueos y la FK de block_id dependen de T15.

## Cierre técnico del incremento T05 — 10/12/2026

- Checkpoint local creado: `fcfa850e9d0fcb5409bfe3a8c26238d613125d4b` (`feat: complete Identity authentication and account management`). Este registro del hash se añadió después del commit y queda como cambio documental sin confirmar.

- **Aceptación técnica del incremento local:** autorizada por el responsable con los resultados siguientes; no equivale a aceptación integral de RF ni aprobación académica. Presentation usa `IIdentityFacade`; Application ejecuta los casos y usa puertos; Infrastructure implementa persistencia y locks. La comprobación arquitectónica cubre Presentation y Application de Identity.
- **Evidencia:** en Windows, SDK .NET 10.0.405, base `ff6f908`, HTTPS, PostgreSQL 18.1 y Redis efímeros: `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore --filter FullyQualifiedName~Ep07` 1/1; integración completa `--no-build --no-restore` 6/6 antes de añadir dos aserciones al test específico, repetido posteriormente 1/1; unitarias 23/23, arquitectura 6/6 y `dotnet build --no-restore` 0 advertencias. La prueba de guardia retiene el lock desde otra conexión, observa dos esperas en `pg_stat_activity`, libera y verifica un ADMIN activo. Hubo un error intermedio de compilación por nombre duplicado, corregido antes de estas ejecuciones.
- **RF-001–003:** escenarios de registro, autenticación, cuenta desactivada, sesión y logout ejercitados en backend HTTPS; E2E de interfaz pendiente. **RF-004:** roles, guardia y tareas mediante fixture ejercitados; desactivación con tareas reales y su coordinación quedan para T14. **RF-005:** 401/403 ejercitados; propiedad y asignación con reservas/tareas reales pendientes de módulos posteriores. RNF y aceptación E2E integrales no verificadas.
- Sin consulta real de tareas, los cambios pertinentes de trabajadores siguen devolviendo 503; RF-006 P1 diferido. Confirmación docente pendiente. Para T06: T04 y cierre técnico local T05, autorización expresa de T06, G-BASE aplicable, G-BD y aprobaciones G-POL/G-OPS sobre H-01; no se ha autorizado ni ejecutado T06.

## EP-07 — continuación T05, 10/12/2026

- **PARCIAL:** PATCH administrativo de estado/rol con versión, bloqueo del último ADMIN bajo guardia y cuentas ordenadas, revalidación de sesión y rol, revocación de sesiones y auditoría en la UoW. No permite convertir cuentas CUSTOMER en personal ni viceversa. El puerto de tareas devuelve indisponibilidad en producción hasta T14: desactivar o cambiar rol de un trabajador devuelve 503 si no puede comprobarse; el fixture de prueba permite verificar bloqueo por tareas y caso sin tareas.
- Base `ff6f908`, árbol con cambios previos sin checkpoint; Windows, .NET SDK 10.0.405, HTTPS Kestrel, PostgreSQL 18.1 y Redis efímeros. Comandos en `backend`: `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore --filter FullyQualifiedName~Ep07` PASS 1/1; `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-build --no-restore` PASS 6/6; unitarias 23/23 y arquitectura 5/5 con `dotnet test` de sus proyectos `--no-build --no-restore`; `dotnet build --no-restore` PASS 0 advertencias.
- Evidencia: HTTPS 401/403/CSRF, cambios y versión, último ADMIN, sesiones, auditoría y rollback; fixture por tareas; dos operaciones de fachada concurrentes conservan un ADMIN, sin barrera que garantice una espera específica en la guardia. Una ejecución previa desde el aislamiento falló por acceso a Docker; otra expectativa de respuesta concurrente HTTP falló por 400 CSRF y se reemplazó por prueba de transacciones de fachada. No se declaran verificados E2E ni integración real de limpieza. T05 y RF-004/005 siguen parciales; EP-01–04 conservan su separación de capas pendiente, P1 diferido.
- Archivos de esta continuación: contratos y fachada Identity, Presentation, adaptador de tareas no disponible, composición de Api, pruebas de integración, STATUS y tareas SDD. Sin T06 ni checkpoint.

**10/12/2026 · T00 revisada; T01 autorizada de forma provisional.** La validación académica de caso, alcance y SDD sigue pendiente. G-BASE está parcialmente aprobada; no hay aprobación docente inferida.

## Estado de hoy
- Tarea activa: T05 parcial según autorización expresa; confirmación académica pendiente.
- Repositorio/commit: Git local; checkpoint de T01 identificado por el historial Git.
- Entorno: Git 2.51.0, SDK .NET 10.0.204/10.0.402/10.0.405, Node 24.15.0, npm 11.12.1; Docker Engine 29.5.3 responde fuera del aislamiento, comprobado el 10/12/2026.
- Decisiones: G-BASE parcial (permiso local provisional ampliado a T05); G-BD aprobada técnicamente y spike aceptado; DP-09 de G-POL aprobada, otras políticas y G-OPS/G-API/G-UI/G-DEP pendientes; ver [registro](docs/sdd/01-auditoria-y-decisiones.md).
- Pruebas software: T01 arquitectura 4/4 aprobadas; RF P0 verificados: 0/38; P1 no implementados; RNF no medidos integralmente. No adjudicar nota.
- Siguiente paso: completar EP-06–07 y permisos por recurso; corregir la arquitectura de autenticación y verificar T05. Snapshots y consumidores Outbox permanecen pendientes.

## Continuación T05 — 10/12/2026

- Runtime: `dotnet --version` en backend 10.0.405; `--list-sdks`, `--list-runtimes` y `--info` ejecutados. El rastreo del host seleccionó Microsoft.NETCore.App y Microsoft.AspNetCore.App 10.0.16; `global.json` solicita SDK 10.0.402 con `latestPatch`. No se detectó configuración que fije los runtimes 10.0.8/10.0.13. Este resultado actualiza el estado histórico 10.0.13 descrito abajo.
- EP-68: agregado GET `/api/v1/auth/csrf` y middleware para POST/PUT/PATCH/DELETE. Cuatro pruebas unitarias usan antiforgery real con claves efímeras de prueba; la configuración de claves compartidas y protegidas de la aplicación está pendiente. GET HTTP devolvió 500 en el aislamiento; en la prueba unitaria inicial se comprobó acceso denegado al directorio de claves de Data Protection, pero no se confirmó la causa del 500 HTTP. El intento de host HTTPS local no llegó a iniciar. Funcionamiento HTTP/HTTPS de EP-68: NO VERIFICADO.
- RF-001–005: PARCIALES; no están implementados EP-01–07 ni flujos HTTP de registro, login, logout, gestión administrativa, autorización, auditoría real o bootstrap. Propiedad de recursos y desactivación con tareas requieren fixtures e integración posterior con Rooms/T14; E2E permanece pendiente. RF-006 diferido P1.
- Comandos: `dotnet build --no-restore` PASS 0 advertencias; `dotnet test tests/UnitTests/Hv.UnitTests.csproj --no-restore` PASS 23/23; `dotnet test tests/ArchitectureTests/Hv.ArchitectureTests.csproj --no-build --no-restore` PASS 4/4; `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-build --no-restore` PASS 3/3, con Docker y PostgreSQL efímero. No son pruebas de aceptación de endpoints Identity.
- Archivos de esta continuación: `backend/src/HospedajeVargas.Api/Program.cs`, `backend/src/HospedajeVargas.Api/Security/CsrfMiddleware.cs`, `backend/tests/UnitTests/CsrfMiddlewareTests.cs` y `STATUS.md`; se conservan los cambios T05 preexistentes. Sin checkpoint nuevo.

## Continuación HTTPS y Data Protection — 10/12/2026

- EP-68 devolvió 500 en el aislamiento porque Data Protection seleccionó claves del perfil de Windows protegidas con DPAPI que el proceso no pudo descifrar: `System.Security.Cryptography.CryptographicException` en `DpapiXmlDecryptor`. La revisión anterior solo había identificado denegación de escritura en una prueba unitaria.
- El host ahora acepta un directorio de claves persistente compartido y un certificado PFX externo mediante `DataProtection__KeyDirectory`, `DataProtection__CertificatePath` y `DataProtection__CertificatePassword`; cifra las claves con el certificado y usa el nombre de aplicación común. Sin configuración, `/api/v1` responde 503. La protección de accesos y backup del directorio son responsabilidades del entorno; falta soporte de certificados anteriores para rotación. Ver `backend/src/HospedajeVargas.Api/Security/README.md`.
- HTTPS real: una prueba con dos procesos Kestrel y certificado sintético temporal comprobó GET EP-68 200, cookie Secure/HttpOnly, `no-store`, claves cifradas y token aceptado por la segunda instancia. POST/PUT/PATCH/DELETE sin token o con token inválido retornaron 400; con token válido alcanzaron una ruta inexistente (404). No acredita login ni otras operaciones de Identity.
- `dotnet dev-certs https --check`: no encuentra certificado dentro del aislamiento; fuera del aislamiento encuentra uno válido. No se verificó su confianza ni se modificó el almacén de Windows. No hay `launchSettings.json` en el host. Certificados y directorio de claves de prueba se generaron solo de forma temporal. `.gitignore` excluye certificados y `data-protection-keys`; `git ls-files` no mostró archivos de esos tipos.
- Verificación: `dotnet build --no-restore` PASS 0 advertencias; unitarias 23/23; arquitectura 4/4; integración 4/4, incluidas HTTPS y PostgreSQL efímero. Las pruebas de endpoints EP-01–07, sesiones HTTP y operaciones reales siguen NO EJECUTADAS porque no están implementados. T05 sigue PARCIAL; RF-001–005 no están aceptados; RF-006 permanece diferido P1.
- Archivos nuevos de esta continuación: `backend/tests/IntegrationTests/HttpsCsrfTests.cs`, `backend/src/HospedajeVargas.Api/Security/README.md`; modificados `.gitignore`, `backend/src/HospedajeVargas.Api/Program.cs`, `STATUS.md`. Se conservan los cambios preexistentes. No se creó checkpoint.

## Continuación autenticación T05 — 10/12/2026

- EP-01–04 implementados: registro CUSTOMER con contraseña hasheada y correo único; login, bloqueo persistente por cuenta y origen, cookie segura, sesión PostgreSQL revocable, consulta y logout; auditoría transaccional de éxitos y registro separado de rechazos. EP-68 permanece implementado. Login necesita `Identity__ThrottleKey` externo compartido, ver `backend/src/HospedajeVargas.Api/Security/README.md`.
- HTTPS real con PostgreSQL 18.1 efímero y dos procesos: registro, duplicado, rechazo de rol extra, credenciales incorrectas, bloqueo, login, cookie, consulta, expiración inactiva, cambio de token CSRF tras login y logout, revocación entre instancias y auditoría comprobados. Se probó 503 sin configuración DB. No sustituye pruebas E2E de frontend ni verifica permisos de reservas o tareas.
- Compilación `dotnet build --no-restore`: PASS, 0 advertencias; unitarias 23/23; arquitectura 4/4. Integración completa 5/5 tras corregir un fallo de arranque sin configuración DB; después se añadió la comprobación de CSRF tras logout y se repitió la prueba HTTP afectada 1/1. Una ejecución anterior concurrente falló por timeout y otra por arranque sin DB; integración se ejecuta secuencialmente para evitar competencia entre hosts y contenedores.
- T05 PARCIAL: EP-05–07, bootstrap ADMIN, último administrador, autorización de recursos, fixture de tareas y aceptación E2E siguen pendientes; T14 integrará tareas reales. La implementación actual de los flujos en `Api/Security/IdentityAuthentication.cs` usa directamente contextos de Identity/Reporting desde el host y requiere revisión y adaptación a las fachadas modulares prescritas antes de aceptar T05. No se ha verificado la rotación de certificados. RF-006 diferido P1.
- Archivos de esta continuación: `backend/src/HospedajeVargas.Api/Program.cs`, `Middleware/ProblemDetailsMiddleware.cs`, `Security/CsrfMiddleware.cs`, `Security/IdentityAuthentication.cs`, `Security/README.md`; `backend/src/Modules/Identity/Implementation/Application/PasswordLengthValidator.cs`; `backend/tests/IntegrationTests/HttpsCsrfTests.cs`, `IdentityMigrationTests.cs`, `AssemblySettings.cs`; `STATUS.md`. Sin checkpoint.

## Continuación administración T05 — 10/12/2026

- EP-05 implementado con `IUserDirectory` en Identity, paginación y filtros; HTTPS real verificó 401 anónimo, 403 CUSTOMER y 200 ADMIN con filtro. EP-01–04 y EP-68 volvieron a pasar en la prueba de integración; los recursos de reservas y tareas aún no están implementados.
- Bootstrap `--bootstrap-admin`: variables externas y transacción compartida con auditoría mediante `IAuditWriter`; dos ejecuciones concurrentes y una posterior dejaron una sola cuenta ADMIN y una entrada de auditoría en PostgreSQL efímero. Procedimiento descrito en `backend/src/HospedajeVargas.Api/Security/README.md`. Aún falta probar todos los casos de operación y políticas administrativas.
- Evidencia: `dotnet build --no-restore` PASS 0 advertencias; unitarias 23/23; arquitectura 4/4; integración 6/6 en PostgreSQL y Redis efímeros, HTTPS con certificados temporales. Una primera prueba EP-05 devolvió 500 por una proyección EF no traducible; se corrigió y se repitió con resultado PASS.
- RF-001–003: flujos backend ejercitados, aceptación E2E pendiente. RF-004: PARCIAL, bootstrap y EP-05 probados; EP-06–07, cambios de rol y estado, guardia del último ADMIN y fixture de tareas NO IMPLEMENTADOS. RF-005: PARCIAL, 401/403 de EP-05 probados; propiedad de reservas y asignaciones requiere módulos posteriores. RNF-01/02: validación parcial, no aceptación integral.
- La desviación de arquitectura de EP-01–04 continúa: `Api/Security/IdentityAuthentication.cs` accede a contextos concretos. No se ha reforzado todavía la prueba para prohibirlo. EP-05 usa el contrato `IUserDirectory`, pero el trabajo no corrige la desviación anterior. T05 sigue PARCIAL; no se creó checkpoint.
- Archivos de esta continuación: `backend/src/Modules/Identity/Contracts/IInitialAdministrator.cs`, `IUserDirectory.cs`; `Implementation/Application/InitialAdministrator.cs`, `UserDirectory.cs`; `backend/src/HospedajeVargas.Api/Program.cs`, `Security/README.md`; `backend/tests/IntegrationTests/InitialAdministratorTests.cs`, `HttpsCsrfTests.cs`; `specs/001-identity/tasks.md` y `STATUS.md`. Cambios preexistentes conservados.

## T05-G — refactorización de autenticación — 10/12/2026

- EP-01–04 se trasladaron desde `Api/Security` a `Identity/Implementation/Presentation`; la validación de sesión del host usa `ISessionValidator`. Puertos de Identity para transacción y auditoría se adaptan en `Api/Orchestration` a la UoW compartida y `IAuditWriter` de Reporting. El adaptador y `Program.cs` conservan acceso a contextos exclusivamente para coordinación y composición.
- La lógica de autenticación sigue concentrada en la capa `Presentation` de Identity y no se expone todavía mediante la fachada `IIdentityFacade` prevista en el plan; por ello la separación por capas y fachadas está PARCIAL, aunque los endpoints del host ya no acceden directamente a los contextos. No se modificaron EP-06–07.
- Prueba arquitectónica nueva inspecciona fuentes del host y dependencias compiladas de Security, con exclusiones explícitas de composición, migración, jobs y el adaptador de UoW. El grafo acíclico se mantiene verificado. Esta comprobación de fuentes no garantiza detectar todos los accesos indirectos.
- `dotnet build --no-restore`: PASS 0 advertencias; unitarias 23/23; arquitectura 5/5; integración 6/6 en PostgreSQL/Redis efímeros. Regresión HTTPS EP-01–05/68 y bootstrap; fallo de auditoría inducido revirtió la cuenta. Sin checkpoint. T05 sigue PARCIAL: EP-06–07, fixture de tareas, fachada completa, T14 y E2E pendientes.
- Archivos de esta continuación: `Identity/Contracts/IAuthenticationInfrastructure.cs`, `Identity/Implementation/Presentation/IdentityAuthentication.cs`, `Identity/Implementation/Hv.Identity.csproj`, `Api/Orchestration/AuthenticationInfrastructure.cs`, `Api/Program.cs`, pruebas de arquitectura e integración, STATUS y `specs/001-identity/tasks.md`. El archivo de autenticación del host fue trasladado al módulo sin regenerar migraciones.

## Continuación de fachada Identity — 10/12/2026

- Se agregó `IIdentityFacade` con consulta de cuenta activa, elegibilidad HOUSEKEEPING, validación de sesión, bloqueo ordenado de cuentas y revocación dentro de transacción. La validación de cookie del host usa la fachada. La prueba PostgreSQL comprobó consulta, rechazo de operaciones sin transacción y rollback de revocación; no prueba concurrencia administrativa ni integración real con tareas.
- `dotnet build --no-restore`: PASS 0 advertencias; unitarias 23/23; arquitectura 5/5; integración 6/6, con PostgreSQL/Redis efímeros y regresión HTTPS. No se realizaron pruebas EP-06/07 porque siguen sin implementar.
- T05 sigue PARCIAL: falta trasladar los casos de autenticación de Presentation a Application/Domain, implementar EP-06/07, guardia del último ADMIN, fixture de tareas y pruebas de aceptación. RF-001–003 tienen evidencia backend anterior; RF-004/005 siguen parciales y propiedad/asignación reales dependen de módulos posteriores, especialmente T14. No se creó checkpoint ni se ejecutó T06.
- Archivos de esta continuación: `backend/src/Modules/Identity/Contracts/IIdentityFacade.cs`, `backend/src/Modules/Identity/Implementation/Application/IdentityFacade.cs`, `backend/src/HospedajeVargas.Api/Program.cs`, `backend/tests/IntegrationTests/IdentityMigrationTests.cs`, `STATUS.md`, `specs/001-identity/tasks.md`.

## T05-J — alta administrativa — 10/12/2026

- EP-06 implementado por `IIdentityFacade`: valida campos y roles de personal, toma guardia administrativa, bloquea y revalida cuenta/sesión/rol del actor con reloj PostgreSQL, crea usuario y rol único, y registra auditoría en la UoW. Correo duplicado produce 409; la contraseña se hashea y no se devuelve.
- HTTPS con PostgreSQL efímero: comprobados 201, 400 por rol inválido y CSRF ausente, 409 duplicado, 401 anónimo, 403 CUSTOMER y auditoría asociada al usuario creado; regresión EP-01–05 y EP-68. La suite completa de integración pasó 6/6; tras añadir el caso 401 se repitió la prueba HTTPS afectada 1/1. Unitarias 23/23 y arquitectura 5/5. La compilación de la prueba HTTPS pasó.
- EP-07 NO IMPLEMENTADO: falta construir y probar la mutación con la guardia del último ADMIN y el puerto/fixture para tareas pendientes; Rooms aún no proporciona la integración real, prevista en T14. No se probó concurrencia de desactivación ni revocación por cambio administrativo. T05 sigue PARCIAL; separación de EP-01–04 en capas y aceptación integral pendientes. No se ejecutó T06 ni se creó checkpoint.
- Archivos de esta continuación: `backend/src/Modules/Identity/Contracts/IIdentityFacade.cs`, `Implementation/Application/IdentityFacade.cs`, `Implementation/Presentation/IdentityAuthentication.cs`, `backend/tests/IntegrationTests/IdentityMigrationTests.cs`, `HttpsCsrfTests.cs`, `STATUS.md`, `specs/001-identity/tasks.md`.

## Seguimiento de tareas
| ID | Entrega | Estado | Commit / evidencia | Bloqueo / siguiente acción |
|---|---|---|---|---|
| T00 | Auditoría y entorno (solo lectura) | VERIFICADA | P00, P00-A y P00-B revisados por responsable en conversación 10/12/2026 | Sin commit para auditoría; validación docente permanece pendiente |
| T01 | Bootstrap del repositorio y host | VERIFICADA | 75bc38033fdee325c3efd857879c7652ffdf4cce; build backend/frontend; 4 pruebas arquitectura; health HTTP 200 | G-BASE parcial y confirmación docente pendiente |
| T02 | Persistencia común y spike de integridad | VERIFICADA | 28fcab5cc5de211ad1e68d7c16ad2efa5f75eb7c; spike 1/1; unitarias 1/1; arquitectura 4/4; build PASS; Compose healthy | Grants DML por migración; confirmación académica pendiente |
| T03 | Base de auditoría y contratos de errores | VERIFICADA | ff3fdaa65802cf28573a902ac1055c77e68d6bab; build PASS; unit 9/9; arquitectura 4/4; integración 1/1 | 401/403 y rechazos reales con Identity pendientes; FK real en T05; RF-035 completo en T18 |
| T04 | Infraestructura Outbox y versiones de proyección | VERIFICADA | ff6f908cd0966508920b2c4e59b8394b508687e7; build PASS; unitarias 15/15; arquitectura 4/4; integración 2/2 | Snapshots, alertas, dedupe real Notifications T17 y Redis T25 pendientes; H-05 no cerrado integralmente |
| T05 | Identity P0 | PARCIAL | build PASS; unitarias 23/23; arquitectura 5/5; integración 6/6 | EP-01–06 y EP-68 probados; EP-07, separación de autenticación, protección último ADMIN, T14 y E2E pendientes |
| T06 | Tipos y habitaciones | PENDIENTE | — | G-BASE; G-BD; G-POL; G-OPS (H-01) |
| T07 | Website: política, contenido y medio | PENDIENTE | — | G-BASE; G-BD; G-POL; G-API (UI-H06) |
| T08 | Billing: tarifas y cotización | PENDIENTE | — | G-BASE; G-BD; G-POL; G-API (UI-H06) |
| T09 | Publicar habitaciones y catálogo | PENDIENTE | — | G-BASE; G-POL; G-UI |
| T10 | Reservas pendientes, disponibilidad y expiración | PARCIAL | Incremento backend y pruebas; ver detalle al final | Integración operativa T13–T15 y aceptación integral pendientes |
| T11 | Pago simulado y confirmación atómica | PARCIAL | Backend y pruebas; ver detalle al final | Aceptación integral y E2E pendientes |
| T12 | Cancelación, no-show y reversión | PARCIAL | Backend y pruebas; ver detalle al final | Incidencias T15, estancias T13 y aceptación integral pendientes |
| T13 | Estancias: check-in y check-out | PENDIENTE | — | G-POL; G-OPS; G-BD |
| T14 | Asignación y ejecución de limpieza | PENDIENTE | — | G-POL; G-OPS; G-API (UI-H01); G-UI |
| T15 | Incidencias y mantenimiento | PENDIENTE | — | G-OPS (H-04); G-BD; G-POL |
| T16 | Tablero operativo | PENDIENTE | — | G-UI |
| T17 | Notifications: consumo y bandeja | PENDIENTE | — | G-BASE; G-BD; G-UI |
| T18 | Reporting: informes y auditoría | PENDIENTE | — | G-OPS (corte H-04/06); G-BD |
| T19 | Frontend base, público y autenticación | PARCIAL | Incremento local y E2E verificados; ver detalle al final | Flujos T20, paneles posteriores y aceptación docente pendientes |
| T20 | Frontend cliente: reservas y pago | PENDIENTE | — | G-API (UI-H06); G-UI; G-POL |
| T21 | Frontend ADMIN | PENDIENTE | — | G-UI; G-API |
| T22 | Frontend recepción | PENDIENTE | — | G-API (UI-H01); G-UI; G-OPS |
| T23 | Frontend limpieza | PENDIENTE | — | G-UI (UI-H03/05) |
| T24 | Regresión crítica, seguridad y QA UX | PENDIENTE | — | G-BASE; G-POL; G-OPS; G-API; G-UI |
| T25 | Redis versionado y rendimiento frontend | PENDIENTE | — | G-BASE; G-UI |
| T26 | Docker/Nginx, réplicas y recuperación | PENDIENTE | — | G-BASE; G-BD; entorno local autorizado |
| T27 | CI y empaquetado reproducible | PENDIENTE | — | G-BASE; GitHub autorizado para ejecutar workflow remoto |
| T28 | Pruebas k6 y escalabilidad PostgreSQL | PENDIENTE | — | G-BASE; G-BD; entorno aislado autorizado y dataset PERF |
| T29 | CD, dominio, DNS, CDN y HTTPS | PENDIENTE | — | G-DEP (explícita, por acción) |
| T30 | Auditoría final, informe y demostración | PENDIENTE | — | Revisar T29 si pendiente; no inventar evidencia |
| T31 | Perfil cliente P1 | PENDIENTE (P1) | — | Aprobación adicional P1; P0 primero |
| T32 | Galería ampliada P1 | PENDIENTE (P1) | — | Aprobación adicional P1; P0 primero |

Estados: PENDIENTE, BLOQUEADA (dependencia/decisión), EN CURSO, PARCIAL (implementado sin aceptación total), VERIFICADA (evidencia revisada), DIFERIDA P1. Para pruebas PASS/FAIL/NO EJECUTADA. No convertir PARCIAL a VERIFICADA por compilación ni por relato.

## Bitácora de aprobaciones
| ID | Decisión | Responsable/fecha | Fuente actualizada |
|---|---|---|---|
| T00 / G-BASE técnica / T01 | Revisión T00, ajuste de procedimiento, decisiones técnicas y T01 local provisional autorizados; confirmación académica pendiente | Responsable del proyecto / 10/12/2026 | docs/sdd/01-auditoria-y-decisiones.md |
| T01 checkpoint | Revisión técnica aprobada y primer checkpoint local autorizado | Responsable del proyecto / 10/12/2026 | Conversación; confirmación docente pendiente |
| T02 / G-BD | ADR-003/004/005/007, LLD-DP03/04/07 y BD-DP01–10 aprobados condicionados al spike; T02 local autorizado | Responsable del proyecto / 10/12/2026 | docs/sdd/01-auditoria-y-decisiones.md |
| T02 aceptación | Spike revisado y aceptado; checkpoint autorizado | Responsable del proyecto / 10/12/2026 | Conversación; H-01, H-02, H-04 pendientes |
| T03 | Autorización local provisional, incluidos Api/Program.cs y migración incremental solo en DB de prueba | Responsable del proyecto / 10/12/2026 | Conversación; validación docente pendiente |
| T03 aceptación | Revisión técnica y checkpoint local autorizados | Responsable del proyecto / 10/12/2026 | 401/403 reales e Identity pendientes |
| T04 | Autorización y extensión provisional local de G-BASE a T04 | Responsable del proyecto / 10/12/2026 | G-BD previa; confirmación docente pendiente |
| T04 aceptación | Revisión técnica y checkpoint autorizados; snapshots y consumidores reales pendientes | Responsable del proyecto / 10/12/2026 | Conversación; H-05 pendiente integral |
| T05 / DP-09 | Identity P0 y permiso provisional local aprobados; otras políticas no aprobadas | Responsable del proyecto / 10/12/2026 | Registro de decisiones; validación académica pendiente |

## Bitácora de ejecución (agregar una fila por tarea)
| Fecha | Tarea | Commit | Archivos | Comando y resultado real | Pruebas fallidas/no ejecutadas | Próximo paso |
|---|---|---|---|---|---|---|
| 10/12/2026 | T01 | 75bc38033fdee325c3efd857879c7652ffdf4cce | backend/, frontend/, .gitignore, .env.example, STATUS.md, registro de decisiones, README.md | restore NuGet/npm fuera del aislamiento; dotnet build PASS; npm run build PASS; dotnet test arquitectura 4/4 PASS; GET /health 200; manifiesto 140/140 hashes coinciden | Suite de negocio e integración no ejecutadas | T02 autorizado; confirmación académica pendiente |
| 10/12/2026 | T02 | 28fcab5cc5de211ad1e68d7c16ad2efa5f75eb7c | docker-compose.yml, database/postgresql/init/, BuildingBlocks, Api/Program y MigrationRunner, tests, lockfiles, .env.example, STATUS y decisiones | compose config PASS; postgres/redis healthy; roles y 7 esquemas; dotnet build PASS 0 advertencias; unit 1/1, arquitectura 4/4, integración 1/1 PASS | No hay contextos de negocio registrados; grants DML futuros pendientes; no migraciones de negocio | T03 autorizado; confirmación académica pendiente |
| 10/12/2026 | T03 | ff3fdaa65802cf28573a902ac1055c77e68d6bab | Reporting Contracts/Implementation, Api/Middleware y Program, pruebas, lockfiles, STATUS y decisiones | build PASS; unit 9/9; arquitectura 4/4; integración 1/1: migración incremental, FK con fixture Identity, auditoría y rollback; HTTP real 404/503 ProblemDetails | 401/403 probados como estados sintéticos, autorización y conexión de rechazos reales pendientes de T05; RF-035 y auditoría de flujos reales pendientes T18/T24 | T04 autorizado; no avanzar a T05 |
| 10/12/2026 | T04 | ff6f908cd0966508920b2c4e59b8394b508687e7 | BuildingBlocks/Events, Api/Jobs y Program/MigrationRunner, Outbox de Rooms/Reservations/Billing/Website, tests, lockfiles, STATUS y decisiones | dotnet build PASS 0 advertencias; unit 15/15; arquitectura 4/4; integración 2/2 con migraciones incrementales en PostgreSQL Testcontainers | Dedupe comprobada con consumidor sintético, no implementada para Notifications; Redis real e integración de productores pendientes T17/T25 y tareas respectivas | T05 autorizado; confirmación académica pendiente |
| 10/12/2026 | T05 | Sin commit | Identity Contracts/Implementation y migración, Api/Program, init de roles, tests, lockfiles, STATUS y decisiones | dotnet build PASS 0 advertencias; unit 19/19; arquitectura 4/4; integración 3/3; migración del host en PostgreSQL efímero, incluso con migrador no superusuario | Endpoints y pruebas de aceptación RF-001–005 no implementados; cookies, CSRF, autenticación, throttle, administrador inicial y auditoría de operaciones reales pendientes; runtime 10.0.13 sin corrección | Actualizar runtime y continuar T05; T06 no autorizada |

La prueba integrada usa DB efímera, PostgreSQL 18.1 y Redis 8.2.3, y comprueba conexión API/DB, GiST/23P01, rangos contiguos, FK espejo/cascada, active generado, índice parcial, rollback y commit entre dos contextos, siete tablas del modelo Identity generado y migración experimental ejecutada una vez por dos migradores concurrentes. El comando `--migrate` rechaza ejecutarse sin contextos registrados; no se ejecutaron migraciones de negocio. Compose de prueba `hvt02check52a38e49` mantiene servicios y volúmenes aislados; sus contraseñas sintéticas se generaron para esa ejecución y no se escribieron en Git. No se eliminaron volúmenes existentes. El runtime ASP.NET Core instalado 10.0.13 está dentro del rango afectado por GHSA-47j5-f64q-w7xc; revisar actualización 10.0.16 antes de habilitar Identity/passkeys o exposición. El paquete de prueba Identity se fijó en 10.0.16; no se actualizó software del sistema.

T03: la migración de auditoría requiere `identity.users`; la prueba usó un fixture mínimo en DB efímera. La FK física se crea mediante SQL de migración y debe revisarse junto al modelo Identity real en T05; no se aplicó a DB persistente. `AppendRejectionAsync` usa transacción separada y reporta fallo sanitizado; su invocación desde autenticación/autorización real queda pendiente. El boletín oficial de Microsoft https://github.com/dotnet/announcements/issues/547 identifica ASP.NET Core 10.0.16 como versión corregida para CVE-2026-136581. No hay passkeys habilitadas ni se instaló un runtime del sistema.

T04: migraciones SQL de Outbox de los cuatro productores aplicadas solo a PostgreSQL efímero; se comprobaron commit/rollback, versiones, claims concurrentes, recuperación y renovación de lease, ACK caducado, reintentos y agotamiento. Un consumidor sintético verificó deduplicación y repetición tras commit sin ACK; el worker no reclama entregas si no hay consumidores reales registrados. Los contextos Outbox usan SQL explícito y aún no tienen modelo/snapshot EF para sus tablas; el migrador controlado rechaza migraciones adicionales de dichos contextos mientras no exista un snapshot, sin impedir DDL manual fuera de ese migrador. Las alertas operativas y deduplicación de Notifications, además de invalidación Redis, permanecen pendientes.

T05 parcial: modelo Identity y snapshot, cuatro roles y guardia persistente en migración; unicidad de correo normalizado y rol, FK real de auditoría y validación de sesiones en contextos separados comprobadas en PostgreSQL efímero. El validador de contraseña y la validación de sesión aún no están conectados a flujos HTTP. El script de inicialización concede CREATE de base al migrador no superusuario, no a runtime; no se modificaron bases ni volúmenes existentes. La aplicación usó ASP.NET Core 10.0.13; el paquete Identity 10.0.16 no actualiza el runtime. La revisión automática rechazó dos veces la ejecución del instalador oficial pese a la autorización expresada por el responsable; no se instaló ningún SDK/runtime. No hay passkeys ni endpoints de Identity habilitados. Confirmación académica pendiente.

Mantener breve. Detalle en docs/evidencias cuando se generen archivos reales. No pegar secretos ni PII. Si cambia una regla, registrar ID, decisión, aceptación actualizada y responsable.

## Día 2 · T10 · Reservas y expiración — PARCIAL, 11/12/2026

El responsable autorizó T10 y G-BASE, aprobó G-OPS/H-02/H-04 y DP-07, reutilizó las puertas y políticas indicadas y autorizó adaptar el validador de Identity a la transacción compartida. Confirmación académica pendiente; decisiones y escenarios en `docs/sdd/01-auditoria-y-decisiones.md`.

EP-31–36 implementados para disponibilidad, creación web/personal y lectura por propietario o personal; migración `20261211000500_ReservationCore`. Asignación PostgreSQL con rangos semiabiertos y exclusión GiST, locks ordenados, revalidación y reloj posterior al bloqueo, idempotencia durable, snapshots de precio/política y expiración persistente bajo demanda y por job cada 30 s con auditoría, historial y Outbox. La baja de habitación consulta compromisos reales de reservas.

**Límite funcional:** las fuentes reales de estancias, limpieza y mantenimiento aún no existen. El host normal falla cerrado con 503 cuando necesita comprobar elegibilidad; H-02/H-04 se ejercitan con un fixture PostgreSQL exclusivo de pruebas. Por ello AT-RF-016/017/018/020/021 permanecen PARCIALES hasta integrar las dependencias y completar aceptación; pago corresponde a T11, AT-X05 a T15 y UI/E2E a tareas posteriores. No se ejecutaron estas tareas ni se da por aprobada la aceptación académica.

En Windows, desde `backend`, base `80b8e33`, `dotnet build --no-restore -v:q` PASS, 0 errores/advertencias; `dotnet test tests/UnitTests/Hv.UnitTests.csproj --no-build --no-restore -v:q` 38/38; arquitectura equivalente 10/10. Integración con HTTPS y PostgreSQL/Redis efímeros: regresión 15/15 y filtro `FullyQualifiedName~Reservation` 5/5. El código de pruebas conserva las comprobaciones: 10/10 rondas de dos y 1/1 ronda de veinte solicitudes independientes con exactamente una creación cada una; consulta SQL sin asignaciones activas superpuestas. AT-X02, AT-X03 y AT-X09 ejercitados; migración desde vacío y T09, expiración exacta y sin tráfico, permisos, CSRF, rollback y snapshot histórico comprobados. Una prueba inicial sin el lock común produjo 40P01; tras aplicar el orden documentado pasó. En Windows se ajustó la carga del certificado sintético de pruebas para Schannel.

## Día 2 · T11 · Pago simulado y confirmación — PARCIAL, 11/12/2026

El responsable aceptó el incremento técnico T10, autorizó T11/G-BASE y aprobó las reglas de pago académico con G-BD, G-API y G-POL/DP-03/DP-05 previamente aprobadas. T04 aporta Outbox, T08 el precio congelado y T10 reservas y expiración; T10 sigue PARCIAL por T13–T15. Confirmación académica pendiente.

EP-49–51 implementados, migración incremental `20261211000600_SimulatedPayments`: intento append-only, FK al importe congelado, único aprobado por reserva; confirmación, historial, auditoría, idempotencia y Outbox comparten transacción. La constancia se proyecta por ID de pago, sin tabla tributaria. El host habilita escenarios solo con `Billing:AcademicDemoEnabled=true`; por defecto devuelve 503 para pagos. No hay tarjeta ni cobro real.

Evidencia backend AT-RF-019/028/029 y AT-X01: solicitudes HTTPS, rechazo sin prórroga, replay y clave reutilizada, concurrencia, vencimiento y espera de lock observable con expiración en otro host, dueño/roles/CSRF, rollback inducido y migraciones desde vacío y T10; conteos SQL sin aprobados duplicados, confirmadas sin pago, aprobados pendientes/expirados ni discrepancias de importe. La prueba de actualización T10 inicialmente confundió `DBNull` con `null`; se corrigió y se repitió. Aceptación integral, UI/E2E, reversión T12 e integración operativa T13–T15 siguen pendientes.

En Windows, desde `backend`, base `0607b37`, `dotnet build --no-restore -v:q` PASS sin errores ni advertencias; `dotnet test` unitarias 38/38 y arquitectura 10/10. Regresión integrada 17/17 con `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-build --no-restore`; fue ejecutada antes de añadir la comprobación de asignación activa, que se repitió con las pruebas específicas de pagos y acceso. PostgreSQL 18.1 y Redis efímeros, HTTPS. No se ejecutaron T12 ni frontend.

## Día 2 · T12 · Cancelación y reversión — PARCIAL, 11/12/2026

El responsable aceptó el incremento técnico T11 y autorizó T12/G-BASE, G-POL y G-OPS según DP-04/H-04 para el caso académico; reutilizó G-BD/G-API. Confirmación académica pendiente. T10 y T11 siguen PARCIALES por sus integraciones pendientes.

EP-37–39 implementados; política histórica por versión, horarios America/Lima, idempotencia y reloj posterior a los locks. Migración `20261211000700_PaymentReversals`: reversión inmutable única por pago y reserva, FK compuesta a importe/moneda originales. Cancelación, liberación, historia, auditoría, Outbox y reversión se confirman en una transacción; EP-50/51 muestran la reversión. El modo de pago académico sigue desactivado por defecto.

La incidencia crítica requiere T15: el host normal responde 503 cuando no puede comprobarla y el caso positivo utiliza fixture exclusivo de pruebas. Estancias reales T13, limpieza T14, UI/E2E y aceptación docente siguen pendientes; no se ejecutaron tareas posteriores.

En Windows, desde `backend`, base `479dc15`: `dotnet build --no-restore -v:q` PASS sin errores ni advertencias; unitarias 40/40; arquitectura 10/10; integración completa `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-build --no-restore` 19/19 con HTTPS, PostgreSQL 18.1 y Redis efímeros. Se repitió la prueba específica de cancelación tras añadir comprobaciones de fecha de reversión y motivo opcional: 1/1. Migración desde vacío y T11 con pago existente; AT-RF-022, AT-X07/11 backend, replay, roles/propiedad, CSRF, fallo inducido y rollback. Dos cancelaciones simultáneas produjeron una cancelación y una reversión; la carrera pago/cancelación observó contención y el resultado respetó los invariantes. SQL: cero reversiones duplicadas, asignaciones activas canceladas o importes modificados.

## Día 2 · T19 · Portal y autenticación — PARCIAL, 11/12/2026

El responsable aceptó el incremento local T12, autorizó T19, G-BASE y G-UI y reutilizó G-API/UI-H02. T05, T07 y T09 aportan autenticación, contenido y catálogo; confirmación docente pendiente. No se restaura la referencia visual de administración previamente eliminada.

Portal React/TypeScript con inicio, catálogo y detalle, servicios, contacto, políticas, acceso y registro; datos de EP-17/18/58 y medios publicados. Autenticación EP-01–04/68 con cookies, CSRF, sesión revocable, retorno local y navegación por rol; PublicLayout para visitante y cliente, StaffLayout básico y rutas diferidas. Proxy local HTTPS con validación del backend; instrucciones en `frontend/README.md`. No hay acciones de reserva/pago ni paneles completos.

En Windows, desde `frontend`, base `15cdb5f`: `npm run typecheck`, `npm run lint` y `npm run build` PASS; `npm audit --audit-level=moderate` 0 vulnerabilidades. Playwright Chromium contra Vite HTTPS, backend real y PostgreSQL 18.1 efímero: `pwsh -NoProfile -File .\scripts\e2e-local.ps1` 3/3 PASS. Verifica catálogo y foto sintéticos por API, detalle/404, teclado y ausencia de scroll horizontal a 360/768/1440, registro, credenciales inválidas, bloqueo 429, acceso, persistencia, protección por rol y logout. El navegador de pruebas confía solo en el pin temporal; proxy verifica TLS. Capturas reales sin credenciales en `docs/evidencias/t19/`; las que dicen `sin-backend` documentan un ensayo degradado anterior.

Hubo fallos corregidos en la etiqueta accesible de contraseña, transición registro/login y sincronización de teclado; C: se llenó y Docker requirió recuperación antes de las pruebas finales. UX-T01/02/03/04/07/08 y AT-RF-001/002/003/009/010/036 tienen evidencia limitada al alcance implementado; las interacciones de reserva/pago T20, paneles posteriores, accesibilidad integral y confirmación docente siguen pendientes. No se ejecutó T13 ni T20.
