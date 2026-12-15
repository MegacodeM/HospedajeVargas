BEGIN TRANSACTION READ ONLY;
SELECT json_build_object(
  'tarea', t.status, 'ocupacion', r.occupancy, 'limpieza', r.cleaning,
  'reserva', v.status, 'estancia_cerrada', s.checked_out_at IS NOT NULL,
  'tareas_por_estancia', (SELECT count(*) FROM rooms.cleaning_tasks x WHERE x.stay_id=s.id),
  'relaciones_coherentes', s.room_id=r.id AND v.room_id=r.id,
  'asignada', t.assigned_to IS NOT NULL,
  'responsable_elegible', EXISTS (SELECT FROM identity.users u JOIN identity.user_roles ur ON ur.user_id=u.id
     JOIN identity.roles rl ON rl.id=ur.role_id WHERE u.id=t.assigned_to AND u.active AND rl.name='HOUSEKEEPING'),
  'responsable_esperado', t.assigned_to=:'worker'::uuid,
  'inicio_utc', t.started_at, 'fin_utc', t.completed_at,
  'orden_temporal', t.completed_at>=t.started_at,
  'historial', (SELECT json_agg(h.action ORDER BY h.sequence) FROM rooms.cleaning_task_history h WHERE h.task_id=t.id),
  'avisos_asignacion', (SELECT count(*) FROM notifications.notifications n WHERE n.resource_id=t.id AND n.kind='CLEANING_ASSIGNED'),
  'aviso_propio_leido', EXISTS (SELECT FROM notifications.notifications n WHERE n.resource_id=t.id AND n.recipient_id=t.assigned_to AND n.kind='CLEANING_ASSIGNED' AND n.read_at IS NOT NULL),
  'avisos_fin_propios', (SELECT count(*) FROM notifications.notifications n WHERE n.resource_id=t.id AND n.kind='CLEANING_COMPLETED' AND n.recipient_id=t.assigned_to),
  'avisos_duplicados', (SELECT count(*) FROM (SELECT event_id,recipient_id FROM notifications.notifications WHERE resource_id=t.id GROUP BY event_id,recipient_id HAVING count(*)>1) dup),
  'eventos_fin', (SELECT count(*) FROM rooms.outbox_events WHERE resource_id=t.id AND type='CleaningCompleted'),
  'incidencias_criticas_abiertas', (SELECT count(*) FROM rooms.incidents i WHERE i.task_id=t.id AND i.severity='CRITICA' AND i.status='ABIERTA'),
  'bloqueos_criticos_vigentes', (SELECT count(*) FROM rooms.operational_blocks b WHERE b.room_id=r.id AND b.kind='CRITICO' AND b.closed_at IS NULL),
  'asignacion_reserva_original_activa', EXISTS (SELECT FROM reservations.room_allocations a WHERE a.reservation_id=v.id AND a.active),
  'compromisos_futuros', (SELECT count(*) FROM reservations.room_allocations a JOIN reservations.reservations f ON f.id=a.reservation_id WHERE a.room_id=r.id AND a.active AND f.status='CONFIRMADA' AND lower(a.period)>(clock_timestamp() AT TIME ZONE 'America/Lima')::date),
  'auditoria_tarea', (SELECT json_agg(json_build_object('accion',a.action,'rol',a.role) ORDER BY a.at) FROM reporting.audit_entries a WHERE a.resource_id=t.id AND a.action IN ('CLEANING_ASSIGN','CLEANING_START','CLEANING_COMPLETE') AND a.outcome='SUCCESS')
)
FROM rooms.cleaning_tasks t JOIN rooms.rooms r ON r.id=t.room_id
JOIN reservations.stays s ON s.id=t.stay_id JOIN reservations.reservations v ON v.id=s.reservation_id
WHERE t.id=:'task'::uuid AND v.id=:'reservation'::uuid;
COMMIT;
