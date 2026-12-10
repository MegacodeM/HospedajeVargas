# UI-02 — Navegación y pantallas
**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 08** · 10/12/2026 · **Estado:** diseño propuesto, no código ni pruebas ejecutadas.

`{panel}` se sustituye por `admin` o `receptionist`; no es ruta literal. Las rutas UI son propuestas, no nuevas rutas REST. Público permite todos; anónimo solo sin sesión. El cliente permanece dentro de PublicLayout con header de cuenta. ADMIN puede realizar las operaciones de recepción, no las acciones propias de HOUSEKEEPING. Guardas visuales no sustituyen autorización del servidor. Acciones P1 no se muestran si diferidas. Las fichas especifican vistas/estados; 32 fichas no equivalen a 32 páginas independientes (pestañas y modales reutilizables).
## Menús
- Visitante: Inicio, Habitaciones, Servicios, Nosotros, Contacto, Iniciar sesión, Reservar. Galería si P1 y publicada; políticas pie de página. Reservar invita a elegir habitación/fechas.
- Cliente: mismo header + Mis reservas, avisos, menú cuenta/cerrar sesión; perfil P1. Sin sidebar.
- ADMIN: Inicio, Usuarios, Tipos, Habitaciones, Tarifas, Operaciones/Reservas/Limpieza/Incidencias, Reportes/Auditoría, Página web; salir.
- RECEPTIONIST: Inicio/agenda, disponibilidad, reservas, ingreso/salida dentro de detalle, asignación de limpieza, incidencias, avisos; salir. No tarifas editables, usuarios, reportes globales ni Website.
- HOUSEKEEPING: Mis tareas, avisos, salir. Detalle y registrar incidencia desde la tarea. No tablero global, huéspedes, pagos ni reportes.
## Catálogo de pantallas
| ID | Pantalla | Ruta | Acceso | Prioridad |
|---|---|---|---|---|
| PUB-01 | Inicio del hospedaje | `/` | Público | P0 |
| PUB-02 | Catálogo y resultados | `/habitaciones` | Público | P0 |
| PUB-03 | Detalle de habitación | `/habitaciones/:id` | Público | P0 |
| PUB-04 | Servicios, nosotros, contacto y políticas | `/#servicios, /#nosotros, /#contacto, /politicas` | Público | P0 |
| AUTH-01 | Iniciar sesión | `/login` | Anónimo | P0 |
| AUTH-02 | Registro de cliente | `/registro` | Anónimo | P0 |
| COM-01 | Sesión y navegación | `Transversal` | Autenticado / Público | P0 |
| COM-02 | Notificaciones propias | `/notificaciones (cliente); panel de avisos en personal` | Autenticado propio | P0 |
| CLI-01 | Cotización y creación de reserva | `/reservar` | CUSTOMER propio | P0 |
| CLI-02 | Pago simulado | `/reservar/:id/pago` | CUSTOMER propio | P0 |
| CLI-03 | Mis reservas | `/mis-reservas` | CUSTOMER propio | P0 |
| CLI-04 | Detalle, confirmación, cancelación y constancia | `/mis-reservas/:id` | CUSTOMER propio | P0 |
| CLI-05 | Mi perfil | `/mi-perfil` | CUSTOMER propio | P1 |
| ADM-01 | Panel de administración | `/admin` | ADMIN | P0 |
| ADM-02 | Usuarios y personal | `/admin/usuarios` | ADMIN | P0 |
| ADM-03 | Tipos de habitación | `/admin/tipos-habitacion` | ADMIN | P0 |
| ADM-04 | Habitaciones y publicación | `/admin/habitaciones` | ADMIN | P0 |
| ADM-05 | Tarifas | `/admin/tarifas` | ADMIN | P0 |
| ADM-06 | Reportes y auditoría | `/admin/reportes` | ADMIN | P0 |
| ADM-07 | Gestión web general y portada | `/admin/web` | ADMIN | P0 |
| ADM-08 | Servicios, contacto y políticas | `/admin/web/contenido` | ADMIN | P0 |
| ADM-09 | Galería ampliada | `/admin/web/galeria` | ADMIN | P1 |
| OPS-01 | Panel de recepción y disponibilidad | `/receptionist; /admin/operaciones` | ADMIN, RECEPTIONIST | P0 |
| OPS-02 | Reservas y agenda | `/{panel}/reservas` | ADMIN, RECEPTIONIST | P0 |
| OPS-03 | Nueva reserva de recepción | `/{panel}/reservas/nueva` | ADMIN, RECEPTIONIST | P0 |
| OPS-04 | Detalle, pago y cancelaciones | `/{panel}/reservas/:id` | ADMIN, RECEPTIONIST | P0 |
| OPS-05 | Check-in y check-out | `/{panel}/reservas/:id/estancia` | ADMIN, RECEPTIONIST | P0 |
| OPS-06 | Asignación de limpieza | `/{panel}/limpieza` | ADMIN, RECEPTIONIST | P0 |
| OPS-07 | Incidencias y mantenimiento | `/{panel}/incidencias` | ADMIN, RECEPTIONIST | P0 |
| LIM-01 | Mis tareas de limpieza | `/housekeeping` | HOUSEKEEPING asignado | P0 |
| LIM-02 | Ejecutar tarea | `/housekeeping/tareas/:id` | HOUSEKEEPING asignado | P0 |
| LIM-03 | Registrar incidencia | `/housekeeping/tareas/:id/incidencia` | HOUSEKEEPING asignado | P0 |

