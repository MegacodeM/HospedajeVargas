# LLD-01 — Contratos HTTP REST y ejemplos JSON

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 06** · 10/12/2026 · **Estado:** diseño propuesto, pendiente de aprobación y verificación. No es código ejecutable ni evidencia de pruebas.

## 1. Convenciones obligatorias

Base `/api/v1` (en el mismo origen HTTPS); Nginx encamina `/api/` y nunca devuelve la SPA para errores de API. REST JSON UTF-8, camelCase, UUID opacos, fechas `yyyy-MM-dd` locales, instantes ISO-8601 UTC terminados en Z, importes como cadenas decimales con dos posiciones (C# decimal, nunca float/JS number para cálculo); enums como cadenas. Los ejemplos son sintéticos, reloj de prueba fijado en enero 2027, no datos reales ni una secuencia cronológica única. `version` entero positivo controlado por servidor para concurrencia optimista de edición: enviar versión leída; 409 si quedó vieja. PATCH es objeto parcial con campos permitidos, no JSON Patch; omitir conserva, null solo donde se declara opcional. Rechazar campos no admitidos (rol público, monto/estado de pago, ocupación directa, etc.). Las respuestas no reflejan contraseñas, tokens internos o entidades EF. Paginación page>=1, pageSize 1..50, default 1/20; orden estable (fecha,id o número,id); `total` es total filtrado autorizado; colecciones vacías 200. Todos los filtros pasan whitelist; filtros de fechas semiabiertas. No usar datos personales en query strings. Documentar OpenAPI desde DTO y ejemplos durante implementación.

Todas las mutaciones requieren `X-CSRF-TOKEN` emitido por GET /auth/csrf, incluso login/registro/logout y multipart. Cookie de sesión HttpOnly/Secure/SameSite=Lax; nunca Authorization Bearer en localStorage. Roles en servidor. Público y anónimo son distintos: Anónimo solo sin sesión; público permite cualquiera. Para propietario/asignado devolver 404 uniforme si ID inexistente o ajeno, 403 si el rol no puede ejecutar la operación, 401 si no hay sesión. Cualquier 2xx refleja resultado persistido; nunca confiar en datos del navegador. Para recursos creados 201 y Location al recurso consultable, cuando existe; los IDs de ejemplos son de demostración y no pertenecen a un sistema operativo; 204 sin cuerpo. Las mutaciones marcadas K requieren header `Idempotency-Key` (UUID aleatorio); la misma clave se conserva para un reintento de la misma intención. No enviar clave nueva para un timeout hasta consultar el resultado. Las actualizaciones con version no crean duplicados; ante 409 releer. Detalles en [seguridad](03-seguridad-errores.md) y [transacciones](04-transacciones-y-procesos.md).

### DTO y validación general

| Tipo / campo | Contrato propuesto |
|---|---|
| Id / version | UUID válido; no GUID vacío; version int >0, expectedVersion=0 solo alta de base rate |
| name, number, title | trim; nombre 1–120, número habitación 1–20, título 1–160 caracteres; normalización para unicidad |
| email / phone | email <=254, normalizado para cuenta; phone opcional <=30, contacto al menos un medio válido; no documento completo |
| password | 12–128 caracteres; permitir frases, no trim ni log; Identity valida y hashea |
| description / reason | texto plano <=2000; motivo personal 1–500, obligatorio según acción |
| capacity / guests | entero 1–100 como límite técnico propuesto; guests<=capacidad vigente; capacidad física <= capacidad del tipo |
| arrival, departure | entrada hoy..hoy+365; salida posterior; 1..30 noches; fechas locales America/Lima |
| amount | cadena decimal estricta positiva, 2 decimales; límite técnico propuesto 999999.99 PEN por noche; total suma exacta y rango validado |
| quoteToken | opaco protegido; vincula habitación, fechas, huéspedes, desglose, moneda, versión de política y tarifas; no autoridad sin revalidación; nunca contiene PII |
| enums | roles, estados, canales y severidad exactamente según RN; no valores numéricos ni desconocidos |
| file | multipart/form-data: binario raster JPG/PNG/WebP <=5 MiB; validar magic/decodificación/dimensiones, re-encode, limitar píxeles (propuesta 20 MP); nunca SVG/HTML |
| contact / policy | texto plano, email/teléfono opcionales validados, ubicación textual <=300, texto política <=4000; reglas ejecutables no editables por texto |
| page/date range | máximo 50 por página; reportes rango <=366 días como propuesta técnica; ocupación solo noches cerradas |

Los límites de tamaño adicionales son propuestas técnicas, no políticas reales; si afectan un RF, aprobar antes de implementar. Para listados `Page<T>` = {items:T[],page:int,pageSize:int,total:int}. Para campos opcionales y versiones, ejemplos muestran una forma válida, no todos los casos; `photo`, `phone`, `readAt`, `checkedInAt`, `checkedOutAt`, `expiresAt` (no pendiente puede conservar plazo histórico), `reversal`, `assigneeId`, `nextArrival`, `endDate` de crítico y `closedAt` admiten null según estado. Las respuestas de reserva detallada para personal autorizado incluyen contacto mínimo y precio congelado; para cliente, sus propios datos; nunca exposición pública. DTO de tareas no contiene huésped ni pago. `PaymentView.reversal` cuando existe: {id,amount,currency,recordedAt,reasonCode}; pago aprobado original se conserva. `OperationsBoardView` resume página de habitaciones y datos asociados de esa página; colecciones completas se consultan en endpoints paginados.

## 2. Catálogo de endpoints

K = Idempotency-Key obligatorio. Todos los ejemplos que siguen son diseños (no llamadas ejecutadas). Para GET la solicitud JSON no existe: los parámetros van en URL; para multipart la representación JSON enumera campos de formulario y el binario no es JSON. No hay rutas HTTP para expiración (RF-020), generación de avisos (RF-030), auditoría de escritura (RF-035) ni confirmación independiente (RF-019): son efectos internos, el pago es la única puerta de confirmación.

| ID | RF | Método y ruta bajo /api/v1 | Acceso | Éxito | K |
|---|---|---|---|---:|---|
| EP-01 | RF-001 | `POST /auth/register` | Anónimo | 201 | No |
| EP-02 | RF-002 | `POST /auth/login` | Anónimo | 200 | No |
| EP-03 | RF-002, RF-005 | `GET /auth/me` | Autenticado | 200 | No |
| EP-04 | RF-003 | `POST /auth/logout` | Autenticado | 204 | No |
| EP-05 | RF-004 | `GET /admin/users` | ADMIN | 200 | No |
| EP-06 | RF-004 | `POST /admin/users` | ADMIN | 201 | No |
| EP-07 | RF-004 | `PATCH /admin/users/{id}` | ADMIN | 200 | No |
| EP-08 | RF-006 | `PATCH /me/profile` | CUSTOMER propio | 200 | No |
| EP-09 | RF-007 | `GET /admin/room-types` | ADMIN | 200 | No |
| EP-10 | RF-007 | `POST /admin/room-types` | ADMIN | 201 | No |
| EP-11 | RF-007 | `PATCH /admin/room-types/{id}` | ADMIN | 200 | No |
| EP-12 | RF-008 | `GET /admin/rooms` | ADMIN | 200 | No |
| EP-13 | RF-008 | `POST /admin/rooms` | ADMIN | 201 | No |
| EP-14 | RF-008 | `PATCH /admin/rooms/{id}` | ADMIN | 200 | No |
| EP-15 | RF-009 | `PUT /admin/rooms/{id}/photo` | ADMIN | 200 | No |
| EP-16 | RF-009 | `PUT /admin/rooms/{id}/publication` | ADMIN | 200 | No |
| EP-17 | RF-010 | `GET /public/rooms` | Público | 200 | No |
| EP-18 | RF-010 | `GET /public/rooms/{id}` | Público | 200 | No |
| EP-19 | RF-011 | `GET /operations/board` | ADMIN/RECEPTIONIST | 200 | No |
| EP-20 | RF-012 | `GET /operations/cleaning-tasks` | ADMIN/RECEPTIONIST | 200 | No |
| EP-21 | RF-012 | `PUT /operations/cleaning-tasks/{id}/assignee` | ADMIN/RECEPTIONIST | 200 | No |
| EP-22 | RF-013 | `GET /housekeeping/tasks` | HOUSEKEEPING asignado | 200 | No |
| EP-23 | RF-013 | `POST /housekeeping/tasks/{id}/start` | HOUSEKEEPING asignado | 200 | Sí |
| EP-24 | RF-013 | `POST /housekeeping/tasks/{id}/complete` | HOUSEKEEPING asignado | 200 | Sí |
| EP-25 | RF-014 | `POST /operations/rooms/{id}/incidents` | ADMIN/RECEPTIONIST o HOUSEKEEPING asignado | 201 | Sí |
| EP-26 | RF-015 | `GET /operations/incidents` | ADMIN/RECEPTIONIST | 200 | No |
| EP-27 | RF-015 | `GET /admin/rooms/{id}/blocks` | ADMIN | 200 | No |
| EP-28 | RF-015 | `POST /admin/rooms/{id}/maintenance` | ADMIN | 201 | Sí |
| EP-29 | RF-015 | `POST /admin/incidents/{id}/resolve` | ADMIN | 200 | Sí |
| EP-30 | RF-015 | `POST /admin/maintenance/{id}/close` | ADMIN | 200 | Sí |
| EP-31 | RF-016 | `GET /public/availability` | Público | 200 | No |
| EP-32 | RF-016 | `GET /operations/availability` | ADMIN/RECEPTIONIST | 200 | No |
| EP-33 | RF-017 | `POST /reservations` | CUSTOMER propio | 201 | Sí |
| EP-34 | RF-018 | `POST /operations/reservations` | ADMIN/RECEPTIONIST | 201 | Sí |
| EP-35 | RF-021 | `GET /reservations` | ADMIN/RECEPTIONIST o CUSTOMER propio | 200 | No |
| EP-36 | RF-021 | `GET /reservations/{id}` | ADMIN/RECEPTIONIST o CUSTOMER propio | 200 | No |
| EP-37 | RF-022 | `POST /reservations/{id}/cancel` | ADMIN/RECEPTIONIST o CUSTOMER propio | 200 | Sí |
| EP-38 | RF-022 | `POST /operations/reservations/{id}/no-show` | ADMIN/RECEPTIONIST | 200 | Sí |
| EP-39 | RF-022 | `POST /admin/reservations/{id}/critical-cancellation` | ADMIN | 200 | Sí |
| EP-40 | RF-023 | `POST /operations/reservations/{id}/check-in` | ADMIN/RECEPTIONIST | 200 | Sí |
| EP-41 | RF-024 | `POST /operations/reservations/{id}/check-out` | ADMIN/RECEPTIONIST | 200 | Sí |
| EP-42 | RF-025 | `GET /admin/rates/base` | ADMIN | 200 | No |
| EP-43 | RF-025 | `PUT /admin/room-types/{id}/base-rate` | ADMIN | 200 | No |
| EP-44 | RF-026 | `GET /admin/rates/festive` | ADMIN | 200 | No |
| EP-45 | RF-026 | `POST /admin/rates/festive` | ADMIN | 201 | No |
| EP-46 | RF-026 | `PATCH /admin/rates/festive/{id}` | ADMIN | 200 | No |
| EP-47 | RF-027 | `GET /public/quote` | Público | 200 | No |
| EP-48 | RF-027 | `GET /operations/quote` | ADMIN/RECEPTIONIST | 200 | No |
| EP-49 | RF-019, RF-028 | `POST /reservations/{id}/payments` | ADMIN/RECEPTIONIST o CUSTOMER propio | 201 | Sí |
| EP-50 | RF-029 | `GET /reservations/{id}/payments` | ADMIN/RECEPTIONIST o CUSTOMER propio | 200 | No |
| EP-51 | RF-029 | `GET /reservations/{id}/payments/{paymentId}` | ADMIN/RECEPTIONIST o CUSTOMER propio | 200 | No |
| EP-52 | RF-031 | `GET /me/notifications` | Autenticado propio | 200 | No |
| EP-53 | RF-031 | `PUT /me/notifications/{id}/read` | Autenticado propio | 200 | No |
| EP-54 | RF-032 | `GET /admin/reports/occupancy` | ADMIN | 200 | No |
| EP-55 | RF-033 | `GET /admin/reports/revenue` | ADMIN | 200 | No |
| EP-56 | RF-034 | `GET /admin/reports/reservations` | ADMIN | 200 | No |
| EP-57 | RF-035 | `GET /admin/audit` | ADMIN | 200 | No |
| EP-58 | RF-036 | `GET /public/website` | Público | 200 | No |
| EP-59 | RF-037, RF-038, RF-039, RF-040 | `GET /admin/website` | ADMIN | 200 | No |
| EP-60 | RF-037 | `PUT /admin/website/general` | ADMIN | 200 | No |
| EP-61 | RF-037 | `PUT /admin/website/cover` | ADMIN | 200 | No |
| EP-62 | RF-038 | `POST /admin/website/services` | ADMIN | 201 | No |
| EP-63 | RF-038 | `PATCH /admin/website/services/{id}` | ADMIN | 200 | No |
| EP-64 | RF-038 | `PUT /admin/website/contact` | ADMIN | 200 | No |
| EP-65 | RF-039 | `PUT /admin/website/policy-text` | ADMIN | 200 | No |
| EP-66 | RF-040 | `POST /admin/website/gallery` | ADMIN | 201 | No |
| EP-67 | RF-040 | `PATCH /admin/website/gallery/{id}` | ADMIN | 200 | No |
| EP-68 | RF-005 | `GET /auth/csrf` | Público | 200 | No |
| EP-69 | RF-012 | `GET /operations/housekeeping-candidates` | ADMIN/RECEPTIONIST | 200 | No |

## 3. Contratos detallados

### EP-69 — `GET /operations/housekeeping-candidates`

**Cambio CR-01/UI-H01 aprobado para T14.** Acceso ADMIN/RECEPTIONIST; `page` y `pageSize` según paginación general. Devuelve `{items:[{id,name}],page,pageSize,total}` con cuentas activas HOUSEKEEPING, ordenadas por nombre normalizado e ID. No expone correo ni otros datos privados. EP-21 vuelve a comprobar la elegibilidad bajo bloqueo. 401 sin sesión, 403 sin rol y 400 si la paginación es inválida.

### EP-01 — `POST /auth/register`

**Acceso:** Anónimo · **RF:** RF-001 · **DTO:** RegisterCustomer → UserView · **Éxito:** 201 · **K:** no.

**Validación / efecto:** Solo CUSTOMER; no aceptar role; correo normalizado único; preservar selección en SPA.

**Petición JSON:**
```json
{
  "name": "Cliente Demo",
  "email": "cliente@example.test",
  "password": "<frase-demo-no-real>"
}
```

**Respuesta HTTP 201:**
```json
{
  "id": "00000000-0000-4000-8000-000000000001",
  "name": "Cliente Demo",
  "email": "cliente@example.test",
  "role": "CUSTOMER",
  "active": true,
  "version": 1
}
```


### EP-02 — `POST /auth/login`

**Acceso:** Anónimo · **RF:** RF-002 · **DTO:** Login → LoginView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Cookie de sesión; error genérico 401; 429 limitación; destino local permitido.

**Petición JSON:**
```json
{
  "email": "cliente@example.test",
  "password": "<frase-demo-no-real>",
  "returnPath": "/reservar"
}
```

**Respuesta HTTP 200:**
```json
{
  "user": {
    "id": "00000000-0000-4000-8000-000000000001",
    "name": "Cliente Demo",
    "email": "cliente@example.test",
    "role": "CUSTOMER",
    "active": true,
    "version": 1
  },
  "returnPath": "/reservar"
}
```


### EP-03 — `GET /auth/me`

**Acceso:** Autenticado · **RF:** RF-002, RF-005 · **DTO:** UserView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Cuenta/rol actuales; 401 si sesión inválida.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000001",
  "name": "Cliente Demo",
  "email": "cliente@example.test",
  "role": "CUSTOMER",
  "active": true,
  "version": 1
}
```


### EP-04 — `POST /auth/logout`

**Acceso:** Autenticado · **RF:** RF-003 · **DTO:** Sin cuerpo de respuesta · **Éxito:** 204 · **K:** no.

**Validación / efecto:** Revocar sesión actual en DB y borrar cookie; siguiente acceso 401.

**Petición JSON:**
```json
{}
```

**Respuesta HTTP 204:**
Sin cuerpo.


### EP-05 — `GET /admin/users`

**Acceso:** ADMIN · **RF:** RF-004 · **DTO:** Page<UserView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize,role?,active?`.

