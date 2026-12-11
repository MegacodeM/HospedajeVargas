# Website — Tareas SDD

**Proyecto:** HV-2026 · Fase 09 · 11/12/2026 · **Estado:** incremento técnico local VERIFICADO; evidencia de backend en STATUS.md.

**No ejecutar en bloque.** Seleccionar una tarea global aprobada, comprobar dependencias y alcance; todas empiezan pendientes. Tareas compartidas se ejecutan una sola vez.

## T07 — Website: política, contenido y medio

- [x] Confirmar permiso provisional G-BASE para T07, G-BD, G-POL/DP-08 y G-API/UI-H06; dependencias técnicas T05 y T04 en STATUS.md. Confirmación docente pendiente.
- [x] Aplicar solamente el alcance autorizado: Website, adaptador medio persistente, tests.
- [x] Implementar versiones inmutables, consulta pública, edición ADMIN, portada, servicios/contacto y validación raster; versiones de proyección en commit. Sin galería P1 ni política operativa inventada.
- [x] Contrastar AT-RF-036–039 en backend y AT-X12 con fallo de publicación en dos hosts; evidencia en STATUS.md.
- [ ] Completar aceptación integral, UI/E2E y consumo coherente de revisión en T08/T10.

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
