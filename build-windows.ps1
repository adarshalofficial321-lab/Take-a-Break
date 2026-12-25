$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
New-Item -Type Directory -Force build | Out-Null
function Invoke-BuildStep {param([string]$Program,[string[]]$Parameters)
 & $Program @Parameters
 if($LASTEXITCODE -ne 0){throw "$Program failed"}
}
$fw="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
Invoke-BuildStep "$fw\csc.exe" @("/nologo","/target:winexe","/win32icon:windows\brain.ico","/out:build\Take a Break.exe","/r:System.Security.dll","/r:System.Web.Extensions.dll","/r:$fw\WPF\UIAutomationClient.dll","/r:$fw\WPF\UIAutomationTypes.dll","/r:$fw\WPF\WindowsBase.dll","windows\*.cs")