**Validación:** autorización, paginación y filtros del contrato general.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000001",
      "name": "Cliente Demo",
      "email": "cliente@example.test",
      "role": "CUSTOMER",
      "active": true,
      "version": 1
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-06 — `POST /admin/users`

**Acceso:** ADMIN · **RF:** RF-004 · **DTO:** CreateStaff → UserView · **Éxito:** 201 · **K:** no.

**Validación / efecto:** Alta de personal; rol único ADMIN/RECEPTIONIST/HOUSEKEEPING; clave no retornada.

**Petición JSON:**
```json
{
  "name": "Limpieza Demo",
  "email": "limpieza@example.test",
  "password": "<frase-demo-no-real>",
  "role": "HOUSEKEEPING"
}
```

**Respuesta HTTP 201:**
```json
{
  "id": "00000000-0000-4000-8000-000000000003",
  "name": "Limpieza Demo",
  "email": "limpieza@example.test",
  "role": "HOUSEKEEPING",
  "active": true,
  "version": 1
}
```


### EP-07 — `PATCH /admin/users/{id}`

**Acceso:** ADMIN · **RF:** RF-004 · **DTO:** UpdateUser → UserView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** No borrar; último ADMIN protegido; clientes no se convierten en personal sin cambio aprobado; trabajador en curso bloquea; pendientes requieren reasignación; revoca sesiones. 409 por conflicto.

