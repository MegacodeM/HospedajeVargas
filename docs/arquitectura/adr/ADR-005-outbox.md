# ADR-005 — Eventos durables y auditoría

**Estado:** Propuesto para aprobación · 10/12/2026  
**Proyecto:** HV-2026 · **Trazabilidad:** RF-019, RF-024, RF-030–031, RF-035, RF-037–040; RN-017, RN-019, RN-020; RNF-06/10/15; H-05  
**Fuente de contexto:** [HLD](../../07-arquitectura-HLD.md) y [pendientes](../01-trazabilidad-y-pendientes.md).

## Contexto
Un crash tras commit no debe perder avisos; auditoría crítica debe persistir.

## Alternativas
Eventos en memoria: se pierden; broker externo: aumenta operación; outbox PostgreSQL: elegido.

## Decisión propuesta
Outbox de productor en esquema propietario en el commit de negocio; auditoría de mutación en mismo commit vía Reporting. Relay con lease persistente, reintento, ack por consumidor, deduplicación evento/destinatario, alertas; fallo de notificación no revierte negocio confirmado. Sin datos sensibles.

## Consecuencias y riesgos
Entrega al menos una vez, eventual, filas y monitoreo adicionales. No afirmar exactly-once. Rechazos en transacción separada; DB caída requiere alerta.

## Verificación y evidencia futura
AT-RF-030/035, AT-X09, AT-NF-10/15; D08; probar caída y duplicación. Las pruebas aún no se han ejecutado.

## Aprobación
Pendiente: estudiante; administrador/docente cuando afecte política o rúbrica. Registrar fecha, responsable, decisión y motivos. Si se reemplaza este ADR, enlazar sucesor y actualizar HLD/LLD/especificaciones, no reescribir silenciosamente el historial.
