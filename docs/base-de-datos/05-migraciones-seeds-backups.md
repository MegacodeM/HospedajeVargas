# BD-05 — Migraciones, datos sintéticos y recuperación

**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 07** · **Estado:** propuesta documental para aprobación. No hay migraciones ejecutadas, base creada ni resultados de pruebas.

## 1. Plan de migraciones (no ejecutar todavía)
Autoridad de esquema: migraciones EF Core/Npgsql versionadas por contexto/módulo y orden global de release, no scripts sueltos aplicados a mano ni `EnsureCreated` en producción. Mapeo de rangos Npgsql, tipos, claves y extensiones con migración revisada; para EXCLUDE GiST, parciales y FK compuestas usar SQL de migración versionado si el proveedor no lo representa, conservando modelo/snapshot. Confirmar modelo generado de Identity .NET 10 y las 7 tablas estándar, sin habilitar features extras; revisar diff. Las tablas `__EFMigrationsHistory` por contexto (nombres específicos o schema propio del módulo) son técnicas, no se cuentan en diccionario. Evitar colisiones de historial. Propuesta: un único ejecutor de migraciones en Api con comando autorizado (modo migrate) que recorra manifest de release y contextos; coordinación de FK cruzadas en el paso posterior a todas las tablas base; no ejecutar migraciones al arrancar api-1/api-2. Integridad del modelo de dependencias y ownership de escritura se conserva.

| Orden | Migración lógica propuesta | Condición / verificación |
|---|---|---|
| M00 | Base creada por operador, siete schemas, roles DB y extensión btree_gist | privilegios del migrador, PostgreSQL 18 y compatibilidad proveedor; no puerto público |
| M01 | identity usuarios/roles/soporte/sesiones/throttle/admin_guard/K | UUID Identity, índices email/rol, guardia singleton |
| M02 | website media/settings/contact/services/policies/texts/galería P1 | versiones y singleton, política demo aprobada antes de seed |
| M03 | rooms tipos, cuartos, fotos, bloques, tareas, incidentes, historial (tablas base; FK cíclicas diferidas) | validar identidad de cuarto, versiones y FK local sin ciclos |
| M04 | reservations reservas, asignaciones, contactos, estancias, historial, price_nights (FK tarifa diferida) | rangos y claves compuestas, exclusión GiST, estancia activa única |
| M05 | billing tarifas e intentos/reversiones | exclusion tarifa festiva y únicos parciales |
| M06 | notifications avisos/dedupe y reporting audit | FK destinatarios y actor; append-only |
| M07 | completar FKs cruzadas y ciclos (tareas→stays, nights→tarifas, historial→bloques, etc.), proyecciones, outbox por productor, índices e invariantes | revisar constraints validadas antes de seed, comprobar PK/UK referenciadas; no permitir aplicación parcialmente migrada |
| M08 | seed de infraestructura mínima no secreta: 4 roles, admin_guard, projection_versions; bootstrap ADMIN autorizado, política ejecutable aprobada + texto y settings demo | transaccional, repetible, sin credenciales fijas; demo seeds aparte |
| M09 | índices adicionales después de baseline A y medición B | no retirar integridad, registrar planes y versión |

Las migraciones Mxx son fases de diseño, no nombres de archivos existentes. Migraciones base y FK cruzadas en una release pueden mapearse a varios contextos; cada dueño añade FKs de sus tablas en su historial tras creación de padres. FK de RoomAllocation a clave compuesta dentro de mismo módulo puede usar SQL explícito ON UPDATE CASCADE; evitar que EF la reemplace por una FK más débil. Unique parcial y generadas deben verificarse en `pg_constraint`, `pg_indexes`, `information_schema`, y mediante comportamiento. La extensión UUID btree_gist debe instalarse con privilegio adecuado; usuario runtime no puede instalar extensiones. Migrate toma lock exclusivo de release (advisory transaccional cuando cubre una sola transacción, o sesión dedicada bajo supervisión durante todas las migraciones; nunca reutilizar conexión con lock sin liberar); CD evita dos jobs concurrentes; parar escritura/API incompatible, migrar una sola vez, validar versión/health, arrancar réplicas. Si falla, detener release; aplicar rollback de binario solo si esquema compatible, de lo contrario corrección hacia delante o restauración aprobada a copia aislada, considerando pérdida posterior. No Down destructivo automático. Backup previo.

## 2. Datos sintéticos deterministas
Dataset DEMO y PERF separados; nunca importar información privada ni inventar que es el hospedaje real. `.test` para emails, imágenes autorizadas/generadas y marca visible demo. No contraseñas en Git; bootstrap ADMIN con secreto externo e Identity hasher; cuentas demo vía variables/entrada de prueba; no se activa pago real. Seed solo en dev/test/demo autorizado, no en producción real. Ids UUID deterministas con namespace del fixture y claves únicas (no GUID vacío), reloj fijo para pruebas unitarias/integración o fechas relativas al reloj efectivo del entorno para demo. Repetición idempotente por clave natural y versionado, verificar conteos; si se necesita reset, base efímera explícitamente de test con autorización. No usar `TRUNCATE` sobre DB real.

