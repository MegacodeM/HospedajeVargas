# FASE 03B — Requerimientos funcionales, Gherkin y trazabilidad

**Proyecto:** Hospedaje Vargas (HV-2026)  
**Curso:** Arquitectura de Software  
**Fecha:** 9 de diciembre de 2026  
**Versión:** 1.0 — propuesta para aprobación; sin implementación ni resultados de pruebas.
**Ruta:** `docs/04-requerimientos-funcionales.md`

Antecedentes: [Fase 01](01-analisis-del-problema.md), [Fase 02](02-alcance-y-objetivos.md).
Paquete Fase 03: [actores y flujos](03-actores-y-flujos.md) · [RF y trazabilidad](04-requerimientos-funcionales.md) · [RNF](05-requerimientos-no-funcionales.md) · [reglas y decisiones](06-reglas-de-negocio.md).

## 0. Convenciones y fuente de verdad

40 RF: 38 P0, 2 P1. RF-006 y RF-040 son complementarios. Los detalles secundarios de historial/filtros de RF-013/RF-034 son P1; no condicionan la función P0. Recuperación de contraseña se mantiene P1 diferida (AF-20) y requiere especificación adicional aprobada con canal real; no implementar recuperación ficticia. Los requisitos concretan AF y CA de Fase 02 y OE de Fase 01. Los escenarios se identifican AT-RF-xxx y se redactan en Gherkin en español; son especificaciones, no scripts ejecutados. U = unitaria, I = integración, E = E2E, K = carga. Cada escenario tiene datos iniciales controlados, reloj de prueba y entorno aislado. Las fechas de ejemplo son sintéticas; fijar el reloj antes de los intervalos. Los tests de seguridad y concurrencia usan PostgreSQL real y, donde se indica, dos réplicas. La aprobación de DP es previa a la implementación. No duplicar estos RF en documentos posteriores; enlazarlos por ID.

**Norma general:** en todo RF protegido, precondición de identidad activa y permiso por recurso; si falla, no hay modificación. Validar entradas y persistir atómicamente; para consultas, no mutar datos salvo expiración explícita y mantenimiento de caché previstos. Respuestas: 400/422 validación, 401 sin sesión, 403/404 sin permiso, 409 conflicto de estado/solape, 5xx inesperado sin detalles internos; fijar contrato exacto en LLD. Guardar auditoría según RN-020. Los datos son de demostración.

## 1. Inventario por módulo

| Módulo | RF | P0 | P1 |
|---|---:|---:|---:|
| MOD-01 Identity (RF-001–RF-006) | 6 | 5 | 1 |
| MOD-02 Rooms (RF-007–RF-015) | 9 | 9 | 0 |
| MOD-03 Reservations (RF-016–RF-024) | 9 | 9 | 0 |
| MOD-04 Billing (RF-025–RF-029) | 5 | 5 | 0 |
| MOD-05 Notifications (RF-030–RF-031) | 2 | 2 | 0 |
| MOD-06 Reporting (RF-032–RF-035) | 4 | 4 | 0 |
| MOD-07 Website (RF-036–RF-040) | 5 | 4 | 1 |
| Total | 40 | 38 | 2 |

## 2. Especificación funcional y criterios Gherkin

### MOD-01 Identity

#### RF-001 — Registrar cliente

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

#### RF-002 — Autenticar usuario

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

#### RF-003 — Cerrar sesión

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

#### RF-004 — Gestionar cuentas y roles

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

#### RF-005 — Autorizar por rol y recurso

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

#### RF-006 — Actualizar perfil del cliente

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

### MOD-02 Rooms

#### RF-007 — Gestionar tipos de habitación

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

#### RF-008 — Gestionar habitaciones físicas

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

#### RF-009 — Publicar habitación y gestionar fotografías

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

#### RF-010 — Consultar catálogo y detalle público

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

#### RF-011 — Consultar tablero operativo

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

#### RF-012 — Asignar tareas de limpieza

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

#### RF-013 — Ejecutar limpieza y consultar tareas propias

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

#### RF-014 — Registrar incidencia de habitación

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

#### RF-015 — Gestionar mantenimiento y resolver incidencias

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

### MOD-03 Reservations

#### RF-016 — Buscar disponibilidad por fechas y capacidad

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

