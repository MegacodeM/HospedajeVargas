# AT-RF P0 · Consolidación P24-C2

La [matriz T24-A](../t24-a/matriz-rf.md) conserva el Gherkin original por número. La acreditación local exige evidencia ejecutada de sus resultados observables. Los nombres corresponden a clases de [integración](../../../../backend/tests/IntegrationTests), [unitarias](../../../../backend/tests/UnitTests) o archivos de [Playwright](../../../../frontend/tests/e2e). Los recuentos definitivos y excepciones constan en [el cierre](informe.md).

| RF | Resultado comprobado | Evidencia | Estado del criterio original |
|---|---|---|---|
| 001 | Registro CUSTOMER, correo repetido y rol privilegiado rechazados | HttpsCsrfTests | Acreditado |
| 002 | Login de cliente activo, sesión denegada tras desactivación y retorno al portal | HttpsCsrfTests, customer.spec.ts | Acreditado |
| 003 | Logout y rechazo de la cookie anterior, navegación pública disponible | HttpsCsrfTests, public.spec.ts | Acreditado |
| 004 | Desactivar personal, revocar sus sesiones y proteger el último administrador | HttpsCsrfTests, t21-validation.spec.ts | Acreditado |
| 005 | Reserva de otro cliente y tarea ajena denegadas, lectura propia permitida | ReservationAccessTests, flujo-limpieza.spec.ts | Acreditado |
| 007 | Tipo asociado y capacidad comprometida protegidos | RoomInventoryTests, t21-validation.spec.ts | Acreditado |
| 008 | La reserva futura impide desactivar la habitación | RoomInventoryTests, t21-validation.spec.ts | Acreditado |
| 009 | Carga válida, sustitución inmutable, mismo contenido en dos hosts de prueba, rechazo y conservación de foto | RoomCatalogTests | Acreditado |
| 010 | Detalle público, filtros y exclusión de habitaciones ocultas y datos privados | RoomCatalogTests, public.spec.ts | Acreditado |
| 011 | Habitación libre y sucia, limpieza y reserva futura independientes en tablero y SQL | flujo-limpieza.spec.ts, OperationsBoardBatchTests | Acreditado |
| 012 | Asignación a trabajador activo, rechazo de cliente, responsable preservado | CleaningTests, flujo-limpieza.spec.ts | Acreditado |
| 013 | Iniciar y terminar tarea propia una vez, marcas y limpieza finales | CleaningTests, flujo-limpieza.spec.ts | Acreditado |
| 014 | Crítica bloquea el ingreso/asignación, avisa y conserva la reserva | OperationalTests, OperationalConcurrencyTests, flujo-limpieza.spec.ts | Acreditado |
| 015 | Dos incidencias, cierres sucesivos, mantenimiento y limpieza independientes | OperationalTests, t21-validation.spec.ts | Acreditado |
| 016 | Intersección impide reservar, intervalos adyacentes admitidos, bloqueo operativo por periodo | ReservationIntegrityTests, ReservationHttpConcurrencyTests, OperationalTests | Acreditado |
| 017 | Solicitudes HTTPS concurrentes y conteo SQL de solapes activos | ReservationHttpConcurrencyTests | Acreditado |
| 018 | Conflicto contra reserva web y alternativa válida de recepción | ReservationHttpConcurrencyTests | Acreditado |
| 019 | Código e importe acordado, aprobación y reintento sin duplicado | SimulatedPaymentTests, customer.spec.ts | Acreditado |
| 020 | Vencimiento efectivo tras el lock, expiración persistida y reasignación | SimulatedPaymentTests, ReservationExpiryTests, ReservationHttpConcurrencyTests | Acreditado |
| 021 | Lista propia y petición directa a ID ajeno | ReservationAccessTests, customer.spec.ts | Acreditado |
| 022 | Cancelación pagada y repetida, reversión única y mismo intervalo libre | CancellationTests, customer.spec.ts | Acreditado |
| 023 | Misma llegada confirmada: sucia devuelve 409, completar limpieza y resolver bloqueo permite una estancia | StayTests, t23.spec.ts | Acreditado |
| 024 | Salida repetida, una tarea por estancia, habitación libre y pendiente | StayTests, flujo-limpieza.spec.ts | Acreditado |
| 025 | Dos noches a S/ 100 conservan S/ 200. Una cotización posterior usa S/ 120 | customer.spec.ts, PricingTests | Acreditado |
| 026 | Solape festivo rechazado, adyacente permitido | PricingTests | Acreditado |
| 027 | Desglose 100 + 150 + 100 y total 350 PEN | QuoteTests, PricingValidationTests | Acreditado |
| 028 | Pagos simultáneos, un aprobado y una confirmación tras el lock | SimulatedPaymentTests | Acreditado |
| 029 | Identificador, importe, marca de demostración y campos de la constancia interna | SimulatedPaymentTests, customer.spec.ts | Acreditado |
| 030 | Entrega duplicada, aviso único a trabajador y contenido sin datos del huésped | NotificationsIntegrationTests, flujo-limpieza.spec.ts | Acreditado |
| 031 | Lectura propia, acceso ajeno denegado y conservación de estado | NotificationsHttpsTests, NotificationsIntegrationTests | Acreditado |
| 032 | Una noche ocupada de cuatro elegibles, 25 % | ReportingIntegrationTests, t21-validation.spec.ts | Acreditado |
| 033 | Bruto 300, reversión 100 y neto simulado 200 | ReportingIntegrationTests, t21-validation.spec.ts | Acreditado |
| 034 | Tres reservas y suma de grupos por estado, incluidos intentos múltiples | ReportingIntegrationTests | Acreditado |
| 035 | Cambio de tarifa y denegación auditados con correlación, acceso global restringido | ReportingHttpsTests | Acreditado |
| 036 | Contenido publicado visible y DTO público separado del administrativo | WebsiteContentTests, public.spec.ts, admin.spec.ts | Acreditado |
| 037 | Título publicado y revisión vigente, edición inválida conserva la publicación. Lectura de Redis después de invalidar corresponde a T25 | WebsiteContentTests, admin.spec.ts | Local verificado · Redis T25 |
| 038 | Edición de servicio/contacto y rechazo de contenido de protocolo no permitido | WebsiteContentTests | Acreditado |
| 039 | Texto permitido, intento de cambiar cancelación rechazado, revisión histórica recuperable | WebsiteContentTests, customer.spec.ts | Acreditado |

RF-006 y RF-040 son P1 diferidos.
