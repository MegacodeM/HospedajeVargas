# ADR-004 — Transacciones locales coordinadas, locks y reloj

**Estado:** Propuesto para aprobación · 10/12/2026  
**Proyecto:** HV-2026 · **Trazabilidad:** RF-004, RF-007–008, RF-012–028; RN-006–009, RN-012–016; RNF-03/06; H-03/H-04  
**Fuente de contexto:** [HLD](../../07-arquitectura-HLD.md) y [pendientes](../01-trazabilidad-y-pendientes.md).

## Contexto
Pago, check-out y bloqueo requieren invariantes bajo múltiples réplicas.

## Alternativas
Commits independientes: estados parciales; saga distribuida: excesiva; transacción relacional compartida: elegida.

## Decisión propuesta
Host UoW con una conexión y transacción, contextos enlistados; control de fila por habitación vía Rooms, orden de locks común y revalidación. Reloj efectivo UTC posterior al control; expiración persistente, idempotencia por actor/operación/clave y contenido. LLD cierra orden de otros recursos, reintentos, límite de lock y coordinación de cambios de tarifa/capacidad.

## Consecuencias y riesgos
Menos concurrencia por habitación, transacciones cortas; no esperar interacción ni red. Si falla prueba de enlistamiento, evaluar DbContext físico único con límites internos antes de implementar.

## Verificación y evidencia futura
AT-NF-03, AT-X01/03–07/09/10/11, D06/D07; T03–05. Las pruebas aún no se han ejecutado.

## Aprobación
Pendiente: estudiante; administrador/docente cuando afecte política o rúbrica. Registrar fecha, responsable, decisión y motivos. Si se reemplaza este ADR, enlazar sucesor y actualizar HLD/LLD/especificaciones, no reescribir silenciosamente el historial.
