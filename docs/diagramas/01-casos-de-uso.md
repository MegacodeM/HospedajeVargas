# FASE 04A — Especificación de 40 casos de uso

**Proyecto:** Hospedaje Vargas (HV-2026) · Fase 04 · 10/12/2026  
**Estado:** propuesta de modelado para revisión; no es implementación ni evidencia de pruebas.  
**Base normativa:** `docs/01-analisis-del-problema.md` a `docs/06-reglas-de-negocio.md` (sin cambios). RF/RNF/RN y DP conservan sus IDs. Si existe contradicción, detener el incremento y resolver mediante control de cambios. DP-01–10 pendientes de aprobación/comprobación. Un hospedaje, cinco actores, cuatro roles, siete módulos.

## Convenciones
CU-001 a CU-040 corresponden uno a uno a RF-001 a RF-040 para no perder cobertura. CU-019, CU-020 y CU-030 son comportamientos internos (no actores externos); CU-035 combina registro interno y consulta ADMIN. CU-005 es transversal. En todos los protegidos rige RF-005; ante error no se modifican datos de negocio salvo expiración prevista y auditoría. El detalle de reglas y Gherkin vive en los originales 04/05/06. No introducir endpoints ni clases de implementación aquí. Los flujos son TO-BE.

## Identity

### CU-001 — Registrar cliente

- **Objetivo:** Registrar cliente.
- **RF / prioridad:** RF-001 / P0
- **Actor:** ACT-005
- **Precondición:** Cuenta no existente; visitante anónimo.
- **Flujo principal:**
  1. Completa nombre, correo y contraseña.
  2. sistema normaliza y valida.
  3. registra solo CUSTOMER y conserva retorno interno.
- **Alternos/excepciones:** Correo repetido o contraseña inválida: rechazar; no aceptar rol privilegiado.
- **Postcondición:** Cuenta CUSTOMER única, sin reserva automática.
- **Trazabilidad:** RN-001, RN-002, RN-020; RNF-01, RNF-02; AT-RF-001 (I/E).

### CU-002 — Autenticar usuario

- **Objetivo:** Autenticar usuario.
- **RF / prioridad:** RF-002 / P0
- **Actor:** ACT-001–004
- **Precondición:** Cuenta activa y credenciales.
- **Flujo principal:**
  1. Envía credenciales.
  2. Identity verifica y emite sesión segura.
  3. dirige al panel o portal y retorno interno.
- **Alternos/excepciones:** Inactiva, credenciales erróneas o límite: mensaje genérico, sin sesión.
- **Postcondición:** Sesión revocable y rol verificado.
- **Trazabilidad:** RN-001, RN-002; RNF-01, RNF-02; AT-RF-002 (I/E).

### CU-003 — Cerrar sesión

- **Objetivo:** Cerrar sesión.
- **RF / prioridad:** RF-003 / P0
- **Actor:** ACT-001–004
- **Precondición:** Sesión válida.
- **Flujo principal:**
  1. Solicita salir.
  2. servidor revoca sesión.
  3. interfaz elimina estado privado.
- **Alternos/excepciones:** Reintento no restaura sesión; petición posterior protegida 401.
- **Postcondición:** Sesión invalidada en ambas réplicas.
- **Trazabilidad:** RN-002; RNF-01; AT-RF-003 (I/E).

### CU-004 — Gestionar cuentas y roles

- **Objetivo:** Gestionar cuentas y roles.
- **RF / prioridad:** RF-004 / P0
- **Actor:** ACT-001
- **Precondición:** ADMIN activo.
- **Flujo principal:**
  1. Selecciona cuenta o alta.
  2. valida rol, estado y tareas.
  3. crea/actualiza, revoca cuando proceda y audita.
- **Alternos/excepciones:** Último ADMIN o tarea en curso: rechazar; reasignar pendientes antes de desactivar.
- **Postcondición:** Cuenta actualizada, historial conservado.
- **Trazabilidad:** RN-001, RN-002, RN-020; RNF-01, RNF-02, RNF-15; AT-RF-004 (I).

### CU-005 — Autorizar por rol y recurso

- **Objetivo:** Autorizar por rol y recurso.
- **RF / prioridad:** RF-005 / P0
- **Actor:** ACT-001–004
- **Precondición:** Petición protegida.
- **Flujo principal:**
  1. Comprueba sesión activa.
  2. comprueba rol y propiedad/asignación.
  3. permite operación solo si cumple.
