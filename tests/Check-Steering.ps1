# RC4 pins the reviewed sweep, brake and output changes separately from the archived Stable manifest. Ignore line endings and outer whitespace.
$ErrorActionPreference='Stop'
foreach($line in Get-Content "$PSScriptRoot/rc4-regions.txt"){
 $file,$from,$to,$expected=$line.Split('|')
 $s=[IO.File]::ReadAllText("$PSScriptRoot/../src/$file").Replace([string][char]13,'')
 # Only the scheduled wait may differ from the pinned pump. Validate both branches.
 if($file -eq 'Worker.cs' -and $from -eq ' sealed class Pump:'){
  $fast='quit.WaitOne(wasPad&&output&&latest!=null&&latest.online&&config.action==0?1:Math.Max(1,5-(int)((clock.Elapsed.TotalSeconds-now)*1000)));'
  if(!$s.Contains($fast)){throw 'Missing low latency polling or calibration guard'}
  $s=$s.Replace($fast,'quit.WaitOne(Math.Max(1,5-(int)((clock.Elapsed.TotalSeconds-now)*1000)));')
 }
 # Verify the exact RC3 interlocks, then compare the enclosed steering code to Stable.
 if($file -eq 'Window.cs'){
  if($from -eq '  Tuning CaptureTuning'){
   $slot='return new Tuning{port=SessionPad(),enabled=enable.Checked'
   if(!$s.Contains($slot)){throw 'Missing controller selector'}
   $s=$s.Replace($slot,'return new Tuning{enabled=enable.Checked')
  }
  $guard="    SceneTick(ref active,t,r);"+[char]10+"    UpdatePlus(ok,active,t,dt,r.raw);"
  $axis='AutoAxis(t,active&&(sweep.Busy||t<permitUntil),r.state'
  if(!$s.Contains($guard) -or !$s.Contains($axis)){throw 'Missing RC3 session gate'}
  $s=$s.Replace($guard,'    UpdatePlus(ok,active,t,dt,r.raw);').Replace($axis,'AutoAxis(t,active,r.state')
 }
 # Compare with the frozen release after restoring ONLY its previous vibration block.
 if($file -eq 'Dashboard.cs'){
  $call='   feedback.Permit(active&&output&&t-bind>=9?t+.15:0);'
  if(!$s.Contains($call)){throw 'Missing haptic permission check'}
  $legacy=@'
   if(t>=nextBuzz){
    nextBuzz=t+.045;
    if(rumble.Checked&&output&&active&&slot>=0&&feed.speed>5&&t-bind>=9){
     double k=power.Value*.01;
     feedback.Send(slot,k*U((feed.spin-.08)*2),k*Math.Max(feed.abs?.85:0,feed.rumble));
    }else feedback.Stop();
   }
'@
  $s=$s.Replace($call,$legacy.Replace([string][char]13,''))
 }
 $start=$s.IndexOf($from,[StringComparison]::Ordinal)
 $end=if($to){$s.IndexOf($to,$start,[StringComparison]::Ordinal)}else{$s.Length}
 if($start -lt 0 -or $end -le $start){throw "Missing boundary in $file"}
 $bytes=[Text.Encoding]::UTF8.GetBytes($s.Substring($start,$end-$start).Trim())
 $sha=[Security.Cryptography.SHA256]::Create()
 try{$actual=[BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-','')}finally{$sha.Dispose()}
 if($actual -ne $expected){throw "Steering baseline changed in $file at $from"}
}
Write-Output 'PASS RC4 steering, Drift, calibration and command loop source checks'
