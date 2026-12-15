# T24-A — Defectos y accesibilidad

## Defectos identificados

| Defecto | Corrección | Verificación |
|---|---|---|
| La tabla de habitaciones del tablero ADMIN comprimía palabras a 360 px. | Ancho mínimo limitado a la tabla de la región «Habitaciones de la página»; se conserva desplazamiento local. | `t24a-board-accessibility.spec.ts` 1/1: scroll de región con teclado, sin scroll global y captura `accesibilidad/admin-tabla-360.png`. |
| El menú móvil de personal no respondía a Escape ni devolvía el foco. | Escape cierra el menú y devuelve foco al botón en el layout compartido. | Mismo test 1/1: abre con Enter, Escape, `aria-expanded=false`, foco devuelto y contorno visible. La primera ejecución falló esperando el enlace antes de que terminara de cargar el tablero; se sincronizó y repitió. |
| La primera compilación de las nuevas pruebas de precios usó una sobrecarga incompatible de xUnit. | Se ajustó la aserción para la validación síncrona; no hubo cambio productivo. | Unitarias 63/63 en la primera ejecución de T24-A. |
| T22 esperaba bloquear check-in, pero cuando la hora real de creación de la incidencia era posterior a las 14:30, el reloj fijo de estancia hacía que el bloqueo pareciera futuro. | El reloj de fixture usa el mayor entre UTC real y las 14:30 de Lima; la cabecera lo identifica como mínimo y no altera el reloj productivo. | Falló T22 4/5 con ingreso permitido en el fixture; después T22 5/5 y T23 1/1, incluida la comprobación de cabecera. |
| La primera comprobación SQL de reversión extrajo `pago` como último segmento de URL en vez del UUID. | La prueba busca y valida el segmento UUID antes de consultar la base efímera. | Primera corrida 12/13; repetición corregida 13/13 y desconexión 1/1. |

## Alcance visual y automatizado

Se inspeccionaron capturas existentes del portal, CUSTOMER, ADMIN, RECEPTIONIST y HOUSEKEEPING a 360 px. Esa inspección de imágenes es limitada: no demuestra foco, contraste numérico, uso de lector de pantalla ni equivalencia con la interacción real. En T24, axe examinó cinco vistas en 360/768/1440 sin violaciones después de esperar su carga; el archivo `../accesibilidad/axe-vistas-listas.json` conserva esos resultados. No se afirma una revisión visual humana ni una certificación WCAG.

Pendiente: inspección humana de foco visible y orden completo, contraste efectivo, formularios y errores, navegación móvil de los cuatro roles, cuadros de confirmación nativos, diálogos o detalles desplegables disponibles, Escape y retorno del foco. Las capturas no prueban esos comportamientos. Los términos «modal» y «drawer» deben contrastarse con los controles realmente implementados; no se debe inventar uno para pasar una prueba.

En las reglas consultadas, una incidencia se registra y se resuelve; no se encontró una acción de reapertura en el contrato revisado. No se implementó ni se declara probada una reapertura.
