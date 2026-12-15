# Fase 09 — Auditoría, decisiones y puertas de autorización

**HV-2026 · 10/12/2026 · propuesta para revisión humana.** Este documento registra recomendaciones, no aprobaciones. Los documentos originales de F01–08 se preservan. La autoridad normativa sigue siendo RF/RNF/RN de F03 y alcance F02; ADR, LLD, BD, UI y SDD son diseños propuestos que deben concordar. Un cambio de regla requiere actualizar las referencias afectadas (RF/RN, AT, CU/HU, EP, BD, UI, ADR, spec/plan/tasks) y registrar decisión, fecha, responsable y motivo. No hacer prevalecer un documento posterior solo por su fecha. No inferir consentimiento por recibir el ZIP.

## 1. Revisión de consistencia y hallazgos priorizados

Se cotejaron los paquetes exactos F01–03 y F04–08; los archivos de fuentes, modelos, contratos, decisiones y matrices se conservaron. Se verificaron inventario, cobertura de IDs y dependencias de tareas; no se certifica la veracidad de los datos de campo, corrección semántica exhaustiva, compatibilidad de paquetes ni funcionamiento. Los 16 criterios se verificaron con la rúbrica original incluida como [imagen](rubrica-docente.png); no tiene pesos definidos. Ningún hallazgo se marca resuelto por redactar una propuesta.

