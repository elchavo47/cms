param([string]$BinaryDirectory)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$binarySource = if ([String]::IsNullOrWhiteSpace($BinaryDirectory)) { Join-Path $root 'Run' } else { $BinaryDirectory }
$testDir = Join-Path $root 'work\smoke-tests'
New-Item -ItemType Directory -Force $testDir | Out-Null
Copy-Item (Join-Path $binarySource '*') $testDir -Force
# The startup-failure check must never use the operator's real database credentials.
$testIdentity = '__glock_smoke_' + [Guid]::NewGuid().ToString('N')
@"
<configuration><startup><supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.8" /></startup><appSettings>
<add key="Database.Host" value="127.0.0.1"/><add key="Database.Port" value="3306"/><add key="Database.User" value="$testIdentity"/><add key="Database.Password" value="$testIdentity"/><add key="Database.Name" value="$testIdentity"/>
</appSettings></configuration>
"@ | Set-Content (Join-Path $testDir 'DarkOrbit.Server.exe.config') -Encoding UTF8
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$vs = & $vswhere -latest -products * -property installationPath
$compiler = Join-Path $vs 'MSBuild\Current\Bin\Roslyn\csc.exe'
& $compiler /nologo /target:exe /out:"$testDir\SmokeTests.exe" /r:"$testDir\GLOCK PvP Emulator.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Net.Http.dll (Join-Path $PSScriptRoot 'SmokeTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Tests did not compile.' }
Push-Location $testDir
try { & '.\SmokeTests.exe'; if ($LASTEXITCODE -ne 0) { throw 'Smoke tests failed.' } } finally { Pop-Location }
