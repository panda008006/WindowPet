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
