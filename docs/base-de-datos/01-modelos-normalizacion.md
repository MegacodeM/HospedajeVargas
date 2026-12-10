# BD-01 — Modelo conceptual, lógico y normalización

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 07** · **Estado:** propuesta documental para aprobación. No hay migraciones ejecutadas, base creada ni resultados de pruebas.

## 1. Modelo conceptual
Las entidades representan objetos del negocio, no pantallas. Cuenta posee rol; visitante anónimo no es fila. Habitación pertenece a un tipo y posee tareas, incidencias, bloqueos e historial. Reserva corresponde a una habitación, un intervalo, un contacto y precio/política aceptados; puede tener dueño web o creador de recepción. Una reserva tiene una asignación, cero o una estancia, intentos de pago y transiciones. Una estancia terminada origina una única tarea. Un pago aprobado puede tener una reversión. Notificación corresponde a un destinatario y evento; auditoría a operación/actor histórico. Website contiene una configuración, medios, servicios, contacto y versiones de política. Véase [modelo conceptual](diagramas/01-er-conceptual.puml).

| Relación | Cardinalidad / participación | Control |
|---|---|---|
| Role → User | 1:N; cada cuenta exactamente 1 rol | user_roles UNIQUE user_id + UoW |
| User → Session | 1:0..N | FK, vigencia dinámica |
| RoomType → Room | 1:0..N | FK, capacidad validada bajo lock |
| Room → Reservation | 1:0..N | FK, exclusión de fechas en allocation |
| User → Reservation | 0..1 dueño por reserva, 1 registrador | canal WEB/STAFF, FK y autorización |
| Reservation → Allocation | 1:1 obligatorio en commit | PK compartida, FK espejo, UoW |
| Reservation → GuestContact | 1:1 obligatorio en commit | PK compartida, UoW |
| Reservation → PriceNight | 1:1..30 | PK compuesta, fecha/cantidad/suma UoW |
| Reservation → History | 1:1..N | secuencia bajo lock |
| Reservation → Stay | 1:0..1 | UNIQUE reservation_id |
| Stay → CleaningTask | 1:0..1; exactamente 1 si termina | UNIQUE stay_id, UoW |
| Room → Block / Incident | 1:0..N | FK, mismo cuarto, lock; crítica tiene 1 bloque |
| CleaningTask → Incident | 1:0..N (tarea opcional en incidencia) | FK compuesta cuarto/tarea |
| PaymentAttempt → PaymentReversal | 1:0..1, solo aprobado | FK compuesta y UNIQUE |
| Reservation → PaymentAttempt | 1:0..N, máximo 1 aprobado | índice único parcial |
| RoomType → BaseRate/FestiveRate | 1:0..N versiones | única base actual, exclusión festiva |
| Policy → PolicyText → Reservation | 1:1..N textos; cada reserva 1 versión texto | FK versionada, inmutabilidad |
| User → Notification | 1:0..N | FK, único evento/destinatario |
| OutboxEvent → Delivery | 1:1..N destinos según evento | PK compuesta; dedupe consumidor |
| Media → SiteSettings/GalleryItem | 1:0..N referencias | FK y archivo durable |

## 2. Modelo lógico relacional
PK subindicada por nombre en la tabla; FK y atributos completos en BD-02. Los schemas definen agrupación modular. No hay entidad empresa ni tabla huésped global que asocie por correo. Contacto histórico por reserva evita fuga y asociación automática. Historial de tarifas conserva revisiones, no sobrescribe precio de reserva. Modelo lógico integrado y diagramas físicos por schema: BD-08.

