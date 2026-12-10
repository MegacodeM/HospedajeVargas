# FASE 03A — Actores, permisos y flujos

**Proyecto:** Hospedaje Vargas (HV-2026)  
**Curso:** Arquitectura de Software  
**Fecha:** 9 de diciembre de 2026  
**Versión:** 1.0 — propuesta para aprobación; sin implementación ni resultados de pruebas.
**Ruta:** `docs/03-actores-y-flujos.md`

Antecedentes: [Fase 01](01-analisis-del-problema.md), [Fase 02](02-alcance-y-objetivos.md).
Paquete Fase 03: [actores y flujos](03-actores-y-flujos.md) · [RF y trazabilidad](04-requerimientos-funcionales.md) · [RNF](05-requerimientos-no-funcionales.md) · [reglas y decisiones](06-reglas-de-negocio.md).

## 0. Contexto y uso

Un establecimiento, múltiples habitaciones físicas; cinco actores, cuatro roles autenticados; siete módulos (Identity, Rooms, Reservations, Billing, Notifications, Reporting, Website). React/TypeScript, ASP.NET Core .NET 10, PostgreSQL 18 y Redis; monolito modular. P0 indispensable, P1 diferible con registro de cambios, P2 excluido. Los procesos actuales del negocio no han sido comprobados: estos son flujos TO-BE propuestos, no resultados de entrevistas. No asumir inventario ni precios de las maquetas. Antes de implementar, aprobar las decisiones DP-01–DP-10 de `06-reglas-de-negocio.md`. No cambiar el alcance sin registrar el cambio.

## 1. Actores y límites

| Actor | Rol | Acceso | Responsabilidad |
|---|---|---|---|
| ACT-001 Administrador | ADMIN | /admin | Personal, inventario, tarifas, reservas, supervisión, reportes, auditoría y sitio web |
| ACT-002 Recepcionista | RECEPTIONIST | /receptionist | Atención, reservas, datos mínimos de huéspedes, pagos de prueba, entradas/salidas y asignación de limpieza |
| ACT-003 Personal de limpieza | HOUSEKEEPING | /housekeeping | Solo sus tareas asignadas, estado necesario de habitación e incidencias |
| ACT-004 Cliente o turista | CUSTOMER | Portal compartido /, /habitaciones, /reservar, /mis-reservas | Buscar, reservar, pagar en simulación, consultar y cancelar sus propias reservas |
| ACT-005 Visitante | Anónimo | Portal público, /login, /registro | Consultar contenido, catálogo y disponibilidad; registrarse o autenticarse |

No existe superadministrador, webmaster separado ni rol de BD por actor. Un visitante es anónimo, no un usuario persistido. El administrador crea las cuentas de personal; solo CUSTOMER se registra públicamente. Los tres roles del personal tienen paneles; el cliente sigue en el portal, sin sidebar administrativo. Operaciones de personal requieren rol y autorización en servidor. El personal también puede consultar el portal anónimo.

## 2. Matriz de autorización

S = permitido; P = propio/asignado; N = denegado. Cada permiso protegido exige cuenta activa. Las consultas públicas nunca incluyen datos privados. La interfaz no reemplaza al backend.

| Operación | ADMIN | RECEPTIONIST | HOUSEKEEPING | CUSTOMER | Anónimo |
|---|---|---|---|---|---|
| Consultar portal, catálogo y búsqueda pública | S | S | S | S | S |
| Registro público de cuenta CUSTOMER | N | N | N | N | S |
| Login (cuenta activa) / logout | S | S | S | S | Login |
| Gestionar cuentas de personal/estado de usuarios | S | N | N | N | N |
| Gestionar tipos, habitaciones, publicación y tarifas | S | N | N | N | N |
| Gestionar contenido Website | S | N | N | N | N |
| Consultar tablero operativo/agenda privada | S | S | N | N | N |
| Crear reserva para tercero | S | S | N | N | N |
| Crear reserva propia en línea | N | N | N | P | N |
| Consultar reservas/detalles y pagos | S | S | N | P | N |
| Simular pago de reserva | S | S | N | P | N |
| Cancelar reserva / no-show | S | S | N | P (solo cancelación) | N |
| Check-in y check-out | S | S | N | N | N |
| Consultar/asignar tareas de limpieza | S | S | P (consulta) | N | N |
| Iniciar/finalizar tareas | N | N | P | N | N |
| Registrar incidencias | S | S | P | N | N |
| Resolver incidencias/bloqueos y mantenimiento | S | N | N | N | N |
| Consultar notificaciones | P | P | P | P | N |
| Reportes globales y auditoría | S | N | N | N | N |
| Editar perfil propio (P1, cliente) | N | N | N | P | N |

