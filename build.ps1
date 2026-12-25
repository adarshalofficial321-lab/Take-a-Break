$ErrorActionPreference="Stop"
& "$PSScriptRoot\build-windows.ps1"
& "$PSScriptRoot\build-android.ps1"
& "$PSScriptRoot\build-installer.ps1"