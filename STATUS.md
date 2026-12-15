# STATUS — Estado verificable del proyecto

## T27 · Seguridad de publicación · PARCIAL

Gitleaks 8.28.0 terminó sin hallazgos en 36 commits y 1.136 archivos candidatos. La guía privada de Azure y TRX con rutas locales se excluyeron; hay copias sanitizadas para la evidencia seleccionada. El titular confirmó el carácter ficticio de los datos de las maquetas y se verificaron 734 enlaces locales sin destinos ausentes en el índice. [Informe y límites](docs/evidencias/t27/revision-publicacion.md). T24 sigue PARCIAL por autorización detrás de Nginx y dos réplicas.

## T27 · CI y publicación local · PARCIAL

Se prepararon workflows locales de CI y validación de CD, junto con una revisión inicial de archivos y protecciones de ignore. CD falla deliberadamente hasta disponer de un adaptador verificado. La revisión de binarios, historial y hallazgos, E2E en CI, ejecución remota y clon limpio siguen pendientes. T24 permanece PARCIAL por la prueba de autorización tras Nginx con dos réplicas. [Evidencia y pasos de conexión](docs/evidencias/t27/preparacion.md).

## Preparación T24/T27 · 15/12/2026

Docker local disponible. Se revisó la reutilización del fixture SQL de autorización y del registro de upstream de Nginx; el arnés integrado y las pruebas por réplica siguen NO EJECUTADOS. La comparación estructural OpenAPI pasó con 66 operaciones P0; no acredita los 62 cotejos semánticos pendientes. [Alcance y revisión limitada de archivos versionados](docs/evidencias/t24/replicas-local/preparacion-15dic.md).

## T24 · Regresión local de notificaciones · PARCIAL

El 15/12/2026 pasó 1/1 la prueba de notificaciones HTTPS, propiedad y CSRF con PostgreSQL efímero y dos procesos API. El cliente se conectó directamente al primero. La prueba por Nginx con identificación por réplica y las variantes de propietario, asignación y rol continúan NO EJECUTADAS. [Resultado, matriz y guía UX](docs/evidencias/t24/replicas-local/informe.md).

## T24 · EP-40 positivo con sesión real · 15/12/2026

Tres variantes aprobadas en HTTPS local con PostgreSQL y Redis efímeros. ADMIN recibió 200 a las 16:08:01 y RECEPTIONIST a las 16:08:30 y 16:08:58 de Lima. Antes del check-out se comprobó en cada caso la reserva CHECK_IN y una estancia abierta para el operador autenticado. T24 sigue PARCIAL. [TRX, SHA, entorno y pendientes](docs/evidencias/t24/ep40/informe.md).

## T29 · Verificación externa del titular · PARCIAL

El titular verificó portada, catálogo de 25 habitaciones, fotos, panel ADMIN y caché en el borde. Un estático devolvió HIT con Age 208. El catálogo y auth/me devolvieron DYNAMIC y no-store, con 401/200 en auth/me según la sesión de la aplicación. Access concedió el caso positivo. El negativo devolvió invalid_user_id sin evaluar políticas. Quedan abiertos el negativo efectivo, la inspección actual de túnel/origen/servicios y el CD por SHA. [Registro con procedencia](docs/evidencias/t29/verificacion-manual.md) · [Matriz docente actualizada](CHECKLIST-DOCENTE.md).

## T29 · Catálogo de habitaciones recuperado en Azure

En la release privada basada en `776dc44`, `sudo python3 infrastructure/azure/restore-room-catalog.py` terminó con código 0. Tras cerrar sesión se verificaron 25 fichas y 25 rutas de foto PNG con HTTP 200, con cinco imágenes distintas por contenido, una por categoría. Se conservó la ficha 101 y su fotografía; la individual original 101 ocupa el número 201. T29 sigue PARCIAL.

## T29 · Preparación del conector Cloudflare · PARCIAL

El titular eligió el dominio principal hospedajevargas.site y confirmó la creación de Access con la política Hospedaje Vargas Access. Origen Azure verificado con SNI y Host del dominio principal. Portada y catálogo 200, auth/me 401, API no-store, JS/CSS inmutables y HSTS. Nginx solo publica 127.0.0.1:8443. Cloudflared 2026.12.0 instalado, unidad inactiva y token pendiente. Falta verificar política, reglas CDN, conector Healthy y acceso extremo a extremo. Ruta y DNS del dominio principal requieren autorización posterior. [Pasos de Cloudflare](infrastructure/cloudflare/README.md).

## 15/12/2026 · T29 · Demostración privada operativa en Azure

SSH automático verificado, demo levantada y comprobada desde Windows mediante túnel SSH con TLS. Migraciones, ADMIN, política, habitación sintética y restauración aislada verificadas en Azure. T29 sigue PARCIAL. El registro anterior de bloqueo SSH se conserva como antecedente. [Resumen de la evidencia](infrastructure/azure/README-publico.md).

## 15/12/2026 · T29 · Despliegue académico restringido EN CURSO

El titular autorizó la excepción limitada a las dependencias T24/T26 parciales y T27 pendiente y G-DEP para la VM Azure existente, preparación y operación privada especificadas en el registro maestro. No autoriza DNS ni publicación abierta. No cambia los estados de las tareas previas ni implica aprobación docente. Los intentos SSH no interactivos con comprobación estricta llegaron al servidor pero fueron rechazados por autenticación de clave pública; no se ejecutaron comandos remotos. El titular informó que SSH interactivo funciona y que su agente está activo con una clave; en el entorno de comandos de esta sesión, `ssh-add -l` no conecta al agente y `Get-Service ssh-agent` muestra Stopped/Disabled. Despliegue y verificaciones operativas NO EJECUTADOS.

El entrypoint de la imagen admite ahora `--bootstrap-admin`, que antes rechazaba. Sintaxis comprobada con `/bin/sh -n` y `infrastructure/scripts/test-entrypoint.sh` pasó en un contenedor aislado sin red de la imagen local `hv-p26d-retry:local`: verifica rechazo por conexión ausente y argumentos adicionales y el encaminamiento con fixture. Bootstrap con PostgreSQL real aún NO EJECUTADO para este cambio. La estructura Compose fue comprobada con `config --quiet` y rutas ficticias, sin verificar certificados ni arranque.

## Día 2 · T09 · Publicación y catálogo — incremento técnico local VERIFICADO, 11/12/2026

Checkpoint local T09: `80b8e33472d43ee6303a437eb28c3ff094bde9f6` · `feat: implement room publishing and public catalog`. Este registro del hash es posterior al commit y queda sin confirmar.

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
| T13 | Estancias: check-in y check-out | PARCIAL | Incremento backend y pruebas; ver detalle al final | Integración operativa T15, T14 y aceptación integral pendientes |
| T14 | Asignación y ejecución de limpieza | PARCIAL | Incremento backend y pruebas; ver detalle al final | T15, aceptación integral y UX pendientes |
| T15 | Incidencias y mantenimiento | PARCIAL | Incremento backend e integraciones verificadas; ver detalle al final | UI/E2E, RNF y aceptación académica pendientes |
| T16 | Tablero operativo | PARCIAL | EP-19 verificado técnicamente en backend; ver detalle al final | UI T21/T22 y aceptación integral pendientes |
| T17 | Notifications: consumo y bandeja | PENDIENTE | — | G-BASE; G-BD; G-UI |
| T18 | Reporting: informes y auditoría | PENDIENTE | — | G-OPS (corte H-04/06); G-BD |
| T19 | Frontend base, público y autenticación | PARCIAL | Incremento local y E2E verificados; ver detalle al final | Flujos T20, paneles posteriores y aceptación docente pendientes |
| T20 | Frontend cliente: reservas y pago | PARCIAL | Incremento y E2E locales verificados; ver detalle al final | Accesibilidad integral, RNF y aceptación docente pendientes |
| T21 | Frontend ADMIN | VERIFICADA | Incremento técnico y E2E locales; ver detalle al final | T24, RNF y aceptación académica pendientes |
| T22 | Frontend recepción | VERIFICADA | Incremento técnico y E2E locales; ver detalle al final | T24, RNF y aceptación académica pendientes |
| T23 | Frontend limpieza | VERIFICADA | Incremento técnico y E2E locales; ver detalle al final | T24, RNF y aceptación académica pendientes |
| T24 | Regresión crítica, seguridad y QA UX | PARCIAL | P24-D1 y su continuación acreditan el caso positivo pendiente de EP-40 en el host normal para ADMIN y RECEPTIONIST, además de las otras 26 mutaciones y diez lecturas de esa matriz | Variantes por propietario/asignación y rol detrás de Nginx en dos réplicas, revisión UX humana y 62 cotejos semánticos OpenAPI trasladados a T27 |
| T25 | Redis versionado y rendimiento frontend | PARCIAL | Redis e invalidación verificadas localmente; ver P25-A–C | Rendimiento móvil no cumple RNF-08; RNF y CDN pendientes |
| T26 | Docker/Nginx, réplicas y recuperación | PARCIAL | Réplicas, concurrencia y restore reducido verificados localmente; ver P26-B–E | Programación y RPO operativos, AT-NF-06/13 pendientes |
| T27 | CI y empaquetado reproducible | PENDIENTE | — | G-BASE; GitHub autorizado para ejecutar workflow remoto |
| T28 | Pruebas k6 y escalabilidad PostgreSQL | PENDIENTE | — | G-BASE; G-BD; entorno aislado autorizado y dataset PERF |
| T29 | CD, dominio, DNS, CDN y HTTPS | PARCIAL | Demo Azure privada documentada. DNS/TLS verificados y catálogo, CDN HIT y API DYNAMIC comprobados por el titular | Negativo efectivo de Access, estado actual de túnel/origen y exposición, CD y smoke vinculados al SHA probado |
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

