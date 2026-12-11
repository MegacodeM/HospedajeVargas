# Rooms — Especificación SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

## Intención y alcance
Inventario, publicación, tablero operativo, tareas, incidencias y mantenimiento.

H-01/H-04/UI-H01 requieren aprobación; no actualizar ocupación/limpieza arbitrariamente ni exponer huésped a limpieza.

**Pantallas previstas:** PUB-02/03, ADM-03/04, OPS-01/06/07, LIM-01/02/03. Las fichas y permisos exactos prevalecen sobre esta orientación.

## Fuente de verdad
[RF/Gherkin](../../docs/04-requerimientos-funcionales.md), [RN](../../docs/06-reglas-de-negocio.md), [RNF](../../docs/05-requerimientos-no-funcionales.md), [matriz LLD](../../docs/lld/05-trazabilidad-y-pendientes.md), [API](../../docs/lld/01-api-rest.md), [pantallas](../../docs/ui/04-trazabilidad.md), [decisiones](../../docs/sdd/01-auditoria-y-decisiones.md). No sustituir reglas originales por esta vista.

## Requerimientos y aceptación
Cada extracto conserva literalmente la descripción y escenario Gherkin del RF fuente. Los 12 AT-X se consultan en el original.

### RF-007 — Gestionar tipos de habitación

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** I  
**Objetivos:** OE01, OE04 · **Capacidades:** AF-05 · **Reglas:** RN-004, RN-020

**Comportamiento requerido:** Crear y editar tipos con nombre único, descripción y capacidad positiva; desactivar sin borrar historial; rechazar cambios incompatibles con habitaciones o reservas activas.

```gherkin
# language: es
Característica: RF-007 Gestionar tipos de habitación
  Escenario: AT-RF-007 - criterio de aceptación
    Dado un tipo existente con habitaciones asociadas
    Cuando el administrador intenta eliminarlo o reducir capacidad por debajo de un compromiso activo
    Entonces se rechaza la operación incompatible
    Y el inventario y las reservas conservan sus referencias
```

**Caso e historia:** CU-007 / HU-05. **RNF:** RNF-01, RNF-03. **API/proceso:** EP-09, EP-10, EP-11. **UI:** ADM-03, ADM-04, ADM-05. **Tarea:** T06.

### RF-008 — Gestionar habitaciones físicas

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** I  
**Objetivos:** OE01, OE03 · **Capacidades:** AF-05, AF-13 · **Reglas:** RN-004, RN-015, RN-016, RN-020

**Comportamiento requerido:** Registrar número único, tipo, capacidad según tipo y estado inicial; editar sin romper reservas; desactivar solo cuando no existan compromisos activos ni ocupación/tareas abiertas incompatibles. No borrar registros históricos.

```gherkin
# language: es
Característica: RF-008 Gestionar habitaciones físicas
  Escenario: AT-RF-008 - criterio de aceptación
    Dado una habitación con reserva confirmada futura
    Cuando el administrador solicita desactivarla
    Entonces la operación se rechaza hasta resolver la reserva
    Y la habitación y el compromiso no desaparecen del registro
```

**Caso e historia:** CU-008 / HU-05. **RNF:** RNF-01, RNF-03. **API/proceso:** EP-12, EP-13, EP-14. **UI:** ADM-04. **Tarea:** T06.

### RF-009 — Publicar habitación y gestionar fotografías

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** I/E  
**Objetivos:** OE04 · **Capacidades:** AF-05 · **Reglas:** RN-004, RN-019, RN-020

**Comportamiento requerido:** Publicar/retirar del catálogo para nuevas reservas respetando compromisos; cargar foto autorizada de tipo permitido y tamaño acotado; conservar archivo y referencia persistente compartidos entre réplicas.

```gherkin
# language: es
Característica: RF-009 Publicar habitación y gestionar fotografías
  Escenario: AT-RF-009 - criterio de aceptación
    Dado una habitación operativa publicada y una imagen válida
    Cuando el administrador cambia la foto y guarda
    Entonces ambas réplicas pueden servir la nueva imagen y el catálogo se actualiza
    Y un archivo ejecutable o demasiado grande no altera la publicación previa
```

