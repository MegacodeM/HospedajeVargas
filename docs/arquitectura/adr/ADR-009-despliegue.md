# ADR-009 — VPS, Docker Compose, Nginx y Cloudflare

**Estado:** Propuesto para aprobación · 10/12/2026  
**Proyecto:** HV-2026 · **Trazabilidad:** RNF-02/06/07/08/13/14; DP-08/10; H-05  
**Fuente de contexto:** [HLD](../../07-arquitectura-HLD.md) y [pendientes](../01-trazabilidad-y-pendientes.md).

## Contexto
Se requiere DNS, CDN y escalabilidad sin infraestructura compleja.

## Alternativas
Kubernetes y multi-VPS: fuera de alcance; VPS único con Compose: elegido; hosting estático solo: insuficiente.

## Decisión propuesta
Nginx TLS origen y build SPA, dos APIs idénticas, DB/Redis privados, media compartida persistente y claves separadas, migrador único. Cloudflare proxy Full (strict) y CDN de estáticos. Nginx OSS failover pasivo; no reintentar escrituras no idempotentes.

## Consecuencias y riesgos
Punto único de fallo, recursos compartidos; infraestructura, dominio y acceso pendientes. Verificar resolución de upstreams tras recrear.

## Verificación y evidencia futura
AT-NF-06/08/13/14, AT-X12, D04; T09–12. Las pruebas aún no se han ejecutado.

## Aprobación
Pendiente: estudiante; administrador/docente cuando afecte política o rúbrica. Registrar fecha, responsable, decisión y motivos. Si se reemplaza este ADR, enlazar sucesor y actualizar HLD/LLD/especificaciones, no reescribir silenciosamente el historial.
