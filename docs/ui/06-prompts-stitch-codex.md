# UI-06 — Prompts para Stitch y Codex
**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 08** · 10/12/2026 · **Estado:** diseño propuesto, no código ni pruebas ejecutadas.

Utilizar después de consolidar F09. Stitch se utiliza para referencia de diseño opcional; no es fuente de reglas ni se promete exportación compatible. Las imágenes están en `docs/ui-references/`; adjuntar la apropiada si la herramienta lo permite. No enviar datos privados. No generar integración falsa. Los prompts no se han ejecutado.
## Prompt base para Stitch (prefijo compartido)
```text
Diseña una interfaz web profesional en español (Perú) para Hospedaje Vargas, prototipo académico de UN hospedaje con múltiples habitaciones. Usa granate #800020, acento #A6193C, blanco #FFFFFF, fondo #F7F5F6, Inter o sans-serif. Glassmorfismo moderado solo en topbar, modales y paneles laterales flotantes; sidebar fijo granate opaco, tablas, tarjetas y formularios opacos; no fondo fotográfico en dashboard. Diseña variantes escritorio 1440, tablet 768 y móvil 360. Contraste mínimo 4.5:1 texto normal, foco visible, estados con texto e icono, etiquetas claras, controles táctiles 44px objetivo. Incluye estados carga, vacío, error, conflicto y confirmación. Usa cifras/fechas sintéticas rotuladas como DEMOSTRACIÓN. No inventes funciones, endpoints, disponibilidad, dirección, servicios reales ni reportes. Pago solamente simulado: sin tarjeta/CVV. No multiempresa, IA ni aplicaciones adicionales. La salida es maqueta de referencia, no software implementado.
```
## ST-01 — Visitante
```text
Usa el prompt base y la referencia visitante.png. Diseña inicio público con logo, Inicio, Habitaciones, Servicios, Nosotros, Contacto, Iniciar sesión y Reservar; hero accesible, fechas entrada/salida y huéspedes, catálogo con foto/tipo/capacidad/precio orientativo y detalle. Incluye catálogo filtrado por fechas y paginación, resultados vacíos, ficha de habitación, política, registro CUSTOMER y login. No muestres números internos de habitaciones ni disponibilidad sin fechas. Galería ampliada P1 opcional. Respeta PUB-01..04 y AUTH-01/02.
```
## ST-02 — Cliente
```text
Usa el prompt base y cliente.png. Mantén exactamente el mismo portal público tras iniciar sesión, sin sidebar, con Mis reservas, notificaciones y cuenta. Diseña reserva por pasos: cotización por noche BASE/FESTIVE, fechas, huéspedes, contacto mínimo, política y aceptación; pago simulado con plazo del servidor, aprobación/rechazo/vencimiento, confirmación por código, mis reservas, detalle, cancelación y constancia interna no fiscal. No tarjeta ni saldo real. Ante precio cambiado pedir aceptación nueva; no afirmar bloqueo antes de crear reserva. Perfil P1. CLI-01..05, COM-01/02.
```
## ST-03 — Administrador
```text
Usa el prompt base, administrador.png y alternativa-admin-opaco.png. Diseña panel con sidebar, agenda, tres estados por cuarto, métricas obtenidas de API con alcance/periodo, personal y roles, tipos, habitaciones/foto/publicación, tarifas base/festivas, reservas, estancia, asignación, incidencias/mantenimiento, reportes simulados y auditoría. Incluye página web: editar título/descripción/nombre, portada, servicios, contacto, texto complementario de política (reglas ejecutables solo lectura); galería P1. Guardar por sección, preview separado. No inventar KPIs globales ni ejecución de tareas por ADMIN. No editor visual libre. ADM-01..09, OPS-01..07.
```
## ST-04 — Recepción
```text
Usa el prompt base, recepcionista.png y alternativa-recepcion-opaco.png. Diseña agenda, disponibilidad por fechas (inventario activo), lista por código/estado/periodo, nueva reserva presencial/telefónica con contacto mínimo, cotización y pago simulado, detalle, check-in con verificación física, check-out y tarea automática, asignar limpieza, incidencias y notificaciones. Tres dimensiones independientes de habitación. No reportes globales, usuarios, cambio de tarifas o resolución de bloqueo. No búsqueda por DNI/nombre sin contrato. Selector de trabajadores es diseño pendiente de UI-H01, no conceder acceso ADMIN. OPS-01..07.
```
## ST-05 — Limpieza
```text
Usa el prompt base, limpieza.png y alternativa-limpieza-drawer.png. Diseña interfaz móvil primero: Mis tareas asignadas, estado, número de habitación, próxima llegada, marcas de inicio/fin; detalle flotante o móvil; acciones Iniciar y Finalizar y Registrar incidencia NORMAL/CRITICA con descripción. Solo tarea propia. Sin datos de huéspedes, pagos, reporte global, porcentaje de limpieza ficticio, pausa, fotos adjuntas ni actualización directa de estado. Avisos propios. Si crítica, limpieza finalizada no implica operatividad. LIM-01..03.
```
## CODEX-UI-00 — Auditoría solo lectura (después de F09)
```text
Actúa como arquitecto frontend y especialista UX accesible. Revisa docs/10-diseno-UI-UX.md, docs/ui/ y docs/ui-references/. Contrasta docs/03-actores-y-flujos.md, docs/04-requerimientos-funcionales.md, docs/05-requerimientos-no-funcionales.md, docs/06-reglas-de-negocio.md, docs/lld/01-api-rest.md y 08-arquitectura-LLD.md. Comprueba 32 fichas, 68 EP, 40 RF, 15 RNF, 20 RN, 5 actores y permisos, glassmorfismo selectivo, portal compartido, DTO/CSRF/K/ProblemDetails, responsive y estados. Revisa UI-H01–06 y pendientes H-01/02/04. No programes, no instales herramientas, no cambies contratos, no apruebes políticas ni inventes pruebas. Devuelve hasta 10 hallazgos con gravedad, ruta, ID y recomendación; indica si se puede aprobar diseño para SDD.
```
## CODEX-UI-01 — Implementación futura (no ejecutar ahora)
```text
Una vez aprobadas las especificaciones F09 y el incremento backend correspondiente, lee AGENTS.md, tarea SDD activa y solo fichas UI/EP necesarias. Implementa primero shell compartido, tokens, cliente API typed y guardas; luego una vertical por vez: portal y autenticación, reservas/pagos, recepción/limpieza, administración/contenido, avisos/reportes. Usa React + TypeScript + Tailwind y contratos reales, no mock runtime. No crear endpoint no aprobado ni ampliar permisos para llenar una maqueta. Aplica CSRF, idempotencia, errores, accesibilidad y responsive. Usa datos sintéticos de tests etiquetados, no valores duros del prototipo. Ejecuta solo pruebas del incremento, registra archivos cambiados, resultados reales y pendientes en STATUS.md; detente al completar tarea. No generar todo de una vez ni modificar documentación sin registrar cambio. Respeta P1 diferido, no prometer conformidad WCAG ni inventar resultados.
```
## Orden de incrementos UI (referencia F09)
Shell/tokens → AUTH/PUB → CLI (requiere Rooms/Billing/Reservations) → OPS/LIM (requiere operaciones/Rooms) → ADM configuración y reportes/Website → COM notificaciones → accesibilidad/performance y E2E. Puede ajustarse a tareas verticales de backend; no desarrollar pantallas sin contrato aprobado. El paquete final F09 contendrá todos los prompts de proyecto, no solo estos.
