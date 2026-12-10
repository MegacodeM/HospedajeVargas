# UI-03 — Componentes React, interacción y contratos
**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 08** · 10/12/2026 · **Estado:** diseño propuesto, no código ni pruebas ejecutadas.

## 1. Organización lógica (sin código)
Conservar estructura de LLD. Rutas públicas en app/router; layouts/PublicLayout y StaffLayout reutilizable con menú por rol. `pages/public`, `pages/customer`, `pages/admin`, `pages/receptionist`, `pages/housekeeping` componen features por los siete módulos. `components/ui` contiene elementos sin lógica de negocio; `services/api` cliente HTTP typed; `types` DTO de API; `hooks` compartidos; `assets` solo recursos autorizados de runtime. No copiar UI completa entre roles: compartir operaciones OPS con guardas de rol y recurso; cada página compone componentes desde feature. Las pantallas de cliente permanecen en PublicLayout. React Router y librería de iconos/formularios/query por decidir en F09; no añadir dependencia solo por decoración. No construir un segundo backend ni duplicar lógica de PostgreSQL.
## 2. Catálogo de componentes reutilizables
| Componente propuesto | Entradas/salida conceptual | Vistas / responsabilidad |
|---|---|---|
| PublicLayout | sesión, menú, contenido | PUB/CLI/AUTH, header y footer |
| StaffLayout | menú según rol, contenido, sesión | ADM/OPS/LIM, sidebar opaco |
| GlassTopbar | título, usuario, avisos, menú | todos, navegación legible |
| GlassDialog / Drawer | título, abierto, acción/cierre | foco, confirmación, detalle flotante |
| RoleGuard | sesión, roles permitidos | UX, nunca autorización real |
| Button / IconButton | label, variant, busy, disabled | acción, spinner y bloqueo doble clic |
| TextField / PasswordField / SelectField | label, valor, error, ayuda | formularios accesibles |
| DateRangeField | arrival, departure, errors | fechas locales, teclado y límites |
| GuestCount | valor, capacidad | entero positivo, no inventar max por tipo |
| SearchBar | fechas, huéspedes, submit | PUB-01/02, OPS-01/03 |
| RoomCard / RoomDetail | PublicRoomView | tipo/capacidad/foto/precio orientativo |
| AvailabilityCard | AvailabilityView | precio por estancia y selección |
| QuoteBreakdown | QuoteView | noches BASE/FESTIVE, total exacto de API |
| BookingStepper | paso actual, pasos válidos | CLI-01/02, OPS-03 |
| PolicySummary | PolicyView y versión | solo lectura de reglas ejecutables |
| ReservationStatus | estado de DTO | PENDIENTE/CONFIRMADA/CHECK_IN/FINALIZADA/CANCELADA/EXPIRADA |
| Countdown | expiresAt, reloj estimado | aviso visual, jamás decide estado persistido |
| PaymentSummary | PaymentResult/PaymentView | simulado, aprobación/rechazo, reversión |
| PaymentReceipt | PaymentView | constancia interna no fiscal, imprimir vista |
| DataTable / MobileRecordCard | columnas, filas, paginación | tablas semánticas o cards equivalentes |
| Pagination | Page.total/page/pageSize | 1–50, conservar filtros autorizados |
| StatusChip | label, icono, severidad | estado visible no solo color |
| RoomStateCell | ocupación, limpieza, operatividad | OPS/ADM; tres etiquetas independientes |
| TaskCard | CleaningTaskView | propias; número/estado/marcas/CTA |
| IncidentForm | taskId/roomId, severidad, descripción | LIM/OPS; no evidencia adjunta |
| AssignmentDialog | tarea, candidatos autorizados, version | OPS-06; bloqueado para recepción hasta UI-H01 |
| ImageUpload | raster, preview, version | ADM; máximo 5 MiB, conservar anterior ante fallo |
| ReportSummary | DTO reportes | ADM-01/06; asOf, N/D y escala real |
| NotificationList | Page<NotificationView> | COM-02; lectura propia |
| EmptyState / ErrorState / Skeleton | descripción, reintento | estados consistentes |
| ProblemSummary / FieldError | ProblemDetails, traceId | errores comprensibles |
| ConfirmAction | intención, consecuencias, motivo | cancelación, no-show, desactivación, estancia |
| SessionExpired | retorno interno seguro | reautenticar sin reenviar automáticamente mutaciones |

