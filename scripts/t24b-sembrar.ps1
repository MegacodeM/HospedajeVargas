$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$state = Join-Path $root '.env.hv-demo'
$secure = (Get-Content -Raw -LiteralPath (Join-Path $state 'config.dpapi')).Trim() | ConvertTo-SecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try { $cfg = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) | ConvertFrom-Json } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
if (!$cfg.initialized) { throw 'La base de demostración no está inicializada.' }
$base = "https://127.0.0.1:$($cfg.apiPort)/api/v1"
function Client { return @{ session = [Microsoft.PowerShell.Commands.WebRequestSession]::new(); csrf = '' } }
function Csrf($client) { $client.csrf = (Invoke-RestMethod -Uri "$base/auth/csrf" -WebSession $client.session -SkipCertificateCheck).requestToken }
function Request($client,[string]$method,[string]$path,$body=$null,[bool]$key=$false) {
  $args = @{ Uri="$base$path"; Method=$method; WebSession=$client.session; SkipCertificateCheck=$true; ErrorAction='Stop' }
  if ($method -ne 'GET') { $headers=@{'X-CSRF-TOKEN'=$client.csrf}; if ($key) { $headers['Idempotency-Key']=[guid]::NewGuid().ToString() }; $args.Headers=$headers; $args.ContentType='application/json'; $args.Body=($body | ConvertTo-Json -Depth 8 -Compress) }
  return Invoke-RestMethod @args
}
function Login($email,$password) {
  $client=Client; Csrf $client
  $null=Request $client 'POST' '/auth/login' @{email=$email;password=$password;returnPath='/'}
  Csrf $client; return $client
}
$admin=Login 'admin@demo.test' $cfg.adminPassword
$users=Request $admin 'GET' '/admin/users?page=1&pageSize=50'
foreach($item in @(
  @{name='Recepción demostración';email='recepcion@demo.test';password=$cfg.receptionistPassword;role='RECEPTIONIST'},
  @{name='Limpieza demostración';email='limpieza@demo.test';password=$cfg.housekeepingPassword;role='HOUSEKEEPING'}
)) { if (!($users.items | Where-Object email -eq $item.email)) { $null=Request $admin 'POST' '/admin/users' $item } }
$users=Request $admin 'GET' '/admin/users?page=1&pageSize=50'
if (!($users.items | Where-Object email -eq 'cliente@demo.test')) {
  $anonymous=Client; Csrf $anonymous; $null=Request $anonymous 'POST' '/auth/register' @{name='Cliente demostración';email='cliente@demo.test';password=$cfg.customerPassword}
}
$reception=Login 'recepcion@demo.test' $cfg.receptionistPassword
$cleaner=Login 'limpieza@demo.test' $cfg.housekeepingPassword
$customer=Login 'cliente@demo.test' $cfg.customerPassword
$cleanerId=(Request $cleaner 'GET' '/auth/me').id

$site=Request $admin 'GET' '/admin/website'
if ($site.site.title -ne 'Hospedaje Vargas · demostración académica') {
  $null=Request $admin 'PUT' '/admin/website/general' @{name='Hospedaje Vargas';title='Hospedaje Vargas · demostración académica';description='Datos sintéticos para revisión del sistema. No se realizan pagos reales.';version=$site.site.version}
}
if ($site.contact.locationText -ne 'Huamanga, Ayacucho · caso académico simulado') {
  $null=Request $admin 'PUT' '/admin/website/contact' @{phone=$null;email='contacto@demo.test';locationText='Huamanga, Ayacucho · caso académico simulado';version=$site.contact.version}
}
foreach($service in @(@{name='Conexión Wi-Fi';description='Servicio sintético de demostración.';published=$true},@{name='Información turística';description='Atención informativa de muestra.';published=$true},@{name='Recepción';description='Atención de recepción del caso académico.';published=$true})) {
  if (!($site.services | Where-Object name -eq $service.name)) { $null=Request $admin 'POST' '/admin/website/services' $service }
}

