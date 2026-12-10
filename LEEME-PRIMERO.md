# LEEME PRIMERO — Cómo comenzar en Windows, Visual Studio Code y Codex

Marco: este ZIP reúne F01 a F09. La documentación inicial está redactada; **no contiene sistema ejecutable**. Hoy puedes preparar tu PC, abrir el proyecto y hacer P00, una auditoría de solo lectura. Para programar T01 necesitas aprobar G-BASE y autorizar esa tarea; para las demás, sus puertas y dependencias. No necesitas adjuntar los documentos uno a uno ni ejecutar todos los prompts juntos. 

## Paso 1. Extraer el proyecto
1. Guarda el ZIP en tu computadora y selecciona clic derecho > Extraer todo. Debe quedar una carpeta `HospedajeVargas` con `README.md`, `AGENTS.md`, `docs/`, `specs/` y `.specify/` (carpeta oculta en algunos exploradores). Ejemplo `D:\Proyectos\HospedajeVargas` o `C:\Proyectos\HospedajeVargas` si no tienes D.
2. Si ya tienes una carpeta del mismo proyecto, conserva una copia; compara antes de fusionar. No sobrescribas cambios propios. Evita dos carpetas HospedajeVargas anidadas. El ZIP no trae .git ni backend/frontend ejecutables; no necesitas crear todos los directorios manualmente.
3. Instala VS Code si no está instalado: https://code.visualstudio.com/download. User setup para Windows, agregar al PATH si disponible. Cierra y reabre terminal tras instalación. Abre Visual Studio Code, Archivo > Abrir carpeta, elige `HospedajeVargas` (no solo `docs`). Acepta confianza solo si reconoces archivos.
4. En Explorer confirma que están AGENTS.md, STATUS.md, README.md, PROMPTS-CODEX.md, docs/01–12, specs/001–007. Lee este archivo y el README. Vista previa Markdown Ctrl+Shift+V. `.puml` y `.bpmn` son editables; instalar extensión/renderizador local PlantUML, Java/Graphviz si lo requiere, y abrir modelos BPMN en modelador compatible (Bizagi) solo si necesario; comprobar visualmente. No enviar diagramas a servidor externo si contienen datos privados. 

## Paso 2. Herramientas (instalar solo faltantes)
Descargas oficiales. Verifica compatibilidad de versiones en P00 antes de instalar. Para documentación solo VS Code/Codex; para T01–02 Git, .NET, Node, Docker. Para T24–28 browsers Playwright y k6; pgAdmin/DBeaver/Postman opcionales. No instalar un SQL Server ni Redis/PostgreSQL nativos adicionales para este stack. Docker puede requerir virtualización y WSL 2 según Windows; verifica requisitos y licenciamiento de Docker Desktop. Si no funciona, solucionar antes de T02, no reinstalar todo. En laptop con recursos limitados trabaja con una instancia local y mide espacio/RAM.

| Herramienta | Fuente oficial | Comprobación segura en PowerShell |
|---|---|---|
| VS Code | https://code.visualstudio.com/download | `code --version` |
| Git | https://git-scm.com/download/win | `git --version` |
| SDK .NET 10 (no solo runtime) | https://dotnet.microsoft.com/download/dotnet/10.0 | `dotnet --list-sdks` y `dotnet --info` |
| Node.js LTS compatible con Vite | https://nodejs.org/en/download | `node --version` y `npm --version` |
| Docker Desktop | https://docs.docker.com/desktop/setup/install/windows-install/ | `docker --version`, `docker compose version`, `docker info` (requiere daemon) |
| Codex | https://developers.openai.com/codex/ide | abrir extensión y comprobar sesión |
| k6 | https://grafana.com/docs/k6/latest/set-up/install-k6/ | `k6 version` (necesario para T28) |
| PlantUML | https://plantuml.com/starting | comprobar `java -version`, `dot -V` si Graphviz requerido; preview local; opcional para editar docs |
| Modelador BPMN | Bizagi Modeler, instalación oficial si lo necesitas | abrir .bpmn, comprobar visualización; no ejecutar proceso |

Si un comando no se reconoce, registra "no disponible". No copies errores con secretos. No ejecutar `dotnet run`, `npm ci`, `docker compose up`, `k6 run` ni migraciones todavía: el ZIP no contiene esos archivos. Node LTS, paquetes y parches se fijarán en T01, PostgreSQL 18 mediante Compose en T02; no uses versiones incompatibles por intuición. No comprar VPS ni dominio ahora; G-DEP es posterior.

