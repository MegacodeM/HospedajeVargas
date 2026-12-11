# BD-02 — Diccionario físico de datos PostgreSQL

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 07** · **Estado:** propuesta documental para aprobación. No hay migraciones ejecutadas, base creada ni resultados de pruebas.

## Convenciones físicas
- `NN` = NOT NULL; `NULL` = admite nulo; `NN=valor` = valor inicial propuesto; sin valor indicado, el comando autorizado proporciona el dato. `GENERATED STORED` = calculado por PostgreSQL. UUID generados en servidor, no UUID vacío; para Identity respetar mapeo del proveedor. `timestamptz` guarda instantes; UTC en aplicación/sesión DB y America/Lima para fechas de alojamiento. `date` local, `time(0)` local. `numeric(12,2)` PEN, exacto, valida escala antes de persistir (PostgreSQL puede redondear al convertir). `varchar(n)` límite técnico de caracteres; validar trim/no vacío/catálogos en aplicación y CHECK cuando posible. `bigint` versiones positivas salvo excepciones indicadas. No guardar contraseñas, cookies o PAN; hashes de Identity son privados. Los textos de enum del CHECK representan literales SQL entre comillas en la futura migración. Nombres snake_case; FKs RESTRICT, nunca cascada de eliminación de histórico. FK compuestas con MATCH SIMPLE: si componente opcional nulo, no se comprueba; los CHECK deben asegurar la coherencia cuando aplica.
- Las tablas estándar Identity son una propuesta de mapeo `IdentityDbContext` con UUID, rol único y schema de Identity compatible con .NET 10; confirmar la versión real del modelo generado (features no usadas, como passkeys, no se activan; si el proveedor genera tabla técnica extra, actualizar diccionario/ADR antes de migrar). No crear una segunda cuenta ni hash propio. `user_roles` PK compuesta de Identity + UNIQUE user_id; exactamente un rol por cuenta al finalizar UoW, protegido por aplicación/guardia administrativa y tests. `user_claims`, `role_claims`, `user_logins`, `user_tokens` no amplían el alcance.
- La tabla de idempotencia es técnica del host, ubicada en identity para no introducir octavo esquema; su escritura solo por coordinador. El `http_status` y demás nulos transitorios nunca pueden quedar nulos tras commit: proponer constraint trigger diferido de completitud o prueba obligatoria UoW; no publicar esta fila como resultado. Evitar almacenar contacto o secretos; replay reconstruye desde snapshot no sensible y referencias históricas autorizadas.
- El detalle es diseño físico propuesto y no migración ejecutable. `Quote`, objetos de valor de fecha/dinero y `*Report` son cálculos/DTO, no tablas. `policy_snapshot` se representa por referencias inmutables a policy y policy_texts. `Room.PhotoId` se proyecta desde foto vigente. `RoomAllocation.Id` lógico se mapea a reservation_id como PK compartida (sin UUID redundante). Historial de tipos/capacidad/bloqueos, versiones de tarifa y política, auditoría y eventos no se borran en MVP. 

**Inventario:** 49 tablas propuestas (incluye compatibilidad Identity y ocho tablas outbox), 359 campos; no incluye tablas técnicas de EF de historial de migraciones. P1 gallery_items; perfil P1 usa users existente.

## identity (11 tablas)

### `identity.users` — P0

Cuenta ASP.NET Core Identity (IdentityUser<Guid> ampliado).

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Identificador opaco generado en servidor. |
| `user_name` | `varchar(256)` | NN | Igual al email de acceso en MVP; no modificable vía perfil. |
| `normalized_user_name` | `varchar(256)` | NN | Nombre normalizado por Identity. |
| `email` | `varchar(254)` | NN | Correo de acceso. |
| `normalized_email` | `varchar(256)` | NN | Correo normalizado, unicidad obligatoria. |
| `email_confirmed` | `boolean` | NN=false | No afirmar verificación si no hay canal; no exigirla en demo. |
| `password_hash` | `text` | NN | Hash de Identity; nunca texto plano. |
| `security_stamp` | `text` | NN | Marca de seguridad de Identity. |
| `concurrency_stamp` | `text` | NN | Control de concurrencia propio de Identity. |
| `phone_number` | `varchar(30)` | NULL | Contacto opcional. |
| `phone_number_confirmed` | `boolean` | NN=false | Sin SMS en MVP. |
| `two_factor_enabled` | `boolean` | NN=false | 2FA fuera de MVP. |
| `lockout_end` | `timestamptz` | NULL | Bloqueo Identity si se usa; throttle persistente sigue siendo autoridad de límite. |
| `lockout_enabled` | `boolean` | NN=true | Configuración de cuenta. |
| `access_failed_count` | `integer` | NN=0 | Contador Identity; no duplicar política de throttle. |
| `name` | `varchar(120)` | NN | Nombre visible. |
| `active` | `boolean` | NN=true | Cuenta habilitada. |
| `role_version` | `bigint` | NN=1 | Versión de seguridad para sesiones; aumenta al cambiar rol/estado/credencial. |
| `version` | `bigint` | NN=1 | Versión de edición. |
| `created_at` | `timestamptz` | NN | Alta UTC. |

**PK:** `id`. **UNIQUE / índices únicos:** normalized_email; normalized_user_name. **CHECK / restricciones:** length(trim(name)) > 0; access_failed_count >= 0; role_version > 0; version > 0 .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `identity.roles` — P0

Cuatro roles sembrados e inmutables en MVP.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Identificador del rol. |
| `name` | `varchar(256)` | NN | ADMIN, RECEPTIONIST, HOUSEKEEPING o CUSTOMER. |
| `normalized_name` | `varchar(256)` | NN | Igual al nombre canónico. |
| `concurrency_stamp` | `text` | NN | Marca Identity. |

**PK:** `id`. **UNIQUE / índices únicos:** name; normalized_name. **CHECK / restricciones:** name IN ('ADMIN','RECEPTIONIST','HOUSEKEEPING','CUSTOMER'); normalized_name = name .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `identity.user_roles` — P0