#### RF-017 — Crear reserva en línea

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

#### RF-018 — Registrar reserva de recepción y huésped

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

#### RF-019 — Confirmar reserva tras pago de prueba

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

#### RF-020 — Expirar reservas pendientes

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

#### RF-021 — Consultar reservas propias o autorizadas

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

#### RF-022 — Cancelar reserva o registrar no-show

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

#### RF-023 — Registrar check-in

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

#### RF-024 — Registrar check-out y generar tarea única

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

### MOD-04 Billing

#### RF-025 — Gestionar tarifa base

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

#### RF-026 — Gestionar tarifa festiva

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

#### RF-027 — Calcular cotización de estancia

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

#### RF-028 — Procesar pago simulado idempotente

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

#### RF-029 — Consultar pago y constancia interna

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

### MOD-05 Notifications

#### RF-030 — Generar notificaciones internas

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

#### RF-031 — Consultar y marcar avisos propios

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

### MOD-06 Reporting

#### RF-032 — Reportar ocupación por periodo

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

#### RF-033 — Reportar ingresos simulados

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

#### RF-034 — Reportar reservas por estado y canal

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

#### RF-035 — Registrar y consultar auditoría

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

### MOD-07 Website

#### RF-036 — Consultar contenido público del hospedaje

**Prioridad:** P0 · **Actor:** ACT-004,005 (público) · **Verificación:** I/E  
**Objetivos:** OE04 · **Capacidades:** AF-01 · **Reglas:** RN-019

**Comportamiento requerido:** Mostrar portada, nombre, descripción, servicios, contacto, políticas y catálogo publicado mediante contratos de módulos; datos demo señalados; si se incluye galería P1, solo contenido publicado.

```gherkin
# language: es
Característica: RF-036 Consultar contenido público del hospedaje
  Escenario: AT-RF-036 - criterio de aceptación
    Dado un contenido guardado y publicado por administrador
    Cuando un visitante abre el portal
    Entonces se muestran los datos públicos actuales
    Y no se incluye configuración interna ni PII
```

#### RF-037 — Editar portada e información general

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** I/E  
**Objetivos:** OE04 · **Capacidades:** AF-17 · **Reglas:** RN-019, RN-020

**Comportamiento requerido:** Editar título, descripción, nombre comercial e imagen de portada con validación; guardar en Website y almacenamiento persistente compartido; invalidar caché después de confirmar cambios.

```gherkin
# language: es
Característica: RF-037 Editar portada e información general
  Escenario: AT-RF-037 - criterio de aceptación
    Dado una portada publicada con título anterior
    Cuando el administrador guarda un título nuevo válido
    Entonces la página pública muestra el nuevo título después de guardar e invalidar caché
    Y una edición inválida conserva el contenido anterior
```

#### RF-038 — Administrar servicios y contacto

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** I/E  
**Objetivos:** OE04 · **Capacidades:** AF-17 · **Reglas:** RN-019, RN-020

**Comportamiento requerido:** Editar servicios, contacto y ubicación textual autorizados; publicar solo datos aprobados, sin inventar dirección ni afirmar servicios reales de caso simulado; validar entradas y enlaces.

```gherkin
# language: es
Característica: RF-038 Administrar servicios y contacto
  Escenario: AT-RF-038 - criterio de aceptación
    Dado un servicio publicado y un dato de contacto de demostración
    Cuando el administrador actualiza ambos con valores válidos
    Entonces se reflejan en el portal
    Y un enlace de protocolo ejecutable es rechazado
```

#### RF-039 — Administrar textos de políticas

**Prioridad:** P0 · **Actor:** ACT-001 · **Verificación:** I  
**Objetivos:** OE04, OE05 · **Capacidades:** AF-17 · **Reglas:** RN-003, RN-007, RN-009, RN-019, RN-020

**Comportamiento requerido:** Editar textos públicos consistentes con políticas ejecutables aprobadas; campos de horario, expiración y cancelación se generan de configuración vigente, no de texto libre. Cambiar reglas requiere aprobación/versionado; no alterar reservas existentes.

