# FASE 02 - Definición y alcance del sistema

**Proyecto:** Hospedaje Vargas  
**Código:** HV-2026  
**Curso:** Arquitectura de Software  
**Ámbito objetivo:** Huamanga, Ayacucho, Perú  
**Versión:** 1.0 - propuesta para aprobación  
**Fecha:** 9 de diciembre de 2026  
**Ruta:** `docs/02-alcance-y-objetivos.md`  
**Documento antecedente:** [FASE 01](01-analisis-del-problema.md)

## 0. Control del documento y reglas de interpretación

Este documento delimita el producto y constituye la entrada de la Fase 03 (RF, RNF, reglas de negocio y criterios de aceptación). Se conserva la nomenclatura PG, OG, PE01-PE06, OE01-OE06, ACT-001 a ACT-005 y MOD-01 a MOD-07 de la Fase 01. Los identificadores AF, PA, PM, RST, SUP, LIM, EX y DP definidos aquí se utilizarán para trazabilidad; no sustituyen los requisitos detallados.

**Estado de evidencia:** no se ha confirmado si el hospedaje es real o ficticio, ni se dispone de inventario, tarifas, entrevistas o datos internos autorizados. Las necesidades operativas son hipótesis pendientes de validación; el documento no afirma fallas verificadas del establecimiento. Las fuentes estadísticas y sus limitaciones permanecen en la Fase 01 (incluido el cotejo pendiente del PDF oficial regional de 2025). No se revalidan las cifras en esta fase ni se inventan resultados.

**Prioridades:** P0 = indispensable para el MVP académico y/o la rúbrica; P1 = complemento de alcance reducido que puede diferirse mediante autorización y registro del cambio; P2 = fuera del MVP. Las decisiones de negocio marcadas DP son propuestas, no requisitos aprobados. Codex no debe resolverlas silenciosamente ni implementar antes de que se apruebe la especificación afectada. El plazo de cinco días es una meta de planificación, no una garantía de entrega o calificación.

## 1. Definición formal

**Título académico:** Desarrollo de un sistema web para la gestión de reservas y operaciones de habitaciones del Hospedaje Vargas mediante una arquitectura de monolito modular en Huamanga, Ayacucho.

| Característica | Definición |
|---|---|
| Sector | Turismo y hotelería |
| Unidad de negocio | Un establecimiento con múltiples habitaciones; sin multiempresa ni sucursales |
| Usuarios | Cinco actores, cuatro roles autenticados y acceso público anónimo |
| Producto | Aplicación web responsive con portal público y tres paneles de personal |
| Arquitectura | Monolito modular, Clean Architecture simplificada, una unidad de despliegue backend replicable |
| Persistencia | PostgreSQL; una base compartida con esquemas por módulo |
| Desarrollo | SDD (Spec-Driven Development, interpretación por confirmar con el docente) asistido por Codex |
| Alcance temporal | MVP académico de cinco días, referencial |
| Resultado esperado | Sistema funcional, pruebas y evidencias, repositorio y URL pública si se dispone de infraestructura autorizada |

El sistema centralizará búsqueda, disponibilidad, reservas, tarifas, pagos simulados, atención de huéspedes, limpieza, incidencias, reportes y contenido público. El visitante podrá consultar sin cuenta y deberá autenticarse como cliente para reservar. El administrador, recepcionista y personal de limpieza tendrán sus propios paneles; el cliente mantendrá la navegación del portal público tras autenticarse.

**Visión:** facilitar una experiencia de reserva sencilla desde Internet y una operación coordinada del hospedaje mediante información consistente, permisos, trazabilidad y controles de integridad. Se busca apoyar la gestión durante festividades, no garantizar ocupación, rentabilidad o mejoras de impacto no medidas.

## 2. Objetivos y trazabilidad

### 2.1. Objetivo general (OG)

Desarrollar un sistema web basado en una arquitectura de monolito modular para gestionar las reservas, disponibilidad y operaciones de habitaciones del Hospedaje Vargas en Huamanga, Ayacucho, integrando los procesos de clientes, recepción, limpieza y administración, y verificando su funcionamiento y atributos de calidad mediante pruebas y un despliegue reproducible.

### 2.2. Objetivos específicos (conservados de la Fase 01)

| ID | Objetivo específico | Problema | Módulos vinculados | Evidencia prevista |
|---|---|---|---|---|
| OE01 | Implementar búsqueda y gestión de reservas con disponibilidad por fechas y control de superposiciones. | PE01 | MOD-02, MOD-03, MOD-04 | Flujo E2E y prueba concurrente PostgreSQL |
| OE02 | Gestionar tarifas normales y festivas, pagos simulados y reportes de operaciones. | PE02 | MOD-04, MOD-06 | Pruebas de cálculo, pago y reporte |
| OE03 | Integrar check-in, check-out, asignación y ejecución de limpieza e incidencias. | PE03 | MOD-02, MOD-03, MOD-05 | Ciclo operativo E2E y rechazo de ingreso no permitido |
| OE04 | Desarrollar un portal público responsive con contenido editable por el administrador y acceso a reservas del cliente. | PE04 | MOD-07, MOD-01, MOD-02, MOD-03 | Pruebas E2E y publicación de cambios |
| OE05 | Diseñar e implementar siete módulos con contratos, persistencia PostgreSQL y autorización por roles. | PE05 | MOD-01 a MOD-07 | HLD, LLD, ADR y pruebas de arquitectura y permisos |
| OE06 | Evaluar rendimiento y calidad, incorporar caché y escalabilidad, y configurar CI/CD, DNS, CDN y despliegue. | PE06 | Todos; infraestructura transversal | xUnit, Playwright, k6, EXPLAIN ANALYZE, CI/CD y HTTPS |

## 3. Alcance funcional por capacidades

