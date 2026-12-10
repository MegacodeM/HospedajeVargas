# BD-04 — Índices, consultas, históricos y escalabilidad

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 07** · **Estado:** propuesta documental para aprobación. No hay migraciones ejecutadas, base creada ni resultados de pruebas.

## 1. Índices de integridad y de acceso
Los PK/UNIQUE ya crean índices; las dos exclusiones GiST de BD-03 crean sus propios índices, no duplicarlos. PostgreSQL no crea automáticamente índices en columnas referentes de FK; agregar según consultas y mantenimiento de integridad, evitando duplicar prefijos ya cubiertos. El baseline A conserva TODOS los índices de integridad. B añade índices de rendimiento propuestos tras medir, C activa Redis para catálogo/contenido, D usa dos réplicas con C. No eliminar constraints para ganar tiempos.

| ID | Tabla y columnas / predicado | Método / clase | Consulta o efecto |
|---|---|---|---|
| IDX-01 | reservations.room_allocations (room_id,period) WHERE active | GiST / integridad EXCLUDE | solapes misma habitación |
| IDX-02 | billing.festive_rates (type_id,period) WHERE active | GiST / integridad EXCLUDE | tarifa por noche |
| IDX-03 | reservations.stays (room_id) WHERE check_out_at IS NULL | B-tree único / integridad | estancia abierta |
| IDX-04 | billing.payment_attempts (reservation_id) WHERE status='APROBADO' | B-tree único / integridad | pago único |
| IDX-05 | billing.base_rates (type_id) WHERE retired_at IS NULL | B-tree único / integridad | tarifa vigente |
| IDX-06 | rooms.room_photos (room_id) WHERE retired_at IS NULL | B-tree único / integridad | foto vigente |
| IDX-07 | rooms.cleaning_tasks (room_id) WHERE status IN ('PENDIENTE','EN_LIMPIEZA') | B-tree único / integridad propuesta | tarea abierta única |
| IDX-08 | identity.sessions (user_id,revoked_at) | B-tree / adicional | revocar todas, sesiones |
| IDX-09 | identity.user_roles (role_id,user_id) | B-tree / adicional | último ADMIN, elegibilidad |
| IDX-10 | rooms.rooms (type_id,capacity,id) WHERE active AND published | B-tree / adicional | catálogo/búsqueda pública |
| IDX-11 | rooms.rooms (type_id,capacity,id) WHERE active | B-tree / adicional | disponibilidad recepción |
| IDX-12 | rooms.room_blocks (room_id,start_date,end_date) WHERE closed_at IS NULL | B-tree / adicional | bloqueo activo y planificación |
| IDX-13 | rooms.room_blocks (room_id,opened_at,closed_at) | B-tree / adicional | hechos temporales y bloqueos históricos |
| IDX-14 | rooms.inventory_history (room_id,effective_at DESC,sequence DESC) | B-tree / adicional | última alta/baja al corte |
| IDX-15 | reservations.reservations (owner_id,created_at DESC,id DESC) | B-tree / adicional | listado propio estable |
| IDX-16 | reservations.reservations (created_at DESC,id DESC) | B-tree / adicional | agenda/administración y reporte por creación |
| IDX-17 | reservations.reservations (expires_at,id) WHERE status='PENDIENTE' | B-tree / adicional | candidatos ExpiryJob |
| IDX-18 | reservations.reservations (room_id,created_at) | B-tree / adicional | compromisos/historial cuarto |
| IDX-19 | reservations.stays (room_id,check_in_at,check_out_at) | B-tree / adicional | ocupación histórica por cuarto |
| IDX-20 | rooms.cleaning_tasks (assignee_id,status,created_at,id) | B-tree / adicional | tareas propias |
| IDX-21 | rooms.cleaning_tasks (status,created_at,id) | B-tree / adicional | bandeja recepción |
| IDX-22 | rooms.room_incidents (room_id,resolved_at,opened_at DESC) | B-tree / adicional | incidencias pendientes |
| IDX-23 | billing.payment_attempts (recorded_at,reservation_id) WHERE status='APROBADO' | B-tree / adicional | caja simulada bruta |
| IDX-24 | billing.payment_reversals (recorded_at,reservation_id) | B-tree / adicional | caja revertida |
| IDX-25 | notifications.notifications (recipient_id,created_at DESC,id DESC) | B-tree / adicional | lista propia |
| IDX-26 | notifications.notifications (recipient_id,created_at DESC) WHERE read_at IS NULL | B-tree / adicional | no leídas |
| IDX-27 | reporting.audit_entries (at DESC,id DESC) | B-tree / adicional | auditoría por periodo |
| IDX-28 | reporting.audit_entries (actor_id,at DESC) | B-tree / adicional | filtro actor |
| IDX-29 | cada productor.outbox_deliveries (next_attempt_at,event_id,consumer) WHERE state='PENDING' | B-tree / adicional | claim listo |
| IDX-30 | cada productor.outbox_deliveries (lease_until,event_id,consumer) WHERE state='LEASED' | B-tree / adicional | recuperar lease |
| IDX-31 | website.gallery_items (position,id) WHERE published | B-tree / adicional P1 | galería |

