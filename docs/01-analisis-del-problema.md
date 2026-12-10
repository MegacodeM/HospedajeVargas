# FASE 01 — Identificación y análisis de la problemática

**Proyecto:** Hospedaje Vargas  
**Curso:** Arquitectura de Software  
**Ubicación objetivo:** provincia de Huamanga, Ayacucho, Perú  
**Fecha de corte de fuentes:** 9 de diciembre de 2026  
**Versión:** 1.0 — propuesta de análisis, pendiente de validación del establecimiento  
**Ruta en el repositorio:** `docs/01-analisis-del-problema.md`

## 1. Identificación del proyecto

**Título:** Desarrollo de un sistema web para la gestión de reservas y operaciones de habitaciones del Hospedaje Vargas mediante una arquitectura de monolito modular en Huamanga, Ayacucho.

Se propone una aplicación web para un único establecimiento con múltiples habitaciones. El proyecto tiene fines académicos y un plazo objetivo de cinco días de desarrollo asistido por Codex. No se ha confirmado si Hospedaje Vargas es un negocio real o un nombre de demostración, ni su dirección, inventario, tarifas o procesos actuales. Se utilizarán datos ficticios identificados como tales mientras no exista información interna autorizada. No se atribuirán deficiencias comprobadas al establecimiento sin evidencia.

Decisiones de alcance: monolito modular, Clean Architecture simplificada, PostgreSQL, siete módulos, cinco actores y cuatro roles autenticados. Una sola aplicación React/TypeScript y una API ASP.NET Core/C#. Redis, Nginx, Docker Compose, GitHub Actions y Cloudflare constituyen la infraestructura propuesta. SDD se interpreta provisionalmente como Spec-Driven Development; confirmar con el docente.

## 2. Realidad problemática

### 2.1. Contexto internacional

El sector turístico demanda servicios de alojamiento capaces de responder a fluctuaciones en los viajes y en la ocupación. ONU Turismo publicó el 7 de diciembre de 2026 que entre enero y septiembre se estimaron 1 200 millones de llegadas turísticas internacionales, un aumento del 1,3 % interanual [F01]. El comportamiento variable de la demanda constituye un contexto para estudiar la coordinación de reservas y recursos. Estas estadísticas no miden el nivel de digitalización de los hospedajes.

### 2.2. Contexto nacional

En el Perú, la actividad turística genera demanda de alojamiento, transporte y otros servicios. Los datos del MINCETUR permiten dimensionar la importancia del sector [F02, F03].

| Indicador nacional | Periodo | Valor |
|---|---|---:|
| Visitantes internacionales (incluye excursionistas) | Enero-octubre 2026 | 3 424 872 (-1,2 % interanual) |
| Turistas internacionales (con pernoctación) | Enero-octubre 2026 | 2,84 millones, cifra redondeada |
| Viajes de turismo interno | Enero-septiembre 2026 | 36 millones |
| Establecimientos de hospedaje, indicador del observatorio | Enero-julio 2026 | 30 135 (+5,0 % interanual) |
| Arribos a hospedajes | Enero-julio 2026 | 41 980 538 (+18,7 % interanual) |

Fuente: observatorios del MINCETUR [F02, F03], consultados al 9 de diciembre de 2026. Los periodos son distintos y los indicadores no deben sumarse. Los arribos no equivalen necesariamente a personas únicas ni a reservas en línea. El crecimiento sectorial no prueba que un alojamiento específico tenga fallas operativas.

### 2.3. Contexto regional y local

Ayacucho cuenta con una importante actividad turística vinculada a sus festividades. Las celebraciones de Semana Santa y Carnaval concentran visitantes y crean oportunidades económicas para el alojamiento. La variabilidad de esta demanda exige ajustar la oferta y coordinar la atención de los huéspedes.

| Indicador | 2024 | 2025 | Variación 2025/2024 |
|---|---:|---:|---:|
| Oferta promedio de establecimientos de hospedaje en la región Ayacucho | 658 | 683 | +3,9 % |
| Arribos a establecimientos de hospedaje en la región Ayacucho | 416 772 | 398 278 | -4,4 % |

