param([string]$OutputFolder='release',[switch]$StaticOnly)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$bundle=Join-Path $OutputFolder 'WindowPet_1.5'
if(Test-Path -LiteralPath $bundle){throw "An export already exists. Choose a new -OutputFolder."}
$version='1.5.0'
foreach($file in 'WindowPet.App.exe','tools\WindowPet.exe'){
    if((Get-Item -LiteralPath $file).VersionInfo.FileVersion -ne "$version.0"){throw "Build WindowPet 1.5 first."}
}
# Use the same payload rules as the updater and reject linked or extra inputs before copying.
$payloadNames=@('WindowPet.App.exe','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','WebView2Loader.dll','素材署名.md','使用说明.md')
foreach($directory in @('ui','vendor')){
    $folder=Get-Item -LiteralPath $directory -Force
    if(!$folder.PSIsContainer -or ($folder.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "Invalid payload folder: $directory"}
    foreach($item in Get-ChildItem -LiteralPath $directory -Force){
        if($item.PSIsContainer){throw "Unexpected payload subdirectory: $directory"}
        $payloadNames+="$directory/$($item.Name)"
    }
}
$launcher=Get-Item -LiteralPath 'tools\WindowPet.exe' -Force
if($launcher.PSIsContainer -or ($launcher.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Invalid launcher file'}
$updater=[Reflection.Assembly]::LoadFrom($launcher.FullName).GetType('WindowPet.Updates',$true)
$flags=[Reflection.BindingFlags]'NonPublic,Static'
$allow=$updater.GetMethod('Allowed',$flags)
foreach($name in $payloadNames){
    $item=Get-Item -LiteralPath $name -Force
    if($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $item.Length -eq 0 -or !$allow.Invoke($null,[object[]]@([string]$name))){
        throw "Invalid payload file: $name"
    }
}
foreach($name in $updater.GetField('Required',$flags).GetValue($null)){
    if($name -cnotin $payloadNames){throw "Missing required payload file: $name"}
}
$payload=Join-Path $bundle "versions\$version"
$null=New-Item -Path $payload -ItemType Directory -Force
Copy-Item -LiteralPath $launcher.FullName -Destination $bundle
foreach($name in $payloadNames){
    $dest=Join-Path $payload $name
    $null=New-Item -Path (Split-Path -Parent $dest) -ItemType Directory -Force
    Copy-Item -LiteralPath $name -Destination $dest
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
if($StaticOnly){
    Add-Type -AssemblyName System.IO.Compression,System.IO.Compression.FileSystem
    $zipName="WindowPet-$version-win-x64.zip"
    $zipPath=Join-Path (Split-Path -Parent $base) $zipName
    $hashPath="$zipPath.sha256"
    if((Test-Path -LiteralPath $zipPath) -or (Test-Path -LiteralPath $hashPath)){throw 'Choose an unused archive output folder.'}
    $stream=[IO.File]::Open($zipPath,[IO.FileMode]::CreateNew)
    try {
        $zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create,$true,[Text.Encoding]::UTF8)
        try {
            foreach($entry in ($entries | Sort-Object file)){
                $name=$entry.file.Replace('\','/')
                $null=[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $base $entry.file),$name,[IO.Compression.CompressionLevel]::Optimal)
            }
        } finally {if($zip){$zip.Dispose()}}
    } finally {$stream.Dispose()}
    $digest=(Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
    Set-Content -LiteralPath $hashPath -Value "$digest  $zipName" -Encoding ascii
    Write-Output "Created local static package $zipName without running WindowPet."
    return
}
$proc=Start-Process -FilePath (Join-Path $base 'WindowPet.exe') -ArgumentList '--check' -WorkingDirectory $base -WindowStyle Hidden -PassThru
$null=$proc.Handle
if(!$proc.WaitForExit(320000)){ $proc.Kill(); throw "Launcher check timeout" }
if($proc.ExitCode -ne 0){throw "Launcher check failed $($proc.ExitCode)"}
Write-Output 'PASS portable WindowPet.exe --check' | Tee-Object -FilePath 'evidence\portable.txt'
