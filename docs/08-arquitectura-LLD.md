# FASE 06 — Arquitectura de bajo nivel (LLD)

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 06** · 10/12/2026 · **Estado:** diseño propuesto, pendiente de aprobación y verificación. No es código ejecutable ni evidencia de pruebas.

## 0. Fuente de verdad y uso para Codex

Base: [problemática](01-analisis-del-problema.md), [alcance](02-alcance-y-objetivos.md), [actores](03-actores-y-flujos.md), [RF/Gherkin](04-requerimientos-funcionales.md), [RNF](05-requerimientos-no-funcionales.md), [RN](06-reglas-de-negocio.md), [modelado](diagramas/00-indice-fase04.md), [hallazgos](diagramas/05-revision-y-pendientes.md), [HLD](07-arquitectura-HLD.md) y [11 ADR](arquitectura/00-indice.md). Se conservan 40 RF (38 P0/2 P1), 15 RNF P0, 20 RN, 40 CU, 20 HU y 52 escenarios AT. Las decisiones de este LLD son propuestas técnicas que concretan HLD; no aprueban DP-01–10, ni reescriben las fuentes. En caso de conflicto detener la tarea afectada y registrar resolución con IDs. Un establecimiento, cinco actores, cuatro roles, siete módulos, pagos simulados. No generar migraciones ni código en esta fase.

| Documento | Uso |
|---|---|
| [LLD-01 REST](lld/01-api-rest.md) | Rutas, DTO, ejemplos JSON, validaciones y permisos |
| [LLD-02 módulos](lld/02-modulos-y-contratos.md) | Modelos, entidades, puertos y orquestación |
| [LLD-03 seguridad](lld/03-seguridad-errores.md) | Cookies, CSRF, autorización, ProblemDetails |
| [LLD-04 transacciones](lld/04-transacciones-y-procesos.md) | Locks, idempotencia, outbox, jobs, caché, reportes |
| [LLD-05 trazabilidad](lld/05-trazabilidad-y-pendientes.md) | RF/RNF/RN, ADR, escenarios y hallazgos |
| [LLD-06 validación](lld/06-validacion-codex.md) | Puertas de aprobación, pruebas futuras y prompt |
| [LLD-07 diagramas](lld/07-indice-diagramas.md) | Fuentes PlantUML locales |

## 1. Estructura física propuesta para implementación

Una solución .NET 10 y una SPA Vite/React/TypeScript/Tailwind; **un solo host desplegable**. Para cinco días evitamos cuatro csproj por módulo. Elegimos dos proyectos por módulo (contrato público y ensamblado de implementación con cuatro capas lógicas). 14 proyectos de módulos + BuildingBlocks + Api = 16 proyectos de producción; 3 proyectos de pruebas .NET. Migrador es modo CLI de Api, ejecutado como job único de la misma imagen. No se crean estos archivos todavía.

```text
HospedajeVargas/
├── AGENTS.md / README.md / ROADMAP.md / STATUS.md    # F09
├── .github/workflows/ci.yml, cd.yml
├── .specify/memory/constitution.md                   # F09, si Spec Kit aprobado
├── specs/                                          # F09, por incremento
├── backend/
│   ├── HospedajeVargas.sln
│   ├── Directory.Build.props / Directory.Packages.props / global.json
│   ├── src/
│   │   ├── HospedajeVargas.Api/
│   │   │   ├── Program.cs, Composition/, Orchestration/, Jobs/
│   │   │   ├── Security/, Middleware/, Health/, MigrationRunner/
│   │   │   └── appsettings.json, Dockerfile
│   │   ├── BuildingBlocks/                          # Hv.BuildingBlocks.csproj
│   │   │   ├── Time/, Results/, Transactions/, Events/, Correlation/
│   │   └── Modules/
│   │       ├── Identity/
│   │       ├── Rooms/
│   │       ├── Reservations/
│   │       ├── Billing/
│   │       ├── Notifications/
│   │       ├── Reporting/
│   │       └── Website/
│   │           # Cada módulo: patrón inferior, no carpetas vacías
│   └── tests/UnitTests/, IntegrationTests/, ArchitectureTests/
├── frontend/
│   ├── public/, package.json, package-lock.json, vite.config.ts
│   └── src/
│       ├── app/             # router, providers, session bootstrap
│       ├── layouts/         # Public, Admin, Receptionist, Housekeeping
│       ├── pages/           # public, customer, admin, receptionist, housekeeping
│       ├── features/        # identity, rooms, reservations, billing,
│       │                    # notifications, reporting, website
│       ├── components/      # botones, tablas, modal, calendario, formularios
│       ├── services/        # http, csrf, ProblemDetails, typed client
│       ├── hooks/, types/, assets/, main.tsx, App.tsx
├── database/postgresql/seeds/, performance/, backup/
├── infrastructure/nginx/, redis/, cloudflare/, scripts/
├── tests/e2e/, k6/
├── docs/                    # documentos y evidencias
├── .env.example, .gitignore
└── docker-compose.yml, docker-compose.prod.yml
```

