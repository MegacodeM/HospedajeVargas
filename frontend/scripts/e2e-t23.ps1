param([switch]$FlujoLimpieza)
$ErrorActionPreference = 'Stop'
$frontend = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$root = (Resolve-Path (Join-Path $frontend '..')).Path
$tempRoot = Join-Path $frontend '.t19-temp'
$run = Join-Path $tempRoot ('run-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $run | Out-Null
$env:TEMP = $run; $env:TMP = $run
$env:PLAYWRIGHT_BROWSERS_PATH = Join-Path $tempRoot 'browsers'
$env:LOCALAPPDATA = Join-Path $run 'browser-local'
New-Item -ItemType Directory -Force -Path $env:LOCALAPPDATA | Out-Null
$container = $null; $api = $null; $vite = $null
function Free-Port {
  $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
  $listener.Start(); try { return $listener.LocalEndpoint.Port } finally { $listener.Stop() }
}
function Wait-Port([int]$port, [System.Diagnostics.Process]$process) {
  for ($i = 0; $i -lt 100; $i++) {
    if ($process.HasExited) { throw 'Un servicio local de prueba se detuvo durante el arranque.' }
    $client = [System.Net.Sockets.TcpClient]::new()
    try { $client.Connect('127.0.0.1', $port); return } catch { Start-Sleep -Milliseconds 150 } finally { $client.Dispose() }
  }
  throw 'Un servicio local de prueba no inició a tiempo.'
}
try {
  $openssl = 'C:\Program Files\Git\usr\bin\openssl.exe'
  if (!(Test-Path -LiteralPath $openssl)) { throw 'Se requiere OpenSSL local para el certificado temporal.' }
  $certificate = Join-Path $run 'server.pem'; $key = Join-Path $run 'server.key'; $pfx = Join-Path $run 'server.pfx'
  $password = [guid]::NewGuid().ToString('N'); $dbPassword = [guid]::NewGuid().ToString('N')
  & $openssl req -x509 -newkey rsa:2048 -nodes -keyout $key -out $certificate -days 1 -subj '/CN=localhost' -addext 'subjectAltName=DNS:localhost,IP:127.0.0.1' -addext 'basicConstraints=critical,CA:FALSE' -addext 'extendedKeyUsage=serverAuth' 2>$null
  if ($LASTEXITCODE -ne 0) { throw 'No se pudo generar el certificado temporal.' }
  & $openssl pkcs12 -export -out $pfx -inkey $key -in $certificate -passout "pass:$password" 2>$null
  if ($LASTEXITCODE -ne 0) { throw 'No se pudo preparar el certificado temporal.' }
  $databasePort = Free-Port; $apiPort = Free-Port; $webPort = Free-Port
  $name = 'hv-t23-' + [guid]::NewGuid().ToString('N').Substring(0,12)
  $container = docker run -d --rm --name $name --tmpfs /var/lib/postgresql -e "POSTGRES_PASSWORD=$dbPassword" -p "127.0.0.1:${databasePort}:5432" postgres:18.1
  if ($LASTEXITCODE -ne 0 -or !$container) { throw 'Docker no pudo iniciar PostgreSQL efímero.' }
  $env:E2E_DB_CONTAINER = $container
  for ($i = 0; $i -lt 80; $i++) {
    docker exec $container pg_isready -U postgres 2>$null | Out-Null
    if ($LASTEXITCODE -eq 0) { break }; Start-Sleep -Milliseconds 250
  }
  if ($LASTEXITCODE -ne 0) { throw 'PostgreSQL efímero no estuvo listo.' }
  $connection = "Host=127.0.0.1;Port=$databasePort;Database=postgres;Username=postgres;Password=$dbPassword;Pooling=false"
  $backendBin = Join-Path $root 'backend\src\HospedajeVargas.Api\bin\Debug\net10.0'
  $clockDll = Join-Path $frontend 'tests\t22-clock\bin\Debug\net10.0\Hv.T22.TestClock.dll'
  if (!(Test-Path -LiteralPath (Join-Path $backendBin 'HospedajeVargas.Api.dll')) -or !(Test-Path -LiteralPath $clockDll)) { throw 'Compila el backend existente y el reloj aislado T22 antes de ejecutar las pruebas.' }
  $hostDir = Join-Path $run 'host'; New-Item -ItemType Directory -Force -Path $hostDir | Out-Null
  Copy-Item -Path (Join-Path $backendBin '*') -Destination $hostDir -Recurse
  Copy-Item -LiteralPath $clockDll -Destination $hostDir
  Copy-Item -LiteralPath ([IO.Path]::ChangeExtension($clockDll, '.deps.json')) -Destination $hostDir
  $dll = Join-Path $hostDir 'HospedajeVargas.Api.dll'
  $env:ConnectionStrings__Migrator = $connection
  if ($FlujoLimpieza) {
    $migrationPass = [guid]::NewGuid().ToString('N')
    $runtimePass = [guid]::NewGuid().ToString('N')
    $roleScript = Join-Path $root 'database/postgresql/init/01-roles-schemas.sql'
    Get-Content -Raw -LiteralPath $roleScript | docker exec -i -e POSTGRES_DB=postgres -e "HV_MIGRATOR_PASSWORD=$migrationPass" -e "HV_RUNTIME_PASSWORD=$runtimePass" $container psql -X -U postgres -d postgres -v ON_ERROR_STOP=1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Falló la preparación de roles en PostgreSQL efímero.' }
    $env:ConnectionStrings__Migrator = "Host=127.0.0.1;Port=$databasePort;Database=postgres;Username=hv_migrator;Password=$migrationPass;Pooling=false"
    $connection = "Host=127.0.0.1;Port=$databasePort;Database=postgres;Username=hv_runtime;Password=$runtimePass;Pooling=false"
  }
  & dotnet $dll --migrate | Out-Null
  if ($LASTEXITCODE -ne 0) { throw 'Falló la migración de la base efímera.' }
  $media = Join-Path $run 'media'; $ring = Join-Path $run 'keys'
  New-Item -ItemType Directory -Force -Path $media,$ring | Out-Null
  $photo = '00000000-0000-4000-8000-000000001503'
  # A generated illustration used only in this isolated test database.
  Add-Type -AssemblyName System.Drawing
  $bitmap = [System.Drawing.Bitmap]::new(640,400)
  $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
  try {
    $graphics.Clear([System.Drawing.Color]::FromArgb(229,218,207))
    $graphics.FillRectangle([System.Drawing.Brushes]::SaddleBrown,70,92,500,215)
    $graphics.FillRectangle([System.Drawing.Brushes]::Ivory,94,170,452,100)
    $graphics.FillRectangle([System.Drawing.Brushes]::White,115,148,145,58)
    $graphics.FillRectangle([System.Drawing.Brushes]::White,375,148,145,58)
    $throw = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(128,0,32))
    try { $graphics.FillRectangle($throw,94,250,452,70) } finally { $throw.Dispose() }
    $bitmap.Save((Join-Path $media "$photo.png"),[System.Drawing.Imaging.ImageFormat]::Png)
  } finally { $graphics.Dispose(); $bitmap.Dispose() }
  $png = [IO.File]::ReadAllBytes((Join-Path $media "$photo.png"))
  $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($png)).ToLowerInvariant(); $length = $png.Length
  $sql = @"
INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('00000000-0000-4000-8000-000000001501','Habitación sintética','HABITACIÓN SINTÉTICA','Espacio de prueba para el catálogo.',2,true,1);
INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('00000000-0000-4000-8000-000000001502','T19','T19','00000000-0000-4000-8000-000000001501',2,true,true,'LIBRE','LIMPIA',1);
INSERT INTO rooms.photos(id,room_id,storage_key,content_type,width,height,byte_size,sha256) VALUES('$photo','00000000-0000-4000-8000-000000001502','rooms/$photo.png','image/png',640,400,$length,decode('$hash','hex'));
UPDATE rooms.rooms SET photo_id='$photo' WHERE id='00000000-0000-4000-8000-000000001502';
INSERT INTO billing.base_rates(id,type_id,amount,version) VALUES('00000000-0000-4000-8000-000000001504','00000000-0000-4000-8000-000000001501',100,1);
INSERT INTO website.policies VALUES('t20-academic',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('t20-academic',1,'Gracias por elegir nuestro hospedaje.','Ingreso desde las 14:00 y salida hasta las 12:00. Cancelación antes del ingreso.');
"@
  $sql | docker exec -i $container psql -U postgres -d postgres -v ON_ERROR_STOP=1 | Out-Null
  if ($LASTEXITCODE -ne 0) { throw 'Falló la preparación sintética de la base efímera.' }
  $env:ConnectionStrings__Database = $connection; $env:ASPNETCORE_URLS = "https://127.0.0.1:$apiPort"; $env:Billing__AcademicDemoEnabled = 'true'
  $env:Identity__Bootstrap__Name = 'Administrador sintético'; $env:Identity__Bootstrap__Email = 'admin@example.test'; $env:Identity__Bootstrap__Password = [guid]::NewGuid().ToString('N') + 'Aa9!'
  $env:E2E_ADMIN_PASSWORD = $env:Identity__Bootstrap__Password
  & dotnet $dll --bootstrap-admin | Out-Null
  if ($LASTEXITCODE -ne 0) { throw 'Falló el administrador sintético de la prueba.' }
  $noticeSql = "INSERT INTO notifications.notifications(id,event_id,recipient_id,kind,resource_id,message,created_at) SELECT '00000000-0000-4000-8000-000000001521','00000000-0000-4000-8000-000000001522',id,'RESERVATION_EXPIRED','00000000-0000-4000-8000-000000001523','Aviso sintético de prueba',clock_timestamp() FROM identity.users WHERE normalized_email='ADMIN@EXAMPLE.TEST';"
  $noticeSql | docker exec -i $container psql -U postgres -d postgres -v ON_ERROR_STOP=1 | Out-Null
  if ($LASTEXITCODE -ne 0) { throw 'Falló el aviso sintético de prueba.' }
  $env:Kestrel__Certificates__Default__Path = $pfx; $env:Kestrel__Certificates__Default__Password = $password
  $env:DataProtection__KeyDirectory = $ring; $env:DataProtection__CertificatePath = $pfx; $env:DataProtection__CertificatePassword = $password
  $env:Website__MediaDirectory = $media; $env:Identity__ThrottleKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
  $env:ASPNETCORE_HOSTINGSTARTUPASSEMBLIES = 'Hv.T22.TestClock'
  $env:DOTNET_ADDITIONAL_DEPS = Join-Path $hostDir 'Hv.T22.TestClock.deps.json'
  $api = Start-Process dotnet -ArgumentList @($dll) -WorkingDirectory (Join-Path $root 'backend') -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $run 'api.out') -RedirectStandardError (Join-Path $run 'api.err')
  Wait-Port $apiPort $api
  $env:HV_HTTPS_CERT = $certificate; $env:HV_HTTPS_KEY = $key; $env:HV_BACKEND_CA = $certificate; $env:HV_BACKEND_URL = "https://127.0.0.1:$apiPort"
  $env:NODE_EXTRA_CA_CERTS = $certificate
  $env:E2E_BASE_URL = "https://127.0.0.1:$webPort"; Remove-Item Env:E2E_OFFLINE -ErrorAction SilentlyContinue; Remove-Item Env:E2E_CHROME -ErrorAction SilentlyContinue
  $env:E2E_EVIDENCE_DIR = Join-Path $root 'docs/evidencias/t23/regresion-portal'
  $env:E2E_CERT_SPKI = & node -e "const c=require('crypto'),f=require('fs');const x=new c.X509Certificate(f.readFileSync(process.env.HV_HTTPS_CERT));console.log(c.createHash('sha256').update(x.publicKey.export({type:'spki',format:'der'})).digest('base64'))"
  $vite = Start-Process node -ArgumentList @((Join-Path $frontend 'node_modules\vite\bin\vite.js'),'--host','127.0.0.1','--port',"$webPort",'--strictPort') -WorkingDirectory $frontend -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $run 'vite.out') -RedirectStandardError (Join-Path $run 'vite.err')
  Wait-Port $webPort $vite
  Push-Location $frontend
  try { [string[]]$testFiles = if ($FlujoLimpieza) { @('flujo-limpieza.spec.ts') } elseif ($env:E2E_T23_GREP) { @('t23.spec.ts', '--grep', $env:E2E_T23_GREP) } else { @('t23.spec.ts') }
    & node './node_modules/@playwright/test/cli.js' test @testFiles; if ($LASTEXITCODE -ne 0) {
      Write-Host "Estado de procesos: backend=$($api.HasExited), frontend=$($vite.HasExited)."
      if ($vite.HasExited) { Write-Host "Código de salida del frontend: $($vite.ExitCode)." }
      if (Test-Path (Join-Path $run 'vite.out')) {
        $viteOutput = Get-Content (Join-Path $run 'vite.out') -Raw
        if ($viteOutput -match 'ENOSPC|out of memory|EADDRINUSE|ECONNRESET|EPIPE') { Write-Host "Categoría observada en Vite: $($Matches[0])." }
      }
      if (Test-Path (Join-Path $run 'vite.err')) { Get-Content (Join-Path $run 'vite.err') -Tail 12 }
      throw 'Fallaron las pruebas E2E.'
    }
  } finally { Pop-Location }
} finally {
  if ($vite -and !$vite.HasExited) { Stop-Process -Id $vite.Id; $vite.WaitForExit() }
  if ($api -and !$api.HasExited) { Stop-Process -Id $api.Id; $api.WaitForExit() }
  if ($container) { docker rm -f $container | Out-Null }
  $verifiedRun = [IO.Path]::GetFullPath($run); $verifiedRoot = [IO.Path]::GetFullPath($tempRoot) + [IO.Path]::DirectorySeparatorChar
  if ($verifiedRun.StartsWith($verifiedRoot,[StringComparison]::OrdinalIgnoreCase) -and (Split-Path $verifiedRun -Leaf).StartsWith('run-')) { Remove-Item -LiteralPath $verifiedRun -Recurse -Force -ErrorAction SilentlyContinue }
}
