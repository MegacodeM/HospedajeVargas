# ADR-003 — PostgreSQL como autoridad e historia

**Estado:** Propuesto para aprobación · 10/12/2026  
**Proyecto:** HV-2026 · **Trazabilidad:** RF-007–029, RF-032–035; RN-003–009, RN-012–016, RN-018, RN-020; RNF-03/07/13  
**Fuente de contexto:** [HLD](../../07-arquitectura-HLD.md) y [pendientes](../01-trazabilidad-y-pendientes.md).

## Contexto
Una habitación física y fechas contiguas deben preservarse en concurrencia.

## Alternativas
Solo comprobación de aplicación o lock Redis: carreras y fallos; DB con restricciones: elegido.

## Decisión propuesta
PostgreSQL 18, siete esquemas, EF/Npgsql, exclusión GiST para asignaciones activas con daterange [entrada,salida) y btree_gist; mantener estados terminales e historial. Unicidad de tarea, ocupación, aprobación y reversión. No predicado dinámico now(). Bloqueos operativos separados.

## Consecuencias y riesgos
Dependencia consciente de PostgreSQL y extensiones; comprobar privilegios y migraciones. No separar bases para MVP.

## Verificación y evidencia futura
AT-NF-03/07/13, AT-X01–07/09–11; T02. Las pruebas aún no se han ejecutado.

## Aprobación
Pendiente: estudiante; administrador/docente cuando afecte política o rúbrica. Registrar fecha, responsable, decisión y motivos. Si se reemplaza este ADR, enlazar sucesor y actualizar HLD/LLD/especificaciones, no reescribir silenciosamente el historial.