Fuente: Reporte Regional de Turismo Ayacucho 2025, información a marzo de 2026 [F04, F05]. El catálogo oficial del MINCETUR identifica el reporte; las cifras se consultaron en una copia secundaria. El PDF original no pudo abrirse directamente durante esta revisión. Antes de la entrega académica, descargar el documento oficial y cotejar sus cifras. Son datos regionales, no exclusivos de Huamanga.

La coexistencia de mayor oferta y menores arribos anuales señala un contexto de competencia y demanda variable, sin establecer por sí sola una caída de la ocupación o de los ingresos de cada establecimiento. Para ello se requieren datos de habitaciones, noches disponibles, tarifas y ocupación efectiva.

| Evento | Dato reportado | Fuente |
|---|---|---|
| Carnaval Ayacuchano 2026 | Más de 30 000 visitantes y más de S/ 49 millones de movimiento económico | DIRCETUR, vía Andina, 25/02/2026 [F06] |
| Semana Santa 2026 | Más de 31 000 visitantes y más de S/ 30 millones de movimiento económico | DIRCETUR, vía Andina, 09/04/2026 [F07] |
| Días previos a Semana Santa 2026 | Reservas reportadas entre 50 % y 60 %, frente a 70 %–80 % en fechas comparables de otros años | Jornada, 27/03/2026 [F08] |
| Fiestas Patrias 2026 | Fiscalización de tres hoteles del distrito de Ayacucho, con deficiencias de higiene detectadas en uno e irregularidades administrativas | Ministerio Público, 27/07/2026 [F09] |

Los importes de Carnaval y Semana Santa representan movimiento económico turístico general, no ingresos hoteleros. Los porcentajes de reservas son estimaciones sectoriales previas a la celebración, no tasas finales de ocupación. El reporte periodístico vincula la menor dinámica de reservas con problemas de transporte y mayores costos; el software no puede resolver estos factores externos. La fiscalización corresponde a otros establecimientos y no es evidencia sobre Hospedaje Vargas.

### 2.4. Problemática específica del caso de estudio

Para el caso académico Hospedaje Vargas se identifica la necesidad de contar con una plataforma que integre la búsqueda y reserva de habitaciones con las operaciones de recepción, limpieza, tarifas, pagos y administración web. En periodos de afluencia festiva, la falta de coordinación entre estos procesos, si se verifica, podría incrementar el riesgo de errores, demoras y pérdida de oportunidades de alojamiento.

Si las solicitudes presenciales, telefónicas y digitales se registran en medios separados, existe el riesgo de ofrecer la misma habitación a diferentes clientes para fechas coincidentes. Si los precios y políticas no se actualizan de manera centralizada, el visitante podría recibir información inconsistente. Si recepción y limpieza no comparten estados operativos, una habitación desocupada podría confundirse con una habitación preparada para el ingreso. Asimismo, registros de pagos y reservas dispersos dificultarían la elaboración de reportes y la revisión de operaciones.

Estas dificultades constituyen hipótesis de análisis, no hallazgos medidos. El proyecto busca atenderlas mediante una única fuente confiable de información, controles transaccionales, autorización por roles y flujos operativos verificables. No pretende solucionar la totalidad de la problemática turística de Ayacucho, garantizar ingresos ni sustituir inspecciones sanitarias.

## 3. Causas y consecuencias

| ID | Causa directa hipotética | Consecuencia potencial | Evidencia requerida |
|---|---|---|---|
| C01 | Registros de reservas dispersos o manuales | E01: duplicidad, errores y pérdida de información | Entrevista a recepción y revisión de registros anonimizados |
| C02 | Disponibilidad y precios desactualizados | E02: demoras de búsqueda, información contradictoria y reservas fallidas | Comparar catálogo, inventario y tarifas |
| C03 | Comunicación insuficiente entre recepción y limpieza | E03: retrasos en la preparación y riesgo de ingreso prematuro | Observar check-out y asignación de limpieza |
| C04 | Registros de pagos y operaciones no integrados | E04: dificultad para conciliar pagos y elaborar reportes | Revisar flujo administrativo y registros autorizados |
| C05 | Contenido público de difícil actualización | E05: menor autonomía del administrador y desinformación al visitante | Verificar canales web y procedimiento de actualización |
| C06 | Ausencia de controles de acceso y trazabilidad, si se confirma | E06: cambios no autorizados y dificultad de seguimiento | Revisar permisos y registro de cambios |