```gherkin
# language: es
Característica: RF-039 Administrar textos de políticas
  Escenario: AT-RF-039 - criterio de aceptación
    Dado una política ejecutable de cancelación aprobada
    Cuando el administrador guarda texto informativo y pretende cambiar el plazo operativo solo mediante texto
    Entonces se guarda solo texto permitido consistente con la regla o se rechaza
    Y la lógica de cancelación y política histórica de reservas no cambian
```

#### RF-040 — Administrar galería ampliada

**Prioridad:** P1 · **Actor:** ACT-001 · **Verificación:** I/E  
**Objetivos:** OE04 · **Capacidades:** AF-18 · **Reglas:** RN-019, RN-020

**Comportamiento requerido:** Agregar, ordenar, publicar y retirar imágenes autorizadas de galería, validar formato/tamaño y almacenamiento compartido; no borrar archivos todavía referenciados. Portada y foto por habitación siguen P0.

```gherkin
# language: es
Característica: RF-040 Administrar galería ampliada
  Escenario: AT-RF-040 - criterio de aceptación
    Dado dos imágenes de galería autorizadas y una no publicada
    Cuando el administrador reordena las dos publicadas
    Entonces el portal presenta el orden guardado
    Y la no publicada no aparece y la portada no se altera
```

## 3. Escenarios críticos adicionales (transversales)

Estos casos complementan los 40 criterios individuales; no sustituyen sus pruebas negativas. La verificación debe consultar el estado persistido, no solo el mensaje de pantalla.

```gherkin
# language: es
Característica: Integridad del ciclo hotelero
  Escenario: AT-X01 - carreras de expiración y pago entre dos réplicas
    Dado una reserva pendiente cuyo vencimiento es T y un reloj de servidor controlado
    Cuando a partir de T una réplica intenta confirmar pago y otra libera y reasigna el intervalo
    Entonces la reserva vencida no se confirma
    Y existe como máximo una asignación activa superpuesta para la habitación

  Escenario: AT-X02 - reserva válida contigua
    Dado una reserva activa del 10 al 12 de enero de 2027 y otra solicitud del 12 al 14
    Cuando el servidor procesa la segunda con capacidad y tarifa válidas y sin bloqueos
    Entonces la segunda puede ser aceptada
    Y las asignaciones no se solapan

  Escenario: AT-X03 - precio alterado entre cotización y reserva
    Dado que una cotización tiene total de 200 soles y la tarifa cambia antes de reservar
    Cuando el cliente solicita reservar aceptando el total anterior
    Entonces no se crea reserva con precio diferente sin consentimiento
    Y se informa la nueva cotización para nueva aceptación

  Escenario: AT-X04 - ingreso concurrente en una habitación
    Dado una reserva confirmada y habitación libre, limpia y operativa
    Cuando dos solicitudes de ingreso llegan simultáneamente
    Entonces existe una sola estancia iniciada y una marca original de ingreso
    Y una reserva distinta no puede ocupar esa habitación hasta la salida

  Escenario: AT-X05 - incidencia crítica y creación de reserva
    Dado una habitación elegible y una incidencia crítica que debe bloquearla
    Cuando se registra la incidencia a la vez que se intenta reservar fechas afectadas
    Entonces las operaciones se serializan por habitación
    Y si la reserva se creó primero se señala como afectada sin cancelarla silenciosamente
    Y si el bloqueo se creó primero se rechaza la nueva reserva

  Escenario: AT-X06 - fallo durante check-out
    Dado una estancia iniciada y un fallo inducido antes de persistir la tarea de limpieza
    Cuando se intenta cerrar la estancia
    Entonces se revierte la operación completa según la transacción acordada
    Y al reintentar con éxito existe una tarea única y la habitación queda pendiente de limpieza

  Escenario: AT-X07 - pago y cancelación concurrentes
    Dado una reserva pendiente vigente
    Cuando se intenta aprobar el pago a la vez que se cancela
    Entonces el estado final y el registro de pagos son consistentes con el orden confirmado
    Y si la cancelación ocurre después de un pago aprobado existe una única reversión simulada
    Y no hay reserva cancelada que conserve una asignación activa

  Escenario: AT-X08 - caché desactualizada o caída
    Dado una entrada antigua en caché y una habitación ya reservada en PostgreSQL
    Cuando otro usuario consulta y solicita la misma habitación en fechas solapadas
    Entonces la confirmación se rechaza independientemente de Redis
    Y las lecturas públicas pueden continuar desde PostgreSQL si Redis falla

  Escenario: AT-X09 - expiración sin actividad de usuario
    Dado una reserva pendiente vencida sin nuevas solicitudes del cliente
    Cuando se ejecuta el proceso de expiración en dos réplicas
    Entonces queda EXPIRADA y libera su asignación una sola vez
    Y el evento de expiración no se duplica

  Escenario: AT-X10 - salida anticipada y disponibilidad
    Dado una estancia iniciada para tres noches que termina antes de la salida prevista
    Cuando recepción registra la salida real
    Entonces termina la asignación activa y se generan las tareas necesarias una sola vez
    Y las noches futuras liberadas pueden reservarse sin cambiar el importe histórico
    Y no hay nuevo check-in mientras la habitación esté sucia

  Escenario: AT-X11 - no-show y cancelación tardía
    Dado una reserva confirmada sin ingreso y la fecha local posterior a la llegada prevista
    Cuando el cliente intenta cancelar y recepción registra no-show autorizado con motivo
    Entonces el cliente no puede cancelar fuera de política
    Y recepción puede cerrar la reserva como CANCELADA con motivo NO_SHOW y liberar fechas
    Y se aplica como máximo una reversión de prueba

  Escenario: AT-X12 - falla de publicación con dos réplicas
    Dado una portada vigente y una nueva imagen cuya persistencia falla
    Cuando el administrador solicita publicar la nueva portada
    Entonces la publicación vigente se conserva accesible desde ambas réplicas
    Y no queda una referencia a un archivo inexistente
```

