# Hospedaje Vargas — Paquete de inicio (fases 01 a 03)

Curso: Arquitectura de Software. Estado: documentación propuesta para aprobación; todavía no hay código ni pruebas ejecutadas.

## 1. Instala y abre las herramientas

1. Si aún no tienes Visual Studio Code, instálalo desde https://code.visualstudio.com/download. En Windows puedes marcar la opción de agregarlo al PATH. Si ya está instalado, omite este paso.
2. Extrae el ZIP con clic derecho > Extraer todo. El ZIP contiene una carpeta `HospedajeVargas`. Muévela, por ejemplo, a `D:\Proyectos\HospedajeVargas` o `C:\Proyectos\HospedajeVargas` si no tienes disco D. Si ya creaste esa carpeta, copia los contenidos a la existente sin sobrescribir cambios propios sin revisarlos. Evita crear `HospedajeVargas/HospedajeVargas`.
3. Abre Visual Studio Code. Archivo > Abrir carpeta (File > Open Folder). Selecciona la carpeta principal `HospedajeVargas`, no el ZIP ni solo `docs`. Confía en la carpeta únicamente si reconoces su contenido.
4. Presiona `Ctrl+Shift+X` para abrir Extensiones. Busca Codex y verifica que el publicador sea OpenAI. Enlace oficial de la extensión: https://marketplace.visualstudio.com/items?itemName=openai.chatgpt. Instálala si aún no la tienes.
5. Abre el panel de Codex e inicia sesión con tu cuenta. Si no ves el panel, busca Codex en la paleta de comandos (`Ctrl+Shift+P`). La interfaz puede variar según la versión.
6. Abre `PROMPTS-CODEX.md` y copia únicamente el texto del prompt que corresponda a cada revisión. No debes adjuntar los seis documentos uno por uno: Codex puede consultar los archivos del workspace si tiene acceso local a ellos. No concedas permisos innecesarios ni ejecutes cambios no solicitados.

## 2. Estructura esperada

```text
HospedajeVargas/
├── LEEME-PRIMERO.md
├── PROMPTS-CODEX.md
└── docs/
    ├── 01-analisis-del-problema.md
    ├── 02-alcance-y-objetivos.md
    ├── 03-actores-y-flujos.md
    ├── 04-requerimientos-funcionales.md
    ├── 05-requerimientos-no-funcionales.md
    └── 06-reglas-de-negocio.md
```

Los seis documentos de `docs` se conservaron exactamente como se entregaron en las fases anteriores. Los dos documentos de la raíz son guías nuevas. No hay backend, frontend, migraciones, AGENTS.md ni infraestructura implementados aún. Las referencias visuales se organizarán en la fase de UX/UI.

## 3. Qué contiene cada fase

| Fase | Documento | Contenido | Estado |
|---|---|---|---|
| 01 | `docs/01-analisis-del-problema.md` | Realidad problemática, fuentes, causas, efectos, objetivos, árboles, entrevista y rúbrica | Redactado, pendiente de validación |
| 02 | `docs/02-alcance-y-objetivos.md` | Alcance funcional, técnico y organizacional, MVP, restricciones y decisiones DP | Redactado, pendiente de aprobación |
| 03A | `docs/03-actores-y-flujos.md` | Cinco actores, cuatro roles, permisos y flujos | Redactado |
| 03B | `docs/04-requerimientos-funcionales.md` | 40 RF, 52 escenarios Gherkin, trazabilidad | Redactado |
| 03C | `docs/05-requerimientos-no-funcionales.md` | 15 RNF medibles, métricas y evidencias previstas | Redactado |
| 03D | `docs/06-reglas-de-negocio.md` | 20 RN y 10 decisiones DP propuestas | Redactado |

## 4. Cómo usar Codex sin gastar cuota innecesariamente

**Ruta recomendada:** ejecutar el prompt 00 y después el prompt 04 de auditoría conjunta. No ejecutar también los prompts 01, 02 y 03 salvo que necesites profundizar en hallazgos específicos.

**Ruta detallada:** ejecutar los prompts 00, 01, 02 y 03 uno por uno, en ese orden. Enviar el resultado de cada revisión a ChatGPT antes de aprobar cambios. No es necesario ejecutar el 04 si las revisiones por fase ya son suficientes.

El objetivo actual es verificar documentación, no programar. No aceptes acciones de edición, instalaciones, generación de repositorios, migraciones o despliegue como parte de estas revisiones. No pegues los seis archivos completos al chat; referencia sus rutas. No pidas a Codex reproducir los documentos completos en su respuesta. Usa el entorno local de VS Code con acceso al workspace, no una tarea remota sin los archivos.

## 5. Condiciones pendientes de revisión humana

- [ ] Confirmar con el docente si Hospedaje Vargas será un caso académico simulado o real; si es real, validar procesos y datos internos autorizados.
- [ ] Cotejar el reporte regional de turismo de 2025 con su PDF oficial; la Fase 01 documenta el acceso a una copia secundaria.
- [ ] Revisar DP-01 a DP-10 y aprobar explícitamente las políticas propuestas de la Fase 03 antes de implementarlas.
- [ ] Confirmar que SDD significa Spec-Driven Development para el docente.
- [ ] Confirmar infraestructura (VPS, dominio/subdominio, permisos, presupuesto), cuota y disponibilidad de herramientas.
- [ ] Revisar los hallazgos de Codex y resolver los bloqueos antes de avanzar al diseño correspondiente.

Las metas de 100 VU, p95 menor a 2 s, menos de 1 % de errores, cero reservas superpuestas y dos réplicas son objetivos de verificación, no mediciones obtenidas. No se han verificado los 16 criterios del docente en software ejecutable. El plazo de cinco días es exigente y no garantiza una nota.

## 6. Siguiente paso

Cuando los seis documentos estén en VS Code y hayas ejecutado la revisión que prefieras, envía a ChatGPT una captura del explorador de VS Code y el diagnóstico de Codex (sin credenciales). Así revisaremos los hallazgos y comenzaremos la Fase 04: análisis y modelado. Todavía no solicites a Codex que genere el backend o frontend. Primero completaremos modelado, HLD, LLD, PostgreSQL, UX/UI y SDD. El archivo AGENTS.md definitivo se preparará al organizar las especificaciones de implementación.

Puedes consultar el Markdown con la vista previa de VS Code (`Ctrl+Shift+V`). La verificación automática de Codex es opcional y no sustituye la aprobación humana ni la comprobación de fuentes externas.
