# Supply room timing verification

Build Treasure Hunt for Debug x86 first. The test uses the actual compiled game methods and native DirectSound from a separate console process. It plays brief game sounds and reads volume settings. Only the explicit save verification modes write disposable round-trip files. The updater is never invoked.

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

## Mind controller timing verification

Use the same compiled harness for Stage 3C.

```powershell
& "$work\SupplyTimingTests.exe" $game $sounds --mind
& "$work\SupplyTimingTests.exe" $game $sounds --mind-live
```

The accelerated tests check all 61 checkpoints, the exact 97-second threshold, the four difficulty settings, activation, death, jitter, stalls, weapon switching, pause, projectile eligibility and nested-frame protection. The native test uses the actual gameplay timer for the full duration, without acquiring the physical keyboard.

For save compatibility tests, use an existing disposable copy of a valid legacy save. The harness creates and removes a separate round-trip file beside that copy.

```powershell
$env:TH_SUPPLY_LEGACY_FIXTURE = (Resolve-Path 'path-to-disposable-copy.ths').Path
& "$work\SupplyTimingTests.exe" $game $sounds --mind-save
```

This verifies preservation of in-memory fractional progress on a failed staged load, initialization on successful loads and round trips at checkpoints 0, 30 and 60.

## Water checkpoint timing verification

The same harness supports the original and modernized water checkpoint mechanisms. Run the native timing and mechanics modes against the preserved pre-Stage 4A executable and the candidate using the same sounds.

```powershell
& "$work\SupplyTimingTests.exe" $game $sounds --water-live
& "$work\SupplyTimingTests.exe" $game $sounds --water-mechanics
```

The native fixture records 15 actual checkpoints for shallow depletion, deep depletion and surface recovery. The mechanics comparison covers all four difficulties, sinking, maximum depth, guard attacks, unlimited health, paced swimming, blocked moves, breath and low-health cues, recovery overshoot and water exit.

Run the clock and save verification modes against the corrected build.

```powershell
& "$work\SupplyTimingTests.exe" $game $sounds --water
$env:TH_SUPPLY_LEGACY_FIXTURE = (Resolve-Path 'path-to-disposable-copy.ths').Path
& "$work\SupplyTimingTests.exe" $game $sounds --water-save
```

These modes check the exact 1,600 ms threshold, the 250 ms safeguard, fractional progress, suspension, projectile eligibility and native nested callbacks. The Stage 4B save mode checks land and depths 0, 1, 10 and 30 against preceding land, surface and submerged states on all four difficulties, including native water and breath buffer playback.

For Stage 4B, also run:

```powershell
& "$work\SupplyTimingTests.exe" $game $sounds --water-new
& "$work\SupplyTimingTests.exe" $game $sounds --water-dialog
```

The new-game mode exercises actual game initialization after drowning. The dialog mode opens the actual Load Game prompt, automatically cancels it and then submits an invalid slot. It dismisses the resulting warning and verifies the complete in-memory water state, fractional checkpoint progress and timer state. Expect the original prompt sounds and temporary dialogs. Use an isolated candidate executable when testing dialogues.