**Petición JSON:**
```json
{
  "active": false,
  "version": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000001",
  "name": "Cliente Demo",
  "email": "cliente@example.test",
  "role": "CUSTOMER",
  "active": false,
  "version": 2
}
```


### EP-08 — `PATCH /me/profile`

**Acceso:** CUSTOMER propio · **RF:** RF-006 · **DTO:** UpdateProfile → UserView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** P1; solo nombre/contacto; no email de acceso ni rol.

**Petición JSON:**
```json
{
  "name": "Cliente Demo",
  "phone": "999000001",
  "version": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000001",
  "name": "Cliente Demo",
  "email": "cliente@example.test",
  "role": "CUSTOMER",
  "active": true,
  "version": 2,
  "phone": "999000001"
}
```


### EP-09 — `GET /admin/room-types`

**Acceso:** ADMIN · **RF:** RF-007 · **DTO:** Page<RoomTypeView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize,active?`.

**Validación:** autorización, paginación y filtros del contrato general.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000011",
      "name": "Doble",
      "description": "Ejemplo académico",
      "capacity": 2,
      "active": true,
      "version": 1
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-10 — `POST /admin/room-types`

**Acceso:** ADMIN · **RF:** RF-007 · **DTO:** CreateRoomType → RoomTypeView · **Éxito:** 201 · **K:** no.

**Validación / efecto:** Nombre único normalizado; capacidad positiva.

**Petición JSON:**
```json
{
  "name": "Doble",
  "description": "Ejemplo académico",
  "capacity": 2
}
```

**Respuesta HTTP 201:**
```json
{
  "id": "00000000-0000-4000-8000-000000000011",
  "name": "Doble",
  "description": "Ejemplo académico",
  "capacity": 2,
  "active": true,
  "version": 1
}
```


### EP-11 — `PATCH /admin/room-types/{id}`

**Acceso:** ADMIN · **RF:** RF-007 · **DTO:** UpdateRoomType → RoomTypeView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** No invalidar habitaciones o compromisos; 409 por versión/estado.

**Petición JSON:**
```json
{
  "name": "Doble",
  "description": "Descripción demo",
  "capacity": 2,
  "active": true,
  "version": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000011",
  "name": "Doble",
  "description": "Descripción demo",
  "capacity": 2,
  "active": true,
  "version": 2
}
```


### EP-12 — `GET /admin/rooms`

**Acceso:** ADMIN · **RF:** RF-008 · **DTO:** Page<RoomView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize,typeId?,active?`.

**Validación:** autorización, paginación y filtros del contrato general.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000101",
      "number": "101",
      "typeId": "00000000-0000-4000-8000-000000000011",
      "capacity": 2,
      "active": true,
      "published": true,
      "occupancy": "LIBRE",
      "cleaning": "LIMPIA",
      "operability": "OPERATIVA",
      "photo": {
        "id": "00000000-0000-4000-8000-000000000501",
        "url": "/media/room-101-v1.webp"
      },
      "version": 1
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-13 — `POST /admin/rooms`

**Acceso:** ADMIN · **RF:** RF-008 · **DTO:** CreateRoom → RoomView · **Éxito:** 201 · **K:** no.

**Validación / efecto:** Alta LIMPIA solo según H-01 pendiente; si no se aprueba, bloquear incremento o especificar tarea inicial; no inventar ocupación.

**Petición JSON:**
```json
{
  "number": "101",
  "typeId": "00000000-0000-4000-8000-000000000011",
  "capacity": 2,
  "initialCleaning": "LIMPIA",
  "inspectionConfirmed": true
}
```

**Respuesta HTTP 201:**
```json
{
  "id": "00000000-0000-4000-8000-000000000101",
  "number": "101",
  "typeId": "00000000-0000-4000-8000-000000000011",
  "capacity": 2,
  "active": true,
  "published": false,
  "occupancy": "LIBRE",
  "cleaning": "LIMPIA",
  "operability": "OPERATIVA",
  "photo": null,
  "version": 1
}
```


### EP-14 — `PATCH /admin/rooms/{id}`

**Acceso:** ADMIN · **RF:** RF-008 · **DTO:** UpdateRoom → RoomView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Número/tipo/capacidad editables mediante whitelist; preservar compromisos, ocupación y tareas; sin cambio directo de dimensiones.

**Petición JSON:**
```json
{
  "capacity": 2,
  "active": true,
  "version": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000101",
  "number": "101",
  "typeId": "00000000-0000-4000-8000-000000000011",
  "capacity": 2,
  "active": true,
  "published": true,
  "occupancy": "LIBRE",
  "cleaning": "LIMPIA",
  "operability": "OPERATIVA",
  "photo": {
    "id": "00000000-0000-4000-8000-000000000501",
    "url": "/media/room-101-v1.webp"
  },
  "version": 2
}
```


### EP-15 — `PUT /admin/rooms/{id}/photo`

**Acceso:** ADMIN · **RF:** RF-009 · **DTO:** RoomPhotoUpload → RoomView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** multipart; validar, guardar durable, publicar referencia en commit; nunca archivo inexistente.

**Petición (campos multipart, representación ilustrativa):**
```json
{
  "file": "<binario JPG/PNG/WebP>",
  "version": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000101",
  "number": "101",
  "typeId": "00000000-0000-4000-8000-000000000011",
  "capacity": 2,
  "active": true,
  "published": true,
  "occupancy": "LIBRE",
  "cleaning": "LIMPIA",
  "operability": "OPERATIVA",
  "photo": {
    "id": "00000000-0000-4000-8000-000000000501",
    "url": "/media/room-101-v1.webp"
  },
  "version": 2
}
```


### EP-16 — `PUT /admin/rooms/{id}/publication`

**Acceso:** ADMIN · **RF:** RF-009 · **DTO:** SetPublication → RoomView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Solo activa, datos completos y foto autorizada; retirar no cancela.

**Petición JSON:**
```json
{
  "published": true,
  "version": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000101",
  "number": "101",
  "typeId": "00000000-0000-4000-8000-000000000011",
  "capacity": 2,
  "active": true,
  "published": true,
  "occupancy": "LIBRE",
  "cleaning": "LIMPIA",
  "operability": "OPERATIVA",
  "photo": {
    "id": "00000000-0000-4000-8000-000000000501",
    "url": "/media/room-101-v1.webp"
  },
  "version": 2
}
```


### EP-17 — `GET /public/rooms`

**Acceso:** Público · **RF:** RF-010 · **DTO:** Page<PublicRoomView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize,typeId?,guests?`.

**Validación / efecto:** Solo activos/publicados; tarifa orientativa, no disponibilidad exacta.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000101",
      "typeName": "Doble",
      "capacity": 2,
      "description": "Ejemplo académico",
      "photo": {
        "id": "00000000-0000-4000-8000-000000000501",
        "url": "/media/room-101-v1.webp"
      },
      "indicativeNightPrice": "100.00",
      "currency": "PEN"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-18 — `GET /public/rooms/{id}`

**Acceso:** Público · **RF:** RF-010 · **DTO:** PublicRoomView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** 404 si no publicado/activo; sin número interno ni PII.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000101",
  "typeName": "Doble",
  "capacity": 2,
  "description": "Ejemplo académico",
  "photo": {
    "id": "00000000-0000-4000-8000-000000000501",
    "url": "/media/room-101-v1.webp"
  },
  "indicativeNightPrice": "100.00",
  "currency": "PEN"
}
```


### EP-19 — `GET /operations/board`

**Acceso:** ADMIN/RECEPTIONIST · **RF:** RF-011 · **DTO:** OperationsBoardView · **Éxito:** 200 · **K:** no.

**Query:** `date?,page,pageSize`.

**Validación / efecto:** Dimensiones independientes, próximos ingresos/salidas y riesgos; paginar colecciones o links a listas.

**Ajuste aprobado para T16, 11/12/2026:** además de los siete campos del ejemplo, la respuesta incluye `page`, `pageSize` y `total` de habitaciones. `arrivals` y `departures` contienen `ReservationView`; `tasks`, `CleaningTaskView`; `incidents`, `IncidentView`; y cada elemento de `conflicts` contiene únicamente `{roomId, code}`. Todos corresponden a habitaciones de la página; la relación entre incidencia y reserva permanece exclusivamente en PostgreSQL y no se expone por HTTP.

