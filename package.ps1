param([string]$OutputFolder='release')
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$bundle=Join-Path $OutputFolder 'WindowPet_v0.1.2'
if(Test-Path -LiteralPath $bundle){throw "An export already exists. Choose a new -OutputFolder."}
$version='0.1.2'
foreach($file in 'WindowPet.App.exe','tools\WindowPet.exe'){
    if((Get-Item -LiteralPath $file).VersionInfo.FileVersion -ne "$version.0"){throw "Build 7.4 first."}
}
$payload=Join-Path $bundle "versions\$version"
$null=New-Item -Path $payload -ItemType Directory -Force
Copy-Item -LiteralPath 'tools\WindowPet.exe' -Destination $bundle
foreach($file in 'WindowPet.App.exe','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','WebView2Loader.dll','ui','vendor','素材署名.md','使用说明.md'){
    Copy-Item -LiteralPath $file -Destination $payload -Recurse
}
Set-Content -LiteralPath (Join-Path $bundle 'active.txt') -Value $version -Encoding ascii -NoNewline
Set-Content -LiteralPath (Join-Path $bundle 'layout.txt') -Value 'windowpet-1' -Encoding ascii -NoNewline
$base=(Resolve-Path -LiteralPath $bundle).Path
$null=New-Item -ItemType Directory -Path 'evidence' -Force
$entries=Get-ChildItem -LiteralPath $base -File -Recurse | ForEach-Object {
    [PSCustomObject]@{file=$_.FullName.Substring($base.Length+1); bytes=$_.Length; sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}
}
$entries|ConvertTo-Json|Set-Content -LiteralPath 'evidence\manifest.json' -Encoding utf8
Write-Output "Exported $($entries.Count) files to $base"
$proc=Start-Process -FilePath (Join-Path $base 'WindowPet.exe') -ArgumentList '--check' -WorkingDirectory $base -WindowStyle Hidden -PassThru
$null=$proc.Handle
if(!$proc.WaitForExit(320000)){ $proc.Kill(); throw "Launcher check timeout" }
if($proc.ExitCode -ne 0){throw "Launcher check failed $($proc.ExitCode)"}
Write-Output 'PASS portable WindowPet.exe --check' | Tee-Object -FilePath 'evidence\portable.txt'
