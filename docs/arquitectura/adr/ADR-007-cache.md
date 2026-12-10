# ADR-007 — Redis cache-aside versionada y CDN restringida

**Estado:** Propuesto para aprobación · 10/12/2026  
**Proyecto:** HV-2026 · **Trazabilidad:** RF-009/010/016/027/036–040; RN-006/019; RNF-08/10; AT-X08  
**Fuente de contexto:** [HLD](../../07-arquitectura-HLD.md) y [pendientes](../01-trazabilidad-y-pendientes.md).

## Contexto
Lecturas públicas repetitivas y cambios concurrentes, sin usar cache como autoridad.

## Alternativas
Cache de disponibilidad o sesión: riesgo; DEL sin versión: ventana de carrera; cache pública versionada: elegida.

## Decisión propuesta
Cache-aside de contenido 10 min, servicios 15, catálogo 5 y galería 15 P1. Versión PostgreSQL transaccional, claves versionadas, lectura de snapshot coherente e invalidación post-commit con outbox. Bypass ante fallo Redis. CDN solo estáticos versionados; API y privado no cacheados.

## Consecuencias y riesgos
Consulta ligera a DB; TTL elimina claves antiguas. Medir si compensa. No cachear precio acordado, disponibilidad ni reportes P0.

## Verificación y evidencia futura
AT-NF-10/08, AT-X08/12, D10; T07/08. Las pruebas aún no se han ejecutado.

## Aprobación
Pendiente: estudiante; administrador/docente cuando afecte política o rúbrica. Registrar fecha, responsable, decisión y motivos. Si se reemplaza este ADR, enlazar sucesor y actualizar HLD/LLD/especificaciones, no reescribir silenciosamente el historial.