`date` filtra llegadas y salidas previstas y, si se omite, usa la fecha de Lima; los tres estados son actuales a `asOf`. Para el día actual se incluyen además salidas de estancias activas vencidas en días anteriores. Tareas e incidencias son las abiertas. Los códigos son `BLOCKED_FOR_DATE` (bloqueo vigente que cubre la fecha), `AFFECTED_RESERVATION` (reserva activa afectada por incidencia crítica abierta) y `OVERDUE_STAY` (estancia activa pasada la hora de salida de su política histórica). Las colecciones no incluyen datos de contacto ni nombres de huéspedes.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "rooms": [
    {
      "id": "00000000-0000-4000-8000-000000000101",
      "number": "101",
      "typeId": "00000000-0000-4000-8000-000000000011",
      "capacity": 2,
      "active": true,
      "published": true,
      "occupancy": "LIBRE",
      "cleaning": "LIMPIA",
      "operability": "OPERATIVA",
      "photo": {
        "id": "00000000-0000-4000-8000-000000000501",
        "url": "/media/room-101-v1.webp"
      },
      "version": 1
    }
  ],
  "arrivals": [],
  "departures": [],
  "tasks": [
    {
      "id": "00000000-0000-4000-8000-000000000301",
      "roomId": "00000000-0000-4000-8000-000000000101",
      "roomNumber": "101",
      "assigneeId": "00000000-0000-4000-8000-000000000003",
      "status": "PENDIENTE",
      "startedAt": null,
      "completedAt": null,
      "nextArrival": "2027-01-12",
      "version": 1
    }
  ],
  "incidents": [],
  "conflicts": [],
  "asOf": "2027-01-09T15:00:00Z"
}
```


### EP-20 — `GET /operations/cleaning-tasks`

**Acceso:** ADMIN/RECEPTIONIST · **RF:** RF-012 · **DTO:** Page<CleaningTaskView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize,status?,roomId?`.

**Validación / efecto:** Orden próxima llegada y antigüedad; incluir no asignadas.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000301",
      "roomId": "00000000-0000-4000-8000-000000000101",
      "roomNumber": "101",
      "assigneeId": "00000000-0000-4000-8000-000000000003",
      "status": "PENDIENTE",
      "startedAt": null,
      "completedAt": null,
      "nextArrival": "2027-01-12",
      "version": 1
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-21 — `PUT /operations/cleaning-tasks/{id}/assignee`

**Acceso:** ADMIN/RECEPTIONIST · **RF:** RF-012 · **DTO:** AssignTask → CleaningTaskView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Solo pendiente, trabajador activo, no reasignar en curso.

**Petición JSON:**
```json
{
  "assigneeId": "00000000-0000-4000-8000-000000000003",
  "version": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000301",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "roomNumber": "101",
  "assigneeId": "00000000-0000-4000-8000-000000000003",
  "status": "PENDIENTE",
  "startedAt": null,
  "completedAt": null,
  "nextArrival": "2027-01-12",
  "version": 2
}
```


### EP-22 — `GET /housekeeping/tasks`

**Acceso:** HOUSEKEEPING asignado · **RF:** RF-013 · **DTO:** Page<CleaningTaskView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize`.

**Validación / efecto:** Solo asignadas propias; filtros/historial ampliados P1; no huésped.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000301",
      "roomId": "00000000-0000-4000-8000-000000000101",
      "roomNumber": "101",
      "assigneeId": "00000000-0000-4000-8000-000000000003",
      "status": "PENDIENTE",
      "startedAt": null,
      "completedAt": null,
      "nextArrival": "2027-01-12",
      "version": 1
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-23 — `POST /housekeeping/tasks/{id}/start`

**Acceso:** HOUSEKEEPING asignado · **RF:** RF-013 · **DTO:** CleaningTaskView · **Éxito:** 200 · **K:** sí.

**Validación / efecto:** Pendiente asignada, cuarto libre; reintento no altera marca.

**Petición JSON:**
```json
{}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000301",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "roomNumber": "101",
  "assigneeId": "00000000-0000-4000-8000-000000000003",
  "status": "EN_LIMPIEZA",
  "startedAt": "2027-01-12T17:00:00Z",
  "completedAt": null,
  "nextArrival": "2027-01-12",
  "version": 2
}
```


### EP-24 — `POST /housekeeping/tasks/{id}/complete`

**Acceso:** HOUSEKEEPING asignado · **RF:** RF-013 · **DTO:** CleaningTaskView · **Éxito:** 200 · **K:** sí.

**Validación / efecto:** Solo en limpieza; no quita bloqueo operativo.

**Petición JSON:**
```json
{}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000301",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "roomNumber": "101",
  "assigneeId": "00000000-0000-4000-8000-000000000003",
  "status": "COMPLETADA",
  "startedAt": "2027-01-12T17:00:00Z",
  "completedAt": "2027-01-12T18:00:00Z",
  "nextArrival": "2027-01-12",
  "version": 3
}
```


### EP-25 — `POST /operations/rooms/{id}/incidents`

**Acceso:** ADMIN/RECEPTIONIST o HOUSEKEEPING asignado · **RF:** RF-014 · **DTO:** CreateIncident → IncidentView · **Éxito:** 201 · **K:** sí.

**Validación / efecto:** taskId obligatorio solo para limpieza y debe corresponder a tarea propia activa/autorizada; personal puede omitirlo; crítica genera bloqueo y avisos.

**Petición JSON:**
```json
{
  "taskId": "00000000-0000-4000-8000-000000000301",
  "severity": "CRITICA",
  "description": "Ejemplo de incidencia"
}
```

**Respuesta HTTP 201:**
```json
{
  "id": "00000000-0000-4000-8000-000000000401",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "severity": "CRITICA",
  "description": "Ejemplo de incidencia",
  "status": "ABIERTA",
  "createdAt": "2027-01-09T15:00:00Z",
  "blockId": "00000000-0000-4000-8000-000000000402",
  "version": 1
}
```


### EP-26 — `GET /operations/incidents`

**Acceso:** ADMIN/RECEPTIONIST · **RF:** RF-015 · **DTO:** Page<IncidentView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize,status?,roomId?`.

**Validación:** autorización, paginación y filtros del contrato general.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000401",
      "roomId": "00000000-0000-4000-8000-000000000101",
      "severity": "CRITICA",
      "description": "Ejemplo de incidencia",
      "status": "ABIERTA",
      "createdAt": "2027-01-09T15:00:00Z",
      "blockId": "00000000-0000-4000-8000-000000000402",
      "version": 1
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-27 — `GET /admin/rooms/{id}/blocks`

