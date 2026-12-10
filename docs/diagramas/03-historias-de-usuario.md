# FASE 04C — Historias de usuario

**Proyecto:** Hospedaje Vargas (HV-2026) · Fase 04 · 10/12/2026  
**Estado:** propuesta de modelado para revisión; no es implementación ni evidencia de pruebas.  
**Base normativa:** `docs/01-analisis-del-problema.md` a `docs/06-reglas-de-negocio.md` (sin cambios). RF/RNF/RN y DP conservan sus IDs. Si existe contradicción, detener el incremento y resolver mediante control de cambios. DP-01–10 pendientes de aprobación/comprobación. Un hospedaje, cinco actores, cuatro roles, siete módulos.

## Convenciones
20 historias de usuario propuestas, agrupadas por resultado de negocio. No sustituyen los RF ni sus escenarios Gherkin: los AT originales son fuente de verdad. Los escenarios siguientes son resúmenes de aceptación para planificación SDD, no nuevos identificadores de prueba. Las historias con beneficiario humano pueden activar una operación interna; no añaden actores al sistema. P1 solo HU-04/HU-20; funcionalidades secundarias siguen P1 según Fase 03.

### HU-01 — Conocer el hospedaje, catálogo y disponibilidad

**Como** Visitante, **quiero** conocer el hospedaje, catálogo y disponibilidad, **para** planificar mi estancia sin registrarme.

- Prioridad: P0.
- RF/CU: RF-010/CU-010, RF-016/CU-016, RF-027/CU-027, RF-036/CU-036.
- RN: RN-003, RN-004, RN-005, RN-006, RN-015, RN-016, RN-019.
- RNF: RNF-03, RNF-04, RNF-05, RNF-07, RNF-08, RNF-09, RNF-10.
- Verificación: AT-RF-010, AT-RF-016, AT-RF-027, AT-RF-036, AT-X08.

```gherkin
# language: es
Característica: HU-01
  Escenario: Aceptación resumida
    Dado inventario publicado y otro no publicado
    Cuando consulto fechas y capacidad
    Entonces solo recibo opciones públicas elegibles y un precio revalidable, sin crear reserva
```

### HU-02 — Crear una cuenta de cliente y autenticarme o salir

**Como** Visitante y usuario registrado, **quiero** crear una cuenta de cliente y autenticarme o salir, **para** acceder a mi portal o panel de forma segura.

- Prioridad: P0.
- RF/CU: RF-001/CU-001, RF-002/CU-002, RF-003/CU-003.
- RN: RN-001, RN-002, RN-020.
- RNF: RNF-01, RNF-02.
- Verificación: AT-RF-001, AT-RF-002, AT-RF-003.

```gherkin
# language: es
Característica: HU-02
  Escenario: Aceptación resumida
    Dado una cuenta activa y otra inactiva
    Cuando intento autenticación y cierro la sesión válida
    Entonces solo la activa entra y su sesión cerrada deja de autorizar
```

### HU-03 — Administrar las cuentas y roles del personal

**Como** Administrador, **quiero** administrar las cuentas y roles del personal, **para** evitar accesos indebidos y mantener continuidad de las tareas.

- Prioridad: P0.
- RF/CU: RF-004/CU-004, RF-005/CU-005.
- RN: RN-001, RN-002, RN-011, RN-020.
- RNF: RNF-01, RNF-02, RNF-11, RNF-15.
- Verificación: AT-RF-004, AT-RF-005.

```gherkin
# language: es
Característica: HU-03
  Escenario: Aceptación resumida
    Dado el último ADMIN activo y un trabajador en tarea iniciada
    Cuando intento desactivar una cuenta incompatible
    Entonces se rechaza y se preservan las tareas y permisos
```

### HU-04 — Editar mis datos de contacto

**Como** Cliente, **quiero** editar mis datos de contacto, **para** mantener mi perfil actualizado sin cambiar privilegios.

- Prioridad: P1.
- RF/CU: RF-006/CU-006.
- RN: RN-002, RN-011, RN-020.
- RNF: RNF-01, RNF-02.
- Verificación: AT-RF-006.

