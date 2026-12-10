# Plantillas de evidencias, informe y sustentación (vacías)

**No son resultados de ejecución.** Crear archivos reales en `docs/evidencias/` durante T05–T30, no rellenar de memoria. Eliminar datos privados de outputs antes de compartir. Utilizar ruta `docs/evidencias/<criterio>/<fecha-commit>/` y nombres únicos; registrar ubicación en checklist. Mantener también logs completos privados si no se pueden publicar.

## 1. Registro de prueba
| ID AT/RNF/UX | RF/RN/EP | Commit y fecha | Entorno/versiones/fixture | Comando y esperado | Resultado observado | Estado | Evidencia |
|---|---|---|---|---|---|---|---|
| — | — | — | — | — | — | NO EJECUTADA | — |

## 2. Evaluación k6 A/B/C/D
| Run | SHA / dataset / semilla | Réplicas / cache / índices | VU y duración real | p50/p95/p99 search meseta | p95 público / RPS | Errores inesperados / denominador | CPU/RAM/conn | Hit/miss | Invariantes y archivo raw |
|---|---|---|---|---|---|---|---|---|---|
| — | — | — | — | — | — | — | — | — | NO EJECUTADA |

Registrar cada repetición, perfil red/hardware, calentamiento, versión herramienta, mezcla real y pausas. Comparar medianas (n indicado), separar errores esperados y validados. No dibujar gráficos antes de tener datos.

## 3. EXPLAIN y restauración
| Consulta Q1/Q2/Q3 | Config A/B | Ejecución 1–5 | Duración/buffers/filas | Plan y tamaño | Mediana / cambio | Estado |
|---|---|---|---|---|---|---|
| — | — | — | — | — | — | NO EJECUTADA |

| Backup ID / fecha | Edad al restaurar (RPO) | Duración (RTO) | BD/media/keyring coordinados | Conteos/invariantes/3 lecturas | Evidencia | Estado |
|---|---|---|---|---|---|---|
| — | — | — | — | — | — | NO EJECUTADA |

## 4. CI/CD y despliegue
| SHA/tag/digest | Workflow run ID | CI/tests | Bloqueo controlado | Migra/backup | Smoke y health | URL/DNS/CDN/TLS | Estado |
|---|---|---|---|---|---|---|---|
| — | — | — | — | — | — | — | NO EJECUTADA |

Usar links/capturas de runs autorizados, no contraseñas/tokens ni direcciones privadas sensibles. Si G-DEP falta, declarar pendiente. 

## 5. Estructura propuesta del informe final (redactar después de implementar)
1. Portada/curso/proyecto y resumen; autores reales y alcance académico.
2. Realidad problemática con fuentes verificables y limitación de campo, objetivos, justificación.
3. Alcance, actores, RF/RNF/RN y SDD (decisiones realmente aprobadas).
4. AS-IS hipotético vs TO-BE, CU/BPMN y trazabilidad; HLD/LLD, ADR, ER/normalización e integridad.
5. Implementación real por módulos y pantallas (capturas de la aplicación, no maquetas), stack/versiones, repositorio.
6. Pruebas (unitaria, integración, arquitectura, E2E): método, resultados reales, fallos y correcciones.
7. Escalabilidad, PostgreSQL/EXPLAIN, Redis, k6 A/B/C/D: tabla y análisis sin extrapolar capacidad comercial. DNS/CDN/CI/CD y recuperación con evidencia.
8. Cumplimiento de rúbrica, limitaciones, conclusiones respecto a objetivos, trabajo futuro, referencias y anexos. Sin afirmaciones de impacto económico no medido.

## 6. Guion de demostración (adaptar al tiempo asignado por docente)
- Contexto: un hospedaje, problema, cinco actores, siete módulos y por qué monolito modular. Mostrar requerimiento y tarea SDD que sustentan una operación.
- Visitante consulta; cliente se registra/login, busca y acepta precio/política; crea reserva, pago simulado, consulta/cancelación alternativa. Mostrar resultado persistido.
- Recepción registra check-in/out; tarea automática única; asignar; limpieza inicia/finaliza e incidencia. ADMIN modifica tarifa/contenido y consulta reportes. Verificar denegación por rol.
- Explicar rango [entrada,salida), EXCLUDE GiST y transacción; demostrar caso concurrente con tests, idempotencia y rollback. Outbox, cookies y dos réplicas; Redis no autoridad. Mostrar C4/ER, pruebas y resultados reales k6/CI/DNS/CDN si existen.
- Conclusión: qué objetivos se lograron, qué no, por qué; un VPS no HA, pago simulado, P1 diferido y futuro. No sostener que un mockup es sistema. Preparar demo local si falla Internet.

Preguntas que practicar: ¿por qué modular y no microservicios?, ¿qué protege PostgreSQL en dos réplicas?, ¿qué ocurre si pago vence durante lock?, ¿qué pasa con el check-out si falla tarea?, ¿por qué TTL no confirma reserva?, ¿cómo revoca sesión?, ¿qué significa p95/VU?, ¿cómo comparó índices/caché/réplicas?, ¿qué evidencia respalda cada criterio?