**Acceso:** ADMIN · **RF:** RF-015 · **DTO:** Page<BlockView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize`.

**Validación:** autorización, paginación y filtros del contrato general.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000402",
      "roomId": "00000000-0000-4000-8000-000000000101",
      "kind": "PLANIFICADO",
      "startDate": "2027-02-01",
      "endDate": "2027-02-03",
      "closedAt": null,
      "version": 1
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-28 — `POST /admin/rooms/{id}/maintenance`

**Acceso:** ADMIN · **RF:** RF-015 · **DTO:** PlanMaintenance → BlockView · **Éxito:** 201 · **K:** sí.

**Validación / efecto:** Rechazar solape con asignación vigente; control por cuarto.

**Petición JSON:**
```json
{
  "startDate": "2027-02-01",
  "endDate": "2027-02-03",
  "reason": "Mantenimiento demo"
}
```

**Respuesta HTTP 201:**
```json
{
  "id": "00000000-0000-4000-8000-000000000402",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "kind": "PLANIFICADO",
  "startDate": "2027-02-01",
  "endDate": "2027-02-03",
  "closedAt": null,
  "version": 1
}
```


### EP-29 — `POST /admin/incidents/{id}/resolve`

**Acceso:** ADMIN · **RF:** RF-015 · **DTO:** ResolveIncident → IncidentView · **Éxito:** 200 · **K:** sí.

**Validación / efecto:** Cerrar incidencia y bloqueo crítico en UTC; mantener otros bloqueos.

**Petición JSON:**
```json
{
  "verified": true,
  "reason": "Inspección realizada"
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000401",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "severity": "CRITICA",
  "description": "Ejemplo de incidencia",
  "status": "RESUELTA",
  "createdAt": "2027-01-09T15:00:00Z",
  "blockId": "00000000-0000-4000-8000-000000000402",
  "version": 2
}
```


### EP-30 — `POST /admin/maintenance/{id}/close`

**Acceso:** ADMIN · **RF:** RF-015 · **DTO:** CloseMaintenance → BlockView · **Éxito:** 200 · **K:** sí.

**Validación / efecto:** Cierre autorizado y registro histórico; no elimina el intervalo original.

**Petición JSON:**
```json
{
  "verified": true,
  "reason": "Trabajo terminado"
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000402",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "kind": "PLANIFICADO",
  "startDate": "2027-02-01",
  "endDate": "2027-02-03",
  "closedAt": "2027-02-02T15:00:00Z",
  "version": 2
}
```


### EP-31 — `GET /public/availability`

**Acceso:** Público · **RF:** RF-016 · **DTO:** Page<AvailabilityView> · **Éxito:** 200 · **K:** no.

**Query:** `arrival,departure,guests,page,pageSize`.

**Validación / efecto:** PostgreSQL; solo publicado; cotización estimada; no caché de disponibilidad; H-02 pendiente.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "room": {
        "id": "00000000-0000-4000-8000-000000000101",
        "typeName": "Doble",
        "capacity": 2,
        "description": "Ejemplo académico",
        "photo": {
          "id": "00000000-0000-4000-8000-000000000501",
          "url": "/media/room-101-v1.webp"
        },
        "indicativeNightPrice": "100.00",
        "currency": "PEN"
      },
      "quote": {
        "roomId": "00000000-0000-4000-8000-000000000101",
        "arrival": "2027-01-10",
        "departure": "2027-01-12",
        "guests": 2,
        "currency": "PEN",
        "nights": [
          {
            "date": "2027-01-10",
            "amount": "100.00",
            "kind": "BASE"
          },
          {
            "date": "2027-01-11",
            "amount": "150.00",
            "kind": "FESTIVE"
          }
        ],
        "total": "250.00",
        "policyVersion": "demo-v1",
        "quoteToken": "<token-opaco-de-ejemplo>"
      }
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-32 — `GET /operations/availability`

**Acceso:** ADMIN/RECEPTIONIST · **RF:** RF-016 · **DTO:** Page<StaffAvailabilityView> · **Éxito:** 200 · **K:** no.

**Query:** `arrival,departure,guests,page,pageSize`.

**Validación / efecto:** Incluye activas no publicadas, nunca desactivadas; sin datos ajenos innecesarios.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "room": {
        "id": "00000000-0000-4000-8000-000000000101",
        "number": "101",
        "typeId": "00000000-0000-4000-8000-000000000011",
        "capacity": 2,
        "active": true,
        "published": true,
        "occupancy": "LIBRE",
        "cleaning": "LIMPIA",
        "operability": "OPERATIVA",
        "photo": {
          "id": "00000000-0000-4000-8000-000000000501",
          "url": "/media/room-101-v1.webp"
        },
        "version": 1
      },
      "quote": {
        "roomId": "00000000-0000-4000-8000-000000000101",
        "arrival": "2027-01-10",
        "departure": "2027-01-12",
        "guests": 2,
        "currency": "PEN",
        "nights": [
          {
            "date": "2027-01-10",
            "amount": "100.00",
            "kind": "BASE"
          },
          {
            "date": "2027-01-11",
            "amount": "150.00",
            "kind": "FESTIVE"
          }
        ],
        "total": "250.00",
        "policyVersion": "demo-v1",
        "quoteToken": "<token-opaco-de-ejemplo>"
      }
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-33 — `POST /reservations`

**Acceso:** CUSTOMER propio · **RF:** RF-017 · **DTO:** CreateWebReservation → ReservationView · **Éxito:** 201 · **K:** sí.

**Validación / efecto:** Canal WEB y owner desde sesión; revalidar cotización; 409 si solape o precio cambió.

CR-02 (T10): verificar la versión ejecutable, la revisión textual y el texto vinculados al token aceptado. Un cambio de revisión exige 409, nueva cotización, aceptación y nueva intención K aun cuando el precio coincida. Guardar la versión y la revisión aceptadas en la reserva, conservando su referencia histórica.

**Petición JSON:**
```json
{
  "roomId": "00000000-0000-4000-8000-000000000101",
  "arrival": "2027-01-10",
  "departure": "2027-01-12",
  "guests": 2,
  "quoteToken": "<token-opaco-de-ejemplo>",
  "guestName": "Cliente Demo",
  "contact": {
    "email": "cliente@example.test",
    "phone": null
  }
}
```

**Respuesta HTTP 201:**
```json
{
  "id": "00000000-0000-4000-8000-000000000201",
  "code": "HV-DEMO-001",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "arrival": "2027-01-10",
  "departure": "2027-01-12",
  "guests": 2,
  "channel": "WEB",
  "status": "PENDIENTE",
  "total": "250.00",
  "currency": "PEN",
  "policyVersion": "demo-v1",
  "expiresAt": "2027-01-09T15:15:00Z",
  "checkedInAt": null,
  "checkedOutAt": null,
  "version": 1
}
```


### EP-34 — `POST /operations/reservations`

**Acceso:** ADMIN/RECEPTIONIST · **RF:** RF-018 · **DTO:** CreateStaffReservation → ReservationView · **Éxito:** 201 · **K:** sí.

**Validación / efecto:** Canal PRESENCIAL/TELEFONICO; sin asociar cuenta por correo; actor registrador desde sesión.

Aplicar la misma revalidación y persistencia de CR-02 que en EP-33. El personal confirma haber comunicado el texto exacto de la cotización.

**Petición JSON:**
```json
{
  "roomId": "00000000-0000-4000-8000-000000000101",
  "arrival": "2027-01-10",
  "departure": "2027-01-12",
  "guests": 2,
  "quoteToken": "<token-opaco-de-ejemplo>",
  "guestName": "Cliente Demo",
  "contact": {
    "email": "cliente@example.test",
    "phone": null
  },
  "channel": "TELEFONICO",
  "contactName": "Huésped Demo"
}
```

**Respuesta HTTP 201:**
```json
{
  "id": "00000000-0000-4000-8000-000000000201",
  "code": "HV-DEMO-001",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "arrival": "2027-01-10",
  "departure": "2027-01-12",
  "guests": 2,
  "channel": "TELEFONICO",
  "status": "PENDIENTE",
  "total": "250.00",
  "currency": "PEN",
  "policyVersion": "demo-v1",
  "expiresAt": "2027-01-09T15:15:00Z",
  "checkedInAt": null,
  "checkedOutAt": null,
  "version": 1
}
```


### EP-35 — `GET /reservations`

**Acceso:** ADMIN/RECEPTIONIST o CUSTOMER propio · **RF:** RF-021 · **DTO:** Page<ReservationView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize,status?,from?,to?,code?`.

**Validación / efecto:** Cliente solo propias; personal operaciones; filtro fechas de llegada [from,to).

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000201",
      "code": "HV-DEMO-001",
      "roomId": "00000000-0000-4000-8000-000000000101",
      "arrival": "2027-01-10",
      "departure": "2027-01-12",
      "guests": 2,
      "channel": "WEB",
      "status": "PENDIENTE",
      "total": "250.00",
      "currency": "PEN",
      "policyVersion": "demo-v1",
      "expiresAt": "2027-01-09T15:15:00Z",
      "checkedInAt": null,
      "checkedOutAt": null,
      "version": 1
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-36 — `GET /reservations/{id}`