| ID | Gravedad | Origen y problema | Propuesta y condición de cierre | Bloquea |
|---|---|---|---|---|
| H-01 | Alta | RF-008, RN-014/016 permiten alta PENDIENTE; la tarea se origina por estancia al check-out | Recomendar LIMPIA inicial tras inspección física ADMIN. Si se mantiene PENDIENTE, diseñar tarea inicial de inventario sin estancia, regla de unicidad propia, actualizar BD y RF/AT. Elegir y firmar; nunca fabricar estancia. | T06/T13/T14 |
| H-02 | Alta | RN-016 ofrece futura habitación sucia; llegada hoy depende de horario de preparación no definido | Recomendar, para MVP, llegada hoy solo si libre/limpia/operativa ahora; futuras sucias elegibles si no hay bloqueos. Cambia alcance de oferta mismo día, por lo que ajustar RN-016, RF-016/023, AT y UI tras aprobación. No inventar duración de limpieza. | T10/T13 |
| H-03 | Alta | Carreras pago/expiración y espera atravesando vencimiento | Mantener LLD: lock ordenado por cuenta/tipo/cuarto/reserva, hora efectiva UTC tras lock (no `now()` congelado), vencimiento inclusivo, reintento idempotente y expiración DB. Prueba AT-X01 con reloj controlado y lock real. Pendiente spike/pruebas. | T02/T10/T11 |
| H-04 | Alta | Bloqueo por fechas vs cierre UTC y reportes por noche | Adoptar solo si se aprueba semántica LLD-04 §3 y BD-04: planificado por noches locales, crítico desde apertura real UTC hasta cierre; no cancelar compromisos automáticamente, revalidar check-in; cierre libera para nuevas reservas si no queda otro bloqueo. Para histórico usar corte de medianoche y vigencia real. Casos apertura/cierre mismo día, múltiples bloqueos, medianoche, ocupación prolongada. Aprobación de RN-015/016/018 y fixtures antes de implementar. | T10/T15/T18 |
| H-05 | Alta | Entrega durable, sesiones y medios entre réplicas | ADR-005/006/009, outbox por productor + entrega/lease/ACK + dedupe; DB sesión revocable, keyring y media compartidos separados. Pendiente validación de fallos y autorización de ADR; no introducir broker. | T04/T05/T17/T26 |
| H-06 | Alta | Denominador histórico y reversión por fecha propia | Mantener hechos temporales del BD y fórmula RN-018, corte local de noches cerradas, N/D si no hay elegibles, neto puede ser negativo. Verificar con fixtures y reportes, no reconstruir desde estado actual. | T18 |
| H-07 | Alta para caso/despliegue | DP-01/10: caso, PDF regional, docente SDD, recursos, herramientas, cuota, autorización y plazo | Confirmar caso académico simulado, conservar fuentes regionales como limitadas y validar con asesor; confirmar interpretación de SDD y entorno. VPS/dominio/permiso son puertas externas, no bloquear desarrollo local si resto aprobado. Sin resultados ficticios. | T01/G-BASE, T29/G-DEP, informe |
| UI-H01 | Alta P0 | EP-21 necesita trabajador elegible; EP-05 solo ADMIN | Aprobar cambio de contrato mínimo propuesto (ver §2); no ampliar EP-05, no pedir UUID manual ni usar datos privados. | T14/T22 |
| UI-H02 | Media | EP-17 acepta typeId, proyección pública solo typeName | Mantener búsqueda por fechas/huéspedes y catálogo sin filtro de tipo público en MVP; si se necesita filtro real, aprobar contrato público mínimo. No filtrar solo página. | T09/T19 |
| UI-H03 | Media P0 | EP-22 paginado sin detalle propio por ID | Drawer desde tarjeta propia; sin acceso a tareas de recepción; si deep link no resuelve, retornar al listado. Propuesta no agrega endpoint. | T23 |
| UI-H04 | Media | EP-19 tablero paginado no es total global; EP-54–56 no series | Mostrar solo datos devueltos, totales de página etiquetados y reportes ADMIN por periodo; sin curvas/KPI fabricados. | T16/T21/T22 |
| UI-H05 | Media | Maquetas muestran controles no especificados | Quitar pausa, porcentaje, búsqueda DNI/nombre, cambio directo de cuarto, fotos de incidente u otras acciones sin contrato. | T21–23 |
| UI-H06 | Alta P0 | QuoteView EP-47/48 solo policyVersion, EP-58 texto vigente puede cambiar antes de reservar | Aprobar vinculación de revisión textual exacta al token/consentimiento (ver §2); actualizar DTO, ejemplos JSON, AT y BD/UX. No alterar política ejecutable por edición de texto. | T07/T08/T10/T20 |
| F09-H01 | Media | RNF-01–15 indica dataset funcional de 25 cuartos/5 tipos/4 empleados/10 clientes; BD-05 demo mínimo 4 cuartos/2 clientes | Distinguir fixtures unitarios/integración aislados (4 o menos según caso) de demo funcional RNF (25, 5, >=4, >=10) y PERF 20 000 reservas históricas. Adoptar meta más exigente en prueba RNF sin inventar resultado. Aprobar precisión de BD-05. | T24/T28 |
| F09-H02 | Alta | Mapeo EF, claves espejo/cascada, `active` generado y exclusiones son diseños aún no ejecutados | Spike en PostgreSQL aislado T02; comprobar schema Identity y locks reales, migrador y constraints. Si falla, registrar ADR sucesor y mantener invariantes; no usar InMemory ni una FK más débil. | T02/T10 |
| F09-H03 | Media | Las 19 unidades .NET, siete módulos, 38 RF P0 y 15 RNF son ambiciosos para 5 días | Cronograma por dependencia y P0 primero, recortar solo P1 o solicitar cambio formal de alcance/plazo. Si se queda parcial, reportar con evidencias, no reducir calidad/seguridad. | Cronograma y entrega |

## 2. Propuestas concretas de contrato (NO incorporadas al catálogo original)

**T10, 11/12/2026:** el responsable aceptó T09 `80b8e33472d43ee6303a437eb28c3ff094bde9f6`, autorizó T10/G-BASE, reutilizó G-BD, G-API/UI-H06/CR-02 y DP-02–05. Aprobó H-02: llegada hoy solo para habitación libre, limpia y operativa; para fechas futuras se admiten ocupadas o pendientes de limpieza si no existen compromisos o bloqueos incompatibles. Aprobó H-04 y DP-07 para consulta/elegibilidad: intervalos locales America/Lima, acontecimientos UTC, bloqueo crítico abierto excluyente y cierre efectivo sin excluir por el resto del día, respetando otros bloqueos activos. Afecta RN-015/016 y AT-RF-016/017/018, AT-X05; no inventa tiempos de limpieza ni autoriza la gestión T15. También autorizó adaptar el validador compartido de Identity para revalidar la sesión dentro de la UoW. Confirmación docente pendiente.

