# FASE 04 — Índice y guía de modelado

**Proyecto:** Hospedaje Vargas (HV-2026) · Fase 04 · 10/12/2026  
**Estado:** propuesta de modelado para revisión; no es implementación ni evidencia de pruebas.  
**Base normativa:** `docs/01-analisis-del-problema.md` a `docs/06-reglas-de-negocio.md` (sin cambios). RF/RNF/RN y DP conservan sus IDs. Si existe contradicción, detener el incremento y resolver mediante control de cambios. DP-01–10 pendientes de aprobación/comprobación. Un hospedaje, cinco actores, cuatro roles, siete módulos.

## 1. Objetivo y fuentes revisadas
Se revisaron los seis originales del paquete Fases 01 a 03, cotejados byte a byte con las copias disponibles. Se preservan los IDs PE01–06/OE01–06, AF, CA, FL-01–05, DP-01–10, RF-001–040, RNF-01–15, RN-001–020, AT-RF-001–040 y AT-X01–12. Estos modelos son una capa de análisis adicional y no sustituyen el contenido normativo. No se implementa backend, frontend, esquema físico, endpoints, ni se declaran pruebas de software. El AS-IS es hipotético. Las propuestas de Fase 03 requieren aprobación antes de implementar.

| Documento de entrada | Uso en esta fase |
|---|---|
| [01-analisis-del-problema.md](../01-analisis-del-problema.md) | Problemática, PE/OE e hipótesis |
| [02-alcance-y-objetivos.md](../02-alcance-y-objetivos.md) | AF/PA/PM, permisos, alcance y rúbrica |
| [03-actores-y-flujos.md](../03-actores-y-flujos.md) | FL, navegación y autorización |
| [04-requerimientos-funcionales.md](../04-requerimientos-funcionales.md) | RF, Gherkin y trazabilidad |
| [05-requerimientos-no-funcionales.md](../05-requerimientos-no-funcionales.md) | Atributos medibles y AT-NF |
| [06-reglas-de-negocio.md](../06-reglas-de-negocio.md) | DP, invariantes, transiciones y coordinación |

## 2. Entregables y convenciones
- [01-casos-de-uso.md](01-casos-de-uso.md): 40 especificaciones CU-001–040, con precondición, flujo, alternos, postcondición y prueba. CU-019/020/030 son internos, no actores externos; CU-035 incluye consulta ADMIN.
- [02-procesos-as-is-to-be.md](02-procesos-as-is-to-be.md): 9 procesos comparados y 2 modelos AS-IS/TO-BE en UML y BPMN 2.0 no ejecutable.
- [03-historias-de-usuario.md](03-historias-de-usuario.md): 20 HU, 38 RF P0 y 2 RF P1 cubiertos.
- [04-matriz-de-trazabilidad.md](04-matriz-de-trazabilidad.md): 40 filas RF, 20 RN, 15 RNF, 12 AT-X y 16 criterios.
- [05-revision-y-pendientes.md](05-revision-y-pendientes.md): hallazgos y prompt Codex.

### Archivos PlantUML
La vista general agrupa capacidades y no sustituye la matriz de permisos; los 7 diagramas de casos de uso detallan los CU. AD-xx = FL-xx, SD-xx = secuencia, ED-xx = estados. Los participantes técnicos son módulos o procesos internos; no representan microservicios ni actores externos nuevos. El modelo de dominio es conceptual y no impone tablas ni relaciones físicas.

#### Casos-de-uso
- [00-general](casos-de-uso/00-general.puml)
- [01-identity](casos-de-uso/01-identity.puml)
- [02-rooms](casos-de-uso/02-rooms.puml)
- [03-reservations](casos-de-uso/03-reservations.puml)
- [04-billing](casos-de-uso/04-billing.puml)
- [05-notifications](casos-de-uso/05-notifications.puml)
- [06-reporting](casos-de-uso/06-reporting.puml)
- [07-website](casos-de-uso/07-website.puml)

#### Actividades
- [01-administrador](actividades/01-administrador.puml)
- [02-recepcionista](actividades/02-recepcionista.puml)
- [03-limpieza](actividades/03-limpieza.puml)
- [04-cliente](actividades/04-cliente.puml)
- [05-visitante](actividades/05-visitante.puml)

#### Secuencias
- [01-registro-autenticacion](secuencias/01-registro-autenticacion.puml)
- [02-busqueda-cotizacion](secuencias/02-busqueda-cotizacion.puml)
- [03-reserva-concurrente](secuencias/03-reserva-concurrente.puml)
- [04-pago-expiracion](secuencias/04-pago-expiracion.puml)
- [05-cancelacion](secuencias/05-cancelacion.puml)
- [06-check-in](secuencias/06-check-in.puml)
- [07-check-out-limpieza](secuencias/07-check-out-limpieza.puml)
- [08-incidencia-mantenimiento](secuencias/08-incidencia-mantenimiento.puml)
- [09-publicacion-cache](secuencias/09-publicacion-cache.puml)
- [10-notificaciones-reportes](secuencias/10-notificaciones-reportes.puml)

#### Estados
- [01-reserva](estados/01-reserva.puml)
- [02-pago](estados/02-pago.puml)
- [03-tarea-limpieza](estados/03-tarea-limpieza.puml)
- [04-ocupacion](estados/04-ocupacion.puml)
- [05-limpieza](estados/05-limpieza.puml)
- [06-operatividad](estados/06-operatividad.puml)

#### Procesos
- [01-as-is-hipotetico](procesos/01-as-is-hipotetico.puml)
- [02-to-be-integrado](procesos/02-to-be-integrado.puml)

#### Conceptual
- [01-dominio](conceptual/01-dominio.puml)

## 3. Cómo abrir los diagramas
En VS Code, abrir la carpeta raíz HospedajeVargas. Usar una extensión PlantUML confiable y un renderizador local con Java y Graphviz, si los requiere. Abrir cualquier `.puml` y elegir la acción de vista previa de la extensión. Para validar todos con un JAR local de PlantUML, desde la raíz del repositorio (PowerShell):

```powershell
java -jar C:\ruta\plantuml.jar -checkonly -charset UTF-8 -r docs/diagramas
java -jar C:\ruta\plantuml.jar -tsvg -charset UTF-8 -r docs/diagramas
```

Los comandos son orientativos; ajustar ruta y versión del renderizador. Los `.bpmn` se pueden intentar importar en un modelador BPMN 2.0 compatible (p. ej. Bizagi/Camunda), revisando carriles, nombres y geometría. No son flujos ejecutables. No enviar documentos o datos privados a servidores públicos de diagramación.

## 4. Cierre
Se verifican estructura, conteos, IDs, enlaces y referencias XML; no hay motor PlantUML instalado ni acceso de red para obtenerlo, por lo que no se ejecuta render ni validación sintáctica completa. BPMN se verifica como XML con referencias y alcance, no contra XSD ni importación visual. Revisar la legibilidad en VS Code/Bizagi antes de entregar. Fase 05 HLD debe basarse en los RF/RNF/RN y los hallazgos, no implementar aún.
