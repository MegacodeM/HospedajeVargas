#!/usr/bin/env bash
set -Eeuo pipefail
umask 077
: "${HV_COMPOSE_ENV:?Ruta del archivo externo de Compose requerida}"
: "${HV_COMPOSE_PROJECT:?Proyecto aislado de destino requerido}"
: "${HV_RESTORE_DB:?Nombre nuevo de base de restauración requerido}"
: "${HV_BACKUP_PASSPHRASE_FILE:?Archivo externo de frase de respaldo requerido}"
test -r "$HV_BACKUP_PASSPHRASE_FILE" || { echo 'Frase de respaldo no disponible.' >&2; exit 1; }
command -v gpg >/dev/null || { echo 'Se requiere GnuPG.' >&2; exit 1; }
decrypt() { gpg --no-options --batch --yes --no-symkey-cache --pinentry-mode loopback --passphrase-file "$HV_BACKUP_PASSPHRASE_FILE" --decrypt; }
backup=${1:?Ruta del respaldo requerida}
[[ $HV_RESTORE_DB =~ ^hv_restore_[a-z0-9_]+$ ]] || { echo 'La base de restauración debe comenzar con hv_restore_.' >&2; exit 1; }
[[ $HV_COMPOSE_PROJECT =~ ^[a-z0-9][a-z0-9_-]*$ ]] || { echo 'Proyecto inválido.' >&2; exit 1; }
[[ -f "$backup/manifest.gpg" && -f "$backup/COMPLETE" ]] || { echo 'Respaldo incompleto o formato antiguo no autenticado.' >&2; exit 1; }
work=$(mktemp -d)
cleanup() { rm -f -- "$work/manifest" "$work/database.dump" "$work/files.tar"; rmdir -- "$work"; }
trap cleanup EXIT
decrypt < "$backup/manifest.gpg" > "$work/manifest"
IFS= read -r source_project < "$work/manifest"
[[ $source_project =~ ^[a-z0-9][a-z0-9_-]*$ && $source_project != "$HV_COMPOSE_PROJECT" ]] || { echo 'Origen inválido o igual al destino.' >&2; exit 1; }
(cd "$backup" && tail -n +2 "$work/manifest" | sha256sum -c --strict >/dev/null)
decrypt < "$backup/database.dump.enc" > "$work/database.dump"
decrypt < "$backup/files.tar.enc" > "$work/files.tar"
compose=(docker compose --project-name "$HV_COMPOSE_PROJECT" --env-file "$HV_COMPOSE_ENV" -f docker-compose.t26.yml)
for service in api-1 api-2 nginx migrate; do
  if "${compose[@]}" ps --status running --services | grep -Fxq "$service"; then echo "Servicio destino activo: $service" >&2; exit 1; fi
done
"${compose[@]}" ps --status running --services | grep -Fxq postgres || { echo 'PostgreSQL aislado no está activo.' >&2; exit 1; }
exists=$("${compose[@]}" exec -T postgres sh -ec 'psql -U "$POSTGRES_USER" -d postgres -tAc "SELECT count(*) FROM pg_database WHERE datname=\$\$$1\$\$"' -- "$HV_RESTORE_DB")
[[ $(echo "$exists" | tr -d '[:space:]') = 0 ]] || { echo 'La base destino ya existe.' >&2; exit 1; }
"${compose[@]}" run --rm --no-deps -T --entrypoint sh api-1 -ec 'test -z "$(find /data/media /data/keyring -mindepth 1 -print -quit)"' || { echo 'Los volúmenes destino no están vacíos.' >&2; exit 1; }
start=$(date -u +%s)
"${compose[@]}" exec -T postgres sh -ec 'createdb -U "$POSTGRES_USER" "$1"' -- "$HV_RESTORE_DB"
"${compose[@]}" exec -T postgres sh -ec 'pg_restore -U "$POSTGRES_USER" -d "$1" --exit-on-error' -- "$HV_RESTORE_DB" < "$work/database.dump"
"${compose[@]}" run --rm --no-deps -T --entrypoint tar api-1 -C /data -xf - < "$work/files.tar"
printf 'Restauración terminada en %s segundos; configure conexión y secretos externos del destino antes de iniciar APIs.\n' "$(( $(date -u +%s) - start ))"