Todos son candidatos, no afirmaciones de mejora. Índices de FK restantes: revisar con catálogo de columnas y prefijos del diccionario; p.ej. contactos/price_nights ya comienzan por reservation_id; FK de auditoría actor cubierta IDX-28. Confirmar `EXPLAIN` con cardinalidades reales, estadísticas actualizadas (ANALYZE después de carga), costos de inserción y tamaño. Mantener autovacuum activo y observar bloat, locks y queries lentas. No indexar PII innecesaria, ni usar GIN en JSON técnico sin necesidad. No particionar ni añadir réplica de lectura en MVP; particionar allocations podría romper unicidad global, exigir ADR y prueba si se considera en futuro.

## 2. Consultas críticas y contratos de lectura
Las expresiones son diseño para implementación posterior, con parámetros, no consultas ejecutadas. El host reúne hechos de sus módulos con snapshot REPEATABLE READ solo lectura. No repositorio cruza escrituras de otro schema; las consultas SQL de cada dueño aportan datos por lote para componer resultado, no N+1. No se requiere una vista materializada que duplique el negocio.

**Q1 disponibilidad (RF-016/027):** validar intervalo y huéspedes; Rooms devuelve cuartos elegibles, bloques y estado real; Reservations obtiene ids conflictivos en lote; Billing cotiza noches de candidatos, Website política actual. Consulta ilustrativa del módulo Reservations (se ejecutaría sobre IDs elegibles del contrato, no sobre entidades ajenas):
```sql
SELECT DISTINCT a.room_id
FROM reservations.room_allocations a
JOIN reservations.reservations r ON r.id=a.reservation_id
WHERE a.active AND a.room_id = ANY(@eligible_room_ids)
  AND a.period && daterange(@arrival,@departure,'[)')
  AND NOT (r.status='PENDIENTE' AND r.expires_at <= @as_of);
```
La lógica de snapshot no libera físicamente; POST expira y serializa. Excluir no activos/publicados según actor, capacidad y bloqueos en el contrato Rooms, aplicar H-02 aprobado, tratar estancia prolongada; orden estable y paginación sobre resultado filtrado, no cortar candidatos antes de comprobar disponibilidad. Usar fecha local para noches, UTC para vigencia. Precio por `generate_series(arrival, departure-1, 1 día)` o cálculo en memoria sobre tarifas por lote, sin query por noche. Cotización token protegido no se persiste, 5 min propuesta. Nunca usar Redis como fuente de disponibilidad.

**Q2 reservas propias por usuario/fecha (RF-021):** aplicar propietario autenticado antes de paginar/contar, query con `(owner_id,created_at,id)` y orden estable; staff autorizado sin filtro de propietario si corresponde. `WHERE owner_id=@actor_id AND created_at>=@from_utc AND created_at<@to_utc ORDER BY created_at DESC,id DESC LIMIT @page_size OFFSET @offset`. No consultar ajenos para retornar detalle, ni poner correo en URL. Desglose y pago se cargan por ids autorizados en lote. Comparar IDX-15/16 y paginación actual 20/50; keyset futuro si offsets altos.

**Q3 reportes periodo (RF-032–034):** `InventoryFacts` (altas/bajas y bloques), `StayFacts` (intervalos efectivos), `CashFacts` (aprobados/reversiones) y `ReservationFacts` (creadas/estado/canal) se extraen por lotes y comparten corte. Aprobados/reversiones se agregan separadamente por recorded_at en límites UTC convertidos desde fechas locales; no JOIN directo intentos x noches x reversiones. Para ocupación, generar conjunto de noches cerradas y agrupar por (room_id,night_date), evaluar hechos temporales; no asumir fecha prevista como efectiva. EXPLAIN de la consulta de hechos de ocupación y/o caja más costosa, declarar cuál y mantenerla igual entre A y B; reportar planes por cada consulta seleccionada, y agregar tiempos extremo a extremo del reporte.