- **Alternos/excepciones:** Sin sesión 401; permiso insuficiente 403/404 uniforme; no mutación de negocio.
- **Postcondición:** Acceso autorizado o denegado sin fuga.
- **Trazabilidad:** RN-001, RN-011, RN-020; RNF-01, RNF-02, RNF-11; AT-RF-005 (I/E).

### CU-006 — Actualizar perfil del cliente

- **Objetivo:** Actualizar perfil del cliente.
- **RF / prioridad:** RF-006 / P1
- **Actor:** ACT-004
- **Precondición:** CUSTOMER propio.
- **Flujo principal:**
  1. Abre perfil.
  2. edita nombre/contacto.
  3. valida y persiste campos permitidos.
- **Alternos/excepciones:** Rol, correo de acceso o credencial no modificables; P1 diferible.
- **Postcondición:** Perfil propio actualizado.
- **Trazabilidad:** RN-002, RN-011, RN-020; RNF-01, RNF-02; AT-RF-006 (I).

## Rooms

### CU-007 — Gestionar tipos de habitación

- **Objetivo:** Gestionar tipos de habitación.
- **RF / prioridad:** RF-007 / P0
- **Actor:** ACT-001
- **Precondición:** ADMIN activo.
- **Flujo principal:**
  1. Introduce nombre, descripción y capacidad.
  2. valida unicidad y compromisos.
  3. guarda tipo o desactiva.
- **Alternos/excepciones:** Nombre repetido o cambio incompatible: rechazar.
- **Postcondición:** Tipo válido, histórico intacto.
- **Trazabilidad:** RN-004, RN-020; RNF-01, RNF-03; AT-RF-007 (I).

### CU-008 — Gestionar habitaciones físicas

- **Objetivo:** Gestionar habitaciones físicas.
- **RF / prioridad:** RF-008 / P0
- **Actor:** ACT-001
- **Precondición:** ADMIN; tipo válido.
- **Flujo principal:**
  1. Ingresa número, tipo, capacidad y estados iniciales.
  2. valida inventario y compromisos.
  3. guarda cambios.
- **Alternos/excepciones:** Número duplicado, reserva/ocupación/tarea incompatible: no desactivar ni reducir capacidad.
- **Postcondición:** Habitación física persistida.
- **Trazabilidad:** RN-004, RN-015, RN-016, RN-020; RNF-01, RNF-03; AT-RF-008 (I).

### CU-009 — Publicar habitación y gestionar fotografías

- **Objetivo:** Publicar habitación y gestionar fotografías.
- **RF / prioridad:** RF-009 / P0
- **Actor:** ACT-001
- **Precondición:** ADMIN; habitación existente.
- **Flujo principal:**
  1. Selecciona publicación y foto.
  2. valida formato, tamaño y derecho.
  3. persiste archivo compartido y referencia, invalida caché.
- **Alternos/excepciones:** Fallo de archivo conserva publicación; retirar no cancela reservas.
- **Postcondición:** Catálogo coherente y foto accesible.
- **Trazabilidad:** RN-004, RN-019, RN-020; RNF-02, RNF-08, RNF-10; AT-RF-009 (I/E).

### CU-010 — Consultar catálogo y detalle público

- **Objetivo:** Consultar catálogo y detalle público.
- **RF / prioridad:** RF-010 / P0
- **Actor:** ACT-004,005
- **Precondición:** Acceso público.
- **Flujo principal:**
  1. Abre catálogo.
  2. consulta inventario activo publicado.
  3. muestra descripción, capacidad, foto y precio orientativo.
- **Alternos/excepciones:** No publicado no visible; Redis caído consulta BD.
- **Postcondición:** Catálogo sin datos privados.
- **Trazabilidad:** RN-004, RN-005, RN-019; RNF-08, RNF-09, RNF-10; AT-RF-010 (I/E).

### CU-011 — Consultar tablero operativo

- **Objetivo:** Consultar tablero operativo.
- **RF / prioridad:** RF-011 / P0
- **Actor:** ACT-001,002
- **Precondición:** ADMIN o RECEPTIONIST.
- **Flujo principal:**
  1. Abre tablero.
  2. consulta estados independientes, agenda y tareas.
  3. muestra conflictos y próximas llegadas.