## 3. Estado y cliente HTTP
- Estado local de formulario y navegación; estado del servidor reconsultado al cambiar parámetros o tras mutación confirmada. Contexto de sesión en memoria; limpiar al logout/401/cambio de cuenta; no almacenar PII, cookie, contraseña, quoteToken o CSRF en localStorage. No usar datos mock en runtime. Los fixtures sintéticos solo en tests/prototipos rotulados.
- Base relativa `/api/v1`, mismo origen, cookies de sesión; GET EP-03 inicial (401 = anónimo); EP-68 antes de primera mutación y renovar tras login/logout. Header `X-CSRF-TOKEN` en toda mutación incluso login/registro/multipart. No establecer manualmente Content-Type multipart; dejar boundary al navegador. No JWT ni roles almacenados en cliente. CSRF en memoria, nunca log. Todos los campos y límites exactos se toman de [LLD-01](../lld/01-api-rest.md) y [LLD-03](../lld/03-seguridad-errores.md).
- Cancelar lecturas GET obsoletas con AbortController; no interpretar cancelar HTTP de una mutación como rollback. Al cambiar criterios, borrar resultado anterior o rotularlo explícitamente como desactualizado; proteger de respuesta fuera de orden. Actualizar solo tras éxito de negocio, no solo HTTP 2xx; no optimismo para reservas/pagos/estancia/limpieza/publicación.
- K (Idempotency-Key UUID) por intención para EP-23/24/25/28/29/30/33/34/37/38/39/40/41/49. Deshabilitar CTA mientras envía; conservar misma clave y cuerpo para reintento incierto. Ante timeout consultar reserva/pagos/tarea/listado primero; si aún incierto reintentar misma K dentro de contrato; nueva K solo intención diferente tras resultado conocido. No generar nueva K automáticamente tras recarga: reconsultar, si no se puede recuperar clave/contexto seguro, detener y solicitar conciliación manual; no duplicar pago. No guardar datos privados en URL. Usar `version` leída o `expectedVersion` donde LLD exige; 409 refrescar, mostrar diferencias y confirmar de nuevo.
- Mostrar importes de DTO como cadenas decimales formateadas en es-PE; no sumar con float ni recalcular tarifas en React. `DATE` se conserva YYYY-MM-DD; UTC se presenta America/Lima; `expiresAt` solo guía visual, no autoridad. Mostrar último corte de reportes y tablero. API/DB determina decisiones.
## 4. Validaciones de campos
| Campo | Restricción de interfaz (servidor revalida) | Caso |
|---|---|---|
| Nombre / número / título | trim; 1–120 / 1–20 / 1–160 | cuentas, cuarto, portada |
| Email / contacto | email <=254, teléfono opcional <=30; al menos un medio válido en reserva | no buscar por PII en URL |
| Password | 12–128, permitir pegar, mostrar/ocultar; no trim | registro/login/alta |
| Fechas | entrada hoy..+365 días, salida > entrada, 1–30 noches, zona Lima | propuesta DP-02; no imponer H-02 sin aprobar |
| Huéspedes/capacidad | entero 1–100 límite técnico y <= capacidad vigente | servidor revalida |
| Importe | decimal string positivo a 2 posiciones; <=999999.99 PEN/noche propuesta | tarifas, no pago manual |
| Descripción / motivo | texto plano <=2000; motivo 1–500 según acción | incidencia/cancelación |
| Archivo | JPG/PNG/WebP raster <=5 MiB, límite 20 MP propuesto | preview local no implica aceptación; backend valida contenido y reencode |
| Política / ubicación | texto plano política <=4000, ubicación <=300 | versión y reglas ejecutables solo lectura |
| Listados / reportes | page>=1, pageSize 1..50; reportes <=366 días propuesta | no filtros extra; from/to semiabierto |
No exponer mensajes internos ni agregar restricciones de UI que cambien contrato. Invalidaciones 400/422 junto al campo. Mostrar valores faltantes como «No disponible» o «Sin asignar», no 0 ficticio.
## 5. Estados y microcopy
| Condición | Mensaje / respuesta |
|---|---|
| carga inicial | «Cargando información…»; skeleton con región aria-busy, sin mostrar cifras falsas |
| lista vacía | «No hay habitaciones para esas fechas» / «Aún no tienes reservas» / «No tienes tareas asignadas» |
| 400/422 | «Revisa los campos señalados»; mapear errors según DTO, foco resumen |
| 401 login | «No pudimos iniciar sesión con esas credenciales» |
| 401 protegido | «Tu sesión terminó. Inicia sesión para continuar»; retorno seguro, no replay automático |
| 403 | «No tienes permiso para esta operación»; no revelar recursos |
| 404 | «No encontramos este recurso»; volver a listado permitido |
| 409 ROOM_UNAVAILABLE | «La habitación ya no está disponible para esas fechas. Busca otra opción» |
| 409 cotización | «El precio o las condiciones cambiaron. Revisa y acepta la nueva cotización» |
| 409 versión | «Otra persona actualizó este registro. Revisa los cambios antes de guardar» |
| 409 expiración | «La reserva ya no está vigente. Consulta su estado» |
| 409 check-in | «No se pudo registrar el ingreso. Revisa reserva, horario y los tres estados de habitación» |
| 413/415 | «El archivo supera el límite» / «Formato no admitido» |
| 429 | «Demasiados intentos. Inténtalo después del tiempo indicado»; Retry-After si existe |
| 500/503/red | «No pudimos completar la solicitud. Verifica el estado antes de repetir»; traceId visible si disponible |
| 201 pago RECHAZADO | «Pago de demostración rechazado. La reserva sigue pendiente si está vigente» |
| 201 pago APROBADO + CONFIRMADA | «Reserva confirmada — pago simulado» y código de API |
| tiempo indicativo agotado | «El plazo ha terminado. Estamos verificando el estado»; reconsulta no auto-cancelación |
| checkout éxito | «Salida registrada. Tarea de limpieza generada» y ID real |
| limpieza completada | «Limpieza finalizada»; no afirmar operativa si existe bloqueo |
| publicación éxito | «Cambios guardados»; reconsultar página pública; si falla lectura, diferenciar guardado de verificación |