Add-Type -AssemblyName System.Drawing
$imageDir=Join-Path $state 'illustrations'; if (!(Test-Path -LiteralPath $imageDir)) { New-Item -ItemType Directory -Path $imageDir | Out-Null }
$colors=@([Drawing.Color]::FromArgb(128,0,32),[Drawing.Color]::FromArgb(145,88,66),[Drawing.Color]::FromArgb(85,106,115),[Drawing.Color]::FromArgb(118,98,130),[Drawing.Color]::FromArgb(85,111,88))
$types=@(@{name='Individual';capacity=1;rate='110.00'},@{name='Doble';capacity=2;rate='160.00'},@{name='Matrimonial';capacity=2;rate='180.00'},@{name='Triple';capacity=3;rate='220.00'},@{name='Familiar';capacity=4;rate='280.00'})
$existingTypes=Request $admin 'GET' '/admin/room-types?page=1&pageSize=50'
$existingRooms=Request $admin 'GET' '/admin/rooms?page=1&pageSize=50'
$rates=Request $admin 'GET' '/admin/rates/base?page=1&pageSize=50'
$allRooms=@()
for($i=0;$i -lt $types.Count;$i++) {
  $t=$types[$i]; $type=$existingTypes.items | Where-Object name -eq $t.name | Select-Object -First 1
  if (!$type) { $type=Request $admin 'POST' '/admin/room-types' @{name=$t.name;description="Tipo sintético $($t.name) para demostración académica.";capacity=$t.capacity} }
  if (!($rates.items | Where-Object typeId -eq $type.id)) { $null=Request $admin 'PUT' "/admin/room-types/$($type.id)/base-rate" @{amount=$t.rate;expectedVersion=0} }
  $img=Join-Path $imageDir "tipo-$i.png"
  if (!(Test-Path -LiteralPath $img)) {
    $bitmap=[Drawing.Bitmap]::new(640,400); $g=[Drawing.Graphics]::FromImage($bitmap); $brush=[Drawing.SolidBrush]::new($colors[$i])
    try { $g.Clear([Drawing.Color]::FromArgb(238,229,225)); $g.FillRectangle($brush,55,85,530,245); $g.FillRectangle([Drawing.Brushes]::Ivory,80,175,480,130); $g.FillRectangle([Drawing.Brushes]::White,110,145,165,65); $g.FillRectangle([Drawing.Brushes]::White,365,145,165,65); $g.FillRectangle($brush,80,260,480,45); $bitmap.Save($img,[Drawing.Imaging.ImageFormat]::Png) } finally { $brush.Dispose(); $g.Dispose(); $bitmap.Dispose() }
  }
  for($j=1;$j -le 5;$j++) {
    $number=('{0}{1:D2}' -f ($i+1),$j); $room=$existingRooms.items | Where-Object number -eq $number | Select-Object -First 1
    if (!$room) { $room=Request $admin 'POST' '/admin/rooms' @{number=$number;typeId=$type.id;capacity=$t.capacity;initialCleaning='LIMPIA';inspectionConfirmed=$true} }
    if (!$room.photo) {
      $form=@{version=[string]$room.version;file=Get-Item -LiteralPath $img}
      $room=Invoke-RestMethod -Uri "$base/admin/rooms/$($room.id)/photo" -Method Put -Form $form -Headers @{'X-CSRF-TOKEN'=$admin.csrf} -WebSession $admin.session -SkipCertificateCheck
    }
    if (!$room.published) { $room=Request $admin 'PUT' "/admin/rooms/$($room.id)/publication" @{published=$true;version=$room.version} }
    $allRooms += $room
  }
  $festive=Request $admin 'GET' "/admin/rates/festive?page=1&pageSize=50&typeId=$($type.id)&active=true"
  if (!$festive.items.Count) {
    $lima=[TimeZoneInfo]::ConvertTime([DateTimeOffset]::UtcNow,[TimeZoneInfo]::FindSystemTimeZoneById('America/Lima')).Date
    $start=$lima.AddDays(45).ToString('yyyy-MM-dd');$end=$lima.AddDays(47).ToString('yyyy-MM-dd')
    $amount=([decimal]::Parse($t.rate,[cultureinfo]::InvariantCulture)*1.2).ToString('F2',[cultureinfo]::InvariantCulture)
    $null=Request $admin 'POST' '/admin/rates/festive' @{typeId=$type.id;startDate=$start;endDate=$end;amount=$amount}
  }
  Write-Host "Preparado tipo $($i+1)/5 y cinco habitaciones."
}