P0 y P1 describen capacidades propuestas, no la numeración definitiva de RF. Las funcionalidades de P1 se implementarán solo si las P0 están validadas. Los requisitos técnicos y evidencias de los 16 criterios del docente no se eliminan por reducir P1.

| ID | Capacidad | Actor principal | Módulo propietario | Prioridad | Resultado esperado |
|---|---|---|---|---|---|
| AF-01 | Consultar inicio, servicios, contacto y catálogo publicado | ACT-005, ACT-004 | Website, Rooms | P0 | Información pública actualizada; datos no privados |
| AF-02 | Buscar por entrada, salida y número de huéspedes | ACT-005, ACT-004 | Reservations | P0 | Habitaciones elegibles, precios y disponibilidad por fechas |
| AF-03 | Registrar cliente, iniciar/cerrar sesión | ACT-004, personal | Identity | P0 | Cuenta y sesión autorizada; registro público solo CUSTOMER |
| AF-04 | Administrar cuentas de trabajadores, roles y estado | ACT-001 | Identity | P0 | Altas y desactivaciones sin escalamiento de privilegios |
| AF-05 | Gestionar tipos, habitaciones físicas, capacidad, imágenes y publicación | ACT-001 | Rooms | P0 | Inventario consistente y catálogo editable |
| AF-06 | Definir tarifas base y tarifas festivas por fechas | ACT-001 | Billing | P0 | Precio por noche y total calculados en servidor |
| AF-07 | Crear reserva de una habitación, validar fechas, capacidad y precio | ACT-004, ACT-002, ACT-001 | Reservations | P0 | Reserva pendiente y bloqueo temporal; conflicto si no disponible |
| AF-08 | Registrar pago simulado y confirmar reserva | ACT-004, ACT-002, ACT-001 | Billing, Reservations | P0 | Pago y confirmación consistentes; identificador de reserva |
| AF-09 | Consultar reservas y sus detalles; cancelar según políticas | ACT-004, ACT-002, ACT-001 | Reservations | P0 | Historial propio o acceso de personal autorizado; liberación al cancelar |
| AF-10 | Gestionar reservas presenciales/telefónicas y datos mínimos de huéspedes | ACT-002, ACT-001 | Reservations | P0 | Mismo inventario y controles que reservas en línea |
| AF-11 | Registrar check-in y check-out | ACT-002, ACT-001 | Reservations | P0 | Ocupación actual y estados operativos coherentes |
| AF-12 | Generar, asignar e iniciar/finalizar tareas de limpieza | ACT-002, ACT-003, ACT-001 | Rooms | P0 | Una tarea por salida válida, responsable y marcas temporales |
| AF-13 | Registrar incidencias y bloquear/desbloquear habitaciones con autorización | ACT-003, ACT-002, ACT-001 | Rooms | P0 | Incidencias consultables; bloqueo crítico impide ingreso |
| AF-14 | Consultar notificaciones internas de confirmación, cancelación y limpieza | ACT-004 y personal según rol | Notifications | P0 | Avisos relevantes, sin SMS ni correo externo obligatorio |
| AF-15 | Consultar indicadores básicos de ocupación, reservas e ingresos simulados | ACT-001 | Reporting | P0 | Reportes por periodo con definiciones documentadas |
| AF-16 | Registrar auditoría de operaciones críticas | ACT-001 (consulta) | Reporting | P0 | Actor, operación, recurso, fecha y resultado; sin secretos |
| AF-17 | Editar portada, descripción, contacto, servicios y políticas publicadas | ACT-001 | Website | P0 | Edición por formulario; cambios visibles en el portal |
| AF-18 | Administrar galería de imágenes | ACT-001 | Website | P1 | Usar imágenes locales autorizadas o de demostración; una galería simple |
| AF-19 | Actualizar perfil propio y consultar historial de limpieza | ACT-003, ACT-004 | Identity, Rooms | P1 | Acceso a información propia, sin permisos adicionales |
| AF-20 | Recuperar contraseña y filtros/reportes secundarios | Actor autorizado | Identity, Reporting | P1 | Si se incorpora, mecanismo seguro; no simular recuperación real |

### 3.1. Límites del flujo de reserva

- Una reserva corresponde a una habitación física y un intervalo de noches, para uno o varios huéspedes dentro de la capacidad. Si el cliente necesita dos habitaciones, realizará dos reservas independientes. No hay carrito multihabitación.
- El portal puede agrupar habitaciones por tipo (individual, matrimonial, doble, familiar, etc.), pero toda confirmación debe quedar asignada a una habitación física real del inventario. Los tipos, números y precios de las maquetas son ejemplos; no datos comprobados.
- La búsqueda utiliza fechas y capacidad, no geolocalización de varios hospedajes. El precio mostrado es orientativo hasta que el servidor valida y almacena el importe de la reserva. Si cambia, se pide aceptar el nuevo importe antes de pagar.
- PostgreSQL es la fuente de verdad para disponibilidad. El bloqueo de reserva pendiente y su expiración, cancelación, pago y check-in/out deben respetar invariantes de consistencia bajo concurrencia.
- Pago de prueba explícitamente simulado. No pedir tarjetas reales, no efectuar cargos, no emitir comprobantes fiscales. Se podrá mostrar una constancia interna de demostración.
- La reserva pendiente tendrá un plazo finito definido en la Fase 03. Un pago vencido o repetido no puede crear una segunda confirmación ni reactivar una habitación reasignada. La expiración debe liberar el bloqueo de forma persistente, no depender solo del TTL de Redis.
- Una cancelación válida libera el intervalo de reserva; los registros históricos se conservan. No se permiten cambios retroactivos que invaliden estancias ya realizadas.

### 3.2. Límites del ciclo operativo

