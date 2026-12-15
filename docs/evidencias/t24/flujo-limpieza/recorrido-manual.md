# Repetir el flujo desde el navegador

Las acciones de guardar, asignar, registrar incidencias o cerrar la estancia modifican datos del entorno que abras. Para repetir el recorrido con datos descartables, usa la suite indicada al final. En la demo local puedes recorrer las pantallas con las cuentas sintéticas habituales.

1. Entra con Recepción. En la demo local, abre [el panel de recepción](https://127.0.0.1:60421/receptionist) con `recepcion@demo.test`. Las credenciales de las cuentas de la demo se consultan localmente con `pwsh -NoProfile -File scripts/t24b-demo.ps1 credenciales`.
2. En **Disponibilidad** elige llegada hoy en Lima, salida mañana y un huésped. Busca, cotiza una habitación disponible, completa los datos sintéticos, acepta las condiciones y crea la reserva. Anota su código y habitación.
3. En el detalle confirma el **pago simulado**. Con la reserva confirmada y dentro del horario de ingreso, indica que verificaste la habitación y pulsa **Registrar check-in**. El reloj especial se usa exclusivamente en la suite aislada.
4. En **Ver tablero operativo → Estancias activas**, abre el código y pulsa **Registrar check-out**. Debe figurar FINALIZADA. Sigue **Consultar tarea de limpieza** o ve a **Dashboard → Asignar limpieza**. Comprueba la habitación, PENDIENTE y «Sin asignar».
5. Selecciona un trabajador activo y confirma. En la demo usa la cuenta correspondiente a `limpieza@demo.test`. En un entorno con dos trabajadores puedes reasignar antes de iniciar. ADMIN usa **Accesos rápidos → Asignar limpieza** y ve la misma tarea. Anota el responsable final.
6. Cierra la sesión de Recepción. Entra con la cuenta de Limpieza asignada. Abre la campana, comprueba «Tarea de limpieza asignada» y márcala como leída. En **Mis tareas** localiza la habitación e inicia la limpieza. Vuelve a consultar la pantalla de Recepción para ver EN_LIMPIEZA.
7. En una tarea abierta puedes registrar una observación mediante **Registrar incidencia**. Para la variante básica termina la limpieza sin abrir una incidencia crítica. Para repetir la variante de bloqueo en un ensayo descartable, deja antes una segunda reserva confirmada de la misma habitación para otra fecha y registra una incidencia crítica en la tarea.
8. Pulsa **Finalizar limpieza** en la tarjeta, o elige **Completada → Guardar** en Registro rápido. En **Ver todas** abre el detalle y comprueba inicio y finalización. Revisa el aviso «Tarea de limpieza finalizada».
9. Entra de nuevo con Recepción y vuelve a abrir el tablero. Debe mostrar LIBRE y LIMPIA. Si abriste la incidencia crítica, debe mostrar también FUERA_DE_SERVICIO. Prueba la disponibilidad por fechas.
10. Con ADMIN, abre **Limpieza** para ver tarea y responsable. En **Reportes → Auditoría** filtra por `CLEANING_ASSIGN`, `CLEANING_START` y `CLEANING_COMPLETE`, y compara el recurso y el rol. En **Configuración → Incidencias y mantenimiento**, revisa la incidencia. En el ensayo de inspección simulada, usa **Resolver tras inspección** y confirma el motivo. Refresca el tablero y consulta un intervalo libre y el intervalo de la reserva futura.

## Repetición automatizada con aislamiento

Desde la raíz del repositorio, con Docker y los binarios de prueba locales disponibles, ejecuta:

```powershell
pwsh -NoProfile -File frontend/scripts/e2e-t23.ps1 -FlujoLimpieza
```

El comando inicia PostgreSQL en memoria temporal de Docker, aplica las migraciones con `hv_migrator` y ejecuta la API con `hv_runtime`. Playwright maneja las sesiones por HTTPS local. Las capturas y los agregados SQL quedan en esta carpeta. La verificación SQL se realiza sobre la instancia efímera antes de que el runner la retire.