Relación Identity; máximo un rol por cuenta.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `user_id` | `uuid` | NN | Cuenta. |
| `role_id` | `uuid` | NN | Rol. |

**PK:** `user_id,role_id`. **UNIQUE / índices únicos:** user_id. **CHECK / restricciones:** convenciones generales .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `user_id` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |
| `role_id` | `identity.roles` | `id` | RESTRICT; sin cascada de borrado |

### `identity.user_claims` — P0

Tabla estándar Identity; sin permisos arbitrarios añadidos desde UI.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `integer` | NN identity | Identificador generado. |
| `user_id` | `uuid` | NN | Propietario. |
| `claim_type` | `text` | NULL | Tipo estándar Identity. |
| `claim_value` | `text` | NULL | Valor; no guardar datos sensibles. |

**PK:** `id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** convenciones generales .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `user_id` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

### `identity.role_claims` — P0

Tabla estándar Identity; sin permisos arbitrarios añadidos desde UI.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `integer` | NN identity | Identificador generado. |
| `role_id` | `uuid` | NN | Propietario. |
| `claim_type` | `text` | NULL | Tipo estándar Identity. |
| `claim_value` | `text` | NULL | Valor; no guardar datos sensibles. |

**PK:** `id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** convenciones generales .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `role_id` | `identity.roles` | `id` | RESTRICT; sin cascada de borrado |

### `identity.user_logins` — P0

Compatibilidad EF Identity; vacía en MVP, sin login externo.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `login_provider` | `varchar(128)` | NN | Proveedor. |
| `provider_key` | `varchar(128)` | NN | Identificador externo. |
| `provider_display_name` | `text` | NULL | Etiqueta. |
| `user_id` | `uuid` | NN | Cuenta. |

**PK:** `login_provider,provider_key`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** convenciones generales .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `user_id` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

### `identity.user_tokens` — P0

Compatibilidad Identity; sin guardar cookies o tokens de sesión en esta tabla.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `user_id` | `uuid` | NN | Cuenta. |
| `login_provider` | `varchar(128)` | NN | Proveedor. |
| `name` | `varchar(128)` | NN | Nombre de token. |
| `value` | `text` | NULL | Solo mecanismos aprobados de Identity; sin uso MVP. |

**PK:** `user_id,login_provider,name`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** convenciones generales .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `user_id` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

### `identity.sessions` — P0

Sesión revocable, compartida entre réplicas.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Referencia opaca de cookie protegida. |
| `user_id` | `uuid` | NN | Cuenta autenticada. |
| `created_at` | `timestamptz` | NN | Inicio absoluto. |
| `last_seen_at` | `timestamptz` | NN | Último uso válido, monotónico. |
| `revoked_at` | `timestamptz` | NULL | Revocación UTC. |
| `role_version` | `bigint` | NN | Versión al emitir. |

**PK:** `id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** last_seen_at >= created_at; revoked_at IS NULL OR revoked_at >= created_at; role_version > 0 .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `user_id` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

### `identity.login_throttles` — P0

Límite compartido de intentos, también para correos inexistentes.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `account_key` | `bytea` | NN | HMAC-SHA256 de email normalizado; secreto fuera de DB/repositorio. |
| `window_start` | `timestamptz` | NN | Inicio ventana. |
| `failures` | `integer` | NN=0 | Fallos en ventana. |
| `blocked_until` | `timestamptz` | NULL | Bloqueo hasta instante. |

**PK:** `account_key`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** octet_length(account_key)=32; failures >= 0 .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `identity.admin_guard` — P0

Fila única para bootstrap y protección del último ADMIN.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `smallint` | NN=1 | Guardia singleton bloqueada FOR UPDATE. |

**PK:** `id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** id=1 .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `identity.idempotency_records` — P0

Infraestructura del host alojada en identity por alcance de actor, no octavo módulo.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `actor_id` | `uuid` | NN | Cuenta que ejecutó comando. |
| `operation_id` | `varchar(80)` | NN | Identificador estable de operación. |
| `key` | `uuid` | NN | Idempotency-Key. |
| `fingerprint` | `bytea` | NN | SHA-256 de representación canónica validada; no almacenar cuerpo. |
| `resource_id` | `uuid` | NULL | Recurso resultante o de operación, referencia polimórfica. |
| `http_status` | `smallint` | NULL transitorio | Resultado final; nulo solo antes de terminar UoW. |
| `result_schema_version` | `integer` | NN=1 | Versión del contrato de respuesta. |
| `result_snapshot` | `jsonb` | NULL transitorio | Snapshot mínimo no sensible y referencias inmutables para replay. |
| `created_at` | `timestamptz` | NN | Reclamo dentro de UoW. |
| `completed_at` | `timestamptz` | NULL transitorio | Cierre de resultado en misma UoW. |

**PK:** `actor_id,operation_id,key`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** octet_length(fingerprint)=32; result_schema_version>0; http_status IS NULL OR http_status BETWEEN 200 AND 499; completed_at IS NULL OR completed_at>=created_at; resultado/fecha/status nulos conjuntamente o completos .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `actor_id` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

## rooms (10 tablas)

### `rooms.room_types` — P0

Tipo de habitación, capacidad máxima y guardia de tarifa.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Tipo. |
| `name` | `varchar(120)` | NN | Nombre visible. |
| `normalized_name` | `varchar(120)` | NN | Clave de unicidad normalizada. |
| `description` | `varchar(2000)` | NN | Descripción de texto plano. |
| `capacity` | `integer` | NN | Capacidad máxima. |
| `active` | `boolean` | NN=true | Disponibilidad administrativa del tipo. |
| `version` | `bigint` | NN=1 | Control de edición. |

**PK:** `id`. **UNIQUE / índices únicos:** normalized_name. **CHECK / restricciones:** capacity BETWEEN 1 AND 100; version>0; nombre no vacío .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `rooms.rooms` — P0

