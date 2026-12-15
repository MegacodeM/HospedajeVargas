# Guía de revisión manual — demostración académica local

Esta instalación contiene datos sintéticos y pagos exclusivamente simulados. Las comprobaciones siguientes están **pendientes de revisión humana**; los resultados automatizados del arranque no sustituyen tu evaluación. Las operaciones modifican la base persistente de demostración y quedan registradas. Las reservas pendientes vencen a los 15 minutos y no se reactivan.

## Acceso y credenciales

1. Abre **https://127.0.0.1:60421/** en tu navegador. El certificado es autofirmado para este equipo: si aparece el aviso, comprueba que la dirección sea exactamente `127.0.0.1:60421` y usa la opción avanzada del navegador para continuar a esta demostración local. El certificado no se instaló en el almacén de confianza de Windows.
2. En PowerShell, desde la raíz del proyecto, ejecuta:

   ```powershell
   pwsh -NoProfile -File .\scripts\t24b-demo.ps1 credenciales
   ```

   El comando muestra las cuatro cuentas y la contraseña del usuario PostgreSQL de solo lectura. La configuración está cifrada con DPAPI para el usuario de Windows que la creó, en una carpeta local ignorada por Git; no copies las contraseñas a documentos ni las uses fuera de esta demostración.
3. Portal: `https://127.0.0.1:60421/`. Salud del backend: `https://127.0.0.1:60420/health/ready`. Para evitar confundir sesiones, cierra sesión antes de cambiar de rol o usa una ventana privada por cuenta.

## Portal público y cliente

| Paso | Acción | Resultado esperado | Resultado observado | Estado |
|---|---|---|---|---|
| 1 | Sin sesión, revisa inicio, servicios y contacto. | Información identificada como demostración académica. RF-036/038. | | PENDIENTE |
| 2 | Abre Habitaciones y el detalle de una habitación. | Datos, precio referencial e imagen; no se promete disponibilidad sin fechas. RF-009/010. | | PENDIENTE |
| 3 | Registra un nuevo cliente sintético o inicia sesión con CUSTOMER. | Registro y acceso; el cliente permanece en el portal. RF-001–003; E2E-01. | | PENDIENTE |
| 4 | Busca fechas futuras, selecciona una habitación y revisa la cotización y condiciones. | Desglose en PEN y aceptación antes de reservar. RF-016/017/027; E2E-02. | | PENDIENTE |
| 5 | Crea la reserva y elige pago simulado. | Estado confirmado y constancia interna identificada como demostración; sin datos bancarios reales. RF-019/028/029. | | PENDIENTE |
| 6 | Revisa Mis reservas y notificaciones; cancela una reserva futura propia. | Estado cancelado, reversión simulada si se pagó y fechas liberadas. RF-021/022/031; E2E-03. | | PENDIENTE |

## Administración

| Paso | Acción | Resultado esperado | Resultado observado | Estado |
|---|---|---|---|---|
| 7 | Entra con ADMIN y revisa tablero, usuarios, tipos y habitaciones. | Datos sintéticos, estados independientes y controles correspondientes al rol. RF-004/007/008/011. | | PENDIENTE |
| 8 | Revisa tarifas base y festivas, contenido web, servicios y contacto. | Cinco tipos con tarifas; cambios válidos se reflejan en el sistema. RF-025/026/037/038; E2E-05. | | PENDIENTE |
| 9 | Abre Reportes y Auditoría. | Los importes proceden de pagos y reversiones simulados existentes. Ocupación solo admite noches cerradas: usa `hasta` igual o anterior a hoy. RF-032–035. | | PENDIENTE |
| 10 | Abre Mantenimiento y la incidencia crítica sintética. | Bloqueo e incidencia visibles; resolución solo tras verificar físicamente según el flujo simulado. RF-014/015. | | PENDIENTE |

## Recepción y limpieza

| Paso | Acción | Resultado esperado | Resultado observado | Estado |
|---|---|---|---|---|
| 11 | Entra con RECEPTIONIST y revisa tablero y reservas. | Se muestran estados, una estancia activa y la reserva cancelada. RF-011/018/021. | | PENDIENTE |
| 12 | Crea una reserva presencial o telefónica futura, cotiza y registra pago simulado. | Se conserva el importe aceptado y se muestra la constancia. RF-018/019/027–029. | | PENDIENTE |
| 13 | Con una reserva de llegada hoy, realiza ingreso y salida dentro de la política. | Ingreso solo desde las 14:00 de Lima y habitación preparada; salida genera una tarea. RF-023/024; E2E-04. | | PENDIENTE |
| 14 | Abre Limpieza y asigna una tarea pendiente a la cuenta HOUSEKEEPING activa. | Se guarda la asignación; no se reasigna una tarea iniciada. RF-012. | | PENDIENTE |
| 15 | Entra con HOUSEKEEPING y abre Mis tareas. | Solo aparecen tareas asignadas; hay una tarea sintética ya asignada. RF-013. | | PENDIENTE |
| 16 | Inicia y finaliza una tarea propia; registra una incidencia cuando corresponda y revisa avisos. | Se registran transiciones y notificaciones; una incidencia crítica conserva su bloqueo hasta resolución autorizada. RF-013/014/031; E2E-04. | | PENDIENTE |