Factor externo comprobado: variabilidad de la demanda y problemas de conectividad vial durante Semana Santa 2026 [F08]. No se considera una causa interna que el sistema pueda eliminar. Efectos indirectos potenciales: insatisfacción, pérdida de oportunidades de venta y menor eficiencia. No se cuantifican sin mediciones.

## 4. Formulación del problema

**Problema central preliminar:** dificultad para gestionar de manera integrada las reservas, la disponibilidad de habitaciones y las operaciones internas de un establecimiento de hospedaje durante periodos de demanda turística variable en Huamanga.

**Problema general (PG):** ¿Cómo desarrollar un sistema web basado en una arquitectura de monolito modular que permita gestionar de manera integrada las reservas, disponibilidad y operaciones de habitaciones del Hospedaje Vargas en Huamanga, Ayacucho?

| ID | Problema específico |
|---|---|
| PE01 | ¿Cómo centralizar la búsqueda, disponibilidad y registro de reservas, evitando la superposición de fechas? |
| PE02 | ¿Cómo gestionar tarifas y pagos de forma consistente y facilitar el seguimiento de las operaciones? |
| PE03 | ¿Cómo coordinar el ingreso, salida y limpieza de habitaciones, evitando la asignación de habitaciones no preparadas? |
| PE04 | ¿Cómo permitir la administración del contenido web y la consulta de información actualizada por los visitantes y clientes? |
| PE05 | ¿Cómo organizar el sistema en módulos mantenibles y garantizar los permisos de cada actor? |
| PE06 | ¿Cómo verificar el funcionamiento, rendimiento y escalabilidad de la aplicación y desplegarla mediante un proceso reproducible? |

## 5. Árbol de problemas (preliminar)

```mermaid
flowchart BT
  C1[Registros de reservas dispersos] --> P[Dificultad de gestión integrada de reservas y operaciones]
  C2[Disponibilidad y precios desactualizados] --> P
  C3[Coordinación limitada entre recepción y limpieza] --> P
  C4[Pagos y operaciones no integrados] --> P
  C5[Contenido web de difícil actualización] --> P
  C6[Controles de acceso y trazabilidad insuficientes] --> P
  P --> E1[Errores y reservas superpuestas]
  P --> E2[Demoras e información contradictoria]
  P --> E3[Habitaciones no preparadas a tiempo]
  P --> E4[Dificultad de conciliación y reportes]
  P --> E5[Desinformación y menor autonomía]
  P --> E6[Riesgo de cambios no autorizados]
  E1 --> F[Menor eficiencia y satisfacción potencial]
  E2 --> F
  E3 --> F
  E4 --> F
  E5 --> F
  E6 --> F
```

Las causas internas y efectos representados requieren validación de campo. No constituyen un diagnóstico definitivo.

## 6. Árbol de objetivos (propuesto)

```mermaid
flowchart BT
  M1[Centralizar reservas y controlar fechas] --> O[Gestionar integralmente reservas y operaciones de habitaciones]
  M2[Actualizar disponibilidad y tarifas] --> O
  M3[Coordinar recepción y limpieza] --> O
  M4[Integrar pagos y reportes] --> O
  M5[Facilitar la edición del contenido público] --> O
  M6[Aplicar autorización y auditoría] --> O
  O --> F1[Reducir errores de reservas]
  O --> F2[Ofrecer información consistente]
  O --> F3[Facilitar la preparación oportuna]
  O --> F4[Mejorar el control administrativo]
  O --> F5[Facilitar el acceso a información]
  O --> F6[Mejorar seguridad y trazabilidad]
  F1 --> B[Contribuir a la eficiencia y experiencia del huésped]
  F2 --> B
  F3 --> B
  F4 --> B
  F5 --> B
  F6 --> B
```

Los fines representan resultados esperados, no impactos ya demostrados.

## 7. Justificación

**Social:** facilitar al visitante la consulta de habitaciones, servicios, disponibilidad y precios; permitir al cliente reservar sin desplazarse y consultar sus propias reservas. El diseño responsive favorece el uso desde celulares. La contribución a la satisfacción deberá evaluarse.

