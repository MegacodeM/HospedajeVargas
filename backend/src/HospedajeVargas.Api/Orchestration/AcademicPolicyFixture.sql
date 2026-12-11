-- Uso explícito exclusivo en la base académica local hv_academic_local; no se ejecuta en migraciones.
BEGIN;
DO $$
DECLARE
  revision_id bigint;
  projection bigint;
  event_id uuid := gen_random_uuid();
  correlation uuid := gen_random_uuid();
  resource uuid;
BEGIN
  IF current_database() <> 'hv_academic_local' THEN RAISE EXCEPTION 'Solo permitido en hv_academic_local'; END IF;
  PERFORM version FROM website.projection_versions WHERE name='website' FOR UPDATE;
  IF NOT FOUND THEN RAISE EXCEPTION 'Proyección website ausente'; END IF;
  IF EXISTS (SELECT FROM website.policies WHERE active OR version='academic-dp02-06-v1') THEN
    RAISE EXCEPTION 'Existe una política activa o esta versión ya fue creada';
  END IF;
  SELECT id INTO STRICT resource FROM website.site_settings;
  SELECT COALESCE(max(revision),0)+1 INTO revision_id FROM website.policy_texts;
  INSERT INTO website.policies(version,check_in_from,check_out_by,hold_minutes,cancellation_rule,active)
  VALUES('academic-dp02-06-v1',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true);
  INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text)
  VALUES('academic-dp02-06-v1',revision_id,'Gracias por elegir nuestro hospedaje.',
  'Caso académico simulado. Ingreso desde las 14:00 hasta las 23:59; salida prevista a las 12:00, hora de Lima. Estancia de 1 a 30 noches; llegadas hasta 365 días y no en fechas pasadas. Reserva pendiente por 15 minutos sin prórroga. Cancelación ordinaria antes del ingreso programado, con reversión simulada total si existió pago; no se cancelan estancias iniciadas. Salidas anticipadas o tardías sin recargo ni devolución.');
  UPDATE website.projection_versions SET version=version+1 WHERE name='website' RETURNING version INTO projection;
  INSERT INTO reporting.audit_entries(id,actor_id,role,action,resource_id,at,outcome,correlation_id)
  VALUES(gen_random_uuid(),NULL,'SYSTEM','RESOURCE_CHANGED',resource,clock_timestamp(),'SUCCESS',correlation::text);
  INSERT INTO website.outbox_events(id,type,schema_version,occurred_at,resource_id,correlation_id,payload,recipient_ids)
  VALUES(event_id,'PublicProjectionChanged',1,clock_timestamp(),resource,correlation::text,
    jsonb_build_object('RoomId',NULL,'AssigneeId',NULL,'Projection',1,'ProjectionVersion',projection),ARRAY[]::uuid[]);
  INSERT INTO website.outbox_deliveries(event_id,consumer,state,attempts,next_attempt_at)
  VALUES(event_id,'CacheInvalidation','PENDING',0,clock_timestamp());
END $$;
COMMIT;
