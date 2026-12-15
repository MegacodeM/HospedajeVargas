# P24-C2 · Cierre de regresión local

**T24 PARCIAL · 13 de diciembre de 2026.** Los 38 RF y seis recorridos tienen evidencia para su comportamiento local. Bajo el criterio original completo se acreditan **37/38 RF y 5/6 E2E**. RF-037 y E2E-05 comparten la misma comprobación pendiente de invalidación real de Redis en T25. Los bloqueos técnicos locales son la acreditación completa de permisos por mutación (AT-NF-01) y la comprobación del contrato OpenAPI (AT-NF-11). El índice de Git permanece sin cambios. No hay checkpoint P24-C2. Commit de partida `8ccb6d4d8c988b594af6ae93a410e4a9a73b0c66`, con trabajo acumulado en el árbol local.

| Entrega | Evidencia |
|---|---|
| T24 y T24-A | [Primera regresión](../resultados.md), [Gherkin y matriz anterior](../t24-a/matriz-rf.md) |
| T24-B y P24-B1–B4 | [Demo sintética](../t24-b/resultado.md), [comprobaciones por interfaz y guía visual](matriz-rnf.md) |
| P24-C1 | [Flujo aceptado de tres roles](../flujo-limpieza/informe.md). Cuatro Playwright y seis integraciones. El responsable sigue visible al paginar candidatos en EP-69. |
| P24-C2 | [38 AT-RF](matriz-rf.md), [6 E2E y 12 AT-X](matriz-e2e-y-at.md), [7 RNF aplicables y accesibilidad](matriz-rnf.md) |

## Regresión final por caso distinto

| Grupo | Aprobadas / ejecutadas | Evidencia |
|---|---:|---|
| Compilación backend | 1/1, cero errores y advertencias | [Build](build.txt) |
| xUnit unitarias y arquitectura | 64/64 y 10/10 | [Pruebas instrumentadas](backend.txt) |
| Integración | 33/33 tras repetir las tres de medios. AT-X06 se volvió a ejecutar tras añadir cuatro aserciones de rollback. | [Primera ejecución](backend.txt), [medios](media.txt), [rollback](rollback.txt) |
| Typecheck, lint y build | 3/3 | [TypeScript](frontend-typecheck.txt), [ESLint](frontend-lint.txt), [Vite](frontend-build.txt) |
| Playwright público, cliente y desconexión | 13/13 en línea y 1/1 sin backend | [Primera ejecución](t20.txt), [casos afectados y desconexión](t20-repeticion.txt) |
| Playwright administración, accesibilidad, recepción y limpieza | 10/10, 5/5 y 1/1. La revisión ampliada de accesibilidad pasó en el mismo escenario. | [ADMIN](t21.txt), [accesibilidad](accesibilidad-final.txt), [recepción](t22.txt), [limpieza](t23-repeticion.txt) |

**Resultado final** · 107 xUnit y 30 Playwright distintos aprobados, cero fallos abiertos de ejecución. No se suman dos veces los reintentos ni las pruebas aceptadas de C1. En el primer pase hubo tres 503 de integración por el directorio temporal de medios dentro del content root, dos timeouts del navegador durante el arranque y un código de fixture que superaba los 40 caracteres permitidos. Se repitieron las tres pruebas de medios fuera del content root y se corrigió el código sintético respetando la restricción. La repetición del navegador conservó su timeout original.

## Defecto corregido

En una instalación nueva con roles separados, el bloqueo de un pago aprobado durante una cancelación necesitaba permiso PostgreSQL de actualización de columna. La migración incremental PaymentLockPermission concede UPDATE(id) a hv_runtime si existe el rol. El historial conserva su trigger de inmutabilidad. El runner de cliente migra una base efímera con hv_migrator y ejecuta la aplicación con hv_runtime. El recorrido pagó, canceló, comprobó una sola reversión con SQL y volvió a encontrar libres las fechas. Las pruebas de esta etapa no usaron la base persistente de demostración.