## Fichas detalladas
### PUB-01 — Inicio del hospedaje

- **Ruta / rol:** `/` · Público · P0.
- **Datos y componentes:** Topbar con logo, Inicio/Habitaciones/Servicios/Contacto y acceso; hero con título, foto autorizada, aviso académico; buscador fechas y huéspedes; catálogo resumido y pie con información publicada.
- **Acción y resultado:** Buscar abre resultados con fechas; tarjetas abren detalle; anónimo ve Iniciar sesión; CUSTOMER ve Mis reservas.
- **Alternos / restricciones:** Si falta foto usar superficie neutra; si faltan contacto o servicios omitir; catálogo no implica disponibilidad.
- **Contratos:** EP-58, EP-17, EP-31. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### PUB-02 — Catálogo y resultados

- **Ruta / rol:** `/habitaciones` · Público · P0.
- **Datos y componentes:** Listado de habitaciones físicas publicadas; cards con tipo, capacidad, foto, precio orientativo por noche; buscador y paginación. Mostrar por separado resultados de disponibilidad con precio de estancia.
- **Acción y resultado:** Cambiar fechas/huéspedes consulta EP-31; seleccionar abre detalle o cotización; conservar criterio no sensible en URL.
- **Alternos / restricciones:** Sin resultados: cambiar fechas o huéspedes; cancelar lecturas antiguas. No filtrar disponibilidad futura por color de estado actual. Filtro tipo solo si fuente de IDs aprobada (UI-H02).
- **Contratos:** EP-17, EP-31, EP-47. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### PUB-03 — Detalle de habitación

- **Ruta / rol:** `/habitaciones/:id` · Público · P0.
- **Datos y componentes:** Imagen, tipo, capacidad, descripción y precio orientativo; selector de fechas; política pública contextual. No número interno.
- **Acción y resultado:** Consultar cotización por fechas y huéspedes; iniciar flujo de reserva.
- **Alternos / restricciones:** 404 habitación retirada: regresar al catálogo; cotización no garantiza reserva.
- **Contratos:** EP-18, EP-47, EP-58. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### PUB-04 — Servicios, nosotros, contacto y políticas

- **Ruta / rol:** `/#servicios, /#nosotros, /#contacto, /politicas` · Público · P0.
- **Datos y componentes:** Secciones de texto plano, contacto verificado, ubicación textual y condiciones; galería ampliada solo P1.
- **Acción y resultado:** Navegación por anclas y enlace de política; contacto tel/mail solo si existen datos autorizados.
- **Alternos / restricciones:** No inventar dirección, mapa, estrellas, reseñas, servicios ni fotos reales. Sin formulario de contacto porque no hay EP.
- **Contratos:** EP-58. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### AUTH-01 — Iniciar sesión

- **Ruta / rol:** `/login` · Anónimo · P0.
- **Datos y componentes:** Formulario email, contraseña, mostrar/ocultar, enlace registro; indicador de envío; retorno interno.
- **Acción y resultado:** CSRF previo; autenticar y renovar token; ir al destino permitido o panel según rol.
- **Alternos / restricciones:** 401 genérico; 429 respetar Retry-After; no revelar si cuenta existe; recuperar intención no sensible.
- **Contratos:** EP-68, EP-02, EP-03. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### AUTH-02 — Registro de cliente