Habitación física; operatividad derivada de room_blocks, no campo editable.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Habitación. |
| `number` | `varchar(20)` | NN | Número o código visible. |
| `normalized_number` | `varchar(20)` | NN | Número normalizado. |
| `type_id` | `uuid` | NN | Tipo actual. |
| `capacity` | `integer` | NN | Capacidad física, no superior al tipo. |
| `active` | `boolean` | NN=true | Inventario habilitado. |
| `published` | `boolean` | NN=false | Visible en portal. |
| `occupancy` | `varchar(10)` | NN=LIBRE | LIBRE u OCUPADA, coordinada con stay. |
| `cleaning` | `varchar(15)` | NN | LIMPIA, PENDIENTE, EN_LIMPIEZA. |
| `version` | `bigint` | NN=1 | Edición y cambios de estado según dueño. |
| `created_at` | `timestamptz` | NN | Alta real UTC. |

**PK:** `id`. **UNIQUE / índices únicos:** normalized_number. **CHECK / restricciones:** capacity BETWEEN 1 AND 100; NOT published OR active; occupancy IN ('LIBRE','OCUPADA'); cleaning IN ('LIMPIA','PENDIENTE','EN_LIMPIEZA'); version>0 .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `type_id` | `rooms.room_types` | `id` | RESTRICT; sin cascada de borrado |

### `rooms.room_photos` — P0

Referencia a archivo inmutable y durable; una foto vigente por habitación P0.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Foto. |
| `room_id` | `uuid` | NN | Habitación. |
| `storage_key` | `varchar(255)` | NN | Nombre generado, sin ruta arbitraria. |
| `content_type` | `varchar(32)` | NN | image/jpeg, image/png o image/webp. |
| `width` | `integer` | NN | Píxeles ancho. |
| `height` | `integer` | NN | Píxeles alto. |
| `byte_size` | `bigint` | NN | Tamaño final. |
| `sha256` | `bytea` | NN | Checksum de archivo optimizado. |
| `created_at` | `timestamptz` | NN | Alta UTC. |
| `retired_at` | `timestamptz` | NULL | Reemplazo; preservar historia. |
| `version` | `bigint` | NN=1 | Versión de referencia. |

**PK:** `id`. **UNIQUE / índices únicos:** storage_key; room_id WHERE retired_at IS NULL (parcial). **CHECK / restricciones:** width>0; height>0; byte_size>0; octet_length(sha256)=32; retired_at IS NULL OR retired_at>=created_at; MIME raster permitido; version>0 .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `room_id` | `rooms.rooms` | `id` | RESTRICT; sin cascada de borrado |

### `rooms.inventory_history` — P0

Hechos append-only de alta/baja y cambios de inventario; operatividad de corte deriva de bloques.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Evento de inventario. |
| `room_id` | `uuid` | NN | Habitación. |
| `effective_at` | `timestamptz` | NN | Instante real del cambio. |
| `sequence` | `bigint` | NN | Orden monotónico por habitación, tomado bajo lock. |
| `active` | `boolean` | NN | Estado activo después del evento. |
| `type_id` | `uuid` | NN | Tipo al momento del cambio. |
| `capacity` | `integer` | NN | Capacidad al momento del cambio. |
| `operability_snapshot` | `varchar(20)` | NN | Observación al instante, no sustituye cálculo temporal. |
| `block_id` | `uuid` | NULL | Bloque asociado, si aplica. |

**PK:** `id`. **UNIQUE / índices únicos:** room_id,sequence. **CHECK / restricciones:** sequence>0; capacity BETWEEN 1 AND 100; operability_snapshot en OPERATIVA/MANTENIMIENTO/FUERA_DE_SERVICIO .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `room_id` | `rooms.rooms` | `id` | RESTRICT; sin cascada de borrado |
| `type_id` | `rooms.room_types` | `id` | RESTRICT; sin cascada de borrado |
| `block_id,room_id` | `rooms.room_blocks` | `id,room_id` | RESTRICT; sin cascada de borrado |

### `rooms.cleaning_tasks` — P0

Tarea de limpieza única por estancia; sin tarea inicial hasta aprobar H-01.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Tarea. |
| `room_id` | `uuid` | NN | Habitación. |
| `stay_id` | `uuid` | NN | Estancia que genera la tarea. |
| `assignee_id` | `uuid` | NULL | Trabajador asignado. |
| `status` | `varchar(15)` | NN=PENDIENTE | PENDIENTE, EN_LIMPIEZA, COMPLETADA. |
| `created_at` | `timestamptz` | NN | Salida efectiva que originó tarea. |
| `assigned_at` | `timestamptz` | NULL | Última asignación. |
| `assigned_by` | `uuid` | NULL | Personal que asignó. |
| `started_at` | `timestamptz` | NULL | Inicio efectivo. |
| `completed_at` | `timestamptz` | NULL | Fin efectivo. |
| `observations` | `varchar(2000)` | NULL | Observación de limpieza, sin PII de huésped. |
| `version` | `bigint` | NN=1 | Control de edición. |

**PK:** `id`. **UNIQUE / índices únicos:** stay_id; id,room_id; room_id WHERE status IN (PENDIENTE,EN_LIMPIEZA) (parcial propuesta). **CHECK / restricciones:** status y marcas coherentes (C-07); version>0; assigned_at/assigned_by/assignee_id conjuntamente nulos o presentes .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `room_id` | `rooms.rooms` | `id` | RESTRICT; sin cascada de borrado |
| `stay_id,room_id` | `reservations.stays` | `id,room_id` | RESTRICT; sin cascada de borrado |
| `assignee_id` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |
| `assigned_by` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

### `rooms.room_incidents` — P0

Incidencia registrada por personal; resolución solo ADMIN.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Incidencia. |
| `room_id` | `uuid` | NN | Habitación. |
| `task_id` | `uuid` | NULL | Tarea relacionada si corresponde. |
| `severity` | `varchar(10)` | NN | NORMAL o CRITICA. |
| `description` | `varchar(2000)` | NN | Detalle texto plano. |
| `reporter_id` | `uuid` | NN | Autor. |
| `opened_at` | `timestamptz` | NN | Instante UTC de reporte. |
| `resolved_at` | `timestamptz` | NULL | Resolución UTC. |
| `resolved_by` | `uuid` | NULL | ADMIN que resuelve. |
| `resolution` | `varchar(500)` | NULL | Motivo de resolución. |
| `version` | `bigint` | NN=1 | Control edición. |

