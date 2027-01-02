# Outstanding Windows defects

## Intermittent movement slowdown after Ctrl+L loading

**Status: Deferred.**

After loading slot 2 with Ctrl+L during gameplay, holding an arrow key can result in extremely slow movement and a single unidentified soft ding. Switching away from Treasure Hunt with Alt+Tab and returning restores normal movement. Loading through the game menu has worked normally in manual testing.

One diagnostic run recorded 336 Up Arrow key-down/key-up pairs no more than two milliseconds apart before switching away. The messages reached the main game window, but DirectInput frequently reported the held key as released. Window focus and timer execution remained normal, and the input lock stayed clear. After Alt+Tab, the key produced regular repeat messages and movement returned to its normal pace.

The source of the soft ding and the cause of the abnormal key events remain unconfirmed. It is undetermined whether the behaviour predates the Windows corrections or is a regression. The four trace logs and the diagnostic-only patch were archived outside the source tree in the local `TreasureHunt-KeyboardDiagnostics-Archive` folder.

## Collected health packs can reappear prematurely

**Status: Corrected and tested.**

Collecting a supply-room health pack clears its visible map tile but leaves the underlying terrain tile as a health pack. When a guard walks away from that square, the terrain entry is restored and the same health pack can be collected again before the next scheduled restock.

Reproduced using the compiled gameplay routines in public 4.47 and the current Windows development build. This occupancy and collection defect is independent of the TH-04 supply restocking timer.

Collection now clears both map layers using the existing replacement routine. Native regression tests verified that guard movement and death cannot restore a collected pack prematurely, and that the scheduled refill works. The maintainer accepted the correction after successful interactive gameplay and mission completion. Further gameplay and difficulty-level testing may reveal additional defects.

## Supply restocking can overwrite living guard markers

**Status: Corrected and tested.**

The supply-room restock writes health-pack tiles to both the visible and underlying maps, including squares occupied by living guards. This overwrites their visible occupancy markers. The current opponent index can still retain the living guards at their actual coordinates.

Reproduced in both public 4.47 and the current Windows development build. A correction must preserve the underlying health pack and any legitimate living occupant.

Restocking now uses the existing per-square opponent index to preserve visible living opponent markers while replenishing the underlying packs. Saved supply squares have their unambiguous opponent overlays reconstructed without changing ambiguous underlying health-pack states. Native tests passed for movement, death, overlapping and controlled guards, targeting, Audient identification, repeated batches and legacy save round trips. Accelerated clock tests retained the 600-second threshold. The maintainer accepted the correction after completing the mission, including defeating the giant rat. Additional testing on other difficulty levels remains valuable.

## Potential inconsistency in the patrol guard alert counter (C command)

**Status: Unconfirmed, requires investigation.**

The original documentation describes C as reporting patrol guards on alert. In public 4.47 and the current development version, `sayNumAlert` announces the global `NumAlert` counter, which is maintained by individual guard combat transitions. It does not count all nearby living guards. Hearing zero or two while multiple guards are nearby can be consistent with the documented command.

The legacy save format stores `NumAlert` separately from individual guard fighting states. Loading does not independently reconcile the counter with those states. An inconsistent saved counter could therefore produce an inaccurate announcement. No such inconsistency has yet been reproduced through normal gameplay or established as the cause of the maintainer's observations. Investigate legitimate combat transitions and save/load consistency before proposing a correction. Preserve the documented command semantics.

## Mind controller duration depends on timer callbacks

**Status: Corrected and tested (TH-04 Stage 3C).**

The original callback-based duration measured approximately 97.43 seconds despite its nominal 60-second design. The approved monotonic clock preserves the experienced gameplay with a 97-second duration and 61 original logical checkpoints. Automated thresholds passed on all four difficulties, native timer delivery measured 97.015 seconds, and the maintainer completed interactive acceptance testing. The existing release sequence and hostile targeting remain.

## Mind controller release after premature guard death

**Status: Confirmed, deferred.**

The control effect remains active until its next duration checkpoint if a controlled guard dies before expiration. The guard's death routine can clear its controlled flag before the global control reference is released. Stage 3C deliberately retains the checkpoint-based health check and existing release sequence. Investigate immediate release separately, including listener position, weapon dispatch, death audio, occupancy and accessibility effects.