Patrón repetido para cada módulo (ejemplo Reservations):

```text
Modules/Reservations/
├── Contracts/
│   ├── Hv.Reservations.Contracts.csproj
│   ├── IReservationsFacade.cs
│   └── DTO/, Events/
└── Implementation/
    ├── Hv.Reservations.csproj
    ├── Domain/Entities/, ValueObjects/, Rules/
    ├── Application/UseCases/, Ports/, Validators/
    ├── Infrastructure/Persistence/, Migrations/, Adapters/
    ├── Presentation/Controllers/, DTO/
    └── ModuleRegistration.cs
```

Nombres de proyectos: `Hv.Identity`, `Hv.Rooms`, `Hv.Reservations`, `Hv.Billing`, `Hv.Notifications`, `Hv.Reporting`, `Hv.Website` y sus `*.Contracts`; ensamblados de contrato solo DTO inmutables, fachadas y eventos de módulo, sin EF/ASP.NET/Redis. Los proyectos de implementación usan sus propios Contracts y BuildingBlocks; no referencian ninguna implementación ajena. Si un flujo necesita colaboración, su puerto de orquestación en el contrato propio se implementa en Api/Orchestration. Api referencia los 7 contratos y las 7 implementaciones para registrar módulos y controllers. La orquestación llama fachadas, no DbContexts/repositorios ajenos. BuildingBlocks no conoce módulos. Se permiten dependencias de contratos hacia BuildingBlocks, no hacia otros contratos; DTO de intercambio usa IDs y valores simples. No usar referencias circulares, `InternalsVisibleTo` solo para pruebas justificadas, ni service locator global. Los modelos de dominio no importan infraestructura; Application depende de Domain/puertos, Infrastructure implementa puertos y Presentation invoca Application; Domain no conoce el host. NetArchTest verifica dependencias de namespaces además del grafo csproj. Ensamblados de implementación exponen solo registro y adaptadores públicos necesarios; entidades internas.

## 2. Diseño de aplicación y patrones

| Patrón | Aplicación concreta | Evitar |
|---|---|---|
| Aggregate / entidad / VO | Reserva, habitación, tarea, pago; DateRange, Money, PolicySnapshot | Anemic model con estados editables arbitrariamente |
| Use case / application service | Comandos/consultas explícitos por RF, handler pequeño | CQRS con bases separadas o MediatR obligatorio |
| Repository específico | Buscar/guardar agregados y consultas proyectadas | repositorio genérico que expone IQueryable ajeno |
| Unit of Work | Coordinador en Api y conexión/transacción única | SaveChanges independiente que confirma parcial |
| Facade / puertos | contratos de módulo y orquestador | HTTP entre módulos, importar entidades ajenas |
| Policy / strategy | cotización por noche, permisos por recurso, pago simulado | cambiar reglas mediante flags del navegador |
| Optimistic concurrency | version en edición administrativa | sobrescribir edición ajena |
| Pessimistic lock + constraint | control PostgreSQL por cuarto y tipo | mutex local o Redis como autoridad |
| Outbox / consumer idempotente | avisos e invalidaciones después del commit | broker nuevo, promesa de exactly-once |
| Cache-aside versionada | proyecciones públicas | disponibilidad o sesión cacheada |
| Dependency injection | host composición, TimeProvider de pruebas, adaptadores | dependencias estáticas y mocks de integridad SQL |