Checkpoint local T10: `0607b37f84098ea5733db719b59c9e7641f5ed68`. Este registro del hash es posterior al commit y queda sin confirmar.

El responsable autorizó T10 y G-BASE, aprobó G-OPS/H-02/H-04 y DP-07, reutilizó las puertas y políticas indicadas y autorizó adaptar el validador de Identity a la transacción compartida. Confirmación académica pendiente; decisiones y escenarios en `docs/sdd/01-auditoria-y-decisiones.md`.

EP-31–36 implementados para disponibilidad, creación web/personal y lectura por propietario o personal; migración `20261211000500_ReservationCore`. Asignación PostgreSQL con rangos semiabiertos y exclusión GiST, locks ordenados, revalidación y reloj posterior al bloqueo, idempotencia durable, snapshots de precio/política y expiración persistente bajo demanda y por job cada 30 s con auditoría, historial y Outbox. La baja de habitación consulta compromisos reales de reservas.

**Límite funcional:** las fuentes reales de estancias, limpieza y mantenimiento aún no existen. El host normal falla cerrado con 503 cuando necesita comprobar elegibilidad; H-02/H-04 se ejercitan con un fixture PostgreSQL exclusivo de pruebas. Por ello AT-RF-016/017/018/020/021 permanecen PARCIALES hasta integrar las dependencias y completar aceptación; pago corresponde a T11, AT-X05 a T15 y UI/E2E a tareas posteriores. No se ejecutaron estas tareas ni se da por aprobada la aceptación académica.

En Windows, desde `backend`, base `80b8e33`, `dotnet build --no-restore -v:q` PASS, 0 errores/advertencias; `dotnet test tests/UnitTests/Hv.UnitTests.csproj --no-build --no-restore -v:q` 38/38; arquitectura equivalente 10/10. Integración con HTTPS y PostgreSQL/Redis efímeros: regresión 15/15 y filtro `FullyQualifiedName~Reservation` 5/5. El código de pruebas conserva las comprobaciones: 10/10 rondas de dos y 1/1 ronda de veinte solicitudes independientes con exactamente una creación cada una; consulta SQL sin asignaciones activas superpuestas. AT-X02, AT-X03 y AT-X09 ejercitados; migración desde vacío y T09, expiración exacta y sin tráfico, permisos, CSRF, rollback y snapshot histórico comprobados. Una prueba inicial sin el lock común produjo 40P01; tras aplicar el orden documentado pasó. En Windows se ajustó la carga del certificado sintético de pruebas para Schannel.

## Día 2 · T11 · Pago simulado y confirmación — PARCIAL, 11/12/2026

Checkpoint local T11: `479dc152dcc4623b0416dae60917a23df27cae5c`. Este registro del hash es posterior al commit y queda sin confirmar.

El responsable aceptó el incremento técnico T10, autorizó T11/G-BASE y aprobó las reglas de pago académico con G-BD, G-API y G-POL/DP-03/DP-05 previamente aprobadas. T04 aporta Outbox, T08 el precio congelado y T10 reservas y expiración; T10 sigue PARCIAL por T13–T15. Confirmación académica pendiente.

EP-49–51 implementados, migración incremental `20261211000600_SimulatedPayments`: intento append-only, FK al importe congelado, único aprobado por reserva; confirmación, historial, auditoría, idempotencia y Outbox comparten transacción. La constancia se proyecta por ID de pago, sin tabla tributaria. El host habilita escenarios solo con `Billing:AcademicDemoEnabled=true`; por defecto devuelve 503 para pagos. No hay tarjeta ni cobro real.

Evidencia backend AT-RF-019/028/029 y AT-X01: solicitudes HTTPS, rechazo sin prórroga, replay y clave reutilizada, concurrencia, vencimiento y espera de lock observable con expiración en otro host, dueño/roles/CSRF, rollback inducido y migraciones desde vacío y T10; conteos SQL sin aprobados duplicados, confirmadas sin pago, aprobados pendientes/expirados ni discrepancias de importe. La prueba de actualización T10 inicialmente confundió `DBNull` con `null`; se corrigió y se repitió. Aceptación integral, UI/E2E, reversión T12 e integración operativa T13–T15 siguen pendientes.

En Windows, desde `backend`, base `0607b37`, `dotnet build --no-restore -v:q` PASS sin errores ni advertencias; `dotnet test` unitarias 38/38 y arquitectura 10/10. Regresión integrada 17/17 con `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-build --no-restore`; fue ejecutada antes de añadir la comprobación de asignación activa, que se repitió con las pruebas específicas de pagos y acceso. PostgreSQL 18.1 y Redis efímeros, HTTPS. No se ejecutaron T12 ni frontend.

## Día 2 · T12 · Cancelación y reversión — PARCIAL, 11/12/2026

Checkpoint local T12: `15cdb5f35fa4bfec18ba25df2438fee4de351c12`. Este registro del hash es posterior al commit y queda sin confirmar.

El responsable aceptó el incremento técnico T11 y autorizó T12/G-BASE, G-POL y G-OPS según DP-04/H-04 para el caso académico; reutilizó G-BD/G-API. Confirmación académica pendiente. T10 y T11 siguen PARCIALES por sus integraciones pendientes.

EP-37–39 implementados; política histórica por versión, horarios America/Lima, idempotencia y reloj posterior a los locks. Migración `20261211000700_PaymentReversals`: reversión inmutable única por pago y reserva, FK compuesta a importe/moneda originales. Cancelación, liberación, historia, auditoría, Outbox y reversión se confirman en una transacción; EP-50/51 muestran la reversión. El modo de pago académico sigue desactivado por defecto.

La incidencia crítica requiere T15: el host normal responde 503 cuando no puede comprobarla y el caso positivo utiliza fixture exclusivo de pruebas. Estancias reales T13, limpieza T14, UI/E2E y aceptación docente siguen pendientes; no se ejecutaron tareas posteriores.

En Windows, desde `backend`, base `479dc15`: `dotnet build --no-restore -v:q` PASS sin errores ni advertencias; unitarias 40/40; arquitectura 10/10; integración completa `dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-build --no-restore` 19/19 con HTTPS, PostgreSQL 18.1 y Redis efímeros. Se repitió la prueba específica de cancelación tras añadir comprobaciones de fecha de reversión y motivo opcional: 1/1. Migración desde vacío y T11 con pago existente; AT-RF-022, AT-X07/11 backend, replay, roles/propiedad, CSRF, fallo inducido y rollback. Dos cancelaciones simultáneas produjeron una cancelación y una reversión; la carrera pago/cancelación observó contención y el resultado respetó los invariantes. SQL: cero reversiones duplicadas, asignaciones activas canceladas o importes modificados.

## Día 2 · T19 · Portal y autenticación — PARCIAL, 11/12/2026

Checkpoint local T19: `a199f395560c21a637af9f77fb3008c739968cfc`. Este registro del hash es posterior al commit y queda sin confirmar.

El responsable aceptó el incremento local T12, autorizó T19, G-BASE y G-UI y reutilizó G-API/UI-H02. T05, T07 y T09 aportan autenticación, contenido y catálogo; confirmación docente pendiente. No se restaura la referencia visual de administración previamente eliminada.

Portal React/TypeScript con inicio, catálogo y detalle, servicios, contacto, políticas, acceso y registro; datos de EP-17/18/58 y medios publicados. Autenticación EP-01–04/68 con cookies, CSRF, sesión revocable, retorno local y navegación por rol; PublicLayout para visitante y cliente, StaffLayout básico y rutas diferidas. Proxy local HTTPS con validación del backend; instrucciones en `frontend/README.md`. No hay acciones de reserva/pago ni paneles completos.

En Windows, desde `frontend`, base `15cdb5f`: `npm run typecheck`, `npm run lint` y `npm run build` PASS; `npm audit --audit-level=moderate` 0 vulnerabilidades. Playwright Chromium contra Vite HTTPS, backend real y PostgreSQL 18.1 efímero: `pwsh -NoProfile -File .\scripts\e2e-local.ps1` 3/3 PASS. Verifica catálogo y foto sintéticos por API, detalle/404, teclado y ausencia de scroll horizontal a 360/768/1440, registro, credenciales inválidas, bloqueo 429, acceso, persistencia, protección por rol y logout. El navegador de pruebas confía solo en el pin temporal; proxy verifica TLS. Capturas reales sin credenciales en `docs/evidencias/t19/`; las que dicen `sin-backend` documentan un ensayo degradado anterior.

