# Data Protection para T05

El host requiere configuración externa para proteger las rutas `/api/v1`. Sin ella responde 503; las rutas de salud y el migrador no requieren estas claves.

- `DataProtection__KeyDirectory`: directorio ya existente, persistente, compartido entre instancias y fuera del repositorio; limitar su acceso a las identidades del servicio.
- `DataProtection__CertificatePath`: ruta externa al repositorio de un certificado PFX con clave privada, accesible a todas las instancias autorizadas.
- `DataProtection__CertificatePassword`: contraseña suministrada por el gestor de secretos del entorno, nunca por archivos versionados ni por logs.

Todas las réplicas deben compartir el directorio y certificado y conservarlos en backups protegidos. `ApplicationName` es `HospedajeVargas`. La rotación del certificado necesita conservar certificados anteriores para descifrar las claves antiguas; la configuración actual solo admite un certificado y esa rotación todavía no está implementada. No usar los certificados temporales de las pruebas en un entorno operativo.

Kestrel requiere además una configuración HTTPS propia; la contraseña y el certificado no deben incluirse en Git. La prueba de integración crea un certificado temporal aislado para HTTPS y Data Protection y lo elimina al finalizar. El certificado temporal no se instala en el almacén de Windows.

`Identity__ThrottleKey` debe contener un secreto aleatorio de al menos 32 bytes codificado en Base64, proporcionado por el gestor de secretos y compartido por todas las instancias. Si falta o es inválido, login responde 503. Cambiarlo reinicia la asociación con los bloqueos existentes; coordinar su rotación entre instancias.

Para inicializar el primer ADMIN en una base ya migrada, configurar externamente `ConnectionStrings__Database`, `Identity__Bootstrap__Name`, `Identity__Bootstrap__Email` e `Identity__Bootstrap__Password` y ejecutar el host con `--bootstrap-admin`. No colocar los valores en argumentos, archivos versionados ni logs. El comando toma la guardia de administración y no crea otra cuenta cuando ya existe cualquier cuenta ADMIN; la creación y su auditoría se confirman juntas. La gestión administrativa posterior permanece pendiente.
