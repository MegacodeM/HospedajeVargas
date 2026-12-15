param([ValidateSet('iniciar','detener','credenciales','estado')][string]$Accion = 'iniciar')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$state = Join-Path $root '.env.hv-demo'
$secretFile = Join-Path $state 'config.dpapi'
$openssl = 'C:\Program Files\Git\usr\bin\openssl.exe'
function Password { return [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(30)).Replace('+','-').Replace('/','_').TrimEnd('=') + 'aA9!' }
function FreePort { $l = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0); $l.Start(); try { $l.LocalEndpoint.Port } finally { $l.Stop() } }
function ReadConfig {
  if (!(Test-Path -LiteralPath $secretFile)) { throw 'No existe la configuración local. Ejecuta primero iniciar.' }
  $secure = (Get-Content -Raw -LiteralPath $secretFile).Trim() | ConvertTo-SecureString
  $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
  try { [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) | ConvertFrom-Json } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
}
function WriteConfig($config) { $json = $config | ConvertTo-Json -Depth 8 -Compress; ConvertTo-SecureString $json -AsPlainText -Force | ConvertFrom-SecureString | Set-Content -LiteralPath $secretFile -Encoding ascii }
function ProcessIsOurs($entry) {
  if (!$entry) { return $false }
  $p = Get-Process -Id $entry.pid -ErrorAction SilentlyContinue
  return $null -ne $p -and $p.StartTime.ToUniversalTime().Ticks -eq [long]$entry.started
}
if ($Accion -eq 'iniciar' -and !(Test-Path -LiteralPath $secretFile)) {
  if (Test-Path -LiteralPath $state) { throw 'La carpeta local existe sin configuración; se conserva sin cambios.' }
  if ((Get-PSDrive C).Free -lt 1GB) { throw 'C: tiene menos de 1 GiB libre.' }
  if (!(Test-Path -LiteralPath $openssl)) { throw 'No se encontró OpenSSL de Git.' }
  New-Item -ItemType Directory -Path $state | Out-Null
  $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
  & icacls $state /inheritance:r /grant:r "*${sid}:(OI)(CI)F" | Out-Null
  if ($LASTEXITCODE -ne 0) { throw 'No se pudo restringir la carpeta local.' }
  $suffix = [guid]::NewGuid().ToString('N').Substring(0,10)
  $config = [pscustomobject]@{ suffix=$suffix; postgres="hv-t24b-pg-$suffix"; redis="hv-t24b-redis-$suffix"; volume="hv-t24b-data-$suffix"; pgPort=(FreePort); redisPort=(FreePort); apiPort=(FreePort); webPort=(FreePort); adminPassword=(Password); receptionistPassword=(Password); housekeepingPassword=(Password); customerPassword=(Password); postgresPassword=(Password); migratorPassword=(Password); runtimePassword=(Password); redisPassword=(Password); certPassword=(Password); throttle=[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32)); initialized=$false; seeded=$false; api=$null; web=$null }
  WriteConfig $config
  New-Item -ItemType Directory -Path (Join-Path $state 'keys'),(Join-Path $state 'media'),(Join-Path $state 'logs') | Out-Null
  $env:HV_T24B_CERT_PASSWORD = $config.certPassword
  & $openssl req -x509 -newkey rsa:2048 -nodes -keyout (Join-Path $state 'server.key') -out (Join-Path $state 'server.pem') -days 365 -subj '/CN=localhost' -addext 'subjectAltName=DNS:localhost,IP:127.0.0.1' -addext 'basicConstraints=critical,CA:FALSE' -addext 'extendedKeyUsage=serverAuth' 2>$null
  if ($LASTEXITCODE -ne 0) { throw 'No se pudo generar el certificado local.' }
  & $openssl pkcs12 -export -out (Join-Path $state 'server.pfx') -inkey (Join-Path $state 'server.key') -in (Join-Path $state 'server.pem') -passout 'env:HV_T24B_CERT_PASSWORD' 2>$null
  if ($LASTEXITCODE -ne 0) { throw 'No se pudo generar el certificado PFX.' }
  Remove-Item Env:HV_T24B_CERT_PASSWORD -ErrorAction SilentlyContinue
}
$config = ReadConfig
if (!$config.PSObject.Properties['viewerPassword']) { $config | Add-Member -NotePropertyName viewerPassword -NotePropertyValue (Password); WriteConfig $config }
if ($Accion -eq 'credenciales') {
  [pscustomobject]@{ Rol='ADMIN'; Correo='admin@demo.test'; Contraseña=$config.adminPassword },[pscustomobject]@{ Rol='RECEPTIONIST'; Correo='recepcion@demo.test'; Contraseña=$config.receptionistPassword },[pscustomobject]@{ Rol='HOUSEKEEPING'; Correo='limpieza@demo.test'; Contraseña=$config.housekeepingPassword },[pscustomobject]@{ Rol='CUSTOMER'; Correo='cliente@demo.test'; Contraseña=$config.customerPassword },[pscustomobject]@{ Rol='PostgreSQL solo lectura'; Correo='hv_demo_viewer'; Contraseña=$config.viewerPassword } | Format-List
  return
}
if ($Accion -eq 'detener') {
  foreach ($entry in @($config.web,$config.api)) { if (ProcessIsOurs $entry) { Stop-Process -Id $entry.pid } }
  foreach ($name in @($config.postgres,$config.redis)) { & docker stop $name | Out-Null; if ($LASTEXITCODE -ne 0) { Write-Warning "No se pudo detener $name." } }
  $config.web=$null; $config.api=$null; WriteConfig $config
  Write-Host 'Servicios detenidos; datos persistentes conservados.'; return
}
if ($Accion -eq 'estado') {
  Write-Host "Portal: https://127.0.0.1:$($config.webPort)/"
  Write-Host "Backend: https://127.0.0.1:$($config.apiPort)/health/ready"
  Write-Host "PostgreSQL: 127.0.0.1:$($config.pgPort), hv_academic_local, hv_demo_viewer (solo lectura)"
  Write-Host "Procesos: backend=$(ProcessIsOurs $config.api), frontend=$(ProcessIsOurs $config.web)"
  & docker ps --filter "name=$($config.postgres)" --filter "name=$($config.redis)" --format '{{.Names}} {{.Status}}'
  return
}
if (ProcessIsOurs $config.api -or ProcessIsOurs $config.web) { throw 'Los procesos de demostración ya están activos; usa estado.' }
foreach ($pair in @(@($config.postgres,'postgres'),@($config.redis,'redis'))) {
  $existing = & docker ps -a --filter "name=^/$($pair[0])$" --format '{{.Names}}'
  if ($existing) {
    $label = & docker inspect --format '{{index .Config.Labels "hv.t24b"}}' $pair[0]
    if ($label -ne $config.suffix) { throw 'El nombre de contenedor pertenece a otro recurso.' }
    & docker start $pair[0] | Out-Null; if ($LASTEXITCODE -ne 0) { throw 'No se pudo iniciar el contenedor existente.' }
  } elseif ($pair[1] -eq 'postgres') {
    $init = Join-Path $root 'database\postgresql\init\01-roles-schemas.sql'
    & docker run -d --name $config.postgres --label "hv.t24b=$($config.suffix)" -p "127.0.0.1:$($config.pgPort):5432" --mount "type=volume,source=$($config.volume),target=/var/lib/postgresql" --mount "type=bind,source=$init,target=/docker-entrypoint-initdb.d/01-roles-schemas.sql,readonly" -e 'POSTGRES_USER=hv_admin' -e "POSTGRES_PASSWORD=$($config.postgresPassword)" -e 'POSTGRES_DB=hv_academic_local' -e "HV_MIGRATOR_PASSWORD=$($config.migratorPassword)" -e "HV_RUNTIME_PASSWORD=$($config.runtimePassword)" postgres:18.1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo crear PostgreSQL de demostración.' }
  } else {
    & docker run -d --name $config.redis --label "hv.t24b=$($config.suffix)" -p "127.0.0.1:$($config.redisPort):6379" redis:8.2.3 redis-server --requirepass $config.redisPassword | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo crear Redis de demostración.' }
  }
}
for ($i=0; $i -lt 120; $i++) { & docker exec $config.postgres pg_isready -U hv_admin -d hv_academic_local 2>$null | Out-Null; if ($LASTEXITCODE -eq 0) { break }; Start-Sleep -Milliseconds 500 }
if ($LASTEXITCODE -ne 0) { throw 'PostgreSQL no estuvo listo.' }
$dll = Join-Path $root 'backend\src\HospedajeVargas.Api\bin\Debug\net10.0\HospedajeVargas.Api.dll'
if (!(Test-Path -LiteralPath $dll)) { throw 'Compila primero el backend.' }
$env:ConnectionStrings__Database = "Host=127.0.0.1;Port=$($config.pgPort);Database=hv_academic_local;Username=hv_runtime;Password=$($config.runtimePassword)"
$env:ConnectionStrings__Migrator = "Host=127.0.0.1;Port=$($config.pgPort);Database=hv_academic_local;Username=hv_migrator;Password=$($config.migratorPassword)"
$env:ASPNETCORE_URLS = "https://127.0.0.1:$($config.apiPort)"
$env:Kestrel__Certificates__Default__Path = Join-Path $state 'server.pfx'; $env:Kestrel__Certificates__Default__Password = $config.certPassword
$env:DataProtection__KeyDirectory = Join-Path $state 'keys'; $env:DataProtection__CertificatePath = Join-Path $state 'server.pfx'; $env:DataProtection__CertificatePassword = $config.certPassword
$env:Website__MediaDirectory = Join-Path $state 'media'; $env:Identity__ThrottleKey = $config.throttle; $env:Billing__AcademicDemoEnabled = 'true'
if (!$config.initialized) {
  & dotnet $dll --migrate | Out-Null; if ($LASTEXITCODE -ne 0) { throw 'Fallaron las migraciones; se conserva la base para diagnóstico.' }
  # PostgreSQL exige UPDATE en al menos una columna para SELECT FOR UPDATE.
  # El trigger de inmutabilidad existente sigue rechazando toda actualización.
  'GRANT UPDATE(id) ON billing.payment_attempts TO hv_runtime;' | & docker exec -i $config.postgres psql -U hv_admin -d hv_academic_local -v ON_ERROR_STOP=1 | Out-Null
  if ($LASTEXITCODE -ne 0) { throw 'No se pudo configurar el permiso mínimo de bloqueo de pagos.' }
  $sql = Get-Content -Raw -LiteralPath (Join-Path $root 'backend\src\HospedajeVargas.Api\Orchestration\AcademicPolicyFixture.sql')
  $sql | & docker exec -i $config.postgres psql -U hv_admin -d hv_academic_local -v ON_ERROR_STOP=1 | Out-Null
  if ($LASTEXITCODE -ne 0) { throw 'Falló la política académica.' }
  $env:Identity__Bootstrap__Name='Administrador de demostración'; $env:Identity__Bootstrap__Email='admin@demo.test'; $env:Identity__Bootstrap__Password=$config.adminPassword
  & dotnet $dll --bootstrap-admin | Out-Null; if ($LASTEXITCODE -ne 0) { throw 'Falló la creación del administrador.' }
  Remove-Item Env:Identity__Bootstrap__Password -ErrorAction SilentlyContinue
  $config.initialized=$true; WriteConfig $config
}
$viewerSql = @'
\getenv viewer_password HV_T24B_VIEW_PASSWORD
SELECT format('CREATE ROLE hv_demo_viewer LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS PASSWORD %L', :'viewer_password') WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname='hv_demo_viewer') \gexec
GRANT CONNECT ON DATABASE hv_academic_local TO hv_demo_viewer;
GRANT USAGE ON SCHEMA identity,rooms,reservations,billing,notifications,reporting,website TO hv_demo_viewer;
GRANT SELECT ON ALL TABLES IN SCHEMA identity,rooms,reservations,billing,notifications,reporting,website TO hv_demo_viewer;
'@
$viewerSql | & docker exec -i -e "HV_T24B_VIEW_PASSWORD=$($config.viewerPassword)" $config.postgres psql -U hv_admin -d hv_academic_local -v ON_ERROR_STOP=1 | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'No se pudo preparar el usuario de consulta.' }
$runId=[guid]::NewGuid().ToString('N').Substring(0,10)
$api = Start-Process dotnet -ArgumentList @($dll) -WorkingDirectory (Join-Path $root 'backend') -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $state "logs\api-$runId.out") -RedirectStandardError (Join-Path $state "logs\api-$runId.err")
$config.api=[pscustomobject]@{pid=$api.Id;started=$api.StartTime.ToUniversalTime().Ticks}; WriteConfig $config
for ($i=0; $i -lt 120; $i++) { if ($api.HasExited) { throw 'El backend terminó durante el arranque; revisa los logs locales.' }; try { $health=Invoke-RestMethod -Uri "https://127.0.0.1:$($config.apiPort)/health/ready" -SkipCertificateCheck -TimeoutSec 3; break } catch { Start-Sleep -Milliseconds 500 } }
if (!$health) { throw 'El backend no estuvo listo.' }
$env:HV_HTTPS_CERT = Join-Path $state 'server.pem'; $env:HV_HTTPS_KEY = Join-Path $state 'server.key'; $env:HV_BACKEND_CA = Join-Path $state 'server.pem'; $env:HV_BACKEND_URL = "https://127.0.0.1:$($config.apiPort)"
$vite = Join-Path $root 'frontend\node_modules\vite\bin\vite.js'
$web = Start-Process node -ArgumentList @($vite,'--host','127.0.0.1','--port',"$($config.webPort)",'--strictPort') -WorkingDirectory (Join-Path $root 'frontend') -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $state "logs\web-$runId.out") -RedirectStandardError (Join-Path $state "logs\web-$runId.err")
$config.web=[pscustomobject]@{pid=$web.Id;started=$web.StartTime.ToUniversalTime().Ticks}; WriteConfig $config
for ($i=0; $i -lt 120; $i++) { if ($web.HasExited) { throw 'El frontend terminó durante el arranque; revisa los logs locales.' }; try { $response=Invoke-WebRequest -Uri "https://127.0.0.1:$($config.webPort)/" -SkipCertificateCheck -TimeoutSec 3; break } catch { Start-Sleep -Milliseconds 500 } }
if (!$response) { throw 'El frontend no estuvo listo.' }
Write-Host "Portal: https://127.0.0.1:$($config.webPort)/"
Write-Host "Backend: https://127.0.0.1:$($config.apiPort)/health/ready"
Write-Host 'Para mostrar las credenciales locales: pwsh -NoProfile -File .\scripts\t24b-demo.ps1 credenciales'
