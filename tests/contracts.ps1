$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path $PSScriptRoot)
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$compilerOpts=@('/nologo','/target:exe','/platform:x64','/optimize+','/codepage:65001','/warnaserror+','/reference:System.Web.Extensions.dll,System.Net.Http.dll,Microsoft.CSharp.dll,System.Windows.Forms.dll,System.Drawing.dll,System.IO.Compression.dll')
& $compiler @compilerOpts /out:tests\PackageTest.exe src\Community.cs src\Motion.cs tests\PackageTest.cs
if($LASTEXITCODE -ne 0){throw 'Package test compile failed'}
& .\tests\PackageTest.exe
if($LASTEXITCODE -ne 0){throw 'Package test failed'}
& $compiler @compilerOpts /out:tests\UpdateTests.exe src\Updates.cs tests\UpdateTests.cs
if($LASTEXITCODE -ne 0){throw 'Updater test compile failed'}
& .\tests\UpdateTests.exe
if($LASTEXITCODE -ne 0){throw 'Updater checks failed'}

$launcherScratch=Join-Path ([System.IO.Path]::GetTempPath()) ('WindowPet-launcher-contracts-'+[guid]::NewGuid().ToString('N'))
$null=New-Item -ItemType Directory -Path $launcherScratch
$cscOutput=Join-Path $launcherScratch 'LauncherTests.exe'
& $compiler @compilerOpts /main:LauncherTests "/out:$cscOutput" src\Updates.cs src\Launcher.cs tests\LauncherTests.cs
if($LASTEXITCODE -ne 0){throw 'Launcher tests compile failed'}
& $cscOutput (Join-Path $launcherScratch 'fake-installs')
if($LASTEXITCODE -ne 0){throw 'Launcher checks failed'}

& $compiler @compilerOpts /main:PointerConcurrencyTests "/out:$launcherScratch\PointerConcurrencyTests.exe" src\Updates.cs tests\PointerConcurrencyTests.cs
if($LASTEXITCODE -ne 0){throw 'Pointer concurrency tests compile failed'}
& "$launcherScratch\PointerConcurrencyTests.exe" (Join-Path $launcherScratch 'pointer-fixtures')
if($LASTEXITCODE -ne 0){throw 'Pointer concurrency checks failed'}
