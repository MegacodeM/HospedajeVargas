# P24-D1 · Autorización HTTP y acceso por recurso

Base local `566f8d90e5df72d782ea6a0c82d7019b8a7d9219`. T24 y AT-NF-01 permanecen PARCIALES. La matriz aplica RNF-01 a las operaciones pendientes del contrato LLD-01. El prefijo de las rutas es `/api/v1`.

## Matriz de mutaciones

En cada fila se ejecutan el caso anónimo con CSRF válido (401), cada rol no permitido (403) y el actor autorizado con CSRF ausente e inválido (400). Los roles prohibidos son los restantes entre ADMIN, RECEPTIONIST, HOUSEKEEPING y CUSTOMER. Las tres variantes recorren los roles permitidos. La columna HTTP muestra la respuesta observada con sesión autorizada, token válido y datos sintéticos.

| EP | RF | Método y ruta | Rol y alcance permitido | HTTP | Caso específico |
|---|---|---|---|---|---|
| EP-15 | RF-009 | `PUT /admin/rooms/{id}/photo` | ADMIN | 200 | Archivo y fila de foto |
| EP-16 | RF-009 | `PUT /admin/rooms/{id}/publication` | ADMIN | 200 | Visibilidad pública antes y después |
| EP-21 | RF-012 | `PUT /operations/cleaning-tasks/{id}/assignee` | ADMIN/RECEPTIONIST | 200 | Asignación al trabajador |
| EP-23 | RF-013 | `POST /housekeeping/tasks/{id}/start` | HOUSEKEEPING asignado | 200 | Otro trabajador recibe 404 |
| EP-24 | RF-013 | `POST /housekeeping/tasks/{id}/complete` | HOUSEKEEPING asignado | 200 | Otro trabajador recibe 404 |
| EP-25 | RF-014 | `POST /operations/rooms/{id}/incidents` | ADMIN/RECEPTIONIST o HOUSEKEEPING asignado | 201 | Tarea ajena recibe 404 para limpieza |
| EP-28 | RF-015 | `POST /admin/rooms/{id}/maintenance` | ADMIN | 201 | Bloque del cuarto |
| EP-29 | RF-015 | `POST /admin/incidents/{id}/resolve` | ADMIN | 200 | Incidente crítico abierto |
| EP-30 | RF-015 | `POST /admin/maintenance/{id}/close` | ADMIN | 200 | Bloque de mantenimiento abierto |
| EP-33 | RF-017 | `POST /reservations` | CUSTOMER propio | 201 | Propietario persistido igual a la sesión |
| EP-34 | RF-018 | `POST /operations/reservations` | ADMIN/RECEPTIONIST | 201 | Reserva presencial |
| EP-37 | RF-022 | `POST /reservations/{id}/cancel` | ADMIN/RECEPTIONIST o CUSTOMER propio | 200 | Cliente ajeno recibe 404 |
| EP-38 | RF-022 | `POST /operations/reservations/{id}/no-show` | ADMIN/RECEPTIONIST | 200 | Reserva confirmada vencida para ingreso |
| EP-39 | RF-022 | `POST /admin/reservations/{id}/critical-cancellation` | ADMIN | 200 | Incidente que afecta a la reserva |
| EP-40 | RF-023 | `POST /operations/reservations/{id}/check-in` | ADMIN/RECEPTIONIST | 409 | Parcial. Ambos roles reciben 409 antes de las 14:00. Pendiente 200 con cookie real |
| EP-41 | RF-024 | `POST /operations/reservations/{id}/check-out` | ADMIN/RECEPTIONIST | 200 | Estancia abierta y tarea generada |
| EP-43 | RF-025 | `PUT /admin/room-types/{id}/base-rate` | ADMIN | 200 | Tarifa del tipo de habitación |
| EP-45 | RF-026 | `POST /admin/rates/festive` | ADMIN | 201 | Alta de tarifa fechada |
| EP-46 | RF-026 | `PATCH /admin/rates/festive/{id}` | ADMIN | 200 | Versión de tarifa existente |
| EP-49 | RF-019, RF-028 | `POST /reservations/{id}/payments` | ADMIN/RECEPTIONIST o CUSTOMER propio | 201 | Cliente ajeno recibe 404 |
| EP-53 | RF-031 | `PUT /me/notifications/{id}/read` | Autenticado propio | 200 | Cada rol puede marcar su aviso. Los demás destinatarios reciben 404 |
| EP-60 | RF-037 | `PUT /admin/website/general` | ADMIN | 200 | Fila, versión de proyección, auditoría y evento con entrega |
| EP-61 | RF-037 | `PUT /admin/website/cover` | ADMIN | 200 | Portada raster con versión |
| EP-62 | RF-038 | `POST /admin/website/services` | ADMIN | 201 | Alta de servicio |
| EP-63 | RF-038 | `PATCH /admin/website/services/{id}` | ADMIN | 200 | Publicación de servicio |
| EP-64 | RF-038 | `PUT /admin/website/contact` | ADMIN | 200 | Fila, versión de proyección, auditoría y evento con entrega |
| EP-65 | RF-039 | `PUT /admin/website/policy-text` | ADMIN | 200 | Texto bajo revisión vigente |

