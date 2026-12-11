# Billing — Tareas SDD

**Proyecto:** HV-2026 · Fase 09 · 11/12/2026 · **Estado:** incremento técnico local T08 verificado; detalles y límites en STATUS.md.

**No ejecutar en bloque.** Seleccionar una tarea global aprobada, comprobar dependencias y alcance; todas empiezan pendientes. Tareas compartidas se ejecutan una sola vez.

## T08 — Billing: tarifas y cotización

- [x] Confirmar G-BASE para T08, G-BD, G-POL DP-02–06 y G-API/UI-H06; dependencias T06 y T07 verificadas.
- [x] Implementar Billing, composición y pruebas; política académica preparada solo para entorno local.
- [x] Tarifas versionadas con GiST, cotización decimal y token protegido con revisión textual; sin bloquear inventario.
- [x] Contrastar AT-RF-025–027 en backend, incluidos decimal, contigüidad y cambio de precio/política; evidencia en STATUS.md.
- [ ] Comprobar precio y política históricos en reservas reales en T10, disponibilidad real, UI/E2E y aceptación integral.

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