## Mind controller saved-state validation

**Status: Validation omissions confirmed; gameplay impact unconfirmed.**

The legacy save stores the global control state and checkpoint counter separately from the individual controlled-guard flag. The loader checks the roster index but does not reconcile these states, and does not explicitly reject negative `SControl` values. A negative checkpoint value can extend the effect; inconsistent control flags may cause incorrect behaviour. The Stage 3C clock initializes its transient progress after successful loading, while preserving the existing serialized checkpoint representation. Investigate valid legacy states and safe validation rules separately before altering acceptance criteria.

## Positional audio when the physical player is attacked during mind control

**Status: Requires separate investigation and interactive verification.**

In public 4.47 and the current development version, hostile guards target the player's physical coordinates while the DirectSound listener follows the controlled guard. Player-hit sounds originate at the physical player's position, so the spatial audio perspective may make attacks against the player difficult to monitor while controlling a distant guard. Investigate audibility and directional information using interactive headphone testing. Preserve original hostile targeting, vulnerability, damage and difficulty.

## Listener position after switching weapons during mind control

**Status: Requires separate investigation and interactive verification.**

Switching away from the MCB returns movement control to the physical player while the enchantment remains active. In both versions, `SetC` and related positional audio calculations use the controlled guard's coordinates whenever `IsControling` remains true, even when the MCB is no longer selected. Investigate the resulting listening perspective, directional cues and transition behaviour with interactive headphone testing before proposing a correction. Preserve the existing duration and weapon-switching mechanics.

## Water checkpoint depends on timer callbacks (TH-04 Stage 4A)

**Status: Corrected and tested (TH-04 Stage 4A).**

The original 101-callback checkpoint governs underwater damage, sinking and surface recovery. Dedicated native timer testing of the previous playable version measured a mean of 1,603.367 ms across 14 intervals after the first checkpoint. The approved 1,600 ms monotonic interval measured 1,599.923 ms under the same fixture. The original shared checkpoint sequence, health amounts, depth limits, swimming audio, guard attacks, and unlimited-health behaviour remain. The maintainer confirmed successful interactive testing, including drowning, sinking to 30 feet, surface recovery, underwater pause/resume at 15 feet and 468 HP, restoration of 678 entry HP, the low-health radio warning and successful underwater save/load. Stage 4B remains pending.

## Water state initialization and saved-game compatibility (TH-04 Stage 4B)

**Status: Corrected and tested (TH-04 Stage 4B).**

Public 4.47 and the Windows development version save the player's water flag, depth, health and entry-health value (`WH`), but omit `IsResting` and `DidNotSwim`. They also omit the partial water checkpoint. Previously, identical surface and submerged saves could recover or lose health according to the preceding session's resting flag. Stage 4B resets both transient fields on new-game initialization and reconstructs resting from the saved water flag and zero depth on successful loading, with inactivity initialized to zero. Stage 4A's 1,600 ms clock and fresh partial interval are retained. The original save format is unchanged. Sixty land/surface/submerged save round trips across all four difficulties and three preceding states passed, as did actual new-game initialization after drowning and cancelled/invalid-slot modal load tests. All five interactive scenarios passed: loading surface and submerged states from opposite preceding states, cancellation while swimming, breathing after resurfacing from a loaded underwater save, and starting a new game after drowning.

## Occupied water squares can incorrectly end swimming

**Status: Corrected and tested (TH-04 Stage 4B.1A).**

The original and current `Determine` water-exit test uses the visible grid rather than the underlying terrain. Reinforcement placement can legitimately fall back to the player's square when neighbouring squares are blocked for guards (including water). The guard's marker then overlays the water. A blocked swimming attempt still calls `Determine`, which interprets the marker as dry ground, stops swimming and restores `WH` without the player leaving the square. Reproduced against both pre-Stage 4B and corrected builds at (100,150), with visible tile 10, underlying tile 12 and entry health restored to 678. Stage 4B.1A uses underlying terrain for the water-exit check. Controlled native tests at all four difficulty settings verified that the blocked movement preserves depth, health and fractional checkpoint progress, and that the original movement-related inactivity reset still occurs. Interactive acceptance passed ordinary swimming, diving, resurfacing, leaving water and combat near water. The extended 60-case legacy/new save/load regression suite also passed.

