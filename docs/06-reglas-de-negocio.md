# FASE 03D — Reglas de negocio y decisiones pendientes

**Proyecto:** Hospedaje Vargas (HV-2026)  
**Curso:** Arquitectura de Software  
**Fecha:** 9 de diciembre de 2026  
**Versión:** 1.0 — propuesta para aprobación; sin implementación ni resultados de pruebas.
**Ruta:** `docs/06-reglas-de-negocio.md`

Antecedentes: [Fase 01](01-analisis-del-problema.md), [Fase 02](02-alcance-y-objetivos.md).
Paquete Fase 03: [actores y flujos](03-actores-y-flujos.md) · [RF y trazabilidad](04-requerimientos-funcionales.md) · [RNF](05-requerimientos-no-funcionales.md) · [reglas y decisiones](06-reglas-de-negocio.md).

## 0. Control y alcance

20 reglas de negocio consolidadas, aplicables al único establecimiento. Complementan los RF y RNF y concretan DP-01–DP-10 de Fase 02. Son propuestas para aprobación del estudiante/administrador si existe y docente cuando corresponda. Los datos de operación no han sido validados; no atribuir políticas ni inventario reales al hospedaje. No codificar reglas ambiguas sin aprobación. Conservar cambios mediante versión/ADR y trazabilidad. P0 significa imprescindible para el MVP, no un resultado ejecutado.

## 1. Decisiones pendientes resueltas como propuestas

| ID original | Decisión propuesta para aprobación | Reglas / pendiente externo |
|---|---|---|
| DP-01 | Trabajar con caso académico simulado mientras no haya inventario, tarifas ni entrevistas autorizadas. Un establecimiento; dataset sintético determinista. No usar cifras de maquetas como reales. | RN-004,020. Confirmar caso con estudiante/docente; validación de campo sigue pendiente. |
| DP-02 | Zona America/Lima; entrada 14:00 a 23:59 del día de llegada y salida prevista 12:00 del día de salida; fechas locales, mínimo 1 noche, máximo 30 por propuesta; permitir hoy solo antes del cierre del día y fechas futuras hasta 365 días desde hoy; marcas UTC. | RN-003,012,013; horario real pendiente de aprobación. |
| DP-03 | Bloqueo persistente de 15 minutos desde creación en servidor, no prorrogable por reintentos; vencimiento inclusivo (ahora ≥ vence), tarea de expiración coordinada cada ≤60 s en condiciones normales y limpieza transaccional bajo demanda. | RN-006,007,008. |
| DP-04 | Cancelación por dueño/personal antes de hora programada de ingreso; liberar fechas y reversión simulada total si existía pago. Recepción/ADMIN puede registrar no-show con motivo desde el día local siguiente al previsto de llegada si nunca ingresó, sin cancelación automática. Incidencia crítica puede justificar cancelación excepcional por ADMIN antes de check-in con motivo y aviso; no modificar estancia iniciada. | RN-009. No hay cobro ni devolución real. |
| DP-05 | PEN, precio decimal a dos decimales, tarifa base por tipo, festiva por intervalo [inicio,fin) sin solape por tipo; sumar por noche y congelar desglose/total y política aceptada al crear. Si cambia cotización, pedir consentimiento nuevo; no recalcular reservas históricas. | RN-005. |
| DP-06 | Check-in de CONFIRMADA, fecha de llegada y desde 14:00, habitación libre/limpia/operativa. No check-in tardío al día siguiente en MVP: personal registra no-show y gestiona nueva reserva si corresponde. Check-out efectivo válido tras ingreso, anticipado o tardío permitido con registro real y sin recargo/reembolso por diferencia de noches en MVP; mantener importe histórico. Una estancia que se prolonga bloquea nuevo ingreso. | RN-012,013,016. |
| DP-07 | Mantenimiento planificado por fechas: rechazar solapes con compromisos activos; incidencia crítica inmediata (bloqueo sin fin conocido hasta resolución) puede coexistir con reservas previas, las señala sin cancelación silenciosa. Serializar bloqueo y nueva asignación por habitación. ADMIN resuelve tras verificación; si quedan bloqueos activos no habilitar. | RN-015,016. |
| DP-08 | Portada y foto por habitación P0; galería ampliada P1. Almacenamiento persistente compartido, nombres generados, JPG/PNG/WebP raster válidos, máximo 5 MiB de subida, optimización para publicación; no usar fotos sin derecho. Editar textos de política sin cambiar lógica aprobada. | RN-019, RNF-02/08/10/13. |
| DP-09 | Identity, un rol principal por cuenta, registro público CUSTOMER; alta de personal por ADMIN. Propuesta técnica de sesión cookie de mismo origen, revocable y compartida entre réplicas, con protección CSRF; detalles en LLD. Recuperación segura de contraseña P1 diferida hasta canal válido; sin código ficticio de recuperación. | RN-001,002,011; RNF-01. |
| DP-10 | Mantener stack y SDD como Spec-Driven Development provisional; preparar entorno y confirmar VPS, dominio/subdominio, accesos, cuota y acepción con docente. No desplegar sin recursos y autorización. | RNF-06,11,14. Continúa pendiente de comprobación externa; no puede resolverse solo documentalmente. |