- **Alternos/excepciones:** Sin datos muestra vacío; no inferir disponibilidad futura del estado actual.
- **Postcondición:** Vista operativa sin modificar reservas.
- **Trazabilidad:** RN-012, RN-014, RN-015, RN-016; RNF-01, RNF-03, RNF-09; AT-RF-011 (I/E).

### CU-012 — Asignar tareas de limpieza

- **Objetivo:** Asignar tareas de limpieza.
- **RF / prioridad:** RF-012 / P0
- **Actor:** ACT-001,002
- **Precondición:** Tarea pendiente; trabajador activo.
- **Flujo principal:**
  1. Lista pendientes y prioridad.
  2. elige trabajador.
  3. valida asignación antes de inicio y persiste.
- **Alternos/excepciones:** Trabajador inactivo o tarea iniciada: rechazar; reintento no duplica.
- **Postcondición:** Tarea asignada/reasignada, aviso persistente.
- **Trazabilidad:** RN-013, RN-014, RN-020; RNF-01, RNF-03; AT-RF-012 (I).

### CU-013 — Ejecutar limpieza y consultar tareas propias

- **Objetivo:** Ejecutar limpieza y consultar tareas propias.
- **RF / prioridad:** RF-013 / P0
- **Actor:** ACT-003
- **Precondición:** HOUSEKEEPING; tarea propia.
- **Flujo principal:**
  1. Consulta tarea.
  2. inicia si habitación libre.
  3. realiza limpieza física y completa con marcas UTC.
- **Alternos/excepciones:** Tarea ajena, ocupada o sin inicio: rechazar; incidencia crítica no se desbloquea.
- **Postcondición:** Tarea completada y LIMPIA, operatividad independiente.
- **Trazabilidad:** RN-011, RN-014, RN-016; RNF-01, RNF-03, RNF-09; AT-RF-013 (I/E).

### CU-014 — Registrar incidencia de habitación

- **Objetivo:** Registrar incidencia de habitación.
- **RF / prioridad:** RF-014 / P0
- **Actor:** ACT-001,002,003
- **Precondición:** Personal autorizado; tarea propia si limpieza.
- **Flujo principal:**
  1. Describe incidencia y severidad.
  2. registra y, si crítica, serializa bloqueo.
  3. señala compromisos y genera aviso.
- **Alternos/excepciones:** Sin permiso rechazar; reserva previa afectada no se cancela automáticamente.
- **Postcondición:** Incidencia persistida; crítico impide nuevas asignaciones e ingreso.
- **Trazabilidad:** RN-011, RN-015, RN-016, RN-020; RNF-01, RNF-03, RNF-15; AT-RF-014 (I/E).

### CU-015 — Gestionar mantenimiento y resolver incidencias

- **Objetivo:** Gestionar mantenimiento y resolver incidencias.
- **RF / prioridad:** RF-015 / P0
- **Actor:** ACT-001
- **Precondición:** ADMIN; habitación válida.
- **Flujo principal:**
  1. Selecciona mantenimiento o incidencia.
  2. valida intervalos/inspección física y serializa.
  3. registra o cierra bloqueo.
- **Alternos/excepciones:** Planificado solapa compromiso: rechazar; otro bloqueo sigue vigente.
- **Postcondición:** Estado operativo derivado de bloqueos, historial conservado.
- **Trazabilidad:** RN-015, RN-016, RN-020; RNF-01, RNF-03; AT-RF-015 (I).

## Reservations

### CU-016 — Buscar disponibilidad por fechas y capacidad

- **Objetivo:** Buscar disponibilidad por fechas y capacidad.
- **RF / prioridad:** RF-016 / P0
- **Actor:** ACT-001,002,004,005
- **Precondición:** Fechas y capacidad válidas.
- **Flujo principal:**
  1. Recibe fechas y huéspedes.
  2. consulta PostgreSQL por intervalo, bloqueos y publicación según canal.
  3. calcula precio y alternativas.
- **Alternos/excepciones:** Sin disponibilidad muestra vacío; suciedad actual no excluye futuro; entrada hoy con ocupación vencida excluye.
- **Postcondición:** Resultados actuales sin garantía de asignación.
- **Trazabilidad:** RN-003, RN-004, RN-005, RN-006, RN-015, RN-016; RNF-03, RNF-04, RNF-05, RNF-07, RNF-10; AT-RF-016 (I/E/K).

### CU-017 — Crear reserva en línea

