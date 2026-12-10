# LLD-02 — Diseño de módulos, entidades, interfaces y contratos

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 06** · 10/12/2026 · **Estado:** diseño propuesto, pendiente de aprobación y verificación. No es código ejecutable ni evidencia de pruebas.

## 1. Convenciones de dominio y puertos

Los modelos son lógicos, no DDL, ni código C#. `Instant` representa DateTimeOffset UTC (persistencia timestamptz); `DateOnly` para noches locales; `Guid` identificadores opacos; `Money` = decimal con escala 2 y moneda PEN (no float); `DateRange` = inicio inclusivo, fin exclusivo, no vacío. Los objetos de valor son inmutables. Los estados se cambian solo mediante métodos de dominio con invariantes. `Version` entero monotónico de edición; incrementarlo atómicamente; no se usa como sustituto del control PostgreSQL para reservas. No mapear directamente DTO HTTP a entidad. Identificadores entre módulos son referencias lógicas, no navegación EF hacia otros contextos. Fase 07 decidirá relaciones físicas y unicidades; conservar suficiente historia. Los términos `*Facts` son DTO internos inmutables de lectura, con IDs, estados y fechas, no entidades ajenas; no exponerlos al navegador.

BuildingBlocks: `IClock.UtcNow()` (producción reloj efectivo DB en transacción crítica; prueba controlada); `IUnitOfWork.Execute(operation, cancellation)` (Api implementa; módulos no hacen commit); `ITransactionScope` token opaco para contexto compartido; `IOutboxWriter.Append(envelope)`, `ICorrelationContext`, `Result<T>`/`ErrorCode`, `Page<T>`. No contiene reglas hoteleras ni dependencias de módulos. Cada módulo declara su puerto de orquestación propio; Api lo implementa mediante fachadas. Los comandos internos reciben actor verificado y token UoW cuando mutan, nunca un rol/actor arbitrario del navegador. Todos los métodos son async/cancelables donde realizan IO; aquí se muestran firmas conceptuales, no implementación. Cada fachada retorna `Result<T>` o proyecciones de lectura y falla si la operación exige transacción y no está enlistada. `Lock*` debe requerir UoW; no es una consulta HTTP. Repositorios privados no exportan IQueryable, DbContext o DbSet. El host no llama métodos internos de entidades.

## 2. Módulos

### MOD-01 — Identity

**Esquema:** `identity` · **Contexto lógico:** `IdentityDbContext` · **Casos de aplicación:** RegisterCustomer, Login, Logout, ManageUsers, Authorize, UpdateProfile.

| Tipo / clase | Clase lógica | Datos principales | Comportamientos (pseudofirmas) | Invariantes |
|---|---|---|---|---|
| `UserAccount` | Aggregate | Id: Guid; Name: string; NormalizedEmail: string; Role: Role; Active: bool; Version: long | RegisterCustomer(); ChangeStaffRole(); Activate(); Deactivate(); UpdateProfile() | Email único, un rol, último ADMIN protegido; Identity gestiona hash y security stamp. |
| `Session` | Entity | Id: Guid; UserId: Guid; CreatedAt: Instant; LastSeenAt: Instant; RevokedAt: Instant?; RoleVersion: long | Validate(); Touch(); Revoke() | 30 min inactiva y 8 h absoluta, revalidación en PostgreSQL; nunca contraseña. |
| `Role` | Enum | ADMIN; RECEPTIONIST; HOUSEKEEPING; CUSTOMER | Inmutable | Anónimo no persistido. |
| `LoginThrottle` | Entity | AccountKey: string; WindowStart: Instant; Failures: int; BlockedUntil: Instant? | RegisterFailure(); Reset() | 5 fallos en 15 min, bloqueo 15 min propuesto; hash de clave no revela usuario. |

**Contrato público de módulo:** `IIdentityFacade`. Capacidades / firmas conceptuales: `GetActiveUser(id); GetEligibleWorker(id); ValidateSession(sessionId, now); LockAccounts(sortedIds); RevokeSessions(userId)`.