**Económica:** reducir tareas repetitivas y errores que podrían generar pérdidas de oportunidades, y facilitar el seguimiento de ocupación e ingresos. El sistema no garantiza incrementos de ingresos ni elimina la estacionalidad. Los pagos serán simulados en la primera versión académica.

**Operativa:** integrar recepción y limpieza mediante estados independientes de ocupación, limpieza y operatividad; generar tareas después de la salida y restringir el check-in si la habitación no está preparada. Proporcionar información consistente para administrar habitaciones, reservas y tarifas.

**Tecnológica:** el monolito modular permite definir límites de responsabilidad dentro de una unidad de despliegue. PostgreSQL proporciona transacciones y restricciones de integridad; Redis se utilizará para consultas no críticas. La separación modular, pruebas automatizadas y despliegue reproducible permiten demostrar atributos de calidad sin introducir microservicios innecesarios.

**Académica:** aplicar los conocimientos de Ingeniería de Sistemas y Arquitectura de Software a un caso local, con requerimientos trazables, HLD/LLD, SDD, seguridad, pruebas, escalabilidad, caché y DevOps. El cumplimiento de la rúbrica deberá acreditarse mediante evidencias, no por la sola mención de herramientas.

## 8. Objetivos

### 8.1. Objetivo general (OG)

Desarrollar un sistema web basado en una arquitectura de monolito modular para gestionar las reservas, disponibilidad y operaciones de habitaciones del Hospedaje Vargas en Huamanga, Ayacucho, integrando los procesos de clientes, recepción, limpieza y administración, y verificando su funcionamiento y atributos de calidad mediante pruebas y un despliegue reproducible.

### 8.2. Objetivos específicos

| ID | Objetivo específico | Problema asociado | Evidencia de cumplimiento propuesta |
|---|---|---|---|
| OE01 | Implementar búsqueda y gestión de reservas con disponibilidad por fechas y control de superposiciones. | PE01 | Flujo E2E y prueba concurrente sobre PostgreSQL |
| OE02 | Gestionar tarifas normales y festivas, pagos simulados y reportes de operaciones. | PE02 | Pruebas de cálculo, registro y consulta de reportes |
| OE03 | Integrar check-in, check-out, asignación y ejecución de limpieza e incidencias. | PE03 | Prueba E2E del ciclo operativo y rechazo de check-in no permitido |
| OE04 | Desarrollar un portal público responsive con contenido editable por el administrador y acceso a reservas del cliente. | PE04 | Demostración de edición y publicación y prueba E2E |
| OE05 | Diseñar e implementar siete módulos con contratos, persistencia PostgreSQL y autorización por roles. | PE05 | HLD, LLD, ADR, pruebas arquitectónicas y de permisos |
| OE06 | Evaluar rendimiento y calidad, incorporar caché y escalabilidad, y configurar CI/CD, DNS, CDN y despliegue. | PE06 | Resultados reales de xUnit, Playwright, k6, EXPLAIN ANALYZE y pipeline |

## 9. Alcance inicial y actores

El MVP cubre un establecimiento, múltiples habitaciones y reservas de una habitación por operación como simplificación propuesta. No se implementarán multiempresa, multisucursal, microservicios, IA, pagos bancarios reales, facturación electrónica, gestión laboral, inventario de limpieza ni un CMS avanzado. La información personal de huéspedes será ficticia en la demostración pública.

| ID | Actor | Acceso y función |
|---|---|---|
| ACT-001 | Administrador (`ADMIN`) | Gestión del hospedaje, personal, habitaciones, tarifas, reservas, reportes y contenido público |
| ACT-002 | Recepcionista (`RECEPTIONIST`) | Reservas, pagos simulados, check-in/out y asignación de limpieza |
| ACT-003 | Personal de limpieza (`HOUSEKEEPING`) | Solo tareas asignadas, inicio/finalización e incidencias; sin acceso innecesario a datos de huéspedes |
| ACT-004 | Cliente (`CUSTOMER`) | Búsqueda, reserva, pago simulado, cancelación según reglas y consulta de reservas propias |
| ACT-005 | Visitante (anónimo) | Consulta pública de habitaciones, servicios y disponibilidad; autenticación requerida para reservar |