| Relación | PK | Finalidad |
|---|---|---|
| `identity.users` | `id` | Cuenta ASP.NET Core Identity (IdentityUser<Guid> ampliado). |
| `identity.roles` | `id` | Cuatro roles sembrados e inmutables en MVP. |
| `identity.user_roles` | `user_id,role_id` | Relación Identity; máximo un rol por cuenta. |
| `identity.user_claims` | `id` | Tabla estándar Identity; sin permisos arbitrarios añadidos desde UI. |
| `identity.role_claims` | `id` | Tabla estándar Identity; sin permisos arbitrarios añadidos desde UI. |
| `identity.user_logins` | `login_provider,provider_key` | Compatibilidad EF Identity; vacía en MVP, sin login externo. |
| `identity.user_tokens` | `user_id,login_provider,name` | Compatibilidad Identity; sin guardar cookies o tokens de sesión en esta tabla. |
| `identity.sessions` | `id` | Sesión revocable, compartida entre réplicas. |
| `identity.login_throttles` | `account_key` | Límite compartido de intentos, también para correos inexistentes. |
| `identity.admin_guard` | `id` | Fila única para bootstrap y protección del último ADMIN. |
| `identity.idempotency_records` | `actor_id,operation_id,key` | Infraestructura del host alojada en identity por alcance de actor, no octavo módulo. |
| `rooms.room_types` | `id` | Tipo de habitación, capacidad máxima y guardia de tarifa. |
| `rooms.rooms` | `id` | Habitación física; operatividad derivada de room_blocks, no campo editable. |
| `rooms.room_photos` | `id` | Referencia a archivo inmutable y durable; una foto vigente por habitación P0. |
| `rooms.inventory_history` | `id` | Hechos append-only de alta/baja y cambios de inventario; operatividad de corte deriva de bloques. |
| `rooms.cleaning_tasks` | `id` | Tarea de limpieza única por estancia; sin tarea inicial hasta aprobar H-01. |
| `rooms.room_incidents` | `id` | Incidencia registrada por personal; resolución solo ADMIN. |
| `rooms.room_blocks` | `id` | Bloque planificado o crítico; separado de asignaciones, no exclusión mutua con reservas existentes. |
| `reservations.reservations` | `id` | Reserva, precio total congelado y política aceptada; intervalo canónico daterange. |
| `reservations.room_allocations` | `reservation_id` | Espejo controlado para exclusión; estado/rango/room sincronizados por FK compuesta. |
| `reservations.guest_contacts` | `reservation_id` | Contacto mínimo congelado por reserva, no registro nacional de identidad. |
| `reservations.price_nights` | `reservation_id,night_date` | Desglose de precio congelado; una fila por noche local. |
| `reservations.reservation_history` | `id` | Historial append-only de transiciones y motivos. |
| `reservations.stays` | `id` | Estancia efectiva; no inferir ocupación desde intervalo reservado. |
| `billing.base_rates` | `id` | Versiones inmutables de tarifa base por tipo. |
| `billing.festive_rates` | `id` | Identidad de tarifa festiva y revisiones físicas inmutables; solo última activa entra a exclusión. |
| `billing.payment_attempts` | `id` | Intentos de pago exclusivamente simulados, append-only. |
| `billing.payment_reversals` | `id` | Reversión total simulada, separada del pago original. |
| `notifications.notifications` | `id` | Avisos privados persistentes; event_id referencia lógica al productor. |
| `notifications.consumed_events` | `event_id,consumer` | Dedupe consumidor, incluso si no había destinatario elegible. |
| `reporting.audit_entries` | `id` | Registro append-only de operaciones y rechazos relevantes. |
| `website.media` | `id` | Archivos públicos inmutables de portada y galería; bytes en volumen compartido. |
| `website.site_settings` | `id` | Única configuración del hospedaje. |
| `website.services` | `id` | Servicios publicados por administrador. |
| `website.contact_info` | `id` | Contacto público único, separado de contactos de huéspedes. |
| `website.policies` | `version` | Versiones ejecutables aprobadas, no editables por endpoint de texto. |
| `website.policy_texts` | `policy_version,revision` | Versiones de texto inmutables por política; vigente = mayor revisión de política activa. |
| `website.gallery_items` | `id` | Galería ampliada P1; no es requisito para P0. |
| `rooms.projection_versions` | `name` | Versiones autoritativas de caché de este módulo: catalog. |
| `billing.projection_versions` | `name` | Versiones autoritativas de caché de este módulo: rates. |
| `website.projection_versions` | `name` | Versiones autoritativas de caché de este módulo: website, services, gallery. |
| `rooms.outbox_events` | `id` | Envelope durable del productor rooms; no se replica en otros esquemas. |
| `rooms.outbox_deliveries` | `event_id,consumer` | Estado separado por consumidor, claim/lease/ack persistentes. |
| `reservations.outbox_events` | `id` | Envelope durable del productor reservations; no se replica en otros esquemas. |
| `reservations.outbox_deliveries` | `event_id,consumer` | Estado separado por consumidor, claim/lease/ack persistentes. |
| `billing.outbox_events` | `id` | Envelope durable del productor billing; no se replica en otros esquemas. |
| `billing.outbox_deliveries` | `event_id,consumer` | Estado separado por consumidor, claim/lease/ack persistentes. |
| `website.outbox_events` | `id` | Envelope durable del productor website; no se replica en otros esquemas. |
| `website.outbox_deliveries` | `event_id,consumer` | Estado separado por consumidor, claim/lease/ack persistentes. |