**Puertos internos:** IUserRepository; ISessionRepository; ILoginThrottleStore; IIdentityOrchestrator. Implementación de persistencia y adaptadores en Infrastructure; Application orquesta un caso local o delega su puerto transversal al host; Presentation tiene DTO de entrada/salida y controllers. Los métodos del contrato se exponen solo dentro del proceso, no son rutas HTTP automáticamente.

### MOD-02 — Rooms

**Esquema:** `rooms` · **Contexto lógico:** `RoomsDbContext` · **Casos de aplicación:** ManageTypes, ManageRooms, PublishRoom, Catalog, Board, AssignTask, Start/CompleteTask, ReportIncident, Plan/ResolveMaintenance.

| Tipo / clase | Clase lógica | Datos principales | Comportamientos (pseudofirmas) | Invariantes |
|---|---|---|---|---|
| `RoomType` | Aggregate | Id: Guid; Name: string; Description: string; Capacity: int; Active: bool; Version: long | Change(); Deactivate() | Nombre único; no romper inventario/compromisos. |
| `Room` | Aggregate | Id: Guid; Number: string; TypeId: Guid; Capacity: int; Active: bool; Published: bool; Occupancy: enum; Cleaning: enum; PhotoId: Guid?; Version: long | Publish(); Retire(); Occupy(); ReleaseForCleaning(); MarkCleaningStarted(); MarkClean() | Ocupación/limpieza independientes; operatividad derivada de bloqueos vigentes; cambios solo por comandos. |
| `CleaningTask` | Aggregate | Id: Guid; RoomId: Guid; StayId: Guid; AssigneeId: Guid?; Status: enum; StartedAt: Instant?; CompletedAt: Instant?; Version: long | Assign(); Start(); Complete() | StayId único; PENDIENTE→EN_LIMPIEZA→COMPLETADA; no reasignar en curso. |
| `RoomIncident` | Aggregate | Id: Guid; RoomId: Guid; TaskId: Guid?; Severity: enum; Description: string; ReporterId: Guid; OpenedAt: Instant; ResolvedAt: Instant? | Report(); Resolve() | NORMAL o CRITICA; crítica bloquea; cierre ADMIN. |
| `RoomBlock` | Entity | Id: Guid; RoomId: Guid; IncidentId: Guid?; Kind: enum; StartDate: DateOnly; EndDate: DateOnly?; OpenedAt: Instant; ClosedAt: Instant? | Plan(); OpenCritical(); Close() | Planificado por fechas, crítico sin fin conocido hasta cierre UTC; historial inmutable de efectos. |
| `InventoryHistory` | Entity | RoomId: Guid; EffectiveAt: Instant; Active: bool; Operability: enum; BlockId: Guid? | Append() | Hechos temporales para RN-018; no retroeditar. |
| `RoomPhoto` | Entity | Id: Guid; RoomId: Guid; StorageKey: string; Version: long | ReplaceReference() | Solo referencia a media autorizada y durable. |

**Contrato público de módulo:** `IRoomsFacade`. Capacidades / firmas conceptuales: `LockTypes(sortedIds); LockRooms(sortedIds); GetEligibility(roomId, period); ApplyCheckIn(roomId, stayId); ApplyCheckOut(roomId, stayId); CreateCleaningTaskOnce(roomId, stayId); GetInventoryFacts(period); ListAffectedBlocks(roomId, period); GetCatalogVersion()`.

**Puertos internos:** IRoomRepository; IRoomTypeRepository; ICleaningTaskRepository; IIncidentRepository; IRoomBlockRepository; IRoomOrchestrator; IMediaStore. Implementación de persistencia y adaptadores en Infrastructure; Application orquesta un caso local o delega su puerto transversal al host; Presentation tiene DTO de entrada/salida y controllers. Los métodos del contrato se exponen solo dentro del proceso, no son rutas HTTP automáticamente.