Problemas HTTP usar `application/problem+json`, `type`, `title`, `status`, `detail`, `code`, `traceId`, `errors` si presentes. Usar códigos exactos del LLD; los textos de tabla son microcopy, no nuevos códigos. No mostrar excepción de EF/PostgreSQL ni datos sensibles. 
## 6. Recorridos críticos (reglas de interacción)
**Reserva:** EP-31/18 → EP-47 → login si anónimo → EP-47 renovada → consentimiento explícito → EP-33 con K → EP-36 → EP-49 con K → EP-36/50. Si cambia token o precio, nueva aceptación. Una cotización (5 min propuesta LLD) no bloquea habitación; pendiente 15 min a partir de servidor, no reiniciar reloj. No permitir pago real.

**Recepción:** EP-32/48 → EP-34 → EP-49 → EP-36/19 → EP-40 (identidad verificada) → EP-41 → EP-20/21 → trabajador EP-22/23/24. EP-41 crea tarea atómica; no pedir otra creación desde UI. Confirmar solo cuando API responde, no marcar cuarto libre localmente antes. Si checkout tardío, no alterar importe ni fechas originales. 

**Incidencia:** EP-25 → avisar de bloqueos si crítica → OPS-07 EP-26/27 → ADMIN resuelve EP-29/30 tras inspección; EP-39 excepcional si reserva afectada no iniciada, no cancelar por defecto. UI no mezcla estados.

**Contenido:** EP-59 → edición por sección → EP-60/61/62/63/64/65 (66/67 P1) → actualizar lectura privada → EP-58 pública; si falla Redis fallback servidor. No editar lógica de políticas desde texto. No habilitar botones sin EP. Las brechas se documentan en UI-07.