| Entidad | Demo mínimo propuesto | PERF según HLD |
|---|---|---|
| Tipos | Individual, Matrimonial, Doble, Familiar, Suite (ficticios) | 5 tipos |
| Habitaciones | 4 físicas para prueba de ocupación + adicionales opcionales | 25, 5 por tipo |
| Cuentas de personal | ADMIN, RECEPTIONIST, 2 HOUSEKEEPING | >=4 |
| Clientes | 2 o más con `clienteNN@example.test` | >=10 |
| Tarifas base | S/ 80, 120, 150, 180, 220 por tipo (ejemplos) | base por tipo, revisiones |
| Tarifas festivas | ejemplo Doble S/ 200 del 11–13 enero 2027 [), si se usa reloj fijo | intervalos no solapados por tipo |
| Reservas | fixtures aislados según prueba | 20 000 históricas coherentes |
| Contenido | nombre demo, descripción y contacto `.test`, sin dirección real no validada | mismo baseline |
| Sesiones | no persistir credenciales de sesión seed; crear por login real de prueba | por ejecución |

Generador PERF futuro: fijar semilla y reloj de referencia, generar fechas históricas por habitación sin asignaciones activas superpuestas, distribuir 20 000 reservas en varios años (25 cuartos hacen viable el volumen), seleccionar duración 1–3 noches, saltar/espaciar slots según ocupación. Para cada reserva construir contacto y precio exacto por noche, política/revisión previa a creación, timestamps cronológicos y transiciones válidas. Para FINALIZADA generar aprobado, stay y tarea completada; CANCELADA tras pago genera reversión, tras pendiente no pago; EXPIRADA sin aprobado; histórico de habitación y disponibilidad válido antes de fechas. No crear stays para no-show. Al final todas las habitaciones y tareas coherentes, preparar subconjunto de compromisos actuales separado de histórico. Outbox histórico: generar eventos y entregas ya consumidas coherentes si se prueban avisos; no inundar jobs con 20 000 notificaciones pendientes involuntarias. Si fixture histórico se carga con SQL directo en base de test, verificar todos los invariantes y etiquetarlo como carga sintética, no como transacciones de usuarios reales. Registrar número exacto de filas por tabla y hash/semilla, versiones y fechas. Perf baseline idéntico en cada experimento; recalcular estadísticas. 

### Fixtures de aceptación (aislar por caso; reloj inyectado)
| ID | Datos iniciales / acción | Resultado esperado (no ejecutado) |
|---|---|---|
| SEED-01 | cuarto 101, [10,12) enero; dos clientes intentan el mismo intervalo con cotizaciones válidas | 1 pendiente, 1 conflicto, ningún par solapado; AT-RF-017 |
| SEED-02 | [10,12) y [12,14) en mismo cuarto | ambas asignaciones válidas si demás condiciones; AT-X02 |
| SEED-03 | reserva creada 15:00Z, vence 15:15Z; pago obtiene lock a 15:15Z | expiración inclusive, sin aprobado; AT-X01 |
| SEED-04 | pago válido dos veces con misma K; misma K con contenido distinto | un aprobado, replay idéntico; reuso distinto 409; AT-RF-028 |
| SEED-05 | tarifa Doble 150 noche 10, festiva 200 noche 11 | total 350 PEN para [10,12), no cambia tras editar tarifa; AT-RF-027/AT-X03 |
| SEED-06 | estancia CHECK_IN, inyectar fallo al crear tarea; después repetir checkout válido | rollback primero, luego 1 tarea; AT-X06 |
| SEED-07 | tarea completada pero incidencia crítica abierta | LIMPIA, no OPERATIVA; ingreso bloqueado; AT-RF-015/023 |
| SEED-08 | 4 cuartos elegibles en una noche cerrada, 1 estancia cruza m | 1/4=25%, comprobar corte exacto; AT-RF-032 |
| SEED-09 | todos cuartos inactivos o bloqueados, sin estancia | denominador 0, N/D, no división cero |
| SEED-10 | pago aprobado 350 en periodo A, reversión 350 en B, sin otros cobros B | bruto B=0, reversión B=350, neto B=-350; AT-RF-033 |
| SEED-11 | relay consume evento, cae antes ACK; nueva réplica lo recupera | un aviso por evento/destinatario; AT-RF-030 |
| SEED-12 | una reserva futura existente, luego incidencia crítica | se conserva reserva; nueva incompatible rechazada; cierre crítico revalida; AT-X05 |
| SEED-13 | sesión login réplica 1; uso réplica 2; revocación | siguiente petición rechazada; AT-NF-01/06 |
| SEED-14 | precio/imagen/versión pública cambia tras snapshot de lectura anterior | antigua clave no se sirve como vigente; DB protege verdad; AT-X08/12 |