**Caso e historia:** CU-009 / HU-06. **RNF:** RNF-02, RNF-08, RNF-10. **API/proceso:** EP-15, EP-16. **UI:** ADM-04. **Tarea:** T09.

### RF-010 — Consultar catálogo y detalle público

**Prioridad:** P0 · **Actor:** ACT-004,005 · **Verificación:** I/E  
**Objetivos:** OE01, OE04 · **Capacidades:** AF-01 · **Reglas:** RN-004, RN-005, RN-019

**Comportamiento requerido:** Mostrar solo inventario publicado y activo, tipos, capacidad, descripción, foto y tarifa orientativa; no divulgar número interno si se agrupa por tipo ni datos de huéspedes. La disponibilidad exacta requiere fechas.

```gherkin
# language: es
Característica: RF-010 Consultar catálogo y detalle público
  Escenario: AT-RF-010 - criterio de aceptación
    Dado una habitación publicada y otra no publicada
    Cuando un visitante consulta catálogo y detalle
    Entonces solo se muestra la publicada con datos públicos
    Y no se expone información interna ni se promete disponibilidad sin fechas
```

**Caso e historia:** CU-010 / HU-01. **RNF:** RNF-08, RNF-09, RNF-10. **API/proceso:** EP-17, EP-18. **UI:** PUB-01, PUB-02, PUB-03. **Tarea:** T09.

### RF-011 — Consultar tablero operativo

**Prioridad:** P0 · **Actor:** ACT-001,002 · **Verificación:** I/E  
**Objetivos:** OE03 · **Capacidades:** AF-11, AF-12, AF-13 · **Reglas:** RN-012, RN-014, RN-015, RN-016

**Comportamiento requerido:** Mostrar ocupación actual, limpieza, operatividad, llegadas/salidas previstas, tareas e incidencias a personal autorizado; mostrar dimensiones separadas y conflictos de próximas reservas, sin mezclar ocupación actual con disponibilidad futura.

```gherkin
# language: es
Característica: RF-011 Consultar tablero operativo
  Escenario: AT-RF-011 - criterio de aceptación
    Dado una habitación libre pero sucia y con reserva futura
    Cuando recepción consulta el tablero
    Entonces la habitación aparece libre y pendiente de limpieza
    Y la reserva futura aparece separada y no se etiqueta como ocupación actual
```

**Caso e historia:** CU-011 / HU-13. **RNF:** RNF-01, RNF-03, RNF-09. **API/proceso:** EP-19. **UI:** ADM-01, OPS-01, OPS-02, OPS-05, OPS-07. **Tarea:** T16.

### RF-012 — Asignar tareas de limpieza

**Prioridad:** P0 · **Actor:** ACT-001,002 · **Verificación:** I  
**Objetivos:** OE03 · **Capacidades:** AF-12 · **Reglas:** RN-013, RN-014, RN-020

**Comportamiento requerido:** Listar tareas pendientes generadas por salida, asignarlas o reasignarlas antes del inicio a HOUSEKEEPING activo; mostrar prioridad por próxima llegada; no crear duplicados ni reasignar en proceso en MVP.

```gherkin
# language: es
Característica: RF-012 Asignar tareas de limpieza
  Escenario: AT-RF-012 - criterio de aceptación
    Dado una tarea pendiente sin asignar y un trabajador HOUSEKEEPING activo
    Cuando recepción lo asigna y luego intenta asignar la tarea a un cliente
    Entonces la primera asignación queda registrada
    Y la segunda se rechaza sin cambiar el responsable
```

**Caso e historia:** CU-012 / HU-14. **RNF:** RNF-01, RNF-03. **API/proceso:** EP-20, EP-21 y EP-69 (CR-01/UI-H01 aprobado para candidatos mínimos). **UI:** OPS-06. **Tarea:** T14.