**PK:** `id`. **UNIQUE / índices únicos:** id,room_id. **CHECK / restricciones:** severity IN (NORMAL,CRITICA); resolución completa o nula; resolved_at>=opened_at cuando no nulo; version>0 .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `room_id` | `rooms.rooms` | `id` | RESTRICT; sin cascada de borrado |
| `task_id,room_id` | `rooms.cleaning_tasks` | `id,room_id` | RESTRICT; sin cascada de borrado |
| `reporter_id` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |
| `resolved_by` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

### `rooms.room_blocks` — P0

Bloque planificado o crítico; separado de asignaciones, no exclusión mutua con reservas existentes.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Bloque. |
| `room_id` | `uuid` | NN | Habitación. |
| `incident_id` | `uuid` | NULL | Incidencia crítica de origen. |
| `kind` | `varchar(15)` | NN | PLANIFICADO o CRITICO. |
| `start_date` | `date` | NN | Inicio local (crítico: fecha local de apertura). |
| `end_date` | `date` | NULL | Fin local exclusivo de planificado; crítico sin fin proyectado. |
| `opened_at` | `timestamptz` | NN | Creación/apertura real UTC. |
| `opened_by` | `uuid` | NN | Autor. |
| `closed_at` | `timestamptz` | NULL | Cierre real anticipado o crítico; no sustituye fin planificado. |
| `closed_by` | `uuid` | NULL | ADMIN que cerró. |
| `reason` | `varchar(500)` | NN | Justificación. |
| `close_reason` | `varchar(500)` | NULL | Motivo de cierre. |

**PK:** `id`. **UNIQUE / índices únicos:** id,room_id; incident_id (NULL permitido). **CHECK / restricciones:** C-08: PLANIFICADO con end_date>start_date y sin incident_id; CRITICO con incident_id y end_date NULL; cierre completo o nulo; closed_at>=opened_at .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `room_id` | `rooms.rooms` | `id` | RESTRICT; sin cascada de borrado |
| `incident_id,room_id` | `rooms.room_incidents` | `id,room_id` | RESTRICT; sin cascada de borrado |
| `opened_by` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |
| `closed_by` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

### `rooms.projection_versions` — P0

Versiones autoritativas de caché de este módulo: catalog.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `name` | `varchar(40)` | NN | Proyección identificada. |
| `version` | `bigint` | NN=1 | Incremento atómico en transacción de productor. |

**PK:** `name`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** version>0 .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `rooms.outbox_events` — P0

Envelope durable del productor rooms; no se replica en otros esquemas.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | EventId globalmente único. |
| `type` | `varchar(80)` | NN | Nombre de evento aprobado. |
| `schema_version` | `integer` | NN=1 | Versión del envelope. |
| `occurred_at` | `timestamptz` | NN | UTC efectivo del evento. |
| `resource_id` | `uuid` | NN | Referencia lógica al agregado productor. |
| `correlation_id` | `varchar(100)` | NN | Correlación. |
| `payload` | `jsonb` | NN | Objeto tipado, mínimo, sin PII innecesaria. |
| `recipient_ids` | `uuid[]` | NN={} | Snapshot técnico de destinatarios; deduplicado, revalidar al consumir. |

**PK:** `id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** schema_version>0; jsonb_typeof(payload)=object .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `rooms.outbox_deliveries` — P0

Estado separado por consumidor, claim/lease/ack persistentes.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `event_id` | `uuid` | NN | Evento local. |
| `consumer` | `varchar(60)` | NN | Notifications o CacheInvalidation según evento. |
| `state` | `varchar(30)` | NN=PENDING | PENDING, LEASED, DELIVERED, FAILED_REQUIRES_REVIEW. |
| `attempts` | `integer` | NN=0 | Número de claims/intententos. |
| `next_attempt_at` | `timestamptz` | NN | Próxima disponibilidad. |
| `lease_owner` | `varchar(100)` | NULL | Instancia trabajadora. |
| `lease_token` | `uuid` | NULL | Token de claim, protege ack. |
| `lease_until` | `timestamptz` | NULL | Fin del lease. |
| `last_error_code` | `varchar(80)` | NULL | Código sanitizado. |
| `delivered_at` | `timestamptz` | NULL | Confirmación UTC. |

**PK:** `event_id,consumer`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** attempts>=0; state en catálogo; lease completo solo LEASED; delivered_at presente solo DELIVERED .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `event_id` | `rooms.outbox_events` | `id` | RESTRICT; sin cascada de borrado |

## reservations (8 tablas)

### `reservations.reservations` — P0

Reserva, precio total congelado y política aceptada; intervalo canónico daterange.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Reserva. |
| `code` | `varchar(40)` | NN | Código público único, no credencial. |
| `room_id` | `uuid` | NN | Habitación física. |
| `owner_id` | `uuid` | NULL | Cliente dueño, solo para WEB según RN-010. |
| `registered_by` | `uuid` | NN | Cuenta creadora. |
| `channel` | `varchar(15)` | NN | WEB, PRESENCIAL, TELEFONICO. |
| `status` | `varchar(15)` | NN=PENDIENTE | PENDIENTE, CONFIRMADA, CHECK_IN, CANCELADA, EXPIRADA, FINALIZADA. |
| `period` | `daterange` | NN | Fechas locales [entrada,salida), finito, 1–30 noches. |
| `guests` | `integer` | NN | Cantidad de huéspedes. |
| `total` | `numeric(12,2)` | NN | PEN; suma inmutable de noches. |
| `currency` | `char(3)` | NN=PEN | Moneda única. |
| `policy_version` | `varchar(60)` | NN | Política ejecutable inmutable aceptada. |
| `policy_text_revision` | `bigint` | NN | Revisión de texto aceptada. |
| `created_at` | `timestamptz` | NN | Hora efectiva de alta. |
| `expires_at` | `timestamptz` | NN | Plazo original de pago, no extender. |
| `version` | `bigint` | NN=1 | Control de edición/transición. |

**PK:** `id`. **UNIQUE / índices únicos:** code; id,room_id; id,room_id,period,status (FK espejo); id,total,currency. **CHECK / restricciones:** C-01 rango finito, 1–30 noches; guests BETWEEN 1 AND 100; total>0; currency=PEN; expires_at>created_at; version>0; C-02 canal/propietario/estado .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `room_id` | `rooms.rooms` | `id` | RESTRICT; sin cascada de borrado |
| `owner_id` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |
| `registered_by` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |
| `policy_version,policy_text_revision` | `website.policy_texts` | `policy_version,revision` | RESTRICT; sin cascada de borrado |

### `reservations.room_allocations` — P0

Espejo controlado para exclusión; estado/rango/room sincronizados por FK compuesta.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `reservation_id` | `uuid` | NN | Reserva; PK implica una asignación por reserva. |
| `room_id` | `uuid` | NN | Copia controlada para GiST. |
| `period` | `daterange` | NN | Copia controlada para GiST. |
| `reservation_status` | `varchar(15)` | NN | Estado copiado de reserva por FK. |
| `active` | `boolean` | GENERATED STORED | Derivado: status en PENDIENTE, CONFIRMADA o CHECK_IN. |

**PK:** `reservation_id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** EXCLUDE C-03; rango no nulo ni vacío, estado válido por FK .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `reservation_id,room_id,period,reservation_status` | `reservations.reservations` | `id,room_id,period,status` | ON UPDATE CASCADE para espejo de estado; ON DELETE RESTRICT |