## 3. Historial y semántica temporal
RN-018: el reporte de ocupación usa noches cerradas `d < hoy local`. Sea `m = (d+1 a las 00:00 America/Lima)` convertido UTC. Una habitación-noche está ocupada si algún stay con check_in_at < m y (check_out_at IS NULL o check_out_at >= m). Deduplicar. Inventario activo a m se obtiene de última fila inventory_history con effective_at<=m, desempate por sequence, sin inferir pasado del flag actual; si no hay alta previa, no pertenece. Para habitación no ocupada, excluir bloque vigente según regla de corte; para ocupada sumar a numerador y denominador aun si bloqueada. Porcentaje 100*ocupadas/elegibles, null/N/D si denominador cero. Filtro [desde,hasta) máximo 366 días propuesto, asOf explícito; no usar noches futuras. Si la fecha de corte cambia durante reporte, el snapshot conserva consistencia. Contabilizar estancia real aunque salga antes/tarde; salida a exactamente m cuenta (RN-018). No inferir ocupación de un pago ni de reserva confirmada.

**H-04 precisión pendiente:** para bloque crítico, efectivo desde opened_at inclusive hasta closed_at exclusivo; abierto sin fin conocido bloquea todo futuro intersectante, cerrado libera inmediatamente nuevas asignaciones sin borrar historial. Para planificado hay rango de noches [start_date,end_date), marca de creación real, cierre anticipado opcional. Propuesta para aprobación: para reporte de noche d, evaluar `d ∈ [start_date,end_date)`, que bloque ya estaba registrado al corte (opened_at <= m), y no cerrado antes o exactamente en m (`closed_at IS NULL OR closed_at > m`); el rango por noche evita perder la última noche planificada al evaluar medianoche final. Para operatividad viva, comparar fecha local y cierre real, más crítico vigente; para disponibilidad futura usar intersección de noches y bloqueo no cerrado. Si administración desea cierre con otro efecto, aprobar semántica y ejemplos antes de codificar. Es una precisión de RN-015/018 y LLD, no aprobación implícita. Historial mantiene rangos previstos y marcas reales, nunca retrofechar. Una crítica coexistente con reserva previa se señala, no se elimina. Si bloque planificado se crea tarde para fecha ya transcurrida no puede modificar histórico previo; validar entrada y registrar creación. Si hay varios bloqueos, basta uno vigente para excluir.

Ingresos simulados por fecha de caja: bruto = sum(APROBADO) en [fromUtc,toUtc); reversión = sum(reversal) por su propia fecha; neto = bruto - reversión, puede negativo. Reserva reportada por created_at en el periodo y estado actual al snapshot; no es reconstrucción del estado en el último día histórico del periodo. Preservar snapshots y auditoría para futura consulta, no redefinir RN-018. No afirmar recaudación real. 

## 4. Plan de escalabilidad (RNF-04/05/06/07/10)
- Presupuesto de conexiones: ejemplo inicial `max_connections=100`, reservar 20 para administración, migración y contingencia; pool máximo 20 por réplica (2*20=40) con un único data source Npgsql compartido por réplica, deja holgura 40 dentro de 80 de aplicación. Si hay más pools por réplica, dividir presupuesto, contar workers y migrador; configurar MaxPoolSize explícito, medir pg_stat_activity y espera de pool, no elevar ciegamente. Valores propuestos, ajustar a memoria del VPS real. Usar conexión común en UoW y liberar al finalizar. No instalar PgBouncer sin evidencia de necesidad.
- Dataset HLD/RNF: 25 habitaciones, 5 tipos, 4 cuentas de personal como mínimo, 10 clientes, 20 000 reservas históricas consistentes y relaciones asociadas; verificar cardinalidades. Comparación A/B/C/D con mismos datos, fechas, recursos, mezcla, versiones y parámetros. A conserva restricciones; B índices adicionales; C caché; D dos réplicas. Medir DB y HTTP, separar efecto cache de búsqueda directa. 3 consultas Q1/Q2/Q3 con `EXPLAIN (ANALYZE, BUFFERS)`, 5 ejecuciones medidas tras calentamiento por configuración, mediana de tiempo y buffers, filas estimadas/reales, plan, tamaño; `ANALYZE` real en entorno autorizado solo pruebas. Objetivo RNF-07: al menos una mejora mediana de tiempo o buffers sin regresión >20% en otras; si no, documentar incumplimiento y decidir índices.
- Smoke 1 VU; escenario k6 15 min: 0→10→25→50→100 (4 tramos 2 min), meseta 4 min, descenso 3 min; 70% búsqueda/cotización, 20% público, 10% reservas propias; pausas 1–3s. p95 búsqueda <2s, errores inesperados <1% objetivo, p50/p99/RPS CPU/RAM/conexiones/hit-miss. Carga de escritura/concurrencia separada. Registrar métricas reales, no simular mejora por dos réplicas. No load test contra terceros ni infraestructura no autorizada.
- Monitoreo: salud DB/esquema, Redis degradado, latencia/timeout lock, pool, conexiones y slow queries sanitizadas, edad de outbox y pendientes vencidas, intentos/errores, disco y backups. Logs no PII. Evidencias en docs/evidencias durante ejecución futura.
