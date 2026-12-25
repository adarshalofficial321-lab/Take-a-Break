$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$compiler=Join-Path $PSScriptRoot 'tools\inno\ISCC.exe'
if(!(Test-Path $compiler)){throw 'Put Inno Setup 6 in tools\inno before building the installer.'}
& $compiler /Qp windows\installer.iss
if($LASTEXITCODE){throw 'Installer build failed'}
Get-Item 'build\Take a Break Setup.exe' | Select-Object Name,Length