Separar tres dimensiones de estado: ocupación (libre/ocupada), limpieza (limpia/pendiente/en limpieza) y operatividad (operativa/mantenimiento/fuera de servicio). Las reservas futuras se representan por intervalos, no por un estado fijo de la habitación. Una habitación sucia puede reservarse para fechas futuras, pero el ingreso real exige habitación preparada y operativa, reserva válida y ausencia de ocupación incompatible. No bloquear disponibilidad de futuras fechas solo por suciedad actual.

El check-out válido genera exactamente una tarea de limpieza incluso ante reintentos. Recepción o administración asigna el responsable; el personal solo ejecuta tareas propias. Las incidencias críticas bloquean la operatividad hasta resolución autorizada. Si el bloqueo se superpone con reservas futuras, el personal autorizado debe revisar la situación; el sistema no cancela reservas confirmadas sin decisión de negocio. Cambios críticos de estado y asignación requieren control transaccional o un mecanismo de consistencia documentado y probado.

## 4. Alcance organizacional: cinco actores

Los roles de aplicación son `ADMIN`, `RECEPTIONIST`, `HOUSEKEEPING`, `CUSTOMER`. El visitante no tiene rol ni cuenta. No se crearán usuarios de PostgreSQL individuales por cada rol de negocio. El administrador es el responsable de la página pública y de la operación; no existe superadministrador ni webmaster separado.

| ID | Actor / acceso | Responsabilidades | Restricciones |
|---|---|---|---|
| ACT-001 | Administrador / ADMIN | Configurar inventario, tarifas, personal, reservas, reportes, incidencias, auditoría y contenido web | No consultar contraseñas ni secretos; acciones auditadas |
| ACT-002 | Recepcionista / RECEPTIONIST | Registrar reservas por todos los canales autorizados, huéspedes, pagos de prueba, entradas/salidas y asignación de limpieza | No cambiar roles, tarifas base, contenido web ni configuración global; no acceder a auditoría global |
| ACT-003 | Personal de limpieza / HOUSEKEEPING | Consultar tareas asignadas, iniciar/finalizar limpieza y registrar incidencias; historial propio si se incluye | Sin acceso innecesario a nombres, documentos, pagos, tarifas, reservas ajenas ni tareas de otros trabajadores |
| ACT-004 | Cliente o turista / CUSTOMER | Consultar, reservar, pagar en simulación, cancelar y consultar sus reservas | Solo recursos propios; sin panel de personal; no cambia precios ni estados internos |
| ACT-005 | Visitante / anónimo | Consultar portal, habitaciones, fechas, precios, servicios y registrarse | No crear ni cancelar reservas, pagar ni acceder a información privada sin autenticación |

### 4.1. Matriz de permisos de alto nivel

S = permitido; P = solo recursos propios/asignados; N = no permitido. Toda operación protegida debe validarse en el servidor, independientemente de la interfaz. El personal que registra una reserva para un tercero no necesita adoptar su identidad.

| Operación | ADMIN | RECEPTIONIST | HOUSEKEEPING | CUSTOMER | Anónimo |
|---|---|---|---|---|---|
| Consultar portal y catálogo público | S | S | S | S | S |
| Registrar cuenta de cliente (flujo público) | N | N | N | N | S |
| Administrar cuentas de personal y roles | S | N | N | N | N |
| Gestionar habitaciones, tarifas y contenido web | S | N | N | N | N |
| Consultar disponibilidad | S | S | N* | S | S |
| Registrar reserva y pago simulado | S | S | N | P | N |
| Consultar/cancelar reservas | S | S | N | P | N |
| Registrar check-in y check-out | S | S | N | N | N |
| Asignar tareas y supervisar limpieza | S | S | N | N | N |
| Ejecutar tareas de limpieza | N** | N** | P | N | N |
| Registrar incidencias | S | S | P | N | N |
| Resolver incidencias críticas / habilitar habitación | S | N | N | N | N |
| Consultar reportes globales y auditoría | S | N | N | N | N |
| Consultar notificaciones internas | P | P | P | P | N |

*Limpieza consulta los datos de habitación necesarios para sus tareas; no disponibilidad privada completa. **La supervisión no autoriza suplantar al trabajador. Si se requiere una excepción operativa, debe especificarse y auditarse previamente. El acceso público al catálogo sigue abierto para todos.

### 4.2. Responsabilidades fuera de la aplicación

El propietario/administrador valida políticas, inventario, tarifas y contenido. Recepción verifica físicamente llegada, identidad y salida; limpieza ejecuta el trabajo real y reporta su resultado. El desarrollador configura infraestructura, secretos, backups y actualizaciones del software. El docente evalúa las evidencias y el estudiante explica las decisiones. Estas responsabilidades no agregan actores funcionales al sistema.

## 5. Procesos automatizados, manuales y semiautomatizados

