# Billing — Especificación SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** incremento técnico local T08 verificado; evidencia y límites en STATUS.md.

## Intención y alcance
Tarifas base/festivas, cotización por noche, pago y reversión simulados.

Sin tarjeta, pasarela, cobro ni reembolso real; el cliente no determina importe ni aprobación. Pago coordinado con Reservations. UI-H06/CR-02 aprobada; T10 debe consumir y revalidar la cotización.

**Pantallas previstas:** ADM-05, CLI-01/02/04, OPS-03/04. Las fichas y permisos exactos prevalecen sobre esta orientación.

## Fuente de verdad
[RF/Gherkin](../../docs/04-requerimientos-funcionales.md), [RN](../../docs/06-reglas-de-negocio.md), [RNF](../../docs/05-requerimientos-no-funcionales.md), [matriz LLD](../../docs/lld/05-trazabilidad-y-pendientes.md), [API](../../docs/lld/01-api-rest.md), [pantallas](../../docs/ui/04-trazabilidad.md), [decisiones](../../docs/sdd/01-auditoria-y-decisiones.md). No sustituir reglas originales por esta vista.

## Requerimientos y aceptación
Cada extracto conserva literalmente la descripción y escenario Gherkin del RF fuente. Los 12 AT-X se consultan en el original.

### RF-025 — Gestionar tarifa base

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** U/I  
**Objetivos:** OE02 · **Capacidades:** AF-06 · **Reglas:** RN-005, RN-020

**Comportamiento requerido:** Crear/modificar tarifa base positiva por tipo en PEN con dos decimales; guardar vigencia/historial suficiente y no afectar cotizaciones ya aceptadas y almacenadas en reservas.

```gherkin
# language: es
Característica: RF-025 Gestionar tarifa base
  Escenario: AT-RF-025 - criterio de aceptación
    Dado un tipo con tarifa base S/ 100 y una reserva cuyo total acordado es S/ 200
    Cuando el administrador cambia la tarifa a S/ 120
    Entonces nuevas cotizaciones usan S/ 120 por noche no festiva
    Y la reserva existente conserva S/ 200
```

**Caso e historia:** CU-025 / HU-12. **RNF:** RNF-01, RNF-03. **API/proceso:** EP-42, EP-43. **UI:** ADM-05. **Tarea:** T08.

### RF-026 — Gestionar tarifa festiva

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** U/I  
**Objetivos:** OE02 · **Capacidades:** AF-06 · **Reglas:** RN-003, RN-005, RN-020

**Comportamiento requerido:** Configurar precio especial por tipo y rango local semiabierto; impedir solapes ambiguos para mismo tipo, permitir rangos contiguos y aplicar sobre tarifa base por noche.

```gherkin
# language: es
Característica: RF-026 Gestionar tarifa festiva
  Escenario: AT-RF-026 - criterio de aceptación
    Dado una tarifa festiva del 10 al 12 de enero de 2027 para un tipo
    Cuando el administrador agrega otra del 11 al 13 para el mismo tipo
    Entonces se rechaza el solape
    Y una tarifa del 12 al 14 puede registrarse
```

**Caso e historia:** CU-026 / HU-12. **RNF:** RNF-01, RNF-03. **API/proceso:** EP-44, EP-45, EP-46. **UI:** ADM-05. **Tarea:** T08.

### RF-027 — Calcular cotización de estancia

**Prioridad:** P0 · **Actor:** ACT-001,002,004,005 · **Verificación:** U/I  
**Objetivos:** OE01, OE02 · **Capacidades:** AF-02, AF-06, AF-07 · **Reglas:** RN-003, RN-004, RN-005

**Comportamiento requerido:** Calcular en servidor la suma de las noches según tarifa base o festiva aplicable, sin usar flotantes binarios; total en PEN, desglose y vigencia hasta revalidación de reserva; si cambia precio antes de crear pedir nueva aceptación.

```gherkin
# language: es
Característica: RF-027 Calcular cotización de estancia
  Escenario: AT-RF-027 - criterio de aceptación
    Dado tres noches de un tipo a S/ 100 con una noche festiva a S/ 150
    Cuando se solicita cotización válida
    Entonces el desglose contiene 100, 150 y 100 soles
    Y el total exacto es S/ 350.00
```

**Caso e historia:** CU-027 / HU-01. **RNF:** RNF-03, RNF-04. **API/proceso:** EP-47, EP-48. **UI:** CLI-01, OPS-03, PUB-02, PUB-03. **Tarea:** T08.

### RF-028 — Procesar pago simulado idempotente

**Prioridad:** P0 · **Actor:** ACT-001,002,004 · **Verificación:** I/E  
**Objetivos:** OE02, OE05 · **Capacidades:** AF-08 · **Reglas:** RN-007, RN-008, RN-011, RN-020

**Comportamiento requerido:** Procesar únicamente modo demostración aprobado/rechazado en servidor sin tarjeta real; validar autorización, estado y monto guardado. Cada clave idempotente identifica un intento; confirmar solo pago vigente y contabilizar a lo sumo un aprobado por reserva; reversión simulada por cancelación.

```gherkin
# language: es
Característica: RF-028 Procesar pago simulado idempotente
  Escenario: AT-RF-028 - criterio de aceptación
    Dado una reserva pendiente vigente y dos solicitudes concurrentes de pago aprobado
    Cuando se procesan ambas
    Entonces existe a lo sumo un pago aprobado y una confirmación
    Y la respuesta identifica el resultado previo o conflicto sin doble cargo simulado
```

**Caso e historia:** CU-028 / HU-09. **RNF:** RNF-01, RNF-02, RNF-03. **API/proceso:** EP-49. **UI:** CLI-02, OPS-04. **Tarea:** T11.

### RF-029 — Consultar pago y constancia interna

**Prioridad:** P0 · **Actor:** ACT-001,002,004 · **Verificación:** I/E  
**Objetivos:** OE02, OE04 · **Capacidades:** AF-08, AF-09 · **Reglas:** RN-008, RN-011, RN-018

**Comportamiento requerido:** Mostrar identificador, estado, importe, fecha y reversión si existe; cliente solo propios; constancia rotulada DEMOSTRACIÓN, sin validez fiscal ni afirmación de cobro real.

```gherkin
# language: es
Característica: RF-029 Consultar pago y constancia interna
  Escenario: AT-RF-029 - criterio de aceptación
    Dado una reserva propia con pago simulado aprobado
    Cuando el cliente consulta su constancia
    Entonces se muestra importe, código y etiqueta de simulación
    Y no aparecen datos bancarios ni comprobante tributario
```

**Caso e historia:** CU-029 / HU-09. **RNF:** RNF-01, RNF-02, RNF-09. **API/proceso:** EP-50, EP-51. **UI:** CLI-02, CLI-04, OPS-04. **Tarea:** T11.

## Salida del incremento
Los RF P0 deben pasar sus AT originales, negativos de permisos y RNF aplicables. P1 solo con autorización. No confundir backend verificado con aceptación E2E. La tarea se registra en STATUS.md con commit, resultados y limitaciones.
