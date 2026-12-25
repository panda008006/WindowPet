$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path $PSScriptRoot)
$dest=Join-Path $pwd 'evidence'
$null=New-Item -ItemType Directory -Path $dest -Force
$proc=Start-Process -FilePath (Join-Path $pwd 'WindowPet.App.exe') -ArgumentList '--studio-check' -PassThru -WindowStyle Hidden -RedirectStandardError (Join-Path $dest 'studio-error.txt') -RedirectStandardOutput (Join-Path $dest 'studio.txt')
$null=$proc.Handle
if (!$proc.WaitForExit(420000)) { $proc.Kill(); throw 'Studio check timeout' }
$proc.WaitForExit()
Get-Content "$dest\studio*.txt" -Encoding UTF8
Write-Output "STUDIO_EXIT=$($proc.ExitCode)"
if($proc.ExitCode -ne 0){throw "Studio failure $($proc.ExitCode)"}