El cliente autenticado continúa en el mismo portal público; no tiene un dashboard separado. Los tres roles de personal sí tendrán paneles propios. Diseño granate y blanco, responsive, con glassmorfismo selectivo solo en barras superiores, modales y paneles laterales flotantes. Las tablas y formularios serán legibles y preferentemente opacos.

## 10. Módulos y reglas arquitectónicas iniciales

| ID | Módulo | Responsabilidad | Causas que aborda |
|---|---|---|---|
| MOD-01 | Identity | Identidad, perfiles, roles y permisos | C06 |
| MOD-02 | Rooms | Habitaciones, tipos, imágenes, limpieza y mantenimiento | C02, C03 |
| MOD-03 | Reservations | Disponibilidad por fechas, reservas, cancelación, check-in/out | C01, C02, C03 |
| MOD-04 | Billing | Tarifas, cálculo de precios y pagos simulados | C02, C04 |
| MOD-05 | Notifications | Confirmaciones y avisos internos | C01, C03 |
| MOD-06 | Reporting | Reportes básicos y auditoría | C04, C06 |
| MOD-07 | Website | Portada, información, servicios, galería y contacto | C05 |

Restricciones para el diseño posterior:

- Una base PostgreSQL con esquemas por módulo, migraciones versionadas y contratos explícitos entre módulos. No acceder a las entidades internas ajenas para eludir las reglas de negocio.
- PostgreSQL será la fuente de verdad de reservas. Proponer `daterange` con intervalo `[entrada, salida)` y restricción de exclusión GiST para asignaciones activas de la misma habitación. Las cancelaciones y expiraciones liberan el bloqueo; el control debe funcionar entre réplicas.
- La ocupación actual, limpieza y operatividad se distinguen de las reservas futuras. El check-out genera una tarea de limpieza sin duplicados; el check-in valida todas las condiciones operativas y de reserva. Una incidencia crítica debe bloquear la habitación hasta su resolución autorizada.
- Validar autorización en el backend, incluyendo propiedad de reservas y asignación de tareas. No almacenar secretos, datos personales reales ni credenciales en GitHub.
- Redis mediante Cache-Aside para datos públicos de lectura, con invalidación tras cambios. La confirmación de reservas jamás depende exclusivamente del caché.
- Un frontend, una unidad de despliegue backend que puede replicarse, y balanceo mediante Nginx. Configurar almacenamiento persistente compartido para imágenes si se usan varias réplicas; no guardar archivos únicamente en el sistema de archivos efímero de una instancia.
- El pago simulado debe identificarse como tal; no solicitar números de tarjetas reales. Definir posteriormente expiración, idempotencia y políticas de cancelación antes de implementar.

Estas reglas son decisiones preliminares de diseño; detallarlas en los requerimientos y ADR, no implementarlas de manera improvisada en esta fase.

## 11. Indicadores para validar el sistema

| Indicador | Forma de medición | Meta inicial (propuesta) |
|---|---|---|
| Superposición de reservas | Número de pares de asignaciones activas para la misma habitación con intervalos solapados | 0 en pruebas concurrentes |
| Check-in no permitido | Número de ingresos aceptados con habitación sucia, fuera de servicio o no asignada | 0 en casos negativos de prueba |
| Creación de tarea de limpieza | Tareas generadas por cada check-out válido | 1 por salida, incluso ante reintento |
| Autorización | Casos de acceso indebido aceptados | 0 en batería definida |
| Respuesta de búsquedas | Percentil 95 de duración HTTP bajo escenario k6 definido | Menor de 2 s como objetivo inicial |
| Errores inesperados | Solicitudes con errores inesperados / total de solicitudes del escenario | Menor de 1 % como objetivo inicial |
| Ocupación | Noches ocupadas / noches de habitaciones operativas disponibles en el periodo | Medir y reportar; sin meta de aumento inventada |
| Tiempo de atención y limpieza | Medición antes/después de flujos equivalentes | Establecer línea base si existe acceso al hospedaje |

La meta de carga inicial puede ser 100 usuarios virtuales con incremento gradual; calibrar según infraestructura, no declarar capacidad hasta medirla. Separar conflictos de negocio esperados de fallos inesperados. Las pruebas de carga se ejecutarán solo en infraestructura autorizada. No hay resultados medidos aún.