Tras cada rechazo de autorización o CSRF se compara el estado persistente de negocio de Rooms, Reservations, Billing y Website, incluidos historiales, versiones y eventos outbox. También se comparan auditorías de éxito, registros de idempotencia, avisos marcados como leídos y contenido de los archivos multimedia. La comparación excluye los cambios asíncronos en entregas, altas de avisos por eventos previos, actividad de sesión y auditoría de rechazos. Se revisan la forma de la respuesta de error y la ausencia de los correos sintéticos. EP-60 y EP-64 también comprueban el cambio de la fila principal y su versión, el avance de la proyección pública y el evento asociado a auditoría y entrega.

## Lecturas ejecutadas

| EP | Acceso comprobado |
|---|---|
| 18 | Anónimo recibe 404 antes de publicar la habitación y 200 con la habitación correcta después. |
| 20, 26 | ADMIN y RECEPTIONIST ven la tarea y la incidencia. Anónimo 401, CUSTOMER y HOUSEKEEPING 403. |
| 22 | La tarea figura para el trabajador asignado y falta para el segundo trabajador. La proyección expone únicamente campos de tarea. Los otros roles reciben 403. |
| 27 | ADMIN ve el bloqueo de la habitación. Anónimo 401 y los otros tres roles 403. |
| 35 | El cliente ve su reserva y queda fuera la presencial ajena. Un segundo cliente tampoco ve la primera. ADMIN y RECEPTIONIST ven ambas. |
| 36, 50, 51 | Propietario, ADMIN y RECEPTIONIST ven reserva y pagos. Otro cliente recibe 404 y HOUSEKEEPING recibe 403. Un pago consultado bajo otra reserva recibe 404 incluso para el personal autorizado. |
| 52 | Cada uno de los cuatro roles ve su aviso. Se comprueba su ausencia en las listas de los demás actores y de un segundo cliente. |

## Ejecución y límite horario

El 15/12/2026 se compiló el candidato con 0 errores y 0 advertencias. La ejecución final registró 5 aprobadas, 0 fallidas y 0 omitidas en 1 min 49 s. Incluye tres variantes de la matriz y dos regresiones de Identity y estancia. Resultado por operación: 26 mutaciones verificadas y una parcial (EP-40), además de diez lecturas verificadas. Se preservó el TRX local fuera del checkpoint.

Durante la preparación hubo ejecuciones fallidas por el directorio de medios ausente, la hora inicial incorrecta de la política del fixture y una expectativa de auditoría genérica. La expectativa final verifica individualmente `WEBSITE_GENERAL_UPDATE` y `WEBSITE_CONTACT_UPDATE`. Las correcciones se limitaron a las pruebas. No se identificaron defectos de autorización en las rutas ejercitadas.

Windows, .NET 10, host HTTPS con cookies y CSRF reales, PostgreSQL 18.1 con rol de aplicación `hv_runtime` y Redis 8.2.3 en contenedores efímeros. Las variantes 0, 1 y 2 ejecutan la misma matriz cambiando el actor autorizado. Cada variante cuenta como una prueba xUnit.

Antes de las 14:00 de Lima, EP-40 llega a la regla de negocio con ADMIN y RECEPTIONIST y devuelve 409. En esa franja se prepara en PostgreSQL una estancia abierta para verificar EP-41 y limpieza de forma independiente. La regresión de estancia obtiene un 200 con reloj controlado y autenticación propia de su fixture. Para acreditar el 200 con las cookies del host normal queda ejecutar la matriz después de la apertura, dentro del mismo día local.

Desde `backend`, compilar con `dotnet build tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore -v:q -m:1`. Ejecutar la matriz con `dotnet vstest tests/IntegrationTests/bin/Debug/net10.0/Hv.IntegrationTests.dll "--TestCaseFilter:FullyQualifiedName~P24D1_authorization"`. Las regresiones relacionadas son `P24C5_Identity_and_inventory_enforce_roles_csrf_and_revocation_with_runtime_role` y `StayTests.Check_in_and_checkout_are_atomic_and_preserve_the_price`.