### `reservations.guest_contacts` — P0

Contacto mínimo congelado por reserva, no registro nacional de identidad.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `reservation_id` | `uuid` | NN | Reserva. |
| `contact_name` | `varchar(120)` | NN | Contacto. |
| `guest_name` | `varchar(120)` | NN | Huésped principal. |
| `email` | `varchar(254)` | NULL | Medio de contacto. |
| `phone` | `varchar(30)` | NULL | Medio de contacto. |

**PK:** `reservation_id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** email IS NOT NULL OR phone IS NOT NULL; nombres no vacíos; valores presentes no vacíos .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `reservation_id` | `reservations.reservations` | `id` | RESTRICT; sin cascada de borrado |

### `reservations.price_nights` — P0

Desglose de precio congelado; una fila por noche local.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `reservation_id` | `uuid` | NN | Reserva. |
| `night_date` | `date` | NN | Noche incluida en periodo. |
| `amount` | `numeric(12,2)` | NN | Tarifa exacta positiva. |
| `kind` | `varchar(8)` | NN | BASE o FESTIVE. |
| `base_rate_id` | `uuid` | NULL | Versión base inmutable. |
| `festive_rate_id` | `uuid` | NULL | Versión festiva inmutable. |

**PK:** `reservation_id,night_date`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** amount>0 AND amount<=999999.99; BASE => solo base_rate_id; FESTIVE => solo festive_rate_id .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `reservation_id` | `reservations.reservations` | `id` | RESTRICT; sin cascada de borrado |
| `base_rate_id` | `billing.base_rates` | `id` | RESTRICT; sin cascada de borrado |
| `festive_rate_id` | `billing.festive_rates` | `id` | RESTRICT; sin cascada de borrado |

### `reservations.reservation_history` — P0

Historial append-only de transiciones y motivos.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Evento histórico. |
| `reservation_id` | `uuid` | NN | Reserva. |
| `sequence` | `bigint` | NN | Orden por reserva. |
| `from_status` | `varchar(15)` | NULL | Estado anterior; nulo solo alta. |
| `to_status` | `varchar(15)` | NN | Estado alcanzado. |
| `at` | `timestamptz` | NN | UTC efectivo. |
| `actor_id` | `uuid` | NULL | Nulo job System. |
| `reason_code` | `varchar(60)` | NULL | NO_SHOW, etc. según operación. |
| `reason` | `varchar(500)` | NULL | Detalle autorizado. |

**PK:** `id`. **UNIQUE / índices únicos:** reservation_id,sequence. **CHECK / restricciones:** sequence>0; from/to estados válidos; from_status IS NULL solo alta a PENDIENTE; transiciones RN-007/009/012/013 .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `reservation_id` | `reservations.reservations` | `id` | RESTRICT; sin cascada de borrado |
| `actor_id` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

### `reservations.stays` — P0

Estancia efectiva; no inferir ocupación desde intervalo reservado.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Estancia. |
| `reservation_id` | `uuid` | NN | Reserva única. |
| `room_id` | `uuid` | NN | Habitación, coincide con reserva. |
| `check_in_at` | `timestamptz` | NN | Ingreso UTC. |
| `check_out_at` | `timestamptz` | NULL | Salida efectiva UTC. |
| `in_by` | `uuid` | NN | Personal que registra ingreso. |
| `out_by` | `uuid` | NULL | Personal que registra salida. |

**PK:** `id`. **UNIQUE / índices únicos:** reservation_id; id,room_id; room_id WHERE check_out_at IS NULL (parcial C-04). **CHECK / restricciones:** check_out_at IS NULL OR check_out_at>=check_in_at; check_out_at y out_by ambos nulos o presentes .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `reservation_id,room_id` | `reservations.reservations` | `id,room_id` | RESTRICT; sin cascada de borrado |
| `in_by` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |
| `out_by` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

### `reservations.outbox_events` — P0

Envelope durable del productor reservations; no se replica en otros esquemas.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | EventId globalmente único. |
| `type` | `varchar(80)` | NN | Nombre de evento aprobado. |
| `schema_version` | `integer` | NN=1 | Versión del envelope. |
| `occurred_at` | `timestamptz` | NN | UTC efectivo del evento. |
| `resource_id` | `uuid` | NN | Referencia lógica al agregado productor. |
| `correlation_id` | `varchar(100)` | NN | Correlación. |
| `payload` | `jsonb` | NN | Objeto tipado, mínimo, sin PII innecesaria. |
| `recipient_ids` | `uuid[]` | NN={} | Snapshot técnico de destinatarios; deduplicado, revalidar al consumir. |

**PK:** `id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** schema_version>0; jsonb_typeof(payload)=object .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `reservations.outbox_deliveries` — P0

