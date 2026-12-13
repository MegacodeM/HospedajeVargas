#!/usr/bin/env bash
set -Eeuo pipefail
umask 077
mkdir -p .t26-local
passfile=".t26-local/crypto-fixture-$(date +%s)-$$"
printf '%s\n' 'synthetic-phrase-not-a-secret' > "$passfile"
result=$(printf '%s' 'archivo sintetico' | openssl enc -aes-256-cbc -salt -pbkdf2 -iter 310000 -pass "file:$passfile" | openssl enc -d -aes-256-cbc -pbkdf2 -iter 310000 -pass "file:$passfile")
[[ "$result" = 'archivo sintetico' ]] || { echo 'La prueba criptográfica local falló.' >&2; exit 1; }
printf 'Cifrado/descifrado con frase sintética: correcto; no sustituye backup/restore real ni autenticación criptográfica.\n'
