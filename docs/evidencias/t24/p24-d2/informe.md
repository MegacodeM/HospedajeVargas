# P24-D2 · Verificaciones parciales

Base a2695abe68d2b17c2b8c69aca48999da56317489. T24 y AT-NF-01 siguen PARCIALES.

El 15/12/2026, antes de las 14:00 en America/Lima, EP-40 seguía sujeto a la restricción horaria. El caso HTTP 200 con cookies reales para ADMIN y RECEPTIONIST permanece pendiente. Se conserva la evidencia P24-D1 de los rechazos y de la regresión con reloj controlado.

Se amplió la prueba HTTPS de Identity con dos procesos del host, keyring compartido y PostgreSQL 18.1 efímero. La misma cookie CUSTOMER accedió a auth/me en la segunda réplica, recibió 403 en la lectura administrativa y 400 al intentar cerrar sesión con CSRF ausente o inválido. La sesión siguió activa en la primera réplica y su cierre allí fue observado como 401 en ambas. Resultado: 1 aprobada, 0 fallidas, 0 omitidas. La compilación terminó con 0 errores y 0 advertencias.

Comandos desde backend:

```powershell
dotnet build tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore -v:q -m:1
dotnet vstest tests/IntegrationTests/bin/Debug/net10.0/Hv.IntegrationTests.dll "--Tests:Hv.IntegrationTests.HttpsCsrfTests.Ep07_and_authentication_endpoints_use_postgres_sessions_csrf_and_audit"
```

Pendiente acreditar el enrutamiento por Nginx y los casos entre réplicas con propietarios distintos y demás roles. Esta prueba usa conexiones directas a los dos hosts.

La evidencia histórica de T24 registra axe sin violaciones para cinco vistas a 360, 768 y 1440 px. La inspección humana de foco, contraste, formularios, navegación y fidelidad sigue pendiente. Los recorridos visuales existentes escriben en rutas de evidencia previas o requieren la demo persistente. La revisión humana no se acredita en esta ejecución.

AT-NF-11 sigue PARCIAL. P24-C4-B acredita 4 de 66 operaciones y documenta la matriz de las 62 restantes, cuyo cotejo semántico fue programado para T27.
