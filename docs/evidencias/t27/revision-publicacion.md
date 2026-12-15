# Revisión local previa a publicación

15/12/2026, hora de Lima. Base Git `776dc4451ff878c41b40c989f2ac8490fbd6a8ff`. El remoto configurado es el repositorio privado indicado por el titular. Una consulta `git ls-remote origin` autenticada terminó con salida 0 y sin referencias anunciadas. Git acepta la carpeta como segura, por lo que no se añadió otra excepción.

## Gitleaks

Se utilizó `ghcr.io/gitleaks/gitleaks:v8.28.0`, digest `sha256:cdbb7c955abce02001a9f6c9f602fb195b7fadc1e812065883f695d1eeaba854`, en contenedores sin red y con fuentes montadas de solo lectura. Ambas ejecuciones usaron redacción completa e ignoraron anotaciones de exclusión en el código.

| Alcance | Resultado |
|---|---|
| Historial de las referencias locales, 36 commits | 0 hallazgos, salida 0. |
| Copia aislada del árbol candidato, 1.136 archivos y 178.992.136 bytes | 0 hallazgos, salida 0. Un archivo versionado figuraba como eliminado en el árbol y no se copió. No se hallaron enlaces simbólicos. |

Se conserva cada informe JSON redactado bajo el directorio local ignorado `.t26-local/gitleaks-reports`. Ambos contienen una lista vacía y su SHA-256 es `37517E5F3DC66819F61F5A7BB8ACE1921282415F10551D2DEFA5C3EB0985B570`. La ejecución previa del historial con la configuración predeterminada también registró 36 commits y ningún hallazgo.

Una búsqueda adicional de correos en los textos de los 36 árboles del historial encontró únicamente dominios sintéticos entre las coincidencias analizadas. Los 36 commits contienen autor y correo de GitHub noreply en sus metadatos; se conservará esa atribución si se publica el historial. El escáner de secretos no certifica datos personales visibles en imágenes ni todas las posibles formas de credenciales.

## Selección y límites

La guía privada de Azure contiene datos operativos y permanece local e ignorada. Se creó un [resumen sin datos de acceso](../../../infrastructure/azure/README-publico.md). Una comparación del árbol preparado no halló las direcciones IP de esa guía en archivos de texto incluidos. Los TRX originales con rutas locales permanecen ignorados y se conservan copias sanitizadas con su procedencia y hashes.

La selección propuesta incluye código, configuraciones y scripts del sistema, migraciones, documentación SDD, workflows y evidencias sanitizadas de T24/T27/T29. Se excluyen resultados generados no seleccionados. La eliminación preexistente de una imagen de referencia permanece fuera del índice y la versión histórica se conserva en la propuesta. Una búsqueda de secretos sin hallazgos no confirma ausencia absoluta de datos personales.

Se preparó una selección explícita en el índice y Gitleaks sobre el diff preparado terminó sin hallazgos. Se incorporaron las capturas de pruebas sintéticas enlazadas y se verificaron 734 enlaces locales Markdown con cero destinos ausentes en el árbol preparado. El archivo XML de cobertura incorporado conserva la evidencia original y ocupa aproximadamente 15 MB. Tres registros originales de prueba contienen espacios finales o líneas vacías y `git diff --cached --check` los señala; no se alteraron sus resultados.

La selección final comprende 138 rutas cambiadas, con 54 archivos de texto y 84 binarios. En los textos preparados no se detectaron los identificadores locales de usuario o equipo examinados. Los 181 archivos no seleccionados y la eliminación preexistente permanecen en el árbol de trabajo.

El OCR local examinó 270 de 282 imágenes candidatas. Señaló 17 para revisión de texto, incluidas cuatro maquetas ya versionadas con nombres y correos de apariencia real. El titular confirmó que los datos de esas maquetas son ficticios y autorizó compartirlos. Las capturas de pruebas usan cuentas sintéticas. Once imágenes WebP no pudieron procesarse con ese OCR y una imagen versionada está eliminada localmente. Las once WebP y la versión histórica de la imagen eliminada se inspeccionaron visualmente. Los 66 objetos de imagen históricos distintos también existen en HEAD. El OCR no acredita ausencia absoluta de datos personales.

Cinco evidencias adicionales se sanitizaron. En tres registros de texto se sustituyeron identificadores de usuario y equipo; en dos TRX se retiraron metadatos de equipo, rutas y salida incidental. Sus originales se mantienen intactos en el árbol local; el índice contiene las copias sanitizadas bajo las rutas enlazadas por la documentación. Por ello Git muestra diferencias entre el índice y esas cinco rutas locales. Esas diferencias son intencionales y se deben conservar al revisar el commit.

T24 y T27 siguen PARCIALES. El workflow de CD falla deliberadamente y la protección real de GitHub, CI remoto, E2E en CI y el clon limpio siguen pendientes. No se ha creado commit ni se ha publicado.
