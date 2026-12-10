# FASE 05 — Índice de arquitectura y ADR

Estado: 11 ADR propuestos para aprobación (10/12/2026). No constituyen implementación ni aprobación de políticas. La decisión técnica propuesta se aplica tras revisión; toda modificación de RF/RN/DP requiere actualizar la fuente normativa y pruebas.

[HLD principal](../07-arquitectura-HLD.md) · [Trazabilidad y hallazgos](01-trazabilidad-y-pendientes.md) · [Referencias, validación y prompt](02-referencias-y-validacion.md)

| ADR | Decisión | Estado |
|---|---|---|
| [ADR-001](adr/ADR-001-monolito-modular.md) | Monolito modular y unidad desplegable | Propuesto |
| [ADR-002](adr/ADR-002-limites-y-contratos.md) | Límites modulares, composición y contratos | Propuesto |
| [ADR-003](adr/ADR-003-postgresql.md) | PostgreSQL como autoridad e historia | Propuesto |
| [ADR-004](adr/ADR-004-transacciones.md) | Transacciones locales coordinadas, locks y reloj | Propuesto |
| [ADR-005](adr/ADR-005-outbox.md) | Eventos durables y auditoría | Propuesto |
| [ADR-006](adr/ADR-006-seguridad.md) | Identity, sesión revocable y protección de datos | Propuesto |
| [ADR-007](adr/ADR-007-cache.md) | Redis cache-aside versionada y CDN restringida | Propuesto |
| [ADR-008](adr/ADR-008-frontend.md) | SPA, mismo origen y diseño responsive | Propuesto |
| [ADR-009](adr/ADR-009-despliegue.md) | VPS, Docker Compose, Nginx y Cloudflare | Propuesto |
| [ADR-010](adr/ADR-010-ci-cd.md) | CI/CD y migraciones controladas | Propuesto |
| [ADR-011](adr/ADR-011-observabilidad-y-recuperacion.md) | Observabilidad, recuperación y evaluación | Propuesto |