## Paso 3. Configurar Codex en VS Code
1. Ctrl+Shift+X abre extensiones. Busca Codex y comprueba publicador OpenAI. Acceso oficial: https://marketplace.visualstudio.com/items?itemName=openai.chatgpt (ver también guía oficial de Codex). Instálala si no existe.
2. Abre el icono Codex; si no aparece, Ctrl+Shift+P y busca `Codex: Open Codex Sidebar`. Inicia sesión con tu cuenta ChatGPT si la opción está disponible y permitida por tu organización. Verifica cuota/plan en la interfaz. No ingreses tokens o contraseñas en los prompts. Si la extensión o modo local no está disponible en tu plataforma, consulta su documentación vigente y registra el impedimento, no concedas acceso total innecesario.
3. Asegúrate de que Codex tenga como workspace la carpeta principal. Usa acceso local al proyecto, no modo remoto que no tenga tus archivos. En esta etapa limita permisos: lectura y comandos de versión; revisa cada solicitud de permiso, no actives acceso irrestricto. Codex consulta AGENTS.md de raíz en su contexto; por ello no hace falta pegar los 140 originales. Inicia sesión nueva si cambia AGENTS.md y pide comprobar instrucciones.
4. Abre `PROMPTS-CODEX.md`, busca `## P00` y copia solo ese prompt al chat. P00 verifica nombres, documentación y versiones, devuelve hallazgos, **no modifica nada**. No uses aún P01 ni un prompt de implementación. Si tu instalación no permite leer archivos/comandos, verifica los comandos manualmente en Terminal > New Terminal (Terminal > Nueva terminal), comparte resultados limpios.

Prompt de arranque (igual finalidad que P00; usar uno, no ambos):

```text
Proyecto Hospedaje Vargas. Lee AGENTS.md, STATUS.md, docs/sdd/01-auditoria-y-decisiones.md y el registro de tareas. Ejecuta P00 de PROMPTS-CODEX.md en modo solo lectura. Comprueba acceso a archivos y herramientas instaladas con comandos de versión. Devuelve máximo 10 hallazgos, bloqueos y requisitos para T01. No edites, instales, migres, publiques ni programes nada.
```

## Paso 4. Aprobar antes de programar
- Abre `docs/sdd/01-auditoria-y-decisiones.md`, revisa H-01–07 y UI-H01–06, DP/ADR/CR. Completa el registro con decisiones reales. Puedes mostrar el diagnóstico P00 a ChatGPT para revisar; no asumas que un modelo decide políticas por ti. Para el caso simulado, confirma con docente el enfoque, SDD y que no hay datos reales. Las políticas de operación pueden aprobarse por adelantado o antes de sus tareas.
- **P01/T01 solo después de G-BASE aprobado, P00 satisfactorio o bloqueos resueltos, y tu autorización explícita.** G-BD y spike antes de T02/migración; G-POL/G-OPS/G-API/G-UI antes de tareas afectadas. G-DEP queda pendiente hasta contar con infraestructura. El hecho de que descargaste el ZIP no es permiso para programar.
- T01 creará `.gitignore` (antes de archivos sensibles), estructura y proyectos. Si Git está disponible, antes de editar verifica `git status` (si no hay repo, Codex propondrá `git init` en T01) y checkpoint local revisado; no publicar remoto sin permiso. No agregues contraseñas o .env a Git. `AGENTS.md` y `STATUS.md` guían todo.

## Paso 5. Usar prompts sin gastar cuota innecesaria
1. Elige el prompt Pxx de la tarea autorizada (ver ROADMAP y dependencias del registro maestro), no todo el archivo. Si la tarea es grande, pide subplan y aprueba una parte. Codex consulta solo spec/plan/tasks del módulo, IDs relevantes y contratos.
2. Revisa plan y diff antes de aceptar. Ejecuta pruebas relacionadas y guarda resultados reales. Si Codex pregunta por permisos de red o instalación, aprueba solo los necesarios para esa tarea; nunca des acceso a todo el disco o credenciales. Si falla una prueba, P-ERROR analiza, P-FIX solo tras autorización; no pidas regenerar proyecto completo.
3. Después de la tarea, exige resumen de archivos, pruebas, evidencia, bloqueos y STATUS.md; revisa diff, checkpoint local y pasa a siguiente si corresponde. No correr todos los módulos simultáneamente. Usa P-RESUME si cierra VS Code o se agota cuota. No existe garantía de que una cuota concreta alcance para 5 días.
4. T24 en adelante pruebas/escala/CI/CD; desplegar solo con G-DEP, ambiente autorizado y secretos protegidos. No falsifiques DNS/CDN ni resultados para la rúbrica. 

### Errores frecuentes
- Codex no encuentra `docs`: abriste ZIP o subcarpeta incorrecta; abre raíz `HospedajeVargas`.
- No aparecen `.specify` o archivos: mostrar archivos ocultos; extraer ZIP completo.
- No se reconoce `dotnet`: falta SDK o reiniciar terminal; verificar 10.x.
- Docker no inicia: revisar virtualización/WSL 2 y daemon, espacio; no borrar volúmenes existentes.
- PlantUML no renderiza: comprobar Java, extensión y motor local; no decir que el diagrama ya fue validado.
- Codex quiere crear todos los proyectos de negocio a la vez o modificar RF: detener; regresar a AGENTS.md, pedir solo Txx aprobada.

Fuentes de guía consultadas 10/12/2026: [VS Code Windows](https://code.visualstudio.com/docs/setup/windows), [Codex IDE](https://developers.openai.com/codex/ide), [AGENTS.md](https://developers.openai.com/codex/guides/agents-md), [Spec Kit](https://github.github.io/spec-kit/quickstart). Las etiquetas de interfaz pueden cambiar; seguir la guía oficial si difiere. Los artefactos SDD son documentos manuales, no comandos slash instalados.