Estado separado por consumidor, claim/lease/ack persistentes.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `event_id` | `uuid` | NN | Evento local. |
| `consumer` | `varchar(60)` | NN | Notifications o CacheInvalidation según evento. |
| `state` | `varchar(30)` | NN=PENDING | PENDING, LEASED, DELIVERED, FAILED_REQUIRES_REVIEW. |
| `attempts` | `integer` | NN=0 | Número de claims/intententos. |
| `next_attempt_at` | `timestamptz` | NN | Próxima disponibilidad. |
| `lease_owner` | `varchar(100)` | NULL | Instancia trabajadora. |
| `lease_token` | `uuid` | NULL | Token de claim, protege ack. |
| `lease_until` | `timestamptz` | NULL | Fin del lease. |
| `last_error_code` | `varchar(80)` | NULL | Código sanitizado. |
| `delivered_at` | `timestamptz` | NULL | Confirmación UTC. |

**PK:** `event_id,consumer`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** attempts>=0; state en catálogo; lease completo solo LEASED; delivered_at presente solo DELIVERED .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `event_id` | `reservations.outbox_events` | `id` | RESTRICT; sin cascada de borrado |

## billing (7 tablas)

### `billing.base_rates` — P0

Versiones inmutables de tarifa base por tipo.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Versión física de tarifa. |
| `type_id` | `uuid` | NN | Tipo. |
| `amount` | `numeric(12,2)` | NN | Importe por noche en PEN. |
| `effective_at` | `timestamptz` | NN | Alta de versión UTC. |
| `retired_at` | `timestamptz` | NULL | Reemplazo UTC; no reactivar. |
| `version` | `bigint` | NN | Versión monotónica por tipo. |

**PK:** `id`. **UNIQUE / índices únicos:** type_id,version; type_id WHERE retired_at IS NULL (parcial). **CHECK / restricciones:** amount>0 AND amount<=999999.99; retired_at IS NULL OR retired_at>=effective_at; version>0 .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `type_id` | `rooms.room_types` | `id` | RESTRICT; sin cascada de borrado |

### `billing.festive_rates` — P0

Identidad de tarifa festiva y revisiones físicas inmutables; solo última activa entra a exclusión.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Id de revisión física, referenciada por price_nights. |
| `series_id` | `uuid` | NN | Id estable expuesto por API para editar tarifa. |
| `type_id` | `uuid` | NN | Tipo. |
| `period` | `daterange` | NN | Noches festivas [inicio,fin). |
| `amount` | `numeric(12,2)` | NN | PEN por noche. |
| `active` | `boolean` | NN | Vigente para nuevas cotizaciones. |
| `version` | `bigint` | NN | Revisión de series_id. |
| `effective_at` | `timestamptz` | NN | Inicio de revisión UTC. |
| `retired_at` | `timestamptz` | NULL | Fin de revisión; no borrar. |

**PK:** `id`. **UNIQUE / índices únicos:** series_id,version; series_id WHERE retired_at IS NULL (parcial). **CHECK / restricciones:** rango finito, no vacío; amount>0 AND amount<=999999.99; version>0; active implica retired_at NULL; si retired_at no nulo >= effective_at; C-05 .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `type_id` | `rooms.room_types` | `id` | RESTRICT; sin cascada de borrado |

### `billing.payment_attempts` — P0

Intentos de pago exclusivamente simulados, append-only.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Intento. |
| `reservation_id` | `uuid` | NN | Reserva. |
| `amount` | `numeric(12,2)` | NN | Importe congelado exacto de reserva. |
| `currency` | `char(3)` | NN=PEN | Moneda. |
| `status` | `varchar(10)` | NN | APROBADO o RECHAZADO. |
| `scenario` | `varchar(20)` | NN | STANDARD_DEMO o DECLINE_DEMO; decisión de servidor. |
| `recorded_at` | `timestamptz` | NN | Fecha de caja simulada. |
| `recorded_by` | `uuid` | NN | Cuenta que inició pago. |

**PK:** `id`. **UNIQUE / índices únicos:** reservation_id WHERE status=APROBADO (parcial C-06); id,reservation_id,amount,currency,status. **CHECK / restricciones:** amount>0; currency=PEN; status IN (APROBADO,RECHAZADO); scenario IN (STANDARD_DEMO,DECLINE_DEMO) .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `reservation_id,amount,currency` | `reservations.reservations` | `id,total,currency` | RESTRICT; sin cascada de borrado |
| `recorded_by` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

### `billing.payment_reversals` — P0

Reversión total simulada, separada del pago original.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Reversión. |
| `payment_id` | `uuid` | NN | Intento aprobado de origen. |
| `reservation_id` | `uuid` | NN | Reserva coincidente. |
| `amount` | `numeric(12,2)` | NN | Total aprobado, no importe parcial. |
| `currency` | `char(3)` | NN=PEN | Moneda. |
| `payment_status` | `varchar(10)` | NN=APROBADO | Columna fija para FK compuesta. |
| `recorded_at` | `timestamptz` | NN | UTC de reversión. |
| `reason_code` | `varchar(60)` | NN | Motivo autorizado. |
| `recorded_by` | `uuid` | NN | Cuenta que autorizó cancelación. |

**PK:** `id`. **UNIQUE / índices únicos:** reservation_id; payment_id. **CHECK / restricciones:** amount>0; currency=PEN; payment_status=APROBADO .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `payment_id,reservation_id,amount,currency,payment_status` | `billing.payment_attempts` | `id,reservation_id,amount,currency,status` | RESTRICT; sin cascada de borrado |
| `recorded_by` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

### `billing.projection_versions` — P0

