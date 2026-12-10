# Reservations — Tareas SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

**No ejecutar en bloque.** Seleccionar una tarea global aprobada, comprobar dependencias y alcance; todas empiezan pendientes. Tareas compartidas se ejecutan una sola vez.

## T10 — Reservas pendientes, disponibilidad y expiración

- [ ] Confirmar G-BASE; G-BD; G-POL; G-OPS (H-02/H-04); G-API; verificar dependencias T05, T06, T07, T08, T04 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Reservations, orquestación, Jobs, contratos Rooms/Billing, pruebas PostgreSQL.
- [ ] Consultar rangos/capacidad/bloqueos y tarifa. Crear WEB o PRESENCIAL/TELEFONICO, cotización aceptada y K, lock ordenado, reloj post-lock, asignación GiST, vencimiento persistente bajo demanda y job, lectura por dueño/staff. Los bloqueos históricos y activos se leen de contratos; T15 completa mutaciones.
- [ ] Verificar AT-RF-016/017/018/020/021; AT-X02/03/09, 10 rondas 2 solicitudes y una 20; consultas SQL de invariantes. Completar AT-X05 con T15.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-016, RF-017, RF-018, RF-020, RF-021. **RF globales:** RF-016, RF-017, RF-018, RF-020, RF-021.

## T11 — Pago simulado y confirmación atómica

- [ ] Confirmar G-POL; G-BD; G-API; verificar dependencias T10, T08, T04 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Billing + Reservations + Api/Orchestration + tests.
- [ ] EP-49 único paso de aprobación: K, importe congelado, modo demo allowlist, rechazos sin prórroga, reloj post-lock inclusivo, confirmación y pago en un commit, recibo interno. Consultas privadas EP-50/51.
- [ ] Verificar AT-RF-019/028/029, AT-X01; rechazo/duplicación y carrera con vencimiento; conteos DB.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-019. **RF globales:** RF-019, RF-028, RF-029.

## T12 — Cancelación, no-show y reversión

- [ ] Confirmar G-POL; G-OPS; verificar dependencias T11 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Reservations, Billing, Rooms, audit/outbox.
- [ ] Aplicar política congelada, dueño/staff, no-show desde día posterior, excepción crítica ADMIN; K, liberar asignación, reversión simulada única si aprobada, terminales irreversibles.
- [ ] Verificar AT-RF-022, AT-X07/11; límites horarios, rol, reversión por fecha, carrera pago/cancelación.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-022. **RF globales:** RF-022.

## T13 — Estancias: check-in y check-out

- [ ] Confirmar G-POL; G-OPS; G-BD; verificar dependencias T11, T12, T06, T04 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Reservations + Rooms + Api/Orchestration.
- [ ] Ingreso solo confirmada, fecha/hora, verificación física, libre/limpia/operativa, estancia única. Salida real finaliza, libera, marca PENDIENTE, crea tarea única por stay, audit/outbox y K atómicos. No ajustar precio histórico.
- [ ] Verificar AT-RF-023/024, AT-X04/06/10; fallo inducido antes de tarea y rollback completo; prolongación bloquea nuevo ingreso.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-023, RF-024. **RF globales:** RF-023, RF-024.

## Integración y cierre
- [ ] UI y pruebas E2E aplicables T19–T24; verificar RNF de la matriz.
- [ ] Si se difiere P1, dejar explícito en STATUS.md; no mostrar botón inoperativo.