- **Objetivo:** Crear reserva en línea.
- **RF / prioridad:** RF-017 / P0
- **Actor:** ACT-004
- **Precondición:** CUSTOMER; cotización aceptada.
- **Flujo principal:**
  1. Revalida fechas, capacidad y precio.
  2. serializa habitación, expira pendientes pertinentes y comprueba exclusión.
  3. crea PENDIENTE con código y plazo.
- **Alternos/excepciones:** Precio cambia requiere consentimiento; conflicto 409; misma clave/contenido retorna previo.
- **Postcondición:** Asignación activa única, importe congelado.
- **Trazabilidad:** RN-003, RN-004, RN-005, RN-006, RN-007, RN-011, RN-020; RNF-01, RNF-03, RNF-04; AT-RF-017 (I/E).

### CU-018 — Registrar reserva de recepción y huésped

- **Objetivo:** Registrar reserva de recepción y huésped.
- **RF / prioridad:** RF-018 / P0
- **Actor:** ACT-001,002
- **Precondición:** ADMIN/RECEPTIONIST; datos mínimos y precio aceptado.
- **Flujo principal:**
  1. Registra canal y huésped.
  2. revalida precio e inventario.
  3. crea pendiente con mismo control transaccional.
- **Alternos/excepciones:** Sin disponibilidad o datos inválidos: corregir; no vincular por correo.
- **Postcondición:** Reserva de tercero sin cuenta obligatoria.
- **Trazabilidad:** RN-003, RN-004, RN-005, RN-006, RN-007, RN-010, RN-020; RNF-01, RNF-02, RNF-03; AT-RF-018 (I/E).

### CU-019 — Confirmar reserva tras pago de prueba

- **Objetivo:** Confirmar reserva tras pago de prueba.
- **RF / prioridad:** RF-019 / P0
- **Actor:** Sistema (MOD-03) por solicitud ACT-001,002,004
- **Precondición:** Pago simulado válido, pendiente vigente.
- **Flujo principal:**
  1. Reservations coordina Billing.
  2. bajo bloqueo confirma pago único y reserva en misma transacción.
  3. registra evento persistente.
- **Alternos/excepciones:** Vencida, cancelada o pago rechazado: no confirmar; reintento no duplica.
- **Postcondición:** CONFIRMADA y pago aprobado único.
- **Trazabilidad:** RN-006, RN-007, RN-008, RN-017; RNF-03, RNF-12; AT-RF-019 (I/E).

### CU-020 — Expirar reservas pendientes

- **Objetivo:** Expirar reservas pendientes.
- **RF / prioridad:** RF-020 / P0
- **Actor:** Sistema (MOD-03)
- **Precondición:** Pendiente vencida según reloj UTC.
- **Flujo principal:**
  1. Tarea periódica coordinada o acción bajo demanda.
  2. revalida estado y vencimiento.
  3. cambia a EXPIRADA y libera.
- **Alternos/excepciones:** Otra réplica ya procesó: sin efecto duplicado; vigente no expira.
- **Postcondición:** Intervalo libre y aviso deduplicable.
- **Trazabilidad:** RN-006, RN-007, RN-008; RNF-03, RNF-06, RNF-12; AT-RF-020 (I).

### CU-021 — Consultar reservas propias o autorizadas

- **Objetivo:** Consultar reservas propias o autorizadas.
- **RF / prioridad:** RF-021 / P0
- **Actor:** ACT-001,002,004
- **Precondición:** Personal autorizado o dueño.
- **Flujo principal:**
  1. Solicita listado/detalle.
  2. valida propiedad y filtros.
  3. muestra estado, vencimiento, código y precio.
- **Alternos/excepciones:** Ajena denegada; datos inexistentes no revelan privados.
- **Postcondición:** Consulta paginada sin cambios de negocio.
- **Trazabilidad:** RN-001, RN-010, RN-011, RN-020; RNF-01, RNF-02, RNF-09; AT-RF-021 (I/E).

### CU-022 — Cancelar reserva o registrar no-show

- **Objetivo:** Cancelar reserva o registrar no-show.
- **RF / prioridad:** RF-022 / P0
- **Actor:** ACT-001,002,004
- **Precondición:** Dueño/personal; estado cancelable.
- **Flujo principal:**
  1. Solicita cancelación o no-show permitido.
  2. valida política, hora, motivo y estado bajo bloqueo.
  3. libera y registra reversión única si aplica.
