param([Parameter(Mandatory)][string]$Report, [Parameter(Mandatory)][string]$Csv, [switch]$IncludeCrossModuleDependencies)
$ErrorActionPreference = 'Stop'
$src = (Resolve-Path (Join-Path $PSScriptRoot '../src')).Path
$scope = @{}
function Include-Source([string]$group, [string]$relative) {
    $path = (Resolve-Path (Join-Path $src $relative)).Path
    $scope[$path.Substring($src.Length + 1).Replace('\','/')] = $group
}
foreach ($module in 'Reservations','Billing') {
    $folder = "Modules/$module/Implementation"
    foreach ($layer in 'Application','Domain','Infrastructure') {
        foreach ($file in Get-ChildItem (Join-Path $src "$folder/$layer") -Filter '*.cs' -File) {
            if ($file.Name -match 'AssemblyMarker|Migration|ReportingFacts|PaymentLockPermission') { continue }
            Include-Source $module "$folder/$layer/$($file.Name)"
        }
    }
}
foreach ($file in 'Application/RoomsFacade','Domain/Inventory','Infrastructure/InventoryStore','Infrastructure/StayRoomOperations','Infrastructure/CleaningStore','Infrastructure/WorkerCleaningTasks','Infrastructure/CriticalIncidentQuery','Infrastructure/OperationalStore','Infrastructure/OperationsBoardRooms') {
    Include-Source 'Rooms' "Modules/Rooms/Implementation/$file.cs"
}
foreach ($file in 'ReservationCreationCoordinator','ReservationExpiryCoordinator','ReservationIdempotency','ReservationInventoryCommitments','CancellationCoordinator','StayCoordinator','AvailabilityDependencies','PaymentCoordinator','PricingTransaction','QuoteDependencies','CleaningCoordinator','WorkerTaskQuery','OperationalCoordinator','OperationalEligibility','OperationsBoardCoordinator','InventoryTransaction') {
    Include-Source 'Host' "HospedajeVargas.Api/Orchestration/$file.cs"
}
Include-Source 'Host' 'HospedajeVargas.Api/Jobs/ReservationExpiryWorker.cs'
Include-Source 'Compartido' 'BuildingBlocks/Time/IClock.cs'
Include-Source 'Compartido' 'BuildingBlocks/Transactions/SharedUnitOfWork.cs'
if ($IncludeCrossModuleDependencies) {
    foreach ($file in 'Identity/Implementation/Application/IdentityFacade','Identity/Implementation/Infrastructure/AuthenticationStore','Website/Implementation/Application/WebsiteFacade','Website/Implementation/Infrastructure/ContentStore') {
        Include-Source 'Identidad y políticas' "Modules/$file.cs"
    }
}
$lines = @{}
[xml]$xml = [IO.File]::ReadAllText((Resolve-Path $Report))
foreach ($class in $xml.SelectNodes('//class[@filename]')) {
    $file = ([string]$class.filename).Replace('\','/') -replace '^.*?/backend/src/',''
    if (!$scope.ContainsKey($file)) { continue }
    if (!$lines.ContainsKey($file)) { $lines[$file] = @{} }
    foreach ($line in $class.SelectNodes('./lines/line')) {
        $number = [int]$line.number
        $lines[$file][$number] = $lines[$file][$number] -or ([int]$line.hits -gt 0)
    }
}
$rows = foreach ($file in $scope.Keys | Sort-Object) {
    if (!$lines.ContainsKey($file) -or !$lines[$file].Count) { throw "Faltan puntos medibles para $file" }
    $hit = @($lines[$file].Values | Where-Object { $_ }).Count
    [pscustomobject]@{ Grupo=$scope[$file]; Archivo=$file; Cubiertas=$hit; Medibles=$lines[$file].Count }
}
$rows | Export-Csv -LiteralPath $Csv -Encoding utf8 -NoTypeInformation
foreach ($group in @($rows | Group-Object Grupo) + @([pscustomobject]@{Name='TOTAL';Group=$rows})) {
    $hit = ($group.Group | Measure-Object Cubiertas -Sum).Sum
    $count = ($group.Group | Measure-Object Medibles -Sum).Sum
    '{0}: {1}/{2} ({3:N2}%)' -f $group.Name,$hit,$count,(100*$hit/$count)
}
