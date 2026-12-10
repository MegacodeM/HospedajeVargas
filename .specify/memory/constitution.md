# Constitución SDD — Hospedaje Vargas

**Versión:** 1.0 propuesta, 10/12/2026. **Ratificación:** pendiente de G-BASE. Esta constitución orienta las tareas, no aprueba políticas ni sustituye RF/RN. SDD significa provisionalmente Spec-Driven Development; confirmar con docente. Se proporcionan artefactos manuales, no una instalación ni ejecución de GitHub Spec Kit.

## I. Especificación antes de implementación
Cada incremento parte de RF/RN/RNF y casos de aceptación, cuenta con spec.md (qué/por qué), plan.md (cómo) y tasks.md (dependencias/pruebas), consulta ADR y contratos. Un cambio de negocio se aprueba primero y actualiza fuentes, después código. Cada task ejecutada por Codex debe tener diff, prueba y revisión humana; registrar razones si una prueba no se ejecutó. No cerrar por porcentaje de archivos generados.

## II. Arquitectura modular mínima
Un hospedaje; 7 módulos en una unidad desplegable, 4 roles autenticados y anónimo. 2 proyectos por módulo, un host y BuildingBlocks según LLD. Dependencias acíclicas, dominio independiente, contratos inmutables, DB por esquema, coordinador en host. Priorizar claridad y alcance cinco días. No crear un microservicio, broker, multiempresa, pago real ni nueva capa tecnológica por conveniencia.

## III. Integridad y seguridad son invariantes
PostgreSQL autoridad de negocio y locks; intervalo semiabierto y exclusión; sesión revocable, autorización backend, CSRF, propiedad y mínimos datos; pagos simulados idempotentes; expiración inclusiva; estancia y tarea únicas; no check-in si cuarto no preparado. Auditar mutaciones y outbox en commit. Redis/CDN solo información pública permitida. Mantener historia y transacciones atómicas. Las pruebas de seguridad/concurrencia son obligatorias y negativas, no deben sacrificarse por cronograma. Política pendiente bloquea tarea afectada.

## IV. UX verificable y accesible
Una SPA, cliente sigue en portal; paneles por roles, limpieza móvil primero. Granate/blanco, glassmorfismo selectivo, superficies opacas legibles, estados explícitos. No acciones sin permiso o contrato, no métricas inventadas ni información privada en UI no autorizada. Verificar responsive, teclado y contraste. Imágenes autorizadas/generadas para referencia, no copiar maquetas como runtime.

## V. Pruebas y evidencia reproducible
xUnit, Testcontainers PostgreSQL/Redis, NetArchTest, Playwright y k6 según RNF. Escribir pruebas antes o junto al incremento, provocar fallo relevante y verificar corrección; preservar resultados reales, dataset sintético determinista y reloj controlable. Umbrales originales son objetivos: no disminuir después del ensayo sin CR. No declarar conformidad si falta evidencia. Datos privados, contraseñas y backups reales fuera de GitHub. 

## VI. Operación y escalabilidad responsables
CI bloquea releases defectuosos. Docker Compose con datos persistentes, migrador único; dos réplicas y Nginx, sesiones/medios compartidos. DNS/CDN HTTPS cuando recursos autorizados; CDN sin datos privados. Backups externos y restore aislado. Un VPS no es alta disponibilidad. Evaluar A/B/C/D con mismo entorno/dataset y sin retirar integridad. Permiso explícito para acciones externas.

## VII. Gobernanza y cambio
AGENTS.md operacionaliza principios. Estudiante/ADMIN si caso real y docente según alcance aprueban DP/ADR/CR, dejando ID, fecha, justificación, alcance y AT actualizados. El registro de decisiones en docs/sdd prevalece solo cuando una modificación se aprobó y la fuente normativa se actualizó. Constitución y tareas cambian bajo control de versiones. La aceptación final requiere los 16 criterios respaldados; si alguno falta, declarar estado y limitación. No confundir avance documental con código implementado.