### MOD-03 — Reservations

**Esquema:** `reservations` · **Contexto lógico:** `ReservationsDbContext` · **Casos de aplicación:** Search, CreateWeb/Staff, ConfirmPayment, Expire, GetOwn, Cancel/NoShow, CheckIn, CheckOut.

| Tipo / clase | Clase lógica | Datos principales | Comportamientos (pseudofirmas) | Invariantes |
|---|---|---|---|---|
| `Reservation` | Aggregate | Id: Guid; Code: string; RoomId: Guid; OwnerId: Guid?; RegisteredBy: Guid; Channel: enum; Status: enum; Period: DateRange; Guests: int; Price: Money; Policy: PolicySnapshot; ExpiresAt: Instant; Version: long | CreatePending(); Confirm(); Expire(); Cancel(); CheckIn(); CheckOut() | Transiciones RN-007/009/012/013; PENDIENTE/CONFIRMADA/CHECK_IN activas; terminales no reactivan. |
| `RoomAllocation` | Entity | Id: Guid; ReservationId: Guid; RoomId: Guid; Period: DateRange; Active: bool | Activate(); Release() | Una asignación por reserva; exclusión GiST por habitación y rango activo. |
| `GuestContact` | Value object | ContactName: string; GuestName: string; Email: string?; Phone: string? | Inmutable | Datos mínimos, sin documento completo; acceso restringido. |
| `Stay` | Entity | Id: Guid; ReservationId: Guid; RoomId: Guid; CheckInAt: Instant; CheckOutAt: Instant?; InBy: Guid; OutBy: Guid? | Open(); Close() | Reserva única y solo una estancia activa por habitación; conservar horas reales. |
| `PriceNightSnapshot` | Value object | Date: DateOnly; Amount: Money; Kind: enum; RateVersion: long | Inmutable | Desglose inmutable por noche. |
| `ReservationHistory` | Entity | ReservationId: Guid; From: enum?; To: enum; At: Instant; ActorId: Guid?; Reason: string? | Append() | Motivo NO_SHOW no estado adicional; historial sin borrado. |
| `PolicySnapshot` | Value object | Version: string; CheckInFrom: time; CheckOutBy: time; HoldMinutes: int; CancellationRule: string; PublicTextRevision: long | Inmutable | Congelado al reservar; no recalcular por edición web. |

**Contrato público de módulo:** `IReservationsFacade`. Capacidades / firmas conceptuales: `GetActiveCommitments(roomId, period); ExpireRelevantUnderLock(roomId, now); CreatePending(command, quoteSnapshot, now); ConfirmUnderLock(id, now); CancelUnderLock(id, reason, now); OpenStay(id, now); CloseStay(id, now); GetReservationFacts(period); GetStayFacts(period); GetOwner(id)`.

**Puertos internos:** IReservationRepository; IAllocationRepository; IStayRepository; IReservationHistoryRepository; IReservationOrchestrator. Implementación de persistencia y adaptadores en Infrastructure; Application orquesta un caso local o delega su puerto transversal al host; Presentation tiene DTO de entrada/salida y controllers. Los métodos del contrato se exponen solo dentro del proceso, no son rutas HTTP automáticamente.

### MOD-04 — Billing

**Esquema:** `billing` · **Contexto lógico:** `BillingDbContext` · **Casos de aplicación:** SetBaseRate, ManageFestiveRate, Quote, SimulatePayment, GetPayment.

