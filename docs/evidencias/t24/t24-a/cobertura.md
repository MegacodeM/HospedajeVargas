# T24-A — Medición reproducible de cobertura

Sesión `dotnet-coverage` 17.14.1, Windows, base Git `8ccb6d4` con los cambios locales de T24/T24-A. Comando desde `backend`:

```powershell
.\.t24a-tools\dotnet-coverage.exe collect --output <ruta-en-D> --output-format cobertura dotnet test .\HospedajeVargas.sln --no-build --no-restore --logger 'console;verbosity=minimal'
```

Ejecución: 63/63 unitarias, 10/10 arquitectura, 33/33 integración; salida [total.cobertura.xml](cobertura-medida/total.cobertura.xml). No se usaron resultados de la corrida anterior 32/33. Se ejecutaron PostgreSQL 18.1 y Redis efímeros. `dotnet-coverage collect` informa que recopila el proceso y sus subprocesos; la salida incluye 435/455 puntos en `HospedajeVargas.Api/Program.cs`, que estas pruebas arrancan mediante `Process.Start`, confirmando que al menos ese host secundario quedó instrumentado. Esto no acredita por sí solo todas las rutas posibles ni los procesos de Playwright.

Para reproducir, instalar la versión fijada `dotnet tool install dotnet-coverage --tool-path backend/.t24a-tools --version 17.14.1`, compilar y ejecutar `pwsh -NoProfile -File backend/tests/t24a-coverage.ps1` desde la raíz. El script utiliza un directorio temporal propio y genera una carpeta nueva; verifica que C: tenga al menos 1 GiB antes de empezar. El informe bruto puede incluir código generado y ensamblados de prueba; no se ha alterado.

## Medidas informadas por el colector

| Ensamblado completo | Líneas | Ramas |
|---|---:|---:|
| Identity | 96,03 % | 80,20 % |
| Rooms | 91,48 % | 67,81 % |
| Reservations | 85,99 % | 66,29 % |
| Billing | 85,47 % | 70,69 % |
| Api (host completo) | 93,51 % | 74,74 % |

Los porcentajes de ramas son informativos: RNF-12 define el umbral de 80 % para líneas, no para ramas. Los porcentajes anteriores son del ensamblado completo, no una medida exclusiva de lógica de dominio ni de RF acreditados.

## Líneas de código fuente de implementación

Se agruparon líneas por archivo y número, marcando cubierta si alguna entrada del informe para esa línea tiene hits; se excluyeron únicamente archivos bajo `obj`, identificados como generados. Son valores por archivo fuente, por lo que su denominador y resultado no son los porcentajes de ensamblado calculados por el colector. No se mezclaron informes ni se filtraron archivos para alcanzar una meta.

| Módulo completo | Líneas fuente | Solo carpeta Domain |
|---|---:|---:|
| Identity | 1654/1686 (98,10 %) | 15/26 (57,69 %) |
| Rooms | 765/806 (94,91 %) | 56/57 (98,25 %) |
| Reservations | 456/469 (97,23 %) | 7/7 (100 %) |
| Billing | 306/334 (91,62 %) | Sin líneas instrumentables |

La especificación exige >=80 % de líneas de lógica de dominio de Reservations, Billing y limpieza. Las reglas no coinciden de forma exhaustiva con carpetas `Domain`: Billing las tiene en Application/Infrastructure y host; limpieza se distribuye entre Rooms y coordinadores del host. Por ello, ni el porcentaje por ensamblado ni el de la carpeta aislada demuestra aún el umbral del dominio crítico. Falta acordar y documentar un inventario completo de unidades de lógica crítica por responsabilidad, con ramas y archivos compartidos, y calcular su cobertura sin excluir lógica pertinente. La prueba adicional del cálculo nocturno fue agregada después de iniciar esta sesión: pasó en una corrida separada de 64/64 unitarias y no se atribuye a esta cobertura.