## 4. Matriz de trazabilidad detallada

Cada fila enlaza RF con problema/objetivo (PE y OE tienen mismo número por definición de Fase 01), capacidad AF de Fase 02, reglas RN, atributos RNF, criterios de aceptación CA y prueba propuesta. Ver [RNF](05-requerimientos-no-funcionales.md) y [reglas](06-reglas-de-negocio.md). Todos los casos están pendientes de ejecución. No usar el número de RF como indicador de aprobación del docente.

| RF | PE/OE | AF | RN | RNF | CA | Prueba propuesta |
|---|---|---|---|---|---|---|
| RF-001 | PE04/OE04, PE05/OE05 | AF-03 | RN-001, RN-002, RN-020 | RNF-01, RNF-02 | CA-01, CA-06 | AT-RF-001 (I/E) |
| RF-002 | PE04/OE04, PE05/OE05 | AF-03 | RN-001, RN-002 | RNF-01, RNF-02 | CA-01, CA-06 | AT-RF-002 (I/E) |
| RF-003 | PE05/OE05 | AF-03 | RN-002 | RNF-01 | CA-06 | AT-RF-003 (I/E) |
| RF-004 | PE05/OE05 | AF-04 | RN-001, RN-002, RN-020 | RNF-01, RNF-02, RNF-15 | CA-06, CA-07 | AT-RF-004 (I) |
| RF-005 | PE05/OE05 | AF-03, AF-04 | RN-001, RN-011, RN-020 | RNF-01, RNF-02, RNF-11 | CA-06 | AT-RF-005 (I/E) |
| RF-006 | PE04/OE04, PE05/OE05 | AF-19 | RN-002, RN-011, RN-020 | RNF-01, RNF-02 | CA-06 | AT-RF-006 (I) |
| RF-007 | PE01/OE01, PE04/OE04 | AF-05 | RN-004, RN-020 | RNF-01, RNF-03 | CA-05, CA-07 | AT-RF-007 (I) |
| RF-008 | PE01/OE01, PE03/OE03 | AF-05, AF-13 | RN-004, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | CA-02, CA-04, CA-05 | AT-RF-008 (I) |
| RF-009 | PE04/OE04 | AF-05 | RN-004, RN-019, RN-020 | RNF-02, RNF-08, RNF-10 | CA-05 | AT-RF-009 (I/E) |
| RF-010 | PE01/OE01, PE04/OE04 | AF-01 | RN-004, RN-005, RN-019 | RNF-08, RNF-09, RNF-10 | CA-01, CA-05 | AT-RF-010 (I/E) |
| RF-011 | PE03/OE03 | AF-11, AF-12, AF-13 | RN-012, RN-014, RN-015, RN-016 | RNF-01, RNF-03, RNF-09 | CA-04 | AT-RF-011 (I/E) |
| RF-012 | PE03/OE03 | AF-12 | RN-013, RN-014, RN-020 | RNF-01, RNF-03 | CA-04, CA-06 | AT-RF-012 (I) |
| RF-013 | PE03/OE03 | AF-12, AF-19 | RN-011, RN-014, RN-016 | RNF-01, RNF-03, RNF-09 | CA-04, CA-06 | AT-RF-013 (I/E) |
| RF-014 | PE03/OE03 | AF-13 | RN-011, RN-015, RN-016, RN-020 | RNF-01, RNF-03, RNF-15 | CA-04, CA-06 | AT-RF-014 (I/E) |
| RF-015 | PE03/OE03 | AF-13 | RN-015, RN-016, RN-020 | RNF-01, RNF-03 | CA-04, CA-06 | AT-RF-015 (I) |
| RF-016 | PE01/OE01, PE04/OE04 | AF-02 | RN-003, RN-004, RN-005, RN-006, RN-015, RN-016 | RNF-03, RNF-04, RNF-05, RNF-07, RNF-10 | CA-01, CA-02 | AT-RF-016 (I/E/K) |
| RF-017 | PE01/OE01, PE05/OE05 | AF-07 | RN-003, RN-004, RN-005, RN-006, RN-007, RN-011, RN-020 | RNF-01, RNF-03, RNF-04 | CA-01, CA-02, CA-03 | AT-RF-017 (I/E) |
| RF-018 | PE01/OE01, PE03/OE03 | AF-07, AF-10 | RN-003, RN-004, RN-005, RN-006, RN-007, RN-010, RN-020 | RNF-01, RNF-02, RNF-03 | CA-01, CA-02, CA-04 | AT-RF-018 (I/E) |
| RF-019 | PE01/OE01, PE02/OE02 | AF-08 | RN-006, RN-007, RN-008, RN-017 | RNF-03, RNF-12 | CA-01, CA-03 | AT-RF-019 (I/E) |
| RF-020 | PE01/OE01, PE05/OE05 | AF-07, AF-08 | RN-006, RN-007, RN-008 | RNF-03, RNF-06, RNF-12 | CA-02, CA-03 | AT-RF-020 (I) |
| RF-021 | PE01/OE01, PE04/OE04, PE05/OE05 | AF-09 | RN-001, RN-010, RN-011, RN-020 | RNF-01, RNF-02, RNF-09 | CA-01, CA-06 | AT-RF-021 (I/E) |
| RF-022 | PE01/OE01, PE02/OE02 | AF-09 | RN-008, RN-009, RN-011, RN-020 | RNF-01, RNF-03 | CA-03, CA-06 | AT-RF-022 (I/E) |
| RF-023 | PE03/OE03 | AF-11 | RN-003, RN-012, RN-015, RN-016, RN-020 | RNF-01, RNF-03 | CA-04, CA-06 | AT-RF-023 (I/E) |
| RF-024 | PE03/OE03 | AF-11, AF-12 | RN-013, RN-014, RN-016, RN-017, RN-020 | RNF-03, RNF-12 | CA-04 | AT-RF-024 (I/E) |
| RF-025 | PE02/OE02 | AF-06 | RN-005, RN-020 | RNF-01, RNF-03 | CA-05, CA-07 | AT-RF-025 (U/I) |
| RF-026 | PE02/OE02 | AF-06 | RN-003, RN-005, RN-020 | RNF-01, RNF-03 | CA-05 | AT-RF-026 (U/I) |
| RF-027 | PE01/OE01, PE02/OE02 | AF-02, AF-06, AF-07 | RN-003, RN-004, RN-005 | RNF-03, RNF-04 | CA-01, CA-03, CA-05 | AT-RF-027 (U/I) |
| RF-028 | PE02/OE02, PE05/OE05 | AF-08 | RN-007, RN-008, RN-011, RN-020 | RNF-01, RNF-02, RNF-03 | CA-01, CA-03, CA-06 | AT-RF-028 (I/E) |
| RF-029 | PE02/OE02, PE04/OE04 | AF-08, AF-09 | RN-008, RN-011, RN-018 | RNF-01, RNF-02, RNF-09 | CA-03, CA-07 | AT-RF-029 (I/E) |
| RF-030 | PE03/OE03, PE04/OE04 | AF-14 | RN-013, RN-014, RN-015, RN-017 | RNF-03, RNF-12, RNF-15 | CA-01, CA-04 | AT-RF-030 (I) |
| RF-031 | PE03/OE03, PE04/OE04, PE05/OE05 | AF-14 | RN-011, RN-017 | RNF-01, RNF-02, RNF-09 | CA-06 | AT-RF-031 (I/E) |
| RF-032 | PE02/OE02, PE03/OE03 | AF-15 | RN-016, RN-018, RN-020 | RNF-01, RNF-07, RNF-12 | CA-07 | AT-RF-032 (U/I) |
| RF-033 | PE02/OE02 | AF-15 | RN-008, RN-018, RN-020 | RNF-01, RNF-07 | CA-07 | AT-RF-033 (U/I) |
| RF-034 | PE02/OE02, PE03/OE03 | AF-15 | RN-010, RN-018 | RNF-01, RNF-07 | CA-07 | AT-RF-034 (I) |
| RF-035 | PE05/OE05 | AF-16 | RN-001, RN-020 | RNF-01, RNF-02, RNF-15 | CA-06, CA-07 | AT-RF-035 (I) |
| RF-036 | PE04/OE04 | AF-01 | RN-019 | RNF-08, RNF-09, RNF-10 | CA-01, CA-05 | AT-RF-036 (I/E) |
| RF-037 | PE04/OE04 | AF-17 | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | CA-05 | AT-RF-037 (I/E) |
| RF-038 | PE04/OE04 | AF-17 | RN-019, RN-020 | RNF-01, RNF-02, RNF-10 | CA-05 | AT-RF-038 (I/E) |
| RF-039 | PE04/OE04, PE05/OE05 | AF-17 | RN-003, RN-007, RN-009, RN-019, RN-020 | RNF-01, RNF-10 | CA-05 | AT-RF-039 (I) |
| RF-040 | PE04/OE04 | AF-18 | RN-019, RN-020 | RNF-01, RNF-02, RNF-08, RNF-10 | CA-05 | AT-RF-040 (I/E) |

