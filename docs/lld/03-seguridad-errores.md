# LLD-03 — Autenticación, autorización y ProblemDetails

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 06** · 10/12/2026 · **Estado:** diseño propuesto, pendiente de aprobación y verificación. No es código ejecutable ni evidencia de pruebas.

## 1. Flujo de autenticación y sesiones (ADR-006)

1. SPA GET /api/v1/auth/csrf: servidor crea/recupera cookie antiforgery protegida, devuelve requestToken JSON no-store. Frontend lo mantiene en memoria y lo envía en `X-CSRF-TOKEN` en cada mutación. No confundir con cookie de sesión. Validar antiforgery explícitamente para POST/PUT/PATCH/DELETE, incluidos login anónimo, registro y logout; usar filtro MVC global para métodos no seguros con excepción solo interna justificada. No confiar en middleware que no valide JSON o DELETE; pruebas negativas por método. [T1]
2. Registro solo sin sesión, asigna CUSTOMER en servidor y no autoasigna rol ni privilegios; puede mostrar login posterior. Contraseña 12..128 y correo normalizado único, Identity password hasher, no almacenar texto. Login genérico ante credenciales incorrectas, desactivación o cuenta no existente; límite por clave normalizada persistente (HMAC de correo normalizado, secreto protegido) incluso inexistente, 5 fallos en 15 min y bloqueo 15 min propuesto; protección adicional por origen confiable, límite técnico inicial 20 intentos/min/IP a revisar con pruebas, no revelar existencia. Lock y actualizar throttle atómicamente entre réplicas. No registrar contraseña/token/cuerpo. Si requiere reintento, 429 con Retry-After genérico.
3. Cookie `__Host-hv-session` (propuesta): Secure, HttpOnly, SameSite=Lax, Path=/, sin Domain, no persistir en localStorage. Ticket protegido por ASP.NET Data Protection con id de sesión opaco e identidad mínima; referencia a fila DB, no confiar en rol serializado. Claves compartidas, mismo ApplicationName, cifrado en reposo con certificado gestionado, acceso restringido, backup con claves de descifrado protegidas. No incluir credenciales en repo. Sesión creada/revocada en DB y cookie solo emitida tras commit. Renovar requestToken tras autenticación/cambio de identidad, y tras logout. Login no usa redirect HTTP de API: devuelve destino interno permitido; validar lista de rutas según rol y bloquear URL externa, `//`, codificaciones evasivas.
4. Cada petición protegida: comprobar ticket, sesión existente, no revocada, hora efectiva < LastSeen+30 min y < CreatedAt+8h, cuenta activa, rol actual y RoleVersion; actualizar LastSeen monotónicamente si válida, nunca después de revocada/expirada. Operación de lectura autorizada en su snapshot; mutación crítica revalida cuenta/sesión bajo lock del actor y recursos según LLD-04. Si logout gana lock primero, mutación no se ejecuta; si la mutación ya fue autorizada y gana, puede completar antes de logout. No prometer cancelar una operación ya comprometida. Si DB no responde, fallar cerrado 503 (no confiar en cookie). Identity security stamp/RoleVersion cambia al cambiar rol/estado/credencial; revocar sesiones en misma UoW. Logout revoca solo sesión actual; borrar cookie tras commit; peticiones siguientes 401. Logout repetido con sesión ya inválida puede devolver 401 y limpiar cookie local, no crea estado.
5. Roles de personal se crean por ADMIN; proteger último activo con guardia de administración global en DB, serializar cambios de cuenta y tareas; no desactivar trabajador en curso y exigir reasignación de pendientes dentro de flujo válido. Inicializar primer ADMIN mediante comando de arranque autorizado y secreto externo, sin contraseña pública, sin endpoint de bootstrap anónimo. Cliente solo perfil P1 (nombre/contacto), no email de acceso/rol. Recuperación de contraseña se difiere hasta spec/canal aprobados; no OTP ficticio.

## 2. Políticas de autorización