| ID | Proceso | Tipo | Responsable / resultado |
|---|---|---|---|
| PA-01 | Autenticación y validación de permisos | Automatizado | Identity verifica identidad y autorización |
| PA-02 | Búsqueda, capacidad, fechas y cálculo de precio | Automatizado | Reservations consulta Rooms y Billing |
| PA-03 | Bloqueo de fechas y rechazo de reservas superpuestas | Automatizado | PostgreSQL y Reservations |
| PA-04 | Confirmación de pago de prueba y expiración | Semiautomatizado | Usuario solicita simulación; servidor valida y registra |
| PA-05 | Cancelación y liberación de fechas | Semiautomatizado | Actor autorizado solicita; servidor valida política |
| PA-06 | Check-in y check-out | Semiautomatizado | Recepción registra un hecho presencial; sistema valida y actualiza |
| PA-07 | Creación de tarea de limpieza | Automatizado | Check-out válido genera una tarea sin duplicados |
| PA-08 | Asignación y registro de inicio/fin de limpieza | Semiautomatizado | Recepción asigna; trabajador actualiza su tarea |
| PA-09 | Incidencias y bloqueos operativos | Semiautomatizado | Trabajador reporta; sistema registra y administra restricciones; ADMIN resuelve |
| PA-10 | Cálculo de reportes y registro de auditoría | Automatizado | Reporting consolida datos de las operaciones |
| PA-11 | Actualización de contenido web | Semiautomatizado | ADMIN modifica y publica; servidor valida, persiste e invalida caché |
| PA-12 | Notificaciones internas | Automatizado | Avisos a destinatarios autorizados ante cambios relevantes |
| PM-01 | Atención telefónica/presencial y verificación de identidad | Manual | Recepción realiza la atención y registra datos mínimos cuando corresponda |
| PM-02 | Limpieza e inspección física | Manual | Personal de limpieza; el sistema no verifica higiene por sí solo |
| PM-03 | Reparaciones, inspección y resolución de incidencias | Manual | Personal autorizado; se registra la decisión |
| PM-04 | Definición de precios, reglas y contenido | Manual | Administrador toma decisiones y usa formularios |
| PM-05 | Cobro bancario real y comprobantes tributarios | Manual / externo | Fuera del MVP; no confundir con pago simulado |
| PM-06 | Configuración de VPS, DNS, secretos, respaldo y recuperación | Operativo técnico | Desarrollador autorizado ejecuta/automatiza tareas y valida resultados |

### 5.1. Flujo integrado TO-BE preliminar

```mermaid
flowchart TD
  A[Visitante busca por fechas y capacidad] --> B{Habitacion elegible?}
  B -- No --> A
  B -- Si --> C[Cliente inicia sesion]
  C --> D[Servidor valida precio y crea reserva pendiente]
  D --> E{Bloqueo confirmado en PostgreSQL?}
  E -- No --> A
  E -- Si --> F[Pago simulado]
  F --> G{Pago aprobado y reserva vigente?}
  G -- No --> H[Reintentar mientras vigente o expirar]
  H -- Reintentar --> F
  H -- Expirar --> I[Libera intervalo]
  G -- Si --> J[Reserva confirmada y aviso]
  J --> K{Ingreso valido y habitacion preparada?}
  K -- No --> L[Recepcion resuelve impedimento]
  L --> K
  K -- Si --> M[Check-in]
  M --> N[Check-out]
  N --> O[Crear tarea de limpieza una vez]
  O --> P[Recepcion asigna]
  P --> Q[Personal inicia y finaliza limpieza]
  Q --> R{Incidencia critica?}
  R -- Si --> S[Administrador resuelve bloqueo]
  S --> T[Verificar limpieza y operatividad]
  R -- No --> T
  T --> U[Habitacion preparada]
  U --> V[Administrador consulta reportes]
```

La reserva presencial entra al mismo flujo desde la creación por recepción. La cancelación es una rama adicional permitida desde estados definidos en Fase 03. El AS-IS real se elaborará solo si se valida el proceso del hospedaje; de otro modo se etiquetará como escenario hipotético.

## 6. Siete módulos y límites de responsabilidad

| ID | Nombre de código | Datos y lógica propios | Integraciones autorizadas de alto nivel |
|---|---|---|---|
| MOD-01 | Identity | Usuarios, roles, permisos y perfiles | Identidad y autorización para todos los módulos |
| MOD-02 | Rooms | Tipos, habitaciones, publicación, imágenes, limpieza, mantenimiento e incidencias | Reservations valida capacidad/operatividad y coordina check-out; Website consulta catálogo |
| MOD-03 | Reservations | Reservas, asignaciones por fechas, huéspedes, cancelación, ocupación y check-in/out | Rooms, Billing, Notifications y Reporting por contratos/eventos |
| MOD-04 | Billing | Tarifas, reglas festivas, cálculo y pagos simulados | Reservations solicita precio y coordina confirmación; Reporting lee proyecciones autorizadas |
| MOD-05 | Notifications | Avisos internos y lectura por destinatario | Consume eventos de reserva, pago y limpieza; no altera su estado |
| MOD-06 | Reporting | Reportes de operaciones y auditoría | Consultas/proyecciones de solo lectura o eventos; no modifica datos operativos |
| MOD-07 | Website | Configuración pública, portada, servicios, galería, contacto y textos de políticas | Consulta habitaciones publicadas y tarifas por contratos; no duplica inventario ni reglas de precio |

Los esquemas propuestos son `identity`, `rooms`, `reservations`, `billing`, `notifications`, `reporting`, `website`. Una base PostgreSQL compartida no autoriza acceso indiscriminado a tablas ajenas. Los contratos públicos se definirán en HLD/LLD. Mantener lógica de negocio en el módulo propietario. Evitar referencias circulares; cuando una operación involucre varios módulos (pago/confirmación, check-out/limpieza), definir un coordinador y transacciones o eventos persistentes con reintentos idempotentes. No duplicar fuentes de verdad: Reservations posee asignaciones y ocupación; Rooms posee limpieza y operatividad. Website contiene los textos de políticas; las reglas ejecutables residen en Reservations/Billing, con publicación coherente.

## 7. Alcance técnico y de interfaces

### 7.1. Stack acordado (selección de proyecto, no verificación de instalación)