- **Ruta / rol:** `/registro` · Anónimo · P0.
- **Datos y componentes:** Nombre, correo, contraseña con ayuda 12–128 caracteres; sin selector de rol.
- **Acción y resultado:** Crear CUSTOMER, ofrecer inicio de sesión sin asumir cookie; conservar selección.
- **Alternos / restricciones:** Errores de campo; no mostrar contraseña ni inventar correo de verificación.
- **Contratos:** EP-68, EP-01. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### COM-01 — Sesión y navegación

- **Ruta / rol:** `Transversal` · Autenticado / Público · P0.
- **Datos y componentes:** Header y menú según rol; perfil resumido, indicador sesión y cerrar sesión; inicio inicial neutro mientras se determina sesión.
- **Acción y resultado:** GET me; logout con CSRF; limpiar memoria privada; renovar CSRF; volver al portal.
- **Alternos / restricciones:** 401 sesión finalizada; 403 sin permiso; retorno interno permitido; no role persistido en localStorage.
- **Contratos:** EP-03, EP-04, EP-68. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### COM-02 — Notificaciones propias

- **Ruta / rol:** `/notificaciones (cliente); panel de avisos en personal` · Autenticado propio · P0.
- **Datos y componentes:** Lista paginada con fecha, texto y leído/no leído; no publicar total global no provisto.
- **Acción y resultado:** Abrir panel; marcar leído idempotente; navegar solo a recurso permitido si existe destino seguro.
- **Alternos / restricciones:** Estado vacío, reintento; avisos pueden llegar después de commit; no WebSocket/email.
- **Contratos:** EP-52, EP-53. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### CLI-01 — Cotización y creación de reserva

- **Ruta / rol:** `/reservar` · CUSTOMER propio · P0.
- **Datos y componentes:** Stepper: fechas/habitación, detalle de precio por noche, contacto mínimo, condiciones y aceptación. Resumen lateral opaco.
- **Acción y resultado:** Revalidar cotización; solicitar nombre y al menos un medio de contacto; aceptar y crear con K; pasar a pago usando ID real.
- **Alternos / restricciones:** 409 precio cambiado: mostrar nueva cotización y pedir consentimiento; 409 conflicto: volver a búsqueda; no reservar en selección/login.
- **Contratos:** EP-47, EP-58, EP-33. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### CLI-02 — Pago simulado

- **Ruta / rol:** `/reservar/:id/pago` · CUSTOMER propio · P0.
- **Datos y componentes:** Código, estado, total congelado, vencimiento, reloj indicativo, aviso DEMOSTRACIÓN. Botón Simular pago; sin tarjetas ni CVV.
- **Acción y resultado:** Enviar escenario permitido STANDARD_DEMO y K; usar PaymentResult y estado de reserva.
- **Alternos / restricciones:** 201 RECHAZADO no es éxito de reserva; nueva intención si vigente; timeout consultar EP-36/50 y repetir misma K; vencida no reactivar.
- **Contratos:** EP-36, EP-49, EP-50. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### CLI-03 — Mis reservas

- **Ruta / rol:** `/mis-reservas` · CUSTOMER propio · P0.
- **Datos y componentes:** Listado de propias, código, fechas, estado, canal y monto; filtros solo status, from/to y code; paginación.
- **Acción y resultado:** Abrir detalle, continuar pago si pendiente vigente.
- **Alternos / restricciones:** Vacío invita a buscar; 401 reautenticación; sin buscador de huéspedes ni reservas de terceros.
- **Contratos:** EP-35. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### CLI-04 — Detalle, confirmación, cancelación y constancia

- **Ruta / rol:** `/mis-reservas/:id` · CUSTOMER propio · P0.
- **Datos y componentes:** Estado autorizado, datos propios, fechas, importe, política, intentos de pago y reversión; constancia interna imprimible desde JSON.
- **Acción y resultado:** Cancelar con confirmación antes del horario según regla; ver constancia por intento; botón volver al listado.
- **Alternos / restricciones:** 404 discreto si ajena; si venció, releer tras 409; cancelación/reversión simuladas; no PDF fiscal ni pago real.
- **Contratos:** EP-36, EP-37, EP-50, EP-51. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### CLI-05 — Mi perfil

