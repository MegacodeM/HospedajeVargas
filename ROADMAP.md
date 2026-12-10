# ROADMAP — Ruta crítica de cinco días (propuesta)

**No es garantía ni avance real.** Las fases 01–09 ya están redactadas; falta validación humana, herramientas y código. El día 1 de implementación comienza después de la preparación local y puertas necesarias. Separar diseño, ejecución y evidencia. Seguir dependencias exactas de [tareas maestras](docs/sdd/02-tareas-maestras.md). La cuota de Codex, infraestructura y dedicación son condicionantes externos.

| Día | Objetivo | Tareas y prioridad | Puerta de salida (evidencia real) |
|---|---|---|---|
| 1 | Fundamentos | T00 auditoría, aprobar G-BASE/G-BD/DP pertinentes; T01 host, T02 spike/migrador, T03 audit, T04 outbox, T05 Identity | Build, DB test real, sesiones y permisos iniciales, grafo de módulos; resolver bloqueos antes de seguir |
| 2 | Núcleo de reserva | T06 habitaciones, T07 políticas y contenido, T08 tarifas, T09 publicación, T10 disponibilidad/reserva/expiry, T11 pago, T12 cancelación; T19 portal cuando dependencias estén | Reserva persiste, GIst/23P01, pago único, expiración, política congelada; búsqueda/registro UI cuando disponible |
| 3 | Ciclo operativo | T13 check-in/out, T14 limpieza, T15 incidencias, T16 tablero, T17 avisos, T18 informes, T20–23 front por rol | Ciclo huésped→limpieza→administración; E2E funcional progresivo, sin datos privados ni duplicidad |
| 4 | Calidad y operación | T24 regresión local (pruebas en cada incremento, no esperar al día 4), T25 Redis y frontend, T26 2 réplicas/restore, T27 CI | AT críticos locales en T24 y operativos en T25–27, permisos, arquitectura, evidencia restore y caché/CI; si hay fallos corregir antes de despliegue |
| 5 | Evidencia y entrega | T28 k6 + EXPLAIN, T29 CD/DNS/CDN si G-DEP, T30 informe, demo y rúbrica | Métricas reales y limitaciones, URL verificable si autorizada; no inventar aprobación de criterios |
| Posterior | P1 | T31 perfil, T32 galería y mejoras aprobadas | RF-006/040; solo si P0 y tiempo lo permiten |

Ruta crítica: T01→02→03→04/05→06/07→08→10→11→12→13→14→15→16/17→18→UI→24→25→26→27/28→29 (si recursos)→30. T19 puede iniciarse tras T05/07/09, y desarrollo UI/pruebas acompaña cada slice. T21 y T22 comparten componentes, no duplicar API. T30 puede registrar estado parcial si T29 pendiente. Las dependencias maestras prevalecen sobre este resumen. Las pruebas unitarias/integración se implementan por tarea; T24 concentra regresión funcional local; T25–27 completan pruebas operativas y T30 cierra evidencias.

## Si se agota el plazo o cuota
No sacrificar integridad, seguridad, pruebas críticas ni falsificar CI/CD. Diferir RF-006 y RF-040, recuperación, filtros secundarios y extras, mantener alcance P0. Simplificar visualización sin retirar funcionalidad P0. Si 38 RF P0 no caben, priorizar flujo demostrable seguro, registrar qué faltó y solicitar aprobación de alcance/plazo; no declarar MVP completo. No repetir prompts de auditoría masiva; reanudar con P-RESUME y pedir una tarea. Reservar tiempo para evidencias y exposición.