| Capa / componente | Tecnología | Alcance |
|---|---|---|
| Frontend | React, TypeScript, Vite, Tailwind CSS | Una SPA responsive; rutas y componentes reutilizables; división por rutas |
| UX/UI | Referencias generadas y Stitch | Granate/blanco; glassmorfismo solo en barra superior, modales y paneles flotantes; tablas/formularios opacos |
| Backend | C#, ASP.NET Core .NET 10 | API REST, OpenAPI, monolito modular |
| Persistencia | PostgreSQL 18, EF Core, Npgsql | Migraciones versionadas, restricciones, índices y pooling |
| Seguridad | ASP.NET Core Identity y autorización | Cuatro roles, comprobaciones por recurso y manejo seguro de sesión |
| Caché | Redis | Cache-Aside, TTL e invalidación de contenido/consultas públicas; nunca verdad de reservas |
| Pruebas | xUnit, Testcontainers, NetArchTest, Playwright, k6 | Unitarias, integración real PostgreSQL/Redis cuando aplique, arquitectura, E2E y carga |
| Infraestructura | Docker Compose, Nginx, VPS | Una unidad de despliegue backend replicable; red privada; balanceo con dos instancias para evidencia |
| Entrega | Git, GitHub Actions, Cloudflare | CI/CD, dominio/subdominio, HTTPS y CDN para estáticos públicos |
| Especificaciones | Markdown, PlantUML/Mermaid, C4, GitHub Spec Kit | SDD, ADR, HLD/LLD, requisitos y pruebas trazables |

No se afirma que las herramientas estén instaladas, ni se garantiza la compatibilidad de versiones hasta comprobarla. La versión de paquetes compatibles, estrategia de autenticación concreta y configuraciones se fijarán en el plan técnico. Se propone mismo origen para frontend y `/api` a fin de reducir complejidad; si se usan cookies, incluir protección CSRF y atributos seguros según el diseño final. No guardar contraseñas ni tokens sensibles en registros.

### 7.2. Arquitectura de contexto preliminar

```mermaid
flowchart TD
  U[Visitante y cliente] --> CF[Cloudflare DNS CDN HTTPS]
  P[Administrador recepcion limpieza] --> CF
  CF --> N[Nginx - proxy y balanceador]
  N --> F[React - archivos estaticos]
  N --> A1[ASP.NET Core - siete modulos]
  N --> A2[Replica identica del backend]
  A1 --> DB[(PostgreSQL)]
  A2 --> DB
  A1 --> R[(Redis)]
  A2 --> R
  A1 --> IMG[Almacenamiento persistente compartido de imagenes]
  A2 --> IMG
  GH[GitHub Actions] -. CI/CD .-> N
```

Nginx sirve/encamina el portal y `/api`; el navegador consume la API por HTTPS. Las réplicas ejecutan exactamente el mismo monolito modular. La infraestructura inicial de un VPS no garantiza alta disponibilidad ante caída del nodo. PostgreSQL y Redis no se exponen a Internet. Las imágenes editables tendrán almacenamiento persistente compartido entre réplicas (volumen compartido del VPS o equivalente); validar tipo/tamaño, generar nombres seguros y prohibir contenido ejecutable. Las migraciones se ejecutan mediante una tarea controlada, no simultáneamente por todas las réplicas. Guardar configuración de secretos fuera de Git. Los datos de prueba públicos son ficticios y se separan de una eventual producción real.

### 7.3. Interfaces de alcance mínimo

| Ruta propuesta | Actor | Pantalla / capacidades |
|---|---|---|
| `/` y `/habitaciones` | Visitante y cliente | Portada, servicios, catálogo y búsqueda; navegación superior |
| `/habitaciones/:id` | Visitante y cliente | Detalle del tipo/habitación, precio y disponibilidad |
| `/login`, `/registro` | Usuario | Acceso y registro público solo cliente; retorno a reserva tras autenticar |
| `/reservar` | Cliente | Datos mínimos, resumen y pago simulado; puede ser flujo de pasos en una misma vista |
| `/mis-reservas` | Cliente | Estado, detalle, cancelación permitida y confirmación |
| `/admin` | Administrador | Resumen, inventario, tarifas, personal, reservas, reportes y gestión web por pestañas o rutas hijas |
| `/receptionist` | Recepcionista | Reservas, disponibilidad, check-in/out, pagos de prueba, asignación de limpieza |
| `/housekeeping` | Limpieza | Tareas propias, inicio/fin e incidencias; diseño apto para celular |

El número de vistas y rutas internas se definirá en la Fase UX/UI; no se obliga a construir una pantalla por cada operación. Ninguna imagen de referencia es prueba de implementación. Ocultar rutas en frontend no reemplaza la autorización backend.

### 7.4. Integridad, rendimiento y operación

- Usar intervalos `daterange` de entrada inclusiva y salida exclusiva `[entrada, salida)`. Proponer exclusión GiST para solapamientos activos por habitación (extensión `btree_gist` si el diseño la requiere); documentar qué estados bloquean fechas. Restricción y transacciones deben funcionar bajo solicitudes concurrentes de distintas réplicas.
- Usar fechas locales de estancia con zona America/Lima; marcas de auditoría en UTC. Precio monetario decimal/numeric en PEN; precio por noche y total conservados en la reserva, no recalculados sobre tarifas posteriores.
- Una base, migraciones EF Core como fuente de verdad, scripts SQL de extensiones/medición cuando correspondan, seeds ficticios. No guardar dumps con datos personales o secretos en GitHub.
- Redis con Cache-Aside, claves acotadas, TTL e invalidación después de confirmar cambios. Si falla la caché, las consultas públicas pueden recurrir a PostgreSQL; no se pierde ni altera la reserva por ese fallo. No cachear en CDN respuestas privadas, credenciales ni acciones de escritura.
- Comparar índices y consultas con EXPLAIN ANALYZE y datos reproducibles; documentar volumen y hardware. Ejecutar pruebas de carga autorizadas, desde otra máquina si es posible; comparar una y dos réplicas y caché bajo escenarios equivalentes. Separar conflictos esperados (HTTP 409) de fallos inesperados.
- Aplicar health checks, manejo de errores HTTP, logs sin datos sensibles, copias de seguridad y procedimiento de restauración. CI compila y prueba; CD debe validar salud tras despliegue y documentar reversión compatible con migraciones.

## 8. Restricciones del proyecto

