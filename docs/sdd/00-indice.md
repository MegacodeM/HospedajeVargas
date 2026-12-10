# FASE 09 — SDD y preparación definitiva para Codex

**Proyecto:** Hospedaje Vargas · HV-2026 · 10/12/2026. **Estado:** documentación inicial de 9/9 fases redactada, consolidada, pendiente de revisión y aprobaciones. No implementación, migración ejecutada, prueba ni despliegue. SDD = Spec-Driven Development provisional. Los artefactos son manuales, no un Spec Kit inicializado. Confirmar con el docente antes de usar herramientas automáticas.

## Leer en este orden
| Archivo | Uso |
|---|---|
| [Guía de inicio](../../LEEME-PRIMERO.md) | abrir en VS Code y configurar Codex |
| [README](../../README.md) | índice de fases 01–09 |
| [AGENTS](../../AGENTS.md) y [Constitución](../../.specify/memory/constitution.md) | instrucciones y principios antes de editar |
| [Auditoría y decisiones](01-auditoria-y-decisiones.md) | puertas, H/UI-H, CR, aprobación explícita |
| [Registro maestro](02-tareas-maestras.md) | T00–T32 con dependencias y salida |
| [Trazabilidad](03-trazabilidad-integrada.md) | 40 RF, CU/HU, 68 EP, RN/RNF/ADR/AT y tarea |
| [Manifiesto](04-manifiesto-originales.md) | comprobación de archivos originales |
| [Control de entrega](06-control-de-entrega.md) | comprobaciones documentales y límites |
| [Evidencias](05-plantillas-evidencia.md) | plantillas vacías y guion |
| [Plan de pruebas](../11-plan-de-pruebas.md) | 52 AT, 15 RNF, E2E y QA |
| [DevOps](../12-devops-y-escalabilidad.md) | Docker, PostgreSQL, Redis, k6, CI/CD, DNS/CDN y restore |
| [Roadmap](../../ROADMAP.md), [Estado](../../STATUS.md), [Rúbrica](../../CHECKLIST-DOCENTE.md) | seguimiento real y plazos |
| [Prompts](../../PROMPTS-CODEX.md) | 33 prompts P00–32 y 3 auxiliares; ejecutar uno por vez |
| [Diagrama de flujo SDD](diagramas/01-flujo-sdd.puml) | proceso de autorización/ejecución |

## Especificaciones por módulo
| Módulo | Qué/por qué | Cómo | Tareas |
|---|---|---|---|
| Identity | [spec](../../specs/001-identity/spec.md) | [plan](../../specs/001-identity/plan.md) | [tasks](../../specs/001-identity/tasks.md) |
| Rooms | [spec](../../specs/002-rooms/spec.md) | [plan](../../specs/002-rooms/plan.md) | [tasks](../../specs/002-rooms/tasks.md) |
| Reservations | [spec](../../specs/003-reservations/spec.md) | [plan](../../specs/003-reservations/plan.md) | [tasks](../../specs/003-reservations/tasks.md) |
| Billing | [spec](../../specs/004-billing/spec.md) | [plan](../../specs/004-billing/plan.md) | [tasks](../../specs/004-billing/tasks.md) |
| Notifications | [spec](../../specs/005-notifications/spec.md) | [plan](../../specs/005-notifications/plan.md) | [tasks](../../specs/005-notifications/tasks.md) |
| Reporting | [spec](../../specs/006-reporting/spec.md) | [plan](../../specs/006-reporting/plan.md) | [tasks](../../specs/006-reporting/tasks.md) |
| Website | [spec](../../specs/007-website/spec.md) | [plan](../../specs/007-website/plan.md) | [tasks](../../specs/007-website/tasks.md) |

Una tarea cross-module se ejecuta una sola vez según su ID maestro. Todas las especificaciones son vistas derivadas de F03–08, no cambios de negocio. No ejecutar comandos de Spec Kit sin instalar y verificar integración compatible ni sobrescribir estos archivos; consulta [guía oficial](https://github.github.io/spec-kit/quickstart) si se decide adoptar. 

**Inicio autorizado ahora:** lectura y P00. **Inicio de código:** T01 después de G-BASE y permiso explícito, luego tareas dependientes. Las demás puertas no se presuponen. No bloquear P00 por falta de VPS. El informe final y evidencias se generan con implementación real.