## PostgreSQL y pgAdmin 4

1. Abre pgAdmin 4 desde el menú Inicio; se encontró instalado en `C:\Program Files\PostgreSQL\17\pgAdmin 4\runtime\pgAdmin4.exe`. Crea una conexión con **Host** `127.0.0.1`, **Port** `60418`, **Maintenance database** `hv_academic_local` y **Username** `hv_demo_viewer`. Obtén su contraseña con el comando de credenciales anterior. Es un usuario de **solo lectura**.
2. Explora los esquemas `identity`, `rooms`, `reservations`, `billing`, `notifications`, `reporting` y `website`. La base tiene 64 tablas, 64 claves primarias, 60 claves foráneas y 120 índices; los números pueden cambiar solo si se modifica la estructura en una tarea autorizada.
3. En el Query Tool ejecuta consultas de lectura como estas:

   ```sql
   SELECT number, active, published, occupancy, cleaning FROM rooms.rooms ORDER BY number;
   SELECT code, status, period, total, currency FROM reservations.reservations ORDER BY created_at DESC;
   SELECT status, amount, currency, recorded_at FROM billing.payment_attempts ORDER BY recorded_at DESC;
   SELECT reason_code, amount, recorded_at FROM billing.payment_reversals ORDER BY recorded_at DESC;
   SELECT status, assigned_to, created_at FROM rooms.cleaning_tasks ORDER BY created_at DESC;
   ```

4. Tras una operación en la interfaz, actualiza la consulta correspondiente y registra lo observado. Evita mostrar correos o datos personales fuera de la demostración.

## Accesibilidad y revisión visual humana

| Paso | Acción | Resultado esperado | Resultado observado | Estado |
|---|---|---|---|---|
| 17 | En portal y cada rol, usa Tab/Shift+Tab y Enter. | Orden lógico, foco visible y acciones utilizables sin ratón. | | PENDIENTE |
| 18 | En móvil abre el menú, navega y pulsa Escape. | Menú cierra y foco vuelve al botón; el contenido sigue disponible. | | PENDIENTE |
| 19 | Revisa formularios incompletos, errores, estados, diálogos de confirmación y detalles desplegables. | Etiquetas y mensajes comprensibles; estados no dependen solo del color. | | PENDIENTE |
| 20 | Revisa 360, 768 y 1440 px, contraste, zoom y tablas. | Sin desplazamiento horizontal global innecesario; tablas anchas con desplazamiento local accesible. | | PENDIENTE |

## Iniciar, comprobar y detener

Desde la raíz del proyecto, en PowerShell:

```powershell
pwsh -NoProfile -File .\scripts\t24b-demo.ps1 estado
pwsh -NoProfile -File .\scripts\t24b-demo.ps1 iniciar
pwsh -NoProfile -File .\scripts\t24b-verificar.ps1
pwsh -NoProfile -File .\scripts\t24b-demo.ps1 detener
```

Usa `iniciar` solo si está detenido; Docker Desktop debe estar funcionando. `detener` conserva el volumen de PostgreSQL, imágenes y configuración. Las credenciales y datos se mantienen al reiniciar. Redis está activo y protegido localmente; la caché versionada de T25 todavía no está implementada.

## Límites actuales

- La base contiene una estancia abierta y otra finalizada hoy, no estancias históricas de días anteriores. Los reportes de noches cerradas pueden mostrar N/D o cero; no se fabricaron datos históricos ni indicadores.
- T24 y T24-A siguen parciales: cobertura específica de dominio, criterios de aceptación y revisión humana pendientes. T25, T26, aceptación académica y RNF operativos no están aprobados por este arranque.
- El rol de aplicación requiere bloqueo de pagos: en esta base local se concedió `UPDATE` únicamente sobre la columna `id` de pagos para `SELECT FOR UPDATE`. Se verificó que el trigger de inmutabilidad sigue rechazando actualizaciones. Es un ajuste local de demostración, no un cambio de migración ni una solución general aprobada.
