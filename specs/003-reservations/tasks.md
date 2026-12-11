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

- [x] Autorización T11/G-BASE y reutilización de G-POL, G-BD y G-API; dependencias T10, T08 y T04 comprobadas con límites en STATUS.
- [x] EP-49–51: pago simulado, rechazo sin prórroga, idempotencia, confirmación y constancia privada; reloj post-lock y una transacción compartida.
- [x] Evidencia backend AT-RF-019/028/029 y AT-X01, incluidas solicitudes concurrentes, espera de lock, expiración en segundo host y consultas SQL de invariantes.
- [ ] Aceptación integral y E2E posteriores; integraciones reales T13–T15 permanecen pendientes y T10 sigue PARCIAL.

**RF de este módulo:** RF-019. **RF globales:** RF-019, RF-028, RF-029.

## T12 — Cancelación, no-show y reversión

- [x] Confirmar G-POL/G-OPS y dependencia técnica T11; aprobaciones limitadas al caso académico.
- [x] EP-37–39, política congelada, dueño/personal, no-show y excepción ADMIN mediante contrato; idempotencia, liberación y reversión en UoW.
- [x] Ejercitar backend AT-RF-022, AT-X07/11, límites locales, rechazo por rol, reversión e interacción pago/cancelación, contención y rollback con PostgreSQL.
- [ ] Integrar comprobación real de incidencia T15 y estancias T13; completar UI/E2E y aceptación académica. Excepción falla con 503 en host normal hasta T15.

**RF de este módulo:** RF-022. **RF globales:** RF-022.

## T13 — Estancias: check-in y check-out

- [x] Confirmar G-POL; G-OPS; G-BD; verificar dependencias T11, T12, T06, T04 en STATUS.md.
- [x] Aplicar solamente el alcance autorizado: Reservations + Rooms + Api/Orchestration.
- [x] Ingreso solo confirmada, fecha/hora, verificación física, libre/limpia/operativa, estancia única. Salida real finaliza, libera, marca PENDIENTE, crea tarea única por stay, audit/outbox y K atómicos. No ajustar precio histórico. Operatividad real pendiente T15; el host falla cerrado con 503.
- [ ] Verificar AT-RF-023/024, AT-X04/06/10; fallo inducido antes de tarea y rollback completo; prolongación bloquea nuevo ingreso.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

Incremento backend PARCIAL: pruebas HTTPS/PostgreSQL con reloj y bloqueos de prueba; migraciones desde vacío y T12, rollback antes de crear tarea, concurrencia, SQL de unicidad, salida anticipada/tardía y precio congelado. Integraciones reales verificadas de T06 (tarea), T10 (estancia prolongada) y T12 (rechazo de cancelación de estancia activa). Ver límites y comandos en STATUS.md; siguen pendientes contraste integral, T14, T15 y UI/E2E.

**RF de este módulo:** RF-023, RF-024. **RF globales:** RF-023, RF-024.

## Integración y cierre
- [ ] UI y pruebas E2E aplicables T19–T24; verificar RNF de la matriz.
- [ ] Si se difiere P1, dejar explícito en STATUS.md; no mostrar botón inoperativo.