### 4.1. Cobertura de los CA de Fase 02

| Criterio | RF principales | Evidencia específica propuesta |
|---|---|---|
| CA-01 | RF-001,002,010,016,017,019,027,028,036 | E2E portal: búsqueda, login, reserva, pago y confirmación |
| CA-02 | RF-016,017,018,020 | AT-RF-017, AT-X01, AT-X02, AT-X05, consultas de invariantes BD |
| CA-03 | RF-019,020,022,025,027,028 | AT-X01, AT-X03, AT-X07, AT-X09, transacciones y reversión |
| CA-04 | RF-011–015,023,024 | AT-X04, AT-X06, AT-X10, E2E ingreso/salida/limpieza |
| CA-05 | RF-009,025,026,036–039 | E2E editar portada, catálogo y precio histórico; AT-X12 |
| CA-06 | RF-001–005,012–014,021,029,031,035 | Matriz de autorización y pruebas negativas de recurso |
| CA-07 | RF-032–035 | Seeds controlados y conciliación exacta |
| CA-08 | Todos P0 | RNF-11,12: compilación, suites y dependencias |
| CA-09 | RF-009,016,037,038 | RNF-04–08,10: caché, índices, comparación réplicas; AT-X08 |
| CA-10 | Todos P0 | RNF-05,06,07,08,13,14,15; CI/CD, k6, HTTPS/CDN, GitHub y evidencias |

