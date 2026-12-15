#!/usr/bin/env bash
set -Eeuo pipefail
fixture=".t26-local/entrypoint-test-$(date +%s)-$$"
mkdir -p "$fixture/bin" "$fixture/media" "$fixture/keyring"
printf 'synthetic' > "$fixture/test.pfx"
printf '#!/bin/sh\nprintf "%%s\\n" "$*"\n' > "$fixture/bin/dotnet"
chmod +x "$fixture/bin/dotnet"
key=$(printf '01234567890123456789012345678901' | base64 | tr -d '\r\n')
run() { env -i PATH="$fixture/bin:$PATH" "$@" sh backend/docker-entrypoint.sh; }
if run > /dev/null 2>&1; then echo 'Aceptó configuración ausente.' >&2; exit 1; fi
if run ConnectionStrings__Database=fixture DataProtection__CertificatePassword=fixture Identity__ThrottleKey=invalid > /dev/null 2>&1; then echo 'Aceptó clave inválida.' >&2; exit 1; fi
if run ConnectionStrings__Database=fixture DataProtection__CertificatePassword=fixture Identity__ThrottleKey="$key" DataProtection__CertificatePath="$fixture/no-existe.pfx" > /dev/null 2>&1; then echo 'Aceptó PFX ausente.' >&2; exit 1; fi
if env -i PATH="$fixture/bin:$PATH" sh backend/docker-entrypoint.sh --migrate > /dev/null 2>&1; then echo 'Aceptó migrador sin conexión.' >&2; exit 1; fi
migrate=$(env -i PATH="$fixture/bin:$PATH" ConnectionStrings__Migrator=fixture sh backend/docker-entrypoint.sh --migrate)
[[ "$migrate" = 'HospedajeVargas.Api.dll --migrate' ]] || { echo 'No se invocó el migrador esperado.' >&2; exit 1; }
if env -i PATH="$fixture/bin:$PATH" sh backend/docker-entrypoint.sh --bootstrap-admin > /dev/null 2>&1; then echo 'Aceptó bootstrap sin conexión.' >&2; exit 1; fi
bootstrap=$(env -i PATH="$fixture/bin:$PATH" ConnectionStrings__Database=fixture sh backend/docker-entrypoint.sh --bootstrap-admin)
[[ "$bootstrap" = 'HospedajeVargas.Api.dll --bootstrap-admin' ]] || { echo 'No se invocó el bootstrap esperado.' >&2; exit 1; }
if env -i PATH="$fixture/bin:$PATH" ConnectionStrings__Database=fixture sh backend/docker-entrypoint.sh --bootstrap-admin extra > /dev/null 2>&1; then echo 'Aceptó argumentos adicionales.' >&2; exit 1; fi
result=$(run ConnectionStrings__Database=fixture DataProtection__CertificatePassword=fixture Identity__ThrottleKey="$key" DataProtection__CertificatePath="$fixture/test.pfx" DataProtection__KeyDirectory="$fixture/keyring" Website__MediaDirectory="$fixture/media")
[[ "$result" = 'HospedajeVargas.Api.dll' ]] || { echo 'No se invocó el host esperado.' >&2; exit 1; }
printf 'Entrypoint: rechazos y encaminamiento de host, migrador y bootstrap verificados con fixtures. No verifica PostgreSQL ni criptografía PFX real.\n'