Una K nueva representa una intención distinta y revalida estado. Registrar también el caso de pago repetido de reserva ya confirmada con K nueva: esperar 409 según LLD, nunca duplicar pago.

## 3. Seguridad de la base y operación
Roles PostgreSQL distintos de roles de usuario del negocio. `hv_migrator` propietario autorizado DDL (sin superusuario permanente; extensión preinstalada por operador si requiere); `hv_runtime` login sin CREATE/ALTER/DROP, grants mínimos explícitos en schemas/tablas, secuencias Identity necesarias, INSERT/SELECT para históricos y audit (sin UPDATE/DELETE de audit/history/pagos; en revisiones solo retiro permitido). Una credencial runtime compartida por los módulos del monolito permite UoW; separación de schemas es propiedad de código, no aislamiento de seguridad absoluta por módulo. No conceder acceso directo a clientes/trabajadores, ni roles DB por cuenta web. `hv_backup` rol lectura/backup autorizado con permisos suficientes para dump consistente; verificar sin superusuario si viable, secretos separados. REVOKE CREATE en public de roles no autorizados, search_path controlado/nombres cualificados, red privada Docker y no puerto 5432/6379 público; firewall/HTTPS y administración por canal autorizado. Usar consultas parametrizadas, bind y logs sin credenciales/PII. Passwords/hmac/certificados fuera de repo, archivos de claves ASP.NET Data Protection separados del volumen público, cifrado en reposo con certificado y copia de descifrado protegida. Las sesiones y K no se exponen en API pública. En MVP conservar historia sintética; política productiva de retención/privacidad requiere aprobación y reglas locales, no fijar borrado arbitrario.

## 4. Backups y restauración (RNF-13)
Objetivo RPO <=24 h (copia diaria y antes de migración), RTO <=60 min para MVP medido, no garantía de alta disponibilidad. PostgreSQL `pg_dump` formato custom ofrece snapshot consistente DB pero no sincroniza bytes externos; coordinar brevemente ventana sin escrituras de API/jobs, guardar dump, media, claves DP y certificado protegido, manifest de release, extensiones/roles (roles y grants por provisioning revisado; no publicar hashes de roles), checksums y hora UTC. Mantener copia cifrada fuera del VPS, acceso restringido, retención propuesta 7 diarias y pre-release hasta validar (acordar presupuesto y política), comprobar estado y alertar fallo. Volúmenes DB/media no equivalen a backup, Redis es reconstruible y no hace falta restaurarlo como fuente de verdad. Si no hay ventana, alternativa snapshot consistente con estrategia de immutable media y retención, validar antes de usar. `pg_dump` no es PITR; recuperación WAL/PITR y replicación quedan futuras si el caso lo requiere. No copiar directamente directorio de datos en caliente.

Ejemplos de comandos para runbook posterior, no ejecutados; variables/secretos por canal seguro y entorno autorizado, no pegar claves en argumentos ni terminal compartida:
```bash
pg_dump --format=custom --no-owner --no-acl --file=hv-demo.dump hospedaje_vargas
pg_restore --list hv-demo.dump
# destino nuevo, aislado, extensión/provisioning y permisos preparados por operador
pg_restore --exit-on-error --single-transaction --no-owner --no-acl --dbname=hv_restore_test hv-demo.dump
```
El restore de un dump confiable puede ejecutar SQL del origen; verificar procedencia y checksum, no restaurar archivos desconocidos. `--no-owner --no-acl` exige reinstalar grants/roles de manifiesto y revisar permisos. Restaurar en DB aislada, no usar --clean contra producción; decidir release compatible, restaurar volúmenes media/claves desde misma copia, aplicar config y grants, reconstruir Redis vacío, revisar `pg_constraint`, índices, conteos y hashes, comprobar 0 invariantes violadas BD-03, probar 3 flujos: disponibilidad/reserva de prueba, lectura de imagen publicada, login/lectura privada y/o reporte; reiniciar contenedores y verificar persistencia. Las sesiones pueden revocarse globalmente después de restore (acción explícita de seguridad para evitar resurrección de sesiones antiguas), registrar esa decisión. Medir desde inicio restauración hasta smoke completo, edad de backup, registrar RPO/RTO reales. Si no cumple, documentar. Destruir entorno de prueba solo con autorización. Si incidente real, evaluar pérdida de escrituras desde backup y no restaurar sobre producción automáticamente.

## 5. Evidencias requeridas después de implementación
Migraciones y snapshot versionados, log instalación limpia, metadatos de esquema real, constraints/índices, pruebas xUnit/Testcontainers y concurrencia, EXPLAIN A/B, resultados k6, copia/restore aislado cronometrado, log health/CI/CD, checklist del docente. Solo seeds y scripts sanitizados en GitHub; no dump real, logs sensibles, claves ni capturas con credenciales.
