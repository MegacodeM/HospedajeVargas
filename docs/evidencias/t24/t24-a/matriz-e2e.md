# T24-A — Matriz de los seis E2E originales

La referencia es `docs/11-plan-de-pruebas.md` §4. Los resultados son de T24, con backend real, HTTPS, datos sintéticos y PostgreSQL efímero; T22/T23 usan reloj de estancia de fixture. Cada fila permanece parcial hasta comprobar todos sus criterios.

| ID | Criterios originales | Evidencia ejecutada en T24 | Resultado | Pendiente |
|---|---|---|---|---|
| E2E-01 | Portal; registro/login/logout; login de personal; retorno y selección; revocación | `public.spec.ts`, `customer.spec.ts`, `admin.spec.ts`, `t22.spec.ts`, `t23.spec.ts` | PARCIAL | Consolidar revocación y selección en el recorrido completo. |
| E2E-02 | Búsqueda [10,12), selección, aceptación, PENDIENTE→CONFIRMADA, código único, importe API, recarga y reintento sin duplicar | `customer.spec.ts`: reserva, pago y reintentos | PARCIAL | Contrastar explícitamente todas las aserciones originales de importe, código y duplicados. |
| E2E-03 | Cancelación antes de política, fechas libres, reversión única si pagada, dueño ajeno denegado | `customer.spec.ts`: cancelación pagada a 30 días, estado CANCELADA, SQL cuenta 1 reversión, búsqueda de mismas fechas y prueba independiente de acceso ajeno denegado; suite 13/13 | VERIFICADO LOCAL | Validación académica pendiente. |
| E2E-04 | Recepción: ingreso/salida y asignación; limpieza inicia/finaliza e incidencia; impedir ingreso sucia/ocupada; una tarea; permisos y estados independientes | [Flujo con tres roles](../flujo-limpieza/informe.md), [regresión de respuesta perdida](../flujo-limpieza/regresion-t23.txt) y [pruebas de integridad](../flujo-limpieza/integracion.trx) | Flujo de limpieza VERIFICADO LOCAL. E2E-04 PARCIAL | Queda acreditar en navegador los intentos de ingreso en habitación sucia y ocupada en el recorrido original completo. |
| E2E-05 | ADMIN cambia título/portada y servicio; visita ve versión nueva tras invalidación; archivo válido en ambas réplicas y conservación ante fallo | `admin.spec.ts`; `WebsiteContentTests` | PARCIAL | Invalidación Redis T25 y variantes de dos réplicas T26. |
| E2E-06 | URLs/API por otro rol, propietario o asignado; logout cruzado; 401/403/404 sin datos privados ni mutación y error claro | `admin.spec.ts`, `customer.spec.ts`, `t23.spec.ts`, pruebas HTTPS | PARCIAL | Matriz completa por recurso y logout entre réplicas T26. |
