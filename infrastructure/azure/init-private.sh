#!/usr/bin/env bash
# Primera instalación aislada. Ejecutar como root desde la release construida.
set -Eeuo pipefail
umask 077
tag=${1:?Etiqueta de ambas imágenes}
[[ $tag =~ ^[0-9a-f]+$ && $EUID == 0 ]]
dir=/etc/hv29-private
project=hv29private
db=hv29_academic
docker image inspect "hv-api:$tag" "hv-web:$tag" >/dev/null
[[ -z $(docker ps -aq --filter "label=com.docker.compose.project=$project") ]]
for volume in postgres_data media_data keyring_data; do
  if docker volume inspect "${project}_$volume" >/dev/null 2>&1; then exit 1; fi
done
mkdir -m 700 "$dir"
random() { openssl rand -hex 32; }
pg=$(random)
mig=$(random)
run=$(random)
pfx=$(random)
printf 'POSTGRES_USER=hv_owner\nPOSTGRES_DB=%s\nPOSTGRES_PASSWORD=%s\nHV_MIGRATOR_PASSWORD=%s\nHV_RUNTIME_PASSWORD=%s\n' "$db" "$pg" "$mig" "$run" > "$dir/postgres.env"
printf 'ConnectionStrings__Migrator=Host=postgres;Database=%s;Username=hv_migrator;Password=%s;Maximum Pool Size=4\n' "$db" "$mig" > "$dir/migrator.env"
printf 'ConnectionStrings__Database=Host=postgres;Database=%s;Username=hv_runtime;Password=%s;Maximum Pool Size=15\nConnectionStrings__Redis=redis:6379\nIdentity__ThrottleKey=%s\nDataProtection__CertificatePassword=%s\nBilling__AcademicDemoEnabled=true\n' "$db" "$run" "$(openssl rand -base64 32)" "$pfx" > "$dir/runtime.env"
random > "$dir/backup.pass"
printf 'Identity__Bootstrap__Name="Administrador académico"\nIdentity__Bootstrap__Email=admin@example.test\nIdentity__Bootstrap__Password=Aa1!%s\n' "$(random)" > "$dir/bootstrap.env"
openssl req -x509 -newkey rsa:3072 -nodes -days 365 -subj /CN=localhost -addext 'subjectAltName=DNS:localhost,DNS:hospedajevargas.site,IP:127.0.0.1' -keyout "$dir/tls.key" -out "$dir/tls.crt" 2>/dev/null
openssl req -x509 -newkey rsa:3072 -nodes -days 365 -subj /CN=hv29-keyring -keyout "$dir/dp.key" -out "$dir/dp.crt" 2>/dev/null
openssl pkcs12 -export -inkey "$dir/dp.key" -in "$dir/dp.crt" -passout fd:3 3<<<"$pfx" -out "$dir/dp.pfx"
uid=$(docker run --rm --network none --entrypoint id "hv-api:$tag" -u)
chown "$uid" "$dir/dp.pfx"
cat > "$dir/compose.env" <<EOF
HV_COMPOSE_PROJECT=$project
HV_API_IMAGE=hv-api:$tag
HV_WEB_IMAGE=hv-web:$tag
HV_POSTGRES_ENV_FILE=$dir/postgres.env
HV_MIGRATOR_ENV_FILE=$dir/migrator.env
HV_RUNTIME_ENV_FILE=$dir/runtime.env
HV_DP_PFX_PATH=$dir/dp.pfx
HV_TLS_CERT_PATH=$dir/tls.crt
HV_TLS_KEY_PATH=$dir/tls.key
HV_COMPOSE_ENV=$dir/compose.env
HV_BACKUP_DIR=/var/backups/hv29private
HV_BACKUP_PASSPHRASE_FILE=$dir/backup.pass
EOF
dc=(docker compose --env-file "$dir/compose.env" -f docker-compose.t26.yml -f infrastructure/azure/private.yml)
"${dc[@]}" config --quiet
"${dc[@]}" up -d --wait postgres redis
"${dc[@]}" up --no-deps --exit-code-from migrate migrate
set -a
source "$dir/bootstrap.env"
set +a
for attempt in 1 2; do
  "${dc[@]}" run --rm --no-deps -T -e Identity__Bootstrap__Name -e Identity__Bootstrap__Email -e Identity__Bootstrap__Password api-1 --bootstrap-admin
done
sql=("${dc[@]}" exec -T postgres psql -X -v ON_ERROR_STOP=1 -U hv_owner -d "$db")
count=$("${sql[@]}" -Atc "select count(*) from identity.user_roles ur join identity.roles r on ur.role_id=r.id where r.name='ADMIN'")
[[ $count == 1 ]]
audit=$("${sql[@]}" -Atc "select count(*) from reporting.audit_entries where action='IDENTITY_STAFF_CREATE' and outcome='SUCCESS'")
[[ $audit == 1 ]]
policy=backend/src/HospedajeVargas.Api/Orchestration/AcademicPolicyFixture.sql
grep -Fq "current_database() <> 'hv_academic_local'" "$policy"
sed "s/current_database() <> 'hv_academic_local'/current_database() <> '$db'/" "$policy" | "${sql[@]}"
"${dc[@]}" up -d --wait --wait-timeout 150 --no-deps api-1 api-2
"${dc[@]}" up -d --wait --wait-timeout 90 --no-deps nginx
curl -fsS --cacert "$dir/tls.crt" https://localhost:8443/ -o /dev/null