| Tipo / clase | Clase lógica | Datos principales | Comportamientos (pseudofirmas) | Invariantes |
|---|---|---|---|---|
| `BaseRate` | Aggregate | Id: Guid; TypeId: Guid; Amount: Money; EffectiveAt: Instant; Version: long | SetAmount() | Una base vigente por tipo, conservar versiones históricas. |
| `FestiveRate` | Aggregate | Id: Guid; TypeId: Guid; Period: DateRange; Amount: Money; Active: bool; Version: long | Set(); Retire() | Exclusión por tipo/rango activo, contiguas permitidas. |
| `PaymentAttempt` | Aggregate | Id: Guid; ReservationId: Guid; Amount: Money; Status: enum; RecordedAt: Instant; Scenario: enum | RecordApproved(); RecordRejected() | Solo SIMULADO; máximo un APROBADO por reserva; nunca tarjeta. |
| `PaymentReversal` | Entity | Id: Guid; PaymentId: Guid; ReservationId: Guid; Amount: Money; RecordedAt: Instant; ReasonCode: string | CreateOnce() | Máximo una reversión total por reserva; registro separado. |
| `Quote` | Value object | RoomId: Guid; Period: DateRange; Guests: int; Nights: PriceNight[]; Total: Money; RateVersions: string; PolicyVersion: string | Calculate(); CompareAccepted() | Precio servidor, token opaco, suma exacta por noche. |

**Contrato público de módulo:** `IBillingFacade`. Capacidades / firmas conceptuales: `GetQuote(roomFacts, period, guests, policyVersion); RecordAttempt(reservationId, frozenAmount, scenario, now); ReverseOnce(reservationId, reason, now); GetCashFacts(period); GetRateVersion()`.

**Puertos internos:** IRateRepository; IPaymentRepository; ISimulatedPaymentPolicy; IBillingOrchestrator. Implementación de persistencia y adaptadores en Infrastructure; Application orquesta un caso local o delega su puerto transversal al host; Presentation tiene DTO de entrada/salida y controllers. Los métodos del contrato se exponen solo dentro del proceso, no son rutas HTTP automáticamente.

### MOD-05 — Notifications

**Esquema:** `notifications` · **Contexto lógico:** `NotificationsDbContext` · **Casos de aplicación:** DeliverEvent, ListOwn, MarkRead.

| Tipo / clase | Clase lógica | Datos principales | Comportamientos (pseudofirmas) | Invariantes |
|---|---|---|---|---|
| `Notification` | Aggregate | Id: Guid; EventId: Guid; RecipientId: Guid; Kind: enum; ResourceId: Guid; Message: string; CreatedAt: Instant; ReadAt: Instant? | Create(); MarkRead() | Unique EventId+RecipientId; aviso privado, lectura idempotente. |
| `ConsumedEvent` | Entity | EventId: Guid; Consumer: string; ProcessedAt: Instant | Record() | Unique evento/consumidor; efecto y registro en la misma transacción. |

**Contrato público de módulo:** `INotificationsFacade`. Capacidades / firmas conceptuales: `Consume(eventEnvelope, recipientIds); ListOwn(userId, page); MarkOwnRead(userId, notificationId, now)`.

**Puertos internos:** INotificationRepository; IConsumedEventStore. Implementación de persistencia y adaptadores en Infrastructure; Application orquesta un caso local o delega su puerto transversal al host; Presentation tiene DTO de entrada/salida y controllers. Los métodos del contrato se exponen solo dentro del proceso, no son rutas HTTP automáticamente.

### MOD-06 — Reporting

**Esquema:** `reporting` · **Contexto lógico:** `ReportingDbContext` · **Casos de aplicación:** ReportOccupancy, ReportRevenue, ReportReservations, Audit.

| Tipo / clase | Clase lógica | Datos principales | Comportamientos (pseudofirmas) | Invariantes |
|---|---|---|---|---|
| `AuditEntry` | Entity | Id: Guid; ActorId: Guid?; Role: string; Action: string; ResourceId: Guid?; At: Instant; Outcome: enum; CorrelationId: string | Append() | Append-only, sin PII innecesaria; solo lectura ADMIN. |
| `OccupancyReport` | Read model | From: DateOnly; To: DateOnly; Occupied: int; Eligible: int; Percentage: decimal?; AsOf: Instant | Calculate() | RN-018; N/D si denominador cero. |
| `RevenueReport` | Read model | From: DateOnly; To: DateOnly; Gross: Money; Reversed: Money; Net: decimal; AsOf: Instant | Calculate() | Importes simulados, neto puede negativo. |
| `ReservationReport` | Read model | From: DateOnly; To: DateOnly; Groups: CountByStatusChannel[]; AsOf: Instant | Calculate() | Por fecha de creación y estado actual. |