Hubo fallos corregidos en la etiqueta accesible de contraseña, transición registro/login y sincronización de teclado; C: se llenó y Docker requirió recuperación antes de las pruebas finales. UX-T01/02/03/04/07/08 y AT-RF-001/002/003/009/010/036 tienen evidencia limitada al alcance implementado; las interacciones de reserva/pago T20, paneles posteriores, accesibilidad integral y confirmación docente siguen pendientes. No se ejecutó T13 ni T20.

## Día 3 · T13 · Estancias — PARCIAL, 11/12/2026

Checkpoint local T13: `df1c0a7b116620c37c42c7f3e05c0cfa2ebe32a6`. Este registro del hash es posterior al commit y queda sin confirmar.

El responsable aceptó T19 y autorizó T13/G-BASE y la reutilización de G-BD, G-POL y G-OPS para el caso académico. T04, T06, T11 y T12 aportan Outbox, inventario, confirmación y cancelación; sus aceptaciones integrales continúan pendientes.

EP-40/41 implementados con sesión y rol revalidados, idempotencia, reloj de PostgreSQL posterior a los bloqueos y política de las 14:00 de Lima. Las migraciones `20261212000800_Stays` y `20261212000900_InitialCleaningTasks` crean estancia única activa y tarea pendiente única por estancia. Salida, historial, liberación, ocupación, limpieza, tarea, auditoría y Outbox comparten transacción y conservan el precio. El adaptador de mantenimiento real no existe: ingreso devuelve 503 cuando no puede comprobarse; el caso operativo positivo usa fixture. La asignación y ejecución de limpieza son T14 y mantenimiento/incidencias T15.

En Windows, desde `backend`, base `a199f39`: compilación sin errores; unitarias 46/46, arquitectura 10/10. Regresión integrada 21/21 con HTTPS, PostgreSQL 18.1 y Redis efímeros; se ejecutó antes de los últimos ajustes de validación de EP-40/41, que se repitieron en las pruebas específicas 2/2 con PostgreSQL. Migraciones desde vacío y desde T12 con reserva existente. Reloj controlado solo en el host de pruebas de estancias; producción consulta PostgreSQL.

Evidencia parcial backend de AT-RF-023/024: fecha y límite horario, verificación física, habitación ocupada/sucia/bloqueada, rechazo con mantenimiento desconocido, carrera de ingreso, salida anticipada y tardía, replay y clave alterada, rol manipulado, CSRF y auditoría. El fallo inducido antes de insertar limpieza revirtió estancia, reserva, ocupación, limpieza y asignación; SQL no detectó estancias activas duplicadas ni tareas repetidas por estancia. Se comprobaron la estancia prolongada, conservación del precio y liberación de asignación. T06 consultó tarea real; T10 detectó estancia prolongada real y T12 rechazó cancelar estancia activa. AT-X04/06/10 y aceptación completa siguen pendientes de contraste integral; T14, T15, UI/E2E y aceptación docente no ejecutados.

## Día 3 · T14 · Limpieza — PARCIAL, 11/12/2026

Checkpoint local T14: `67f9d5616578f06ce389e8a3aabfa8f4abe88cd3`. Este registro del hash es posterior al commit y queda sin confirmar.

El responsable aceptó T13 `df1c0a7b116620c37c42c7f3e05c0cfa2ebe32a6`, autorizó T14/G-BASE/G-POL/G-OPS/G-UI, reutilizó G-BD y aprobó CR-01/UI-H01: EP-69 ofrece solo ID y nombre de HOUSEKEEPING activo a ADMIN/RECEPTIONIST. EP-05 conserva sus permisos; confirmación docente pendiente.

EP-20–24 y EP-69 implementados; migración incremental `20261212001000_CleaningExecution` añade marcas, restricciones e historial a las tareas de T13. Asignación versionada, inicio/fin, estados de habitación, auditoría y Outbox comparten transacción. Identity consulta tareas reales de Rooms bajo los mismos locks de cuenta: desactivación y cambio de rol rechazan tareas abiertas; sin tareas permiten la operación. El listado prioriza próxima llegada desde Reservations y no expone huéspedes. Incidencias y mantenimiento siguen siendo T15; la conservación de bloqueo se probó con fixture, no con el módulo real.

En Windows, desde `backend`, base `df1c0a7`: `dotnet build --no-restore -v:q` pasó sin errores ni advertencias; unitarias 46/46, arquitectura 10/10 e integración completa 23/23 con HTTPS, PostgreSQL 18.1 y Redis efímeros. Se repitió la prueba específica de T14 tras añadir una aserción sobre desactivación durante la ejecución: 1/1. La primera regresión dio 22/23 por una expectativa antigua de 503 en T05; se actualizó y la segunda pasó. Migraciones desde vacío y T13 con tarea pendiente conservada.

Evidencia backend AT-RF-012/013: candidatos mínimos, asignación/reasignación, versiones, rechazo de rol o cuenta inactiva, tareas propias, inicio/fin, marcas y replay, 401/403, CSRF, auditoría y rollback inducido. Se creó una tarea mediante check-out real de T13; el puerto de compromisos T06 rechazó la baja con tarea en curso; T05 rechazó desactivar/cambiar rol con tarea abierta y permitió baja tras finalizar. Una carrera asignación/desactivación y dos finalizaciones concurrentes conservaron las invariantes; SQL no encontró tareas duplicadas, asignados incompatibles ni estados abiertos incoherentes. La integración de disponibilidad T10 con mantenimiento real, RF-004/005 integrales, UI/E2E, UX-T06/07 y aceptación docente permanecen pendientes.

## Día 3 · T15 · Incidencias y mantenimiento — PARCIAL, 11/12/2026

Checkpoint local T15: `30896a55f961bef05acf8bc79816d40824cbb7b6`. Este registro del hash es posterior al commit y queda sin confirmar.

El responsable aceptó T14 `67f9d5616578f06ce389e8a3aabfa8f4abe88cd3`, autorizó T15/G-BASE y reutilizó G-BD/G-POL/G-OPS para DP-07, H-02 y H-04. Indicó que una reserva pendiente previa a una incidencia crítica puede confirmarse mediante pago simulado y sigue registrada como afectada. Aprobó conservar la relación de reservas afectadas únicamente en PostgreSQL, sin ampliar el DTO. Autorizó consultar la definición puntual de AT-X05; aceptación académica pendiente.

EP-25–30 implementados; `20261212001100_OperationalBlocks` y `20261212001200_IncidentTaskReference` añaden incidencias, bloqueos, historia, vínculos y restricciones. La operatividad se deriva de bloqueos reales; los cierres conservan períodos y no alteran ocupación ni limpieza. Creación/resolución, historia, auditoría e idempotencia comparten transacción y lock de habitación; las reservas previas no se cancelan automáticamente. Mantenimiento planificado comprueba compromisos activos y expira pendientes vencidas dentro de la misma transacción. Outbox registra la incidencia crítica; notificaciones completas siguen en T17.

En Windows, desde `backend`, base `67f9d56`: `dotnet build --no-restore -v:q` pasó sin errores ni advertencias; unitarias 46/46, arquitectura 10/10 y regresión integrada 27/27 con HTTPS, PostgreSQL 18.1 y Redis efímeros. La regresión inicial dio 23/25 por expectativas antiguas de 503 en T06/T10; se sustituyeron por comprobaciones reales y la siguiente pasó. Después se reforzaron la validación SQL y el 404 de habitación inexistente; se repitieron 5/5 pruebas afectadas, incluidas migración, recorrido normal y AT-X05 con ambos órdenes. Se corrigió también la proyección de operatividad en respuestas de catálogo y pasaron 2/2 pruebas específicas de catálogo y recorrido. El recorrido de check-in se ejecutó después de las 14:00 hora de Lima; la prueba verifica rechazo fuera de ese horario. Migraciones desde vacío y desde T14 con tarea existente conservada.

Evidencia backend AT-RF-014/015: trabajador asignado registró incidencia crítica con reserva futura confirmada, vínculo afectado y aviso Outbox; dos bloqueos permanecieron independientes al resolver uno. Se ejercitaron cierre el mismo día, rango que cruza medianoche, permisos, CSRF y rollback de auditoría. AT-X05 verificó contención observable: bloqueo primero rechaza creación, reserva primero conserva y vincula la reserva. Otras carreras cubrieron reserva/mantenimiento, ingreso/bloqueo y cierres concurrentes; SQL no mostró solapes planificados incompatibles en esos escenarios.

Host normal sin fixtures permisivos: alta/publicación de habitación, disponibilidad, reserva, pago, check-in/out, asignación/fin de limpieza, bloqueo y nueva disponibilidad tras cierre. T05 revalida sesión/roles; T06 impide baja con bloqueo abierto y permite baja al cerrar; T10 consulta bloqueos, permite reserva futura con limpieza pendiente y respeta rangos; T11 confirma pendiente preexistente afectada; T12 usa incidencia crítica real y reversión; T13 impide ingreso bloqueado; T14 termina limpieza sin eliminar bloqueo. Estas son verificaciones backend locales, no cierre integral: UI/E2E, RNF, notificaciones T17 y aceptación académica siguen pendientes. La relación de afectados no se expone por HTTP por decisión del responsable.

## Día 3 · T16 · Tablero operativo — PARCIAL, 11/12/2026

Checkpoint local T16: `17b85bb05e29e15e4d3a7e5f55977ece5afa59dc`. Este registro del hash es posterior al commit y queda sin confirmar.