## Guided missile overlays can corrupt underlying terrain

**Status: Water-specific correction tested and approved (TH-04 Stage 4B.1A); dry-land corruption remains confirmed and deferred.**

The final arrival write in `DetermineTile` previously copied an active guided missile marker into the underlying water layer. The approved correction protects known water beneath an active missile at its actual coordinates. Controlled native tests verified preservation of water through missile movement and detonation at all four difficulties. The legacy-format active missile save round trip also passed. A separate native comparison of the prior and corrected builds demonstrated that an active missile marker still replaces underlying empty dry ground (tile 0 becomes 16) when the player arrives from water. The passage-marker fixture retained tile 23 in both builds. Other terrain types require separate investigation and approval before correction.

## Water records can disagree with terrain or depth

**Status: Confirmed legacy compatibility concern; deferred.**

The R return-to-start command relocates a swimming player to (2,103) without reconciling the water state. A subsequent save can legitimately record land coordinates with an active water flag and positive depth. A disposable round trip through the actual serializer and loader preserved depth 15 and 468 HP until existing arrival handling ended swimming and restored 678 entry HP. This is why strict water-flag/terrain validation would risk rejecting legitimate saves. Separately, staged inconsistent records with a dry flag and positive depth are accepted and retain that depth on land; whether legitimate play can create that combination remains unconfirmed. A dry flag on a water square triggers the normal entry sequence and records current health as `WH`. These behaviours were reproduced before and after Stage 4B. Review normalization, terrain transitions and guard detection together before changing validation or gameplay.

## Water exit health restoration and surface recovery overshoot

**Status: Existing behaviour confirmed; design intent requires separate review.**

Leaving water assigns the recorded entry health (`WH`) to the player, potentially restoring damage received from guards during the excursion. Surface recovery adds three points whenever health is below `WH`, so can exceed that value by up to two. Both behaviours predate the Windows modifications and are deliberately preserved in Stage 4A.

## Water idle counter and final-fight fallback

**Status: Existing behaviour confirmed; deferred.**

Certain blocked swimming attempts and manual depth commands reset `DidNotSwim`, just as successful horizontal movement does. Preserve this behaviour unless a specific gameplay correction is approved. Separately, the previously identified final-fight water fallback uses `TX` and `TY`, which can be zero; this remains outside Stage 4A.

## Low-health notification and radio interruption

**Status: Accessibility concern, requires interactive verification.**

`CharDied` issues the original `r16.wav` low-health warning at 30 health points or below and rearms it only above 30. The warning is asynchronous and shares the TSS radio buffer, which is stopped whenever another radio message starts. The warning latch is not serialized or explicitly reset on every new session. Investigate missed or interrupted warnings and save/load effects with audible testing. Retain the original warning and death sequence.

## Remaining projectile and machine proximity timing discrepancies

**Status: Confirmed, pending separate TH-04 review.**

The needle and MCB projectiles still advance after 11 and 21 eligible callbacks, respectively, and the machine proximity check uses 101 callbacks. Based on current native window timer delivery, these correspond to approximately 174 ms, 332 ms and 1.6 seconds. Their established gameplay intervals need independent verification before modernization. Do not change machine blast rules or combat balance.

## Other remaining timing concerns

**Status: Requires separate investigation.**

Guard movement, attacks, disengagement and poison damage depend on difficulty-specific activation passes; changing their scheduling could alter combat effectiveness. Conventional firearm cooldowns use wall-clock time (`DateTime.Now`), while narration and positional buffer creation use `GetTickCount` through `MWait(10)`. Investigate monotonic alternatives and rollover behaviour with appropriate combat and accessibility testing. Held music-volume adjustments are callback-based, and their responsiveness requires separate review. Sound-paced movement and playback completion remain intentional gameplay and accessibility mechanisms.

## Guard attacks across solid terrain and clustered positional cues

**Status: Original implementation behaviour confirmed from public 4.47 source and a captured Stage 4B.1A gameplay incident; design intent and accessibility implications require separate review.**

