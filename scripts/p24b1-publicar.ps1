# Publicación acotada a la demo local T24-B. Cada PUT usa la versión leída.
param([switch]$RestaurarPortadaAprobada)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$state = Join-Path $root '.env.hv-demo'
$assets = Join-Path $root 'frontend/public/images'
$config = (Get-Content -Raw -LiteralPath (Join-Path $state 'config.dpapi')).Trim() | ConvertTo-SecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($config)
try { $cfg = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) | ConvertFrom-Json }
finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
$origin = "https://127.0.0.1:$($cfg.apiPort)"
$base = "$origin/api/v1"
$session = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
function Get-Api($path) { Invoke-RestMethod -Uri "$base$path" -WebSession $session -SkipCertificateCheck }
$headers = @{'X-CSRF-TOKEN'=(Get-Api '/auth/csrf').requestToken}
$null = Invoke-RestMethod -Uri "$base/auth/login" -Method Post -Body (@{email='admin@demo.test';password=$cfg.adminPassword;returnPath='/'} | ConvertTo-Json) -ContentType 'application/json' -WebSession $session -Headers $headers -SkipCertificateCheck
$headers['X-CSRF-TOKEN'] = (Get-Api '/auth/csrf').requestToken
function Publish-Image($path,$version,$file) {
  $null = Invoke-RestMethod -Uri "$base$path" -Method Put -Form @{file=Get-Item -LiteralPath (Join-Path $assets $file);version=[string]$version} -WebSession $session -Headers $headers -SkipCertificateCheck
}
# El servidor recodifica los PNG. Comparar las dimensiones y todos los píxeles decodificados.
Add-Type -AssemblyName System.Drawing
function Pixel-Hash([byte[]]$bytes) {
  $stream = [IO.MemoryStream]::new($bytes)
  $image = [Drawing.Bitmap]::new($stream)
  try {
    $rect = [Drawing.Rectangle]::new(0,0,$image.Width,$image.Height)
    $lock = $image.LockBits($rect,[Drawing.Imaging.ImageLockMode]::ReadOnly,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
      $pixels = [byte[]]::new($lock.Stride * $image.Height)
      [Runtime.InteropServices.Marshal]::Copy($lock.Scan0,$pixels,0,$pixels.Length)
      return "$($image.Width)x$($image.Height)-$([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($pixels)))"
    } finally { $image.UnlockBits($lock) }
  } finally { $image.Dispose(); $stream.Dispose() }
}
$web = Get-Api '/admin/website'
if (!$web.site.demo) { throw 'Esta publicación requiere la demo académica.' }
if (!$web.site.cover -or ($RestaurarPortadaAprobada -and $web.site.version -eq 6 -and $web.site.cover.id -eq '74bc060b-ed2f-40cf-9cee-3b7186763a32')) {
  Publish-Image '/admin/website/cover' $web.site.version 'hero/huamanga.webp'
}
$web = Get-Api '/admin/website'
if ($web.site.title -eq 'Hospedaje Vargas · demostración académica' -and $web.site.description -eq 'Datos sintéticos para revisión del sistema. No se realizan pagos reales.') {
  $body = @{name=$web.site.name; title='Tu estadía ideal en Ayacucho';description='Encuentra una habitación para tu descanso, turismo o viaje de trabajo.';version=$web.site.version} | ConvertTo-Json
  $null = Invoke-RestMethod -Uri "$base/admin/website/general" -Method Put -Body $body -ContentType 'application/json' -WebSession $session -Headers $headers -SkipCertificateCheck
}
$names = @('individual','doble','matrimonial','triple','familiar')
$types = (Get-Api '/admin/room-types?page=1&pageSize=50').items
$rooms = (Get-Api '/admin/rooms?page=1&pageSize=50').items
$changed = 0
for ($i=0; $i -lt $names.Count; $i++) {
  $type = $types | Where-Object name -eq $names[$i]
  $hash = Pixel-Hash ([IO.File]::ReadAllBytes((Join-Path $state "illustrations/tipo-$i.png")))
  foreach ($room in $rooms) {
    if ($room.typeId -ne $type.id -or $room.number -notmatch "^$($i+1)0[1-5]$" -or !$room.photo) { continue }
    $url = $room.photo.url
    if ($url -notmatch '^/media/rooms/[0-9a-f-]+\.png$') { continue }
    $current = Invoke-WebRequest -Uri "$origin$url" -SkipCertificateCheck
    if ((Pixel-Hash $current.Content) -ne $hash) { continue }
    Publish-Image "/admin/rooms/$($room.id)/photo" $room.version "rooms/$($names[$i]).webp"
    $changed++
  }
}
Write-Host "Fichas con dibujo original comprobado y actualizado: $changed."
