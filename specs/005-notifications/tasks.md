# Notifications — Tareas SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

**No ejecutar en bloque.** Seleccionar una tarea global aprobada, comprobar dependencias y alcance; todas empiezan pendientes. Tareas compartidas se ejecutan una sola vez.

## T17 — Notifications: consumo y bandeja

- [ ] Confirmar G-BASE; G-BD; G-UI; verificar dependencias T04, T11, T12, T13, T14, T15 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Notifications, relay del host, productores, tests.
- [ ] Implementar destinos de eventos acordados, dedupe eventId/recipientId y consumed_events transaccional, lectura propia/marcar leída. Verificar todos los productores reales.
- [ ] Verificar AT-RF-030/031, redelivery después de commit antes ACK, fallo/reinicio, visibilidad por destinatario, no PII.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-030, RF-031. **RF globales:** RF-030, RF-031.

## Integración y cierre
- [ ] UI y pruebas E2E aplicables T19–T24; verificar RNF de la matriz.
- [ ] Si se difiere P1, dejar explícito en STATUS.md; no mostrar botón inoperativo.