**T09, 11/12/2026:** el responsable aceptó T08 `e495d7ebfc6aee220f5daec51ebf34d52bdf2978`, autorizó T09 y G-BASE local, reutilizó G-BD/G-POL (DP-05 y DP-08) y aprobó G-UI para el alcance T09. Para UI-H02 mantiene la búsqueda por fechas y huéspedes/capacidad y no autoriza un endpoint adicional de filtrado por tipo; la interfaz pública corresponde a T19 y la disponibilidad real a T10. Confirmación docente pendiente.

**T08, 11/12/2026:** el responsable acepta T07 `66a7c9dfb3ac99c61ee2270e2e2cedd8f85bb54d`, autoriza T08, G-BASE para esta tarea y reutilizar G-BD y G-API/UI-H06/CR-02. Aprueba para el caso académico simulado DP-02 (America/Lima, ingreso 14:00–23:59, salida 12:00, 1–30 noches, llegada hasta 365 días y sin fechas pasadas), DP-03 (retención no prorrogable de 15 minutos; T10), DP-04 (cancelación antes del ingreso y reversión simulada total, sin cancelar estancia iniciada; T12), DP-05 (PEN, dos decimales, tarifas base/festivas por noche, sin solapes por tipo y con precio/política históricos), y DP-06 (sin recargos ni devoluciones por diferencia de salida; T13). Conserva reglas documentadas de no-show y excepciones. La validación docente y de campo sigue pendiente; estas decisiones no describen el negocio real.

### CR-01 — UI-H01, candidatos de limpieza

**Aprobación T14, 11/12/2026:** el responsable aprueba el contrato mínimo para ADMIN/RECEPTIONIST, exclusivamente con identificador y nombre de cuentas activas HOUSEKEEPING. Se adopta la propuesta EP-69 descrita abajo, con paginación estable; EP-05 conserva sus permisos. La elegibilidad se revalida al asignar bajo bloqueo. Aprobación limitada al caso académico; confirmación docente pendiente.

**Propuesta original, conservada como antecedente:** sus referencias a una aprobación pendiente y al catálogo de 68 rutas reflejan el estado anterior a esta decisión.

Opción recomendada: extender contrato mínimo de Identity a través de operaciones, preservando autorización en servidor. Propuesta **EP-69**, `GET /api/v1/operations/housekeeping-candidates?page=1&pageSize=20`, ADMIN y RECEPTIONIST activos, paginación estable por nombre normalizado e ID, solo cuentas activas HOUSEKEEPING. Respuesta 200 `Page<HousekeepingCandidateView>` con `items` de `{id, name}`, `page`, `pageSize`, `total`. No correo, teléfono, hash, roles de otras cuentas, ni buscar por PII. 401 anónimo, 403 CUSTOMER/HOUSEKEEPING; 400 paginación inválida. No K ni CSRF para GET de lectura. El selector llama EP-69, pero PUT EP-21 debe verificar elegibilidad, rol, versión y tarea PENDIENTE bajo los locks, aunque el candidato haya aparecido en el listado. Pruebas: recepción ve solo candidatos activos, cuenta desactivada entre GET y PUT no se asigna, roles no autorizados no ven datos; sin amplificar el listado ADMIN. Asociar RF-012/RN-001/011/014/020, AT-RF-012, RNF-01/02/03, OPS-06. Alternativa: ampliar EP-20 con candidatos mínimos paginados explícitos si se prefiere un único contrato, no ambas. **Pendiente de aprobación:** elegir alternativa, cambiar catálogo LLD/DTO, ejemplos, matriz UI y spec/task afectadas; si se acepta EP-69 habrá 69 rutas (no 68). Hasta entonces el catálogo sigue con 68 y T14/T22 no pueden cerrar asignación completa.

