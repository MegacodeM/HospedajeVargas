# BD-08 — Índice de diagramas PlantUML

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 07** · **Estado:** propuesta documental para aprobación. No hay migraciones ejecutadas, base creada ni resultados de pruebas.

## Diagramas editables
Autónomos, sin include remoto. La vista integrada se simplifica para lectura; los ER por schema incluyen atributos, PK y FK, y los externos se muestran como referencia. Las cardinalidades que requieren existencia obligatoria de hijo al commit (asignación, contacto, tarea al checkout) se explican en BD-01/03 y no se infieren solo de la FK. La exclusión y los índices parciales no se muestran como cardinalidades ordinarias; consultar BD-02/03.

| ID | Archivo | Finalidad |
|---|---|---|
| BD-D01 | [01-er-conceptual.puml](diagramas/01-er-conceptual.puml) | Entidades del negocio y cardinalidades |
| BD-D02 | [02-er-logico-integrado.puml](diagramas/02-er-logico-integrado.puml) | Relaciones integradas y claves |
| BD-D03 | [03-er-identity.puml](diagramas/03-er-identity.puml) | Identity y K |
| BD-D04 | [04-er-rooms.puml](diagramas/04-er-rooms.puml) | Rooms y limpieza |
| BD-D05 | [05-er-reservations.puml](diagramas/05-er-reservations.puml) | Reservations y estancia |
| BD-D06 | [06-er-billing.puml](diagramas/06-er-billing.puml) | Billing y versiones |
| BD-D07 | [07-er-notifications.puml](diagramas/07-er-notifications.puml) | Notifications y dedupe |
| BD-D08 | [08-er-reporting.puml](diagramas/08-er-reporting.puml) | Reporting y auditoría |
| BD-D09 | [09-er-website.puml](diagramas/09-er-website.puml) | Website y políticas |
| BD-D10 | [10-er-outbox.puml](diagramas/10-er-outbox.puml) | Outbox por productor |
| BD-D11 | [11-er-integridad-reservas.puml](diagramas/11-er-integridad-reservas.puml) | Integridad crítica |

## Visualización posterior
Abrir archivos `.puml` con una extensión PlantUML en VS Code y un renderizador local autorizado; no enviar diagramas privados a servidores públicos sin autorización. Validar sintaxis, cardinalidades, referencias y legibilidad antes de incluir capturas en informe. No se ejecutó el renderizador en esta entrega.