El responsable aceptó T15 `30896a55f961bef05acf8bc79816d40824cbb7b6` y autorizó T16/G-BASE/G-UI. Aprobó ampliar EP-19 con DTO existentes, conflictos mínimos `{roomId,code}` y metadatos `page/pageSize/total`; autorizó consultas por lote en Reservations y de horas históricas en Website. La relación incidencia–reserva permanece en PostgreSQL. Aceptación académica pendiente.

**EP-19 técnicamente verificado en backend local:** habitaciones paginadas y sus estados actuales, reservas previstas, estancias activas relevantes, tareas e incidencias abiertas y conflictos de la página, en una instantánea PostgreSQL `REPEATABLE READ` con `asOf` UTC. La fecha seleccionada afecta agenda y bloqueo por fecha, no la ocupación actual; el riesgo de estancia vencida usa la hora de salida de su política histórica. No se exponen nombres ni contactos de huéspedes, ni se calculan KPI de página como totales globales. Sin tablas nuevas ni Redis como fuente de estado.

En Windows, desde `backend`, base `30896a5`: `dotnet build --no-restore -v:q` sin errores ni advertencias; unitarias 51/51, arquitectura 10/10 e integración completa 28/28 con HTTPS, PostgreSQL 18.1 y Redis efímeros. Tras añadir aserciones de límite semiabierto y hora UTC se repitió el recorrido normal 1/1. La prueba de consultas por lote se repitió 1/1 con una y cuarenta estancias activas y políticas históricas distintas: igual número de consultas EF, sin N+1. No se ejecutó carga.

AT-RF-011 verificado en backend: habitación libre y pendiente de limpieza con reserva futura separada de la ocupación; después de check-in/out, limpieza y resolución, EP-19 reflejó los estados persistidos. Se comprobaron ADMIN/RECEPTIONIST, 401/403, filtros/paginación, incidencias y bloqueos reales, límites de fecha, ausencia de contacto y salida vencida. El recorrido de check-in se ejecutó después de las 14:00 de Lima y verifica rechazo si se ejecuta antes. UI/E2E, T21/T22, RNF integrales y aceptación docente permanecen pendientes; no se ejecutó T17.

## Día 3 · T17 · Notifications — PARCIAL, 11/12/2026

Checkpoint local T17: `2883b221b4758258e37445949a32004b5ba8221a` · `feat: implement reliable notifications and event consumption`. Este registro y los cambios anteriores de STATUS permanecen sin confirmar.

El responsable autorizó T17, G-BASE y G-UI y reutilizó G-BD y ADR-005. Aceptó los incrementos técnicos de T04/T11–T15 para sus dependencias, manteniendo pendientes integrales. T16 sigue técnicamente verificada en backend y PARCIAL en aceptación integral; no se atribuye una aceptación nueva. Decidió usar exclusivamente eventos existentes: `ReservationConfirmed` para pago aprobado y `ReservationCancelled` para cancelación con reversión; sin eventos independientes de pago, reversión o mantenimiento planificado.

EP-52/53 implementados con sesión, propiedad, paginación/filtro, CSRF y primera lectura inmutable. Migración `20261212001300_Notifications` agrega avisos y consumo, unicidad evento/destinatario, FK y restricciones; desde vacío y base anterior reconstruida se conservaron eventos Outbox. El relay existente revalida cuentas activas y rol, registra consumo y avisos en una transacción y confirma después del commit. Eventos sin destinatarios elegibles quedan registrados. El procesamiento no modifica negocio.

En Windows desde `backend`, base `17b85bb`: compilación `dotnet build --no-restore -v:q` sin errores ni advertencias; unitarias 51/51 y arquitectura 10/10. Regresión integrada 30/30 antes de los últimos ajustes de pruebas; después, pruebas específicas 5/5 y 2/2, prueba HTTPS con cliente y reintento 1/1, pruebas de productores 4/4 y filtro operacional 5/5, con PostgreSQL 18.1 efímero. Se verificaron dos hosts, fallo inducido, rollback, reintento, reinicio y redelivery tras commit antes de ACK; SQL comprobó un aviso por evento/destinatario. HTTPS comprobó consulta propia, 404 ajeno, lectura idempotente, CSRF y paginación. AT-RF-030/031 tienen evidencia backend, no aceptación integral.

Productores reales comprobados en recorrido: confirmación por pago, cancelación con reversión y salida para ADMIN registrador; asignación y finalización para HOUSEKEEPING asignado; incidencia crítica para ADMIN; expiración del job y durante mantenimiento para ADMIN. Pruebas con host de fixture verificaron la emisión y consumo de expiraciones en pago, cancelación y creación de reserva para sus destinatarios. Una entrega sintética adicional comprobó CUSTOMER activo. Persisten frontend T20–T23, E2E y validación académica. No se ejecutó T18.

## Día 3 · T18 · Reporting — PARCIAL, 11/12/2026

Checkpoint local T18: `0613392a5b651d6d9ec0dd25f154012fb30c3b0f` · `feat: implement reporting analytics and audit queries`. Este registro y las anotaciones anteriores de STATUS permanecen sin confirmar.

El responsable aceptó el incremento T17, autorizó T18/G-BASE y reutilizó G-BD; aprobó G-OPS/H-04/H-06 y amplió el alcance de auditoría e implementaciones de consultas de Rooms, Reservations y Billing. La aprobación académica sigue pendiente. EP-54–57 están en desarrollo con filtros [desde,hasta), noche local cerrada, hechos históricos y caja simulada. Los hechos de habitaciones, estancias y caja se exponen por contratos de sus módulos y se combinan en PostgreSQL mediante tablas temporales bajo una transacción de lectura REPEATABLE READ. La auditoría nueva distingue operaciones y rechazos sin modificar entradas históricas.

En Windows, desde `backend`, base `2883b22`: `dotnet build --no-restore -v:q` sin errores ni advertencias; `dotnet test` de unitarias 51/51, arquitectura 10/10 e integración completa `--no-build --no-restore -v:q` 33/33 con HTTPS, PostgreSQL 18.1 y Redis efímeros. Las pruebas usan datos sintéticos e incluyen rol runtime restringido, 25 %, N/D, S/ 300 menos S/ 100, reversión posterior con neto negativo, altas/bajas, bloqueos y grupos sin duplicados. HTTPS verificó tarifa, rechazo, correlación y permisos; el recorrido operacional verificó acciones de Identity, Rooms, Reservations y Billing, y Website verificó sus acciones. Se comprobaron conservación de entrada histórica y rollback. AT-RF-032–035 tienen evidencia backend, sin aceptación integral.

Se corrigieron un fallo arquitectónico, una clasificación de ruta y una llamada con firma antigua; las pruebas indicadas corresponden a la versión corregida. Los informes no cambian los DTO EP-54–57: el total de reservas se obtiene sumando los grupos y el ingreso aprobado se presenta como bruto. E2E/frontend T21, medición formal T28 y confirmación docente permanecen pendientes; no se ejecutó T20.

## Día 3 · T20 · Portal cliente, reservas y pago — PARCIAL, 11/12/2026

Checkpoint local T20: `4cbadc2a57292deb1098eb899baa915390c4af9f`; este archivo conserva anotaciones previas y permanece fuera del commit.

El responsable aceptó el incremento T18 `0613392a5b651d6d9ec0dd25f154012fb30c3b0f`, autorizó T20/G-BASE/G-UI y reutilizó G-API/UI-H06/CR-02 y G-POL/DP-02–05. T19, T10–T12 y T17 aportan los incrementos técnicos necesarios; sus aceptaciones integrales y la confirmación docente siguen pendientes.

La SPA conserva el portal público y añade disponibilidad EP-31, cotización y política exacta EP-47, reserva EP-33, consulta propia EP-35/36, cancelación EP-37, pago/constancia EP-49–51 y avisos EP-52/53. Las mutaciones usan CSRF y K por intención; ante incertidumbre se consulta primero y se ofrece recuperar la misma operación con cuerpo y clave en memoria. Solo se conserva en `sessionStorage` un marcador sin datos privados: si se recarga y se pierde el contexto, se bloquea la nueva intención y se solicita conciliación manual. No se guarda el token de cotización ni datos de contacto en almacenamiento persistente. El contador es orientativo y el pago es exclusivamente simulado.

En Windows, desde `frontend`, base `0613392`: `npm run typecheck`, `npm run lint` y `npm run build` pasaron. `pwsh -NoProfile -File .\scripts\e2e-t20.ps1` ejecutó Playwright Chromium contra Vite/host HTTPS y PostgreSQL 18.1 efímero, con política sintética y `Billing:AcademicDemoEnabled=true` solo en el proceso de prueba: 13/13 pasaron; con el backend detenido pasó 1/1 adicional. No se inició Redis en este recorrido. Se verificaron registro y retorno, política exacta, reserva/pago aprobado y rechazado, constancia, aviso leído, cancelación y reversión, expiración, sesión revocada, 404 ajeno, solape, cambios de tarifa y de política con mismo importe, claves repetidas tras respuesta perdida, recarga incierta y teclado. Capturas reales a 360/768/1440 y de cotización/reserva en `docs/evidencias/t20/`.