### RF-013 — Ejecutar limpieza y consultar tareas propias

**Prioridad:** P0 · **Actor:** ACT-003 · **Verificación:** I/E  
**Objetivos:** OE03 · **Capacidades:** AF-12, AF-19 · **Reglas:** RN-011, RN-014, RN-016

**Comportamiento requerido:** Listar tareas asignadas y sus estados; permitir PENDIENTE→EN_LIMPIEZA→COMPLETADA, registrar inicio/fin y actualizar limpieza; impedir ingreso hasta preparada. Historial ampliado y filtros P1.

```gherkin
# language: es
Característica: RF-013 Ejecutar limpieza y consultar tareas propias
  Escenario: AT-RF-013 - criterio de aceptación
    Dado una tarea asignada pendiente para habitación libre y sucia
    Cuando el trabajador la inicia y la completa
    Entonces se registran ambos tiempos y queda LIMPIA
    Y si repite la finalización no se crea otra tarea ni se modifica el tiempo original
```

**Caso e historia:** CU-013 / HU-15. **RNF:** RNF-01, RNF-03, RNF-09. **API/proceso:** EP-22, EP-23, EP-24. **UI:** LIM-01, LIM-02, LIM-03. **Tarea:** T14.

### RF-014 — Registrar incidencia de habitación

**Prioridad:** P0 · **Actor:** ACT-001,002,003 · **Verificación:** I/E  
**Objetivos:** OE03 · **Capacidades:** AF-13 · **Reglas:** RN-011, RN-015, RN-016, RN-020

**Comportamiento requerido:** Registrar descripción, severidad, fecha, responsable y habitación; limpieza solo sobre tarea propia asignada; si es crítica bloquear nuevas reservas que intersecten el bloqueo y check-in, avisar al personal y señalar reservas existentes afectadas.

```gherkin
# language: es
Característica: RF-014 Registrar incidencia de habitación
  Escenario: AT-RF-014 - criterio de aceptación
    Dado una habitación libre con reserva futura confirmada y una tarea asignada al trabajador
    Cuando el trabajador registra una incidencia crítica
    Entonces se bloquean nuevas asignaciones afectadas e ingresos y se avisa al personal
    Y la reserva existente no se cancela automáticamente y se señala para revisión
```

**Caso e historia:** CU-014 / HU-16. **RNF:** RNF-01, RNF-03, RNF-15. **API/proceso:** EP-25. **UI:** LIM-03, OPS-07. **Tarea:** T15.

### RF-015 — Gestionar mantenimiento y resolver incidencias

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** I  
**Objetivos:** OE03 · **Capacidades:** AF-13 · **Reglas:** RN-015, RN-016, RN-020

**Comportamiento requerido:** ADMIN crea intervalos de mantenimiento planificado, resuelve incidencias tras comprobación física y cierra bloqueos; planificado se rechaza si solapa reserva activa; crítico inmediato se registra aun con compromisos, sin cancelación silenciosa. No habilitar mientras exista bloqueo vigente.

```gherkin
# language: es
Característica: RF-015 Gestionar mantenimiento y resolver incidencias
  Escenario: AT-RF-015 - criterio de aceptación
    Dado una habitación con dos incidencias críticas abiertas
    Cuando el administrador resuelve solo una
    Entonces la habitación permanece bloqueada
    Y al resolver la última y no existir otro bloqueo vigente puede volver a OPERATIVA sin cambiar su limpieza
```

**Caso e historia:** CU-015 / HU-16. **RNF:** RNF-01, RNF-03. **API/proceso:** EP-26, EP-27, EP-28, EP-29, EP-30. **UI:** OPS-07. **Tarea:** T15.

## Salida del incremento
Los RF P0 deben pasar sus AT originales, negativos de permisos y RNF aplicables. P1 solo con autorización. No confundir backend verificado con aceptación E2E. La tarea se registra en STATUS.md con commit, resultados y limitaciones.