**Contrato público de módulo:** `IReportingFacade`. Capacidades / firmas conceptuales: `AppendAudit(auditFacts); BuildOccupancy(inventoryFacts, stayFacts, period); BuildRevenue(cashFacts, period); BuildReservationReport(reservationFacts, period); ReadAudit(filter)`.

**Puertos internos:** IAuditRepository; IReportOrchestrator. Implementación de persistencia y adaptadores en Infrastructure; Application orquesta un caso local o delega su puerto transversal al host; Presentation tiene DTO de entrada/salida y controllers. Los métodos del contrato se exponen solo dentro del proceso, no son rutas HTTP automáticamente.

### MOD-07 — Website

**Esquema:** `website` · **Contexto lógico:** `WebsiteDbContext` · **Casos de aplicación:** PublicContent, EditGeneral/Cover, ManageServices/Contact, EditPolicyText, Gallery.

| Tipo / clase | Clase lógica | Datos principales | Comportamientos (pseudofirmas) | Invariantes |
|---|---|---|---|---|
| `SiteSettings` | Aggregate | Id: Guid; Name: string; Title: string; Description: string; CoverId: Guid?; Demo: bool; Version: long | UpdateGeneral(); ReplaceCover() | Solo ADMIN; demo no se oculta sin validación. |
| `ServiceItem` | Aggregate | Id: Guid; Name: string; Description: string; Published: bool; Version: long | Update(); SetPublication() | Solo contenido aprobado. |
| `ContactInfo` | Aggregate | Id: Guid; Email: string?; Phone: string?; LocationText: string; Version: long | Update() | Datos de contacto autorizados. |
| `PolicyText` | Aggregate | PolicyVersion: string; DisplayText: string; Revision: long | UpdateComplementaryText() | No altera reglas ejecutables; se conserva revisión aceptada. |
| `GalleryItem` | Aggregate (P1) | Id: Guid; MediaId: Guid; Caption: string; Position: int; Published: bool; Version: long | Update(); Reorder(); Withdraw() | No borrar media referenciada; P1. |
| `WebsiteMedia` | Entity | Id: Guid; StorageKey: string; ContentType: string; Width: int; Height: int | RegisterReference() | Archivo durable antes de commit. |

**Contrato público de módulo:** `IWebsiteFacade`. Capacidades / firmas conceptuales: `GetPublicContent(); GetContentVersions(); UpdateSettings(command); UpdateServices(command); UpdateContact(command); UpdatePolicyText(command); UpdateGallery(command)`.

**Puertos internos:** IWebsiteRepository; IMediaStore; IWebsiteOrchestrator. Implementación de persistencia y adaptadores en Infrastructure; Application orquesta un caso local o delega su puerto transversal al host; Presentation tiene DTO de entrada/salida y controllers. Los métodos del contrato se exponen solo dentro del proceso, no son rutas HTTP automáticamente.

## 3. Contratos de colaboración y dueño de la escritura