**Acceso:** ADMIN/RECEPTIONIST o CUSTOMER propio · **RF:** RF-021 · **DTO:** ReservationDetailView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** 404 uniforme si cliente no dueño; datos contacto solo autorizados.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000201",
  "code": "HV-DEMO-001",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "arrival": "2027-01-10",
  "departure": "2027-01-12",
  "guests": 2,
  "channel": "WEB",
  "status": "PENDIENTE",
  "total": "250.00",
  "currency": "PEN",
  "policyVersion": "demo-v1",
  "expiresAt": "2027-01-09T15:15:00Z",
  "checkedInAt": null,
  "checkedOutAt": null,
  "version": 1,
  "priceBreakdown": [
    {
      "date": "2027-01-10",
      "amount": "100.00",
      "kind": "BASE"
    },
    {
      "date": "2027-01-11",
      "amount": "150.00",
      "kind": "FESTIVE"
    }
  ]
}
```


### EP-37 — `POST /reservations/{id}/cancel`

**Acceso:** ADMIN/RECEPTIONIST o CUSTOMER propio · **RF:** RF-022 · **DTO:** CancelReservation → ReservationView · **Éxito:** 200 · **K:** sí.

**Validación / efecto:** Antes de 14:00 local ingreso; si ya venció persiste EXPIRADA y devuelve conflicto; motivo obligatorio personal.

**Petición JSON:**
```json
{
  "confirmed": true,
  "reason": "Cambio de planes"
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000201",
  "code": "HV-DEMO-001",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "arrival": "2027-01-10",
  "departure": "2027-01-12",
  "guests": 2,
  "channel": "WEB",
  "status": "CANCELADA",
  "total": "250.00",
  "currency": "PEN",
  "policyVersion": "demo-v1",
  "expiresAt": "2027-01-09T15:15:00Z",
  "checkedInAt": null,
  "checkedOutAt": null,
  "version": 2
}
```


### EP-38 — `POST /operations/reservations/{id}/no-show`

**Acceso:** ADMIN/RECEPTIONIST · **RF:** RF-022 · **DTO:** NoShow → ReservationView · **Éxito:** 200 · **K:** sí.

**Validación / efecto:** Solo CONFIRMADA desde día siguiente de llegada; motivo NO_SHOW.

**Petición JSON:**
```json
{
  "reason": "No se presentó"
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000201",
  "code": "HV-DEMO-001",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "arrival": "2027-01-10",
  "departure": "2027-01-12",
  "guests": 2,
  "channel": "WEB",
  "status": "CANCELADA",
  "total": "250.00",
  "currency": "PEN",
  "policyVersion": "demo-v1",
  "expiresAt": "2027-01-09T15:15:00Z",
  "checkedInAt": null,
  "checkedOutAt": null,
  "version": 2
}
```


### EP-39 — `POST /admin/reservations/{id}/critical-cancellation`

**Acceso:** ADMIN · **RF:** RF-022 · **DTO:** CriticalCancellation → ReservationView · **Éxito:** 200 · **K:** sí.

**Validación / efecto:** Excepción ADMIN, verificar incidencia que afecta reserva no iniciada; aviso/reversión única.

**Petición JSON:**
```json
{
  "incidentId": "00000000-0000-4000-8000-000000000401",
  "reason": "Incidencia crítica verificada"
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000201",
  "code": "HV-DEMO-001",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "arrival": "2027-01-10",
  "departure": "2027-01-12",
  "guests": 2,
  "channel": "WEB",
  "status": "CANCELADA",
  "total": "250.00",
  "currency": "PEN",
  "policyVersion": "demo-v1",
  "expiresAt": "2027-01-09T15:15:00Z",
  "checkedInAt": null,
  "checkedOutAt": null,
  "version": 2
}
```


### EP-40 — `POST /operations/reservations/{id}/check-in`

**Acceso:** ADMIN/RECEPTIONIST · **RF:** RF-023 · **DTO:** CheckIn → ReservationView · **Éxito:** 200 · **K:** sí.

**Validación / efecto:** Fecha local llegada desde 14:00 y cuarto libre/limpio/operativo; verificación física.

**Petición JSON:**
```json
{
  "identityVerified": true
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000201",
  "code": "HV-DEMO-001",
  "roomId": "00000000-0000-4000-8000-000000000101",
  "arrival": "2027-01-10",
  "departure": "2027-01-12",
  "guests": 2,
  "channel": "WEB",
  "status": "CHECK_IN",
  "total": "250.00",
  "currency": "PEN",
  "policyVersion": "demo-v1",
  "expiresAt": "2027-01-09T15:15:00Z",
  "checkedInAt": "2027-01-10T19:00:00Z",
  "checkedOutAt": null,
  "version": 3
}
```


### EP-41 — `POST /operations/reservations/{id}/check-out`

**Acceso:** ADMIN/RECEPTIONIST · **RF:** RF-024 · **DTO:** CheckOutView · **Éxito:** 200 · **K:** sí.

**Validación / efecto:** Atómico; tarea única, ocupación libre, limpieza pendiente; sin ajuste de precio.

**Petición JSON:**
```json
{}
```

**Respuesta HTTP 200:**
```json
{
  "reservation": {
    "id": "00000000-0000-4000-8000-000000000201",
    "code": "HV-DEMO-001",
    "roomId": "00000000-0000-4000-8000-000000000101",
    "arrival": "2027-01-10",
    "departure": "2027-01-12",
    "guests": 2,
    "channel": "WEB",
    "status": "FINALIZADA",
    "total": "250.00",
    "currency": "PEN",
    "policyVersion": "demo-v1",
    "expiresAt": "2027-01-09T15:15:00Z",
    "checkedInAt": "2027-01-10T19:00:00Z",
    "checkedOutAt": "2027-01-12T17:00:00Z",
    "version": 4
  },
  "cleaningTaskId": "00000000-0000-4000-8000-000000000301"
}
```


### EP-42 — `GET /admin/rates/base`

**Acceso:** ADMIN · **RF:** RF-025 · **DTO:** Page<BaseRateView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize,typeId?`.

**Validación:** autorización, paginación y filtros del contrato general.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000801",
      "typeId": "00000000-0000-4000-8000-000000000011",
      "amount": "100.00",
      "currency": "PEN",
      "effectiveAt": "2027-01-09T15:00:00Z",
      "version": 1
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-43 — `PUT /admin/room-types/{id}/base-rate`

**Acceso:** ADMIN · **RF:** RF-025 · **DTO:** SetBaseRate → BaseRateView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Vigencia desde commit, historial; version 0 solo alta; conservar cotización ya congelada.

**Petición JSON:**
```json
{
  "amount": "100.00",
  "expectedVersion": 0
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000801",
  "typeId": "00000000-0000-4000-8000-000000000011",
  "amount": "100.00",
  "currency": "PEN",
  "effectiveAt": "2027-01-09T15:00:00Z",
  "version": 1
}
```


### EP-44 — `GET /admin/rates/festive`

**Acceso:** ADMIN · **RF:** RF-026 · **DTO:** Page<FestiveRateView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize,typeId?,active?`.

**Validación:** autorización, paginación y filtros del contrato general.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000801",
      "typeId": "00000000-0000-4000-8000-000000000011",
      "startDate": "2027-01-11",
      "endDate": "2027-01-12",
      "amount": "150.00",
      "currency": "PEN",
      "active": true,
      "version": 1
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-45 — `POST /admin/rates/festive`

**Acceso:** ADMIN · **RF:** RF-026 · **DTO:** CreateFestiveRate → FestiveRateView · **Éxito:** 201 · **K:** no.

**Validación / efecto:** Sin solapes activos del tipo; contiguas válidas.

**Petición JSON:**
```json
{
  "typeId": "00000000-0000-4000-8000-000000000011",
  "startDate": "2027-01-11",
  "endDate": "2027-01-12",
  "amount": "150.00"
}
```

**Respuesta HTTP 201:**
```json
{
  "id": "00000000-0000-4000-8000-000000000801",
  "typeId": "00000000-0000-4000-8000-000000000011",
  "startDate": "2027-01-11",
  "endDate": "2027-01-12",
  "amount": "150.00",
  "currency": "PEN",
  "active": true,
  "version": 1
}
```


### EP-46 — `PATCH /admin/rates/festive/{id}`

**Acceso:** ADMIN · **RF:** RF-026 · **DTO:** UpdateFestiveRate → FestiveRateView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Intervalo editable con control; preservar historia y precios congelados.

**Petición JSON:**
```json
{
  "amount": "160.00",
  "active": true,
  "version": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000801",
  "typeId": "00000000-0000-4000-8000-000000000011",
  "startDate": "2027-01-11",
  "endDate": "2027-01-12",
  "amount": "160.00",
  "currency": "PEN",
  "active": true,
  "version": 2
}
```


### EP-47 — `GET /public/quote`

**Acceso:** Público · **RF:** RF-027 · **DTO:** QuoteView · **Éxito:** 200 · **K:** no.

**Query:** `roomId,arrival,departure,guests`.

**Validación / efecto:** Cuarto publicado; precio calculado en servidor, no garantiza inventario.

CR-02 (T08): obtener el snapshot en Website y vincular policyVersion, policyTextRevision y policyText al quoteToken junto con los datos de precio, audiencia y vigencia. El texto presentado y vinculado debe incluir tanto operationalText como displayText, exactamente como se muestran. Si falta política publicada, la cotización está indisponible.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "roomId": "00000000-0000-4000-8000-000000000101",
  "arrival": "2027-01-10",
  "departure": "2027-01-12",
  "guests": 2,
  "currency": "PEN",
  "nights": [
    {
      "date": "2027-01-10",
      "amount": "100.00",
      "kind": "BASE"
    },
    {
      "date": "2027-01-11",
      "amount": "150.00",
      "kind": "FESTIVE"
    }
  ],
  "total": "250.00",
  "policyVersion": "demo-v1",
  "policyTextRevision": 1,
  "policyText": "Condiciones de demostración",
  "quoteToken": "<token-opaco-de-ejemplo>"
}
```


### EP-48 — `GET /operations/quote`

**Acceso:** ADMIN/RECEPTIONIST · **RF:** RF-027 · **DTO:** QuoteView · **Éxito:** 200 · **K:** no.

**Query:** `roomId,arrival,departure,guests`.

**Validación / efecto:** Cotizar activas no publicadas también; revalidación posterior.

