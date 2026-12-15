# T27 · Preparación local de CI y publicación

**PARCIAL.** Base `776dc4451ff878c41b40c989f2ac8490fbd6a8ff`, árbol de trabajo con cambios sin confirmar. T24 sigue PARCIAL y su prueba de autorización por Nginx con dos réplicas permanece pendiente. Este trabajo prepara los controles independientes de T27 sin aprobar sus dependencias ni declarar CI/CD remoto.

## Archivos preparados

- [CI](../../../.github/workflows/ci.yml) declara restore bloqueado, build, unitarias, arquitectura, integración con Testcontainers, typecheck, lint, build frontend, descubrimiento de pruebas Playwright, tres verificaciones estructurales de contratos y búsqueda limitada de patrones de credenciales. Emplea Node 24.15.0 y el SDK indicado por `backend/global.json`. Las pruebas E2E todavía deben integrarse con sus fixtures reales y las nuevas pruebas por Nginx aún no existen. No se ha ejecutado el workflow en GitHub ni validado su comportamiento en Linux.
- [CD](../../../.github/workflows/cd.yml) acepta un SHA explícito, usa el entorno `production` y comprueba mediante la API que exista CI exitosa para ese SHA. Termina con error deliberadamente porque no hay un adaptador de despliegue con backup, migración, smoke y rollback verificados. La protección efectiva del entorno requiere configuración del titular en GitHub. La validación de existencia de una ejecución exitosa debe ampliarse para exigir el resultado vigente y los controles de rama antes de habilitar el despliegue.
- [.gitignore](../../../.gitignore) excluye herramientas de cobertura temporales y cuatro carpetas de build frontend conservadas localmente. No elimina archivos.

## Revisión previa de publicación

Antes del cambio de ignore, Git mostraba 827 rutas versionadas y 601 archivos sin seguimiento. Después, 297 archivos sin seguimiento, entre ellos 210 PNG, 4 JPG, 9 TRX, JSON, XML y texto. Las evidencias binarias, imágenes y metadatos deben revisarse individualmente antes de seleccionarlas. La eliminación local preexistente de `docs/ui-references/alternativa-admin-opaco.png` necesita decisión del titular.

Se inspeccionaron 761 archivos versionados de texto y 83 archivos de texto sin seguimiento con patrones de claves privadas PEM, tokens GitHub, claves AWS y asignaciones de contraseña. Hubo coincidencias de contraseña que requieren revisión contextual. En `docs/evidencias/t24/p24-c2/t20.txt`, dos coincidencias contienen indicadores de fixture o prueba, pero eso no certifica el archivo completo. No se identificaron coincidencias de los otros tres patrones en la salida de la inspección. Un archivo versionado no pudo leerse por estar eliminado. Los binarios, imágenes, historial Git, variaciones de secretos y datos personales requieren revisión adicional. No hay aprobación de publicación.

En los 36 commits alcanzables de la copia local, una búsqueda adicional de los tres patrones de claves privadas PEM, tokens GitHub y claves AWS no devolvió coincidencias. La búsqueda no cubre otras clases de credenciales, objetos binarios ni datos personales y no sustituye una revisión completa del historial. CI incorpora una búsqueda limitada de esos patrones en el árbol versionado del commit.

## Validación local