Las propuestas DP-02 a DP-09 concretan políticas para el MVP; no constituyen políticas reales confirmadas. Si se rechaza alguna, actualizar los RF y escenarios dependientes antes de implementar. DP-01 y DP-10 conservan explícitamente sus bloqueos de validación externa.

## 2. Reglas de negocio

### RN-001 — Roles y alcance de autorización (P0)

Solo existen ADMIN, RECEPTIONIST, HOUSEKEEPING y CUSTOMER como roles autenticados; anónimo no tiene rol. Aplicar matriz del archivo 03 en servidor, en cada endpoint y recurso. ADMIN administra hospedaje/contenido y puede hacer operaciones de recepción, no suplanta ejecución de limpieza. RECEPTIONIST no cambia roles/tarifas/contenido ni resuelve bloqueo crítico; limpieza solo tareas asignadas; CUSTOMER solo sus reservas/pagos/avisos. No hay superadministrador ni multiempresa. Denegar por defecto; proteger contra cambio de identificadores. **RF:** RF-001,002,004,005,035.

### RN-002 — Cuentas y sesiones (P0)

Correo normalizado único; registro anónimo crea solo CUSTOMER, contraseña segura mediante Identity. ADMIN crea trabajadores de roles permitidos y gestiona estado; proteger último ADMIN activo. La desactivación y logout invalidan acceso de sesión correspondiente; no borrar historia. Propuesta de sesión segura de mismo origen y expiración inactiva 30 min, duración absoluta 8 h, revocable en todas las réplicas; no conservar contraseña ni rol en almacenamiento público. Validar retorno interno de login. Recuperación de contraseña queda P1 diferida; no fabricar canal. **RF:** RF-001–004,006. **RNF:** RNF-01,02.

### RN-003 — Fechas, capacidad temporal y zona (P0)

Fechas locales de hospedaje en America/Lima; `[entrada,salida)` incluye la noche de entrada y excluye la fecha de salida. Entrada ≥ hoy local, salida > entrada, 1–30 noches; entrada hasta 365 días desde hoy (propuesta). Validar con reloj de servidor, no navegador; datos históricos no se someten a validación de fechas futuras al consultarlos. Hora de ingreso programado 14:00, salida prevista 12:00; se puede reservar el mismo día incluso después de las 14:00, pero ya no aplica cancelación ordinaria (se puede dejar vencer un pendiente); marcas de operaciones UTC con conversión de presentación. Fechas contiguas no se solapan. **RF:** RF-016–018,023,026,027,039.

### RN-004 — Inventario físico y publicación (P0)