Las primeras ejecuciones tuvieron fallos de sincronización, confianza del certificado temporal y una detención de Vite de causa no determinada; se corrigieron las comprobaciones y la última regresión pasó completa. UX-T04/05 y AT-X03/X07 tienen evidencia E2E local con datos sintéticos; accesibilidad integral, RNF, validación docente y paneles internos siguen pendientes. No se ejecutó T21.

## Día 3 · T21 · Frontend ADMIN — PARCIAL, 11/12/2026

El responsable aceptó el incremento local T20 `4cbadc2a57292deb1098eb899baa915390c4af9f`, autorizó T21/G-BASE/G-UI y reutilizó G-API. Las dependencias T19, T16, T17, T18, T08 y T07 cuentan con incrementos técnicos previos; sus aceptaciones integrales y la validación docente siguen pendientes.

Se añadieron rutas protegidas ADMIN y vistas para tablero paginado EP-19, usuarios EP-05–07, inventario EP-09–16, tarifas EP-42–46, Website EP-59–65, informes/auditoría EP-54–57, avisos EP-52/53 y consultas/acciones administrativas EP-26–30. Los estados actuales corresponden a la página, no a totales globales. Reportes diferencian ocupación histórica y pagos/reversiones simulados. Las operaciones con clave idempotente incierta requieren consulta y recuperación con la misma intención; al recargar se solicita conciliación manual.

Desde `frontend`, `npm run typecheck`, `npm run lint` y `npm run build` pasaron. `pwsh -NoProfile -File .\scripts\e2e-t21.ps1`: 3/3 Playwright Chromium con HTTPS, PostgreSQL 18.1 efímero y datos sintéticos; no se inició Redis. Se comprobó ADMIN, denegación de los otros tres roles, alta/activación/desactivación de personal y protección del último ADMIN, alta de tipo y habitación inspeccionada, tarifa base y rechazo de solape, foto/publicación, edición de portada, servicio, contacto y texto de política con reflejo público, informes con N/D y cero, listado de auditoría, aviso sintético marcado leído, conflicto de versión, foco de salto, programación de mantenimiento y ausencia de scroll horizontal a 360/768/1440. Capturas reales en `docs/evidencias/t21/`. La regresión T20 ejecutó 13/13 en línea y 1/1 sin backend; sus capturas previas se restauraron.

Las primeras ejecuciones detectaron un formato de importe incompatible y selectores/sincronización deficientes en pruebas; se corrigieron antes de la ejecución indicada. Quedan pendientes pruebas E2E detalladas de edición de roles, edición de tipos y habitaciones, cierre/resolución y recuperación incierta de operaciones, conflictos adicionales, auditoría filtrada, importes negativos y cifras históricas conocidas en UI, navegación/accesibilidad integral y RNF. Las revisiones históricas de textos no cuentan con endpoint público documentado. La aceptación académica permanece pendiente. No se cumplen aún todos los criterios técnicos solicitados: no se creó commit T21 ni se ejecutó T22.

### Validación complementaria T21 — incremento técnico local VERIFICADO

Checkpoint local T21: `d0f8b053e51f785f161e65844c678bcedcb5f3cd`; este archivo conserva anotaciones documentales previas y permanece fuera del commit.

Con base `4cbadc2`, `npm run typecheck`, `npm run lint` y `npm run build` pasaron después de la corrección. `pwsh -NoProfile -File .\scripts\e2e-t21.ps1`: 8/8 Playwright con HTTPS, backend real y PostgreSQL 18.1 efímero. Se comprobaron AT-RF-004, 007/008, 015, 032 y 033: cambio de rol, desactivación y acceso denegado, edición de inventario y rechazo de reducción/baja con compromiso confirmado, dos incidencias críticas, cierre de mantenimiento, pérdida de respuesta y reintento con la misma clave sin duplicado, y bloqueo tras revocación de sesión. En UI, dos habitaciones y cuatro noches elegibles con una ocupada dieron 25 %; se verificaron N/D, bruto S/ 300 y reversión S/ 100, y neto S/ -100 por reversión de un pago del periodo anterior. Los datos fueron sintéticos en PostgreSQL, sin sustituir respuestas. La regresión T20 pasó 13/13 con backend y 1/1 sin backend, con capturas en directorios temporales nuevos; se conservaron las anteriores.

La recuperación conserva el resultado incierto si un reintento recibe un rechazo y evita envíos simultáneos en el componente. UX-T01 y UX-T08 tienen evidencia local de vistas y publicación; UX-T09 tiene evidencia de periodos y valores reales; UX-T12 tiene evidencia parcial de errores, conflictos, permisos y conexión. UX-T03 y la validación integral de accesibilidad/regresión corresponden a T24; los RNF y la aceptación académica siguen pendientes. Redis no se inició en estos recorridos. No se ejecutó T22.

## Día 3 · T22 · Frontend recepción — incremento técnico local VERIFICADO, 12/12/2026

El responsable aceptó T21 `d0f8b053e51f785f161e65844c678bcedcb5f3cd`, autorizó T22/G-BASE/G-UI y reutilizó G-OPS, G-POL, G-API y CR-01/UI-H01. T19, T13–T17 y los servicios de reserva y pago cuentan con incrementos técnicos locales; su aceptación integral y la validación docente siguen pendientes.

Se implementaron vistas operativas compartidas para ADMIN y RECEPTIONIST: tablero paginado y estancias activas; búsqueda EP-32, cotización EP-48 y reserva EP-34; lista/detalle EP-35/36, cancelación/no-show EP-37/38, pago/constancia EP-49–51, ingreso/salida EP-40/41 y visualización de la tarea devuelta; limpieza EP-20/21 y candidatos mínimos EP-69; incidencias EP-25/26 y notificaciones EP-52/53. La excepción EP-39 se presenta solo a ADMIN y el servidor comprueba la incidencia. No se implementó el panel HOUSEKEEPING. Las operaciones con K conservan cuerpo y clave en memoria ante incertidumbre, exigen consulta previa y bloquean una nueva intención; tras recarga se requiere conciliación manual.

Desde `frontend`, `npm run typecheck`, `npm run lint` y `npm run build` pasaron. `pwsh -NoProfile -File .\scripts\e2e-t22.ps1`: 5/5 Playwright con HTTPS, backend real, PostgreSQL 18.1 efímero y datos sintéticos. El host de pruebas usa una copia temporal del backend y una extensión exclusivamente de pruebas que sustituye el reloj de estancia por las 14:30 de Lima; el test comprobó la cabecera de ese reloj. La política aprobada de 14:00 y el backend de producción no se modificaron. El reloj de no-show y demás operaciones continúa usando PostgreSQL. Para preparar la extensión: `dotnet restore .\Hv.T22.TestClock.csproj --source .` y `dotnet build .\Hv.T22.TestClock.csproj --no-restore -v:q`, desde `frontend/tests/t22-clock`.

El recorrido cubrió recepción, búsqueda, reserva presencial/telefónica, cotización y consentimiento, pago, ingreso/salida y tarea única, asignación/reasignación, versión obsoleta y rechazo de tarea iniciada, cancelación/reversión, no-show, bloqueo de ingreso, incidencia, notificaciones, recuperación de respuesta perdida con la misma clave, 403 para operaciones ADMIN y excepción ADMIN, teclado y 360/768/1440. Capturas reales en `docs/evidencias/t22/`; las primeras de tablero incluyen carga y las `tablero-legible-*` muestran datos. Regresiones: T21 8/8; portal/T20 13/13 y 1/1 sin backend, con capturas temporales. Algunas ejecuciones previas fallaron por selectores, fixture temporal incompatible y una terminación de Vite de causa no determinada; los resultados citados corresponden a las ejecuciones corregidas. No se inició Redis.

UX-T06 tiene evidencia local parcial del ciclo y de limpieza iniciada por API de prueba; su panel corresponde a T23. UX-T07 tiene evidencia parcial de permisos y UX-T12 de conflictos, denegaciones y conexión, sin certificar todos sus estados ni logout entre réplicas. Accesibilidad y regresión integral corresponden a T24; RNF y aceptación académica siguen pendientes. No se ejecutó T23.

Checkpoint local T22: `2aacffc985638d32ff20b8987681d7859fe0facb` · `feat: implement receptionist operational frontend`. Tras una primera denegación de la revisión automática por una instrucción anterior de no ejecutar T22, el responsable confirmó expresamente en conversación la autorización del commit; la repetición fue aceptada. Esta anotación conserva cambios documentales anteriores y permanece fuera del commit.

## Día 3 · T23 · Frontend limpieza — VERIFICADA técnicamente, 12/12/2026

G-BASE, G-UI, UI-H03 y UI-H05 autorizadas para T23; T22 aceptada con checkpoint comprobado. Panel móvil para tareas propias paginadas y detalle desde tarjeta, inicio y finalización, registro de incidencia y notificaciones propias; reutiliza sesión, CSRF, idempotencia y recuperación. EP-22 solo admite paginación; EP-23/24 no reciben versión y el conflicto validado corresponde a estado obsoleto. EP-25 permite severidad y descripción; EP-26 no autoriza a HOUSEKEEPING consultar incidencias. No se inventaron filtros, tipos ni endpoints.