| ID | Restricción |
|---|---|
| RST-01 | Un establecimiento, sin multitenancy, multisucursal ni superadministrador. |
| RST-02 | Cinco actores, cuatro roles autenticados y siete módulos. No crear nuevos módulos/roles sin aprobación. |
| RST-03 | PostgreSQL como única base relacional; monolito modular, no microservicios. |
| RST-04 | Plazo objetivo de cinco días; prioridad al ciclo de reserva, recepción y limpieza y a los criterios de evaluación. |
| RST-05 | Pagos solo simulados, sin credenciales bancarias ni datos de tarjeta. |
| RST-06 | Datos ficticios o autorizados y anonimizados; secretos fuera del repositorio; mínimo acceso por rol. |
| RST-07 | Desarrollo por especificaciones; cualquier cambio de alcance se registra antes de implementarse. |
| RST-08 | El sistema debe preservar consistencia bajo concurrencia, aunque se simplifiquen funciones complementarias. |
| RST-09 | Diseño responsive y glassmorfismo selectivo; cliente y visitante comparten el portal. |
| RST-10 | Cumplimiento de los 16 criterios sustentado por evidencias reales, no por declaraciones ni resultados inventados. |

## 9. Supuestos

| ID | Supuesto de planificación | Validación requerida |
|---|---|---|
| SUP-01 | Existe un establecimiento de referencia o se aceptará un caso académico simulado. | Confirmar con estudiante/docente y declarar modalidad. |
| SUP-02 | Los procesos de reservas, recepción y limpieza pueden representarse con las funciones propuestas. | Entrevista u observación autorizada; si no, escenarios hipotéticos. |
| SUP-03 | El estudiante dispone de VS Code, Git, .NET, Node, Docker, Codex y equipo suficiente. | Comprobar versiones, disco, RAM, funcionamiento y cuota. |
| SUP-04 | Se dispone de repositorio GitHub, VPS y dominio/subdominio con permisos DNS. | Verificar acceso, presupuesto y disponibilidad al inicio. |
| SUP-05 | El hospedaje opera con tarifas en soles y fechas de estancia locales. | Confirmar tarifas, horarios, políticas y casos especiales. |
| SUP-06 | Los datos demostrativos podrán utilizarse en el entorno de evaluación. | Crear seeds deterministas sin datos personales reales. |
| SUP-07 | SDD significa Spec-Driven Development para el curso. | Confirmar con docente; ajustar evidencia documental si usa otra acepción. |
| SUP-08 | Se dispondrá de 40-50 horas de trabajo efectivo y cuota suficiente para tareas delimitadas. | Controlar progreso y cuota; reservar margen para correcciones. |

## 10. Limitaciones

| ID | Limitación / riesgo | Mitigación |
|---|---|---|
| LIM-01 | No hay evidencia interna validada del hospedaje. | No presentar hipótesis como hechos; instrumento de Fase 01 o caso simulado declarado. |
| LIM-02 | Cinco días y cuota de Codex limitada. | Especificaciones breves, incrementos verticales, priorizar P0, diferir P1 con registro. |
| LIM-03 | Capacidad limitada del equipo y VPS. | Dimensionar y medir; no garantizar 100 VU ni alta disponibilidad sin resultados. |
| LIM-04 | Dependencia de Internet y servicios externos de despliegue. | Preparar demostración local reproducible; si falla despliegue, dejar criterio pendiente. |
| LIM-05 | Pago simulado no verifica transacciones bancarias reales. | Etiquetarlo claramente y no inferir aptitud para producción. |
| LIM-06 | Limpieza e inspecciones son actividades físicas. | Sistema registra estados y responsables, no certifica higiene. |
| LIM-07 | Un solo VPS constituye punto de fallo común. | Backups, documentación de restauración, estrategia futura de redundancia. |
| LIM-08 | Estadísticas sectoriales no representan el inventario ni ocupación del hospedaje. | Conservar fuentes y cautelas de Fase 01; cotejar reporte regional original. |

## 11. Exclusiones (P2)

| ID | Fuera del alcance | Motivo |
|---|---|---|
| EX-01 | Multiempresa, multisucursal, registro de empresas y superadministración | Un solo establecimiento |
| EX-02 | Microservicios, Kubernetes, Kafka y arquitectura distribuida avanzada | Complejidad innecesaria para el MVP |
| EX-03 | Pasarela real, reembolsos bancarios, facturación electrónica SUNAT | Seguridad, integraciones y cumplimiento fuera del caso académico |
| EX-04 | Aplicación móvil nativa y funcionamiento offline completo | Portal web responsive |
| EX-05 | Booking/Airbnb, channel manager, mapas avanzados e integraciones turísticas | Sincronización externa no requerida |
| EX-06 | IA, predicción de demanda y precios dinámicos automáticos | Priorizar integridad y pruebas |
| EX-07 | Planillas, horarios laborales, compras, contabilidad completa e inventario de insumos | Gestión operativa reducida |
| EX-08 | CMS completo, editor visual, blogs, SEO avanzado, temas editables | Formulario sencillo de contenido |
| EX-09 | Reseñas, chat, fidelización, cupones y reservas de múltiples habitaciones en una transacción | No esenciales para el flujo principal |
| EX-10 | Garantía de funcionamiento comercial, ocupación o ingresos y certificación sanitaria | No demostrado por un MVP |

## 12. Alcance MVP y plan de cinco días

### 12.1. Prioridad del producto

P0: inicio de sesión y roles, catálogo y disponibilidad, habitación/tarifa, reserva/pago simulado/cancelación, recepción y ciclo de limpieza, incidencias simples, notificaciones internas básicas, reporte de ocupación/ingresos simulados, auditoría de operaciones críticas, edición web mínima y todos los controles de integridad y seguridad.

P1: galería ampliada, perfil editable, historial propio ampliado, recuperación segura de contraseña si se dispone de infraestructura, reportes y filtros adicionales. No recortar pruebas críticas ni criterios técnicos del docente para hacer P1. Si una P0 no se puede completar, comunicarlo, registrar el pendiente y no declarar cumplimiento.