Cada habitación tiene identificador y número único, tipo y capacidad positiva; cada reserva corresponde exactamente a una habitación física, no a un tipo abstracto. Cantidad de huéspedes ≤ capacidad. Portal muestra solo habitaciones activas y publicadas; personal autorizado puede reservar inventario activo no publicado. Desactivar habitación/tipo o reducir capacidad no debe invalidar reservas activas, ocupación ni tareas abiertas; no borrar histórico. La retirada de publicación impide nuevas reservas en línea pero no cancela compromisos existentes. **RF:** RF-007–010,016–018,027.

### RN-005 — Tarifas y precio congelado (P0)

Tarifa base positiva por tipo, precio festivo positivo por rango [inicio,fin) para el mismo tipo; sin solapes festivos ambiguos. Aplicar especial si la noche pertenece a su intervalo; de lo contrario base vigente. Total = suma exacta de tarifas nocturnas, PEN con dos decimales, sin impuestos/comisiones separados no definidos. Guardar desglose, total, moneda y versión de política al crear. Si precio cambió antes de registrar, devolver cotización nueva y pedir aceptación explícita; el cliente no impone importe. No modificar precio de reservas creadas por cambios posteriores. **RF:** RF-010,016–018,025–027.

### RN-006 — Exclusividad de asignaciones y concurrencia (P0)

PostgreSQL es autoridad; aplicar exclusión por habitación e intervalo `daterange` a estados PENDIENTE, CONFIRMADA y CHECK_IN (o asignación activa equivalente). Antes de insertar, resolver pendientes vencidas pertinentes en transacción. La restricción no debe depender de `now()` dinámico en predicado; liberar mediante transición persistida. El intervalo histórico se conserva, pero CANCELADA/EXPIRADA/FINALIZADA no bloquean futuras fechas. Validar mantenimiento y ocupación con serialización por habitación compartida entre módulos; dos réplicas no deben crear solapes. Usar unicidad/clave idempotente con actor/operación, misma clave y mismo contenido retorna resultado previo; misma clave con contenido distinto se rechaza. Orden de bloqueo y transacciones se detallan en LLD. **RF:** RF-016–020,022–024; **RNF:** RNF-03.

### RN-007 — Reserva pendiente y expiración (P0)

Creación válida genera código único, estado PENDIENTE y vencimiento = hora UTC del servidor + 15 min. No se reserva antes de autenticación y solicitud confirmada. La reserva se considera no vigente cuando ahora ≥ vencimiento; los reintentos no lo amplían. Proceso idempotente de expiración persistente, coordinado entre réplicas, cada ≤60 s en condiciones normales; al consultar disponibilidad considerar vencidas lógicamente, y al crear/pagar limpiar/validar en la transacción para no permitir confirmación tardía. Si no hay actividad, tarea igualmente libera asignación. No confiar en TTL de Redis. **RF:** RF-017–020,028,039.

### RN-008 — Pago de prueba y confirmación idempotente (P0)

Solo pago SIMULADO, sin tarjeta, CVV ni cuenta bancaria. Aceptación/rechazo controlados por caso de demostración; servidor obtiene importe congelado, no confía en total o estado de frontend. Pago aprobado y confirmación se registran en transacción coordinada local; validar pendiente vigente bajo bloqueo. Máximo un aprobado por reserva; intentos rechazados no confirman y permiten reintentar antes de vencimiento con nueva clave. Repetir misma clave no duplica pago; después de vencer no reactivar. Cancelación autorizada de una reserva pagada genera como máximo una reversión simulada total. La constancia es interna, no factura ni recibo de pago real. **RF:** RF-019,020,022,028,029,033.

### RN-009 — Cancelación, no-show y política (P0)