### 4.2. Trazabilidad de las causas

| Causa hipotética (Fase 01) | Objetivo | RF principales |
|---|---|---|
| C01 (registros dispersos) | OE01 | RF-016–024,028,030 |
| C02 (disponibilidad/precio) | OE01,OE02 | RF-007–010,016,017,025–027 |
| C03 (recepción/limpieza) | OE03 | RF-011–015,023,024,030,031 |
| C04 (pagos/reportes) | OE02 | RF-019,022,025–029,032–035 |
| C05 (contenido web) | OE04 | RF-009,010,036–040 |
| C06 (permisos/trazabilidad) | OE05 | RF-001–006,035 y RNF-01,02,11,15 |
| Factor técnico transversal | OE06 | RNF-04–15 y criterios 03–16 de rúbrica |

### 4.3. Matriz de los 16 criterios del docente

| N.º | Criterio | Requisitos y documentos | Evidencia de aprobación requerida |
|---:|---|---|---|
| 1 | Problema y requerimientos | Fases 01–03, 40 RF, 15 RNF y 20 RN | Validación de hipótesis o declaración caso simulado, requisitos aprobados |
| 2 | Análisis y diseño | FL-01–05, RF, RN y trazabilidad | UML/BPMN TO-BE, AS-IS validado o hipotético, ER |
| 3 | Arquitectura HLD/LLD | RNF-03,06,07,11 | C4, ADR, LLD, contratos y pruebas de dependencia |
| 4 | SDD | RNF-11,12,14 | Constitución, spec/plan/tasks, commits y pruebas trazadas |
| 5 | Unitarias e integración | AT-RF y AT-X, RNF-03,12 | xUnit y Testcontainers, resultados reales |
| 6 | End to End | CA-01,04,05,06; RNF-12 | Playwright con portal y paneles reales |
| 7 | UI/UX | RF-010,016,021,036; FL-01–05; RNF-08,09 | Prototipos, responsive, teclado, flujos verificados |
| 8 | Escalabilidad frontend/backend | RNF-04,05,06,08 | CDN, división de rutas, Nginx y comparación 1 vs 2 réplicas |
| 9 | Escalabilidad BD | RNF-03,07 | Migraciones, GiST, índices, EXPLAIN ANALYZE y mediciones |
| 10 | Dominio, DNS y CDN | RNF-08,14 | DNS real, HTTPS, caché CDN de estáticos |
| 11 | Caché | RNF-10, AT-X08 | Redis hit/miss, invalidación y prueba de caída |
| 12 | CI/CD | RNF-12,14 | GitHub Actions exitoso y despliegue/health checks |
| 13 | Pruebas k6 | RNF-04,05,06,07 | Scripts, escenarios, métricas y resultados |
| 14 | Código/BD en GitHub | RNF-11,13,14 | Repositorio, migraciones, seeds y scripts sin secretos |
| 15 | Informe final | Todos; CA-08–10 | Informe con evidencias, fuentes, resultados y limitaciones |
| 16 | Presentación y dominio | FL-01–05 y CA-01–10 | Demo integral y justificación de decisiones |

