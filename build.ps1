param([switch]$ReuseCache,[switch]$CompileOnly)
$ErrorActionPreference='Stop'
$null=New-Item -Path (Join-Path $PSScriptRoot 'evidence') -ItemType Directory -Force
Set-Location -LiteralPath $PSScriptRoot
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if ((Get-FileHash -LiteralPath pet.zip -Algorithm SHA256).Hash -ne 'FB2FFDC5FB74C225AB9A6C4FB4D44C047DC2C1358767C074FF34312F0857652F') {
    throw 'Unexpected character archive. Review the source art and manifest.'
}
if ((Get-FileHash -LiteralPath packs/sha256.json).Hash -ne 'EE7AD80B1F0F80D0C75CBA1CCD8F1DDA2AF3862ABA7F7E43C20C030273584163') {throw 'Source index changed'}
$index=Get-Content packs/sha256.json -Encoding UTF8 -Raw | ConvertFrom-Json
$resources=@('/resource:cache\naitang.zip,naitang.zip')
if(!$ReuseCache) {
    & python tools/kitten.py
    if($LASTEXITCODE -ne 0){throw 'Kitten cache failed'}
}
foreach($key in @('claude','gpt')) {
    foreach($i in 0..11) {
        $base=$key+'-'+$i.ToString('00')
        $src=$base+'.webp'
        if ((Get-FileHash -LiteralPath "packs/$src").Hash -ne $index.$src) {throw "Invalid $src"}
        $resources+="/resource:cache\$base.zip,$base.zip"
    }
}
if(!$ReuseCache) {
    $net=Split-Path $compiler
    & $compiler /nologo /platform:x64 /optimize+ /codepage:65001 /warnaserror+ /lib:"$net\WPF" /reference:PresentationCore.dll,WindowsBase.dll,System.Xaml.dll,System.IO.Compression.dll /out:tools\Decode.exe tools\Decode.cs
    if($LASTEXITCODE -ne 0){throw 'Decoder compile failed'}
    & .\tools\Decode.exe
    if($LASTEXITCODE -ne 0){throw 'Sheet check failed'}
}
& $compiler @resources /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /warnaserror+ /win32icon:icon.ico /resource:pet.zip,pet.zip /reference:Microsoft.Web.WebView2.Core.dll,Microsoft.Web.WebView2.WinForms.dll,System.Web.Extensions.dll,System.Net.Http.dll,Microsoft.CSharp.dll,System.Windows.Forms.dll,System.Drawing.dll,System.IO.Compression.dll /out:WindowPet.App.exe src\Updates.cs src\Studio.cs src\Community.cs src\Motion.cs src\Layer.cs src\Pet.cs src\QuickActions.cs tests\Check.cs
if ($LASTEXITCODE -ne 0) {throw 'Compile failed'}
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /warnaserror+ /win32icon:icon.ico /reference:System.Web.Extensions.dll,System.Net.Http.dll,System.Windows.Forms.dll,System.IO.Compression.dll /out:tools\WindowPet.exe src\Updates.cs src\Launcher.cs
if ($LASTEXITCODE -ne 0) {throw 'Launcher compile failed'}
if($CompileOnly){
    Write-Output 'WindowPet 1.5 compilation completed. Native self-check not run.'
    return
}
$process=Start-Process -FilePath (Join-Path $PSScriptRoot 'WindowPet.App.exe') -ArgumentList '--check' -PassThru -WindowStyle Hidden -RedirectStandardError (Join-Path $env:TEMP 'WindowPet74-check-error.txt') -RedirectStandardOutput (Join-Path $env:TEMP 'WindowPet74-check-out.txt')
$null=$process.Handle
if (!$process.WaitForExit(300000)) { $process.Kill(); throw 'Check timed out' }
Get-Content (Join-Path $env:TEMP 'WindowPet74-check-*.txt') -Encoding UTF8 | Tee-Object -FilePath (Join-Path $PSScriptRoot 'evidence/native.txt')
if ($process.ExitCode -ne 0) {throw "Check failed: $($process.ExitCode)"}
Write-Output 'WindowPet 1.5 check passed'