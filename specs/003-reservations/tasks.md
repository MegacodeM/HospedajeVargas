# Reservations — Tareas SDD

**Proyecto:** HV-2026 · Fase 09 · **T10: PARCIAL**, incremento backend probado con fixtures; integración operativa y aceptación integral pendientes. Las tareas posteriores siguen pendientes.

**No ejecutar en bloque.** Seleccionar una tarea global aprobada, comprobar dependencias y alcance; todas empiezan pendientes. Tareas compartidas se ejecutan una sola vez.

## T10 — Reservas pendientes, disponibilidad y expiración

- [x] Confirmar autorizaciones y dependencias; decisiones H-02, H-04 y DP-07 registradas; confirmación académica pendiente.
- [x] Implementar el incremento autorizado, incluyendo adaptación compartida de Identity expresamente autorizada y pruebas PostgreSQL.
- [ ] Integrar fuentes reales de estancias, limpieza y bloqueos de T13–T15: el adaptador de producción falla cerrado con 503; H-02/H-04 se prueban mediante fixture exclusivo de pruebas.
- [x] Ejercitar contigüidad AT-X02, cambio de tarifa/política AT-X03 y job de dos instancias sin tráfico AT-X09; 10 rondas de 2 y una de 20 solicitudes HTTPS, más consulta SQL de solapes.
- [ ] Completar aceptación integral AT-RF-016/017/018/020/021 con dependencias reales, pago de T11 cuando aplique y UI/E2E; AT-X05 depende de T15. No declarar T10 verificada integralmente.
- [x] Registrar evidencia y límites en STATUS y decisiones.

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
