# Contributing

Use a separate checkout and run `.\Build.ps1 -Test -Package` on Windows x64. Include a focused test and a short explanation of the input and expected result. For UI changes, check both themes and languages. Use synthetic data in screenshots.

The AGA Plus 1.3.0 steering baseline is intentionally pinned. Do not update its hashes to silence a failing test. Keep runtime settings, game logs, personal car links and telemetry out of commits. Use the issue template to report problems.


## Rebuild README artwork

Run from the repository root on Windows with Bahnschrift and Arial Black installed. This generates the banner and diagram locally without connecting to a controller or starting EVO.

```powershell
$files = (Get-ChildItem src/*.cs).FullName
& "$env:windir/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /platform:x64 /target:exe /main:BetaArt /out:BetaArt.exe $files tools/Media.cs
if ($LASTEXITCODE -eq 0) { .\BetaArt.exe }
```

The test run prints a temporary directory containing the simulated interface screenshots.
