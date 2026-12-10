# Rooms — Tareas SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

**No ejecutar en bloque.** Seleccionar una tarea global aprobada, comprobar dependencias y alcance; todas empiezan pendientes. Tareas compartidas se ejecutan una sola vez.

## T06 — Tipos y habitaciones

- [ ] Confirmar G-BASE; G-BD; G-POL; G-OPS (H-01); verificar dependencias T05, T04 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Rooms, contratos, migrations Rooms, tests.
- [ ] Inventario físico, tipo/capacidad, números únicos, edición versionada, alta según decisión H-01, desactivación con comprobaciones de compromisos/estancias/tareas. Preparar historia, contrato de bloqueo y esquema mínimo de tareas/estancias para vínculos futuros; no exponer mutaciones de ocupación directas.
- [ ] Verificar AT-RF-007/008, fixtures de alta/baja y límites. Comprobar invariantes de desactivación de nuevo tras T10/T13/T14.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-007, RF-008. **RF globales:** RF-007, RF-008.

## T09 — Publicar habitaciones y catálogo

- [ ] Confirmar G-BASE; G-POL; G-UI; verificar dependencias T06, T07, T08 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Rooms, frontend público se integra en T19, almacenamiento compartido.
- [ ] Foto principal, publicar solo elegible, catálogo/detalle con tipo, precio referencial y contenido permitido. No cachear disponibilidad; resolver UI-H02 conforme decisión. Reusar medio de T07.
- [ ] Verificar AT-RF-009/010; acceso anónimo, filtrado, publicación/version y archivo inválido.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-009, RF-010. **RF globales:** RF-009, RF-010.

## T16 — Tablero operativo

- [ ] Confirmar G-UI; verificar dependencias T10, T13, T14, T15 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Rooms, proyecciones por contratos, tests.
- [ ] Mostrar inventario paginado y 3 estados independientes con llegadas/salidas/tareas/alertas según contrato EP-19. No inferir agregados globales de una página.
- [ ] Verificar AT-RF-011; comprobar estados actuales vs rango y autorización.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-011. **RF globales:** RF-011.

## T14 — Asignación y ejecución de limpieza

- [ ] Confirmar G-POL; G-OPS; G-API (UI-H01); G-UI; verificar dependencias T13, T05 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Rooms, contrato mínimo Identity aprobado, Api/Orchestration.
- [ ] Asignar/reasignar PENDIENTE a personal activo con version; candidato mínimo autorizado si se aprueba contrato, nunca ampliar EP-05. Inicio/fin solo HOUSEKEEPING asignado, sin datos de huésped; preservar incidencias, no suplantar; test desactivación real.
- [ ] Verificar AT-RF-012/013 y cierre de RF-004; una tarea, permisos y versiones, denegar reasignación en curso; UX-T06/07 en T24.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-012, RF-013. **RF globales:** RF-012, RF-013.

## T15 — Incidencias y mantenimiento

- [ ] Confirmar G-OPS (H-04); G-BD; G-POL; verificar dependencias T10, T13, T14 en STATUS.md.
- [ ] Aplicar solamente el alcance autorizado: Rooms, Reservations, Api/Orchestration, pruebas.
- [ ] Incidencia asignada o staff, crítico bloquea inmediato y señala compromisos sin cancelarlos; planificado sin solape activo, cierre ADMIN tras inspección, historial UTC, cálculo de noches locales y bloqueos restantes.
- [ ] Verificar AT-RF-014/015, AT-X05; cerrar mismo día, medianoche, múltiples bloqueos, verificar entrada y oferta hoy.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-014, RF-015. **RF globales:** RF-014, RF-015.

## Integración y cierre
- [ ] UI y pruebas E2E aplicables T19–T24; verificar RNF de la matriz.
- [ ] Si se difiere P1, dejar explícito en STATUS.md; no mostrar botón inoperativo.