## Cobertura de líneas

El [inventario de 51 archivos](cobertura.csv) comprende las reglas y stores de reservas, estancias, cancelación, pagos y cotización, el inventario y las operaciones de limpieza, los coordinadores del host, el worker de expiración y la transacción/reloj compartidos. Se cuenta cada par archivo/línea una vez, con cobertura si al menos una clase instrumentada ejecutó la línea. El script falla si un archivo seleccionado carece de puntos de secuencia. Los SQL de aplicación embebidos participan según los puntos que emite .NET. La ejecución de cada rama SQL se acredita aparte con pruebas de PostgreSQL.

| Grupo | Líneas cubiertas / medibles |
|---|---:|
| Reservations | 236 / 242 |
| Billing | 144 / 156 |
| Rooms (limpieza, inventario y estado operativo) | 364 / 378 |
| Host (orquestación y expiración) | 801 / 870 |
| Reloj y transacción compartidos | 22 / 24 |
| **Dominio crítico seleccionado** | **1.567 / 1.670 = 93,83 %** |

También se midieron completos los archivos compartidos de Identity y Website que resuelven la elegibilidad del trabajador y la política histórica. El [alcance ampliado](cobertura-ampliada.csv) obtuvo **1.833/1.936 = 94,68 %**. Ambos superan el objetivo del 80 %. Se excluyen migraciones y DDL de instalación, marcadores, mapeos EF/outbox, proyecciones exclusivamente de reportes, transporte HTTP, tipos DTO sin reglas, dependencias y código generado. Los porcentajes miden líneas de C# ejecutables.

## Reproducción y control local

Se usaron Windows, .NET 10, dotnet-coverage 17.14.1, PostgreSQL 18.1 y Playwright Chromium con HTTPS de prueba. El reporte combinado incluye la ejecución instrumentada y la repetición de medios. Las pruebas usaron bases efímeras y datos sintéticos. Los comandos equivalentes se ejecutan desde la raíz en PowerShell. TEMP y TMP de las pruebas de medios deben quedar fuera de backend, tal como exige CoverStore.

```powershell
dotnet build backend/HospedajeVargas.sln --no-restore
$out = 'docs/evidencias/t24/p24-c2'
$tool = 'backend/.t24a-tools/dotnet-coverage.exe'
& $tool collect --output "$out/total.cobertura.xml" --output-format cobertura dotnet test backend/HospedajeVargas.sln --no-build --no-restore --logger trx --results-directory $out
# En esta ejecución se repitieron tres pruebas de medios. Si se dispone de ambos reportes:
& $tool merge "$out/total.cobertura.xml" "$out/media.cobertura.xml" --output "$out/consolidada.cobertura.xml" --output-format cobertura
& ./backend/tests/t24c2-coverage.ps1 "$out/consolidada.cobertura.xml" "$out/cobertura.csv"
& ./backend/tests/t24c2-coverage.ps1 "$out/consolidada.cobertura.xml" "$out/cobertura-ampliada.csv" -IncludeCrossModuleDependencies
npm --prefix frontend run typecheck
npm --prefix frontend run lint
npm --prefix frontend run build
```

Playwright se ejecutó mediante frontend/scripts/e2e-t20.ps1 a e2e-t23.ps1. T21 incluyó el tablero móvil y axe para los cinco perfiles. La repetición T20 limitó los casos en línea con E2E_T20_FILTER y ejecutó la desconexión. La repetición final de accesibilidad usó E2E_T21_FILTER=t24-accessibility.spec.ts.

**Control de checkpoint** · La eliminación preexistente de docs/ui-references/alternativa-admin-opaco.png está fuera del índice. La configuración de la demo, certificados, claves, binarios instrumentados y trazas de navegador no se prepararon. AT-X08 sigue en T25, las variantes operativas de dos réplicas en T26 y el cierre integral en T27/T30.
