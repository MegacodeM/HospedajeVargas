# ADR-010 — CI/CD y migraciones controladas

**Estado:** Propuesto para aprobación · 10/12/2026  
**Proyecto:** HV-2026 · **Trazabilidad:** RNF-11/12/13/14; criterios 4,5,6,12,14  
**Fuente de contexto:** [HLD](../../07-arquitectura-HLD.md) y [pendientes](../01-trazabilidad-y-pendientes.md).

## Contexto
La entrega debe ser reproducible, con pruebas reales.

## Alternativas
Deploy manual sin pruebas: no cumple; CI/CD con aprobación: elegido.

## Decisión propuesta
GitHub Actions build, lint y pruebas; solo release autorizada y CI verde, imágenes por commit/digest, backup, migrador único, readiness/smoke, rollback compatible. Secretos fuera de repo.

## Consecuencias y riesgos
Runner/Docker, dominio y VPS pendientes; no prometer cero downtime. No rollback DB destructivo sin decisión.

## Verificación y evidencia futura
AT-NF-12/13/14, D11; T13. Las pruebas aún no se han ejecutado.

## Aprobación
Pendiente: estudiante; administrador/docente cuando afecte política o rúbrica. Registrar fecha, responsable, decisión y motivos. Si se reemplaza este ADR, enlazar sucesor y actualizar HLD/LLD/especificaciones, no reescribir silenciosamente el historial.
