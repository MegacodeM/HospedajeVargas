#!/usr/bin/env bash
set -Eeuo pipefail
umask 077
fixture="$(pwd)/.t26-local/backup-test-$(date +%s)-$$"
mkdir -p "$fixture/bin" "$fixture/backups"
export HV_TEST_FIXTURE="$fixture" FAKE_MODE=source
cat > "$fixture/bin/docker" <<'MOCK'
#!/usr/bin/env bash
set -Eeuo pipefail
args="$*"
case "$args" in
  'info --format '* ) printf '/var/lib/docker\n' ;;
  *'ps --status running --services'*) if [[ $FAKE_MODE = source ]]; then printf 'postgres\nredis\napi-1\napi-2\nnginx\n'; else printf 'postgres\n'; fi ;;
  *'pg_dump'*) printf 'synthetic-database' ;;
  *'SELECT count(*) FROM pg_database'*) printf '0\n' ;;
  *'createdb'*) : ;;
  *'pg_restore'*) cat > "$HV_TEST_FIXTURE/restored-db" ;;
  *'--entrypoint tar'*'-cf -'*) printf 'synthetic-media-and-keyring' ;;
  *'--entrypoint tar'*'-xf -'*) cat > "$HV_TEST_FIXTURE/restored-files" ;;
  *'--entrypoint sh'*) : ;;
  *' stop '*|*' start '*) : ;;
  *) echo 'Comando simulado no previsto.' >&2; exit 1 ;;
esac
MOCK
chmod +x "$fixture/bin/docker"
export PATH="$fixture/bin:$PATH"
export HV_BACKUP_DIR="$fixture/backups" HV_COMPOSE_PROJECT=hvsource HV_RESTORE_DB=hv_restore_test
export HV_COMPOSE_ENV="$fixture/compose.env" HV_POSTGRES_ENV_FILE="$fixture/postgres.env" HV_MIGRATOR_ENV_FILE="$fixture/migrator.env" HV_RUNTIME_ENV_FILE="$fixture/runtime.env"
export HV_DP_PFX_PATH="$fixture/pfx" HV_TLS_CERT_PATH="$fixture/cert" HV_TLS_KEY_PATH="$fixture/key" HV_BACKUP_PASSPHRASE_FILE="$fixture/passphrase"
printf '%s\n' 'synthetic-phrase-not-a-secret' > "$HV_BACKUP_PASSPHRASE_FILE"
if command -v cygpath >/dev/null 2>&1; then HV_BACKUP_PASSPHRASE_FILE=$(cygpath -m "$HV_BACKUP_PASSPHRASE_FILE"); export HV_BACKUP_PASSPHRASE_FILE; fi
for f in "$HV_COMPOSE_ENV" "$HV_POSTGRES_ENV_FILE" "$HV_MIGRATOR_ENV_FILE" "$HV_RUNTIME_ENV_FILE" "$HV_DP_PFX_PATH" "$HV_TLS_CERT_PATH" "$HV_TLS_KEY_PATH"; do printf '%s\n' 'synthetic-config' > "$f"; done
bash infrastructure/scripts/backup-t26.sh > "$fixture/backup-log"
backup=$(find "$HV_BACKUP_DIR" -mindepth 1 -maxdepth 1 -type d -print -quit)
test -s "$backup/database.dump.enc" && test -s "$backup/files.tar.enc" && test -s "$backup/SHA256SUMS"
if grep -q 'synthetic-database' "$backup/database.dump.enc"; then echo 'Copia sin cifrar.' >&2; exit 1; fi
if bash infrastructure/scripts/restore-t26.sh "$backup" > /dev/null 2>&1; then echo 'Se aceptó el mismo proyecto para restauración.' >&2; exit 1; fi
export HV_COMPOSE_PROJECT=hvdestination FAKE_MODE=destination
bash infrastructure/scripts/restore-t26.sh "$backup" > "$fixture/restore-log"
[[ $(cat "$fixture/restored-db") = 'synthetic-database' ]]
[[ $(cat "$fixture/restored-files") = 'synthetic-media-and-keyring' ]]
printf 'Orquestación simulada: cifrado, verificación, rechazo de origen y restauración de flujos 1/1. No es un restore real.\n'
