# Reporting — Especificación SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

## Intención y alcance
Ocupación histórica, ingresos simulados, reservas y auditoría.

No calcular desde estados actuales solamente, ni inventar KPIs; H-04/H-06 y corte histórico aprobados antes del informe.

**Pantallas previstas:** ADM-06 y ADM-01 indicadores respaldados. Las fichas y permisos exactos prevalecen sobre esta orientación.

## Fuente de verdad
[RF/Gherkin](../../docs/04-requerimientos-funcionales.md), [RN](../../docs/06-reglas-de-negocio.md), [RNF](../../docs/05-requerimientos-no-funcionales.md), [matriz LLD](../../docs/lld/05-trazabilidad-y-pendientes.md), [API](../../docs/lld/01-api-rest.md), [pantallas](../../docs/ui/04-trazabilidad.md), [decisiones](../../docs/sdd/01-auditoria-y-decisiones.md). No sustituir reglas originales por esta vista.

## Requerimientos y aceptación
Cada extracto conserva literalmente la descripción y escenario Gherkin del RF fuente. Los 12 AT-X se consultan en el original.

### RF-032 — Reportar ocupación por periodo

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** U/I  
**Objetivos:** OE02, OE03 · **Capacidades:** AF-15 · **Reglas:** RN-016, RN-018, RN-020

**Comportamiento requerido:** Calcular noches efectivamente ocupadas y noches operativas disponibles de un periodo cerrado por fecha local, según RN-018; devolver conteos, fórmula, porcentaje y periodo; indicar N/D si denominador cero. No confundir con reservas futuras.

```gherkin
# language: es
Característica: RF-032 Reportar ocupación por periodo
  Escenario: AT-RF-032 - criterio de aceptación
    Dado dos habitaciones operativas durante dos noches y una noche efectivamente ocupada
    Cuando el administrador consulta ese periodo cerrado
    Entonces el numerador es 1 y denominador 4
    Y la ocupación es 25 por ciento
```

**Caso e historia:** CU-032 / HU-18. **RNF:** RNF-01, RNF-07, RNF-12. **API/proceso:** EP-54. **UI:** ADM-01, ADM-06. **Tarea:** T18.

### RF-033 — Reportar ingresos simulados

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** U/I  
**Objetivos:** OE02 · **Capacidades:** AF-15 · **Reglas:** RN-008, RN-018, RN-020

**Comportamiento requerido:** Sumar pagos de prueba aprobados por fecha local de registro y restar reversiones por su propia fecha; presentar bruto, reversión y neto en PEN, separados de cualquier ingreso real inexistente.

```gherkin
# language: es
Característica: RF-033 Reportar ingresos simulados
  Escenario: AT-RF-033 - criterio de aceptación
    Dado pagos simulados de S/ 200 y S/ 100 y una reversión de S/ 100 dentro del periodo
    Cuando se genera reporte
    Entonces bruto es S/ 300, reversión S/ 100 y neto S/ 200
    Y se identifica como ingresos simulados
```

**Caso e historia:** CU-033 / HU-18. **RNF:** RNF-01, RNF-07. **API/proceso:** EP-55. **UI:** ADM-01, ADM-06. **Tarea:** T18.

### RF-034 — Reportar reservas por estado y canal

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** I  
**Objetivos:** OE02, OE03 · **Capacidades:** AF-15 · **Reglas:** RN-010, RN-018

**Comportamiento requerido:** Contar reservas creadas en intervalo local seleccionado, agrupadas por estado actual y canal; no duplicar por joins con pagos; mostrar filtros y fecha de corte. Reportes secundarios avanzados P1.

```gherkin
# language: es
Característica: RF-034 Reportar reservas por estado y canal
  Escenario: AT-RF-034 - criterio de aceptación
    Dado tres reservas creadas dentro del periodo, una con dos intentos de pago
    Cuando el administrador consulta resumen
    Entonces se contabilizan tres reservas únicas
    Y la suma de grupos por estado coincide con el total
```

**Caso e historia:** CU-034 / HU-18. **RNF:** RNF-01, RNF-07. **API/proceso:** EP-56. **UI:** ADM-01, ADM-06. **Tarea:** T18.

### RF-035 — Registrar y consultar auditoría

**Prioridad:** P0 · **Actor:** ACT-001 (consulta), sistema · **Verificación:** I  
**Objetivos:** OE05 · **Capacidades:** AF-16 · **Reglas:** RN-001, RN-020

**Comportamiento requerido:** Persistir auditoría de operaciones críticas (actor/rol, acción, recurso, fecha UTC, resultado, correlación) sin contraseñas, tokens ni documento completo. Solo ADMIN consulta; no editar/borrar desde UI.

```gherkin
# language: es
Característica: RF-035 Registrar y consultar auditoría
  Escenario: AT-RF-035 - criterio de aceptación
    Dado una modificación de tarifa autorizada y un acceso indebido rechazado
    Cuando se consultan registros por administrador
    Entonces ambos eventos tienen resultado y correlación
    Y no contienen secretos y recepción no puede consultar auditoría global
```

**Caso e historia:** CU-035 / HU-18. **RNF:** RNF-01, RNF-02, RNF-15. **API/proceso:** EP-57, AppendAudit interno + GET. **UI:** ADM-06. **Tarea:** T18.

## Salida del incremento
Los RF P0 deben pasar sus AT originales, negativos de permisos y RNF aplicables. P1 solo con autorización. No confundir backend verificado con aceptación E2E. La tarea se registra en STATUS.md con commit, resultados y limitaciones.
