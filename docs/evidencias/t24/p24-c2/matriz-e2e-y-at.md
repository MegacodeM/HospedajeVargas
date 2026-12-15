# Seis recorridos originales y escenarios críticos

El [plan de pruebas](../../../11-plan-de-pruebas.md) define los resultados esperados. Se reutiliza [P24-C1](../flujo-limpieza/informe.md) para el circuito de tres roles. Los TRX y los registros por suite figuran en el [informe](informe.md). Una verificación distribuida puntual aporta evidencia sobre ese caso; T26 conserva su propia prueba operativa.

| E2E | Aserciones y ejecución | Alcance acreditado |
|---|---|---|
| 01 | Portal público y accesos por rol. En customer.spec.ts, el visitante vuelve a su selección tras registro/login, cierra sesión y el recurso privado devuelve 401 antes de volver al portal. HttpsCsrfTests comprueba con la cookie anterior que la revocación es efectiva. | Original |
| 02 | Dos noches futuras equivalentes a [10,12). Se conserva el código al pasar de PENDIENTE a CONFIRMADA. La respuesta real de quote suministra el total. Tras perder la respuesta, se repite la misma clave y la recarga muestra exactamente un aprobado por ese importe. La restricción PostgreSQL garantiza la unicidad del código. | Original |
| 03 | Cancelación antes del límite, SQL cuenta una reversión, las mismas fechas vuelven a ofrecerse. Un segundo cliente recibe denegación al consultar el ID ajeno. | Original |
| 04 | T22 intenta check-in con la habitación ocupada y con limpieza pendiente y recibe 409 en ambos. C1 cuenta una tarea tras la salida. T23 confirma el bloqueo operativo tras completar limpieza y el ingreso de la misma segunda reserva al resolver el bloqueo. | Original |
| 05 | admin.spec.ts y WebsiteContentTests cambian contenido y servicios, leen la publicación y conservan la portada anterior tras el fallo. Los bytes de la portada coinciden en los dos hosts de prueba. | Local. La lectura tras invalidar Redis requiere T25. |
| 06 | Denegación por rol en administración y recepción, por propietario en cliente y por asignado en limpieza. La UI comunica el error y las aserciones SQL de C1 verifican el estado. HttpsCsrfTests rechaza la sesión cerrada en la otra instancia. | Original. La topología operativa sigue en T26. |

## AT-X

| AT-X | Aserción | Evidencia |
|---|---|---|
| 01 | Pago en espera hasta el vencimiento, reloj tras el lock, expiración y cero aprobados | SimulatedPaymentTests, ReservationExpiryTests |
| 02 | Adyacentes admitidos, intersección rechazada | ReservationIntegrityTests, ReservationHttpConcurrencyTests |
| 03 | Al cambiar tarifa o revisión de política, el cliente debe volver a cotizar y aceptar | customer.spec.ts y ReservationHttpConcurrencyTests |
| 04 | Dos ingresos concurrentes, una estancia. La ocupación real impide un nuevo ingreso | StayTests y t22.spec.ts |
| 05 | La reserva y la incidencia se serializan con el lock de habitación. La crítica mantiene la reserva previa y señala el conflicto | OperationalConcurrencyTests, OperationalTests |
| 06 | Fallo antes de insertar la tarea. Permanecen estancia, ocupación y asignación. Sin nueva auditoría de éxito, evento de salida, clave ni tarea. El reintento crea una | StayTests, rollback.txt |
| 07 | Pago y cancelación compiten. Estado terminal coherente y como máximo una reversión | CancellationTests |
| 08 | Redis antiguo, caído e invalidación | Diferido a T25 |
| 09 | Dos workers expiran sin solicitud HTTP, una transición y liberación | ReservationExpiryTests |
| 10 | Salida anticipada libera asignación, conserva precio y deja pendiente de limpieza | StayTests, t23.spec.ts |
| 11 | Cancelación tardía denegada, no-show autorizado con motivo, una reversión | CancellationTests, t22.spec.ts |
| 12 | Fallo al publicar medios. Misma portada vigente, sin nueva referencia, versión ni evento | WebsiteContentTests en media.txt |

**Resultado** · 11/11 AT-X locales con evidencia de comportamiento. AT-X08 y las variantes operativas de dos réplicas permanecen asignadas a T25 y T26.
