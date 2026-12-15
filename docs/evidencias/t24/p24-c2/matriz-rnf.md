# RNF de salida de T24

| AT-NF | Evidencia local | Resultado y límite |
|---|---|---|
| 01 | HttpsCsrfTests, CsrfMiddlewareTests, ReservationAccessTests, NotificationsHttpsTests, CleaningTests, flujo-limpieza.spec.ts. Las cuatro modalidades de mutación pasan por el middleware global. Cookies, revocación cruzada, recursos ajenos y accesos por rol tienen aserciones independientes. | Parcial. El LLD contiene 36 mutaciones P0. Las pruebas de muestra y del middleware no acreditan por sí solas el 100 % de la matriz HTTP por operación. Ejemplo concreto: WebsiteContentTests comprueba un CUSTOMER rechazado en EP-60 y cambios autorizados en EP-62/63, sin una aserción independiente de denegación para cada uno de estos últimos. |
| 02 | RoomCatalogTests y WebsiteContentTests comprueban raster, tamaño, publicación y conservación ante fallo. DTO públicos y de limpieza verificados por RF-005/009/010/030. C1 usa datos sintéticos. | Verificación local de estas superficies. Logs C2 de texto revisados por patrones de clave privada, cabeceras de autenticación y contraseña de conexión. La red desplegada y los secretos operativos corresponden a T26/T29. |
| 03 | ReservationHttpConcurrencyTests, SimulatedPaymentTests, CancellationTests, StayTests, CleaningTests y OperationalConcurrencyTests. Bloqueos, exclusión PostgreSQL, idempotencia, conflictos y rollback. | Acreditada la variante local. [AT-X](matriz-e2e-y-at.md). |
| 09 | Cinco vistas listas, 360/768/1440 y 320 sin desenfoque con movimiento reducido. A 320 Tab alcanza el menú, Enter lo abre y Escape lo cierra y devuelve el foco. Tablero ADMIN con desplazamiento local de tabla. | 20 combinaciones con cero infracciones detectadas por axe. Revisión visual humana pendiente. [Resultados por vista](accesibilidad-final/axe-vistas-listas.json). |
| 11 | 10/10 pruebas de arquitectura. Siete módulos y contratos REST documentados, incluido EP-69. | Parcial. El host no registra un generador ni una ruta OpenAPI y no se localizó un artefacto OpenAPI versionado que permita cotejar operaciones, seguridad y errores. El catálogo Markdown de EP no permite ejecutar esa comparación. |
| 12 | 38 criterios locales contrastados y seis recorridos locales; Gherkin integral en [RF](matriz-rf.md) y [E2E](matriz-e2e-y-at.md). Cobertura por ruta de código en [CSV](cobertura.csv). | Objetivo de líneas alcanzado. La cláusula de invalidación de RF-037 y E2E-05 se conserva para T25. |
| 15 | ProblemDetailsMiddlewareTests (400/401/403/409/500), ReportingHttpsTests y trazas de auditoría C1. StayTests confirma ausencia de auditoría de éxito y outbox al abortar el check-out. | Muestra local acreditada. Métricas bajo carga corresponden a T28. |

## Revisión personal pendiente

1. En el portal, prueba búsqueda y selección con teclado a 360 px y a zoom del 200 %. Comprueba que se distinguen el foco, las fechas y los errores.
2. Con cada rol, abre y cierra el menú móvil usando Enter y Escape. Revisa el contraste de las etiquetas sobre el fondo, los estados y la legibilidad de las filas con nombres largos.
3. En recepción y limpieza, recorre una confirmación y el detalle de una tarea con teclado o lector de pantalla. Comprueba el orden anunciado y adónde vuelve el foco al cancelar.
4. Registra resolución, navegador, rol y observación en la [guía del estudiante](../guia-revision-manual.md). Los resultados personales permanecen pendientes.

Las referencias visuales y capturas históricas se conservan por interfaz: [portal y cliente](../rediseno-portal/revision.md), [recepción](../rediseno-recepcion/revision.md), [administración](../rediseno-admin/revision.md) y [limpieza](../rediseno-limpieza/revision.md).
