#!/bin/sh
set -eu
if [ "${1:-}" = "--migrate" ]; then
  test -n "${ConnectionStrings__Migrator:-}" || { echo 'Falta conexion del migrador.' >&2; exit 1; }
  exec dotnet HospedajeVargas.Api.dll --migrate
fi
if [ "${1:-}" = "--bootstrap-admin" ] && [ "$#" -eq 1 ]; then
  test -n "${ConnectionStrings__Database:-}" || { echo 'Falta conexion de ejecucion.' >&2; exit 1; }
  exec dotnet HospedajeVargas.Api.dll --bootstrap-admin
fi
test "$#" -eq 0 || { echo 'Argumento no admitido.' >&2; exit 1; }
test -n "${ConnectionStrings__Database:-}" || { echo 'Falta conexion de ejecucion.' >&2; exit 1; }
test -n "${DataProtection__CertificatePassword:-}" || { echo 'Falta contrasena de Data Protection.' >&2; exit 1; }
test -n "${Identity__ThrottleKey:-}" || { echo 'Falta clave de control de autenticacion.' >&2; exit 1; }
printf '%s' "$Identity__ThrottleKey" | base64 -d >/dev/null 2>&1 || { echo 'Clave de control invalida.' >&2; exit 1; }
key_bytes=$(printf '%s' "$Identity__ThrottleKey" | base64 -d | wc -c)
test "$key_bytes" -ge 32 || { echo 'Clave de control demasiado corta.' >&2; exit 1; }
test -s "${DataProtection__CertificatePath:-/missing}" || { echo 'Falta certificado de Data Protection.' >&2; exit 1; }
test -d "${DataProtection__KeyDirectory:-/missing}" && test -w "$DataProtection__KeyDirectory" || { echo 'Keyring no escribible.' >&2; exit 1; }
test -d "${Website__MediaDirectory:-/missing}" && test -w "$Website__MediaDirectory" || { echo 'Media no escribible.' >&2; exit 1; }
exec dotnet HospedajeVargas.Api.dll