- **Ruta / rol:** `/mi-perfil` · CUSTOMER propio · P1.
- **Datos y componentes:** Nombre y contacto editables; email de acceso y rol solo lectura.
- **Acción y resultado:** Guardar versión leída; refrescar sesión.
- **Alternos / restricciones:** 409 releer, no recuperar clave sin canal.
- **Contratos:** EP-03, EP-08. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### ADM-01 — Panel de administración

- **Ruta / rol:** `/admin` · ADMIN · P0.
- **Datos y componentes:** Sidebar granate opaco; topbar glass; agenda y conflictos, indicadores por periodo y tabla de habitaciones de página actual; accesos rápidos.
- **Acción y resultado:** Elegir periodo de reportes o navegar a operación, personal, tarifas, contenido.
- **Alternos / restricciones:** No calcular totales globales a partir de una página; mostrar alcance y asOf; N/D para denominador 0; gráfico solo si hay serie real.
- **Contratos:** EP-19, EP-54, EP-55, EP-56. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### ADM-02 — Usuarios y personal

- **Ruta / rol:** `/admin/usuarios` · ADMIN · P0.
- **Datos y componentes:** Tabla paginada por rol/activo; alta de trabajador nombre, correo, contraseña y rol permitido; edición versión.
- **Acción y resultado:** Crear personal; activar/desactivar, cambio de rol permitido; revisar pendientes de limpieza.
- **Alternos / restricciones:** No borrar, proteger último ADMIN; no convertir CUSTOMER en personal; 409 trabajador en curso o pendientes; no dar acceso a recepción.
- **Contratos:** EP-05, EP-06, EP-07. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### ADM-03 — Tipos de habitación

- **Ruta / rol:** `/admin/tipos-habitacion` · ADMIN · P0.
- **Datos y componentes:** Listado nombre, capacidad, descripción y activo según DTO; diálogo de creación/edición.
- **Acción y resultado:** Crear/editar y desactivar sin invalidar compromisos; version.
- **Alternos / restricciones:** 409 por duplicidad, capacidad o compromisos; no eliminar historial.
- **Contratos:** EP-09, EP-10, EP-11. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### ADM-04 — Habitaciones y publicación

- **Ruta / rol:** `/admin/habitaciones` · ADMIN · P0.
- **Datos y componentes:** Tabla número interno, tipo, capacidad, activo, publicado, tres estados, foto. Formularios de alta, edición, foto y publicación separados.
- **Acción y resultado:** Crear según H-01 aprobada; guardar campos whitelist; subir raster; publicar solo datos completos.
- **Alternos / restricciones:** Alta LIMPIA requiere inspección y aprobación H-01; no selector directo de ocupación/limpieza/operatividad; 409 no invalidar reservas.
- **Contratos:** EP-09, EP-12, EP-13, EP-14, EP-15, EP-16. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### ADM-05 — Tarifas

- **Ruta / rol:** `/admin/tarifas` · ADMIN · P0.
- **Datos y componentes:** Pestañas base/festiva, tipo, importe decimal y rango semiabierto; historial si DTO disponible, sin pantalla de historial extra.
- **Acción y resultado:** Crear/editar tarifa con version (expectedVersion en base); vista previa conceptual del rango.
- **Alternos / restricciones:** Solapes festivos 409; contiguos permitidos; no recalcular precio ya congelado.
- **Contratos:** EP-09, EP-42, EP-43, EP-44, EP-45, EP-46. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### ADM-06 — Reportes y auditoría

- **Ruta / rol:** `/admin/reportes` · ADMIN · P0.
- **Datos y componentes:** Pestañas ocupación, ingresos simulados, reservas y auditoría; filtros permitidos; tablas accesibles; periodo y asOf.
- **Acción y resultado:** Consultar totales y grupos; auditoría paginada solo lectura.
- **Alternos / restricciones:** N/D si no hay noches elegibles; neto negativo válido; no exportación fiscal ni reporte global para otros roles.
- **Contratos:** EP-54, EP-55, EP-56, EP-57. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### ADM-07 — Gestión web general y portada

- **Ruta / rol:** `/admin/web` · ADMIN · P0.
- **Datos y componentes:** Formulario nombre/título/descripción y carga de portada por separado; previsualización local identificada; aviso demo fijo.
- **Acción y resultado:** Guardar general con versión; subir portada con versión actual; reconsultar EP-59 y portal EP-58.
- **Alternos / restricciones:** No prometer guardado único de varias mutaciones; mostrar guardado parcial por sección; fallos de upload conservan foto anterior.
- **Contratos:** EP-59, EP-60, EP-61, EP-58. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### ADM-08 — Servicios, contacto y políticas

