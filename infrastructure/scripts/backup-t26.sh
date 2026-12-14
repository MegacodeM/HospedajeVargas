#!/usr/bin/env bash
set -Eeuo pipefail
umask 077
: "${HV_COMPOSE_ENV:?Ruta del archivo externo de Compose requerida}"
: "${HV_BACKUP_DIR:?Directorio externo de respaldos requerido}"
: "${HV_COMPOSE_PROJECT:?Nombre del proyecto de origen requerido}"
: "${HV_POSTGRES_ENV_FILE:?}" "${HV_MIGRATOR_ENV_FILE:?}" "${HV_RUNTIME_ENV_FILE:?}"
: "${HV_DP_PFX_PATH:?}" "${HV_TLS_CERT_PATH:?}" "${HV_TLS_KEY_PATH:?}"
: "${HV_BACKUP_PASSPHRASE_FILE:?Archivo externo de frase de respaldo requerido}"
test -r "$HV_BACKUP_PASSPHRASE_FILE" && test "$(wc -c < "$HV_BACKUP_PASSPHRASE_FILE")" -ge 16 || { echo 'Frase de respaldo no disponible o demasiado corta.' >&2; exit 1; }
command -v gpg >/dev/null || { echo 'Se requiere GnuPG.' >&2; exit 1; }
encrypt() { gpg --no-options --batch --yes --no-symkey-cache --pinentry-mode loopback --passphrase-file "$HV_BACKUP_PASSPHRASE_FILE" --cipher-algo AES256 --s2k-digest-algo SHA256 --s2k-count 65011712 --compress-algo none --symmetric; }
[[ $HV_BACKUP_DIR = /* ]] || { echo 'El destino debe ser absoluto.' >&2; exit 1; }
[[ $HV_COMPOSE_PROJECT =~ ^[a-z0-9][a-z0-9_-]*$ ]] || { echo 'Proyecto inválido.' >&2; exit 1; }
docker_root=$(docker info --format '{{.DockerRootDir}}')
[[ $docker_root = /* ]] || { echo 'No se pudo determinar la raíz Docker.' >&2; exit 1; }
backup_root=$(realpath -m "$HV_BACKUP_DIR")
docker_root=$(realpath -m "$docker_root")
case "$backup_root/" in "$docker_root/"*) echo 'El respaldo debe estar fuera de la raíz Docker.' >&2; exit 1;; esac
compose=(docker compose --project-name "$HV_COMPOSE_PROJECT" --env-file "$HV_COMPOSE_ENV" -f docker-compose.t26.yml)
for service in postgres redis api-1 api-2 nginx; do
  "${compose[@]}" ps --status running --services | grep -Fxq "$service" || { echo "Servicio no activo: $service" >&2; exit 1; }
done
if "${compose[@]}" ps --status running --services | grep -Fxq migrate; then echo 'Migrador activo; no iniciar respaldo.' >&2; exit 1; fi
mkdir -p -- "$HV_BACKUP_DIR"
backup="$HV_BACKUP_DIR/hv-$(date -u +%Y%m%dT%H%M%SZ)-$(openssl rand -hex 4)"
mkdir -m 700 -- "$backup"
start=$(date -u +%s)
resume() {
  local result=$? service container failed=0
  trap - EXIT
  for service in api-1 api-2 nginx; do
    container=$("${compose[@]}" ps -a -q "$service") || container=''
    if [[ -z $container ]] || ! docker start "$container" >/dev/null; then
      echo "No se pudo reanudar $service; revisar manualmente." >&2
      failed=1
    fi
  done
  if (( failed != 0 && result == 0 )); then result=1; fi
  exit "$result"
}
trap resume EXIT
"${compose[@]}" stop nginx api-1 api-2 >/dev/null
"${compose[@]}" exec -T postgres sh -ec 'exec pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Fc' | encrypt > "$backup/database.dump.enc"
"${compose[@]}" run --rm --no-deps -T --entrypoint tar api-1 -C /data -cf - media keyring | encrypt > "$backup/files.tar.enc"
encrypt < "$HV_POSTGRES_ENV_FILE" > "$backup/postgres.env.enc"
encrypt < "$HV_MIGRATOR_ENV_FILE" > "$backup/migrator.env.enc"
encrypt < "$HV_RUNTIME_ENV_FILE" > "$backup/runtime.env.enc"
encrypt < "$HV_DP_PFX_PATH" > "$backup/dataprotection.pfx.enc"
encrypt < "$HV_TLS_CERT_PATH" > "$backup/tls.crt.enc"
encrypt < "$HV_TLS_KEY_PATH" > "$backup/tls.key.enc"
encrypt < "$HV_COMPOSE_ENV" > "$backup/compose.env.enc"
encrypt < docker-compose.t26.yml > "$backup/docker-compose.t26.yml.enc"
encrypt < infrastructure/nginx/nginx.conf > "$backup/nginx.conf.enc"
test -s "$backup/database.dump.enc" && test -s "$backup/files.tar.enc"
{ printf '%s\n' "$HV_COMPOSE_PROJECT"; (cd "$backup" && sha256sum -- *.enc); } | encrypt > "$backup/manifest.gpg"
printf 'created_utc=%s\nduration_seconds=%s\n' "$(date -u +%FT%TZ)" "$(( $(date -u +%s) - start ))" > "$backup/metrics.txt"
printf 'complete\n' > "$backup/COMPLETE"
printf 'Respaldo creado en %s\n' "$backup"
