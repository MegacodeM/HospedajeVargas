# P24-B2 · Panel de recepción

**Demo local del 12 de diciembre de 2026.** Entra con la cuenta sintética `recepcion@demo.test`. El comando `pwsh -NoProfile -File .\scripts\t24b-demo.ps1 credenciales` permite consultar su contraseña desde la raíz del proyecto. [Abrir recepción](https://127.0.0.1:60421/receptionist)

## Comparación visual

[Referencia y captura a igual escala](comparacion.jpg) · [Escritorio 1648 × 928](recepcion-1648.png) · [Tablet 768 px](recepcion-768.png) · [Móvil 360 px](recepcion-360.png) · [Menú móvil](menu-360.png)

Se compararon la referencia y la implementación en Chromium. Se ajustó la altura del bloque de perfil para alinear la navegación con la referencia y se redujo el diámetro del gráfico para que la última fila entrara en la primera pantalla a 1648 × 928. En móvil, cada reserva distribuye su código, habitación, fecha y estado en varias líneas. Hay capturas adicionales a 390, 1024, 1440 y 1920 px.

Las acciones de ingreso y salida abren las listas filtradas en CONFIRMADA y CHECK_IN. Desde el detalle se mantienen las verificaciones y confirmaciones de T22. El botón junto a una estancia abre su reserva específica. El enlace **Ver tablero operativo** conserva la agenda por fecha, el paginador de habitaciones, los tres estados independientes, las incidencias, las tareas y las alertas.

## Qué representa cada cifra

| Elemento | Fuente y alcance |
| --- | --- |
| Reservas con llegada hoy | Total de EP-35 filtrado por fecha de llegada, entre el día de Lima y el siguiente. Se muestran hasta tres filas y hay acceso al listado filtrado. |
| Check-in previstos hoy | Reservas confirmadas con llegada en esa fecha en todas las páginas de EP-19, deduplicadas por ID. |
| Check-out previstos hoy | Estancias activas en EP-35 cuya fecha prevista de salida es hoy en Lima. |
| Huéspedes alojados | Suma del número de huéspedes registrado en todas las reservas en CHECK_IN. |
| Gráfico | Una categoría por habitación. Primero se identifican las ocupadas. Entre las libres se distingue bloqueo u operatividad restringida, después las limpias y operativas. El resto conserva su propia categoría. La disponibilidad para una estancia futura se consulta por fechas. |
| Próximos check-out | Hasta tres estancias activas ordenadas por fecha de salida y código. Se muestra la fecha registrada. La lista y la agenda operativa omiten nombres y contactos de huéspedes. |
| Campana | Total devuelto por EP-52 con `unread=true`. La consulta se renueva al navegar y tras marcar como leído un aviso. |

Para agregar datos paginados, el tablero comprueba paginación, cardinalidad e identificadores repetidos antes de presentar los indicadores. Una inconsistencia ofrece reintento. Las lecturas pertenecen al momento de la consulta. Los estados de limpieza, bloqueo y ocupación pueden cambiar durante la operación.

## Recursos gráficos

Se utilizó generación integrada para dos ilustraciones académicas, optimizadas en WebP. El fondo representa un patio colonial de Ayacucho al atardecer, con arcos, balcones de madera, lámparas cálidas y flores. La imagen generada mide 1672 × 941 y se exportó a 1920 × 1080. El avatar es una ilustración profesional de recepción con uniforme y pañuelo granate, exportada a 512 × 512. El logotipo utiliza el vector existente en blanco.

[Fondo del patio](../../../../frontend/public/images/dashboard/patio-recepcion.webp) · [Avatar](../../../../frontend/public/images/avatars/recepcion.webp) · [Logotipo](../../../../frontend/public/images/brand/hospedaje-vargas-blanco.svg)

## Verificación

**Resultado final:** typecheck, lint y build aprobados. T22 pasó 5/5 en 1,7 minutos. Las once capturas analizadas para ancho de página quedaron sin desbordamiento global. Axe terminó con cero hallazgos en las siete combinaciones de vista y ancho seleccionadas. Los tres recorridos de componentes compartidos pasaron.

Entorno Windows, Chromium Playwright, ASP.NET Core local y PostgreSQL. Incremento sobre el árbol de trabajo de `8ccb6d4`. G-UI y T22 son las dependencias de esta revisión. Los contratos principales son EP-19, EP-35/36, EP-40/41 y EP-52/53.

- `npm run typecheck`, `npm run lint` y `npm run build` desde `frontend`.
- `pwsh -NoProfile -File frontend/scripts/e2e-t22.ps1` utiliza la base efímera y el reloj del fixture. La primera pasada detectó desbordamiento en un código largo de reserva a 360 px y la reasignación dependía de la tarea creada en ese escenario. Se corrigió el ajuste del título. Otra pasada coincidió con la recarga del layout durante el acceso. Se sincronizó la prueba con la respuesta HTTP del login.
- El recorrido visual comprueba el total de habitaciones y el contador de avisos contra la API, los siete anchos, los enlaces laterales, las cuatro acciones rápidas, el detalle de check-out, el menú de cuenta, el drawer, Escape, el retorno del foco y el cierre de sesión. El flujo que ejecuta realmente el check-out se prueba en el entorno efímero.
- En sesiones separadas se verificaron los layouts y avisos de ADMIN, HOUSEKEEPING y CUSTOMER, además del tablero y del filtro de reservas administrativos.
- La revisión humana de fidelidad, la accesibilidad integral y los criterios anteriores de T24 y T24-A siguen pendientes.

[Resultados por vista y ancho](comprobaciones.json) · [Nueva reserva](nueva-reserva-390.png) · [Limpieza](limpieza-390.png) · [Estancia activa](estancia-768.png) · [Capturas de la regresión](regresion/)