Validación local real: `npm run typecheck`, `npm run lint` y `npm run build` aprobados; `scripts/e2e-t23.ps1` 1/1 con HTTPS y PostgreSQL efímero, usando reloj de estancia de fixture a las 14:30 de Lima. Comprueba check-out, asignación, usuario propio/ajeno, transiciones, 409, bloqueo de envío simultáneo, respuesta perdida y reintento con la misma clave, incidencia crítica, finalización sin retirar bloqueo, aviso y lectura, permisos y teclado. Capturas reales 360/768/1440 en `docs/evidencias/t23/`. Regresiones T22 5/5, T21 8/8, portal/cliente 13/13 y desconexión 1/1. Las dos primeras ejecuciones T23 fallaron por una espera y un selector de la prueba, corregidos antes del resultado citado; no se inició Redis.

UX-T01/02/06/07/11 y RF-013/014/031 tienen evidencia local parcial acorde al contrato; accesibilidad y regresión integrales corresponden a T24, y los RNF y la aceptación académica permanecen pendientes. No se ejecutó T24.

Checkpoint local T23: `8ccb6d4d8c988b594af6ae93a410e4a9a73b0c66` · `feat: implement housekeeping mobile frontend`. Esta anotación permanece fuera del commit junto con cambios documentales previos; la eliminación anterior de la imagen tampoco se incluyó.

## Día 4 · T24 · Regresión crítica, seguridad y QA UX — PARCIAL, 12/12/2026

El responsable aceptó T23 y autorizó T24/G-BASE, reutilizando G-POL/G-OPS/G-API/G-UI; los checkpoints de T18, T20–T23 están en el historial. La aceptación académica sigue pendiente. La matriz detallada y sus límites están en `docs/evidencias/t24/resultados.md`.

Compilación backend sin advertencias ni errores; 52/52 unitarias y 10/10 arquitectura. Frontend typecheck, lint y build pasaron. Playwright: portal/cliente 13/13 y desconexión 1/1, ADMIN 8/8, recepción 5/5 y limpieza 1/1; una primera corrida del portal tuvo timeout y se repitió correctamente. Se añadió y verificó búsqueda de fechas tras cancelación. Axe en cinco vistas y 360/768/1440 sin violaciones con vistas cargadas; revisión manual completa pendiente. T22/T23 usan reloj de estancia de fixture.

Dos corridas iniciales de integración 32/33: el fallo reproducido fue timeout de 2 s al esperar `/health/ready`. Se corrigió el reintento de esa prueba y la regresión completa posterior pasó 33/33. Cobertura combinada de líneas: implementación Identity 84,86 %, Rooms 60,30 %, Reservations 93,82 %, Billing 56,03 %; Domain Identity 42,31 %, Rooms 98,25 %, Reservations 100 %, Billing sin líneas instrumentables en esa carpeta. La medición tiene límites de instrumentación de procesos externos y procede de la corrida instrumentada 32/33; no acredita el umbral de dominio crítico. Se añadió una prueba de ámbito de cotización. No se declara la aceptación de los 38 AT ni de los seis E2E originales: faltan contrastes, accesibilidad manual y cobertura; AT-X08 corresponde a T25 y variantes de dos réplicas a T26. P1 diferido. Sin checkpoint T24 ni T25.

## Día 4 · T24-A · Continuación de QA — PARCIAL, 12/12/2026

El responsable autorizó continuar T24. Sesión única `dotnet-coverage` 17.14.1: 63/63 unitarias, 10/10 arquitectura, 33/33 integración; los procesos hijos incluyen `Api/Program.cs`. Después, 64/64 unitarias con prueba adicional de suma decimal. Cobertura del colector para implementación completa: Identity 96,03 %, Rooms 91,48 %, Reservations 85,99 %, Billing 85,47 %; ramas 80,20 %, 67,81 %, 66,29 % y 70,69 %, respectivamente. Son porcentajes de ensamblado, no prueba del umbral sobre dominio crítico distribuido. Detalle y limitaciones: `docs/evidencias/t24/t24-a/cobertura.md`.

`PricingTests` 1/1 verificó solape interior y rango contiguo; junto con la cotización de 100/150/100 acredita localmente AT-RF-026/027. El filtro de limpieza y pago 2/2 acredita AT-RF-012/013/028 con las aserciones de asignación, tiempos, repetición y pago concurrente. La matriz individual de 38 RF P0 conserva las demás filas parciales. E2E-03 tiene cancelación, una reversión SQL, fechas libres y denegación ajena; las otras cinco filas mantienen pendientes. ADMIN 8/8, recepción 5/5, limpieza 1/1, portal/cliente 13/13 y desconexión 1/1. Se corrigieron tabla ADMIN móvil y Escape/foco del menú de personal; test específico 1/1. Se corrigió el reloj de estancia del fixture T22/T23, que podía quedar antes de una incidencia creada después de las 14:30; la primera regresión T22 falló 4/5 y la repetición pasó 5/5, T23 1/1. La primera consulta E2E de reversión falló al extraer `pago` como ID; corregida y repetida.

Pendiente: contraste individual de los demás AT-RF y cinco E2E, inventario y medición exhaustivos del dominio crítico, revisión visual humana y accesibilidad integral; AT-X08 T25 y variantes dos réplicas T26. P1 diferido, aceptación académica y RNF operativos pendientes. Sin checkpoint T24 ni ejecución T25.

## Día 4 · T24-B · Demostración local — PARCIAL, 12/12/2026

El responsable autorizó una demostración persistente local y la carga sintética. PostgreSQL, Redis, API HTTPS y frontend HTTPS están activos en loopback; base exclusiva `hv_academic_local`, volumen nuevo de Docker, 7 esquemas y migraciones existentes. Portal `https://127.0.0.1:60421/`; API `https://127.0.0.1:60420/health/ready`; PostgreSQL `127.0.0.1:60418` con usuario de consulta `hv_demo_viewer`. Certificado autofirmado; credenciales cifradas por usuario de Windows y recuperables mediante el script local. Los datos, roles, reportes, imágenes y persistencia tras reinicio se verificaron; usuario de pgAdmin sin escritura.

Conteos reales: 5 tipos, 25 habitaciones publicadas y 25 ilustraciones, 5 tarifas base y 5 festivas, 4 usuarios, 5 reservas, 4 pagos simulados, 1 reversión, 2 estancias de hoy, 1 tarea, 1 incidencia, 1 bloqueo, 9 avisos y 3 servicios. Una pendiente vence automáticamente a los 15 minutos. La estancia activa y la finalizada son actuales; no se sembró historial de días anteriores. Guía de revisión humana: `docs/evidencias/t24/guia-revision-manual.md`; resultados: `docs/evidencias/t24/t24-b/resultado.md`.

Se observó 503 al cancelar porque `SELECT FOR UPDATE` sobre pagos exige privilegio UPDATE que la migración no concede. Solo en esta base se concedió `UPDATE(id)` a `hv_runtime`; se verificó el bloqueo y que el trigger de inmutabilidad aún rechaza actualizaciones. La solución general y su regresión quedan pendientes. La revisión visual y funcional humana, historial sintético coherente y pendientes previos de T24/T24-A permanecen abiertos. T25 no ejecutada; sin checkpoint.

## P24-B1 · Portal visitante y CUSTOMER · Verificación local

El 12/12/2026 se rediseñaron el portal T19 y las vistas CUSTOMER T20 con la referencia del visitante. La demo persistente sirve la portada y 25 fotografías ilustrativas administradas. Se verificaron siete anchos, 13/13 E2E en línea, 1/1 sin backend, typecheck, lint y build. Axe terminó con cero infracciones en 12 combinaciones de vista y ancho. La revisión personal, la accesibilidad integral y la aceptación académica siguen pendientes. T24 y T24-A conservan su estado PARCIAL. [Comparación, capturas y resultados](docs/evidencias/t24/rediseno-portal/revision.md).

## P24-B2 · Panel de recepción · Verificación local

El 12/12/2026 se verificó el rediseño RECEPTIONIST con los contratos T22 y la demo persistente. El resumen usa la fecha de Lima, todas las páginas necesarias del inventario y las estancias y el contador de avisos propios. Typecheck, lint y build pasaron. T22 pasó 5/5 en el entorno efímero y se comprobaron los componentes compartidos de tres roles en la demo. Siete anchos de tablero sin desbordamiento de página y siete combinaciones de vista y ancho sin hallazgos de axe. La revisión humana y los pendientes técnicos de T24/T24-A siguen abiertos. [Comparación y evidencias](docs/evidencias/t24/rediseno-recepcion/revision.md).

## P24-B3 · Panel del administrador · Verificación local

El 12/12/2026 se verificó el rediseño ADMIN en ocho resoluciones, con contraste de los importes frente a la API y navegación por teclado. La regresión final pasó 9/9 en el entorno efímero. Typecheck, lint y build pasaron. T24 y T24-A continúan en estado PARCIAL y queda pendiente la aceptación visual del responsable. [Comparación, capturas y resultados](docs/evidencias/t24/rediseno-admin/revision.md).

## P24-B4 · Panel de Limpieza · Verificación local

