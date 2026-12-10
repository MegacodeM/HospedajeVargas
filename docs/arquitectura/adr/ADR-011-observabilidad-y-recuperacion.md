# ADR-011 — Observabilidad, recuperación y evaluación

**Estado:** Propuesto para aprobación · 10/12/2026  
**Proyecto:** HV-2026 · **Trazabilidad:** RF-032–035; RN-018/020; RNF-04/05/06/07/08/10/12/13/15; H-06  
**Fuente de contexto:** [HLD](../../07-arquitectura-HLD.md) y [pendientes](../01-trazabilidad-y-pendientes.md).

## Contexto
Necesitamos pruebas comparables y evidencia, no resultados inventados.

## Alternativas
Plataforma de monitoreo completa: complejidad; logs estructurados y métricas básicas: elegido.

## Decisión propuesta
Correlación, health live/ready, métricas CPU/RAM/DB/cache/outbox, auditoría y reportes históricos. Backups diarios y pre-migración fuera de volumen, restore aislado DB+media+claves. A/B/C/D con dataset constante y carga separada de escritura; conservar criterios RNF.

## Consecuencias y riesgos
Puntos únicos de fallo y necesidad de espacio seguro; RPO/RTO y p95 son objetivos, no SLAs. Retener historia de ocupación/bloqueos y reversión por fecha.

## Verificación y evidencia futura
AT-NF-04–08/10/12/13/15, AT-RF-032–035; evidencia k6/EXPLAIN/Lighthouse. Las pruebas aún no se han ejecutado.

## Aprobación
Pendiente: estudiante; administrador/docente cuando afecte política o rúbrica. Registrar fecha, responsable, decisión y motivos. Si se reemplaza este ADR, enlazar sucesor y actualizar HLD/LLD/especificaciones, no reescribir silenciosamente el historial.