## 12. Instrumento de validación de campo

Entrevistar al administrador, recepción y limpieza si existe un establecimiento real accesible. Registrar fecha, rol del entrevistado (sin datos personales innecesarios), respuesta y evidencia autorizada. No inventar entrevistas ni respuestas. Preguntas:

1. ¿Cuántas habitaciones operativas y tipos de habitación existen realmente?
2. ¿Qué canales se utilizan para recibir reservas y cómo se sincronizan?
3. ¿Cómo se conoce la disponibilidad por fechas? ¿Ha habido superposiciones? ¿Con qué frecuencia documentada?
4. ¿Cómo cambian demanda, tarifas y cancelaciones en festividades?
5. ¿Cómo se registran pagos, adelantos y devoluciones?
6. ¿Cómo se realizan el check-in y check-out? ¿Qué datos son imprescindibles?
7. ¿Quién asigna tareas de limpieza y verifica que la habitación está preparada?
8. ¿Cómo se informan incidencias y se bloquean habitaciones por mantenimiento?
9. ¿Quién actualiza fotografías, servicios, precios y políticas de la página?
10. ¿Qué reportes y controles de acceso necesita el administrador?
11. ¿Qué problemas de conectividad o disponibilidad tecnológica existen?
12. ¿Qué funcionalidades serían imprescindibles para la primera versión?

Si no hay acceso, declarar el estudio como prototipo académico basado en necesidades sectoriales y escenarios simulados, no como intervención validada en una empresa. No usar los precios, ocupación, nombres, fechas ni cantidad de habitaciones de los mockups como hechos reales.

## 13. Trazabilidad inicial de los 16 criterios del docente

| N.º | Criterio (rúbrica) | Evidencia prevista | Estado |
|---:|---|---|---|
| 1 | Identificación del problema y requerimientos | Este documento, validación de campo o declaración de caso simulado, RF/RNF | Parcial: análisis preliminar |
| 2 | Análisis y diseño del sistema | AS-IS/TO-BE, UML, modelo de datos y trazabilidad | Pendiente |
| 3 | Arquitectura de Bajo y alto nivel | HLD, LLD, C4, ADR y contratos | Pendiente |
| 4 | Desarrollo basado en SDD | Constitución, especificaciones, planes, tareas y commits | Pendiente |
| 5 | Pruebas unitarias e integracion | xUnit y Testcontainers con PostgreSQL | Pendiente |
| 6 | Pruebas End to End | Playwright y resultados | Pendiente |
| 7 | Interfaz y experiencia de usuario | Portal y paneles responsive; pruebas de flujos | Pendiente: referencias visuales disponibles |
| 8 | Escalabilidad del Frontend y backend | CDN, división por rutas, Nginx, una vs. dos réplicas | Pendiente |
| 9 | Escalabilidad de Base de datos | Índices, pooling y EXPLAIN ANALYZE antes/después | Pendiente |
| 10 | Configuración de dominio y/o subdominio DNS y CDN | DNS real, HTTPS y evidencia de caché CDN de recursos estáticos | Pendiente |
| 11 | Implementación Cache | Redis, TTL, invalidación y mediciones | Pendiente |
| 12 | CI/CD | GitHub Actions y registros reales de despliegue | Pendiente |
| 13 | Pruebas de Carga k6 | Scripts, configuración, umbrales y resultados reales | Pendiente |
| 14 | Codigo fuente y base de datos en Github | Repositorio, migraciones, scripts y seeds ficticios | Pendiente |
| 15 | Informe Final | Informe con referencias, resultados y limitaciones | Pendiente |
| 16 | Presentación y dominio del Tema | Sustentación y demostración funcional | Pendiente |

La imagen de la rúbrica no contiene puntajes individuales. No se asignan ponderaciones ni calificaciones. Los estados reflejan planificación y documentación, no funcionalidades verificadas.

## 14. Referencias verificables

Consultadas el 9 de diciembre de 2026. Se usan identificadores estables para permitir trazabilidad desde los futuros documentos técnicos.

