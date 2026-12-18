# Supply room timing verification

Build Treasure Hunt for Debug x86 first. The test uses the actual compiled game methods and native DirectSound from a separate console process. It plays brief game sounds and reads volume settings. It does not write saves or initiate the updater.

From the repository root in PowerShell:

```powershell
$game = (Resolve-Path 'bin\Debug\th.exe').Path
$sounds = (Resolve-Path 'bin\Debug\sounds').Path
$work = Join-Path $env:TEMP ('TH04-Supply-' + [guid]::NewGuid())
New-Item -ItemType Directory $work | Out-Null
$interop = (Resolve-Path 'bin\Debug\Interop.DxVBLibA.dll').Path
Copy-Item -LiteralPath $interop $work
$source = (Resolve-Path 'Tests\TH04\SupplyTimingTests.cs').Path
& "$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /platform:x86 "/out:$work\SupplyTimingTests.exe" "/r:$interop" /r:System.Windows.Forms.dll $source
if ($LASTEXITCODE -ne 0) { throw 'Test compiler failed.' }
& "$work\SupplyTimingTests.exe" $game $sounds
if ($LASTEXITCODE -ne 0) { throw 'Supply timing test failed.' }
```

The accelerated checks cover consecutive restocks, initial map contents, pickup amount and timer continuity, the TSS cue, fractional jitter, long stalls, suspension and the legacy progress range.

To run the full native Windows timer test, allow at least ten minutes:

```powershell
& "$work\SupplyTimingTests.exe" $game $sounds --live
```

The live test runs the game's actual timer and outer frame dispatcher with a stationary fixture outside the supply room. The first batch must contain 45 packs at or after 600 seconds of eligible time, followed by no duplicate notification.
