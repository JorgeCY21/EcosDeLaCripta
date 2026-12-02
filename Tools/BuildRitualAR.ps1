param(
    [string]$UnityEditor = 'C:/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Unity.exe',
    [switch]$AuditLicense
)
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (!$AuditLicense) {
    $pristineLicense = Join-Path $projectRoot 'ARCompanion/Local/VuforiaConfiguration.asset'
    if (Test-Path -LiteralPath $pristineLicense) {
        # El posprocesado de Vuforia puede modificar la copia importada, incluso si falla el build.
        Copy-Item -LiteralPath $pristineLicense -Destination (Join-Path $projectRoot 'ARCompanion/Assets/Resources/VuforiaConfiguration.asset')
    }
}
# Android no admite la ñ de "quinto año" en la ruta. Esta unión conserva los archivos en el repositorio.
$asciiAlias = Join-Path $env:TEMP 'EcosCriptaRitualBuild'
if (Test-Path -LiteralPath $asciiAlias) {
    $existing = Get-Item -LiteralPath $asciiAlias
    if ($existing.LinkType -ne 'Junction' -or [IO.Path]::GetFullPath([string]$existing.Target) -ne $projectRoot) {
        throw "La ruta temporal $asciiAlias ya existe y no apunta a este proyecto."
    }
} else {
    New-Item -ItemType Junction -Path $asciiAlias -Target $projectRoot | Out-Null
}
if ($asciiAlias -match '[^\x00-\x7F]') { throw 'La ruta temporal también contiene caracteres no ASCII.' }
$output = Join-Path $asciiAlias 'Entregables/RitualAR'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$entryPoint = if ($AuditLicense) { 'RitualARBuild.AuditLicense' } else { 'RitualARBuild.Build' }
$logName = if ($AuditLicense) { 'AuditLicense.log' } else { 'BuildAndroid.log' }
$buildProcess = Start-Process -FilePath $UnityEditor -ArgumentList @(
    '-batchmode', '-projectPath', ('"' + (Join-Path $asciiAlias 'ARCompanion') + '"'),
    '-buildTarget', 'Android', '-executeMethod', $entryPoint, '-quit',
    '-logFile', ('"' + (Join-Path $output $logName) + '"')
) -WindowStyle Hidden -PassThru
Write-Output ('Compilación Android iniciada. PID: ' + $buildProcess.Id)
Write-Output ('Destino: ' + (Join-Path $projectRoot 'Entregables/RitualAR'))