CUSTOMER dueño o ADMIN/RECEPTIONIST puede cancelar PENDIENTE o CONFIRMADA antes de la hora de ingreso programada (14:00 local), con motivo registrado para personal; cliente confirma su intención. Si pendiente ya venció, se registra EXPIRADA, no reactivar. Personal autorizado registra no-show desde día siguiente a fecha de ingreso prevista cuando nunca ingresó; transición CONFIRMADA→CANCELADA, motivo NO_SHOW, libera asignación y registra reversión simulada si procede. ADMIN puede cancelar excepcionalmente antes de check-in por incidencia crítica verificada, incluso después de hora programada, con motivo y aviso al cliente; no eliminar reservas automáticamente. CHECK_IN y FINALIZADA no se cancelan. Sin penalidad real; conservar historial y política aceptada. **RF:** RF-022,028,039.

### RN-010 — Reservas por canales y datos de huésped (P0)

WEB requiere cuenta CUSTOMER dueña; PRESENCIAL/TELEFONICO se registran por ADMIN/RECEPTIONIST para tercero y no requieren cuenta cliente, conservan actor registrador y datos mínimos (nombre de contacto, medio de contacto autorizado, cantidad de huéspedes y nombre del huésped principal si difiere). No vincular automáticamente una reserva de tercero por coincidencia de correo ni permitir registro de trabajador desde portal. La verificación física de identidad es manual; no guardar documento completo en MVP sin necesidad y autorización. Todos los canales comparten precio, disponibilidad y controles. **RF:** RF-018,021,034.

### RN-011 — Propiedad y mínimo acceso (P0)

Cliente puede consultar/pagar/cancelar solo su reserva propia bajo RN-008/009; no acceder a reserva de tercero no vinculada. Trabajador consulta/inicia/finaliza solo tarea asignada vigente; no recibe información de huéspedes o pagos. Avisos son privados del destinatario. Personal autorizado consulta datos mínimos para operaciones; el frontend no puede saltar permisos cambiando ID. Usar 403 o 404 uniforme para recursos ajenos según contrato. **RF:** RF-005,006,013,014,017,021,022,028,029,031.

### RN-012 — Check-in válido (P0)

Solo ADMIN/RECEPTIONIST, previa verificación física de identidad y llegada. Reserva CONFIRMADA para la fecha local de entrada, desde las 14:00 hasta fin del día; habitación libre, limpia, operativa y sin bloqueo vigente. Impedir doble ocupación con control transaccional por habitación y unicidad de estancia activa. Registrar fecha/hora real UTC y actor, transición a CHECK_IN y ocupación OCUPADA. Reintento idempotente no cambia marca original. Si llega otro día, personal gestiona no-show y nueva reserva; no se modifica intervalo silenciosamente. **RF:** RF-011,023.

### RN-013 — Check-out y liberación (P0)

Solo personal autorizado para estancia CHECK_IN; salida real posterior o igual a ingreso (reloj controlado). Registrar una única salida, transición a FINALIZADA, ocupación LIBRE, limpieza PENDIENTE y crear exactamente una tarea no asignada con referencia única a estancia; todo atómico mediante contratos de módulo en transacción local para MVP. Conservar intervalo y precio históricos; liberar asignación activa al finalizar, permitiendo futuras fechas libres. Salida anticipada/tardía registra hora real sin ajuste económico automático en MVP. Si estancia se prolonga, bloquear nuevos ingresos mientras siga ocupada y señalar conflictos; no extender reserva histórica ni cancelar otras silenciosamente. **RF:** RF-012,024,030.

### RN-014 — Asignación y ejecución de limpieza (P0)

La tarea nace PENDIENTE no asignada por check-out. ADMIN/RECEPTIONIST asignan/reasignan antes del inicio a HOUSEKEEPING activo; priorizar próximas llegadas, sin modificar reservas. Solo trabajador asignado cambia PENDIENTE→EN_LIMPIEZA→COMPLETADA; debe existir inicio antes de fin. No iniciar en habitación ocupada; registrar marcas y responsable, actualizar dimensión de limpieza, no habilitar si existe bloqueo crítico. No reasignar tarea en curso en MVP ni desactivar trabajador con tarea en curso sin cierre operativo previo; las pendientes deben reasignarse al desactivar trabajador. No crear otra tarea por reintento. **RF:** RF-011–013,024,030.

