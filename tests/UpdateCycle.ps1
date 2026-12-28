param([string]$Profile,[string]$TestRoot=[IO.Path]::GetTempPath())
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/.."
try{
 $d=(New-Item -ItemType Directory -Path (Join-Path $TestRoot ("AGA 1.4 Тест "+[guid]::NewGuid().ToString('N')))).FullName
 $zip=(Resolve-Path "dist/AGA-Plus-v1.4.1-Portable.zip").Path
 $sha=((Get-Content dist/SHA256SUMS.txt -First 1).Split(' ')[0]).ToLowerInvariant()
 if((Get-FileHash $zip).Hash -ne $sha){throw 'ZIP hash'}
 $files=(Get-ChildItem src/*.cs).FullName
 & "$env:windir/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /define:UPDATE_TEST /r:System.Runtime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll "/r:$env:windir\System32\WinMetadata\Windows.Gaming.winmd" "/r:$env:windir\System32\WinMetadata\Windows.Foundation.winmd" /r:System.IO.Compression.dll /r:System.Web.Extensions.dll /nologo /platform:x64 /resource:assets/GT.png,GT.png /win32icon:assets/Assist.ico /codepage:65001 /target:exe /main:CycleTest "/out:$d\AGAPlus.exe" $files tests\UpdateCycle.cs
 if($LASTEXITCODE){throw 'cycle compile'}
 if($Profile){
  foreach($file in 'AGA.ini','Plus.ini','Theme.ini','Hints.ini','AngleHold.ini','Vibration.ini','Triggers.ini','Updates.off','Update-skip.txt','Welcome.rc2','presets','Cars','SteeringLocks'){
   if(Test-Path -LiteralPath "$Profile/$file"){Copy-Item -LiteralPath "$Profile/$file" -Destination $d -Recurse}
  }
 }else{
  Copy-Item presets $d -Recurse
  'False','True','True','True','63','80','False','False','True' | Set-Content "$d/Plus.ini" -Encoding ascii
  '33','72','91','15','10','21' | Set-Content "$d/Vibration.ini" -Encoding ascii
  'RU' | Set-Content "$d/Hints.ini" -Encoding ascii
  'Motorsport'|Set-Content "$d/Theme.ini" -Encoding ascii
  foreach($dir in 'SteeringLocks','Cars'){New-Item -ItemType Directory "$d/$dir" | Out-Null; 'sample'|Set-Content "$d/$dir/car.txt"}
 }
 $before=@{}
 foreach($item in Get-ChildItem $d -Recurse -File -Exclude *.exe){$before[$item.FullName.Substring($d.Length+1)]=(Get-FileHash -LiteralPath $item.FullName).Hash}
 $old=(Get-FileHash "$d/AGAPlus.exe").Hash
 $expected=(Get-FileHash dist/AGA-Plus/AGAPlus.exe).Hash
 foreach($scenario in 'damage','normal'){
  & "$d/AGAPlus.exe" $zip $sha v1.4.1 $scenario
  if($LASTEXITCODE){throw "launch $scenario $LASTEXITCODE"}
  for($i=0;$i -lt 120;$i++){
   if((Test-Path "$d/Update-error.txt") -or (Test-Path "$d/Update-installed.txt")){break}
   Start-Sleep -Milliseconds 100
  }
  if($scenario -eq 'damage'){
   if(!(Test-Path "$d/Update-error.txt") -or (Get-FileHash "$d/AGAPlus.exe").Hash -ne $old){throw 'damaged install'}
   Start-Sleep -Milliseconds 300
   Rename-Item -LiteralPath "$d/Update-error.txt" -NewName failure.txt
   Rename-Item -LiteralPath "$d/AGAPlus.Update.exe" -NewName failed-helper.exe
   'PASS rejection after staged file changed';continue
  }
  if(Test-Path "$d/Update-error.txt"){Get-Content "$d/Update-error.txt";throw 'helper failed'}
  if((Get-FileHash "$d/AGAPlus.exe").Hash -ne $expected -or (Get-FileHash "$d/AGAPlus.previous.exe").Hash -ne $old){throw 'binary mismatch'}
  'PASS child waits for exit and replaces only app'
 }
 for($i=0;$i -lt 220 -and !(Test-Path "$d/restart-ok.txt");$i++){Start-Sleep -Milliseconds 100}
 if(!(Test-Path "$d/restart-ok.txt")){throw "Automatic restart failed"}
 'PASS automatic restart of new binary in check mode'
 $backup=(Get-ChildItem "$d/Backup-update-*.zip" -File).FullName
 $snapshot=Join-Path $d 'r'
 Expand-Archive -LiteralPath $backup -DestinationPath $snapshot
 $p=Start-Process -WindowStyle Hidden -FilePath "$d/AGAPlus.exe" -ArgumentList check -PassThru -Wait
 if($p.ExitCode -ne 0){throw 'startup failed'}
 foreach($key in $before.Keys){foreach($path in $d,$snapshot){if((Get-FileHash -LiteralPath "$path/$key").Hash -ne $before[$key]){throw "profile mismatch $key"}}}
 "PASS all $($before.Count) profile files and backup identical after startup"
 Copy-Item -LiteralPath "$d/AGAPlus.previous.exe" -Destination "$d/AGAPlus.exe" -Force
 & "$d/AGAPlus.exe" rollback
 if($LASTEXITCODE -ne 0){throw 'rollback'}
 'PASS rollback suspends auto-update'
 $d
}finally{Pop-Location}