- **Alternos/excepciones:** Pendiente vencida expira; CHECK_IN/FINALIZADA no cancelables; excepción crítica solo ADMIN.
- **Postcondición:** CANCELADA y asignación liberada, historia intacta.
- **Trazabilidad:** RN-008, RN-009, RN-011, RN-020; RNF-01, RNF-03; AT-RF-022 (I/E).

### CU-023 — Registrar check-in

- **Objetivo:** Registrar check-in.
- **RF / prioridad:** RF-023 / P0
- **Actor:** ACT-001,002
- **Precondición:** Personal; reserva confirmada, identidad verificada.
- **Flujo principal:**
  1. Comprueba fecha/hora local.
  2. serializa habitación y valida libre/limpia/operativa.
  3. registra ingreso UTC y CHECK_IN.
- **Alternos/excepciones:** Fuera de horario, ocupada, sucia o bloqueada: no ingreso; repetición conserva marca.
- **Postcondición:** Una estancia activa y ocupación OCUPADA.
- **Trazabilidad:** RN-003, RN-012, RN-015, RN-016, RN-020; RNF-01, RNF-03; AT-RF-023 (I/E).

### CU-024 — Registrar check-out y generar tarea única

- **Objetivo:** Registrar check-out y generar tarea única.
- **RF / prioridad:** RF-024 / P0
- **Actor:** ACT-001,002
- **Precondición:** Personal; CHECK_IN.
- **Flujo principal:**
  1. Solicita salida efectiva.
  2. valida y coordina Reservations/Rooms.
  3. finaliza, libera, marca pendiente y crea tarea única atómicamente.
- **Alternos/excepciones:** Fallo al crear tarea: rollback total; repetición no duplica; salida tardía/anticipada sin ajuste.
- **Postcondición:** FINALIZADA, LIBRE, PENDIENTE y una tarea.
- **Trazabilidad:** RN-013, RN-014, RN-016, RN-017, RN-020; RNF-03, RNF-12; AT-RF-024 (I/E).

## Billing

### CU-025 — Gestionar tarifa base

- **Objetivo:** Gestionar tarifa base.
- **RF / prioridad:** RF-025 / P0
- **Actor:** ACT-001
- **Precondición:** ADMIN; tipo válido.
- **Flujo principal:**
  1. Introduce precio PEN positivo.
  2. valida dos decimales e historial.
  3. publica vigencia.
- **Alternos/excepciones:** Precio inválido rechazar; reserva histórica no recalcula.
- **Postcondición:** Tarifa base válida y auditable.
- **Trazabilidad:** RN-005, RN-020; RNF-01, RNF-03; AT-RF-025 (U/I).

### CU-026 — Gestionar tarifa festiva

- **Objetivo:** Gestionar tarifa festiva.
- **RF / prioridad:** RF-026 / P0
- **Actor:** ACT-001
- **Precondición:** ADMIN; tipo y fechas.
- **Flujo principal:**
  1. Define precio por noche festiva.
  2. valida rango semiabierto y no solape.
  3. guarda.
- **Alternos/excepciones:** Solape mismo tipo: rechazar; intervalos contiguos permitidos.
- **Postcondición:** Tarifa festiva vigente sin ambigüedad.
- **Trazabilidad:** RN-003, RN-005, RN-020; RNF-01, RNF-03; AT-RF-026 (U/I).

### CU-027 — Calcular cotización de estancia

- **Objetivo:** Calcular cotización de estancia.
- **RF / prioridad:** RF-027 / P0
- **Actor:** ACT-001,002,004,005
- **Precondición:** Fechas/tipo/capacidad válidos.
- **Flujo principal:**
  1. Obtiene tarifas vigentes.
  2. aplica especial por noche o base.
  3. suma decimal y devuelve desglose.
- **Alternos/excepciones:** Sin tarifa válida no cotizar; cambio antes de reservar exige nueva aceptación.
- **Postcondición:** Cotización PEN revalidable, sin bloqueo.
- **Trazabilidad:** RN-003, RN-004, RN-005; RNF-03, RNF-04; AT-RF-027 (U/I).

### CU-028 — Procesar pago simulado idempotente

- **Objetivo:** Procesar pago simulado idempotente.
- **RF / prioridad:** RF-028 / P0
- **Actor:** ACT-001,002,004
- **Precondición:** Personal o dueño; pendiente vigente.
- **Flujo principal:**
  1. Solicita simulación con clave.
  2. valida dueño/rol, monto guardado y reloj.
  3. coordina aprobación/confirmación o rechazo.
