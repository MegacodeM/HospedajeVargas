$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$secure = (Get-Content -Raw -LiteralPath (Join-Path $root '.env.hv-demo\config.dpapi')).Trim() | ConvertTo-SecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try { $cfg = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) | ConvertFrom-Json } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
$api = "https://127.0.0.1:$($cfg.apiPort)"
$web = "https://127.0.0.1:$($cfg.webPort)"
$null = Invoke-RestMethod -Uri "$api/health/ready" -SkipCertificateCheck
$portalResponse = Invoke-WebRequest -Uri "$web/" -SkipCertificateCheck
if ($portalResponse.StatusCode -ne 200 -or $portalResponse.Content -notmatch 'id="root"') { throw 'El frontend no respondió como se esperaba.' }
$catalog = Invoke-RestMethod -Uri "$web/api/v1/public/rooms?page=1&pageSize=50" -SkipCertificateCheck
if ($catalog.total -ne 25 -or !$catalog.items[0].photo.url) { throw 'El catálogo o su imagen no están disponibles.' }
$image = Invoke-WebRequest -Uri "$web$($catalog.items[0].photo.url)" -SkipCertificateCheck
if ($image.StatusCode -ne 200 -or $image.Headers['Content-Type'] -notmatch '^image/') { throw 'La imagen publicada no responde.' }
foreach ($account in @(
  @{ email='admin@demo.test'; password=$cfg.adminPassword; role='ADMIN' },
  @{ email='recepcion@demo.test'; password=$cfg.receptionistPassword; role='RECEPTIONIST' },
  @{ email='limpieza@demo.test'; password=$cfg.housekeepingPassword; role='HOUSEKEEPING' },
  @{ email='cliente@demo.test'; password=$cfg.customerPassword; role='CUSTOMER' }
)) {
  $session=[Microsoft.PowerShell.Commands.WebRequestSession]::new()
  $csrf=(Invoke-RestMethod -Uri "$api/api/v1/auth/csrf" -WebSession $session -SkipCertificateCheck).requestToken
  $body=@{email=$account.email;password=$account.password;returnPath='/'} | ConvertTo-Json -Compress
  $result=Invoke-RestMethod -Uri "$api/api/v1/auth/login" -Method Post -WebSession $session -Headers @{'X-CSRF-TOKEN'=$csrf} -ContentType 'application/json' -Body $body -SkipCertificateCheck
  if ($result.user.role -ne $account.role) { throw "No se verificó el rol $($account.role)." }
  if ($account.role -eq 'ADMIN') {
    $local=[TimeZoneInfo]::ConvertTime([DateTimeOffset]::UtcNow,[TimeZoneInfo]::FindSystemTimeZoneById('America/Lima')).Date
    $from=$local.AddDays(-7).ToString('yyyy-MM-dd'); $closedTo=$local.ToString('yyyy-MM-dd'); $to=$local.AddDays(1).ToString('yyyy-MM-dd')
    $null=Invoke-RestMethod -Uri "$api/api/v1/admin/reports/occupancy?from=$from&to=$closedTo" -WebSession $session -SkipCertificateCheck
    $null=Invoke-RestMethod -Uri "$api/api/v1/admin/reports/revenue?from=$from&to=$to" -WebSession $session -SkipCertificateCheck
    Write-Host 'Consultas de reportes ADMIN: OK'
  }
  Write-Host "Inicio de sesión $($account.role): OK"
}
$pong = & docker exec $cfg.redis redis-cli --no-auth-warning -a $cfg.redisPassword ping
if ($LASTEXITCODE -ne 0 -or $pong -ne 'PONG') { throw 'Redis no respondió.' }
$query = "BEGIN; SELECT id FROM billing.payment_attempts LIMIT 1 FOR UPDATE; ROLLBACK;"
$null = $query | & docker exec -i -e "PGPASSWORD=$($cfg.runtimePassword)" $cfg.postgres psql -h 127.0.0.1 -U hv_runtime -d hv_academic_local -v ON_ERROR_STOP=1
if ($LASTEXITCODE -ne 0) { throw 'El rol de ejecución no pudo adquirir el bloqueo de pagos.' }
$update = "UPDATE billing.payment_attempts SET id=id WHERE id=(SELECT id FROM billing.payment_attempts LIMIT 1);"
$oldPreference=$ErrorActionPreference; $ErrorActionPreference='Continue'
try { $message=($update | & docker exec -i -e "PGPASSWORD=$($cfg.runtimePassword)" $cfg.postgres psql -h 127.0.0.1 -U hv_runtime -d hv_academic_local -v ON_ERROR_STOP=1 2>&1 | Out-String); $code=$LASTEXITCODE } finally { $ErrorActionPreference=$oldPreference }
if ($code -eq 0 -or $message -notmatch 'payment history is immutable') { throw 'No se confirmó el bloqueo de cambios en el historial de pagos.' }
Write-Host 'HTTPS, backend, frontend, catálogo, imagen, PostgreSQL, Redis y cuatro roles: OK.'
Write-Host 'Bloqueo de pago permitido e inmutabilidad de historial conservada: OK.'