### CR-02 — UI-H06, consentimiento textual

**APROBADA para T07, 11/12/2026.** El responsable acepta T06 (`01e1389`), amplía G-BASE provisional local a T07, reutiliza G-BD y aprueba G-POL/DP-08 para contenido público y raster persistente hasta 5 MiB. Aprueba G-API/UI-H06/CR-02 en los términos de la propuesta histórica siguiente. T07 contempla la revisión inmutable y la consulta modular. T08 vinculará el snapshot a la cotización y T10 verificará el consentimiento y conservará la revisión aceptada. Sin política aprobada, EP-58/59 retornan policy nula y EP-65/Billing indican indisponibilidad. Las decisiones operativas restantes y la confirmación docente siguen pendientes. Para AT-RF-039 el responsable decidió generar las condiciones desde la política y permitir únicamente frases complementarias predefinidas sin afirmaciones operativas.

Propuesta: EP-47/48 `QuoteView` añade `policyTextRevision` (entero positivo) y `policyText` (snapshot de texto plano público aprobado) vinculados al `quoteToken` junto con `policyVersion` ejecutable, versiones de tarifas, cuarto/intervalo/huéspedes/audiencia y vigencia. EP-33/34 reciben el token aceptado, sin monto ni texto autoritativo suministrado por cliente; mostrar snapshot antes del consentimiento. Si cambia una revisión textual/ejecutable o tarifa antes de crear, devolver 409 con nueva cotización, exigir aceptación y nueva intención K; no confirmar silenciosamente aun si total igual. Persistir la revisión y versión aceptadas en reserva, mantener histórico inmutable. Personal confirma que comunicó condiciones; no guardar datos extra. EP-58 sigue siendo contenido público, no fuente de consentimiento si diverge del token. Pruebas: misma tarifa con cambio de texto exige reconfirmación; reserva histórica conserva revisión anterior; manipulación de token rechazada; actor ajeno no recibe recurso privado. Asociar RF-017/018/027/039, RN-005/009/019, AT-X03 y UX-T05. **Pendiente:** aprobar ajuste DTO y ejemplo, sin aumentar rutas; cotejar snapshot, seguridad y FK en BD.

### CR-03 — dataset de evidencia

Propuesta F09-H01: usar fixtures mínimos por escenario y dataset DEMO RNF completo de 25 habitaciones/5 tipos, al menos 4 cuentas personal y 10 CUSTOMER ficticios. PERF separado con 25 habitaciones y 20 000 reservas históricas coherentes + actividad actual. Registrar semilla/fecha y conteos reales. No relajar RNF ni confundir ambas bases. Aprobar precisión documental.

**15/12/2026 — Decisión G-DEP y T29:** el titular autoriza, para demostración académica privada, los recursos Azure y Cloudflare existentes y las acciones de preparación, transferencia, configuración y verificación privada especificadas en T29. Autoriza una excepción limitada al orden de las dependencias T24/T26 parciales y T27 pendiente. No autoriza DNS ni publicación abierta, ni recursos adicionales, borrados o exceder créditos. No aprueba las tareas pendientes ni sustituye validación docente.

## 3. Puertas de inicio y responsables (todas pendientes)

