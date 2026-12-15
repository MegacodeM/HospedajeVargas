# T29 · Conectar la demo privada

En Azure está instalado `cloudflared 2026.12.0`. La unidad `hv29-tunnel.service` está validada, inactiva y deshabilitada. Usa un usuario dinámico y una credencial systemd. El único puerto Docker publicado es `127.0.0.1:8443`. La preparación del panel y las pruebas externas siguen pendientes.

## Antes de habilitar la ruta

1. En **hospedajevargas.site → DNS → Records**, consultar los registros del dominio raíz (@). Si hay A, AAAA o CNAME, documentar su destino antes de solicitar el cambio. Conservar MX, TXT y www. Si un MX apunta al propio dominio raíz, revisar el impacto en correo antes de autorizar la ruta.
2. En **Zero Trust → Access controls → Applications**, abrir la aplicación existente de **hospedajevargas.site**. El titular confirmó que tiene la política **Hospedaje Vargas Access**. Verificar Path vacío (todo el host), los correos permitidos y ausencia de excepciones Bypass. Copiar el AUD de la **aplicación** y el nombre del equipo Zero Trust para Protect with Access.
3. En la aplicación guardada, abrir **Policies → Policy tester → Test policies**. Verificar una identidad admitida y otra excluida, ambas conocidas por Access. Si faltan identidades de prueba, usar el App Launcher con el IdP para registrarlas según la configuración de la organización. Una identidad ausente del tester no acredita una denegación. Registrar únicamente los resultados y mantener pendiente la publicación hasta disponer de ambos. [Prueba de las políticas](https://developers.cloudflare.com/cloudflare-one/access-controls/policies/policy-management/)
4. En la zona, **Caching → Cache Rules → Create rule**, agregar al final estas dos reglas en este orden. Revisar también Page Rules y Workers que pudieran alterar la caché de este host. [Reglas de caché](https://developers.cloudflare.com/cache/how-to/cache-rules/create-dashboard/)

   **Regla 1.** Elegir **Edit expression**, introducir `(http.host eq "hospedajevargas.site")` y seleccionar **Bypass cache**. Cubre el HTML, autenticación, sesiones, media, reservas, pagos, reportes y toda la API.

   **Regla 2.** Seleccionar **Eligible for cache**, para Edge TTL elegir **Use cache-control header if present, bypass cache if not**, y para Browser TTL **Respect origin**, y usar la siguiente expresión. La excepción abarca solo el JS y el CSS comprobados en esta release. Después de cambiar de build, actualizar los nombres a partir de la portada. Un archivo nuevo queda en bypass hasta revisarlo.

   ```text
   (http.host eq "hospedajevargas.site"
    and http.request.method in {"GET" "HEAD"}
    and http.request.uri.path in {"/assets/index-8SKR_kt7.js" "/assets/index-D5pB3093.css"}
    and http.request.uri.query eq ""
    and not (http.cookie contains "__Host-hv-")
    and not any(http.request.headers["authorization"][*] ne ""))
   ```

5. En **Networking → Tunnels → Create Tunnel**, seleccionar el túnel existente si ya se creó para Hospedaje y está sin rutas, o crear uno de tipo **Cloudflared** llamado `hv29-demo`. Detener el asistente antes de **Add route / Published application**. Confirmar que el túnel tiene cero rutas. En las instrucciones para Linux, copiar solo el valor del token y pegarlo en el prompt oculto de la siguiente orden, dentro de una sesión SSH interactiva en la VM. El archivo queda bajo root con modo 0600. El comando rehúsa sustituir una credencial existente.

   ```bash
   sudo bash -ec 'umask 077; set -C; read -rsp "Token del túnel: " token; echo; test -n "$token"; printf "%s" "$token" > /etc/hv29-tunnel/token'
   sudo systemctl enable --now hv29-tunnel.service
   systemctl is-active hv29-tunnel.service
   ```

   Confirmar **Healthy** en el panel. El conector usa conexiones salientes (7844 UDP o TCP) y métricas en loopback. Si el panel muestra una ruta asociada antes del arranque, detenerse. [Creación del túnel](https://developers.cloudflare.com/tunnel/get-started/)

## Autorización y valores de publicación

Con política probada, reglas guardadas y conector Healthy, solicitar autorización explícita para **una ruta publicada y su CNAME proxied para hospedajevargas.site**. Guardar una ruta desde el panel puede crear DNS de inmediato. [Enrutamiento](https://developers.cloudflare.com/tunnel/concepts/routing/)

Solo tras esa autorización, en **Networking → Tunnels → hv29-demo → Routes → Add route → Published application**, usar los siguientes valores. Revisarlos antes de guardar.

| Campo | Valor |
|---|---|
| Host público y ruta | Dominio `hospedajevargas.site`, Subdomain y Path vacíos |
| Service | HTTPS, `127.0.0.1:8443` |
| TLS → Origin Server Name | `hospedajevargas.site` (SAN del certificado actual) |
| TLS → Certificate Authority Pool | `/etc/hv29-tunnel/origin.pem` |
| Disable TLS certificate verification / No TLS Verify | Desactivado |
| HTTP → HTTP Host Header | `hospedajevargas.site` |
| Access → Protect with Access | Activado, equipo Zero Trust y AUD de la aplicación que usa **Hospedaje Vargas Access** |

El certificado de origen vence el 15/12/2027 UTC. Al rotarlo, actualizar también la copia pública de confianza y repetir la verificación. [TLS de origen](https://developers.cloudflare.com/tunnel/troubleshooting/https-origins/) · [Validación de Access en el conector](https://developers.cloudflare.com/reference-architecture/design-guides/identity-gated-edge/)

## Comprobación externa después de autorizar la ruta

- Sin cookies, probar `/`, `/api/v1/public/rooms` y los dos archivos de la regla 2. Esperar redirección al login de Access o rechazo, incluso tras calentar la caché. Una cuenta excluida debe ser rechazada por Access. Si llega contenido de la demo, detener el conector con `sudo systemctl stop hv29-tunnel` y revisar las políticas antes de reanudar.
- Con una identidad admitida, verificar TLS de borde para el dominio principal, portada y catálogo 200. Antes de iniciar sesión en Hospedaje, `/api/v1/auth/me` debe dar 401. Verificar después login, lectura autorizada y logout desde la interfaz. Comprobar HSTS, cookies Secure y Cache-Control no-store de la API sin copiar tokens ni valores de cookies.
- Desde el mismo punto de presencia y con Access válido, solicitar dos veces el mismo JS o CSS. Para probar elegibilidad usar solo la cookie de Access, sin cookies de Hospedaje ni query; observar `CF-Cache-Status` en la red del navegador y distinguir la caché local. Registrar un HIT únicamente si se observa. Para HTML, CSRF y API privada, esperar DYNAMIC o BYPASS, sin Age creciente ni HIT. Si una respuesta privada se sirve desde caché, detener el conector y corregir las reglas antes de continuar.
- Confirmar `sudo docker ps --format '{{.Names}} {{.Ports}}'` y `ss -lnt` en la VM. Mantener la exposición de Nginx en loopback. En Azure, verificar en solo lectura que las reglas NSG conservan SSH restringido y carecen de permisos de entrada para los servicios.