### RN-015 — Incidencias, mantenimiento y bloqueos (P0)

Personal registra incidencia con descripción y severidad NORMAL o CRITICA (limpieza solo tarea propia). ADMIN puede planificar mantenimiento con intervalo local [inicio,fin); rechazar si intersecta asignación activa vigente. Incidencia crítica crea bloqueo inmediato desde hoy local, sin fin conocido hasta cierre autorizado, aun si hay reserva previa: no permitir nuevas reservas que intersecten el bloqueo ni check-in, señalar compromisos existentes y notificar personal. Una reserva creada antes del bloqueo se conserva hasta decisión autorizada. Serializar nuevas reservas, bloqueo y cambios de inventario por habitación en PostgreSQL; no basta una lectura previa. Mantenimiento puede coexistir con asignación previa afectada por incidencia crítica sin eliminarla; separar restricciones de reservas y reglas de bloqueos. ADMIN cierra incidencia y bloqueo tras comprobación física; el cierre crítico tiene efecto inmediato desde su marca UTC, incluso dentro del mismo día local, y permite nuevas asignaciones si no quedan otros bloqueos y se cumplen las reglas; conservar inicio/fin reales para el historial. Mantener bloqueada si existen otros activos. El estado de operatividad actual se deriva de bloqueos vigentes (fuera de servicio si crítico, mantenimiento si planificado, operativa si ninguno), salvo desactivación de inventario. Conservar historial para reportes. **RF:** RF-008,011,014–016,023.

### RN-016 — Estados independientes y disponibilidad (P0)

Ocupación LIBRE/OCUPADA es actual, limpieza LIMPIA/PENDIENTE/EN_LIMPIEZA y operatividad OPERATIVA/MANTENIMIENTO/FUERA_DE_SERVICIO son dimensiones distintas. Una habitación limpia con bloqueo no está preparada; una libre sucia sí puede reservarse para fechas futuras. Disponibilidad para fechas usa asignaciones activas y bloqueos por intervalo, capacidad y publicación según actor. Si se busca entrada hoy y una estancia anterior sigue ocupada pasado su día/hora de salida prevista, excluir esa habitación hasta salida; si una estancia está programada para salir hoy y aún no vence, puede ofrecerse para entrada posterior a horario de limpieza esperado, pero check-in se valida en vivo; señalar riesgos al personal. No inferir disponibilidad futura de un color de tablero. **RF:** RF-008,011,013–016,023,024,032.

### RN-017 — Notificaciones internas (P0)

Generar avisos persistentes después de operaciones confirmadas (reserva confirmada, cancelada/expirada, asignación/fin de limpieza, incidencia crítica). Destinatarios: cliente dueño cuando existe, recepción/ADMIN autorizados para operación, trabajador asignado en tarea. No enviar datos personales de huéspedes a limpieza; no correo, SMS ni WhatsApp en MVP. Deduplicar por identificador de evento y destinatario; reintento seguro y entrega persistente mediante mecanismo documentado; fallo de aviso no revierte reserva confirmada, pero no pierde aviso silenciosamente. Consultar y marcar leído solo por destinatario. **RF:** RF-019,024,030,031.

### RN-018 — Reportes, ocupación e ingresos (P0)

