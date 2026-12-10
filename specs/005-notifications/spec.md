# Notifications — Especificación SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

## Intención y alcance
Avisos internos persistentes, consulta propia y lectura.

No broker, SMS, correo ni WebSocket obligatorio; no exponer PII a limpieza ni crear avisos mediante endpoint público.

**Pantallas previstas:** COM-02. Las fichas y permisos exactos prevalecen sobre esta orientación.

## Fuente de verdad
[RF/Gherkin](../../docs/04-requerimientos-funcionales.md), [RN](../../docs/06-reglas-de-negocio.md), [RNF](../../docs/05-requerimientos-no-funcionales.md), [matriz LLD](../../docs/lld/05-trazabilidad-y-pendientes.md), [API](../../docs/lld/01-api-rest.md), [pantallas](../../docs/ui/04-trazabilidad.md), [decisiones](../../docs/sdd/01-auditoria-y-decisiones.md). No sustituir reglas originales por esta vista.

## Requerimientos y aceptación
Cada extracto conserva literalmente la descripción y escenario Gherkin del RF fuente. Los 12 AT-X se consultan en el original.

### RF-030 — Generar notificaciones internas

**Prioridad:** P0 · **Actor:** Sistema (MOD-05) · **Verificación:** I  
**Objetivos:** OE03, OE04 · **Capacidades:** AF-14 · **Reglas:** RN-013, RN-014, RN-015, RN-017

**Comportamiento requerido:** Generar avisos persistentes por confirmación, cancelación/expiración, asignación/fin de limpieza e incidencia crítica. Destinatarios: dueño si existe y personal correspondiente; deduplicar por evento y destinatario; no enviar PII a limpieza ni correo/SMS.

```gherkin
# language: es
Característica: RF-030 Generar notificaciones internas
  Escenario: AT-RF-030 - criterio de aceptación
    Dado un evento confirmado de asignación de limpieza entregado dos veces
    Cuando Notifications lo procesa
    Entonces el trabajador asignado recibe un solo aviso
    Y no recibe identidad ni datos de pago del huésped
```

**Caso e historia:** CU-030 / HU-17. **RNF:** RNF-03, RNF-12, RNF-15. **API/proceso:** LLD-04 §6 OutboxRelay (interno). **UI:** COM-02: aviso generado después de commit (interno). **Tarea:** T17.

### RF-031 — Consultar y marcar avisos propios

**Prioridad:** P0 · **Actor:** ACT-001–004 · **Verificación:** I/E  
**Objetivos:** OE03, OE04, OE05 · **Capacidades:** AF-14 · **Reglas:** RN-011, RN-017

**Comportamiento requerido:** Mostrar avisos propios con leídos/no leídos; marcar leído de forma idempotente; no permitir consulta ni modificación de avisos ajenos.

```gherkin
# language: es
Característica: RF-031 Consultar y marcar avisos propios
  Escenario: AT-RF-031 - criterio de aceptación
    Dado un usuario con aviso propio y uno ajeno
    Cuando marca su aviso como leído y solicita el ajeno
    Entonces solo cambia su aviso
    Y el ajeno se deniega y conserva su estado
```

**Caso e historia:** CU-031 / HU-17. **RNF:** RNF-01, RNF-02, RNF-09. **API/proceso:** EP-52, EP-53. **UI:** COM-02. **Tarea:** T17.

## Salida del incremento
Los RF P0 deben pasar sus AT originales, negativos de permisos y RNF aplicables. P1 solo con autorización. No confundir backend verificado con aceptación E2E. La tarea se registra en STATUS.md con commit, resultados y limitaciones.
