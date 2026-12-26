# RC4 pins the reviewed sweep, brake and output changes separately from the archived Stable manifest. Ignore line endings and outer whitespace.
$ErrorActionPreference='Stop'
foreach($line in Get-Content "$PSScriptRoot/rc4-regions.txt"){
 $file,$from,$to,$expected=$line.Split('|')
 $s=[IO.File]::ReadAllText("$PSScriptRoot/../src/$file").Replace([string][char]13,'')
 # Verify the exact RC3 interlocks, then compare the enclosed RC2 code to Stable.
 if($file -eq 'Window.cs'){
  $guard="    SceneTick(ref active,t,r);"+[char]10+"    UpdatePlus(ok,active,t,dt,r.raw);"
  $axis='AutoAxis(t,active&&(sweep.Busy||t<permitUntil),r.state'
  if(!$s.Contains($guard) -or !$s.Contains($axis)){throw 'Missing RC3 session gate'}
  $s=$s.Replace($guard,'    UpdatePlus(ok,active,t,dt,r.raw);').Replace($axis,'AutoAxis(t,active,r.state')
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