Todos los reportes son ADMIN y usan zona local, filtros [desde,hasta) y conteos sin duplicados. Para ocupación histórica, usar noches cerradas (fecha de noche < hoy local), contar una habitación-noche ocupada si estancia efectiva cruza la medianoche que cierra esa noche local (ingreso < medianoche y salida ≥ medianoche, o aún activa); deduplicar habitación/noche. Denominador = habitación-noches activas/operativas para alojamiento en periodo según historial de alta/baja y bloqueos; una noche realmente ocupada cuenta en numerador y denominador aun si hubo incidencia durante la estancia, para no ocultar ocupación real; una noche sin ocupación con bloqueo vigente a medianoche se excluye. Conservar historial suficiente, documentar regla de corte y mostrar N/D si denominador cero. Reportar conteos y porcentaje = numerador/denominador ×100; no afirmar ocupación real del negocio con seeds. Ingresos simulados brutos = suma pagos aprobados registrados en periodo local; neto = bruto − reversiones registradas en el mismo periodo (pueden ser de reservas de otro periodo; neto puede ser negativo). Reservas = creadas en periodo, agrupadas por estado actual y canal, mostrar fecha de corte. No confundir caja simulada con ingresos bancarios ni reservas futuras con noches ocupadas. **RF:** RF-029,032–034.

### RN-019 — Contenido público e imágenes (P0)

Solo ADMIN modifica Website y publicación de habitaciones. Datos editables (portada, textos, servicios, contacto, descripción y foto) se validan y persisten; galería ampliada P1. Usar imágenes autorizadas, JPG/PNG/WebP, máximo 5 MiB, verificar contenido, nombre seguro y almacenamiento compartido persistente. No referenciar archivo inexistente ni eliminar archivo aún utilizado. No divulgar secretos, datos privados ni servicios/dirección no confirmados como reales; rotular demo. Textos de política deben coincidir con reglas ejecutables/versionadas; no cambiar cancelación ni horarios mediante texto libre; conservar política aceptada en cada reserva. Invalidar Redis tras commit y usar URLs versionadas para estáticos; no cachear respuestas privadas en CDN. **RF:** RF-009,010,036–040; **RNF:** RNF-02,08,10,13.

### RN-020 — Auditoría, datos e integridad histórica (P0)

Registrar operaciones críticas y rechazos de autorización relevantes con actor/rol (o sistema/anónimo cuando corresponda), acción, recurso, UTC, resultado y correlación; conservar historial de reservas, pagos, incidencias y cambios relevantes de inventario, tarifa, contenido y roles. No eliminar datos históricos para liberar disponibilidad, ni registrar contraseñas, cookies, tokens, datos bancarios o PII innecesaria. ADMIN consulta auditoría sin edición directa desde UI. Usar datos ficticios o autorizados/anonimizados, no publicar dumps reales ni secretos. Un caso simulado debe declararse en portal/demo e informe; no inventar entrevistas, pruebas ni beneficios. Definir retención/operación real en futura versión con responsables; el MVP conserva registros de prueba del proyecto. **RF:** RF-001,004–009,012,014,015,017,018,021–026,028,032,033,035,037–040; **RNF:** RNF-02,15.

## 3. Tablas de transición y coordinación

### 3.1. Reserva (propietario: Reservations)

| Estado origen | Evento y condición | Estado destino | Efecto persistente |
|---|---|---|---|
| Sin reserva | Crear y asignar intervalo válido, importe aceptado | PENDIENTE | Bloquea fechas, vence en 15 min |
| PENDIENTE | Pago aprobado y vigente | CONFIRMADA | Pago único y confirmación en transacción |
| PENDIENTE | ahora ≥ vencimiento | EXPIRADA | Libera asignación |
| PENDIENTE | Cancelación válida y vigente | CANCELADA | Libera asignación |
| CONFIRMADA | Cancelación válida, no-show o excepción crítica ADMIN | CANCELADA | Libera, reversión de prueba si aplica, motivo |
| CONFIRMADA | Check-in válido | CHECK_IN | Ocupación actual, marca de ingreso |
| CHECK_IN | Check-out válido | FINALIZADA | Libera, tarea única y limpieza pendiente |

Cualquier otra transición se rechaza; terminales CANCELADA/EXPIRADA/FINALIZADA no reactivan. Reintento válido retorna resultado original sin repetir efectos. No-show es motivo de CANCELADA, no nuevo estado. Separar estado de pago de reserva; el importe histórico no se altera.

### 3.2. Pago, limpieza y operatividad

