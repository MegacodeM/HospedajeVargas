# T24 · Check-in autorizado de EP-40

**Resultado VERIFICADO en el host local normal.** El 15/12/2026 las tres variantes de la prueba pasaron con reloj real de Lima, después de la apertura a las 14:00. La ruta fue `POST /api/v1/operations/reservations/{id}/check-in` (RF-023, RN-012, AT-NF-01). [TRX de la ejecución](ep40.trx).

| Variante | Rol autenticado | Hora de respuesta en Lima (UTC−05:00) | HTTP observado | SQL después de la respuesta y antes del check-out |
|---:|---|---|---:|---|
| 0 | ADMIN | 16:08:01.027 | 200 | Reserva CHECK_IN, una estancia abierta para esa reserva y ese operador |
| 1 | RECEPTIONIST | 16:08:30.629 | 200 | Reserva CHECK_IN, una estancia abierta para esa reserva y ese operador |
| 2 | RECEPTIONIST | 16:08:58.326 | 200 | Reserva CHECK_IN, una estancia abierta para esa reserva y ese operador |

El fixture creó una habitación y una reserva sintéticas por variante, con fecha de entrada del día y pago académico aprobado. Inició sesión por HTTPS con una cookie por actor, obtuvo CSRF de la sesión y envió una clave de idempotencia UUID. La prueba ejercitó las denegaciones previas de la matriz y después comparó el estado HTTP del operador con el esperado. En las tres ejecuciones entró en la rama positiva, que consultó PostgreSQL antes del check-out. La preparación SQL alternativa del caso anterior a las 14:00 quedó fuera de esta rama. [Prueba](../../../../backend/tests/IntegrationTests/P24D1AuthorizationTests.cs) · [Autenticación y contenedores](../../../../backend/tests/IntegrationTests/P24C5IdentitySecurityTests.cs).

## Reproducción y procedencia

- Base Git: `776dc4451ff878c41b40c989f2ac8490fbd6a8ff`. Árbol local con cambios previos e instrumentación de prueba sin commit. SHA-256 del archivo de prueba ejecutado: `C6A6DFD2D173ADC7AB3778FA6B236738EAE5363722F015376EF183234B4365A4`.
- Windows, .NET 10, motor Docker Linux 29.5.3. PostgreSQL 18.1 y Redis 8.2.3 efímeros, por Testcontainers. Host académico local por HTTPS y rol de aplicación `hv_runtime`.
- Ventana del TRX: 15/12/2026 de 16:07:20 a 16:09:05 en America/Lima. Tres aprobadas, cero fallidas y cero omitidas. La duración de pruebas comunicada por VSTest fue 1 min 41 s.
- Comando de ejecución desde `backend`, con el motor Docker operativo y dependencias ya restauradas:

  ```powershell
  dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore --filter "FullyQualifiedName~P24D1_authorization_and_resource_scope" --logger trx --results-directory "$env:TEMP\HV-T24-EP40-20261215" -m:1 -v:q
  ```

- El original se generó en el directorio temporal del comando. SHA-256: `FB725A231C4FCEC3687826B2EFF9ADA956781B42627323DA9C617C4725F3172F`. La copia compartida conserva resultados, tiempos y las seis líneas de evidencia de EP-40. Se retiraron los metadatos identificativos del equipo/usuario, rutas locales y salida incidental del runner. SHA-256 de la copia: `9F79071D8063F583D8BE4F2D94443F9CEEC519B29E19B08B08B04653C6824951`.

## Actividades abiertas

1. **AT-NF-01.** Completar los casos de propietario, asignación y rol a través de Nginx en dos réplicas. Acreditar qué réplica atendió cada solicitud, el HTTP previsto por contrato y la ausencia de efectos indebidos en PostgreSQL. Reutilizar los casos de sesión y revocación ya demostrados. [Alcance previo](../p24-d2/informe.md).
2. **UX.** El estudiante debe registrar su revisión de foco, teclado, contraste, formularios, zoom y navegación de los paneles. [Guía manual](../guia-revision-manual.md).
3. **AT-NF-11.** Quedan 62 de 66 cotejos semánticos asignados a T27. Mantener esa dependencia visible en la aceptación integral. [Matriz OpenAPI](../p24-c4-b/matriz.md). La verificación focalizada de EP-40 mantiene T24 PARCIAL.
