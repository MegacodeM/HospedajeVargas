# ADR-006 — Identity, sesión revocable y protección de datos

**Estado:** Propuesto para aprobación · 10/12/2026  
**Proyecto:** HV-2026 · **Trazabilidad:** RF-001–006, RF-013, RF-021, RF-028–029, RF-031, RF-035; RN-001/002/011/019/020; RNF-01/02/06; DP-09, H-05  
**Fuente de contexto:** [HLD](../../07-arquitectura-HLD.md) y [pendientes](../01-trazabilidad-y-pendientes.md).

## Contexto
Una SPA mismo origen y dos réplicas; revocación inmediata requerida.

## Alternativas
JWT largo en localStorage: mayor exposición y revocación compleja; cookie sin estado persistente: revocación insuficiente; cookie protegida con sesión DB: elegida.

## Decisión propuesta
ASP.NET Identity, cookie HttpOnly Secure SameSite=Lax, CSRF, sesión revocable en PostgreSQL y validación por petición, claves Data Protection comunes cifradas. Roles y recursos autorizados en backend. No tarjeta ni secretos.

## Consecuencias y riesgos
Consulta de sesión por petición; DB caída falla cerrado. LLD define ticket, expiración, revocación y concurrencia de cuenta/tarea; protección de clave y restore.

## Verificación y evidencia futura
AT-NF-01/02/06, AT-RF-005; D09; T06. Las pruebas aún no se han ejecutado.

## Aprobación
Pendiente: estudiante; administrador/docente cuando afecte política o rúbrica. Registrar fecha, responsable, decisión y motivos. Si se reemplaza este ADR, enlazar sucesor y actualizar HLD/LLD/especificaciones, no reescribir silenciosamente el historial.