Versiones autoritativas de caché de este módulo: rates.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `name` | `varchar(40)` | NN | Proyección identificada. |
| `version` | `bigint` | NN=1 | Incremento atómico en transacción de productor. |

**PK:** `name`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** version>0 .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `billing.outbox_events` — P0

Envelope durable del productor billing; no se replica en otros esquemas.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | EventId globalmente único. |
| `type` | `varchar(80)` | NN | Nombre de evento aprobado. |
| `schema_version` | `integer` | NN=1 | Versión del envelope. |
| `occurred_at` | `timestamptz` | NN | UTC efectivo del evento. |
| `resource_id` | `uuid` | NN | Referencia lógica al agregado productor. |
| `correlation_id` | `varchar(100)` | NN | Correlación. |
| `payload` | `jsonb` | NN | Objeto tipado, mínimo, sin PII innecesaria. |
| `recipient_ids` | `uuid[]` | NN={} | Snapshot técnico de destinatarios; deduplicado, revalidar al consumir. |

**PK:** `id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** schema_version>0; jsonb_typeof(payload)=object .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `billing.outbox_deliveries` — P0

Estado separado por consumidor, claim/lease/ack persistentes.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `event_id` | `uuid` | NN | Evento local. |
| `consumer` | `varchar(60)` | NN | Notifications o CacheInvalidation según evento. |
| `state` | `varchar(30)` | NN=PENDING | PENDING, LEASED, DELIVERED, FAILED_REQUIRES_REVIEW. |
| `attempts` | `integer` | NN=0 | Número de claims/intententos. |
| `next_attempt_at` | `timestamptz` | NN | Próxima disponibilidad. |
| `lease_owner` | `varchar(100)` | NULL | Instancia trabajadora. |
| `lease_token` | `uuid` | NULL | Token de claim, protege ack. |
| `lease_until` | `timestamptz` | NULL | Fin del lease. |
| `last_error_code` | `varchar(80)` | NULL | Código sanitizado. |
| `delivered_at` | `timestamptz` | NULL | Confirmación UTC. |

**PK:** `event_id,consumer`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** attempts>=0; state en catálogo; lease completo solo LEASED; delivered_at presente solo DELIVERED .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `event_id` | `billing.outbox_events` | `id` | RESTRICT; sin cascada de borrado |

## notifications (2 tablas)

### `notifications.notifications` — P0

Avisos privados persistentes; event_id referencia lógica al productor.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Aviso. |
| `event_id` | `uuid` | NN | Evento globalmente único. |
| `recipient_id` | `uuid` | NN | Destinatario. |
| `kind` | `varchar(60)` | NN | Tipo de aviso de lista permitida. |
| `resource_id` | `uuid` | NN | Recurso lógico asociado. |
| `message` | `varchar(500)` | NN | Mensaje mínimo sin datos innecesarios. |
| `created_at` | `timestamptz` | NN | Creación UTC. |
| `read_at` | `timestamptz` | NULL | Lectura UTC. |

**PK:** `id`. **UNIQUE / índices únicos:** event_id,recipient_id. **CHECK / restricciones:** read_at IS NULL OR read_at>=created_at .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `recipient_id` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

### `notifications.consumed_events` — P0

Dedupe consumidor, incluso si no había destinatario elegible.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `event_id` | `uuid` | NN | Evento del productor. |
| `consumer` | `varchar(60)` | NN | Nombre estable del consumidor. |
| `processed_at` | `timestamptz` | NN | UTC. |
| `outcome` | `varchar(30)` | NN | DELIVERED o NO_ELIGIBLE_RECIPIENT. |

**PK:** `event_id,consumer`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** outcome en DELIVERED/NO_ELIGIBLE_RECIPIENT .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

## reporting (1 tablas)

### `reporting.audit_entries` — P0

Registro append-only de operaciones y rechazos relevantes.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Entrada. |
| `actor_id` | `uuid` | NULL | Cuenta; nulo sistema/anónimo. |
| `role` | `varchar(20)` | NN | Rol histórico o SYSTEM/ANONYMOUS. |
| `action` | `varchar(80)` | NN | Acción estable. |
| `resource_id` | `uuid` | NULL | Identificador lógico polimórfico. |
| `at` | `timestamptz` | NN | UTC. |
| `outcome` | `varchar(30)` | NN | SUCCESS, REJECTED, FAILURE según catálogo LLD. |
| `correlation_id` | `varchar(100)` | NN | Trazabilidad sin secretos. |
| `change_summary` | `jsonb` | NULL | Diff allowlist no sensible para cambios de contenido, tarifa, roles e inventario. |

**PK:** `id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** role en roles válidos/SYSTEM/ANONYMOUS; outcome de catálogo; change_summary objeto si presente .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `actor_id` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

## website (10 tablas)

### `website.media` — P0

Archivos públicos inmutables de portada y galería; bytes en volumen compartido.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Media. |
| `storage_key` | `varchar(255)` | NN | Clave generada; prefijo website independiente. |
| `content_type` | `varchar(32)` | NN | MIME raster admitido. |
| `width` | `integer` | NN | Ancho. |
| `height` | `integer` | NN | Alto. |
| `byte_size` | `bigint` | NN | Tamaño publicado. |
| `sha256` | `bytea` | NN | Checksum. |
| `created_at` | `timestamptz` | NN | Alta. |

**PK:** `id`. **UNIQUE / índices únicos:** storage_key. **CHECK / restricciones:** width>0; height>0; byte_size>0; octet_length(sha256)=32; MIME admitido .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `website.site_settings` — P0

Única configuración del hospedaje.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Identificador estable. |
| `singleton` | `boolean` | NN=true | Solo una fila. |
| `name` | `varchar(120)` | NN | Nombre comercial. |
| `title` | `varchar(160)` | NN | Título portada. |
| `description` | `varchar(2000)` | NN | Texto plano. |
| `cover_id` | `uuid` | NULL | Media vigente. |
| `demo` | `boolean` | NN=true | Caso académico, no ocultar sin validación. |
| `version` | `bigint` | NN=1 | Control edición. |

