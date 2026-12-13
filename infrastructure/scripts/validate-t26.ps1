param([Parameter(Mandatory=$true)][string]$EnvFile)
$ErrorActionPreference = 'Stop'
$raw = docker compose --env-file $EnvFile -f docker-compose.t26.yml config --no-env-resolution --format json
if ($LASTEXITCODE -ne 0) { throw 'Compose no pudo validar la configuración.' }
$c = $raw | ConvertFrom-Json
function Check([bool]$Condition,[string]$Description) { if (!$Condition) { throw $Description }; Write-Output "OK: $Description" }
$names = @($c.services.PSObject.Properties.Name)
foreach ($name in @('nginx','api-1','api-2','postgres','redis','migrate')) { Check ($names -contains $name) "Servicio $name" }
Check ($c.services.'api-1'.image -eq $c.services.'api-2'.image -and $c.services.'api-1'.image -eq $c.services.migrate.image) 'La imagen API y del migrador es la misma referencia'
Check (!$c.services.postgres.ports -and !$c.services.redis.ports) 'Sin puertos publicados para PostgreSQL y Redis'
Check ($c.services.'api-1'.depends_on.migrate.condition -eq 'service_completed_successfully' -and $c.services.'api-2'.depends_on.migrate.condition -eq 'service_completed_successfully') 'Las réplicas esperan el migrador'
foreach ($service in @('nginx','api-1','api-2','postgres','redis')) { Check ($null -ne $c.services.$service.healthcheck) "Healthcheck $service" }
Check (($c.services.'api-1'.volumes | Where-Object { $_.target -eq '/data/keyring' }).source -eq ($c.services.'api-2'.volumes | Where-Object { $_.target -eq '/data/keyring' }).source) 'Keyring compartido'
Check (($c.services.'api-1'.volumes | Where-Object { $_.target -eq '/data/media' }).source -eq ($c.services.'api-2'.volumes | Where-Object { $_.target -eq '/data/media' }).source) 'Media compartida'
Check ($c.networks.data.internal -and $c.networks.edge.internal) 'Redes declaradas internas'
Check ($c.services.nginx.ports[0].host_ip -eq '127.0.0.1') 'Puerto HTTPS restringido a loopback local'
$nginx = Get-Content -Raw infrastructure/nginx/nginx.conf
Check ($nginx -match 'gzip on;' -and $nginx -match 'ssl_protocols TLSv1\.2 TLSv1\.3;') 'Gzip y TLS declarados en Nginx'
Check (([regex]::Matches($nginx, 'proxy_next_upstream off;')).Count -ge 2) 'Sin reintentos transparentes en API y media'
Check ($nginx -match "~\^/api/ 'no-store'" -and $nginx -match 'location = /health \{ return 404; \}') 'API sin caché y health bloqueado públicamente'
Check ($null -ne ($c.services.'api-1'.volumes | Where-Object { $_.target -eq '/run/hv-secrets/dataprotection.pfx' -and $_.read_only })) 'PFX montado solo lectura'