Un administrador no suplanta al trabajador para completar limpieza. Acciones administrativas respetan las mismas reglas de integridad. La desactivación de una cuenta no elimina registros históricos; tampoco desactiva al último administrador activo.

## 3. FL-01 — Administrador

**Entrada:** cuenta ADMIN activa y autenticación válida. **Salida:** configuración e información persistidas; reportes consultados; cambios auditados. RF-002 a RF-005, RF-007 a RF-009, RF-011 a RF-012, RF-014 a RF-015, RF-018 a RF-029 según permiso, RF-031 a RF-040.

1. Inicia sesión y accede a /admin; visualiza resumen obtenido de la API (no valores fijos).
2. Gestiona trabajadores (alta, rol permitido, estado); administra tipos y habitaciones físicas con capacidad, publicación y fotografías. Los cambios que invaliden compromisos existentes se rechazan o requieren resolverlos primero.
3. Define tarifa base por tipo y periodos festivos sin solapes ambiguos; revisa el precio por noche. Las reservas ya creadas conservan su importe.
4. Supervisa reservas, pagos de prueba, disponibilidad, recepción, tareas e incidencias; puede ejecutar las operaciones de recepción permitidas, pero no iniciar/finalizar tareas en nombre de limpieza.
5. Revisa incidencias críticas y conflictos de mantenimiento con futuras reservas; resuelve bloqueo tras verificación física, o contacta al cliente y registra cancelación autorizada si procede.
6. Consulta ocupación por noches, conteos de reservas e ingresos netos simulados por periodo y auditoría.
7. Edita portada, servicios, contacto y textos compatibles con las políticas aprobadas; valida imágenes. Guarda y consulta el portal público tras invalidar caché. Galería adicional P1.
8. Cierra sesión.

**Alternos:** credenciales inválidas → mensaje genérico, sin sesión; usuario no activo → denegar; datos inválidos/periodos solapados → no persistir; habitación con reserva activa → no desactivar ni disminuir capacidad de forma incompatible; error de almacenamiento de imagen → conservar publicación anterior; Redis caído → lectura desde BD; acceso por rol ajeno → 403. Los reportes no muestran ingresos bancarios reales.

## 4. FL-02 — Recepcionista

**Entrada:** RECEPTIONIST activo. **Salida:** reservas, pagos y estancias registradas; tarea asignada; auditoría. RF-002 a RF-005, RF-011 a RF-012, RF-014, RF-016, RF-018 a RF-024, RF-027 a RF-029, RF-031.

1. Inicia sesión en /receptionist y consulta agenda del día, próximas llegadas/salidas y estado operativo.
2. Si atiende teléfono/presencial, registra datos mínimos del huésped, fechas y capacidad. El servidor calcula la tarifa; la persona acepta el precio; crea reserva pendiente del mismo inventario que el portal. No crea cuenta pública a nombre del huésped.
3. Consulta una reserva existente por código o datos mínimos; registra pago simulado o revisa su estado. Si es aceptado y vigente, la reserva se confirma una sola vez.
4. Verifica físicamente identidad y llegada (actividad manual); registra check-in solo para una reserva confirmada, en horario permitido y habitación libre, limpia y operativa.
5. Al terminar estancia registra salida real. Se finaliza reserva, libera ocupación, deja la limpieza pendiente y genera exactamente una tarea de limpieza por estancia.
6. Asigna tarea pendiente a trabajador activo con rol HOUSEKEEPING; consulta su progreso y los avisos. No marca la limpieza por el trabajador.
7. Si existe incidencia, registra el problema o comunica al administrador; no desbloquea incidencias críticas.
8. Cierra sesión.

**Alternos:** habitación en conflicto → seleccionar otra; reserva pendiente vencida → nueva reserva, no reactivar; pago rechazado → reintento dentro de plazo; llegada fuera de política → informar al administrador; habitación sucia/ocupada/bloqueada → no check-in; salida repetida → mismo resultado sin segunda tarea; no-show tras fecha de entrada → operación autorizada con motivo; cancelación antes de ingreso según RN-009. No cambia tarifas ni contenido web.