| Puerta | Debe constar explícitamente | Quién aprueba | Alcance |
|---|---|---|---|
| G-BASE | DP-01 (caso simulado o validado), parte local DP-10 (SDD, stack, cuota y herramientas), ADR-001/002/006/008/009 (parte local)/010/011 aplicables, LLD-DP01/02; constitution/AGENTS y plan T01. Verificar herramientas P00. | Estudiante, docente para SDD/alcance académico; ADMIN si caso real | Autoriza solo bootstrap local después de P00 y autorización T01; no obliga a crear resto |
| G-BD | ADR-003/004/005/007 y LLD-DP03/04/07, BD-DP01–10 como propuestas técnicas; aceptar spike, migraciones en DB test y restricciones. Aprobar resultados/ajustes del spike antes de migración de negocio. | Estudiante y revisión técnica | T02–T18, T25/26/28 según tarea |
| G-POL | DP-02 a DP-09 individuales: horarios, estancia, vencimiento, cancelación/no-show, PEN/tarifas, ingreso/salida, mantenimiento, media, sesión. Revisar límites LLD-DP05/06/09/10. Confirmar texto de política académica y no cobros reales. | Estudiante/ADMIN si real; docente si afecta alcance | RF que depende de política; consultar regla exacta |
| G-OPS | H-01, H-02, H-04, H-06, LLD-DP08 y BD-DP05/07; reglas operativas y corte histórico | Estudiante/ADMIN si real | T06, T10, T13–18; no cerrar tareas afectadas sin firma |
| G-API | CR-01 (UI-H01), CR-02 (UI-H06) y ajustes contractuales vinculados. Actualizar norma y trazabilidad aprobadas antes de código. | Estudiante y revisión técnica | T07/08/10/14/20/22 |
| G-UI | UI-DP01–05, UI-H02/03/04/05, UX de cinco actores y librerías propuestas F09-DP01; no maquetas como datos | Estudiante | T09, T14, T16/17, T19–25 |
| G-DEP | ADR-009/010, parte externa DP-10: recursos y acceso al VPS, dominio/subdominio, Cloudflare, GitHub, costo y permiso de cada acción; secretos por canal seguro | Titular de recursos y estudiante | T29. Puede quedar pendiente sin impedir desarrollo local; no simular criterio DNS/CD |

El orden lógico es aprobar G-BASE tras P00 y autorizar T01; resolver G-BD antes de T02/migrar; G-POL, G-OPS y G-API antes de sus tareas; G-UI antes de construir UI; G-DEP antes de ejecutar acciones externas. No exigir pago de VPS ni un dominio para P00. Una aprobación de puerta no equivale a haber pasado pruebas. Si la institución no define SDD como Spec-Driven Development, adaptar metodología antes de invocar Spec Kit.

## 4. Registro de decisiones propuesto (rellenar con datos reales)

En esta edición todos los IDs se mantienen PROPUESTA/PENDIENTE. Consultar las tablas originales completas; no es sustitución. Aceptar/rechazar cada grupo o ID explícitamente, registrando divergencias. Para decisiones que no se acepten, congelar tareas afectadas.

| Familia | Fuente exacta | IDs | Estado inicial |
|---|---|---|---|
| Negocio | [F03 reglas §1](../06-reglas-de-negocio.md) | DP-01–10 | Pendiente |
| Arquitectura | [índice ADR](../arquitectura/00-indice.md) | ADR-001–011 | Propuesto |
| Bajo nivel | [LLD-05](../lld/05-trazabilidad-y-pendientes.md) | LLD-DP01–10 | Propuesto |
| Físico | [BD-07](../base-de-datos/07-revision-y-codex.md) | BD-DP01–10 | Propuesto |
| UX | [UI-07](../ui/07-validacion-y-pendientes.md) | UI-DP01–05 | Propuesto |
| Ajustes | Esta auditoría | H-01–07, UI-H01–06, F09-H01–03, CR-01–03 | Pendiente |

**F09-DP01 (propuesta técnica):** conservar React/Vite/TS/Tailwind; elegir React Router para rutas, lucide-react para iconos y `fetch` tipado con hooks/estado de consulta simple inicialmente. No Redux, TanStack Query ni paquetes de UI extra obligatorios. Aprobar paquetes concretos tras verificar compatibilidad y licencias; si se necesita caché cliente más compleja, registrar justificación. El servidor controla sesión y estado. 

**F09-DP02:** 33 tareas globales (T00–32), una por interacción o dividida en subtareas revisadas; mantener P1 diferido. Usar spec/plan/tasks local compatible conceptualmente con SDD, no instalar ni regenerar Spec Kit automáticamente. 

**F09-DP03:** conservar guía/prompts F01–03 en `docs/sdd/historico/`, crear nuevas guías de raíz; no cambiar los 138 archivos restantes. El manifiesto conserva hash y ruta anterior. 