API controllers con `[ApiController]` conceptual; validación de binding y DTO, reglas de aplicación y dominio y restricciones en PostgreSQL. No introducir dependencia adicional para mediar commands salvo decisión. OpenAPI desde contratos HTTP y respuestas; ProblemDetails centralizado. Consultas devuelven proyección sin tracking, comandos no aceptan entidad EF como input. Las firmas de LLD-02 son pseudocontratos, no clases implementadas.

## 3. Límites de persistencia, tiempos y operaciones

Mantener siete esquemas de HLD; cada DbContext conoce su esquema y migraciones, conexión Npgsql compartida para la unidad de trabajo coordinada. Control de escritura: [LLD-04](lld/04-transacciones-y-procesos.md). Una transacción común para crear, pagar/cancelar/expirar, check-in/out, bloqueo y auditoría. Historial y precio/política congelados. Asignación activa `daterange` [entrada,salida), exclusión GiST por habitación; ocupación real independiente. PostgreSQL es autoridad, Redis descartable. Una réplica local, dos para demostrar escalado, claves/sesiones/media compartidas y job migrador único. Fase 07 define DDL, ER, FKs, migraciones, tipos físicos e índices (no se generan aquí). El límite de cinco días no garantiza cumplir todos los criterios: diferir P1 y declarar bloqueos.

## 4. Diseño del frontend (lógico)

React Router (propuesta), rutas públicas `/`, `/habitaciones`, `/reservar`, `/login`, `/registro`; autenticado CUSTOMER `/mis-reservas`, sin dashboard separado. Layouts `/admin`, `/receptionist`, `/housekeeping` lazy. Session bootstrap GET /api/v1/auth/me (401 => anónimo); consulta token CSRF inicial y tras login/logout. Estado de formulario local, estado de servidor consultado/invalidados por mutación exitosa, no duplicar datos de negocio en estado global; un cliente HTTP typed compartido con cookies same-origin, parse ProblemDetails, errores de campos, 401 reautenticar preservando retorno interno, 403 mensaje de permiso, 404 discreto, 409 reconsultar/confirmar precio, 429 respetar Retry-After, 503 permitir reintento seguro. Usar cadenas de importes; cálculos autoritativos en servidor. Claves K por intención conservadas hasta resultado/reconsulta (no guardar PII ni sesión en localStorage). AbortController cancela lectura obsoleta al cambiar fechas; no interpretar cancelación HTTP de escritura como rollback. Pantallas de carga/error/vacío, tablas y formularios opacos, granate/blanco; glassmorfismo solo topbar, modales y panel flotante; teclado y contraste; metas RNF-08/09 intactas. UI detallada F08.

## 5. Configuración y operación

Parámetros de aplicación: ConnectionStrings:Postgres, Redis endpoint/credencial, Session:IdleMinutes=30/AbsoluteHours=8, Policies con zona America/Lima/15 min/horario de llegada/salida aprobados, Media:Root y límite 5 MiB, Jobs:ExpiryIntervalSeconds<=60 y lease/retry; claves/certificados protegidos, no valores secretos en appsettings/Git. Validación de configuración al arrancar; rechazar modo pago real. `.env.example` con nombres y placeholders, no credenciales; ambiente demo explícito. Logs estructurados, versión/instancia, correlación, latencias/pool, edad outbox, expiración; readiness DB/esquema, Redis degradado. Pruebas y despliegue conforme ADR-009/010/011, sin afirmar ejecución. La base y media/claves se respaldan coherentemente y se restaura en entorno aislado. No exponer puertos de DB/Redis ni endpoints diagnósticos a Internet.

## 6. Orden propuesto de implementación futura

F07 modelo de datos; F08 UX/UI; F09 constitución/spec/plan/tasks y aprobaciones. Posteriormente: esqueleto + prueba de enlistamiento, Identity, Rooms, tarifas Billing, reserva+pagos+expiración, recepción+limpieza, avisos/reportes/Website, integración frontend, pruebas/Redis/escalado/DevOps/k6. Cada incremento compila y ejecuta escenarios P0 asociados, actualiza STATUS, conserva evidencias y no inventa aprobación. Una tarea por vez en Codex; no entregar todos los prompts a la vez. El archivo [LLD-06](lld/06-validacion-codex.md) permite auditar sin crear código.