Vincular al token el mismo snapshot textual de CR-02 que en EP-47.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "roomId": "00000000-0000-4000-8000-000000000101",
  "arrival": "2027-01-10",
  "departure": "2027-01-12",
  "guests": 2,
  "currency": "PEN",
  "nights": [
    {
      "date": "2027-01-10",
      "amount": "100.00",
      "kind": "BASE"
    },
    {
      "date": "2027-01-11",
      "amount": "150.00",
      "kind": "FESTIVE"
    }
  ],
  "total": "250.00",
  "policyVersion": "demo-v1",
  "policyTextRevision": 1,
  "policyText": "Condiciones de demostración",
  "quoteToken": "<token-opaco-de-ejemplo>"
}
```


### EP-49 — `POST /reservations/{id}/payments`

**Acceso:** ADMIN/RECEPTIONIST o CUSTOMER propio · **RF:** RF-019, RF-028 · **DTO:** SimulatePayment → PaymentResult · **Éxito:** 201 · **K:** sí.

**Validación / efecto:** Servidor interpreta escenario permitido; monto congelado, sin tarjeta ni estado solicitado; rechazo registrado 201 con RECHAZADO y reserva PENDIENTE; expirado 409.

**Petición JSON:**
```json
{
  "scenario": "STANDARD_DEMO"
}
```

**Respuesta HTTP 201:**
```json
{
  "payment": {
    "id": "00000000-0000-4000-8000-000000000601",
    "reservationId": "00000000-0000-4000-8000-000000000201",
    "status": "APROBADO",
    "amount": "250.00",
    "currency": "PEN",
    "recordedAt": "2027-01-09T15:03:00Z",
    "reversal": null,
    "label": "DEMOSTRACIÓN — sin validez fiscal"
  },
  "reservation": {
    "id": "00000000-0000-4000-8000-000000000201",
    "code": "HV-DEMO-001",
    "roomId": "00000000-0000-4000-8000-000000000101",
    "arrival": "2027-01-10",
    "departure": "2027-01-12",
    "guests": 2,
    "channel": "WEB",
    "status": "CONFIRMADA",
    "total": "250.00",
    "currency": "PEN",
    "policyVersion": "demo-v1",
    "expiresAt": "2027-01-09T15:15:00Z",
    "checkedInAt": null,
    "checkedOutAt": null,
    "version": 2
  }
}
```


### EP-50 — `GET /reservations/{id}/payments`

**Acceso:** ADMIN/RECEPTIONIST o CUSTOMER propio · **RF:** RF-029 · **DTO:** Page<PaymentView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize`.

**Validación / efecto:** Intentos y reversión si existe; acceso por reserva; rotulado DEMOSTRACIÓN.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000601",
      "reservationId": "00000000-0000-4000-8000-000000000201",
      "status": "APROBADO",
      "amount": "250.00",
      "currency": "PEN",
      "recordedAt": "2027-01-09T15:03:00Z",
      "reversal": null,
      "label": "DEMOSTRACIÓN — sin validez fiscal"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-51 — `GET /reservations/{id}/payments/{paymentId}`

**Acceso:** ADMIN/RECEPTIONIST o CUSTOMER propio · **RF:** RF-029 · **DTO:** PaymentView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Constancia interna JSON; verificar relación pago/reserva y propietario.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000601",
  "reservationId": "00000000-0000-4000-8000-000000000201",
  "status": "APROBADO",
  "amount": "250.00",
  "currency": "PEN",
  "recordedAt": "2027-01-09T15:03:00Z",
  "reversal": null,
  "label": "DEMOSTRACIÓN — sin validez fiscal"
}
```


### EP-52 — `GET /me/notifications`

**Acceso:** Autenticado propio · **RF:** RF-031 · **DTO:** Page<NotificationView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize,unread?`.

**Validación:** autorización, paginación y filtros del contrato general.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000701",
      "kind": "RESERVATION_CONFIRMED",
      "message": "Reserva confirmada (demo)",
      "resourceId": "00000000-0000-4000-8000-000000000201",
      "createdAt": "2027-01-09T15:03:00Z",
      "readAt": null
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-53 — `PUT /me/notifications/{id}/read`

**Acceso:** Autenticado propio · **RF:** RF-031 · **DTO:** NotificationView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Primera marca permanece; 404 ajeno.

**Petición JSON:**
```json
{}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000701",
  "kind": "RESERVATION_CONFIRMED",
  "message": "Reserva confirmada (demo)",
  "resourceId": "00000000-0000-4000-8000-000000000201",
  "createdAt": "2027-01-09T15:03:00Z",
  "readAt": "2027-01-09T15:05:00Z"
}
```


### EP-54 — `GET /admin/reports/occupancy`

**Acceso:** ADMIN · **RF:** RF-032 · **DTO:** OccupancyReport · **Éxito:** 200 · **K:** no.

**Query:** `from,to`.

**Validación / efecto:** Noches cerradas; denominador 0 => percentage:null; RN-018.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "from": "2027-01-01",
  "to": "2027-01-03",
  "occupiedRoomNights": 1,
  "eligibleRoomNights": 4,
  "percentage": "25.00",
  "asOf": "2027-01-09T15:00:00Z"
}
```


### EP-55 — `GET /admin/reports/revenue`

**Acceso:** ADMIN · **RF:** RF-033 · **DTO:** RevenueReport · **Éxito:** 200 · **K:** no.

**Query:** `from,to`.

**Validación / efecto:** Reversión por fecha propia; neto puede negativo.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "from": "2027-01-01",
  "to": "2027-01-03",
  "gross": "300.00",
  "reversed": "100.00",
  "net": "200.00",
  "currency": "PEN",
  "mode": "SIMULADO",
  "asOf": "2027-01-09T15:00:00Z"
}
```


### EP-56 — `GET /admin/reports/reservations`

**Acceso:** ADMIN · **RF:** RF-034 · **DTO:** ReservationsReport · **Éxito:** 200 · **K:** no.

**Query:** `from,to,status?,channel?`.

**Validación / efecto:** Creadas en periodo, estado actual; sin duplicar joins.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "from": "2027-01-01",
  "to": "2027-01-03",
  "groups": [
    {
      "status": "CONFIRMADA",
      "channel": "WEB",
      "count": 1
    }
  ],
  "asOf": "2027-01-09T15:00:00Z"
}
```


### EP-57 — `GET /admin/audit`

**Acceso:** ADMIN · **RF:** RF-035 · **DTO:** Page<AuditView> · **Éxito:** 200 · **K:** no.

**Query:** `page,pageSize,from?,to?,action?,result?`.

**Validación / efecto:** Append-only; no secretos, PII innecesaria ni edición.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "items": [
    {
      "id": "00000000-0000-4000-8000-000000000901",
      "actorId": "00000000-0000-4000-8000-000000000001",
      "role": "CUSTOMER",
      "action": "ReservationCreated",
      "resourceId": "00000000-0000-4000-8000-000000000201",
      "at": "2027-01-09T15:00:00Z",
      "result": "SUCCESS",
      "correlationId": "demo-001"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```


### EP-58 — `GET /public/website`

**Acceso:** Público · **RF:** RF-036 · **DTO:** PublicWebsiteView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Solo contenido publicado; etiqueta demo, catálogo por contrato enlazado.

Cuando aún no existe una política ejecutable aprobada con revisión publicada, EP-58 y EP-59 devuelven `policy: null`. En esa situación EP-65 y la consulta modular de política vigente para Billing indican indisponibilidad (503). Los horarios de los ejemplos son sintéticos.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "site": {
    "name": "Hospedaje Vargas",
    "title": "Tu estadía en Ayacucho",
    "description": "Prototipo académico",
    "demo": true,
    "cover": {
      "id": "00000000-0000-4000-8000-000000000501",
      "url": "/media/room-101-v1.webp"
    },
    "version": 1
  },
  "services": [
    {
      "id": "00000000-0000-4000-8000-000000000502",
      "name": "Servicio de ejemplo",
      "description": "Dato sintético",
      "published": true,
      "version": 1
    }
  ],
  "contact": {
    "phone": null,
    "email": "contacto@example.test",
    "locationText": "Huamanga (caso académico)",
    "version": 1
  },
  "policy": {
    "version": "demo-v1",
    "displayText": "Condiciones de demostración",
    "checkInFrom": "14:00",
    "checkOutBy": "12:00",
    "holdMinutes": 15,
    "ordinaryCancellation": "BEFORE_CHECK_IN_TIME",
    "revision": 1
  },
  "gallery": [],
  "catalogPath": "/api/v1/public/rooms"
}
```


### EP-59 — `GET /admin/website`

**Acceso:** ADMIN · **RF:** RF-037, RF-038, RF-039, RF-040 · **DTO:** AdminWebsiteView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Configuración editable; no PII de clientes.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "site": {
    "name": "Hospedaje Vargas",
    "title": "Tu estadía en Ayacucho",
    "description": "Prototipo académico",
    "demo": true,
    "cover": {
      "id": "00000000-0000-4000-8000-000000000501",
      "url": "/media/room-101-v1.webp"
    },
    "version": 1
  },
  "services": [
    {
      "id": "00000000-0000-4000-8000-000000000502",
      "name": "Servicio de ejemplo",
      "description": "Dato sintético",
      "published": true,
      "version": 1
    }
  ],
  "contact": {
    "phone": null,
    "email": "contacto@example.test",
    "locationText": "Huamanga (caso académico)",
    "version": 1
  },
  "policy": {
    "version": "demo-v1",
    "displayText": "Condiciones de demostración",
    "checkInFrom": "14:00",
    "checkOutBy": "12:00",
    "holdMinutes": 15,
    "ordinaryCancellation": "BEFORE_CHECK_IN_TIME",
    "revision": 1
  },
  "gallery": []
}
```


