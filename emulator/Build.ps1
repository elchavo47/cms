param([string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = if (Test-Path $vswhere) { & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1 }
if (-not $msbuild) { throw 'Visual Studio 2022 Build Tools ve .NET Framework 4.8 targeting pack kurulu olmalı.' }
& $msbuild (Join-Path $PSScriptRoot 'Emulator\DarkOrbit.csproj') "/p:Configuration=$Configuration" /v:minimal /nologo
if ($LASTEXITCODE -ne 0) { throw 'Emülatör derlenemedi.' }
& $msbuild (Join-Path $PSScriptRoot 'Panel\GLOCK.Control.csproj') "/p:Configuration=$Configuration" /v:minimal /nologo
if ($LASTEXITCODE -ne 0) { throw 'Panel derlenemedi.' }
$run = Join-Path $PSScriptRoot 'Run'
# Remove filenames from the earlier console-based package so operators cannot launch the wrong binary.
foreach ($legacyName in @('DarkOrbit.exe', 'DarkOrbit.exe.config', 'DarkOrbit.pdb', 'GLOCK.Control.exe', 'GLOCK.Control.exe.config', 'GLOCK.Control.pdb')) {
    $legacyPath = Join-Path $run $legacyName
    if (Test-Path -LiteralPath $legacyPath) { Remove-Item -LiteralPath $legacyPath -Force }
}
Get-ChildItem (Join-Path $PSScriptRoot "Emulator\bin\$Configuration") -File | Where-Object { $_.Extension -in '.exe', '.dll', '.pdb', '.config' } | ForEach-Object {
    $target = Join-Path $run $_.Name
    # Keep an operator's database configuration on subsequent builds.
    if ($_.Name -ne 'DarkOrbit.Server.exe.config' -or -not (Test-Path -LiteralPath $target)) { Copy-Item -LiteralPath $_.FullName -Destination $target -Force }
}
Write-Host 'Hazır: Run\GLOCK PvP Emulator.exe'
