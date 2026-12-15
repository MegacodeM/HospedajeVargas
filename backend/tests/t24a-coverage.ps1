$ErrorActionPreference = 'Stop'
$backend = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$root = (Resolve-Path (Join-Path $backend '..')).Path
$tool = Join-Path $backend '.t24a-tools\dotnet-coverage.exe'
if (!(Test-Path -LiteralPath $tool)) { throw 'Falta dotnet-coverage 17.14.1 en backend/.t24a-tools.' }
if ((Get-PSDrive C).Free -lt 1GB) { throw 'C: tiene menos de 1 GiB libre; no se inició la ejecución.' }
$id = [guid]::NewGuid().ToString('N')
$workRoot = Join-Path ([IO.Path]::GetTempPath()) 'hv-t24-coverage'
$work = Join-Path $workRoot ('run-' + $id)
$output = Join-Path $root (Join-Path 'docs\evidencias\t24\t24-a' ('coverage-' + $id))
New-Item -ItemType Directory -Force -Path $work, $output | Out-Null
$oldTemp = $env:TEMP; $oldTmp = $env:TMP
try {
  $env:TEMP = $work; $env:TMP = $work
  Push-Location $backend
  try {
    & $tool collect --output (Join-Path $output 'total.cobertura.xml') --output-format cobertura dotnet test .\HospedajeVargas.sln --no-build --no-restore --logger 'console;verbosity=minimal'
    $result = $LASTEXITCODE
  } finally { Pop-Location }
  if ($result -ne 0) { throw "La ejecución instrumentada falló (código $result); no se acepta como evidencia definitiva." }
  Write-Host "Cobertura y pruebas aprobadas: $output"
} finally {
  $env:TEMP = $oldTemp; $env:TMP = $oldTmp
  $resolvedWork = [IO.Path]::GetFullPath($work)
  $resolvedRoot = [IO.Path]::GetFullPath($workRoot) + [IO.Path]::DirectorySeparatorChar
  if ($resolvedWork.StartsWith($resolvedRoot, [StringComparison]::OrdinalIgnoreCase) -and (Split-Path $resolvedWork -Leaf) -eq ('run-' + $id) -and (Test-Path -LiteralPath $resolvedWork)) {
    Remove-Item -LiteralPath $resolvedWork -Recurse -Force
  }
}
