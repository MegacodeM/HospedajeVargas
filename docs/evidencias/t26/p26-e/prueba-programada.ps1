$ErrorActionPreference = 'Stop'
$p26Id = [guid]::NewGuid().ToString('N')
$p26Task = 'HV-P26E-Once-' + $p26Id
$p26Root = Join-Path $env:TEMP ('hv-p26e-' + $p26Id)
$p26Fixture = Join-Path $env:TEMP 'hv-p26b-f720626ca4'
$p26Worker = Join-Path $p26Root 'worker.ps1'
$p26Created = $false
$p26Run = $false
$p26Observed = @{}
New-Item -ItemType Directory -Path $p26Root -ErrorAction Stop | Out-Null
$p26Source = @'
$ErrorActionPreference = 'Stop'
$p26Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$p26Fixture = Join-Path $env:TEMP 'hv-p26b-f720626ca4'
[IO.File]::WriteAllText((Join-Path $p26Root 'worker.pid'), "$PID")
try {
  Get-Content (Join-Path $p26Fixture 'compose-p26d-rotated.env') | Where-Object { $_ -match '=' } | ForEach-Object {
    $pair = $_.Split('=', 2); [Environment]::SetEnvironmentVariable($pair[0], $pair[1], 'Process')
  }
  if ($env:HV_COMPOSE_PROJECT -ne 'hvp26crecovery') { throw 'Proyecto de prueba inesperado.' }
  $env:HV_COMPOSE_ENV = Join-Path $p26Fixture 'compose-p26d-rotated.env'
  $p26Bash = 'C:\Program Files\Git\bin\bash.exe'
  $env:HV_BACKUP_PASSPHRASE_FILE = (& $p26Bash -c 'cygpath -u "$1"' -- (Join-Path $p26Fixture 'backup.pass'))
  $env:HV_BACKUP_DIR = (& $p26Bash -c 'cygpath -u "$1"' -- (Join-Path $p26Root 'backups'))
  $env:GNUPGHOME = (& $p26Bash -c 'cygpath -u "$1"' -- (Join-Path $p26Fixture 'gnupg'))
  $env:MSYS_NO_PATHCONV = '1'
  Set-Location 'D:\PROYECTO_ARQUITECTURA\HospedajeVargas'
  # Windows PowerShell 5 reports native stderr as RemoteException under Stop.
  # Preserve the native exit code while capturing ordinary Docker progress.
  $ErrorActionPreference = 'Continue'
  & $p26Bash infrastructure/scripts/backup-t26.sh *> (Join-Path $p26Root 'worker.log')
  $p26Code = $LASTEXITCODE
  $ErrorActionPreference = 'Stop'
} catch {
  [IO.File]::WriteAllText((Join-Path $p26Root 'worker-error.txt'), $_.Exception.GetType().FullName)
  $p26Code = 1
}
[IO.File]::WriteAllText((Join-Path $p26Root 'worker-result.txt'), "$p26Code")
exit $p26Code
'@
[IO.File]::WriteAllText($p26Worker, $p26Source, [Text.UTF8Encoding]::new($false))
try {
  if (Get-ScheduledTask -TaskName $p26Task -ErrorAction SilentlyContinue) { throw 'El nombre de tarea ya existe.' }
  $p26TriggerAt = (Get-Date).AddMinutes(1)
  $p26Action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument "-NoProfile -NonInteractive -File `"$p26Worker`""
  $p26Trigger = New-ScheduledTaskTrigger -Once -At $p26TriggerAt
  $p26Principal = New-ScheduledTaskPrincipal -UserId ([Security.Principal.WindowsIdentity]::GetCurrent().Name) -LogonType Interactive -RunLevel Limited
  $p26Settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit (New-TimeSpan -Minutes 4) -MultipleInstances IgnoreNew
  Register-ScheduledTask -TaskName $p26Task -Action $p26Action -Trigger $p26Trigger -Principal $p26Principal -Settings $p26Settings -ErrorAction Stop | Out-Null
  $p26Created = $true
  Write-Output "task=$p26Task"
  Write-Output "trigger_once_local=$($p26TriggerAt.ToString('o'))"
  Write-Output 'runlevel=Limited logon=Interactive'
  $p26Deadline = (Get-Date).AddMinutes(5)
  while ((Get-Date) -lt $p26Deadline) {
    $p26PidFile = Join-Path $p26Root 'worker.pid'
    if (Test-Path -LiteralPath $p26PidFile) {
      $p26WorkerId = 0
      if ([int]::TryParse([IO.File]::ReadAllText($p26PidFile), [ref]$p26WorkerId)) {
        $p26Processes = @(Get-CimInstance Win32_Process)
        $p26RootProcess = $p26Processes | Where-Object { $_.ProcessId -eq $p26WorkerId -and $_.CommandLine -and $_.CommandLine.Contains($p26Worker) } | Select-Object -First 1
        if ($p26RootProcess) {
          $p26Tree = [System.Collections.Generic.HashSet[int]]::new()
          [void]$p26Tree.Add($p26WorkerId)
          do {
            $p26Previous = $p26Tree.Count
            foreach ($p in $p26Processes) { if ($p26Tree.Contains([int]$p.ParentProcessId)) { [void]$p26Tree.Add([int]$p.ProcessId) } }
          } while ($p26Previous -ne $p26Tree.Count)
          foreach ($p in $p26Processes) { if ($p26Tree.Contains([int]$p.ProcessId)) { $p26Observed[[int]$p.ProcessId] = $p.CreationDate } }
        }
      }
    }
    $p26Info = Get-ScheduledTaskInfo -TaskName $p26Task -ErrorAction Stop
    $p26State = (Get-ScheduledTask -TaskName $p26Task -ErrorAction Stop).State
    if ((Test-Path -LiteralPath (Join-Path $p26Root 'worker-result.txt')) -and $p26State -ne 'Running') {
      $p26Run = $true
      Write-Output "task_last_result=$($p26Info.LastTaskResult)"
      Write-Output "worker_result=$([IO.File]::ReadAllText((Join-Path $p26Root 'worker-result.txt')))"
      Write-Output "last_run_local=$($p26Info.LastRunTime.ToString('o'))"
      break
    }
    if ($p26State -ne 'Running' -and $p26Info.LastRunTime -ge $p26TriggerAt.AddSeconds(-2) -and
        -not (Test-Path -LiteralPath (Join-Path $p26Root 'worker-result.txt'))) {
      Write-Output "task_last_result=$($p26Info.LastTaskResult)"
      throw 'La tarea terminó sin registrar resultado del worker.'
    }
    Start-Sleep -Seconds 2
  }
  if (-not $p26Run) { throw 'La tarea no terminó dentro del plazo.' }
  if ($p26Info.LastTaskResult -ne 0 -or [IO.File]::ReadAllText((Join-Path $p26Root 'worker-result.txt')) -ne '0') { throw 'El respaldo programado falló.' }
} finally {
  if ($p26Created) {
    $p26Current = Get-ScheduledTask -TaskName $p26Task -ErrorAction SilentlyContinue
    try {
      if ($p26Current -and $p26Current.State -eq 'Running') { Stop-ScheduledTask -TaskName $p26Task -ErrorAction Stop }
    } catch {
      Write-Output 'stop_task_failed=true'
    } finally {
      if (Get-ScheduledTask -TaskName $p26Task -ErrorAction SilentlyContinue) {
        Unregister-ScheduledTask -TaskName $p26Task -Confirm:$false -ErrorAction Stop
      }
    }
    $p26Remaining = Get-ScheduledTask -TaskName $p26Task -ErrorAction SilentlyContinue
    Write-Output "task_removed=$(-not [bool]$p26Remaining)"
    if ($p26Remaining) { throw 'No se eliminó la tarea temporal.' }
  }
  $p26Live = @($p26Observed.Keys | Where-Object {
    $p = Get-CimInstance Win32_Process -Filter "ProcessId=$_" -ErrorAction SilentlyContinue
    $p -and $p.CreationDate -eq $p26Observed[$_]
  })
  foreach ($p26Pid in $p26Live) { Stop-Process -Id $p26Pid -ErrorAction Stop }
  if ($p26Live.Count -gt 0) { Start-Sleep -Seconds 2 }
  $p26Live = @($p26Observed.Keys | Where-Object {
    $p = Get-CimInstance Win32_Process -Filter "ProcessId=$_" -ErrorAction SilentlyContinue
    $p -and $p.CreationDate -eq $p26Observed[$_]
  })
  Write-Output "observed_processes_still_active=$($p26Live.Count)"
  Write-Output "observed_processes_count=$($p26Observed.Count)"
  Write-Output "result_directory=$p26Root"
  if ($p26Live.Count -gt 0) { throw 'Quedan procesos observados activos; revisar sin afectar procesos ajenos.' }
  if ($p26Run -and $p26Observed.Count -eq 0) { throw 'No se pudo observar el proceso de la tarea.' }
}
