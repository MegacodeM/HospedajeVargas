# Reservations — Especificación SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

## Intención y alcance
Disponibilidad, reserva, expiración, consulta, confirmación, cancelación y estancia.

No confirmación HTTP independiente; no duplicar asignaciones; H-02/04 y UI-H06 pendientes. Pago y checkout en UoW con Billing/Rooms.

**Pantallas previstas:** PUB-01/02, CLI-01–04, OPS-01–05. Las fichas y permisos exactos prevalecen sobre esta orientación.

## Fuente de verdad
[RF/Gherkin](../../docs/04-requerimientos-funcionales.md), [RN](../../docs/06-reglas-de-negocio.md), [RNF](../../docs/05-requerimientos-no-funcionales.md), [matriz LLD](../../docs/lld/05-trazabilidad-y-pendientes.md), [API](../../docs/lld/01-api-rest.md), [pantallas](../../docs/ui/04-trazabilidad.md), [decisiones](../../docs/sdd/01-auditoria-y-decisiones.md). No sustituir reglas originales por esta vista.

## Requerimientos y aceptación
Cada extracto conserva literalmente la descripción y escenario Gherkin del RF fuente. Los 12 AT-X se consultan en el original.

### RF-016 — Buscar disponibilidad por fechas y capacidad

**Prioridad:** P0 · **Actor:** ACT-001,002,004,005 · **Verificación:** I/E/K  
**Objetivos:** OE01, OE04 · **Capacidades:** AF-02 · **Reglas:** RN-003, RN-004, RN-005, RN-006, RN-015, RN-016

**Comportamiento requerido:** Consultar PostgreSQL por intervalo válido, capacidad, publicación para portal y bloqueos vigentes/futuros; devolver precio estimado por noche/total y alternativas sin datos privados. Personal puede ver inventario no publicado, pero no reservar desactivado. Suciedad actual no excluye fechas futuras.

```gherkin
# language: es
Característica: RF-016 Buscar disponibilidad por fechas y capacidad
  Escenario: AT-RF-016 - criterio de aceptación
    Dado una habitación reservada del 10 al 12 de enero de 2027 y una consulta válida anterior a esas fechas
    Cuando se busca del 11 al 13 y después del 12 al 13 con capacidad suficiente
    Entonces la primera búsqueda excluye esa habitación y la segunda puede incluirla
    Y se excluye igualmente si hay mantenimiento que intersecta el intervalo
```

**Caso e historia:** CU-016 / HU-01. **RNF:** RNF-03, RNF-04, RNF-05, RNF-07, RNF-10. **API/proceso:** EP-31, EP-32. **UI:** OPS-01, OPS-03, PUB-01, PUB-02. **Tarea:** T10.

### RF-017 — Crear reserva en línea

**Prioridad:** P0 · **Actor:** ACT-004 · **Verificación:** I/E  
**Objetivos:** OE01, OE05 · **Capacidades:** AF-07 · **Reglas:** RN-003, RN-004, RN-005, RN-006, RN-007, RN-011, RN-020

**Comportamiento requerido:** Crear una reserva PENDIENTE para una habitación física, con código único, importe acordado, datos mínimos, canal WEB y vencimiento. Validar precio/capacidad/fechas en servidor y asignar atómicamente. Solicitud idempotente; devolver conflicto si se perdió disponibilidad.

```gherkin
# language: es
Característica: RF-017 Crear reserva en línea
  Escenario: AT-RF-017 - criterio de aceptación
    Dado una única habitación elegible y dos clientes con cotizaciones válidas para las mismas noches
    Cuando ambos envían solicitudes concurrentes desde conexiones distintas
    Entonces solo una reserva pendiente bloquea el intervalo y la otra recibe conflicto 409
    Y no existe superposición activa en PostgreSQL
```

**Caso e historia:** CU-017 / HU-07. **RNF:** RNF-01, RNF-03, RNF-04. **API/proceso:** EP-33. **UI:** CLI-01. **Tarea:** T10.

### RF-018 — Registrar reserva de recepción y huésped

**Prioridad:** P0 · **Actor:** ACT-001,002 · **Verificación:** I/E  
**Objetivos:** OE01, OE03 · **Capacidades:** AF-07, AF-10 · **Reglas:** RN-003, RN-004, RN-005, RN-006, RN-007, RN-010, RN-020

