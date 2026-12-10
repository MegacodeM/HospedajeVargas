# Billing — Tareas SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

**No ejecutar en bloque.** Seleccionar una tarea global aprobada, comprobar dependencias y alcance; todas empiezan pendientes. Tareas compartidas se ejecutan una sola vez.

## T08 — Billing: tarifas y cotización

- [ ] Confirmar G-BASE; G-BD; G-POL; G-API (UI-H06); verificar dependencias T06, T07 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Billing, Api/Orchestration, tests.
- [ ] Tarifa base/festiva por tipo con versión y solape GiST; suma decimal por noche, guarda versiones de tarifas; token protegido con alcance, vencimiento y revisión de política aprobada. No bloquear inventario con GET ni confiar en importe del cliente.
- [ ] Verificar AT-RF-025–027; decimal exacto, intervalos contiguos, cambio de precio/política, no alterar historia.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-025, RF-026, RF-027. **RF globales:** RF-025, RF-026, RF-027.

## T11 — Pago simulado y confirmación atómica

- [ ] Confirmar G-POL; G-BD; G-API; verificar dependencias T10, T08, T04 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Billing + Reservations + Api/Orchestration + tests.
- [ ] EP-49 único paso de aprobación: K, importe congelado, modo demo allowlist, rechazos sin prórroga, reloj post-lock inclusivo, confirmación y pago en un commit, recibo interno. Consultas privadas EP-50/51.
- [ ] Verificar AT-RF-019/028/029, AT-X01; rechazo/duplicación y carrera con vencimiento; conteos DB.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-028, RF-029. **RF globales:** RF-019, RF-028, RF-029.

## Integración y cierre
- [ ] UI y pruebas E2E aplicables T19–T24; verificar RNF de la matriz.
- [ ] Si se difiere P1, dejar explícito en STATUS.md; no mostrar botón inoperativo.