| Operación | Host/orquestador lógico | Contratos participantes | Efecto / unidad |
|---|---|---|---|
| Crear/cambiar cuenta | IdentityOrchestrator | Identity, Rooms, Reporting | bloqueo de cuenta y tareas, último admin, revocación, audit; una UoW |
| Tipo/inventario | RoomOrchestrator | Rooms, Reservations, Billing, Reporting | comprobar compromisos y versiones; solo Rooms escribe inventario |
| Búsqueda/cotización | ReservationOrchestrator | Rooms, Reservations, Billing, Website (política vigente) | lectura coherente; precio no bloquea inventario |
| Crear | ReservationOrchestrator | Identity, Rooms, Billing, Reservations, Website, Reporting | adquirir locks, expirar, comparar token, insertar reserva/asignación, audit/outbox, commit |
| Pago/confirmación | ReservationOrchestrator | Identity, Rooms, Reservations, Billing, Reporting | único pago y confirmación atómica; Billing calcula intento desde importe congelado |
| Cancelar/no-show | ReservationOrchestrator | Rooms, Reservations, Billing, Reporting | liberar + reversión + audit/outbox, una UoW |
| Expirar | ExpiryJob/ReservationOrchestrator | Rooms, Reservations, Reporting | transición bajo lock; entrega posterior |
| Check-in/out | ReservationOrchestrator | Identity, Rooms, Reservations, Reporting | una UoW, estancia y ocupación/tarea |
| Limpieza/incidencia | RoomOrchestrator | Identity, Rooms, Reservations, Reporting | asignación y cambios autorizados, bloqueo y riesgos |
| Tarifas | BillingOrchestrator | Rooms, Billing, Reporting | guardia tipo, historia precio, versión catálogo; no cambiar reservas |
| Aviso | OutboxRelay | productor, Identity (destinatarios activos), Notifications | consumidor deduplica, confirma entrega independiente |
| Reportes | ReportOrchestrator | Rooms, Reservations, Billing, Reporting | snapshot de hechos en DB; solo Reporting presenta agregado |
| Contenido | WebsiteOrchestrator | Website, Reporting, Rooms/Billing para catálogo por contratos | media previa, commit versión, invalidar después |

Los contratos de `Get*Facts` deben aceptar filtro por periodo y devolver proyecciones agregables en lote, no hacer una consulta por habitación/noche. Si tamaño exige cálculo SQL, encapsularlo en consultas propias (no escribir ni navegar entidades ajenas). Para reporte consistente, host comparte transacción de lectura REPEATABLE READ; cada dueño aporta hechos necesarios, Reporting calcula fórmula con un único asOf. Para disponibilidad, obtener snapshot de lectura consistente, precio y bloques; se revalida en POST. Ninguna llamada de contrato entre módulos inicia otra orquestación recursiva. Las fachadas solo ejecutan el paso local; el host decide orden y transacción. Las dependencias físicas no son las flechas lógicas de colaboración. La implementación posterior decidirá firmas tipadas exactas sin cambiar semántica.

## 4. Eventos durables y DTO de intercambio

`EventEnvelope`: eventId UUID, type string, schemaVersion int=1, occurredAtUtc, resourceId UUID, correlationId, payload mínimo, recipientIds deterministas cuando aplicable. `ReservationConfirmed/Cancelled/Expired` incluye reservationId y destinatarios autorizados (cliente dueño si existe, personal correspondiente); `CleaningAssigned/Completed` incluye taskId/roomId/assigneeId, sin datos del huésped; `CriticalIncidentOpened` incluye roomId/incidentId y personal autorizado; `PublicProjectionChanged` incluye proyección, versiones y claves antiguas, sin PII. Persistir una entrega por consumidor en productor, retry/lease; no depender de DomainEvent en memoria. Resolución de destinatarios se hace según política RN-017 en transacción o snapshot determinista persistido; al entregar revalidar elegibilidad y no reasignar aviso ajeno. Si no queda destinatario autorizado, registrar resolución explícita, no perder silenciosamente evento. Véase LLD-04.

`ActorContext`: id de cuenta autenticada, rol actual, sessionId, correlationId; para job interno actor System sin sexto rol. `RoomEligibility`: roomId, typeId, active, published, capacity, occupancy, cleaning, activeBlocks, version; no PII. `QuoteSnapshot`: roomId, period, guests, nights, total, currency, rate versions, policy snapshot. `StayFacts`, `InventoryFacts`, `CashFacts`, `ReservationFacts`: ventanas y hechos UTC/local necesarios para RN-018, sin contacto. `AuditFacts`: actor, acción, recurso, UTC, outcome, correlation; no cuerpo sensible.