On 1 January 2027, a paused live process captured after entering the control-panel sequence, activating the reflector and returning with R showed the player at (3,102), 474 health, dry ground, depth zero, reflector active, `WorkedPanel=True`, `DetectRange=3`, `NumAlert=20`, and `HasCalledMore=True`. Twenty-one living guards occupied (2,100), eighteen marked fighting, each with 50 health. Both map layers contained a continuous solid wall across columns 1–5 at row 101. The guards' tile was 10/0 (visible opponent/underlying empty terrain), and the player's tile was 0/0. Two other guards marked fighting remained at (399,396). The snapshot does not establish that those distant guards inflicted damage. The original slot 1 SHA-256 remained A3625B5E1E41FA2D3BEAE5DFFCF6D9F72BE14E423D2FE4B82F49FA1EDAC6F21C. It was an earlier gameplay state, distinct from this live incident.

The original and current `chall.ScanForChar` implement a square coordinate-range test with a depth threshold below ten feet. They do not test intervening terrain, acoustic visibility or line of sight. Ordinary guard activation uses this test for attack cadence; `FinishAttack` applies damage directly through `ReflectHit`, with no separate terrain or target-range check at that point. Bomb detonation uses a fresh coordinate-range test but also ignores intervening walls. Movement has separate terrain checks against walls, closed/locked doors, mines and water. The player's gun, laser and sword require a living opponent on the same square; poison needles and the MCB process intervening tiles and stop at walls or closed/locked doors. Thus hostile attack eligibility and player targeting are asymmetric. The control-panel alarm can raise detection range from one to three and recruit fifteen guards. Public 4.47 has the same distance test, alarm range and asymmetric weapon model. R does not reset the alert or relocate the listener immediately; `OMove_Tick` calls `SetC` on the following eligible frame. The captured location was dry, and Stage 4B.1A changes only water arrival/overlay processing; no dependency on that correction was found.

The original readme (sections 2.2, 2.3, 2.5 and 2.6) describes spotting, same-sector player combat, underwater concealment and door movement/locking. The historical addendum describes guard search and elevated vision during an alarm, reinforcement placement and Audient occlusion. Neither explicitly states that guards can attack through solid walls or that walls provide combat cover. Overlapping guards share the same native sound source coordinates; direction and distance cues therefore cannot distinguish individual guards at that location. The original guard gun and bomb buffers use minimum distance 2, maximum distance 30, without a terrain-occlusion check. `SetC` normally places the listener at the player when mind control is inactive. The dump confirms that mind control was inactive and the player was paused, but the native COM listener position and instantaneous playback coordinates were not independently recoverable from the managed snapshot. Do not infer a listener fault solely from these findings.

Review separately whether detection should remain proximity-based while attacks obey terrain occlusion, with explicit maintainer approval of any resulting balance change. Establish intended door, diagonal/corner, bomb, and boss behaviour before choosing an occlusion policy. Independently assess accessible cues for clusters and opponents separated by walls, including NVDA and stereo listening tests, without reducing reinforcement quotas or replacing audio assets. No combat or positional audio changes are approved by this assessment.

## Mine control centre hidden by an opponent

**Status: Confirmed inherited defect, corrected and interactively accepted.**

The paused game showed a living guard at (140,70). Grid held opponent marker 10 and BGrid retained control centre 18. The missile was nine squares away. The original 4.47 arrival check used only Grid, and the pre-fix executable reproduced the missed destruction in the native test.

RemoteControlMissile now checks BGrid and the existing BlewUpMineControl flag. Explosion damage, flood boundaries, sound effects and radio playback are unchanged. The --minefield regression covers the approach, empty and occupied centres, overlapping guards, a temporary overlay, flooding and repeat prevention. Interactive acceptance passed.

## Other mission tiles under temporary occupants

**Status: Outstanding investigations. These are source-level risks with no confirmed gameplay failure from this audit.**

- DetermineTile reads Grid for treasure, key and control panel arrivals. Check whether a guard can delay these interactions and whether leaving and returning recovers them. A separate panel action already reads BGrid.
- RemoteControlMissile and GExplodeMissile use Grid for mine guard impact and removal. Test whether a covered mine guard can be reached and bypassed.
- DetermineTile uses Grid for individual mine contact. Check whether temporary markers can suppress a mine under normal movement rules.
- CanTeleportTo checks visible terrain. Review covered water, mines and mine guards separately with Stage 4B.1B.
- Machine missile checks already consult both layers. No equivalent omission was found there.

Verify reachable scenarios and intended mission rules before changing any of these checks.