| ID/puerta | Decisión APROBADA / RECHAZADA / AJUSTAR | Responsable | Fecha | Evidencia o cambios requeridos |
|---|---|---|---|---|
| G-BASE | PARCIAL: componente técnico local aprobado; confirmación académica pendiente | Responsable del proyecto | 10/12/2026 | Autorización en conversación; no representa aprobación docente |
| G-BD | APROBADA técnicamente bajo condición de spike y revisión de resultados | Responsable del proyecto | 10/12/2026 | ADR-003/004/005/007, LLD-DP03/04/07, BD-DP01–10; no aprueba políticas H-01/02/04 |
| G-POL | PENDIENTE | — | — | — |
| G-OPS | PENDIENTE | — | — | — |
| G-API | PENDIENTE | — | — | — |
| G-UI | PENDIENTE | — | — | — |
| G-DEP | PENDIENTE | — | — | — |

Para cada decisión concreta agregar una fila con ID, opción elegida, fecha, quién aprobó, documentos actualizados y AT revisado. Copiar la decisión al STATUS.md, no marcar manualmente pruebas como pasadas.

### Registro de revisión y ajuste de procedimiento — 10/12/2026

El responsable acepta los informes P00, P00-A y P00-B y autoriza cerrar T00 sin commit de auditoría. Aprueba DP-01 como caso académico simulado con datos sintéticos; DP-10 en su parte de entorno y stack local; ADR-001, 002, 006, 008, 009 solo local, 010 y 011; LLD-DP01/02; constitution, AGENTS y plan T01. Autoriza exclusivamente T01 local, provisional y reversible, y restauración de dependencias desde fuentes oficiales respetando permisos. Sin aprobación de G-BD, demás puertas ni T02.

El responsable ajusta el procedimiento para separar la preparación técnica local de la validación académica: permite T01 provisional antes de completar G-BASE, siempre que no contradiga una exigencia expresa del docente. No consta evidencia de dicha prohibición ni confirmación docente. Modalidad del caso, alcance y significado de SDD permanecen pendientes de confirmación académica; G-BASE no está completamente aprobada. Este ajuste no autoriza acciones externas de despliegue ni modifica RF/RN o arquitectura.

**T02, 10/12/2026:** el responsable aprueba ADR-003/004/005/007, LLD-DP03/04/07 y BD-DP01–10 como propuestas técnicas sujetas a la validación del spike; amplía el permiso provisional local de G-BASE exclusivamente a T02 y autoriza T02 y pruebas/migraciones experimentales en DB aislada desechable. Las decisiones H-01/02/04, políticas operativas, migraciones completas de negocio y validación docente permanecen pendientes. La revisión del spike precede toda aprobación de migraciones de negocio.

El responsable autorizó ampliar T02 a `backend/src/HospedajeVargas.Api/Program.cs` para el comando del migrador y la comprobación de PostgreSQL, sin ampliar a T03 ni a migraciones de negocio.

**T03, 10/12/2026:** el responsable aceptó el spike de T02 y aprobó su checkpoint; amplió el permiso provisional local de G-BASE a T03 y autorizó T03, su migración incremental únicamente en DB test aislada y la modificación de Api/Program.cs para composición. G-BASE sigue parcial; H-01/02/04 y confirmación académica pendientes; T04 no autorizada.

**T04, 10/12/2026:** el responsable aceptó la revisión técnica de T03 y autorizó su checkpoint, amplió el permiso provisional local de G-BASE a T04 y autorizó exclusivamente Outbox/proyecciones con migraciones en DB test aislada. T05 y la validación académica siguen pendientes; Notifications y la caché completa corresponden a tareas posteriores.

El responsable amplió T04 a `backend/src/HospedajeVargas.Api/Program.cs` para registrar migraciones y el procesamiento Outbox, sin autorizar T05 ni dependencias funcionales posteriores.

