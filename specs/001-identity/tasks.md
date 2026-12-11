# Identity — Tareas SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

**No ejecutar en bloque.** Seleccionar una tarea global aprobada, comprobar dependencias y alcance; todas empiezan pendientes. Tareas compartidas se ejecutan una sola vez.

## T05 — Identity P0

- [x] Confirmar permiso local provisional G-BASE; G-BD y G-POL (DP-09); verificar dependencias T02, T03 en STATUS.md. La confirmación académica sigue pendiente.
- [ ] Aplicar solamente el alcance autorizado: Identity, Api/Security, frontend aún no conectado, pruebas.
- [ ] Identity con registro CUSTOMER, login/logout, CSRF incluso login/registro, cookie revocable DB, hash, bloqueo, última cuenta ADMIN, rol único y permisos por recurso. Validar desactivación con dependencia de tareas (contrato y fixture; integración real T14); bootstrap admin desde secreto.
- [ ] Verificar AT-RF-001–005, AT-NF-01/02; roles/propiedad, CSRF, sesión cruzada, último ADMIN y trabajador con tarea.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**Incremento técnico local aceptado:** EP-01–07 y bootstrap ejercitados en backend HTTPS; Presentation y Application separados de persistencia, con prueba arquitectónica; la contención de guardia se provoca y observa en PostgreSQL. La consulta real de tareas y cierre de RF-004 quedan para T14; mientras tanto desactivación/cambio de rol de trabajador devuelve 503 si no puede comprobarse. Propiedad de recursos RF-005, E2E y aceptación académica siguen pendientes. Consultar STATUS.md; no marcar RF-004/005 ni aceptación integral como verificadas.

**Actualización T14:** la consulta de tareas de limpieza usa Rooms bajo transacción compartida; se probaron rechazo con tareas abiertas, desactivación tras cerrarlas y carrera entre asignación y desactivación. RF-004/005 integrales, E2E y aceptación docente siguen pendientes; los resultados y límites se registran en STATUS.md.

**RF de este módulo:** RF-001, RF-002, RF-003, RF-004, RF-005. **RF globales:** RF-001, RF-002, RF-003, RF-004, RF-005.

## T31 — Perfil cliente P1

- [ ] Confirmar Aprobación adicional P1; P0 primero; verificar dependencias T24 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Identity y frontend cliente, tests.
- [ ] Perfil propio autorizado, validación/versión según contrato, sin cambio de rol; no recuperación de contraseña sin requisito nuevo.
- [ ] Verificar AT-RF-006; prueba dueño/ajeno, no PII.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-006. **RF globales:** RF-006.

## Integración y cierre
- [ ] UI y pruebas E2E aplicables T19–T24; verificar RNF de la matriz.
- [ ] Si se difiere P1, dejar explícito en STATUS.md; no mostrar botón inoperativo.
