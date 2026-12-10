# FASE 08 — Diseño UX/UI
**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 08** · 10/12/2026 · **Estado:** diseño propuesto, no código ni pruebas ejecutadas.

## 1. Alcance y fuentes
Un hospedaje, 5 actores, 4 roles autenticados, 7 módulos. SPA React + TypeScript + Vite + Tailwind; PostgreSQL como autoridad, Redis para contenido público. El visitante y CUSTOMER comparten portal; tres paneles internos. 40 RF (38 P0, 2 P1), 15 RNF, 20 RN, 68 EP, 52 escenarios Gherkin. Esta fase no cambia contratos, no genera frontend, no instala herramientas. Diseños gráficos son referencias, no datos reales ni captura de aplicación funcional. El nombre, cantidades, precios, fotos, servicios y fechas de maquetas son sintéticos. Consultar los documentos originales de F01–07 como fuente de negocio, especialmente [actores](03-actores-y-flujos.md), [RF](04-requerimientos-funcionales.md), [RNF](05-requerimientos-no-funcionales.md), [RN](06-reglas-de-negocio.md), [HLD](07-arquitectura-HLD.md), [LLD](08-arquitectura-LLD.md), [API](lld/01-api-rest.md) y [BD](09-diseno-postgresql.md). Si existe contradicción, no resolver en frontend: registrar cambio y obtener aprobación.
## 2. Objetivos UX
- Visitante encuentra habitación, precio orientativo y condiciones sin registro; cliente conserva selección al autenticarse y recibe confirmación solo tras commit.
- Recepción atiende por un flujo corto y distingue estado de reserva, estado actual de habitación y disponibilidad por fechas.
- Limpieza usa interfaz móvil con tareas propias, dos acciones principales y registro de incidencias, sin datos del huésped.
- ADMIN controla inventario, tarifas, personal, operación, reportes y contenido público sin cambiar código. No existe rol webmaster.
- Diseño profesional, granate/blanco, glassmorfismo selectivo únicamente topbar, modal y drawer flotante. Tarjetas, sidebar fijo, formularios y tablas opacos. Accesibilidad y rendimiento RNF-08/09.
## 3. Mapa de entregables
| Archivo | Contenido |
|---|---|
| [01-sistema-de-diseno.md](ui/01-sistema-de-diseno.md) | Tokens, componentes visuales, responsive, WCAG y contraste |
| [02-navegacion-y-pantallas.md](ui/02-navegacion-y-pantallas.md) | 32 fichas UX, roles, estados, acciones y endpoints |
| [03-componentes-y-contratos.md](ui/03-componentes-y-contratos.md) | Arquitectura React propuesta, API, validaciones, errores y flujos |
| [04-trazabilidad.md](ui/04-trazabilidad.md) | 68 EP, 40 RF, 15 RNF, 20 RN y 16 criterios |
| [05-referencias-visuales.md](ui/05-referencias-visuales.md) | 8 PNG originales; ajustes obligatorios y wireframes |
| [06-prompts-stitch-codex.md](ui/06-prompts-stitch-codex.md) | Prompts por actor, revisión y posterior implementación |
| [07-validacion-y-pendientes.md](ui/07-validacion-y-pendientes.md) | QA, brechas, decisiones y fuentes revisadas |
| [08-indice-diagramas.md](ui/08-indice-diagramas.md) | Diagramas de navegación PlantUML |
## 4. Criterio de entrega
Fase documental: todas las acciones planificadas tienen contrato existente o brecha explícita; P1 se oculta si no se implementa; no fingir persistencia. Fase 09 debe consolidar esta carpeta con F01–07 y prompts, plan de pruebas y DevOps. No se requiere abrir Codex ahora. Las propuestas H-01/H-02/H-04, DP-01–10, LLD-DP y BD-DP siguen pendientes según sus archivos, además de UI-H01–06 y UI-DP01–05 de F08. Aprobación del MVP, caso real/simulado y disponibilidad de infraestructura son necesarias antes de programar las tareas afectadas.
