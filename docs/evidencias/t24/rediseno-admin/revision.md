# P24-B3 · Panel del administrador

Revisión local del 12 de diciembre de 2026, sobre el árbol de trabajo con base `8ccb6d4`. Se usaron la cuenta ADMIN de la demo académica, la API HTTPS local y Chromium. Las cifras de las capturas corresponden al momento de la consulta.

[Comparación lado a lado a escala](comparacion.jpg) · [Captura original a 1648 × 928](admin-1648.png) · [Referencia de diseño](../../../ui-references/administrador.png)

## Composición y datos

La revisión visual llevó a reducir la altura del gráfico mensual, de la cabecera y del bloque de ocupación para que la fila inferior entre completa en el escritorio de referencia. Se reutilizó el patio ilustrativo del hospedaje y la familia Inter local. La navegación conserva el tablero detallado y permite consultar y gestionar las fotografías desde el inventario de habitaciones.

| Bloque | Origen y criterio |
| --- | --- |
| Reservas hoy | Total de los grupos de EP-56 por fecha de creación, con el intervalo del día de Lima. |
| Ocupación | Habitaciones ocupadas sobre el inventario del tablero EP-19. Se recorren todas sus páginas. La leyenda distingue las habitaciones libres y preparadas, las libres con bloqueo y los demás estados operativos. Un inventario vacío muestra N/D. |
| Huéspedes alojados | Suma del campo de huéspedes de todas las reservas en CHECK_IN devueltas por EP-35. |
| Ingresos | Neto simulado en PEN de EP-55. Cada mes usa sus límites de calendario y el mes en curso llega hasta el día de consulta inclusive. El selector alterna entre tres y seis meses. El detalle desplegable entrega los importes exactos. |
| Reservas recientes | Hasta cuatro llegadas hasta hoy, en el orden de EP-35. Cada fila enlaza al detalle y conserva el código completo en el nombre accesible. El contrato del listado proporciona habitación y estado y omite el nombre del cliente. |
| Tareas y avisos | Las tareas son enlaces orientativos. La campana cuenta avisos propios sin leer mediante EP-52. |

## Verificación

| Prueba | Evidencia |
| --- | --- |
| Resoluciones | [1648 × 928](admin-1648.png), [1440 × 900](admin-1440.png), [1366 × 768](admin-1366.png), [1280 × 720](admin-1280.png), [1024 × 768](admin-1024.png), [768 × 1024](admin-768.png), [390 × 844](admin-390.png) y [360 × 800](admin-360.png). Sin desbordamiento horizontal global en los ocho tamaños. |
| Calidad del frontend | `npm.cmd run typecheck --prefix frontend`, `npm.cmd run lint --prefix frontend` y `npm.cmd run build --prefix frontend` finalizaron con código 0. |
| Navegación y datos | `node frontend/tests/p24b3-visual.cjs` verifica los cuatro accesos rápidos, Clientes, Personal, Fotos de habitaciones, Pagos, Reportes y Portada. Contrasta los totales de reservas e ingresos, incluido el detalle de cada mes, con las respuestas del servidor. Comprueba Escape, el retorno del foco y reglas WCAG A/AA de axe a 1648, 768 y 360 px. El recorrido terminó correctamente y axe devolvió cero infracciones en los tres tamaños. |
| Otros roles | `node frontend/tests/p24b2-compartidos.cjs` comprobó accesos y notificaciones de ADMIN, RECEPTIONIST, HOUSEKEEPING y CUSTOMER con sesiones independientes en la demo. |
| Regresión ADMIN | `pwsh -NoProfile -File frontend/scripts/e2e-t21.ps1` pasó 8/8 en PostgreSQL efímero. La corrida final con `E2E_T21_FILTER='(admin\.spec|t21-validation|t24a-board-accessibility)'` pasó 9/9, incluido el desplazamiento horizontal local por teclado de la tabla de habitaciones a 360 px. Comprende edición y publicación, tarifas, permisos, auditoría, reportes, mantenimiento y recuperación de operaciones. [Capturas del recorrido](regresion/). |

El panel `/admin` en el puerto 60421 y la ruta `/health/ready` en el 60420 respondieron HTTP 200 al término de la revisión.

La revisión visual por el responsable y la aceptación integral de T24 siguen pendientes.
