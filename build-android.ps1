New-Item -Type Directory -Force (Join-Path $PSScriptRoot "build") | Out-Null
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
function Invoke-BuildStep {param([string]$Program,[string[]]$Parameters)
& $Program @Parameters
if($LASTEXITCODE -ne 0){throw "$Program failed"}
}
$env:JAVA_HOME=(Resolve-Path "tools\jdk17*").Path
$jdk="$env:JAVA_HOME\bin"
$bt="$PSScriptRoot\tools\android-15"
$api="$PSScriptRoot\tools\android-35\android.jar"
if(!(Test-Path tools\private.p12)){throw "Missing personal signing key"}
$work="build\android-auto"
$out="build\Take a Break.apk"
$manifest="android\AndroidManifest.xml"
$sources=@("android\Counter.java","android\Face.java","android\Main.java","android\auto\Mode.java","android\Guard.java")
New-Item -ItemType Directory -Force "$work\classes" | Out-Null
Invoke-BuildStep "$jdk\javac.exe" (@("-encoding","UTF-8","-g:none","-source","8","-target","8","-bootclasspath","$api;$bt\core-lambda-stubs.jar","-d","$work\classes")+$sources)
Invoke-BuildStep "$jdk\jar.exe" @("cf","$work\app.jar","-C","$work\classes",".")
Invoke-BuildStep "$jdk\java.exe" @("-cp","$bt\lib\d8.jar","com.android.tools.r8.D8","--release","--min-api","26","--lib",$api,"--output",$work,"$work\app.jar")
Invoke-BuildStep "$bt\aapt2.exe" @("compile","-o","$work\resources.zip","--dir","android\res")
Invoke-BuildStep "$bt\aapt2.exe" @("link","-I",$api,"--manifest",$manifest,"-o","$work\raw.apk","$work\resources.zip")
Push-Location $work
try{Invoke-BuildStep "$bt\aapt.exe" @("add","raw.apk","classes.dex")}finally{Pop-Location}
Invoke-BuildStep "$bt\zipalign.exe" @("-f","4","$work\raw.apk","$work\aligned.apk")
Invoke-BuildStep "$jdk\java.exe" @("-jar","$bt\lib\apksigner.jar","sign","--v4-signing-enabled","false","--ks","tools\private.p12","--ks-pass","file:tools\private.txt","--out",$out,"$work\aligned.apk")
Invoke-BuildStep "$jdk\java.exe" @("-jar","$bt\lib\apksigner.jar","verify","--verbose",$out)
Get-Item $out | Select-Object Name,Length