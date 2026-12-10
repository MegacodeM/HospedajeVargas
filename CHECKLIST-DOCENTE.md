# Checklist de los 16 criterios del docente

Fuente original: [imagen de la rúbrica](docs/sdd/rubrica-docente.png) proporcionada en la conversación. La columna puntaje no contiene ponderaciones. No inventar peso, nota ni porcentaje de cumplimiento. **Estado de partida:** documentación redactada; 0 criterios certificados mediante implementación. El checklist diferencia diseño de evidencia; no marcar `[x]` hasta revisar el resultado real de cada criterio con docente.

| N.º | Criterio (rúbrica) | Diseño ya disponible | Evidencia requerida para marcar completo | Tarea/estado inicial |
|---:|---|---|---|---|
| 1 | Identificación del problema y requerimientos | F01–03, 40 RF/15 RNF/20 RN, fuentes | aprobación de caso/alcance y trazabilidad, distinguir evidencia regional e hipótesis local, entrevistas si real | T00/T30 · redactado, validación pendiente |
| 2 | Análisis y diseño del sistema | 40 CU/20 HU, UML/BPMN F04 y ER F07 | modelos revisados/renderizados, coherencia con implementación y trazabilidad | T00/T24/T30 · diseño, pendiente revisión |
| 3 | Arquitectura de Bajo y alto nivel | HLD, LLD, 11 ADR, C4 y clases | arquitectura real, grafo csproj, NetArchTest, explicar transacciones y contratos; aprobación ADR | T01/T24/T26 · diseñado |
| 4 | Desarrollo basado en SDD | constitution, 7 spec/plan/tasks, registro | confirmar significado con docente, aprobación, commits y pruebas vinculados a tareas; no solo documentos | T00–32 · planificado |
| 5 | Pruebas unitarias e integración | F03 AT, plan 11 | xUnit, Testcontainers, resultados/coverage, transacciones reales y negativos | T05–18/T24/T27 · no ejecutadas |
| 6 | Pruebas End to End | 6 flujos y UI-QA | Playwright sobre stack real, resultados y capturas | T19–24/T27 · no ejecutadas |
| 7 | Interfaz y experiencia de usuario | F08, 32 pantallas y 8 maquetas | SPA 5 actores, accesibilidad/responsive, datos reales de API demo y permisos | T19–24/T25 · maquetas, no UI real |
| 8 | Escalabilidad del Frontend y backend | C4, réplicas, chunks y CDN plan | build/chunks/LCP, dos réplicas, 20 solicitudes, sesión compartida, comparación p95/RPS, fallo controlado | T25/T26/T28/T29 · planificado |
| 9 | Escalabilidad de Base de datos | 49 tablas, GiST/índices, M00–09 | migraciones reales, EXPLAIN 3 consultas ×5, presupuesto pool y dataset, comparación y constraints | T02/T28 · diseño |
| 10 | Configuración de dominio y/o subdominio DNS y CDN | F05/12, Cloudflare | URL autorizada HTTPS válida, DNS resuelto, cabeceras CDN HIT assets, API excluida, red privada | T29 · bloqueado hasta G-DEP |
| 11 | Implementación Cache | ADR-007/LLD-04 y plan | Redis miss/hit, versión/invalidation, caída fallback y métricas | T25/T28 · no implementado |
| 12 | CI/CD | plan GitHub Actions | CI verde, fallo bloquea release y CD autorizado por SHA, migrate/smoke; evidencia real | T27/T29 · pendiente |
| 13 | Pruebas de Carga k6 | escenario 15min, 100 VU objetivo | scripts y raw resultados A/B/C/D, mezcla, p95 y errores, invariantes/capacidad real | T28 · no ejecutado |
| 14 | Codigo fuente y base de datos en Github | estructura y migraciones plan | repo autorizado con código, migraciones/DDL/seeds sintéticos y README; clon limpio; sin PII/dump/secretos | T01/T27/T30 · pendiente publicación |
| 15 | Informe Final | docs F01–09 y plan | informe con metodología, arquitectura, resultados reales, conclusiones y limitaciones, anexos | T30 · borrador documental, falta ejecución |
| 16 | Presentación y dominio del Tema | flujo TO-BE, ADR y guion | demo en vivo, responder preguntas, explicar GiST/UoW/outbox/SDD/Redis/k6 y límites; no simular evidencia | T30 · pendiente sustentación |

## Lista de verificación de cierre (rellenar al final)
- [ ] 01 Caso y requerimientos validados.
- [ ] 02 Modelos UML/BPMN/ER consistentes y visualizados.
- [ ] 03 HLD/LLD y arquitectura real revisados.
- [ ] 04 SDD verificado con tareas y commits.
- [ ] 05 Pruebas unitarias/integración ejecutadas y revisadas.
- [ ] 06 Playwright E2E mínimo aprobado.
- [ ] 07 UI responsive y accesible verificada.
- [ ] 08 Escalabilidad front/backend medida.
- [ ] 09 PostgreSQL evaluado con integridad y planes.
- [ ] 10 DNS/CDN/HTTPS públicos verificados.
- [ ] 11 Redis implementado y medido.
- [ ] 12 CI/CD real verificado.
- [ ] 13 k6 ejecutado y métricas honestas.
- [ ] 14 GitHub código y migraciones/seeds, sin secretos.
- [ ] 15 Informe con resultados y limitaciones.
- [ ] 16 Presentación y demo revisadas.

Si un criterio falta, registrar en STATUS.md y en informe. No cambiar objetivo después de medir para aparentar aprobación. No equiparar 9/9 documentos con 16/16 evaluación.