## 5. FL-03 — Personal de limpieza

**Entrada:** HOUSEKEEPING activo y tarea asignada. **Salida:** tiempos y estado persistidos, incidencia si existe; recepción ve resultado. RF-002 a RF-005, RF-012 a RF-014, RF-031.

1. Inicia sesión desde computadora o celular y accede a /housekeeping.
2. Consulta sus tareas pendientes/en proceso; identifica habitación, prioridad por próxima llegada y datos operativos necesarios, sin información de huéspedes.
3. Selecciona una tarea propia pendiente e inicia limpieza; sistema registra fecha/hora UTC y estado EN_LIMPIEZA.
4. Realiza físicamente la limpieza (manual). Si encuentra un problema, registra descripción y severidad. Si es crítico, el sistema impide nuevo ingreso y genera aviso a administración/recepción.
5. Al terminar, marca tarea completada; habitación LIMPIA. Si hay incidencia crítica sin resolver, continúa no operativa; limpieza terminada no significa habilitación automática.
6. Consulta su próxima tarea; historial ampliado P1. Cierra sesión.

**Alternos:** ninguna tarea → estado vacío; tarea ajena → 403/404 según política de no revelación; tarea reasignada antes de iniciar → denegar acceso; intento de finalizar sin iniciar → conflicto; reintento de finalizar → no duplica marcas ni avisos; incidencia crítica → escalar, no desbloquear. No modifica tarifas, pagos, reservas ni datos de huéspedes.

## 6. FL-04 — Cliente o turista

**Entrada:** portal público y cuenta CUSTOMER (se puede buscar antes del login). **Salida:** reserva propia confirmada, pendiente, expirada o cancelada. RF-001 a RF-003, RF-005 a RF-006, RF-010, RF-016 a RF-017, RF-019 a RF-022, RF-027 a RF-029, RF-031, RF-036.

1. Consulta inicio, servicios y habitaciones. Selecciona entrada, salida y huéspedes; busca por fechas y capacidad. Precios informativos hasta cotización validada.
2. Selecciona habitación disponible (puede presentarse agrupada por tipo); si no está autenticado, login/registro y retorno seguro a selección, revalidando disponibilidad. Conserva navegación superior.
3. Revisa datos de estancia, importe en PEN y políticas; acepta el total del servidor. Una reserva corresponde a una habitación física.
4. Envía solicitud; servidor valida capacidad, fechas, operatividad, precio y reserva activa. Si procede, crea pendiente con código único y vencimiento de 15 min propuesto.
5. En el mismo portal, realiza pago de prueba sin datos de tarjeta. El sistema confirma solo si la reserva sigue vigente y la transacción fue aprobada.
6. Visualiza código, estado, fechas, importe y constancia interna de demostración. Consulta Mis reservas y notificaciones propias.
7. Puede cancelar una reserva pendiente/confirmada antes del check-in programado si cumple política. La cancelación conserva historial, libera fechas y registra reversión simulada si aplica. Perfil P1. Cierra sesión.

**Alternos:** fechas/capacidad inválidas → corregir; sin disponibilidad → cambiar fechas o habitación; precio cambiado → mostrar nuevo total y pedir aceptación; HTTP 409 por concurrencia → volver a buscar sin pago; pago rechazado → reintentar antes de vencer; pago tardío → no confirmar, volver a buscar; acceso a reserva ajena → denegar; cancelación no permitida → explicar; fallo de red → consultar estado y reintentar con misma clave idempotente. El portal nunca solicita datos bancarios reales.

## 7. FL-05 — Visitante

**Entrada:** acceso anónimo por HTTPS. **Salida:** información consultada o transición a cliente autenticado. RF-001, RF-002, RF-010, RF-016, RF-027, RF-036.

1. Abre página principal y navega por habitaciones, servicios, galería si P1, contacto y políticas.
2. Consulta tipos, fotos, capacidad y tarifas orientativas; selecciona fechas/huéspedes y visualiza resultados públicos con precio actualizado por servidor.
3. Selecciona una opción; si pulsa Reservar, se dirige a login/registro, conservando selección no sensible. No existe reserva ni bloqueo antes de autenticar y confirmar solicitud.
4. Si se registra con datos válidos, se crea solo CUSTOMER; continúa FL-04 tras iniciar sesión. Si no, puede seguir navegando.

