# ADR-008 — SPA, mismo origen y diseño responsive

**Estado:** Propuesto para aprobación · 10/12/2026  
**Proyecto:** HV-2026 · **Trazabilidad:** RF-001–003, RF-009–010, RF-013, RF-016–018, RF-021, RF-036–040; RNF-08/09  
**Fuente de contexto:** [HLD](../../07-arquitectura-HLD.md) y [pendientes](../01-trazabilidad-y-pendientes.md).

## Contexto
Portal cliente/visitante compartido y paneles diferentes; límite de tamaño y plazo.

## Alternativas
Varias SPAs duplican componentes; SSR añade complejidad; una SPA Vite: elegida.

## Decisión propuesta
React TypeScript Tailwind, portal y tres paneles lazy, Nginx sirve build; /api mismo origen. Diseño granate/blanco y blur selectivo, estados textuales, foco y contraste; imágenes optimizadas.

## Consecuencias y riesgos
Control de rutas UI no seguridad; SEO avanzado fuera del MVP. Documentar LCP y bundle, no prometer cifras.

## Verificación y evidencia futura
AT-NF-08/09/12, D12, seis E2E mínimos. Las pruebas aún no se han ejecutado.

## Aprobación
Pendiente: estudiante; administrador/docente cuando afecte política o rúbrica. Registrar fecha, responsable, decisión y motivos. Si se reemplaza este ADR, enlazar sucesor y actualizar HLD/LLD/especificaciones, no reescribir silenciosamente el historial.