**Comportamiento requerido:** Usar el mismo caso de creación para canal PRESENCIAL o TELEFONICO; conservar quién registró, contacto y nombre del huésped y número de personas, sin requerir una cuenta de cliente. No vincular automáticamente una cuenta ajena por correo.

```gherkin
# language: es
Característica: RF-018 Registrar reserva de recepción y huésped
  Escenario: AT-RF-018 - criterio de aceptación
    Dado una reserva web activa sobre habitación 101
    Cuando recepción intenta reservar esa habitación en fechas solapadas para un huésped sin cuenta
    Entonces se rechaza el conflicto con los mismos controles del portal
    Y una habitación alternativa válida permite registrar la reserva y su canal
```

**Caso e historia:** CU-018 / HU-08. **RNF:** RNF-01, RNF-02, RNF-03. **API/proceso:** EP-34. **UI:** OPS-03. **Tarea:** T10.

### RF-019 — Confirmar reserva tras pago de prueba

**Prioridad:** P0 · **Actor:** Sistema (MOD-03) por solicitud ACT-001,002,004 · **Verificación:** I/E  
**Objetivos:** OE01, OE02 · **Capacidades:** AF-08 · **Reglas:** RN-006, RN-007, RN-008, RN-017

**Comportamiento requerido:** Reservations coordina confirmación con Billing; un pago aprobado de importe correcto y reserva pendiente vigente produce CONFIRMADA en la misma transacción lógica y un aviso posterior deduplicado. No aceptar estados enviados por cliente.

```gherkin
# language: es
Característica: RF-019 Confirmar reserva tras pago de prueba
  Escenario: AT-RF-019 - criterio de aceptación
    Dado una reserva pendiente vigente con importe guardado
    Cuando se aprueba el pago simulado por ese importe
    Entonces se registra una sola confirmación y código estable
    Y si se repite la operación no se confirma ni contabiliza otra vez
```

**Caso e historia:** CU-019 / HU-09. **RNF:** RNF-03, RNF-12. **API/proceso:** EP-49, TX-02 confirmación interna. **UI:** CLI-02, OPS-04. **Tarea:** T11.

### RF-020 — Expirar reservas pendientes

**Prioridad:** P0 · **Actor:** Sistema (MOD-03) · **Verificación:** I  
**Objetivos:** OE01, OE05 · **Capacidades:** AF-07, AF-08 · **Reglas:** RN-006, RN-007, RN-008

**Comportamiento requerido:** Liberar bloqueo de pendientes vencidas en PostgreSQL mediante tarea idempotente coordinada entre réplicas y limpieza transaccional al intentar reservar/pagar. No depender de Redis ni de reloj de navegador. Conservar historial.

```gherkin
# language: es
Característica: RF-020 Expirar reservas pendientes
  Escenario: AT-RF-020 - criterio de aceptación
    Dado una reserva pendiente cuyo vencimiento ya alcanzó la hora del servidor
    Cuando se intenta pagar y otra solicitud busca reservar las mismas noches
    Entonces no se confirma la vencida y pasa a EXPIRADA
    Y el intervalo puede ser reasignado si no hay otro impedimento
```

**Caso e historia:** CU-020 / HU-10. **RNF:** RNF-03, RNF-06, RNF-12. **API/proceso:** TX-02 ExpiryJob (interno). **UI:** CLI-02/03/04, OPS-04: releer EXPIRADA (interno). **Tarea:** T10.

### RF-021 — Consultar reservas propias o autorizadas

**Prioridad:** P0 · **Actor:** ACT-001,002,004 · **Verificación:** I/E  
**Objetivos:** OE01, OE04, OE05 · **Capacidades:** AF-09 · **Reglas:** RN-001, RN-010, RN-011, RN-020

**Comportamiento requerido:** Listar con paginación y estado, fechas, código, importe y detalle autorizado. Cliente solo propietario; personal consulta para operación. Mostrar confirmación y vencimiento de pendiente; no divulgar reservas ajenas.

```gherkin
# language: es
Característica: RF-021 Consultar reservas propias o autorizadas
  Escenario: AT-RF-021 - criterio de aceptación
    Dado un cliente con una reserva propia y otra de distinto usuario
    Cuando consulta Mis reservas y solicita directamente el identificador ajeno
    Entonces solo recibe su propia reserva
    Y la petición ajena se deniega sin revelar datos
```