- **Ruta / rol:** `/admin/web/contenido` · ADMIN · P0.
- **Datos y componentes:** Pestañas servicios publicados, contacto y texto complementario de políticas; reglas ejecutables solo lectura.
- **Acción y resultado:** Alta/edición servicio, guardar contacto y texto con revision; verificar portal.
- **Alternos / restricciones:** No HTML libre, no borrar historia, no editar horarios/vencimiento/cancelación por texto; servicios sin confirmación rotulados demo.
- **Contratos:** EP-59, EP-62, EP-63, EP-64, EP-65. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### ADM-09 — Galería ampliada

- **Ruta / rol:** `/admin/web/galeria` · ADMIN · P1.
- **Datos y componentes:** Tarjetas de imagen, leyenda, posición y publicado; selector archivo; orden por campo.
- **Acción y resultado:** Subir/editar/retirar publicación sin borrar archivo referenciado.
- **Alternos / restricciones:** P1 oculto si no implementado; formatos/5 MiB, versión, alternativa teclado para ordenar.
- **Contratos:** EP-59, EP-66, EP-67. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### OPS-01 — Panel de recepción y disponibilidad

- **Ruta / rol:** `/receptionist; /admin/operaciones` · ADMIN, RECEPTIONIST · P0.
- **Datos y componentes:** Agenda de entradas/salidas, tablero por habitación con tres estados, próxima llegada y conflictos; acciones rápidas.
- **Acción y resultado:** Buscar disponibilidad de inventario activo incluso no publicado; ir a reserva, check-in/out o limpieza.
- **Alternos / restricciones:** Sin métricas globales inventadas; asOf y paginación; riesgos de estancia prolongada o bloqueo.
- **Contratos:** EP-19, EP-32. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### OPS-02 — Reservas y agenda

- **Ruta / rol:** `/{panel}/reservas` · ADMIN, RECEPTIONIST · P0.
- **Datos y componentes:** Listado de reservas con código, canal, fechas, estado y filtros autorizados; enlace al detalle.
- **Acción y resultado:** Consultar por código y rango de llegada; elegir reserva.
- **Alternos / restricciones:** No prometer búsqueda por DNI/nombre ni directorio de huéspedes; no query PII.
- **Contratos:** EP-35, EP-36, EP-19. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### OPS-03 — Nueva reserva de recepción

- **Ruta / rol:** `/{panel}/reservas/nueva` · ADMIN, RECEPTIONIST · P0.
- **Datos y componentes:** Fechas, huéspedes, habitación disponible, contacto mínimo y canal presencial/telefónico, cotización y política.
- **Acción y resultado:** Obtener precio, aceptar, crear con K; ir a detalle/pago.
- **Alternos / restricciones:** No crear CUSTOMER por correo; cambio precio/solape 409; si no publicado, solo personal.
- **Contratos:** EP-32, EP-48, EP-34, EP-58. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### OPS-04 — Detalle, pago y cancelaciones

- **Ruta / rol:** `/{panel}/reservas/:id` · ADMIN, RECEPTIONIST · P0.
- **Datos y componentes:** Resumen, contacto mínimo, intentos, constancia, cancelación ordinaria, no-show y excepción crítica solo ADMIN.
- **Acción y resultado:** Simular pago; cancelar con motivo; no-show desde día siguiente; excepción crítica con incidentId y motivo; K.
- **Alternos / restricciones:** 201 rechazado permanece pendiente; 409 reconsultar; reversión simulada; no cancelar estancia iniciada.
- **Contratos:** EP-36, EP-49, EP-50, EP-51, EP-37, EP-38, EP-39. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### OPS-05 — Check-in y check-out

- **Ruta / rol:** `/{panel}/reservas/:id/estancia` · ADMIN, RECEPTIONIST · P0.
- **Datos y componentes:** Detalle de reserva, estado real de habitación, horario, confirmación de verificación física, diálogos de ingreso y salida.
- **Acción y resultado:** EP-40 identityVerified true tras verificación; EP-41 con K; mostrar tarea retornada y vínculo a asignación.
- **Alternos / restricciones:** 409 habitación no preparada, ocupada, bloqueada, fecha/horario incorrecto; checkout fallido no simular liberación.
- **Contratos:** EP-36, EP-19, EP-40, EP-41. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### OPS-06 — Asignación de limpieza