- **Alternos/excepciones:** Vencida no confirma; clave repetida retorna previo o conflicto por contenido diferente; rechazo reintenta con nueva clave.
- **Postcondición:** Intento registrado; máximo un aprobado.
- **Trazabilidad:** RN-007, RN-008, RN-011, RN-020; RNF-01, RNF-02, RNF-03; AT-RF-028 (I/E).

### CU-029 — Consultar pago y constancia interna

- **Objetivo:** Consultar pago y constancia interna.
- **RF / prioridad:** RF-029 / P0
- **Actor:** ACT-001,002,004
- **Precondición:** Personal o dueño autorizado.
- **Flujo principal:**
  1. Selecciona pago de reserva.
  2. valida permiso.
  3. presenta estado, importe, fecha y reversión si existe.
- **Alternos/excepciones:** Ajeno denegado; sin pago muestra estado sin constancia falsa.
- **Postcondición:** Constancia interna DEMOSTRACIÓN sin validez fiscal.
- **Trazabilidad:** RN-008, RN-011, RN-018; RNF-01, RNF-02, RNF-09; AT-RF-029 (I/E).

## Notifications

### CU-030 — Generar notificaciones internas

- **Objetivo:** Generar notificaciones internas.
- **RF / prioridad:** RF-030 / P0
- **Actor:** Sistema (MOD-05)
- **Precondición:** Evento persistente de operación confirmada.
- **Flujo principal:**
  1. Lee evento.
  2. determina destinatarios autorizados y contenido mínimo.
  3. registra una vez por evento/destinatario.
- **Alternos/excepciones:** Fallo reintenta de forma persistente; evento duplicado no duplica aviso.
- **Postcondición:** Aviso interno sin cambiar estado de negocio.
- **Trazabilidad:** RN-013, RN-014, RN-015, RN-017; RNF-03, RNF-12, RNF-15; AT-RF-030 (I).

### CU-031 — Consultar y marcar avisos propios

- **Objetivo:** Consultar y marcar avisos propios.
- **RF / prioridad:** RF-031 / P0
- **Actor:** ACT-001–004
- **Precondición:** Usuario activo; aviso propio.
- **Flujo principal:**
  1. Lista avisos.
  2. selecciona y marca leído.
  3. valida destinatario y persiste idempotente.
- **Alternos/excepciones:** Aviso ajeno denegado; repetición no altera otras filas.
- **Postcondición:** Aviso propio leído.
- **Trazabilidad:** RN-011, RN-017; RNF-01, RNF-02, RNF-09; AT-RF-031 (I/E).

## Reporting

### CU-032 — Reportar ocupación por periodo

- **Objetivo:** Reportar ocupación por periodo.
- **RF / prioridad:** RF-032 / P0
- **Actor:** ACT-001
- **Precondición:** ADMIN; periodo local cerrado.
- **Flujo principal:**
  1. Selecciona periodo.
  2. calcula noches efectivas y noches elegibles según RN-018.
  3. muestra conteos y porcentaje.
- **Alternos/excepciones:** Denominador cero N/D; fechas inválidas rechazar.
- **Postcondición:** Reporte de ocupación reproducible.
- **Trazabilidad:** RN-016, RN-018, RN-020; RNF-01, RNF-07, RNF-12; AT-RF-032 (U/I).

### CU-033 — Reportar ingresos simulados

- **Objetivo:** Reportar ingresos simulados.
- **RF / prioridad:** RF-033 / P0
- **Actor:** ACT-001
- **Precondición:** ADMIN; periodo local.
- **Flujo principal:**
  1. Consulta pagos aprobados y reversiones por fecha propia.
  2. suma bruto, reversiones, neto.
  3. etiqueta simulación.
- **Alternos/excepciones:** Neto puede ser negativo; no mezclar ingresos reales.
- **Postcondición:** Reporte conciliable con registros.
- **Trazabilidad:** RN-008, RN-018, RN-020; RNF-01, RNF-07; AT-RF-033 (U/I).

### CU-034 — Reportar reservas por estado y canal

- **Objetivo:** Reportar reservas por estado y canal.
- **RF / prioridad:** RF-034 / P0
- **Actor:** ACT-001
- **Precondición:** ADMIN; periodo válido.
- **Flujo principal:**
  1. Consulta reservas creadas.
  2. agrupa por estado actual y canal.
  3. presenta corte sin duplicar por pagos.