**PK:** `id`. **UNIQUE / índices únicos:** singleton. **CHECK / restricciones:** singleton=true; version>0 .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `cover_id` | `website.media` | `id` | RESTRICT; sin cascada de borrado |

### `website.services` — P0

Servicios publicados por administrador.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Servicio. |
| `name` | `varchar(120)` | NN | Nombre. |
| `description` | `varchar(2000)` | NN | Texto plano. |
| `published` | `boolean` | NN=false | Visible. |
| `version` | `bigint` | NN=1 | Control edición. |

**PK:** `id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** version>0; nombre no vacío .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `website.contact_info` — P0

Contacto público único, separado de contactos de huéspedes.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `smallint` | NN=1 | Singleton. |
| `email` | `varchar(254)` | NULL | Correo público autorizado. |
| `phone` | `varchar(30)` | NULL | Teléfono público autorizado. |
| `location_text` | `varchar(300)` | NN | Ubicación textual autorizada o demo. |
| `version` | `bigint` | NN=1 | Control edición. |

**PK:** `id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** id=1; version>0 .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `website.policies` — P0

Versiones ejecutables aprobadas, no editables por endpoint de texto.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `version` | `varchar(60)` | NN | Código de versión. |
| `check_in_from` | `time(0)` | NN | Hora local de ingreso. |
| `check_out_by` | `time(0)` | NN | Hora local prevista salida. |
| `hold_minutes` | `smallint` | NN | Plazo de reserva. |
| `cancellation_rule` | `varchar(40)` | NN | BEFORE_CHECK_IN_TIME en MVP. |
| `active` | `boolean` | NN | Política vigente. |
| `created_at` | `timestamptz` | NN | Alta controlada. |

**PK:** `version`. **UNIQUE / índices únicos:** active WHERE active (parcial; a lo sumo una vigente). **CHECK / restricciones:** hold_minutes>0; regla de cancelación de catálogo .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `website.policy_texts` — P0

Versiones de texto inmutables por política; vigente = mayor revisión de política activa.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `policy_version` | `varchar(60)` | NN | Versión ejecutable. |
| `revision` | `bigint` | NN | Versión monotónica del texto. |
| `display_text` | `varchar(4000)` | NN | Texto compatible con política. |
| `operational_text` | `varchar(1000)` | NN | Resumen generado desde la política ejecutable y conservado inmutable con la revisión. |
| `created_at` | `timestamptz` | NN | UTC. |
| `created_by` | `uuid` | NULL | ADMIN o bootstrap. |

**PK:** `policy_version,revision`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** revision>0; texto no vacío .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `policy_version` | `website.policies` | `version` | RESTRICT; sin cascada de borrado |
| `created_by` | `identity.users` | `id` | RESTRICT; sin cascada de borrado |

### `website.gallery_items` — P1

Galería ampliada P1; no es requisito para P0.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | Elemento. |
| `media_id` | `uuid` | NN | Archivo. |
| `caption` | `varchar(160)` | NN | Descripción accesible. |
| `position` | `integer` | NN | Orden, desempate por id. |
| `published` | `boolean` | NN=false | Visible. |
| `version` | `bigint` | NN=1 | Control edición. |

**PK:** `id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** position>=0; version>0 .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `media_id` | `website.media` | `id` | RESTRICT; sin cascada de borrado |

### `website.projection_versions` — P0

Versiones autoritativas de caché de este módulo: website, services, gallery.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `name` | `varchar(40)` | NN | Proyección identificada. |
| `version` | `bigint` | NN=1 | Incremento atómico en transacción de productor. |

**PK:** `name`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** version>0 .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `website.outbox_events` — P0

Envelope durable del productor website; no se replica en otros esquemas.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `id` | `uuid` | NN | EventId globalmente único. |
| `type` | `varchar(80)` | NN | Nombre de evento aprobado. |
| `schema_version` | `integer` | NN=1 | Versión del envelope. |
| `occurred_at` | `timestamptz` | NN | UTC efectivo del evento. |
| `resource_id` | `uuid` | NN | Referencia lógica al agregado productor. |
| `correlation_id` | `varchar(100)` | NN | Correlación. |
| `payload` | `jsonb` | NN | Objeto tipado, mínimo, sin PII innecesaria. |
| `recipient_ids` | `uuid[]` | NN={} | Snapshot técnico de destinatarios; deduplicado, revalidar al consumir. |

**PK:** `id`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** schema_version>0; jsonb_typeof(payload)=object .

Sin FK física adicional. Las referencias polimórficas de eventos/auditoría se verifican por contrato, no mediante FK genérica.

### `website.outbox_deliveries` — P0

Estado separado por consumidor, claim/lease/ack persistentes.

| Campo | Tipo PostgreSQL | Nulabilidad / inicial | Descripción |
|---|---|---|---|
| `event_id` | `uuid` | NN | Evento local. |
| `consumer` | `varchar(60)` | NN | Notifications o CacheInvalidation según evento. |
| `state` | `varchar(30)` | NN=PENDING | PENDING, LEASED, DELIVERED, FAILED_REQUIRES_REVIEW. |
| `attempts` | `integer` | NN=0 | Número de claims/intententos. |
| `next_attempt_at` | `timestamptz` | NN | Próxima disponibilidad. |
| `lease_owner` | `varchar(100)` | NULL | Instancia trabajadora. |
| `lease_token` | `uuid` | NULL | Token de claim, protege ack. |
| `lease_until` | `timestamptz` | NULL | Fin del lease. |
| `last_error_code` | `varchar(80)` | NULL | Código sanitizado. |
| `delivered_at` | `timestamptz` | NULL | Confirmación UTC. |

**PK:** `event_id,consumer`. **UNIQUE / índices únicos:** ninguno adicional a PK. **CHECK / restricciones:** attempts>=0; state en catálogo; lease completo solo LEASED; delivered_at presente solo DELIVERED .

| FK local | Tabla destino | Columnas destino | Acción |
|---|---|---|---|
| `event_id` | `website.outbox_events` | `id` | RESTRICT; sin cascada de borrado |