- [F01] ONU Turismo. (7 de diciembre de 2026). *International tourism grew 1.3% in the first nine months of 2026, amid challenging geopolitical environment*. https://www.untourism.int/ru/node/17273
- [F02] Ministerio de Comercio Exterior y Turismo (MINCETUR). (2026). *Observatorio de Datos*. Indicadores nacionales de turismo receptivo y hospedaje. https://datosturismo.mincetur.gob.pe/appdatosturismo/index.html
- [F03] MINCETUR. (2026). *Observatorio Turístico Nacional*. Indicadores de turismo interno y turismo receptivo. https://observatorio.mincetur.gob.pe/OTN/index.html
- [F04] MINCETUR. *Reportes de Turismo - Reporte Regional de Turismo 2025*. Catálogo oficial, seleccionar Ayacucho. https://www.gob.pe/institucion/mincetur/informes-publicaciones/6659083-reportes-de-turismo-reporte-regional-de-turismo-2025
- [F05] MINCETUR. (2026, información a marzo). *Ayacucho: Reporte Regional de Turismo, año 2025*. Copia secundaria consultada en Scribd; cotejar con el original de F04 antes de entregar. https://es.scribd.com/document/1050032286/6659083-Reporte-Regional-de-Turismo-Ayacucho-Ano-2025
- [F06] Agencia Andina. (25 de febrero de 2026). *Carnaval Ayacuchano fue un éxito: generó más de S/ 49 millones de movimiento económico*. Datos atribuidos a DIRCETUR. https://andina.pe/agencia/noticia-carnaval-ayacuchano-fue-un-exito-genero-mas-s-49-millones-movimiento-economico-1064399.aspx
- [F07] Agencia Andina. (9 de abril de 2026). *Ayacucho: feriado largo por Semana Santa generó un movimiento económico de S/ 30 millones*. Datos atribuidos a DIRCETUR. https://andina.pe/agencia/noticia-ayacucho-feriado-largo-semana-santa-genero-un-movimiento-economico-s-30-millones-1070446.aspx
- [F08] Gomez Castro, I. (27 de marzo de 2026). *Paro de transportistas y alza de costos frenan reservas por Semana Santa en Ayacucho llegando a penas al 60 %*. Jornada. https://jornada.com.pe/paro-de-transportistas-y-alza-de-costos-frenan-reservas-por-semana-santa-en-ayacucho-llegando-a-penas-al-60/
- [F09] Ministerio Público - Fiscalía de la Nación. (27 de julio de 2026). *Fiscalía de Prevención del Delito de Huamanga interviene hoteles del centro histórico en acción preventiva conjunta*. https://www.gob.pe/institucion/mpfn/noticias/1423433-fiscalia-de-prevencion-del-delito-de-huamanga-interviene-hoteles-del-centro-historico-en-accion-preventiva-conjunta

## 15. Cierre de fase y siguiente paso

La fase cuenta con un diagnóstico sectorial documentado, formulación, árboles de problemas y objetivos, justificación, objetivos, alcance inicial y trazabilidad de la rúbrica. Quedan pendientes la validación específica del establecimiento, el cotejo del PDF oficial regional y la aprobación de los requerimientos de detalle.

Guardar este archivo en `docs/01-analisis-del-problema.md`. Después elaborar `docs/02-alcance-y-objetivos.md` y `docs/03-actores-y-flujos.md`, referenciando los identificadores PG, PE, OE, C, E, ACT y MOD ya establecidos; evitar duplicar el diagnóstico. Posteriormente definir RF, RNF, reglas de negocio, casos de uso, arquitectura HLD/LLD y modelo PostgreSQL. No iniciar programación antes de acordar los requisitos de la funcionalidad a implementar.

### Prompt de revisión para Codex (no implementar todavía)

> Lee exclusivamente `docs/01-analisis-del-problema.md` y `AGENTS.md` si existe. Verifica el alcance de un hospedaje, cinco actores, siete módulos, PostgreSQL y monolito modular. Identifica contradicciones, supuestos pendientes y relaciones entre problemas, objetivos y módulos. No conviertas hipótesis en hechos ni inventes datos de campo. No escribas código, no modifiques archivos y no generes otros documentos. Devuelve un resumen de máximo 10 puntos y espera la aprobación de la siguiente fase.