**Caso e historia:** CU-021 / HU-11. **RNF:** RNF-01, RNF-02, RNF-09. **API/proceso:** EP-35, EP-36. **UI:** CLI-02, CLI-03, CLI-04, OPS-02, OPS-04, OPS-05. **Tarea:** T10.

### RF-022 — Cancelar reserva o registrar no-show

**Prioridad:** P0 · **Actor:** ACT-001,002,004 · **Verificación:** I/E  
**Objetivos:** OE01, OE02 · **Capacidades:** AF-09 · **Reglas:** RN-008, RN-009, RN-011, RN-020

**Comportamiento requerido:** Cancelar pendiente o confirmada según RN-009; personal puede registrar no-show autorizado tras fecha de llegada, motivo obligatorio. Liberar asignación; si pago aprobado, reversión simulada única; conservar historial. No cancelar CHECK_IN ni FINALIZADA.

```gherkin
# language: es
Característica: RF-022 Cancelar reserva o registrar no-show
  Escenario: AT-RF-022 - criterio de aceptación
    Dado una reserva confirmada pagada en simulación y antes del ingreso programado
    Cuando su dueño la cancela y repite la solicitud
    Entonces queda CANCELADA y se libera el intervalo una vez
    Y la reversión de prueba es única y no se altera otra reserva
```

**Caso e historia:** CU-022 / HU-11. **RNF:** RNF-01, RNF-03. **API/proceso:** EP-37, EP-38, EP-39. **UI:** CLI-04, OPS-04. **Tarea:** T12.

### RF-023 — Registrar check-in

**Prioridad:** P0 · **Actor:** ACT-001,002 · **Verificación:** I/E  
**Objetivos:** OE03 · **Capacidades:** AF-11 · **Reglas:** RN-003, RN-012, RN-015, RN-016, RN-020

**Comportamiento requerido:** Registrar ingreso solo con reserva CONFIRMADA, fecha local de llegada y horario permitido, habitación libre, limpia y operativa. Verificación física de identidad es manual; registrar marca UTC y actor; impedir doble ocupación.

```gherkin
# language: es
Característica: RF-023 Registrar check-in
  Escenario: AT-RF-023 - criterio de aceptación
    Dado una reserva confirmada para hoy y una habitación pendiente de limpieza
    Cuando recepción solicita check-in dentro del horario permitido
    Entonces se rechaza sin ocupar ni alterar la reserva
    Y tras completar limpieza y si se mantienen las demás condiciones el ingreso se registra una vez
```

**Caso e historia:** CU-023 / HU-13. **RNF:** RNF-01, RNF-03. **API/proceso:** EP-40. **UI:** OPS-05. **Tarea:** T13.

### RF-024 — Registrar check-out y generar tarea única

**Prioridad:** P0 · **Actor:** ACT-001,002 · **Verificación:** I/E  
**Objetivos:** OE03 · **Capacidades:** AF-11, AF-12 · **Reglas:** RN-013, RN-014, RN-016, RN-017, RN-020

**Comportamiento requerido:** Cerrar estancia CHECK_IN, registrar salida efectiva, liberar ocupación y asignación activa, marcar limpieza PENDIENTE y generar una tarea no asignada vinculada a la estancia. Operación consistente entre módulos; repetición no duplica tarea.

```gherkin
# language: es
Característica: RF-024 Registrar check-out y generar tarea única
  Escenario: AT-RF-024 - criterio de aceptación
    Dado una estancia CHECK_IN y habitación ocupada
    Cuando recepción registra salida dos veces con la misma clave
    Entonces queda FINALIZADA y la habitación LIBRE y PENDIENTE de limpieza
    Y existe exactamente una tarea de esa estancia y una marca de salida
```

**Caso e historia:** CU-024 / HU-14. **RNF:** RNF-03, RNF-12. **API/proceso:** EP-41. **UI:** OPS-05. **Tarea:** T13.

## Salida del incremento
Los RF P0 deben pasar sus AT originales, negativos de permisos y RNF aplicables. P1 solo con autorización. No confundir backend verificado con aceptación E2E. La tarea se registra en STATUS.md con commit, resultados y limitaciones.
