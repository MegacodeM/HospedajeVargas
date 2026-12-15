# P24-B4 · Panel de Limpieza

Verificación local del 12 de diciembre de 2026 en Windows, Chromium y la demo académica HTTPS. Base de Git `8ccb6d4`, con cambios de trabajo locales. T23 aporta los flujos de limpieza ya aprobados para G-UI. El rediseño conserva el alcance de RF-013, RF-014 y RN-014.

[Comparación con la referencia](comparacion.jpg) · [Escritorio a 1600 × 900](limpieza-1600.png) · [Tarea abierta con registro disponible](regresion-t23/tarea-abierta-1600.png)

## Datos que ve el personal

| Elemento | Comportamiento |
| --- | --- |
| Tareas asignadas, completadas y pendientes | Se consultan todas las páginas de las asignaciones propias con EP-22. El total, la leyenda del gráfico y los indicadores se calculan sobre ese conjunto. Una inconsistencia de paginación ofrece reintentar la consulta. |
| Habitaciones limpiadas hoy | Cuenta habitaciones distintas con una tarea propia completada durante el día en America/Lima. El estado global del inventario y mantenimiento corresponde a otros roles. |
| Mis tareas de hoy | Muestra hasta cuatro tareas abiertas o terminadas hoy. «Ver todas» abre el listado paginado y cada fila lleva al detalle de la tarea. EP-22 entrega el número de habitación y el estado. |
| Registro rápido | Permite la siguiente transición válida de la tarea seleccionada mediante EP-23 o EP-24. Reutiliza la confirmación, CSRF, idempotencia y recuperación del flujo T23. |
| Observaciones | Una descripción y su severidad se guardan como incidencia real de la tarea seleccionada por EP-25. Una tarea completada permanece disponible para consulta. |
| Habitaciones, reportes y campana | Habitaciones agrupa las tareas propias por cuarto. Reportes resume esas asignaciones. La campana consulta avisos personales y actualiza el contador al marcarlos como leídos. |

En la demo, la única asignación devuelta al capturar la pantalla ya estaba completada. La captura con la tarea abierta procede de PostgreSQL efímero durante la prueba funcional, donde se registró una observación y se probó la finalización. Se reutilizó el avatar genérico del proyecto y la imagen ilustrativa del patio.

## Revisión visual y teclado

Se ajustaron el alto de la bienvenida y el diámetro del gráfico tras comparar la pantalla de 1600 × 900 con la referencia. La barra lateral de escritorio mide entre 280 y 300 px. El contenido usa un máximo de 1420 px.

| Escritorio | Tablet y móvil |
| --- | --- |
| [1600 × 900](limpieza-1600.png) | [1024 × 768](limpieza-1024.png) |
| [1440 × 900](limpieza-1440.png) | [768 × 1024](limpieza-768.png) |
| [1366 × 768](limpieza-1366.png) | [390 × 844](limpieza-390.png) |
| [1280 × 720](limpieza-1280.png) | [360 × 800](limpieza-360.png) |

El recorrido comprobó las ocho resoluciones sin desplazamiento horizontal global. A 360 px verificó la apertura del menú con Enter, el cierre con Escape, la devolución del foco y los enlaces a las vistas del rol. [Menú móvil](menu-360.png) · [Resultados de accesibilidad y conteos](verificacion.json).

## Pruebas ejecutadas

| Comando | Resultado |
| --- | --- |
| `npm.cmd run typecheck --prefix frontend`, `npm.cmd run lint --prefix frontend`, `npm.cmd run build --prefix frontend` | Los tres finalizaron con código 0. |
| `pwsh -NoProfile -File frontend/scripts/e2e-t22.ps1` | Recepción, 5/5 en entorno efímero. |
| `pwsh -NoProfile -File frontend/scripts/e2e-t23.ps1` | Limpieza, 1/1. Asignación, inicio con respuesta perdida y recuperación, incidencia normal desde el panel, incidencia crítica, finalización desde registro rápido, aislamiento entre empleados y avisos. |
| `pwsh -NoProfile -File frontend/scripts/e2e-t21.ps1` con `E2E_T21_FILTER='(t24-accessibility\|t24a-board-accessibility)'` | T24, 2/2 en las pruebas de accesibilidad seleccionadas. El análisis de axe de portal y cuatro roles en 15 combinaciones de vista y ancho registró cero infracciones. [Informe de axe](regresion-t24/axe-vistas-listas.json). |
| `node frontend/tests/p24b4-visual.cjs` | Las cifras coincidieron con EP-22. Axe registró cero infracciones en el tablero a 1600, 768 y 360 px y en el menú móvil abierto. |
| `node frontend/tests/p24b2-compartidos.cjs` | Accesos y notificaciones de los cuatro roles en sesiones independientes de la demo. |

La aceptación visual por el responsable sigue pendiente. T24 y T24-A continúan en estado PARCIAL.
