param([string]$Scratch)
$ErrorActionPreference='Stop'
if(!$Scratch){throw 'Supply a new isolated scratch directory'}
$Scratch=[IO.Path]::GetFullPath($Scratch)
if(Test-Path -LiteralPath $Scratch){throw 'Scratch directory already exists'}
$null=New-Item -ItemType Directory -Path $Scratch
$env:TEMP=$Scratch; $env:TMP=$Scratch
Set-Location -LiteralPath (Split-Path $PSScriptRoot)
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$out=Join-Path $Scratch 'NativeResourceTests.exe'
& $csc /nologo /main:NativeResourceTests /target:exe /platform:x64 /optimize+ /codepage:65001 /warnaserror+ /reference:System.Drawing.dll,System.Windows.Forms.dll,System.IO.Compression.dll,System.Web.Extensions.dll,System.Net.Http.dll,Microsoft.CSharp.dll "/out:$out" tests\NativeResourceTests.cs src\Layer.cs src\Motion.cs src\Community.cs src\QuickActions.cs
if($LASTEXITCODE){exit $LASTEXITCODE}
& $out (Join-Path $Scratch 'synthetic')
exit $LASTEXITCODE