## 3. Normalización (hasta 3FN)
Se parte de un registro hipotético desnormalizado ReservaBruta(código, habitación, tipo, capacidad, cliente, contacto, entrada/salida, noches con precios, pagos, estancia, tarea, empleado, estado, política). No es dato de campo. Una reserva admite varias noches y varios intentos; unir listas en una sola fila crea grupos repetidos y producto cartesiano.

**1FN:** separar `price_nights`, `payment_attempts`, `reservation_history`, etc.; valores de negocio atómicos, sin lista de pagos ni noches en columnas concatenadas. `daterange` es un valor escalar del motor que modela intervalo, no grupo de atributos multivaluados. JSON/array técnicos en outbox/auditoría/idempotencia se justifican como snapshots tipados e inmutables, nunca fuente relacional de inventario.

**2FN:** una vez separadas las relaciones, los atributos que dependen de solo parte de clave compuesta se mueven: en (reservation_id, night_date), importe de noche depende de ambos, mientras owner/room/total pertenecen a reserva; en (event_id,consumer), lease y estado dependen de ambos, payload pertenece a evento; en (policy_version,revision), texto depende de ambas, horario/hold dependen solo de policy_version. `user_roles` no repite nombre de usuario ni rol.

**3FN:** eliminar dependencias transitivas de datos actuales: room_id→type_id→nombre y capacidad del tipo; la habitación solo conserva capacidad física propia (puede ser menor); reserva→owner_id→email actual no se usa para reconstruir contacto histórico; pago→reserva→total no debe redefinir monto; tarifa base/festiva→type_id→nombre se mantiene fuera; medio→storage_key no se copia a settings/galería; reportes se calculan, no se guardan porcentajes como hechos. Las relaciones de negocio se orientan a 3FN, no se afirma que toda tabla técnica o redundancia física esté en 3FN estricta.

| Dependencia funcional | Relación | Observación |
|---|---|---|
| id → nombre,capacidad | room_types | no repite tipo en habitaciones |
| id → type_id,capacidad física,número | rooms | nombre de tipo vía contrato |
| id → periodo,room,owner,status,total | reservations | código candidato único |
| reservation_id,night_date → amount,kind,versión tarifa | price_nights | clave completa, histórico |
| id → reservation_id,check_in_at,check_out_at | stays | hecho real, no precio |
| version → horario,hold,cancelación | policies | texto separado por revisión |
| type_id,version → importe, vigencia | base_rates | cada versión conserva historia |
| series_id,version → periodo,precio,estado versión | festive_rates | versión física inmutable salvo retiro |
| event_id,consumer → progreso, lease | outbox_deliveries | payload en events |

## 4. Excepciones físicas deliberadas
- `room_allocations` repite room_id/period/status de reservations para ejecutar EXCLUDE en una tabla; FK compuesta exacta y ON UPDATE CASCADE, `active` generado (no editado); PK reservation_id. Alternativa más normalizada: exclusión directamente en reservations; se conserva tabla de LLD por trazabilidad. Decisión BD-DP01 pendiente. No duplicar periodo en otras columnas de fecha de la misma tabla.
- `stays.room_id` y `cleaning_tasks.room_id` posibilitan unicidad/lock y FK de mismo cuarto; asegurar por FK compuesta. `payment_attempts.amount/currency` y `payment_reversals` son hechos de caja (también redundantes respecto a reserva/pago), FK compuesta fija precio y reversión completa; `payment_status` constante controla solo aprobado. `reservations.total` es snapshot materializado de suma, UoW prueba igualdad con detalle nocturno; no recalcular histórico desde tarifas actuales.
- `rooms.occupancy` es estado persistido coordinado con estancia abierta (invariante de dos tablas) y no reemplaza unicidad de estancia. `inventory_history.operability_snapshot` es observación histórica, no autoridad para determinar bloqueos programados futuros. `identity` guarda normalización y stamps técnicos de Identity. `projection_versions` son contadores técnicos. Los JSON/arrays de eventos o resultados son contratos versionados limitados, no EAV ni datos sensibles; los destinatarios de evento se deduplican y los avisos son filas normalizadas.
- Las redundancias son decisiones de rendimiento/integridad, con controles descritos en BD-03. Si un ajuste físico se rechaza, registrar ADR sucesor y modificar LLD/especificación antes de implementar; no afirmar 3FN absoluta.