```gherkin
# language: es
Característica: HU-04
  Escenario: Aceptación resumida
    Dado mi sesión de cliente
    Cuando actualizo mi nombre e intento cambiar rol
    Entonces el rol se conserva y solo se aceptan campos permitidos
```

### HU-05 — Administrar tipos y habitaciones físicas

**Como** Administrador, **quiero** administrar tipos y habitaciones físicas, **para** mantener inventario válido sin romper reservas existentes.

- Prioridad: P0.
- RF/CU: RF-007/CU-007, RF-008/CU-008.
- RN: RN-004, RN-015, RN-016, RN-020.
- RNF: RNF-01, RNF-03.
- Verificación: AT-RF-007, AT-RF-008.

```gherkin
# language: es
Característica: HU-05
  Escenario: Aceptación resumida
    Dado una habitación con compromiso activo
    Cuando intento desactivarla o reducir capacidad incompatible
    Entonces se rechaza y el compromiso permanece
```

### HU-06 — Publicar habitaciones y su fotografía

**Como** Administrador, **quiero** publicar habitaciones y su fotografía, **para** mostrar opciones reales del inventario de demostración.

- Prioridad: P0.
- RF/CU: RF-009/CU-009.
- RN: RN-004, RN-019, RN-020.
- RNF: RNF-02, RNF-08, RNF-10.
- Verificación: AT-RF-009, AT-X08.

```gherkin
# language: es
Característica: HU-06
  Escenario: Aceptación resumida
    Dado una habitación activa publicada
    Cuando retiro su publicación
    Entonces deja de ofrecerse al portal y no se cancelan sus reservas existentes
```

### HU-07 — Crear una reserva web con precio aceptado

**Como** Cliente, **quiero** crear una reserva web con precio aceptado, **para** asegurar una habitación para mis fechas.

- Prioridad: P0.
- RF/CU: RF-017/CU-017.
- RN: RN-003, RN-004, RN-005, RN-006, RN-007, RN-011, RN-020.
- RNF: RNF-01, RNF-03, RNF-04.
- Verificación: AT-RF-017, AT-X01, AT-X02, AT-X03, AT-X05.

```gherkin
# language: es
Característica: HU-07
  Escenario: Aceptación resumida
    Dado una habitación elegible y dos solicitudes concurrentes solapadas
    Cuando se procesan
    Entonces solo una obtiene asignación y la otra recibe 409
```

### HU-08 — Registrar reservas presenciales o telefónicas para terceros

**Como** Recepcionista, **quiero** registrar reservas presenciales o telefónicas para terceros, **para** usar el mismo inventario sin crear cuentas innecesarias.

- Prioridad: P0.
- RF/CU: RF-018/CU-018.
- RN: RN-003, RN-004, RN-005, RN-006, RN-007, RN-010, RN-020.
- RNF: RNF-01, RNF-02, RNF-03.
- Verificación: AT-RF-018, AT-X02, AT-X03, AT-X05.

```gherkin
# language: es
Característica: HU-08
  Escenario: Aceptación resumida
    Dado un tercero sin cuenta
    Cuando registro sus datos mínimos y cotización aceptada
    Entonces se crea una reserva pendiente del mismo inventario, sin vincular por correo
```

### HU-09 — Simular el pago y consultar su constancia

**Como** Cliente o recepcionista, **quiero** simular el pago y consultar su constancia, **para** confirmar una reserva vigente sin pagos reales.

- Prioridad: P0.
- RF/CU: RF-019/CU-019, RF-028/CU-028, RF-029/CU-029.
- RN: RN-006, RN-007, RN-008, RN-011, RN-017, RN-018, RN-020.
- RNF: RNF-01, RNF-02, RNF-03, RNF-09, RNF-12.
- Verificación: AT-RF-019, AT-RF-028, AT-RF-029, AT-X01, AT-X07.

```gherkin
# language: es
Característica: HU-09
  Escenario: Aceptación resumida
    Dado una pendiente vigente
    Cuando dos solicitudes intentan aprobar el pago
    Entonces se conserva como máximo un aprobado y una confirmación
    constancia DEMOSTRACIÓN
```

### HU-10 — Que caduque una reserva impaga en plazo

**Como** Cliente (beneficiario), **quiero** que caduque una reserva impaga en plazo, **para** no mantener bloqueadas habitaciones indebidamente.

