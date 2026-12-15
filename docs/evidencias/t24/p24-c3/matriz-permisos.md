# P24-C3 · Inventario inicial de mutaciones P0

Fuente: catálogo LLD-01. Inventario contractual preliminar: 36 operaciones, dos anónimas y 34 protegidas. Aún falta contrastar exhaustivamente rutas registradas y casos HTTP. CSRF es obligatorio también en las operaciones anónimas. Las columnas pendientes no representan pruebas aprobadas.

| Endpoint | Método y ruta /api/v1 | RF | Acceso contractual y recurso | CSRF | Prueba por operación | Resultado |
|---|---|---|---|---|---|---|
| EP-01 | `POST /auth/register` | RF-001 | Anónimo | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-02 | `POST /auth/login` | RF-002 | Anónimo | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-04 | `POST /auth/logout` | RF-003 | Autenticado | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-06 | `POST /admin/users` | RF-004 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-07 | `PATCH /admin/users/{id}` | RF-004 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-10 | `POST /admin/room-types` | RF-007 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-11 | `PATCH /admin/room-types/{id}` | RF-007 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-13 | `POST /admin/rooms` | RF-008 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-14 | `PATCH /admin/rooms/{id}` | RF-008 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-15 | `PUT /admin/rooms/{id}/photo` | RF-009 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-16 | `PUT /admin/rooms/{id}/publication` | RF-009 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-21 | `PUT /operations/cleaning-tasks/{id}/assignee` | RF-012 | ADMIN/RECEPTIONIST | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-23 | `POST /housekeeping/tasks/{id}/start` | RF-013 | HOUSEKEEPING asignado | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-24 | `POST /housekeeping/tasks/{id}/complete` | RF-013 | HOUSEKEEPING asignado | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-25 | `POST /operations/rooms/{id}/incidents` | RF-014 | ADMIN/RECEPTIONIST o HOUSEKEEPING asignado | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-28 | `POST /admin/rooms/{id}/maintenance` | RF-015 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-29 | `POST /admin/incidents/{id}/resolve` | RF-015 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-30 | `POST /admin/maintenance/{id}/close` | RF-015 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-33 | `POST /reservations` | RF-017 | CUSTOMER propio | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-34 | `POST /operations/reservations` | RF-018 | ADMIN/RECEPTIONIST | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-37 | `POST /reservations/{id}/cancel` | RF-022 | ADMIN/RECEPTIONIST o CUSTOMER propio | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-38 | `POST /operations/reservations/{id}/no-show` | RF-022 | ADMIN/RECEPTIONIST | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-39 | `POST /admin/reservations/{id}/critical-cancellation` | RF-022 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-40 | `POST /operations/reservations/{id}/check-in` | RF-023 | ADMIN/RECEPTIONIST | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-41 | `POST /operations/reservations/{id}/check-out` | RF-024 | ADMIN/RECEPTIONIST | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-43 | `PUT /admin/room-types/{id}/base-rate` | RF-025 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-45 | `POST /admin/rates/festive` | RF-026 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-46 | `PATCH /admin/rates/festive/{id}` | RF-026 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-49 | `POST /reservations/{id}/payments` | RF-019, RF-028 | ADMIN/RECEPTIONIST o CUSTOMER propio | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-53 | `PUT /me/notifications/{id}/read` | RF-031 | Autenticado propio | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-60 | `PUT /admin/website/general` | RF-037 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-61 | `PUT /admin/website/cover` | RF-037 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-62 | `POST /admin/website/services` | RF-038 | ADMIN | Obligatorio | WebsiteContentTests: anónimo 401, CUSTOMER 403, falta CSRF 400, ADMIN 201, SQL sin altas denegadas | PARCIAL: faltan roles, CSRF inválido y hv_runtime |
| EP-63 | `PATCH /admin/website/services/{id}` | RF-038 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-64 | `PUT /admin/website/contact` | RF-038 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |
| EP-65 | `PUT /admin/website/policy-text` | RF-039 | ADMIN | Obligatorio | Pendiente de cotejo completo | PARCIAL |

La matriz final debe añadir roles denegados, pruebas 401/403/404 con cuerpos válidos, propiedad/asignación, ausencia de cambios en PostgreSQL, CSRF inválido y casos positivos. No se contabiliza cada fila como verificada únicamente por pruebas generales.