**T05, 10/12/2026:** el responsable aceptó el checkpoint de T04, amplió el permiso provisional local de G-BASE exclusivamente a T05 y aprobó DP-09 de G-POL: cuatro roles, CUSTOMER público, rol único, sesión revocable DB, cookies, CSRF, bloqueo documentado y protección del último ADMIN. Otras políticas y confirmación académica siguen pendientes. Autorizó actualizar SDK/runtime .NET 10 desde fuentes oficiales; la revisión automática rechazó la instalación local y está pendiente solución autorizada. T06 no autorizada.

El responsable amplió T05 a `backend/src/HospedajeVargas.Api/Program.cs` para composición de Identity, CSRF, cookies y orden de migraciones; ello no autoriza T06 ni otras políticas.

El responsable autorizó ampliar T05 a `database/postgresql/init/01-roles-schemas.sql` para conceder CREATE en la base solo al migrador, después de observar SQLSTATE 42501 en EF. El rol migrador sigue sin superusuario y runtime sin CREATE; las bases ya inicializadas requieren ajuste explícito posterior, no se modificaron volúmenes existentes.

## 5. Evidencia de aprobación que debe entregar el estudiante

Plantilla (no es aprobación efectiva):

```text
He revisado los hallazgos de Fase 09.
Caso: [académico simulado / real con validación]. SDD: [confirmado con docente / pendiente].
Apruebo G-BASE: [IDs aceptados y ajustes].
Apruebo G-BD: [IDs y autorización del spike de test / pendiente].
DP-02 a DP-09: [decisiones aceptadas y modificaciones].
H-01: [alta LIMPIA tras inspección / diseñar tarea inicial].
H-02: [solo preparada hoy / otra política concreta].
H-04/H-06: [semántica/corte aprobados / ajustes].
UI-H01: [CR-01 EP-69 / alternativa / pendiente].
UI-H06: [CR-02 / ajustes / pendiente].
UI-DP01–05 y F09-DP01–03: [aprobación / ajustes].
G-DEP: [pendiente hasta contar con recursos / permiso específico].
Autorizo a Codex a ejecutar únicamente T01 en local: [sí/no].
```

**No enviar esta plantilla con opciones sin escoger como aprobación.** No hace falta resolver G-DEP para iniciar T01. Antes de aplicar un cambio de RF/EP, el estudiante debe autorizar la modificación documental concreta. P00 es una inspección de solo lectura y está permitida ahora.

**T12, 11/12/2026:** el responsable aceptó el incremento técnico local T11 `479dc152dcc4623b0416dae60917a23df27cae5c`, autorizó T12 y G-BASE, reutilizó G-BD/G-API y aprobó G-POL/G-OPS, DP-04 y H-04 exclusivamente para el caso académico. RF-022: cancelación ordinaria antes del ingreso, no-show desde el día local siguiente sin ingreso y excepción ADMIN por incidencia crítica verificada; liberación, reversión simulada total, motivo y aviso según corresponda. Confirmación docente pendiente. La verificación real de incidencia corresponde a T15; mientras tanto falla cerrado y se usa fixture solo en pruebas. T10 y T11 conservan sus pendientes de integración.

**T18, 11/12/2026:** el responsable aceptó el incremento técnico T17 `2883b221b4758258e37445949a32004b5ba8221a`, autorizó T18/G-BASE, reutilizó G-BD y aprobó G-OPS/H-04/H-06 para los informes del caso académico: noches cerradas de Lima, acontecimientos UTC, hechos históricos y reversiones por su propia fecha. También autorizó ampliar exclusivamente la auditoría a contratos y Application de Identity, coordinadores/adaptadores del host y escritores afectados: distinguir operaciones críticas y registrar rechazos relevantes, sin alterar entradas históricas ni ampliar eventos de Notifications. La validación académica continúa pendiente.

El responsable amplió T18 a las capas de consulta de Rooms, Reservations y Billing para exponer hechos de solo lectura y conservar la agregación PostgreSQL bajo una instantánea común; la autorización no modifica RF, endpoints ni eventos.