**Alternos:** no hay habitaciones → cambiar criterios; contenido no publicado → no visible; solicitud directa a API protegida → 401; registro con correo existente → no duplica cuenta ni revela detalles innecesarios; retorno de login no puede apuntar a dominio externo.

## 8. Flujo TO-BE integrado

```mermaid
flowchart TD
  V[Visitante busca] --> L[Cliente se autentica]
  L --> Q[Acepta cotizacion]
  R[Recepcion registra tercero] --> Q
  Q --> B{Bloqueo valido en PostgreSQL}
  B -- No --> V
  B -- Si --> P[Reserva pendiente]
  P --> M{Pago simulado vigente aprobado}
  M -- No --> E[Reintentar o expirar]
  E -- Vigente --> M
  E -- Vencida --> F[Liberar fechas]
  M -- Si --> C[Confirmada]
  P --> X[Cancelar segun politica]
  C --> X
  X --> F
  C --> I{Check-in permitido}
  I -- No --> H[Resolver impedimento]
  H --> I
  I -- Si --> O[Ocupada]
  O --> S[Check-out atomico]
  S --> T[Tarea pendiente unica]
  T --> A[Recepcion asigna]
  A --> Z[Trabajador inicia y finaliza]
  Z --> G{Incidencia critica abierta}
  G -- Si --> J[Administrador resuelve]
  J --> K[Habitacion preparada si cumple condiciones]
  G -- No --> K
  K --> W[Reportes y auditoria]
```

## 9. Estados e invariantes de navegación

| Entidad | Estado inicial | Transiciones admitidas (detalle en RN) |
|---|---|---|
| Reserva | PENDIENTE | CONFIRMADA, CANCELADA, EXPIRADA; CONFIRMADA → CHECK_IN o CANCELADA; CHECK_IN → FINALIZADA |
| Tarea de limpieza | PENDIENTE (sin asignar o asignada) | EN_LIMPIEZA → COMPLETADA; asignación solo antes de iniciar |
| Ocupación actual | LIBRE | OCUPADA al check-in; LIBRE al check-out |
| Limpieza | LIMPIA o PENDIENTE según alta | PENDIENTE al salir; EN_LIMPIEZA al iniciar; LIMPIA al terminar |
| Operatividad | OPERATIVA | MANTENIMIENTO o FUERA_DE_SERVICIO mediante bloqueo; vuelve a OPERATIVA solo con resolución autorizada |
| Pago de prueba | Intento iniciado | RECHAZADO o APROBADO; aprobado puede tener reversión simulada única por cancelación |

La disponibilidad futura se calcula por intervalos, no por el color de una tarjeta de habitación. Un estado limpio no elimina bloqueo de mantenimiento. El sistema debe preservar condiciones ante reintentos y dos réplicas. Las operaciones físicas de verificación de identidad, atención, limpieza y reparación siguen siendo manuales.

## 10. Interfaces y navegación propuestas

- Portal compartido: `/`, `/habitaciones`, `/habitaciones/:id`, `/login`, `/registro`, `/reservar`, `/mis-reservas`. Mantener barra superior; detalles y pago pueden ser pasos/modales, no páginas independientes obligatorias.
- Panel ADMIN: `/admin` con pestañas inventario, tarifas, personal, reservas, limpieza, reportes, gestión web.
- Panel RECEPTIONIST: `/receptionist` con agenda, reservas, disponibilidad, ingresos/salidas, pagos de prueba y tareas.
- Panel HOUSEKEEPING: `/housekeeping` con tareas propias y registro de incidencia, apto para celular.
- Granate/blanco y glassmorfismo selectivo solo en barra superior, modales y paneles flotantes. Tablas, formularios y tarjetas legibles. Referencias visuales no son código ni datos reales.

## 11. Cierre y dependencias

Los flujos detallan AF-01–AF-20 y PA-01–PA-12 de Fase 02; las actividades manuales siguen PM-01–PM-06 del documento original. La matriz RF/RN/RNF/CA y pruebas reside en `04-requerimientos-funcionales.md`. Diagramas UML/BPMN de detalle se realizarán en Fase 04. No implementar todavía. Todos los flujos son propuesta TO-BE y deberán aprobarse.