- Prioridad: P0.
- RF/CU: RF-020/CU-020.
- RN: RN-006, RN-007, RN-008.
- RNF: RNF-03, RNF-06, RNF-12.
- Verificación: AT-RF-020, AT-X01, AT-X09.

```gherkin
# language: es
Característica: HU-10
  Escenario: Aceptación resumida
    Dado una pendiente vencida sin actividad
    Cuando dos réplicas ejecutan expiración
    Entonces se libera una sola vez y no puede reactivarse
```

### HU-11 — Consultar y gestionar reservas autorizadas

**Como** Cliente y recepción, **quiero** consultar y gestionar reservas autorizadas, **para** conocer el estado y liberar fechas según política.

- Prioridad: P0.
- RF/CU: RF-021/CU-021, RF-022/CU-022.
- RN: RN-001, RN-008, RN-009, RN-010, RN-011, RN-020.
- RNF: RNF-01, RNF-02, RNF-03, RNF-09.
- Verificación: AT-RF-021, AT-RF-022, AT-X07, AT-X11.

```gherkin
# language: es
Característica: HU-11
  Escenario: Aceptación resumida
    Dado una confirmada sin ingreso y fecha local posterior a llegada
    Cuando cliente cancela y recepción registra no-show
    Entonces solo la acción autorizada se aplica con motivo y reversión única si corresponde
```

### HU-12 — Definir tarifas base y festivas

**Como** Administrador, **quiero** definir tarifas base y festivas, **para** cotizar noches de forma consistente.

- Prioridad: P0.
- RF/CU: RF-025/CU-025, RF-026/CU-026.
- RN: RN-003, RN-005, RN-020.
- RNF: RNF-01, RNF-03.
- Verificación: AT-RF-025, AT-RF-026, AT-X03.

```gherkin
# language: es
Característica: HU-12
  Escenario: Aceptación resumida
    Dado un intervalo festivo registrado
    Cuando intento otro que se solapa para el mismo tipo
    Entonces se rechaza
    una reserva anterior conserva su precio
```

### HU-13 — Ver la agenda y registrar un ingreso válido

**Como** Recepcionista, **quiero** ver la agenda y registrar un ingreso válido, **para** evitar doble ocupación y recibir huéspedes en habitaciones preparadas.

- Prioridad: P0.
- RF/CU: RF-011/CU-011, RF-023/CU-023.
- RN: RN-003, RN-012, RN-014, RN-015, RN-016, RN-020.
- RNF: RNF-01, RNF-03, RNF-09.
- Verificación: AT-RF-011, AT-RF-023, AT-X04.

```gherkin
# language: es
Característica: HU-13
  Escenario: Aceptación resumida
    Dado una reserva confirmada y habitación sucia o bloqueada
    Cuando registro ingreso
    Entonces se rechaza sin iniciar estancia
    si preparada y válida, registra una sola
```

### HU-14 — Registrar la salida y asignar limpieza

**Como** Recepcionista, **quiero** registrar la salida y asignar limpieza, **para** liberar la habitación y entregar una tarea única al trabajador.

- Prioridad: P0.
- RF/CU: RF-024/CU-024, RF-012/CU-012.
- RN: RN-013, RN-014, RN-016, RN-017, RN-020.
- RNF: RNF-01, RNF-03, RNF-12.
- Verificación: AT-RF-024, AT-RF-012, AT-X06, AT-X10.

```gherkin
# language: es
Característica: HU-14
  Escenario: Aceptación resumida
    Dado una estancia iniciada
    Cuando registro salida y repito la solicitud
    Entonces se finaliza una sola vez y existe una única tarea pendiente asignable
```

### HU-15 — Consultar e iniciar/finalizar mi tarea

**Como** Personal de limpieza, **quiero** consultar e iniciar/finalizar mi tarea, **para** dejar constancia del trabajo físico realizado.

- Prioridad: P0.
- RF/CU: RF-013/CU-013.
- RN: RN-011, RN-014, RN-016.
- RNF: RNF-01, RNF-03, RNF-09.
- Verificación: AT-RF-013.

```gherkin
# language: es
Característica: HU-15
  Escenario: Aceptación resumida
    Dado una tarea propia asignada y una ajena
    Cuando inicio y completo la propia
    Entonces se registran marcas UTC y la ajena se deniega
    no se elimina ningún bloqueo crítico
```