El 12/12/2026 se verificó el panel HOUSEKEEPING en ocho resoluciones. Los indicadores se contrastaron con las tareas propias. Pasaron typecheck, lint, build, T22 (5/5), T23 (1/1) y dos recorridos de accesibilidad de T24. Se comprobó la navegación por teclado y el registro de incidencias con una tarea abierta. La aceptación visual del responsable sigue pendiente y T24 permanece PARCIAL. [Comparación, capturas y resultados](docs/evidencias/t24/rediseno-limpieza/revision.md).

## T24 · Flujo integral de limpieza

Se verificó la misma estancia desde el check-out hasta la finalización de limpieza, la supervisión y la inspección administrativa. PostgreSQL confirmó una tarea, un evento de finalización y la conservación de la reserva futura. Se corrigió la pérdida del nombre del responsable al cambiar de página en EP-69. Pasaron el escenario principal, dos regresiones de T22, una de T23 y seis pruebas de integración. [Informe y evidencias](docs/evidencias/t24/flujo-limpieza/informe.md). T24 continúa PARCIAL.

## P24-C2 · Consolidación de T24

**PARCIAL · 13 de diciembre de 2026.** Pasaron 64 unitarias, 10 de arquitectura, 33 de integración y 30 Playwright distintas tras los reintentos documentados. El dominio crítico obtuvo 1.567/1.670 líneas (93,83 %) incluyendo el host. Axe registró cero infracciones en 20 combinaciones. Se corrigió el permiso mínimo para cancelar reservas pagadas con el rol de ejecución en bases nuevas.

Están acreditados 38/38 AT-RF y 6/6 E2E en su variante local, y 37/38 y 5/6 con todas las cláusulas originales. La invalidación de RF-037/E2E-05 corresponde a T25. Los bloqueos técnicos locales son la evidencia exhaustiva por mutación de AT-NF-01 y el cotejo de operaciones, seguridad y errores con OpenAPI de AT-NF-11. Queda pendiente la revisión visual personal. No se creó checkpoint. [Informe, matrices, ejecuciones y guía](docs/evidencias/t24/p24-c2/informe.md).

## P24-C3 · Seguridad y OpenAPI — PARCIAL, 13/12/2026

Se inició la matriz contractual: 36 mutaciones P0 (2 anónimas y 34 protegidas), pendiente de contraste exhaustivo con rutas y casos. EP-62 amplió las comprobaciones de 401, 403, CSRF ausente y ausencia de altas; la prueba correspondiente pasó 1/1. Tres pruebas existentes de reservas, limpieza y notificaciones pasaron 3/3; arquitectura 10/10 con compilación existente. No se acredita el 100 % de mutaciones ni se generó el contrato OpenAPI: AT-NF-01 y AT-NF-11 siguen PARCIALES. No hay checkpoint. [Alcance, comandos y pendientes](docs/evidencias/t24/p24-c3/informe.md). Se conservan para T25 Redis y AT-X08, para T26 las variantes de dos réplicas y para revisión humana la aceptación visual; RNF operativos y aceptación docente pendientes.

## P24-C4 · OpenAPI — PARCIAL, 13/12/2026

Se generó un borrador OpenAPI mediante ASP.NET Core 10 y se compararon las rutas registradas con LLD: 66 operaciones P0 y cuatro rutas de infraestructura, sin diferencias de ruta o método. La comprobación de completitud detecta 65 respuestas sin esquema tipado; faltan además cotejos de parámetros y errores. El lector y las reglas predeterminadas de Microsoft aceptaron el JSON en una prueba 1/1. AT-NF-11 sigue PARCIAL. Arquitectura 10/10, documentación dinámica disponible solo en Development y loopback; Production devolvió 404. No hay checkpoint. [Informe](docs/evidencias/t24/p24-c4/informe.md).

## P24-C4-A · OpenAPI — PARCIAL, 13/12/2026

Se generaron esquemas tipados de éxito para las 66 operaciones (EP-04 sin cuerpo), se añadieron parámetros y errores comunes y se reforzó el cotejo automatizado: rutas 66/66, completitud estructural y validación OpenAPI aprobadas; pruebas específicas 2/2 y arquitectura 10/10. Sigue pendiente la revisión integral de parámetros, nulabilidad y errores por operación; AT-NF-11 permanece PARCIAL y no hay checkpoint. El extractor anterior sobrescribió dos capturas generadas no confirmadas de P24-C4; ahora escribe en P24-C4-A. [Informe](docs/evidencias/t24/p24-c4-a/informe.md).

## P24-C4-B · Cotejo semántico OpenAPI — PARCIAL, 13/12/2026

Se acreditaron EP-03/05/68/69: 4/66 (6,06 %). Identity sigue parcial; 62 operaciones requieren cotejo integral. Se corrigieron descripciones LLD vacías, 401/429 de login y la documentación de cookies CSRF/sesión; controles específicos, comparación de rutas, completitud estructural y validación OpenAPI 2/2 aprobados. AT-NF-11 y T24 continúan PARCIALES. Las dos capturas originales de P24-C4 sobrescritas durante P24-C4-A no se recuperaron. [Matriz y evidencias](docs/evidencias/t24/p24-c4-b/informe.md).

Checkpoint local parcial P24-C4-B: `4cd3b71cdebf9d6f7aa854dc7c332efdee1234e5` · `docs: consolidate and validate MVP OpenAPI contracts`. Esta anotación permanece sin confirmar junto con los cambios anteriores de STATUS.md; el commit no acredita el cierre de AT-NF-11 ni de T24.

## P24-C5 · Planificación de OpenAPI, 13/12/2026

El responsable reprogramó para T27 el cotejo semántico pendiente de 62 operaciones OpenAPI. AT-NF-11 sigue PARCIAL; se conservan los requisitos normativos y las dependencias existentes. Esta decisión no autoriza por sí sola T25 ni T27 y no cierra T24.

## P24-C5 · Seguridad local — PARCIAL, 13/12/2026

Se acreditaron 7/34 mutaciones (EP-04/06/07/10/11/13/14) con PostgreSQL efímero, HTTPS, autenticación real y `hv_runtime`: 401 anónimo con CSRF válido, roles denegados aplicables, CSRF ausente/inválido, SQL sin cambios indebidos y casos positivos; logout propio de los cuatro roles y revocación. Prueba ampliada 1/1. Quedan 27 mutaciones, lecturas por recurso y variantes de dos réplicas sin acreditar; AT-NF-01 y T24 siguen PARCIALES. [Matriz y resultados](docs/evidencias/t24/p24-c5/informe.md).

Checkpoint local parcial P24-C5: `3a59ac304db2e179236475d16843864916cbc34a` · `test: verify MVP authorization and security controls`. Conserva el checkpoint OpenAPI anterior. Esta anotación y la planificación T27 permanecen sin confirmar en STATUS.md junto con cambios preexistentes; AT-NF-01, AT-NF-11 y T24 continúan PARCIALES.

## P24-D · Seguridad local — PARCIAL

EP-60 y EP-64: prueba ampliada de roles, sesión real, CSRF y filas de negocio pasó 1/1 en PostgreSQL efímero. Las 27 mutaciones conservan pendientes de verificación exhaustiva, incluidos efectos secundarios; también faltan lecturas por recurso y aceptación integral. T24 y AT-NF-01 siguen PARCIALES. Ver `docs/evidencias/t24/p24-d/informe.md`.

## P24-D1 · Autorización y propiedad de recursos — PARCIAL

Las 27 mutaciones pendientes se ejercitaron con sesiones reales. En 26 se verificaron los éxitos y rechazos aplicables. EP-40 devolvió 409 antes de las 14:00 de Lima para ambos roles permitidos. Su regresión con reloj controlado acredita el ingreso, y queda pendiente recibir 200 con cookie real en el host normal. Se verificaron diez lecturas, incluidos reserva, pagos, tareas asignadas y avisos propios. T24 y AT-NF-01 siguen PARCIALES. [Matriz por endpoint y resultados](docs/evidencias/t24/p24-d1/informe.md).

## P24-D2 · Réplicas y criterios restantes — PARCIAL

La prueba HTTPS ampliada pasó 1/1 con dos procesos y PostgreSQL efímero. Comprobó continuidad y revocación de sesión, rechazo por rol y CSRF en la segunda réplica. Faltan Nginx y variantes entre propietarios y roles. EP-40 positivo con cookie real, revisión humana y cotejo semántico OpenAPI siguen pendientes. [Evidencia y alcance](docs/evidencias/t24/p24-d2/informe.md).

## T25 · Inicio local autorizado — EN CURSO, 13/12/2026

El responsable autorizó T25 local y aprobó una excepción limitada a la dependencia T24→T25, manteniendo T24 PARCIAL. T04 está verificada; se reutilizan G-BASE y G-UI previamente autorizadas para el trabajo local, y ADR-007 fue aprobado técnicamente con G-BD en T02 condicionado al spike. No se aprueban AT-NF-01/11 ni el despliegue. Persisten 27 mutaciones, lecturas por recurso, 62 cotejos semánticos de OpenAPI para T27, variantes de dos réplicas y revisión visual humana. T25 se ejecutará con entornos efímeros, no la demo persistente.

## T25 · Avance local — PARCIAL, 13/12/2026