function CreateBooking($room,[int]$offset) {
  $today=[TimeZoneInfo]::ConvertTime([DateTimeOffset]::UtcNow,[TimeZoneInfo]::FindSystemTimeZoneById('America/Lima')).Date
  $arrival=$today.AddDays($offset).ToString('yyyy-MM-dd'); $departure=$today.AddDays($offset+1).ToString('yyyy-MM-dd')
  $quote=Request $customer 'GET' "/public/quote?roomId=$($room.id)&arrival=$arrival&departure=$departure&guests=1"
  Request $customer 'POST' '/reservations' @{roomId=$room.id;arrival=$arrival;departure=$departure;guests=1;quoteToken=$quote.quoteToken;guestName='Huésped sintético';contact=@{email='huesped@demo.test';phone=$null}} $true
}
$reservations=Request $customer 'GET' '/reservations?page=1&pageSize=50'
$confirmed=$reservations.items | Where-Object { $_.roomId -eq $allRooms[0].id -and $_.status -in @('PENDIENTE','CONFIRMADA') } | Select-Object -First 1
if (!$confirmed) { $confirmed=CreateBooking $allRooms[0] 20 }
if ($confirmed.status -eq 'PENDIENTE') { $null=Request $customer 'POST' "/reservations/$($confirmed.id)/payments" @{scenario='STANDARD_DEMO'} $true }
$cancelled=$reservations.items | Where-Object { $_.roomId -eq $allRooms[1].id -and $_.status -in @('PENDIENTE','CONFIRMADA','CANCELADA') } | Select-Object -First 1
if (!$cancelled) { $cancelled=CreateBooking $allRooms[1] 25 }
if ($cancelled.status -eq 'PENDIENTE') { $null=Request $customer 'POST' "/reservations/$($cancelled.id)/payments" @{scenario='STANDARD_DEMO'} $true; $cancelled.status='CONFIRMADA' }
if ($cancelled.status -eq 'CONFIRMADA') { $null=Request $customer 'POST' "/reservations/$($cancelled.id)/cancel" @{confirmed=$true;reason='Demostración académica'} $true }
if (!($reservations.items | Where-Object { $_.roomId -eq $allRooms[2].id -and $_.status -eq 'PENDIENTE' })) { $null=CreateBooking $allRooms[2] 30 }
Write-Host 'Reservas sintéticas confirmada, cancelada y pendiente preparadas mediante API.'
$nowLima=[TimeZoneInfo]::ConvertTime([DateTimeOffset]::UtcNow,[TimeZoneInfo]::FindSystemTimeZoneById('America/Lima'))
if ($nowLima.Hour -ge 14) {
  $reservations=Request $customer 'GET' '/reservations?page=1&pageSize=50'
  for($i=5;$i -le 6;$i++) {
    $stay=$reservations.items | Where-Object { $_.roomId -eq $allRooms[$i].id -and $_.status -in @('PENDIENTE','CONFIRMADA','CHECK_IN','FINALIZADA') } | Select-Object -First 1
    if (!$stay) { $stay=CreateBooking $allRooms[$i] 0 }
    if ($stay.status -eq 'PENDIENTE') { $null=Request $customer 'POST' "/reservations/$($stay.id)/payments" @{scenario='STANDARD_DEMO'} $true; $stay.status='CONFIRMADA' }
    if ($stay.status -eq 'CONFIRMADA') { $null=Request $reception 'POST' "/operations/reservations/$($stay.id)/check-in" @{identityVerified=$true} $true; $stay.status='CHECK_IN' }
    if ($i -eq 6 -and $stay.status -eq 'CHECK_IN') {
      $checkout=Request $reception 'POST' "/operations/reservations/$($stay.id)/check-out" @{} $true
      $tasks=Request $reception 'GET' "/operations/cleaning-tasks?page=1&pageSize=20&roomId=$($allRooms[$i].id)"
      $task=$tasks.items | Where-Object id -eq $checkout.cleaningTaskId | Select-Object -First 1
      if ($task) { $null=Request $reception 'PUT' "/operations/cleaning-tasks/$($task.id)/assignee" @{assigneeId=$cleanerId;version=$task.version} }
    }
  }
  Write-Host 'Preparadas una estancia activa y una salida con tarea de limpieza asignada.'
} else { Write-Host 'Estancias y tareas: pendientes hasta la hora permitida de ingreso en Lima.' }
$incidentRooms=Request $reception 'GET' "/operations/incidents?page=1&pageSize=20&roomId=$($allRooms[4].id)"
if ($incidentRooms.total -eq 0) { $null=Request $reception 'POST' "/operations/rooms/$($allRooms[4].id)/incidents" @{taskId=$null;severity='CRITICA';description='Incidencia crítica sintética para demostración'} $true }
Write-Host 'Inicialización de catálogo y cuentas terminada.'
