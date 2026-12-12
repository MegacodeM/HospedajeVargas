# Rooms — Tareas SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

**No ejecutar en bloque.** Seleccionar una tarea global aprobada, comprobar dependencias y alcance; todas empiezan pendientes. Tareas compartidas se ejecutan una sola vez.

## T06 — Tipos y habitaciones

- [x] G-BASE local provisional ampliada, G-BD técnica reutilizada, G-POL limitada a inventario T06 y G-OPS/H-01 aprobada. T04 y T05 aceptadas. Confirmación docente pendiente.
- [x] Implementar Rooms, contratos, migración incremental y pruebas. El responsable amplió el permiso a la composición en Api/Program.cs y Api/Orchestration.
- [x] Inventario físico, tipos, capacidad, números únicos, edición versionada, alta por inspección H-01, historial y contrato de bloqueo. Las bajas consultan el puerto de compromisos.
- [x] Verificar AT-RF-007/008 con fixtures de dependencias, PostgreSQL y HTTPS.
- [x] Registrar evidencia y revisar los archivos del incremento.
- [ ] Repetir las comprobaciones de compromisos con reservas, estancias y tareas reales tras T10/T13/T14.

T13 PARCIAL: el puerto consulta estancias y tareas persistidas; la comprobación de baja con tarea real pasó en PostgreSQL. La operatividad real sigue pendiente de T15 y las comprobaciones integrales de limpieza, de T14.

**T06 VERIFICADA en su alcance técnico local.** EP-09–14, migraciones desde vacío y T05 y rollback de auditoría probados. Pasaron la prueba HTTPS específica (1/1), las unitarias (29/29), arquitectura (7/7) e integración (7/7). Conectar bloqueos con T15. Ver evidencia y límites en STATUS.md, día 2.

**RF de este módulo:** RF-007, RF-008. **RF globales:** RF-007, RF-008.

## T09 — Publicar habitaciones y catálogo

- [x] G-BASE local, G-POL y G-UI aprobadas para T09; dependencias T06, T07 y T08 verificadas.
- [x] Rooms, composición y almacenamiento compartido; interfaz pública en T19.
- [x] Foto principal, publicación elegible, catálogo/detalle y precio referencial por Billing; sin prometer disponibilidad. UI-H02 registrada.
- [x] Contrastar AT-RF-009/010 en backend con dos hosts, acceso anónimo, publicación/version y archivos inválidos; evidencia en STATUS.md.
- [ ] Verificar disponibilidad/compromisos con T10 y aceptación UI/E2E con T19 y docente.

**RF de este módulo:** RF-009, RF-010. **RF globales:** RF-009, RF-010.

## T16 — Tablero operativo

El responsable aprobó para EP-19 los DTO existentes de reserva, tarea e incidencia; conflictos mínimos `{roomId,code}` y metadatos `page/pageSize/total` de habitaciones. La relación incidencia–reserva no se expone por HTTP.

- [x] Confirmar G-UI; verificar dependencias T10, T13, T14, T15 en STATUS.md. El responsable amplió el alcance para consultas por lote en Reservations y Website.
- [x] Aplicar el alcance autorizado: Rooms, contratos y proyecciones por lote, Api/Orchestration y pruebas.
- [x] Mostrar inventario paginado y 3 estados independientes con llegadas/salidas/tareas/alertas según contrato EP-19. No inferir agregados globales de una página.
- [x] Contrastar AT-RF-011 en backend real; comprobar estados actuales vs rango y autorización. UI/E2E y aceptación académica siguen pendientes.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

**RF de este módulo:** RF-011. **RF globales:** RF-011.

## T14 — Asignación y ejecución de limpieza

CR-01/UI-H01 aprobado para T14: EP-69 lista exclusivamente ID y nombre de personal HOUSEKEEPING activo para ADMIN/RECEPTIONIST; EP-21 revalida bajo bloqueo. EP-05 no cambia. T05 y T13 aceptadas como incrementos técnicos, conservando pendientes.

- [x] Confirmar G-POL; G-OPS; G-API (UI-H01); G-UI; verificar dependencias T13, T05 en STATUS.md.
- [x] Aplicar solamente el alcance autorizado: Rooms, contrato mínimo Identity aprobado, Api/Orchestration.
- [x] Asignar/reasignar PENDIENTE a personal activo con version; candidato mínimo autorizado, nunca ampliar EP-05. Inicio/fin solo HOUSEKEEPING asignado, sin datos de huésped; preservar incidencias, no suplantar; test desactivación real. Preservación de bloqueo verificada con fixture hasta T15.
- [ ] Verificar AT-RF-012/013 y cierre de RF-004; una tarea, permisos y versiones, denegar reasignación en curso; UX-T06/07 en T24.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

Incremento backend PARCIAL: EP-20–24/69, migración incremental, tarea procedente de check-out real y consultas coordinadas con Identity; pruebas de aceptación backend, concurrencia y rollback descritas en STATUS.md. Cierre integral RF-004/005 y UX/E2E siguen pendientes.

Actualización T15: el host normal verificó finalización de limpieza con una incidencia crítica real abierta, conservando el bloqueo; UX/E2E y aceptación integral siguen pendientes.

**RF de este módulo:** RF-012, RF-013. **RF globales:** RF-012, RF-013.

## T15 — Incidencias y mantenimiento

- [x] Confirmar G-OPS (H-04); G-BD; G-POL; verificar dependencias T10, T13, T14 en STATUS.md.
- [x] Aplicar solamente el alcance autorizado: Rooms, Reservations, Identity, Billing, Api/Orchestration y pruebas para las integraciones T15.
- [x] Incidencia asignada o staff, crítico bloquea inmediato y registra compromisos afectados sin cancelarlos; planificado sin solape activo, cierre ADMIN tras inspección, historial UTC, fechas locales y bloqueos restantes. La relación de afectados queda solo en PostgreSQL por decisión del responsable.
- [x] Contrastar backend AT-RF-014/015 y AT-X05; cierre mismo día, rango sobre medianoche, múltiples bloqueos, entrada y oferta hoy, en host normal y PostgreSQL. UI/E2E y aceptación integral pendientes.
- [ ] Actualizar evidencia, diff y estado; no marcar completo hasta aceptación correspondiente.

Incremento backend PARCIAL: EP-25–30 y migraciones incrementales; conexiones reales T06 y T10–T14, carreras, rollback y migración T14 verificadas. Ver evidencia y límites en STATUS.md.

**RF de este módulo:** RF-014, RF-015. **RF globales:** RF-014, RF-015.

## Integración y cierre
- [ ] UI y pruebas E2E aplicables T19–T24; verificar RNF de la matriz.
- [ ] Si se difiere P1, dejar explícito en STATUS.md; no mostrar botón inoperativo.