Se implementó caché versionada de contenido público y servicios con PostgreSQL como autoridad, TTL 600/900 s, invalidación por outbox tras commit y fallback ante Redis. Prueba local de integración 1/1, outbox 1/1 y arquitectura 10/10 aprobadas; compilación y typecheck correctos. La medición exploratoria y sus límites constan en `docs/evidencias/t25/informe.md`. Catálogo, expiración real, concurrencia entre réplicas y Lighthouse siguen pendientes; AT-NF-08, AT-NF-10 y AT-X08 no se declaran aprobados. T24 sigue PARCIAL y la excepción autorizada concierne solamente a su dependencia para iniciar T25.

## P25-A · Catálogo Redis — PARCIAL, 13/12/2026

Caché versionada del catálogo Rooms/Billing con TTL 300 s, invalidación postcommit y fallback; pruebas locales de hit/miss, expiración inducida, rollback y carrera de tarifa aprobadas. AT-NF-08/10 siguen PARCIALES y AT-X08 PENDIENTE; faltan confirmaciones con datos antiguos, Lighthouse, E2E-05 con Redis y variantes de T26/CDN T29. Ver `docs/evidencias/t25/p25-a/informe.md`. T25 y T24 permanecen PARCIALES.

Checkpoint parcial P25-A: `1cc29faab8501f5a89ab965d6bc6ca05bd7c0c17`; T25 permanece PARCIAL y se conservan los cambios de seguimiento sin confirmar.

## P25-B · Redis y frontend — PARCIAL, 13/12/2026

AT-X08 local verificado 1/1 con reserva, pago simulado, caché antigua, caída y recuperación; RF-037/E2E-05 con Redis verificados localmente en navegador/API y SQL. Lighthouse móvil 12.8.2: LCP 5.946,625 / 5.951,277 / 5.849,762 ms, mediana 5.946,625 ms: no cumple 2.500 ms. AT-NF-08/10 y T25 permanecen PARCIALES; variantes de dos réplicas T26 y CDN T29 pendientes. T24 y sus pendientes conservan su estado. Ver `docs/evidencias/t25/p25-b/informe.md`.

Checkpoint P25-B: `7117bfe63695effbe39cdab9ccc73e5585744c78`; T25 continúa PARCIAL y el seguimiento compartido permanece sin confirmar.

## P25-C · LCP e invalidación — PARCIAL, 13/12/2026

Preload temprano de portada; Lighthouse móvil mediana 5.789,499 ms frente a 5.946,625 ms previos: objetivo 2.500 ms incumplido, con retraso de render residual. Fallo selectivo de invalidación Redis y reintento persistente outbox verificados 1/1; versión vigente conservada. Build, typecheck, lint y prueba focalizada frontend correctos. AT-NF-08/10 y T25 siguen PARCIALES; réplicas T26 y CDN T29 pendientes. Ver `docs/evidencias/t25/p25-c/informe.md`.

Checkpoint parcial P25-C: `1e2bcb44ca5fbad775b5af9cd7d5c2e1a8a90736`; T25 continúa PARCIAL y el seguimiento compartido permanece sin confirmar.

## T26 · Inicio local autorizado — EN CURSO, 13/12/2026

El responsable autorizó T26 local con excepción exclusiva T25→T26. T02 está VERIFICADA; G-BASE tiene aceptación técnica local previamente registrada y G-BD fue aprobada técnicamente con spike T02 aceptado. La validación académica y G-DEP no se presumen aprobadas. T24 y T25 permanecen PARCIALES; no se autoriza despliegue público. Se conserva el checkpoint P25-C `1e2bcb44ca5fbad775b5af9cd7d5c2e1a8a90736`.

## T26 · Infraestructura local — PARCIAL/BLOQUEADA, 13/12/2026

Compose, Dockerfiles, Nginx y procedimientos de backup/restore preparados; validación estructural, sintaxis, PFX inválido y simulación de backup aprobadas. El build Docker falla con almacenamiento de solo lectura y C: casi lleno. No se arrancó el stack ni se ejecutaron AT-NF-06/13, sesiones cruzadas, failover o restore real; no se acredita ARM64 ejecutado. T24/T25 siguen parciales. Ver `docs/evidencias/t26/informe.md`.

Checkpoint parcial T26: `dac5d1dd16b188808391c8fe8e7bf1036d6e34a3`; build y verificaciones reales bloqueados por almacenamiento Docker, seguimiento compartido sin confirmar.

## P26-B · BLOQUEADA preventivamente, 13/12/2026

Docker respondió y una escritura en contenedor aislado funcionó, pero C: descendió de 4.027.494.400 a 1.146.814.464 bytes libres; se interrumpieron las compilaciones antes de terminar para evitar llenar el disco. El error previo de solo lectura no se reprodujo. Stack, pruebas reales, corrección del cifrado y recuperación no ejecutados; ARM64 solo declarado. No se tocaron la demo ni recursos existentes. Detalle y comandos: `docs/evidencias/t26/p26-b/informe.md`. Se conserva `dac5d1dd16b188808391c8fe8e7bf1036d6e34a3`; sin nuevo checkpoint.

## P26-B · Continuación PARCIAL, 13/12/2026

Con espacio recuperado se compilaron imágenes y levantaron seis servicios aislados; APIs, postgres, redis y nginx saludables, migrador con salida 0. Se verificaron 20 solicitudes 10/10, failover puntual en 9,117 s, gzip, backups OpenPGP autenticados, rechazo de alteraciones y dos restauraciones reales con imagen sintética y lecturas HTTP. El puerto del Compose original precisó una red temporal adicional y registro devolvió HTTP 500; sesiones/Redis cruzados y exclusión concurrente del migrador siguen pendientes. Restore 47,21 s no incluye disponibilidad integral; RPO/RTO y AT-NF-06/13 siguen PARCIALES. Lighthouse móvil mediana 4.591,51 ms, dataset distinto de P25-C. Advertencia NU1903 de severidad alta en Microsoft.OpenApi 2.0.0; ARM64 sin ejecutar. Evidencia: `docs/evidencias/t26/p26-b/informe.md`.

Checkpoint local parcial P26-B: `00b1c8f55c077198b442177e622b330884b85500` (`test: validate Docker replicas and backup recovery`). Contiene scripts, README y evidencia P26-B; STATUS y seguimiento SDD compartidos permanecen sin confirmar para preservar cambios anteriores.

## P26-C · PARCIAL, 13/12/2026

CSRF 500 corregido procesando esquema reenviado solo por Nginx confiable; Compose publica loopback con acceso aislado y health PostgreSQL por TCP. Registro/login, sesión y revocación cruzadas, Redis y AT-X12 verificados en dos réplicas. Migradores compitieron por lock; una prueba larga agotó timeout y una repetición terminó 0/0. Microsoft.AspNetCore.OpenApi 10.0.16 resuelve Microsoft.OpenApi 2.13.0; auditorías API/integración sin vulnerabilidades, OpenAPI 2/2 y arquitectura 10/10. Recuperación integral 72,89 s con dataset reducido, login e imagen reales; RPO operativo sin acreditar. Rotación PFX falló para sesión anterior y sigue pendiente. AT-NF-06/13 PARCIALES; concurrencia de reservas/pagos en Docker pendiente. Ver `docs/evidencias/t26/p26-c/informe.md`.

Checkpoint parcial P26-C: `5988bb6e2a0eb6844f81b094e3984ab1c7e71773` (`fix: stabilize replicated infrastructure and remediate security dependency`). STATUS y seguimiento SDD compartidos permanecen sin confirmar junto con los cambios preexistentes.

## P26-D · PARCIAL, 13/12/2026

Rotación PFX con histórico y clave nueva verificada en ambas réplicas; certificados inválidos rechazados y sesión revocada. Reservas 10×2 y 1×20, pagos y reversión/idempotencia pasaron en Docker tras corregir manejo de 55P03 envuelto; primera ejecución registró errores 500 y se conserva. HTTPS/CSRF 1/1 y cookies verificadas; migrador con timeout controlado bloqueó APIs. Backup manual y previo a migración verificaron integridad; RTO P26-C 72,89 s conservado. Temporizador diario preparado pero no ejecutado: revisión automática rechazó tarea temporal de Windows. RPO operativo y AT-NF-06/13 siguen PARCIALES. Ver `docs/evidencias/t26/p26-d/informe.md`.

Checkpoint parcial P26-D: `7a7f75535c3b6a37b232671a4a8ee48ea64e3e2d` (`fix: verify certificate rotation and replicated transaction consistency`). STATUS y seguimiento SDD compartidos permanecen sin confirmar con cambios preexistentes.

## P26-E · PARCIAL, 14/12/2026

Dos tareas únicas temporales se ejecutaron y eliminaron; no quedaron sus workers ni shells de backup observables. La primera creó una copia con 11 archivos autenticados y dump legible, pero el arnés informó salida 1 por tratamiento de stderr de PowerShell; la segunda terminó `0xC000013A` sin copia ni causa determinada. Programación local y logs operativos no verificados como exitosos; RPO operativo Oracle Cloud y AT-NF-13 siguen PARCIALES. Evidencia: `docs/evidencias/t26/p26-e/informe.md`; se conserva checkpoint `7a7f75535c3b6a37b232671a4a8ee48ea64e3e2d`.