| Política | Roles | Verificación de recurso |
|---|---|---|
| Public | cualquiera | activo/publicado, DTO mínimo |
| AnonymousOnly | sin sesión | registro/login, no escalada |
| ActiveSession | los cuatro | sesión y cuenta vigentes |
| AdminOnly | ADMIN | gestión, reportes, auditoría y excepción crítica |
| ReceptionOperations | ADMIN, RECEPTIONIST | reserva y operaciones autorizadas; no edición de tarifa/rol |
| CustomerSelf | CUSTOMER | ownerId desde cuenta; reserva/pago/perfil propios |
| ReservationAccess | ADMIN, RECEPTIONIST, CUSTOMER | CUSTOMER ownerId; comprobar pago asociado |
| AssignedHousekeeping | HOUSEKEEPING | assigneeId igual a actor, tarea y cuarto corresponden; no huésped |
| OwnNotification | los cuatro | recipientId coincide |

La matriz normativa es [03-actores-y-flujos](../03-actores-y-flujos.md). Guardas de React no cuentan como autorización. Filtrar antes de paginar/contar, resolver IDs bajo permiso y revalidar asignación/estado bajo lock. 401 anónimo/sesión inválida, 403 rol prohibido, 404 uniforme para recursos ajenos o inexistentes en consultas/acciones permitidas por rol. No filtrar existencia en error, código de reserva o tiempo de respuesta deliberadamente diferente. Nunca permitir ADMIN completar tareas como limpieza. Incidencia desde limpieza debe vincularse a tarea propia y cuarto correspondiente. La autorización de operación no implica que estado/fecha sea válido.

## 3. Canal y superficie HTTP

HTTPS de extremo a Nginx origen, Full (strict) Cloudflare; red privada Nginx→API; configurar forwarded headers solo desde proxy conocido, ignorar encabezados de cliente falsificables. CORS cerrado a mismo origen, Vite proxy desarrollo; no wildcard con credenciales. HSTS producción, CSP sin HTML dinámico no confiable, frame-ancestors none, nosniff, política referrer restrictiva. Validar body y content-type, límite 5 MiB por imagen con margen controlado multipart, límites generales de cuerpo, cancelación/timeouts; parámetros SQL por EF/Npgsql, nunca interpolar entrada. No exponer DB/Redis ni rutas diagnóstico público. API privada, disponibilidad y contenido dinámico no cacheados por CDN; Cache-Control no-store para sesión/errores privados. No loguear query con datos privados, tokens, headers de autenticación, payload de pago o PII. DTO públicos no contienen número interno cuando no es necesario; limpieza sin nombre/identificación del huésped. Almacenamiento media fuera de webroot de ejecución, nombre generado, solo raster decodificado y optimizado, no rutas aportadas. Imágenes retiradas/no autorizadas: revocar publicación/purgar CDN, mantener bytes referenciados según política de retención.

## 4. Error contractual (RFC 9457)

Usar `application/problem+json` conforme RFC 9457 [T2], AddProblemDetails/IProblemDetailsService y adaptación de validaciones MVC/errores de autorización [T3]. API responde status HTTP correspondiente, no redirect 302 a login; no stacktrace/SQL/cookie ni PII. type URI-reference estable `urn:hv:problem:<code-en-minuscula>`; title breve en español; status entero; detail explicativo seguro; instance opaco URN de ocurrencia, traceId y code estable. `errors` mapa campo→mensajes si validación. No parsear detail en frontend; usar code y status. Si proxy produce 502/504 no JSON, cliente usa fallback seguro, no presume que escritura no ocurrió.