### 12.2. Secuencia de trabajo (referencial)

| Día | Trabajo priorizado | Puerta de salida |
|---|---|---|
| 1 | Preparar entorno, confirmar alcance/DP, requerimientos y arquitectura inicial; AGENTS.md y SDD; PostgreSQL; esqueleto backend/frontend, CI de compilación, confirmar VPS/DNS y prueba de despliegue temprano si es posible. | Entorno operativo, especificaciones del primer incremento aprobadas, compilación y conexión DB comprobadas. |
| 2 | Implementar Identity, Rooms, Billing y Reservations en incrementos; conectar interfaz mínima de búsqueda/reserva/pago; probar concurrencia, permisos y precios. | Reserva de punta a punta funciona en local con persistencia real; tests críticos pasan. |
| 3 | Recepción, check-in/out, limpieza e incidencias; Notifications, Reporting y Website mínimos; completar portal y paneles, ejecutar E2E a medida que se integra. | Ciclo operativo completo, acceso por rol y cambios de contenido verificados. |
| 4 | Redis, índices, Nginx, dos réplicas, Docker, CI/CD, HTTPS/DNS/CDN; desplegar en entorno autorizado, smoke tests y E2E. | URL pública si hay recursos, pipeline y pruebas reales, infraestructura no expone DB/Redis. |
| 5 | k6 comparativo, optimizar, corregir, documentar evidencias, consolidar informe y ensayar sustentación. Reservar tiempo para fallos. | Matriz de rúbrica con estados reales, informe y demo reproducible; pendientes explícitos. |

No esperar al día 4 para todas las pruebas ni al día 5 para el informe. Actualizar evidencia y STATUS.md al cerrar cada incremento. Usar Codex con tareas acotadas, sin repetir archivos irrelevantes ni generar toda la aplicación en una sola instrucción. Si falla la puerta de salida, corregir primero el problema crítico y recortar P1. La demostración local es contingencia, no sustituye DNS/CDN o despliegue real en la rúbrica.

## 13. Criterios de aceptación de alto nivel (puerta de entrega)

| ID | Condición comprobable | Objetivo |
|---|---|---|
| CA-01 | Visitante consulta catálogo y fechas, se registra e inicia sesión sin abandonar el portal, reserva y obtiene confirmación de pago simulado. | OE01, OE04 |
| CA-02 | Dos clientes intentan reservar la misma habitación para fechas coincidentes; solo una asignación activa es aceptada incluso desde réplicas distintas. Reservas contiguas sin solape son permitidas. | OE01, OE05 |
| CA-03 | Pago repetido/vencido no confirma dos veces; cancelación/expiración libera fechas; el precio guardado no cambia con tarifas posteriores. | OE01, OE02 |
| CA-04 | Recepción registra ingreso válido, salida y tarea única; trabajador asignado inicia/finaliza; ingreso en habitación no preparada es rechazado; incidencia crítica bloquea hasta resolverla. | OE03 |
| CA-05 | Administrador modifica contenido público y tarifas; portal refleja cambios; reservas ya confirmadas preservan su importe. | OE02, OE04 |
| CA-06 | Cliente no accede a reservas ajenas; limpieza no accede a tareas ajenas, pagos ni datos innecesarios; usuarios sin rol no ejecutan operaciones protegidas. | OE05 |
| CA-07 | Reportes básicos de ocupación, reservas e ingresos simulados concuerdan con seeds conocidos; auditoría registra operaciones críticas. | OE02, OE05 |
| CA-08 | Aplicación compila, pruebas unitarias/integración/arquitectura/E2E críticas pasan y las fallidas/no ejecutadas se documentan. | OE05, OE06 |
| CA-09 | Se verifica caché hit/miss e invalidación; PostgreSQL sigue siendo fuente de verdad. Se comparan consultas e instancias mediante resultados reproducibles. | OE06 |
| CA-10 | Repositorio contiene migraciones, scripts, documentación y CI/CD; URL HTTPS y CDN se verifican si se despliega; k6 se ejecuta con resultados reales y se entrega informe/sustentación. | OE06 |

Los objetivos de calidad iniciales de Fase 01 se mantienen: cero superposiciones, cero ingresos indebidos en pruebas negativas, cero accesos indebidos aceptados, una tarea por salida válida, p95 de búsqueda inferior a 2 s y menos de 1 % de errores inesperados bajo carga definida; carga inicial propuesta de hasta 100 VU, calibrada con recursos. No son cifras observadas. La ocupación se reporta como noches ocupadas/noches operativas disponibles del periodo, y los ingresos simulados se identifican por separado de ingresos reales. Definir denominadores, zonas horarias y criterios de inclusión en la Fase 03. No inventar un aumento de ventas ni reducir umbrales a posteriori sin explicarlo.

## 14. Correspondencia con los 16 criterios del docente

