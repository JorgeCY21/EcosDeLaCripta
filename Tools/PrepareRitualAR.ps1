param(
    [string]$LabProject = (Join-Path $PSScriptRoot '../../realidadAumentada/Solar')
)
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$mobileRoot = Join-Path $projectRoot 'ARCompanion'
$sdkSource = Join-Path $LabProject 'Packages/com.ptc.vuforia.engine-11.4.4.tgz'
$licenseSource = Join-Path $LabProject 'Assets/Resources/VuforiaConfiguration.asset'
if (!(Test-Path -LiteralPath $sdkSource)) { throw 'Falta el SDK Vuforia 11.4.4. Indica -LabProject con la ruta del proyecto Solar.' }
if (!(Test-Path -LiteralPath $licenseSource)) { throw 'Falta la configuración local de Vuforia del laboratorio.' }
foreach ($relative in @('Packages','ProjectSettings','Assets/Resources','Assets/Shared/Resources','Local')) {
    New-Item -ItemType Directory -Path (Join-Path $mobileRoot $relative) -Force | Out-Null
}
Copy-Item -LiteralPath $sdkSource -Destination (Join-Path $mobileRoot 'Packages/com.ptc.vuforia.engine-11.4.4.tgz')
# Local only: ignored by Git. The key is never printed or embedded in source scripts.
Copy-Item -LiteralPath $licenseSource -Destination (Join-Path $mobileRoot 'Assets/Resources/VuforiaConfiguration.asset')
Copy-Item -LiteralPath $licenseSource -Destination (Join-Path $mobileRoot 'Local/VuforiaConfiguration.asset')
foreach ($script in @('RitualProtocol.cs','RitualPuzzle.cs','RitualUI.cs','RitualRelic.cs')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot "Assets/Scripts/Ritual/$script") -Destination (Join-Path $mobileRoot "Assets/Shared/$script")
    $scriptMeta = Join-Path $projectRoot "Assets/Scripts/Ritual/$script.meta"
    if (Test-Path -LiteralPath $scriptMeta) { Copy-Item -LiteralPath $scriptMeta -Destination (Join-Path $mobileRoot "Assets/Shared/$script.meta") }
}
Copy-Item -LiteralPath (Join-Path $projectRoot 'Assets/Resources/RitualSeal.png') -Destination (Join-Path $mobileRoot 'Assets/Shared/Resources/RitualSeal.png')
$markerMeta = Join-Path $projectRoot 'Assets/Resources/RitualSeal.png.meta'
if (Test-Path -LiteralPath $markerMeta) { Copy-Item -LiteralPath $markerMeta -Destination (Join-Path $mobileRoot 'Assets/Shared/Resources/RitualSeal.png.meta') }
Write-Output 'Ritual AR preparado: SDK, licencia local y recursos compartidos. Abre ARCompanion con Unity 6000.6.0f1.'