Estado de la rúbrica: criterios 1 y 2 tienen avance documental, el 3 tiene decisiones preliminares, los demás están planificados. No se ha implementado ni probado el sistema. No se asignan puntajes sin ponderaciones del docente.

## 5. Puertas de entrega y dependencias de implementación (posteriores)

| Incremento | RF principales | Dependencia | Puerta verificable |
|---|---|---|---|
| I0 Base | RNF-11,14 | Especificaciones/arquitectura/BD aprobadas | Compila y migra DB vacía |
| I1 Identidad | RF-001–005 | I0 | Autorización por rol y recurso, sesión segura |
| I2 Inventario y tarifa | RF-007–011,025–027 | I1 | Catálogo y precios reales desde BD |
| I3 Reserva/pago | RF-016–022,028–029 | I2 | Concurrencia, expiración, cancelación y pago idempotente |
| I4 Recepción/limpieza | RF-012–015,023–024 | I3 | Salida con tarea única, limpieza y bloqueo |
| I5 Complementos P0 | RF-030–039 | I1–I4 | Avisos, reportes y edición del portal; integrar UI por incremento |
| I6 Calidad/entrega | RNF-01–15; P1 si hay tiempo | I1–I5 | Tests reales, k6, DNS/CDN, despliegue, informe y demo |

No marcar un incremento completo por existencia de archivos. Ejecutar pruebas afectadas, guardar resultados y actualizar STATUS.md en futuras fases. Revisar contratos y reglas antes de implementar. Los RF P1 solo se agregan cuando P0 y evidencias estén encaminados. No generar código todavía.