### EP-60 — `PUT /admin/website/general`

**Acceso:** ADMIN · **RF:** RF-037 · **DTO:** UpdateSite → SiteView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Texto plano, no HTML libre; demo no se oculta por edición.

**Petición JSON:**
```json
{
  "name": "Hospedaje Vargas",
  "title": "Tu estadía en Ayacucho",
  "description": "Prototipo académico",
  "version": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "name": "Hospedaje Vargas",
  "title": "Tu estadía en Ayacucho",
  "description": "Prototipo académico",
  "demo": true,
  "cover": {
    "id": "00000000-0000-4000-8000-000000000501",
    "url": "/media/room-101-v1.webp"
  },
  "version": 2
}
```


### EP-61 — `PUT /admin/website/cover`

**Acceso:** ADMIN · **RF:** RF-037 · **DTO:** CoverUpload → SiteView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** multipart; media durable y autorizada; invalidar versión.

**Petición (campos multipart, representación ilustrativa):**
```json
{
  "file": "<binario JPG/PNG/WebP>",
  "version": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "name": "Hospedaje Vargas",
  "title": "Tu estadía en Ayacucho",
  "description": "Prototipo académico",
  "demo": true,
  "cover": {
    "id": "00000000-0000-4000-8000-000000000501",
    "url": "/media/room-101-v1.webp"
  },
  "version": 2
}
```


### EP-62 — `POST /admin/website/services`

**Acceso:** ADMIN · **RF:** RF-038 · **DTO:** CreateService → ServiceView · **Éxito:** 201 · **K:** no.

**Validación / efecto:** No afirmar servicios reales no validados.

**Petición JSON:**
```json
{
  "name": "Servicio de ejemplo",
  "description": "Dato sintético",
  "published": true
}
```

**Respuesta HTTP 201:**
```json
{
  "id": "00000000-0000-4000-8000-000000000502",
  "name": "Servicio de ejemplo",
  "description": "Dato sintético",
  "published": true,
  "version": 1
}
```


### EP-63 — `PATCH /admin/website/services/{id}`

**Acceso:** ADMIN · **RF:** RF-038 · **DTO:** UpdateService → ServiceView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Editar nombre/descripción/publicación; no borrar historia.

**Petición JSON:**
```json
{
  "published": false,
  "version": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000502",
  "name": "Servicio de ejemplo",
  "description": "Dato sintético",
  "published": false,
  "version": 2
}
```


### EP-64 — `PUT /admin/website/contact`

**Acceso:** ADMIN · **RF:** RF-038 · **DTO:** UpdateContact → ContactView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Datos autorizados; no dirección inventada; validar email/teléfono.

**Petición JSON:**
```json
{
  "phone": null,
  "email": "contacto@example.test",
  "locationText": "Huamanga (caso académico)",
  "version": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "phone": null,
  "email": "contacto@example.test",
  "locationText": "Huamanga (caso académico)",
  "version": 2
}
```


### EP-65 — `PUT /admin/website/policy-text`

**Acceso:** ADMIN · **RF:** RF-039 · **DTO:** UpdatePolicyText → PolicyView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Solo una de las frases complementarias predefinidas: «Para más información, comuníquese con el hospedaje.», «Gracias por elegir nuestro hospedaje.» o «Consulte las condiciones antes de reservar.». Cualquier otro texto se rechaza con 400. `operationalText` se genera a partir de la política ejecutable; horarios, vencimiento, cancelación y versión ejecutable no son editables aquí. Preservar el snapshot aceptado.

**Petición JSON:**
```json
{
  "displayText": "Gracias por elegir nuestro hospedaje.",
  "revision": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "version": "demo-v1",
  "displayText": "Gracias por elegir nuestro hospedaje.",
  "checkInFrom": "14:00",
  "checkOutBy": "12:00",
  "holdMinutes": 15,
  "ordinaryCancellation": "BEFORE_CHECK_IN_TIME",
  "revision": 2,
  "operationalText": "Ingreso desde las 14:00; salida hasta las 12:00; plazo de reserva pendiente: 15 minutos. Cancelación ordinaria antes de la hora de ingreso."
}
```


### EP-66 — `POST /admin/website/gallery`

**Acceso:** ADMIN · **RF:** RF-040 · **DTO:** GalleryUpload → GalleryView · **Éxito:** 201 · **K:** no.

**Validación / efecto:** P1 multipart; almacenamiento compartido.

**Petición (campos multipart, representación ilustrativa):**
```json
{
  "file": "<binario JPG/PNG/WebP>",
  "caption": "Foto demo",
  "position": 1,
  "published": true
}
```

**Respuesta HTTP 201:**
```json
{
  "id": "00000000-0000-4000-8000-000000000503",
  "photo": {
    "id": "00000000-0000-4000-8000-000000000501",
    "url": "/media/room-101-v1.webp"
  },
  "caption": "Foto demo",
  "position": 1,
  "published": true,
  "version": 1
}
```


### EP-67 — `PATCH /admin/website/gallery/{id}`

**Acceso:** ADMIN · **RF:** RF-040 · **DTO:** UpdateGallery → GalleryView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** P1; retirar sin borrar archivo referenciado; orden estable.

**Petición JSON:**
```json
{
  "caption": "Foto demo",
  "position": 2,
  "published": false,
  "version": 1
}
```

**Respuesta HTTP 200:**
```json
{
  "id": "00000000-0000-4000-8000-000000000503",
  "photo": {
    "id": "00000000-0000-4000-8000-000000000501",
    "url": "/media/room-101-v1.webp"
  },
  "caption": "Foto demo",
  "position": 2,
  "published": false,
  "version": 2
}
```


### EP-68 — `GET /auth/csrf`

**Acceso:** Público · **RF:** RF-005 · **DTO:** CsrfView · **Éxito:** 200 · **K:** no.

**Validación / efecto:** Auxiliar técnico; emitir cookie antiforgery y token de petición, no-store; renovar después de login/logout.

**Petición JSON:**
Sin cuerpo.

**Respuesta HTTP 200:**
```json
{
  "requestToken": "<token-antiforgery-opaco>"
}
```

## 4. Variantes críticas de respuesta

- Pago rechazado: 201 con `payment.status=RECHAZADO`, reserva PENDIENTE, mismo expiresAt; el intento de prueba está persistido. Reintentar con nueva clave solo si la intención es un nuevo intento. Pago vencido: 409 `RESERVATION_EXPIRED` y estado persistido EXPIRADA, no pago aprobado.
- Precio cambiado: 409 `QUOTE_CHANGED`, extensión `newQuote` con QuoteView completo, volver a mostrar y solicitar aceptación explícita; usar clave nueva si cambia la intención. Disponibilidad perdida: 409 `ROOM_UNAVAILABLE`, volver a búsqueda.
- Idempotencia: replay devuelve status/body originales y header `Idempotency-Replayed: true`, después de verificar permiso vigente; el cliente vuelve a GET para estado actual. Los datos guardados de respuesta se limitan a IDs/estado/importe no secreto, con reconstrucción autorizada; no almacenar sesiones ni contraseñas. Si autorización cambió, 403/404/401 en vez de replay.
- Incidencia crítica: respuesta IncidentView y tablero muestra compromisos afectados; no cancelar en automático. Para operaciones de mantenimiento una reserva previa activa solapada produce 409.
- El listado de disponibilidad devuelve únicamente candidatos con una cotización válida calculada en el servidor; la reserva vuelve a validar todos los datos.
- Si una operación requiere decisión H-01/02 no aprobada, no habilitarla en implementación hasta resolución documental. No sustituirla por una regla tácita.

## 5. Contratos técnicos no públicos

`GET /health/live` y `/health/ready`: accesibles solo en red interna/healthcheck; 200 si sano, 503 si DB/esquema no disponible; Redis degradado no impide readiness. Respuesta mínima sin cadena de conexión, nombres de clientes ni excepciones. OpenAPI (`/openapi/...`) en desarrollo o acceso administrativo autorizado; no una API pública de gestión. Job ExpireDueReservations (RF-020), OutboxRelay (RF-030), AppendAudit (RF-035) descritos en LLD-04. No crear un endpoint para cambiar estados arbitrariamente.
