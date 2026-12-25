$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force Release | Out-Null
$files=@('Take a Break Setup.exe','Take a Break.apk')
foreach($name in $files){
  Copy-Item -LiteralPath "build\$name" -Destination "Release\$name" -Force
  if((Get-FileHash "build\$name").Hash -ne (Get-FileHash "Release\$name").Hash){throw "Copy mismatch for $name"}
}
Copy-Item -LiteralPath "Release\Take a Break.apk" -Destination 'Take a Break.apk' -Force
Get-FileHash -LiteralPath 'Release\Take a Break Setup.exe','Release\Take a Break.apk' | ForEach-Object { $_.Hash+'  '+[IO.Path]::GetFileName($_.Path) } | Set-Content SHA256SUMS.txt -Encoding ascii
Compress-Archive -Path 'Release\Take a Break Setup.exe','Release\Take a Break.apk','START-HERE.txt','SHA256SUMS.txt' -DestinationPath 'Take a Break-private.zip' -Force
Compress-Archive -Path windows,android,server,build.ps1,build-android.ps1,build-windows.ps1,build-installer.ps1,package-release.ps1,test.mjs,account-test.mjs,verify-autoexit.ps1,START-HERE.txt -DestinationPath 'Take a Break-source.zip' -Force
Get-ChildItem Release | Select-Object Name,Length