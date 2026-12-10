# ADR-001 — Monolito modular y unidad desplegable

**Estado:** Propuesto para aprobación · 10/12/2026  
**Proyecto:** HV-2026 · **Trazabilidad:** OE05, OE06; RNF-03, RNF-06, RNF-11; RST-03  
**Fuente de contexto:** [HLD](../../07-arquitectura-HLD.md) y [pendientes](../01-trazabilidad-y-pendientes.md).

## Contexto
Un hospedaje, 7 módulos y plazo de cinco días; los flujos cruzan varios propietarios.

## Alternativas
Monolito sin límites: rápido pero acopla; microservicios: escalado independiente pero añade red y consistencia distribuida.

## Decisión propuesta
Una API ASP.NET Core con siete módulos internos y una SPA React; dos instancias de la misma API para medir escala. Sin multitenancy, broker o microservicios.

## Consecuencias y riesgos
Transacción local y operación sencilla; escalado de unidad completa y fallos compartidos. Un VPS no es alta disponibilidad.

## Verificación y evidencia futura
AT-NF-03/06/11; diagrama D01–D04 y pruebas de referencias. Las pruebas aún no se han ejecutado.

## Aprobación
Pendiente: estudiante; administrador/docente cuando afecte política o rúbrica. Registrar fecha, responsable, decisión y motivos. Si se reemplaza este ADR, enlazar sucesor y actualizar HLD/LLD/especificaciones, no reescribir silenciosamente el historial.
