# Matriz consolidada de mutaciones P0 · P24-C5

Solo se acreditan filas comprobadas con PostgreSQL efímero, HTTPS y hv_runtime. Los roles denegados usan solicitudes válidas y token CSRF válido; la integridad se coteja tras cada rechazo.

| Endpoint | Rol | Autenticación | Propiedad | CSRF | Integridad | Resultado | Evidencia |
|---|---|---|---|---|---|---|---|
| EP-04 `POST /auth/logout` | Todos los roles; sin rol prohibido | 401; 204 cuatro roles | Sesión propia y revocación DB | Ausente/inválido: 400 | Sesión activa sin revocar ante rechazo; revocada tras éxito | VERIFICADA local | identity-inventario.txt |
| EP-06 `POST /admin/users` | ADMIN; otros tres: 403 | Anónimo: 401; ADMIN: 2xx | No aplica | Ausente/inválido: 400 | SQL: ningún alta indebida o fila intacta tras rechazo | VERIFICADA local | identity-inventario.txt |
| EP-07 `PATCH /admin/users/{id}` | ADMIN; otros tres: 403 | Anónimo: 401; ADMIN: 2xx | No aplica | Ausente/inválido: 400 | SQL: ningún alta indebida o fila intacta tras rechazo | VERIFICADA local | identity-inventario.txt |
| EP-10 `POST /admin/room-types` | ADMIN; otros tres: 403 | Anónimo: 401; ADMIN: 2xx | No aplica | Ausente/inválido: 400 | SQL: ningún alta indebida o fila intacta tras rechazo | VERIFICADA local | identity-inventario.txt |
| EP-11 `PATCH /admin/room-types/{id}` | ADMIN; otros tres: 403 | Anónimo: 401; ADMIN: 2xx | No aplica | Ausente/inválido: 400 | SQL: ningún alta indebida o fila intacta tras rechazo | VERIFICADA local | identity-inventario.txt |
| EP-13 `POST /admin/rooms` | ADMIN; otros tres: 403 | Anónimo: 401; ADMIN: 2xx | No aplica | Ausente/inválido: 400 | SQL: ningún alta indebida o fila intacta tras rechazo | VERIFICADA local | identity-inventario.txt |
| EP-14 `PATCH /admin/rooms/{id}` | ADMIN; otros tres: 403 | Anónimo: 401; ADMIN: 2xx | No aplica | Ausente/inválido: 400 | SQL: ningún alta indebida o fila intacta tras rechazo | VERIFICADA local | identity-inventario.txt |
| EP-15 `PUT /admin/rooms/{id}/photo` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-16 `PUT /admin/rooms/{id}/publication` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-21 `PUT /operations/cleaning-tasks/{id}/assignee` | ADMIN/RECEPTIONIST | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-23 `POST /housekeeping/tasks/{id}/start` | HOUSEKEEPING asignado | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-24 `POST /housekeeping/tasks/{id}/complete` | HOUSEKEEPING asignado | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-25 `POST /operations/rooms/{id}/incidents` | ADMIN/RECEPTIONIST o HOUSEKEEPING asignado | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-28 `POST /admin/rooms/{id}/maintenance` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-29 `POST /admin/incidents/{id}/resolve` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-30 `POST /admin/maintenance/{id}/close` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-33 `POST /reservations` | CUSTOMER propio | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-34 `POST /operations/reservations` | ADMIN/RECEPTIONIST | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-37 `POST /reservations/{id}/cancel` | ADMIN/RECEPTIONIST o CUSTOMER propio | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-38 `POST /operations/reservations/{id}/no-show` | ADMIN/RECEPTIONIST | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-39 `POST /admin/reservations/{id}/critical-cancellation` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-40 `POST /operations/reservations/{id}/check-in` | ADMIN/RECEPTIONIST | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-41 `POST /operations/reservations/{id}/check-out` | ADMIN/RECEPTIONIST | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-43 `PUT /admin/room-types/{id}/base-rate` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-45 `POST /admin/rates/festive` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-46 `PATCH /admin/rates/festive/{id}` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-49 `POST /reservations/{id}/payments` | ADMIN/RECEPTIONIST o CUSTOMER propio | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-53 `PUT /me/notifications/{id}/read` | Autenticado propio | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-60 `PUT /admin/website/general` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-61 `PUT /admin/website/cover` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-62 `POST /admin/website/services` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-63 `PATCH /admin/website/services/{id}` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-64 `PUT /admin/website/contact` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
| EP-65 `PUT /admin/website/policy-text` | ADMIN | Pendiente | Pendiente según recurso | Pendiente | Pendiente | PENDIENTE | — |
