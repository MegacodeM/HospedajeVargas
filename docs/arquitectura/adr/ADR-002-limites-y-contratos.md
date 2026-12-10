# ADR-002 — Límites modulares, composición y contratos

**Estado:** Propuesto para aprobación · 10/12/2026  
**Proyecto:** HV-2026 · **Trazabilidad:** RF-001–040; RNF-11; RN-001, RN-006, RN-013, RN-020  
**Fuente de contexto:** [HLD](../../07-arquitectura-HLD.md) y [pendientes](../01-trazabilidad-y-pendientes.md).

## Contexto
El código necesita colaboración sin dependencias circulares ni manipulación ajena.

## Alternativas
Referencias directas a entidades: acoplamiento; RPC interno: complejidad sin beneficio; contratos y orquestador: elegido.

## Decisión propuesta
Capas lógicas Domain/Application/Infrastructure/Presentation por módulo; contratos públicos, BuildingBlocks mínimos y host composición. El coordinador lógico (Reservations, Rooms, Identity, Reporting) delega orquestación transversal al host mediante puertos; no invocaciones recursivas entre módulos. Dependencias de proyectos acíclicas.

## Consecuencias y riesgos
Más contratos, pero una sola unidad desplegable y propiedad de escritura clara. Detalle de proyectos y firmas en LLD.

## Verificación y evidencia futura
AT-NF-11; NetArchTest y grafo de dependencias, OpenAPI, D03/D05. Las pruebas aún no se han ejecutado.

## Aprobación
Pendiente: estudiante; administrador/docente cuando afecte política o rúbrica. Registrar fecha, responsable, decisión y motivos. Si se reemplaza este ADR, enlazar sucesor y actualizar HLD/LLD/especificaciones, no reescribir silenciosamente el historial.