### HU-16 — Reportar incidencias y resolver bloqueos autorizados

**Como** Personal de limpieza y administrador, **quiero** reportar incidencias y resolver bloqueos autorizados, **para** evitar ingresos inseguros sin perder reservas existentes.

- Prioridad: P0.
- RF/CU: RF-014/CU-014, RF-015/CU-015.
- RN: RN-011, RN-015, RN-016, RN-020.
- RNF: RNF-01, RNF-03, RNF-15.
- Verificación: AT-RF-014, AT-RF-015, AT-X05.

```gherkin
# language: es
Característica: HU-16
  Escenario: Aceptación resumida
    Dado un incidente crítico concurrente con reserva
    Cuando se registran
    Entonces se serializan por habitación, se impide nueva asignación si el bloqueo precede y se señala la reserva previa sin cancelarla
```

### HU-17 — Recibir y consultar avisos propios

**Como** Usuario autenticado (beneficiario), **quiero** recibir y consultar avisos propios, **para** conocer cambios relevantes sin exposición de datos.

- Prioridad: P0.
- RF/CU: RF-030/CU-030, RF-031/CU-031.
- RN: RN-011, RN-013, RN-014, RN-015, RN-017.
- RNF: RNF-01, RNF-02, RNF-03, RNF-09, RNF-12, RNF-15.
- Verificación: AT-RF-030, AT-RF-031.

```gherkin
# language: es
Característica: HU-17
  Escenario: Aceptación resumida
    Dado un evento persistente duplicado
    Cuando se procesa y el destinatario marca leído
    Entonces solo existe un aviso propio y no se revela PII a limpieza
```

### HU-18 — Consultar ocupación, ingresos simulados, reservas y auditoría

**Como** Administrador, **quiero** consultar ocupación, ingresos simulados, reservas y auditoría, **para** supervisar con datos verificables.

- Prioridad: P0.
- RF/CU: RF-032/CU-032, RF-033/CU-033, RF-034/CU-034, RF-035/CU-035.
- RN: RN-001, RN-008, RN-010, RN-016, RN-018, RN-020.
- RNF: RNF-01, RNF-02, RNF-07, RNF-12, RNF-15.
- Verificación: AT-RF-032, AT-RF-033, AT-RF-034, AT-RF-035.

```gherkin
# language: es
Característica: HU-18
  Escenario: Aceptación resumida
    Dado cuatro habitación-noches elegibles y una ocupada
    Cuando consulto ocupación cerrada
    Entonces se muestra 25 %
    ingresos y auditoría se verifican con registros independientes
```

### HU-19 — Editar portada, servicios, contacto y textos de políticas

**Como** Administrador, **quiero** editar portada, servicios, contacto y textos de políticas, **para** actualizar el sitio sin modificar código.

- Prioridad: P0.
- RF/CU: RF-037/CU-037, RF-038/CU-038, RF-039/CU-039.
- RN: RN-003, RN-007, RN-009, RN-019, RN-020.
- RNF: RNF-01, RNF-02, RNF-10.
- Verificación: AT-RF-037, AT-RF-038, AT-RF-039, AT-X08, AT-X12.

```gherkin
# language: es
Característica: HU-19
  Escenario: Aceptación resumida
    Dado una portada vigente
    Cuando guardo datos válidos y la imagen persiste
    Entonces la versión se publica e invalida caché
    texto libre no altera reglas ejecutables
```

### HU-20 — Organizar la galería ampliada

**Como** Administrador, **quiero** organizar la galería ampliada, **para** mejorar el contenido visual cuando exista tiempo.

- Prioridad: P1.
- RF/CU: RF-040/CU-040.
- RN: RN-019, RN-020.
- RNF: RNF-01, RNF-02, RNF-08, RNF-10.
- Verificación: AT-RF-040, AT-X12.

```gherkin
# language: es
Característica: HU-20
  Escenario: Aceptación resumida
    Dado imágenes autorizadas y un archivo referenciado
    Cuando ordeno o retiro fotos
    Entonces solo se publica contenido válido y no se elimina un archivo aún referenciado
```
