# Hospedaje Vargas — HV-2026

Sistema web académico de reservas y operaciones de un hospedaje en Huamanga, Ayacucho. **Estado: T01 parcial; estructura técnica local provisional.** Hay host mínimo, frontend inicial y pruebas de arquitectura; no hay funcionalidades de negocio, URL desplegada, base de datos creada ni migraciones. Caso académico simulado; confirmación docente pendiente. El plazo de cinco días es objetivo ambicioso, no garantía.

## Empezar en Visual Studio Code
Consulta [STATUS](STATUS.md) y las [decisiones](docs/sdd/01-auditoria-y-decisiones.md) antes de cualquier tarea. T01 tiene autorización técnica local provisional y G-BASE sigue parcial. T02 exige sus propias puertas y autorización; todavía no existe archivo Compose.

Para verificar el esqueleto local, desde la raíz: `dotnet build backend/HospedajeVargas.sln --no-restore` y `dotnet test backend/tests/ArchitectureTests/Hv.ArchitectureTests.csproj --no-restore`; en `frontend/`, `npm run build`. Estas instrucciones presuponen dependencias ya restauradas. El host expone `/health`; no representa una prueba de base de datos ni funcionalidad de negocio.

## Diseño propuesto
- Monolito modular ASP.NET Core .NET 10, C#, EF Core/Npgsql, PostgreSQL 18 (7 esquemas). React + TypeScript + Vite + Tailwind, mismo origen, Redis solo caché pública. Docker Compose, Nginx, Cloudflare, GitHub Actions. Tests xUnit, Testcontainers, NetArchTest, Playwright, k6.
- 5 actores: visitante sin rol; cliente, ADMIN, RECEPTIONIST, HOUSEKEEPING. Un hospedaje y una habitación física por reserva. Pagos simulados, no pasarela real. 40 RF, 15 RNF, 20 RN; 38 P0 + 2 P1. 68 EP originales, propuesta CR-01 pendiente.
- Módulos Identity, Rooms, Reservations, Billing, Notifications, Reporting, Website. El cliente sigue en portal público tras login. Granate/blanco y glassmorfismo selectivo; maquetas en docs/ui-references.

## Índice documental
| Fase | Archivo principal / índice |
|---|---|
| 01 | [Problema](docs/01-analisis-del-problema.md) |
| 02 | [Alcance](docs/02-alcance-y-objetivos.md) |
| 03 | [Actores](docs/03-actores-y-flujos.md), [RF](docs/04-requerimientos-funcionales.md), [RNF](docs/05-requerimientos-no-funcionales.md), [RN](docs/06-reglas-de-negocio.md) |
| 04 | [Análisis, UML y BPMN](docs/diagramas/00-indice-fase04.md) |
| 05 | [HLD](docs/07-arquitectura-HLD.md), [ADR](docs/arquitectura/00-indice.md) |
| 06 | [LLD](docs/08-arquitectura-LLD.md), [API](docs/lld/01-api-rest.md) |
| 07 | [PostgreSQL](docs/09-diseno-postgresql.md), [diccionario](docs/base-de-datos/02-diccionario-de-datos.md) |
| 08 | [UX/UI](docs/10-diseno-UI-UX.md), [referencias](docs/ui/05-referencias-visuales.md) |
| 09 | [Índice SDD](docs/sdd/00-indice.md), [pruebas](docs/11-plan-de-pruebas.md), [DevOps](docs/12-devops-y-escalabilidad.md), [tareas](docs/sdd/02-tareas-maestras.md) |

## Implementación futura y control
- [AGENTS.md](AGENTS.md) · [Constitución](.specify/memory/constitution.md) · [ROADMAP](ROADMAP.md) · [STATUS](STATUS.md) · [Rúbrica](CHECKLIST-DOCENTE.md).
- Los 7 directorios `specs/` contienen spec.md, plan.md y tasks.md; 33 tareas maestras T00–T32. P00 es inspección, T01 solo tras G-BASE. No crear todos los módulos a la vez. Commit local por incremento después de revisar diff. No publicar sin autorización.
- Una vez implementado: README se completará con versiones verificadas, comandos reales, variables requeridas sin valores secretos, migración única, seed demo, ejecución local y pruebas. El plan de despliegue se encuentra en docs/12; no copiarlo como configuración ejecutable sin revisión.
- Archivo original F01–08 inalterado; dos guías antiguas archivadas, las nuevas son las activas. Ver manifiesto `docs/sdd/04-manifiesto-originales.md` para comprobar identidad de bytes.
