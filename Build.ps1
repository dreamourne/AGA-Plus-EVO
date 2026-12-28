param([switch]$Test,[switch]$Package)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 $csc="$env:windir/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
 $files=(Get-ChildItem src/*.cs | Sort-Object Name).FullName
 $stage=New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ("AGA Plus 1.4.1 Тест "+[guid]::NewGuid().ToString('N')))
 Copy-Item presets $stage.FullName -Recurse
 $flags='/r:System.Runtime.dll','/r:System.Runtime.InteropServices.WindowsRuntime.dll',"/r:$env:windir\System32\WinMetadata\Windows.Gaming.winmd","/r:$env:windir\System32\WinMetadata\Windows.Foundation.winmd",'/r:System.IO.Compression.dll','/r:System.Web.Extensions.dll','/nologo','/platform:x64','/resource:assets/GT.png,GT.png','/win32icon:assets/Assist.ico','/codepage:65001'
 $version='1.4.1'
 if($Test -or $Package){ & "$PSScriptRoot/tests/Check-Steering.ps1" }
 if($Test){
  foreach($suite in 'UpdateTests','VibrationTests','RuntimeTests','UniversalTests','ReleaseTests'){
   $entry=@{UpdateTests="UpdateTests";VibrationTests='VibrationTests';RuntimeTests='RT';UniversalTests='Runner';ReleaseTests='ReleaseTests'}[$suite]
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
 $meta=(Get-Item "$app/AGAPlus.exe").VersionInfo
 if($meta.ProductVersion -cne $version -or $meta.ProductName -cne 'AGA Plus'){throw "Version metadata mismatch"}
 "AGA Plus $version /  Windows x64","SHA256 AGAPlus.exe $hash" | Set-Content "$app/VERSION.txt" -Encoding UTF8
 $outDir='dist'
 New-Item -ItemType Directory -Force $outDir | Out-Null
 if($Package){
  Copy-Item docs/START*.txt,docs/NOTICES.md $app.FullName
  $zip="$outDir/AGA-Plus-v$version-Portable.zip"
  Compress-Archive -LiteralPath $app.FullName -DestinationPath $zip -Force
  "$((Get-FileHash $zip).Hash)  $(Split-Path $zip -Leaf)" | Set-Content "$outDir/SHA256SUMS.txt" -Encoding ascii
 }
 Copy-Item $app.FullName -Destination $outDir -Recurse -Force
} finally {Pop-Location}