- `dotnet test tests/UnitTests/Hv.UnitTests.csproj --no-restore -v:q -m:1`: 64/64.
- `dotnet test tests/ArchitectureTests/Hv.ArchitectureTests.csproj --no-restore -v:q -m:1`: 10/10. La ejecución paralela con unitarias produjo advertencias MSB3277 de versiones de OpenAPI durante compilación. Deben investigarse en una compilación secuencial limpia.
- `npm run typecheck`, `npm run lint` y `npm run build`: completados en Windows con dependencias existentes. `npm ci` no se repitió en esta copia.
- `npx --no-install playwright test --list`: descubrió 31 pruebas en 10 archivos. Esta orden solo enumera casos.
- `dotnet restore HospedajeVargas.sln --locked-mode --ignore-failed-sources -v:q`: salida 0 con advertencias NU1900 al no acceder a la información de vulnerabilidades de NuGet. No acredita auditoría de dependencias ni restore desde un clon limpio.
- `dotnet build HospedajeVargas.sln --no-restore --configuration Release -m:1 -v:q`: correcto, 0 errores y 12 advertencias NU1900 por el acceso a datos de vulnerabilidades de NuGet.
- Tras ese build, unitarias y arquitectura con `--no-build --no-restore --configuration Release` pasaron 64/64 y 10/10 respectivamente.
- Integración local en Debug con PostgreSQL y Redis efímeros: 46/46, cero fallos y omisiones. Inició el 15/12/2026 a las 16:18:49 y terminó a las 16:34:24, hora de Lima. Comando desde `backend`:

  ```powershell
  dotnet test tests/IntegrationTests/Hv.IntegrationTests.csproj --no-restore --logger "trx;LogFileName=t27-integration.trx" --results-directory ../docs/evidencias/t27 -m:1 -v:q
  ```

  El TRX original conserva rutas locales y permanece ignorado. SHA-256 del original `10F97AA6517B3B5703E33050139A6A5487BE2CF9DA585BBEFD7ECD3EA387CFBE`. La [copia sanitizada](t27-integration-sanitizado.trx) conserva los 46 resultados y tiempos, sin rutas locales ni salida incidental. SHA-256 `F5CD3FD6D4CCDBB569784F62CAFCC23E49DFAD9F1BFBBD634CCF5EC119065C8B`. La revisión de la copia para publicación sigue pendiente.
- Se verificaron campos mínimos mediante PowerShell y los dos YAML fueron analizados por Docker Compose hasta su validación de esquema ajeno, que los rechazó por propiedades propias de GitHub Actions. No se ejecutó actionlint ni se verificó el esquema de Actions.
- SHA-256 de `ci.yml`: `39D99762820B03F43C44BD23FFCA3C60EB3A841CC94EC4472DD838D1B06692D4`. SHA-256 de `cd.yml`: `C69D1C8742164D0DC7B13F14D536D774086B873D2B31FE3B3666789E0980F496`.

## Crear y conectar el repositorio privado

1. En GitHub, crear un repositorio privado vacío. Conservar propietario y nombre. No inicializarlo con README, licencia ni gitignore.
2. En PowerShell, desde la raíz del proyecto, comprobar `git status --short` y `git remote -v`.
3. Cuando el titular elija el repositorio, agregar su dirección con `git remote add origin https://github.com/PROPIETARIO/REPOSITORIO.git`, sustituyendo ambos componentes por los reales. Comprobar con `git remote -v`.
4. Revisar el diff y seleccionar explícitamente los archivos aprobados con `git add -- ruta`. Revisar `git diff --cached --stat` y `git diff --cached`, incluidos los archivos y binarios no versionados elegidos. Analizar también el historial que se vaya a publicar. Eliminar secretos de la historia mediante un procedimiento autorizado si se encuentran.
5. Configurar protección de rama y entorno `production` con revisores requeridos. Confirmar el commit y autorizar expresamente la publicación antes de enviar la rama. Ejecutar CI en GitHub y conservar el run. La validación de CD no despliega y actualmente falla deliberadamente.

## Pendientes

Revisión semántica de 62 operaciones OpenAPI, pruebas E2E automatizadas en CI, autorización por Nginx en dos réplicas, revisión completa de evidencias y binarios, revisión ampliada de historial, clon limpio, ejecución remota verde y prueba controlada de bloqueo. Las acciones referenciadas con etiquetas `v4` deben revisarse y fijarse a SHA inmutable verificado antes de cerrar T27. T27, CD y criterios 12/14 no están cerrados.