- **Ruta / rol:** `/{panel}/limpieza` · ADMIN, RECEPTIONIST · P0.
- **Datos y componentes:** Tareas paginadas con número de habitación, estado, próxima llegada, trabajador asignado o sin asignar.
- **Acción y resultado:** ADMIN obtiene trabajadores activos con EP-05; EP-21 con assigneeId/version; recepción requiere contrato mínimo aprobado UI-H01.
- **Alternos / restricciones:** No reutilizar EP-05 con RECEPTIONIST; no UUID manual como solución productiva; no reasignar en curso ni ejecutar tareas.
- **Contratos:** EP-20, EP-21, EP-05. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### OPS-07 — Incidencias y mantenimiento

- **Ruta / rol:** `/{panel}/incidencias` · ADMIN, RECEPTIONIST · P0.
- **Datos y componentes:** Listado, registro descripción/severidad, conflictos; subvista de bloqueos y mantenimiento solo ADMIN.
- **Acción y resultado:** Personal registra NORMAL/CRITICA; ADMIN planifica/cierra mantenimiento, resuelve incidencia tras verificación; K.
- **Alternos / restricciones:** No resolver si RECEPCIONISTA; mantenimiento planificado con solape 409; crítica mantiene reserva previa y bloquea nuevas; no borrar bloqueos.
- **Contratos:** EP-19, EP-25, EP-26, EP-27, EP-28, EP-29, EP-30. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### LIM-01 — Mis tareas de limpieza

- **Ruta / rol:** `/housekeeping` · HOUSEKEEPING asignado · P0.
- **Datos y componentes:** Vista móvil prioritaria, tarjetas de tareas propias, número, estado, próxima llegada y marcas de tiempo; sin huéspedes.
- **Acción y resultado:** Abrir tarea en panel flotante; resumen solo de página visible o total filtrado de DTO, no ocupación global.
- **Alternos / restricciones:** Vacío sin tareas; no mostrar agenda hotelera, pagos, reportes ni gráficos de todo hotel.
- **Contratos:** EP-22. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### LIM-02 — Ejecutar tarea

- **Ruta / rol:** `/housekeeping/tareas/:id` · HOUSEKEEPING asignado · P0.
- **Datos y componentes:** Detalle obtenido de lista autorizada; estado y acciones Iniciar / Finalizar; indicación de limpieza física.
- **Acción y resultado:** Iniciar pendiente asignada y libre con K; finalizar en curso con K; volver a consultar.
- **Alternos / restricciones:** No pausa ni porcentaje/checklist persistido ni cambio directo de estado de habitación; 404 si no asignada; 409 reconsultar. Acceso directo depende UI-H03.
- **Contratos:** EP-22, EP-23, EP-24. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

### LIM-03 — Registrar incidencia

- **Ruta / rol:** `/housekeeping/tareas/:id/incidencia` · HOUSEKEEPING asignado · P0.
- **Datos y componentes:** Modal o vista móvil con habitación asociada, severidad NORMAL/CRITICA, descripción y confirmación.
- **Acción y resultado:** Enviar taskId correspondiente y K; informar registro, no prometer que se desbloqueó cuarto.
- **Alternos / restricciones:** Sin imagen adjunta (sin endpoint); no ver datos huésped; 404/409 si cambió asignación; crítica bloquea operatividad incluso tras completar limpieza.
- **Contratos:** EP-22, EP-25. Consultar DTO exacto en [LLD API](../lld/01-api-rest.md).
- **Responsive:** aplicar UI-01; prioridad a CTA, foco y estado textual.

## Navegación y rutas protegidas
Bootstrap EP-03 mientras no se conoce sesión; un 401 inicial significa anónimo, no error global. Guardar retorno interno y selección mínima de fechas/ID sin PII, nunca URL externa. Al entrar en ruta prohibida, 403 UI y regreso a inicio propio; si ID ajeno, 404 sin confirmar existencia. Menú móvil con Escape y foco; deep links requieren recuperar datos con contrato autorizado. Rutas públicas no envían credenciales a terceros. Logout limpia caché privada e intención pendiente de cuenta anterior (consultar reserva antes de reintento). No prerender datos privados.
