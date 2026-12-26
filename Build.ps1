param([switch]$Test,[switch]$Package)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 $csc="$env:windir/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
 $files=(Get-ChildItem src/*.cs | Sort-Object Name).FullName
 $stage=New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ("AGA Beta 1 Тест "+[guid]::NewGuid().ToString('N')))
 Copy-Item presets $stage.FullName -Recurse
 $flags='/nologo','/platform:x64','/resource:assets/GT.png,GT.png','/win32icon:assets/Assist.ico','/codepage:65001'
 if($Test -or $Package){ & "$PSScriptRoot/tests/Check-Steering.ps1" }
 if($Test){
  foreach($suite in 'RuntimeTests','UniversalTests','ReleaseTests'){
   $entry=@{RuntimeTests='RT';UniversalTests='Runner';ReleaseTests='ReleaseTests'}[$suite]
   $target=Join-Path $stage.FullName "$suite.exe"
   & $csc $flags /target:exe "/main:$entry" "/out:$target" $files "tests\$suite.cs"
   if($LASTEXITCODE){throw "Test build failed"}
   Push-Location $stage.FullName
   try{& $target;if($LASTEXITCODE){throw "$suite failed"}}finally{Pop-Location}
  }
  Write-Output $stage.FullName
  if(!$Package){return}
 }
 $app=New-Item -ItemType Directory -Path "$stage/AGA-Plus"
 Copy-Item presets $app.FullName -Recurse
 Copy-Item LICENSE.txt $app.FullName
 & $csc $flags /target:winexe "/out:$app/AGAPlus.exe" $files
 if($LASTEXITCODE){throw "Build failed"}
 $hash=(Get-FileHash "$app/AGAPlus.exe").Hash
 "AGA Plus 1.3.0-beta.1 /  Windows x64","SHA256 AGAPlus.exe $hash" | Set-Content "$app/VERSION.txt" -Encoding UTF8
 New-Item -ItemType Directory -Force dist | Out-Null
 if($Package){
  Copy-Item docs/START*.txt,docs/NOTICES.md $app.FullName
  $zip='dist/AGA-Plus-v1.3.0-beta.1-Portable.zip'
  Compress-Archive -LiteralPath $app.FullName -DestinationPath $zip -Force
  "$((Get-FileHash $zip).Hash)  $(Split-Path $zip -Leaf)" | Set-Content dist/SHA256SUMS.txt -Encoding ascii
 }
 Copy-Item $app.FullName -Destination dist -Recurse -Force
} finally {Pop-Location}
