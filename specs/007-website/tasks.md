# Website — Tareas SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

**No ejecutar en bloque.** Seleccionar una tarea global aprobada, comprobar dependencias y alcance; todas empiezan pendientes. Tareas compartidas se ejecutan una sola vez.

## T07 — Website: política, contenido y medio

- [ ] Confirmar G-BASE; G-BD; G-POL; G-API (UI-H06); verificar dependencias T05, T04 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Website, adaptador medio persistente, tests.
- [ ] Crear versiones inmutables de política ejecutable aprobada y texto, lectura pública, edición ADMIN, portada, servicios/contacto; validar raster y versionar nombres; cache/version en commit. No galería P1. Cotización debe consumir versión/revisión coherente.
- [ ] Verificar AT-RF-036–039, AT-X12; público/privado, CSRF, tamaño/formato, falla de publicación; contrato política.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-036, RF-037, RF-038, RF-039. **RF globales:** RF-036, RF-037, RF-038, RF-039.

## T32 — Galería ampliada P1

- [ ] Confirmar Aprobación adicional P1; P0 primero; verificar dependencias T24, T25 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Website + UI galería, tests.
- [ ] Administrar galería publicada con medio seguro, versión, caché TTL 900s, orden y visibilidad según EP-66/67.
- [ ] Verificar AT-RF-040, invalidación, falla de media; P1 no bloquea P0.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-040. **RF globales:** RF-040.

## Integración y cierre
- [ ] UI y pruebas E2E aplicables T19–T24; verificar RNF de la matriz.
- [ ] Si se difiere P1, dejar explícito en STATUS.md; no mostrar botón inoperativo.