| N. | Criterio de la rúbrica | Evidencia de alcance prevista | Estado al cierre documental de Fase 02 |
|---:|---|---|---|
| 1 | Identificación del problema y requerimientos | Fases 01-03, hipótesis/validación y RF/RNF | Parcial: problema y alcance redactados; RF/RNF pendientes |
| 2 | Análisis y diseño del sistema | Flujos, BPMN, UML, ER y trazabilidad | Parcial: actores/procesos delimitados; modelado detallado pendiente |
| 3 | Arquitectura de Bajo y alto nivel | HLD, LLD, C4, ADR, contratos | Propuesta de alcance; diseño pendiente |
| 4 | Desarrollo basado en SDD | Constitución, spec.md, plan.md, tasks.md y commits | Pendiente |
| 5 | Pruebas unitarias e integracion | xUnit, Testcontainers y registros | Pendiente |
| 6 | Pruebas End to End | Playwright y resultados | Pendiente |
| 7 | Interfaz y experiencia de usuario | Portal/paneles responsive y flujos comprobados | Referencias disponibles; implementación pendiente |
| 8 | Escalabilidad del Frontend y backend | División de rutas, CDN, Nginx y réplicas | Pendiente |
| 9 | Escalabilidad de Base de datos | PostgreSQL, índices, pooling, EXPLAIN ANALYZE | Pendiente |
| 10 | Configuración de dominio y/o subdominio DNS y CDN | DNS, HTTPS y evidencia de CDN en URL real | Pendiente |
| 11 | Implementación Cache | Redis, TTL, invalidación y comparaciones | Pendiente |
| 12 | CI/CD | GitHub Actions, ejecuciones y despliegue | Pendiente |
| 13 | Pruebas de Carga k6 | Scripts, escenarios, umbrales y resultados | Pendiente |
| 14 | Codigo fuente y base de datos en Github | Repositorio, migraciones y seeds ficticios | Pendiente |
| 15 | Informe Final | Informe con referencias, evidencias y limitaciones | Pendiente |
| 16 | Presentación y dominio del Tema | Demostración y sustentación | Pendiente |

No se asignan puntajes: la imagen de la rúbrica no contiene ponderaciones. Los estados no equivalen a criterios aprobados por el docente. La matriz se actualizará en cada fase a partir de evidencia real.

## 15. Decisiones pendientes de validación

Las siguientes son propuestas concretas para reducir ambigúedad. No son datos del hospedaje ni autorización automática para implementar; aprobarlas o modificarlas en Fase 03 y registrar decisiones.

| ID | Tema | Propuesta inicial | Responsable de validar |
|---|---|---|---|
| DP-01 | Caso real/simulado, inventario y servicios | Si no hay acceso, caso simulado con datos sintéticos; no asumir 25 habitaciones ni tarifas de los mockups. | Estudiante y docente; administrador si existe |
| DP-02 | Fechas, horarios, estancia y zona | America/Lima; ingreso 14:00, salida 12:00 como ejemplo de política; salida posterior a entrada; no fechas pasadas. | Administrador/estudiante |
| DP-03 | Plazo de pago | Bloqueo pendiente de 15 minutos; liberar al vencer; reintento solo mientras vigente, con idempotencia. | Administrador/estudiante |
| DP-04 | Cancelación | Para MVP, cancelación antes del check-in programado, sin penalidad monetaria real; no cancelar estancia iniciada desde el portal. Definir caso no-show y excepciones. | Administrador/estudiante |
| DP-05 | Tarifas y precio | Tarifa festiva sobre base por noche; impedir intervalos festivos ambiguos para mismo tipo; congelar precio acordado; moneda PEN. | Administrador/estudiante |
| DP-06 | Check-in y salida | Reserva vigente/confirmada, habitación libre, limpia y operativa; autorización de recepción; manejo de salida anticipada/tardía y no-show por especificar. | Administrador/recepción |
| DP-07 | Mantenimiento | Bloqueo crítico impide ingreso y nuevas reservas que intersecten el bloqueo; revisar reservas existentes sin cancelación silenciosa. Definir fechas de bloqueo y resolución. | Administrador/recepción |
| DP-08 | Imágenes y contenido | Usar volumen compartido persistente y formularios simples; galería ampliada P1; validar tamaño/formato y derechos de uso. | Estudiante |
| DP-09 | Sesión y credenciales | Mismo origen, Identity y estrategia de sesión segura por decidir en LLD; no altas públicas de trabajadores. Definir recuperación segura si se implementa. | Estudiante |
| DP-10 | Infraestructura y SDD | Confirmar VPS, dominio/subdominio, acceso GitHub y Cloudflare, presupuesto, versiones y acepción de SDD. | Estudiante/docente |

## 16. Organización para Codex y cierre de fase

Estructura inicial (solo se muestran los dos archivos efectivamente redactados en esta etapa; las demás rutas son objetivo):

```text
HospedajeVargas/
  docs/
    01-analisis-del-problema.md
    02-alcance-y-objetivos.md
    03-actores-y-flujos.md                  (siguiente)
    04-requerimientos-funcionales.md       (pendiente)
    05-requerimientos-no-funcionales.md    (pendiente)
    06-reglas-de-negocio.md                 (pendiente)
```

Los siete módulos se desarrollarán en `backend/src/Modules/`; las especificaciones de cada incremento en `specs/`; frontend, infraestructura y pruebas se crearán conforme al plan aprobado. No generar aún tablas, endpoints, migraciones ni funcionalidades a partir de este documento solamente. Crear `AGENTS.md` y `STATUS.md` cuando se prepare el repositorio; mantener una fuente de verdad por tipo de documento y no duplicar requisitos en archivos inconexos.

### Prompt opcional de revisión (sin programar)

> Lee `docs/01-analisis-del-problema.md` y `docs/02-alcance-y-objetivos.md`, y `AGENTS.md` si existe. Verifica consistencia de OG/OE01-OE06, cinco actores, cuatro roles, siete módulos, un establecimiento, PostgreSQL y monolito modular. Identifica contradicciones, dependencias, prioridades P0/P1 y decisiones DP pendientes. No inventes hechos de campo, no cambies archivos, no escribas código ni generes el proyecto todavía. Responde en un máximo de diez puntos.

**Cierre:** Fase 02 redactada, pendiente de aprobación y validación de supuestos. La Fase 03 deberá definir flujos por actor, aproximadamente 40 RF consolidados, RNF medibles, reglas de negocio, criterios de aceptación y matriz de trazabilidad; ajustar cantidades según necesidades, no por llenar un número. Resolver decisiones DP antes de implementar las funciones correspondientes. El trabajo de esta fase no incluye código ejecutable, pruebas realizadas ni despliegue.