| Entidad | Transición | Condición y efecto |
|---|---|---|
| Intento de pago | Iniciado → RECHAZADO / APROBADO | Solo reserva pendiente vigente; aprobado único y confirma |
| Pago aprobado | Reversión simulada vinculada (registro separado) | Una por cancelación válida; preservar aprobación original |
| Tarea | PENDIENTE → EN_LIMPIEZA → COMPLETADA | Trabajador asignado, habitación libre, marcas de tiempo |
| Limpieza | LIMPIA → PENDIENTE → EN_LIMPIEZA → LIMPIA | Check-out, inicio, fin; alta inicial definida por ADMIN |
| Ocupación | LIBRE → OCUPADA → LIBRE | Check-in/out; no se modifica desde limpieza |
| Operatividad | OPERATIVA ↔ MANTENIMIENTO / FUERA_DE_SERVICIO | Bloqueos vigentes, resolución ADMIN; críticos prevalecen |

### 3.3. Contratos y responsabilidad transaccional (entrada para HLD/LLD)

| Operación | Coordinador propuesto | Invariante / dependencia |
|---|---|---|
| Buscar/cotizar/crear | Reservations | Rooms aporta capacidad/publicación/bloqueos; Billing precio; exclusión en Reservations |
| Pago/confirmación/cancelación | Reservations con Billing por contrato | Transacción local común; exclusión de doble pago/reversión; bloqueo y vigencia |
| Expirar | Reservations | Proceso idempotente en PostgreSQL, seguro con réplicas |
| Check-in/out | Reservations con Rooms por contrato | Estado actual y tarea única en transacción; no acceso directo a entidades internas ajenas |
| Mantenimiento/incidencia | Rooms | Serializar con Reservations sobre recurso común; señalar reservas afectadas |
| Avisos/auditoría | Notifications/Reporting | Eventos persistentes o integración atómica apropiada; sin duplicados; no cambian estados de negocio |
| Contenido y fotos | Website/Rooms | Persistencia compartida, validar referencia, invalidación tras commit |

La implementación exacta del bloqueo común (por ejemplo, mecanismo transaccional PostgreSQL por habitación), orden de locks, coordinación de DbContexts y publicación de eventos se definirá en LLD. No se autoriza crear microservicios, tablas ajenas manipuladas directamente ni sistemas distribuidos innecesarios. No usar Redis como bloqueo de integridad único.

## 4. Datos y escenarios sintéticos de validación

- Habitación de ejemplo 101, capacidad 2; fechas del 10 al 12 de enero de 2027 y solicitud solapada 11–13, contigua 12–14. Reloj de prueba fijado antes de fechas. Estos números son fixtures, no inventario real.
- Tarifa de prueba S/ 100 base y S/ 150 festiva; estancia de tres noches con una festiva total S/ 350.00. No usar precios de la maqueta como información comercial real.
- Pago duplicado, pago vencido, cancelación concurrente, reintento de check-out, acceso ajeno, limpieza e incidencia crítica son escenarios obligatorios (archivo 04).
- Con dos habitaciones operativas en dos noches y una noche efectivamente ocupada: ocupación 1/4 = 25 %. Con pagos simulados S/ 200 y S/ 100 y reversión S/ 100: neto S/ 200. No son indicadores de explotación real.

## 5. Aprobación y control de cambios

Estado inicial de DP-01–DP-10 y RN-001–020: **propuestas para aprobación**. Responsable de revisión: estudiante; administrador si existe para políticas operativas; docente para SDD, alcance y modalidad del caso. Registrar fecha, decisión aprobada/rechazada, motivo e IDs afectados. No se simulan firmas. Antes de comenzar implementación de un incremento, aprobar decisiones y RF/RN afectados, y si cambia una política actualizar escenarios, HLD/LLD y modelo de datos. Las decisiones externas (caso, infraestructura, cuota, acepción SDD) siguen pendientes. La prioridad P0 no autoriza por sí misma la implementación.