- **Alternos/excepciones:** Periodo sin registros muestra cero; filtros avanzados P1.
- **Postcondición:** Reporte de reservas reproducible.
- **Trazabilidad:** RN-010, RN-018; RNF-01, RNF-07; AT-RF-034 (I).

### CU-035 — Registrar y consultar auditoría

- **Objetivo:** Registrar y consultar auditoría.
- **RF / prioridad:** RF-035 / P0
- **Actor:** ACT-001 (consulta), sistema
- **Precondición:** Evento crítico o ADMIN activo.
- **Flujo principal:**
  1. Sistema registra actor, acción, recurso, resultado y correlación.
  2. ADMIN consulta por filtros.
  3. conserva historial.
- **Alternos/excepciones:** Otro rol denegado; sin secretos ni edición/borrado de auditoría.
- **Postcondición:** Registro persistente y consulta autorizada.
- **Trazabilidad:** RN-001, RN-020; RNF-01, RNF-02, RNF-15; AT-RF-035 (I).

## Website

### CU-036 — Consultar contenido público del hospedaje

- **Objetivo:** Consultar contenido público del hospedaje.
- **RF / prioridad:** RF-036 / P0
- **Actor:** ACT-004,005 (público)
- **Precondición:** Acceso público.
- **Flujo principal:**
  1. Solicita portada/servicios/contacto/políticas.
  2. consulta contenido publicado.
  3. muestra datos de demo y catálogo.
- **Alternos/excepciones:** Redis no disponible: BD; no mostrar borradores ni PII.
- **Postcondición:** Portal actualizado y público.
- **Trazabilidad:** RN-019; RNF-08, RNF-09, RNF-10; AT-RF-036 (I/E).

### CU-037 — Editar portada e información general

- **Objetivo:** Editar portada e información general.
- **RF / prioridad:** RF-037 / P0
- **Actor:** ACT-001
- **Precondición:** ADMIN; contenido vigente.
- **Flujo principal:**
  1. Edita portada/título/descripción.
  2. valida y persiste imagen compartida y referencia.
  3. confirma e invalida caché.
- **Alternos/excepciones:** Fallo de archivo conserva portada; fallo de invalidación reintento/TTL.
- **Postcondición:** Nueva portada publicada tras commit.
- **Trazabilidad:** RN-019, RN-020; RNF-01, RNF-02, RNF-10; AT-RF-037 (I/E).

### CU-038 — Administrar servicios y contacto

- **Objetivo:** Administrar servicios y contacto.
- **RF / prioridad:** RF-038 / P0
- **Actor:** ACT-001
- **Precondición:** ADMIN; datos autorizados.
- **Flujo principal:**
  1. Edita servicios y contacto.
  2. valida textos y enlaces.
  3. guarda y publica, invalida caché.
- **Alternos/excepciones:** Datos no autorizados o inválidos: rechazar; demo rotulada.
- **Postcondición:** Información pública consistente.
- **Trazabilidad:** RN-019, RN-020; RNF-01, RNF-02, RNF-10; AT-RF-038 (I/E).

### CU-039 — Administrar textos de políticas

- **Objetivo:** Administrar textos de políticas.
- **RF / prioridad:** RF-039 / P0
- **Actor:** ACT-001
- **Precondición:** ADMIN; política aprobada.
- **Flujo principal:**
  1. Edita texto compatible.
  2. sistema genera horarios/plazo de configuración vigente.
  3. guarda versión de publicación.
- **Alternos/excepciones:** Texto contradictorio o cambio de regla requiere aprobación previa.
- **Postcondición:** Política publicada coherente; reservas históricas intactas.
- **Trazabilidad:** RN-003, RN-007, RN-009, RN-019, RN-020; RNF-01, RNF-10; AT-RF-039 (I).

### CU-040 — Administrar galería ampliada

- **Objetivo:** Administrar galería ampliada.
- **RF / prioridad:** RF-040 / P1
- **Actor:** ACT-001
- **Precondición:** ADMIN; P1 aprobado.
- **Flujo principal:**
  1. Carga, ordena, publica o retira fotos.
  2. valida formato y tamaño.
  3. conserva referencias e invalida caché.
- **Alternos/excepciones:** Fallo conserva versión; archivo referenciado no se elimina.
- **Postcondición:** Galería ampliada consistente.
- **Trazabilidad:** RN-019, RN-020; RNF-01, RNF-02, RNF-08, RNF-10; AT-RF-040 (I/E).
