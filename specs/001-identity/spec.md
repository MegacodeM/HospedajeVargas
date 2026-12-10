# Identity — Especificación SDD

**Proyecto:** HV-2026 · Fase 09 · 10/12/2026 · **Estado:** propuesta para revisión; sin implementación ni pruebas ejecutadas.

## Intención y alcance
Cuentas, roles, registro y autenticación; autorización global y sesiones persistentes.

No revelar existencia de cuenta ni permitir rol público. Desactivar trabajador con tarea en curso se rechaza; pendientes reasignadas previamente.

**Pantallas previstas:** AUTH-01/02, COM-01, ADM-02; CLI-05 solo P1. Las fichas y permisos exactos prevalecen sobre esta orientación.

## Fuente de verdad
[RF/Gherkin](../../docs/04-requerimientos-funcionales.md), [RN](../../docs/06-reglas-de-negocio.md), [RNF](../../docs/05-requerimientos-no-funcionales.md), [matriz LLD](../../docs/lld/05-trazabilidad-y-pendientes.md), [API](../../docs/lld/01-api-rest.md), [pantallas](../../docs/ui/04-trazabilidad.md), [decisiones](../../docs/sdd/01-auditoria-y-decisiones.md). No sustituir reglas originales por esta vista.

## Requerimientos y aceptación
Cada extracto conserva literalmente la descripción y escenario Gherkin del RF fuente. Los 12 AT-X se consultan en el original.

### RF-001 — Registrar cliente

**Prioridad:** P0 · **Actor:** ACT-005 · **Verificación:** I/E  
**Objetivos:** OE04, OE05 · **Capacidades:** AF-03 · **Reglas:** RN-001, RN-002, RN-020

**Comportamiento requerido:** Crear cuenta CUSTOMER con nombre, correo único normalizado y contraseña válida; nunca aceptar un rol enviado por el visitante. Conservar selección pública para el retorno a la reserva.

```gherkin
# language: es
Característica: RF-001 Registrar cliente
  Escenario: AT-RF-001 - criterio de aceptación
    Dado un visitante con correo no registrado y contraseña válida
    Cuando solicita el registro
    Entonces se crea exactamente una cuenta CUSTOMER sin privilegios de personal
    Y si repite el correo o intenta indicar ADMIN no obtiene una cuenta adicional ni privilegios
```

**Caso e historia:** CU-001 / HU-02. **RNF:** RNF-01, RNF-02. **API/proceso:** EP-01. **UI:** AUTH-02. **Tarea:** T05.

### RF-002 — Autenticar usuario

**Prioridad:** P0 · **Actor:** ACT-001–004 · **Verificación:** I/E  
**Objetivos:** OE04, OE05 · **Capacidades:** AF-03 · **Reglas:** RN-001, RN-002

**Comportamiento requerido:** Validar credenciales de una cuenta activa; crear sesión segura; redirigir personal a su panel y cliente al portal o retorno interno permitido. Error genérico ante credenciales inválidas.

```gherkin
# language: es
Característica: RF-002 Autenticar usuario
  Escenario: AT-RF-002 - criterio de aceptación
    Dado una cuenta CUSTOMER activa y otra desactivada
    Cuando intentan iniciar sesión con sus credenciales correctas
    Entonces solo la cuenta activa obtiene sesión y retorna al portal
    Y la cuenta desactivada no recibe sesión
```

**Caso e historia:** CU-002 / HU-02. **RNF:** RNF-01, RNF-02. **API/proceso:** EP-02, EP-03. **UI:** AUTH-01, CLI-05, COM-01. **Tarea:** T05.

### RF-003 — Cerrar sesión

**Prioridad:** P0 · **Actor:** ACT-001–004 · **Verificación:** I/E  
**Objetivos:** OE05 · **Capacidades:** AF-03 · **Reglas:** RN-002

**Comportamiento requerido:** Invalidar la sesión según el mecanismo definido y limpiar el estado de autenticación del frontend; una petición protegida con sesión cerrada debe rechazarse.

```gherkin
# language: es
Característica: RF-003 Cerrar sesión
  Escenario: AT-RF-003 - criterio de aceptación
    Dado una sesión válida
    Cuando el usuario cierra sesión y vuelve a solicitar un recurso privado con esa sesión
    Entonces la solicitud es rechazada con 401
    Y la navegación pública sigue disponible
```

