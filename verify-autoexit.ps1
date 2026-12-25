$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fw="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$dir=Join-Path $PWD 'build\exit-test'
New-Item -Type Directory -Force $dir | Out-Null
$src=(Get-Content windows\Guard.cs -Raw -Encoding utf8).Replace('Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ReelGuard"','AppDomain.CurrentDomain.BaseDirectory,"scratch"').Replace('ReelGuard_v1','RGTest_v1').Replace('ReelGuard_show','RGTest_show')
$src=$src.Replace("dashboard();requestSync();return;","dashboard();return;").Replace("if(DateTime.UtcNow>=due)","if(false)")
Set-Content "$dir\Guard.cs" $src -Encoding utf8
Set-Content "$dir\standin.cs" 'class Standin {static void Main(){System.Threading.Thread.Sleep(12000);}}' -Encoding ascii
& "$fw\csc.exe" /nologo /target:winexe "/out:$dir\RGSyntheticGame.exe" "$dir\standin.cs"
if($LASTEXITCODE){throw 'Test app failed to build'}
& "$fw\csc.exe" /nologo /target:winexe "/out:$dir\RGTest.exe" /r:System.Web.Extensions.dll /r:System.Security.dll "/r:$fw\WPF\UIAutomationClient.dll" "/r:$fw\WPF\UIAutomationTypes.dll" "/r:$fw\WPF\WindowsBase.dll" "$dir\Guard.cs" windows\Monitor.cs windows\Sync.cs windows\Dashboard.cs windows\Account.cs
if($LASTEXITCODE){throw 'Test app failed to build'}
New-Item -ItemType Directory -Force "$dir\scratch" | Out-Null
$settings="$dir\scratch\account-v7"
Add-Type -AssemblyName System.Security
$dummySecret=[Convert]::ToBase64String([Security.Cryptography.ProtectedData]::Protect([Text.Encoding]::UTF8.GetBytes("dummy"),$null,[Security.Cryptography.DataProtectionScope]::CurrentUser))
function Set-Fixture([string]$on){
  Set-Content -LiteralPath $settings -Value @("test",$dummySecret,"100",([DateTime]::UtcNow.AddMinutes(330).ToString("yyyyMMdd")),"12","20","0","RGSyntheticGame.exe","1",$on,"none") -Encoding ascii
}
function Start-Fixture {param($manual=$false)
 if($manual){return Start-Process -FilePath "$dir\RGTest.exe" -WindowStyle Hidden -PassThru}
 return Start-Process -FilePath "$dir\RGTest.exe" -ArgumentList "--tray" -WindowStyle Hidden -PassThru
}
$jobs=@()
try{
 Set-Fixture "0"
 $dummy=Start-Process -FilePath "$dir\RGSyntheticGame.exe" -WindowStyle Hidden -PassThru
 $jobs+=$dummy
 $disabled=Start-Fixture
 $jobs+=$disabled
 if($disabled.WaitForExit(4300)){throw "Unwanted exit"}
 $disabled.Kill();$disabled.WaitForExit()
 "PASS disabled"
 Set-Fixture "1"
 $enabled=Start-Fixture
 $jobs+=$enabled
 if(!$enabled.WaitForExit(6000) -or $enabled.ExitCode -ne 0 -or $dummy.HasExited){throw "Automatic exit failed"}
 $profileLines=Get-Content $settings
 if($profileLines[6] -ne '1' -or $profileLines[4] -ne '12' -or $profileLines[5] -ne '20'){throw 'State not saved'}
 "PASS detected background program, exited, saved counts"
 $dummy.WaitForExit()
 $automatic=Start-Fixture
 $jobs+=$automatic
 if(!$automatic.WaitForExit(3000) -or $automatic.ExitCode -ne 0){throw 'Automatic restart was not suppressed'}
 $manual=Start-Fixture $true
 $jobs+=$manual
 if($manual.WaitForExit(4100) -or (Get-Content $settings)[6] -ne '0'){throw 'Manual restart failed'}
 "PASS stayed off at startup and resumed on manual launch"
}finally{foreach($job in $jobs){if(!$job.HasExited){$job.Kill();$job.WaitForExit()}}}