| HTTP | code | Semántica y acción del cliente |
|---:|---|---|
| 400 | VALIDATION_ERROR / INVALID_REQUEST / CSRF_INVALID / IDEMPOTENCY_KEY_REQUIRED | formato/entrada no válida, token ausente; corregir o renovar CSRF; no mutación |
| 401 | AUTHENTICATION_REQUIRED / INVALID_CREDENTIALS | sin sesión válida, login genérico; renovar sesión |
| 403 | FORBIDDEN | rol/operación prohibida; no reintentar |
| 404 | RESOURCE_NOT_FOUND | inexistente o ajeno; mismo cuerpo |
| 409 | ROOM_UNAVAILABLE | superposición/exclusión o inventario ya no elegible; volver a buscar |
| 409 | QUOTE_CHANGED | precio/política nueva; mostrar newQuote si autorizado |
| 409 | RESERVATION_EXPIRED / INVALID_TRANSITION | estado/plazo incompatible; releer; expiry puede persistirse |
| 409 | ROOM_NOT_READY / ACTIVE_STAY_EXISTS / MAINTENANCE_CONFLICT | bloqueo operativo u ocupación; resolver condición |
| 409 | IDEMPOTENCY_KEY_REUSED / VERSION_CONFLICT / DUPLICATE_RESOURCE | clave con contenido distinto, edición vieja o unicidad |
| 409 | LAST_ADMIN / WORKER_TASK_CONFLICT | cambio de cuenta no permitido |
| 413 | PAYLOAD_TOO_LARGE | archivo/cuerpo supera límite |
| 415 | UNSUPPORTED_MEDIA_TYPE | formato no admitido |
| 422 | BUSINESS_VALIDATION | contenido válido sintácticamente pero fechas/capacidad/datos incumplen reglas estáticas |
| 429 | RATE_LIMITED | respetar Retry-After; no indicar si cuenta existe |
| 500 | INTERNAL_ERROR | fallo inesperado, correlación y logs seguros |
| 503 | TEMPORARILY_UNAVAILABLE | DB/lock/reintentos agotados o resultado de commit incierto; consultar/reintentar misma clave |

Ejemplo de conflicto:

```json
{
  "type": "urn:hv:problem:room-unavailable",
  "title": "Habitación no disponible",
  "status": 409,
  "detail": "Las fechas seleccionadas ya no están disponibles. Realiza una nueva búsqueda.",
  "instance": "urn:hv:request:demo-001",
  "code": "ROOM_UNAVAILABLE",
  "traceId": "demo-001"
}
```

Ejemplo validación:

```json
{
  "type": "urn:hv:problem:validation-error",
  "title": "Datos no válidos",
  "status": 400,
  "detail": "Revisa los campos indicados.",
  "instance": "urn:hv:request:demo-002",
  "code": "VALIDATION_ERROR",
  "traceId": "demo-002",
  "errors": {"guests": ["Debe ser un entero positivo."]}
}
```

Mapeo PostgreSQL por SQLSTATE y nombre de constraint conocido: 23P01 exclusión de asignaciones → ROOM_UNAVAILABLE; exclusión festiva → conflicto de rango; 23505 unicidad según restricción (email, habitación, idempotencia, pago/tarea); no devolver nombre SQL. 40001/40P01 (serialización/deadlock) y 55P03 (lock timeout) son transitorios bajo política acotada LLD-04; otros errores de DB no se disfrazan como 409. Un 409 no implica necesariamente rollback de expiración legítima; respuesta describe estado persistido. Auditoría de rechazo relevante en transacción separada; si DB caída, log y alerta, no afirmar auditoría durable.

## 5. Referencias técnicas verificadas para el diseño

- T1 Microsoft Learn, [Antiforgery en ASP.NET Core 10](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0).
- T2 IETF, [RFC 9457 — Problem Details for HTTP APIs](https://www.rfc-editor.org/rfc/rfc9457.html), julio 2023 (reemplaza RFC 7807).
- T3 Microsoft Learn, [Handle errors in ASP.NET Core APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api?view=aspnetcore-10.0).
- Complemento: fuentes del [HLD](../arquitectura/02-referencias-y-validacion.md), especialmente Data Protection, PostgreSQL y proxy. Las configuraciones exactas se comprobarán en las pruebas futuras, no fueron ejecutadas en Fase 06.