**Caso e historia:** CU-003 / HU-02. **RNF:** RNF-01. **API/proceso:** EP-04. **UI:** COM-01. **Tarea:** T05.

### RF-004 — Gestionar cuentas y roles

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** I  
**Objetivos:** OE05 · **Capacidades:** AF-04 · **Reglas:** RN-001, RN-002, RN-020

**Comportamiento requerido:** ADMIN crea trabajadores, asigna un único rol permitido, activa/desactiva y administra estado de cuentas de clientes; no elimina historial ni desactiva el último administrador. No expone contraseñas. No desactivar ni cambiar el rol de un trabajador con tarea en curso sin cierre previo; reasignar las pendientes.

```gherkin
# language: es
Característica: RF-004 Gestionar cuentas y roles
  Escenario: AT-RF-004 - criterio de aceptación
    Dado un administrador activo y un recepcionista activo
    Cuando el administrador desactiva al recepcionista
    Entonces se impiden nuevos accesos y sesiones protegidas de esa cuenta
    Y un recepcionista no puede crear administradores y el último ADMIN no puede desactivarse
```

**Caso e historia:** CU-004 / HU-03. **RNF:** RNF-01, RNF-02, RNF-15. **API/proceso:** EP-05, EP-06, EP-07. **UI:** ADM-02, OPS-06. **Tarea:** T05.

### RF-005 — Autorizar por rol y recurso

**Prioridad:** P0 · **Actor:** ACT-001–004 · **Verificación:** I/E  
**Objetivos:** OE05 · **Capacidades:** AF-03, AF-04 · **Reglas:** RN-001, RN-011, RN-020

**Comportamiento requerido:** Aplicar permisos en cada endpoint protegido; validar propiedad de reserva o asignación de tarea cuando proceda; usar 401 si anónimo y 403 o 404 uniforme si no autorizado. No confiar en rol, usuario o importe proporcionado por frontend.

```gherkin
# language: es
Característica: RF-005 Autorizar por rol y recurso
  Escenario: AT-RF-005 - criterio de aceptación
    Dado dos clientes con reservas distintas y un trabajador con tarea propia
    Cuando el primer cliente consulta la reserva del segundo y el trabajador solicita una tarea ajena
    Entonces ninguno recibe datos ajenos ni modifica el recurso
    Y el dueño y el asignado sí pueden consultar sus recursos permitidos
```

**Caso e historia:** CU-005 / HU-03. **RNF:** RNF-01, RNF-02, RNF-11. **API/proceso:** EP-03, EP-68, Políticas LLD-03 en toda ruta. **UI:** AUTH-01, AUTH-02, CLI-05, COM-01. **Tarea:** T05.

### RF-006 — Actualizar perfil del cliente

**Prioridad:** P1 · **Actor:** ACT-004 · **Verificación:** I  
**Objetivos:** OE04, OE05 · **Capacidades:** AF-19 · **Reglas:** RN-002, RN-011, RN-020

**Comportamiento requerido:** Editar nombre y datos de contacto propios con validación. No permitir cambios de rol, correo de acceso ni credenciales mediante este formulario; recuperación segura de contraseña se difiere como P1 adicional fuera de estos 40 RF hasta contar con canal de recuperación.

```gherkin
# language: es
Característica: RF-006 Actualizar perfil del cliente
  Escenario: AT-RF-006 - criterio de aceptación
    Dado un cliente autenticado
    Cuando actualiza su nombre y envía también un rol privilegiado
    Entonces solo se aceptan los campos permitidos de perfil o se rechaza la petición inválida
    Y el rol permanece CUSTOMER
```

**Caso e historia:** CU-006 / HU-04. **RNF:** RNF-01, RNF-02. **API/proceso:** EP-08. **UI:** CLI-05. **Tarea:** T31.

## Salida del incremento
Los RF P0 deben pasar sus AT originales, negativos de permisos y RNF aplicables. P1 solo con autorización. No confundir backend verificado con aceptación E2E. La tarea se registra en STATUS.md con commit, resultados y limitaciones.
