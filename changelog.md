#### What's New
On this page you'll find a list of all updates made to Treasure Hunt since it's open-source push on November 11, 2018. The Master branch incorporates all of the changes noted here; therefore, to get the latest version, either pull the latest Master branch or download its zip file.

##### Unreleased — Windows bugfixes

**Windows maintenance and accessibility improvements**

The changes documented in this section were undertaken by Michael Bledig (GitHub: mg-bledig), with AI-assisted development using OpenAI's ChatGPT and Codex.

These changes are part of an independently maintained fork of Treasure Hunt and are not attributed to the original developers.

Full credit for the original game, its design, storyline, audio assets and original implementation remains with its respective creators and contributors.

###### Fixed

- **Poison needle crash.** Fixed a NullReferenceException by validating the guard before applying poison or damage. Existing needle movement and audio cues are preserved. Munawar Bijani documented the original crash on 2 December 2018 in [upstream issue #21](https://github.com/munawarb/Treasure-Hunt/issues/21).

- **TH-01 — Missile destruction of mission objects.** Detonating a remote-controlled missile no longer erases essential map objects such as the control panel. Normal missile damage and destruction still work.
- **TH-02 — Saved-game loading.** The game validates a save before replacing the active session, so invalid, incomplete, or corrupted saves cannot partially overwrite it. DirectSound resources are handled more safely during loading, and an audio failure in the load prompt no longer closes the game. The original save format is supported.
- **TH-02 — Legacy guard record compatibility.** Saved games can load when a defeated, inactive guard is recorded at the map's unused origin. The game preserves that record and continues to reject invalid positions for active guards and negative guard delays.
- **TH-03 — Saved-game writing.** The game writes a complete temporary file before replacing a save slot. Failed writes protect the previous save, and the game cleans up temporary files after handled errors. The original save format and saving sounds remain, including the looped click and success announcement.
- **Map boundary crash.** Fixed a longstanding crash when attempting to leave the playable map, including through a gap in a destroyed perimeter wall. Walking and swimming check destinations before moving, and targeting rejects off-map coordinates. Walls can still be destroyed and players can walk through openings within the map.

**TH-04 — Remote-controlled missile timing (Stage 1)**

- Corrected missile movement timing so positive delay settings correspond more accurately to elapsed seconds rather than Windows timer callback counts.
- Preserved the original missile controls, default delay, maximum speed, movement mechanics and audio cues.
- Prevented nested callbacks from advancing the missile multiple times.
- Improved timing behaviour during pauses, menus and save/load operations.
- Preserved compatibility with the original saved-game format.

This first stage of TH-04 covers missile timing only. Other timing-dependent gameplay systems remain unchanged.

**TH-04 — Mission countdown timing (Stage 2)**

- Corrected elapsed-time accounting for the cloning machine shutdown and final escape countdowns.
- Preserved the original countdown values, mission transitions, beeps, alarm and recorded announcements.
- Kept pauses from advancing the countdowns and prevented nested callbacks from counting time twice.
- Preserved compatibility with the original saved-game format.

**TH-04 — Reflector timing (Stage 3A)**

- The reflector now lasts 48 seconds of eligible gameplay time, close to the measured duration with the previous Windows timer.
- Preserved reflector charges, activation and hit sounds, and the existing loop ending. Loading a save with an active reflector starts a fresh interval while keeping the original save format.

**TH-04 — Supply room restocking (Stage 3)**

- Corrected the supply room's restocking interval to ten minutes of eligible gameplay time, restoring the nominal 600-second interval from the original code. The previous measured interval was approximately 15 minutes and 50 seconds.
- Preserved the initially empty supply room, 45 health packs per restock, five health points per pack, the recorded TSS notification and compatibility with existing saves. Pauses and menus do not advance the clock.
- Native Windows timer testing completed the first restock after 600.004 seconds from the first eligible sample, with 37,889 callbacks and no duplicate restock. Interactive testing on Easy confirmed satisfactory restocking, combat and collection. The other difficulty levels await interactive testing.

During acceptance testing the maintainer also reported increased guard activity in previously quieter areas, making combat more challenging and enjoyable. The cause of this observation has not been established.

**Supply room health pack collection**

- Collected health packs now stay collected when guards move across or die on their former squares. The next scheduled restock replenishes them normally. Each pack still restores five health points and plays the original pickup sound.
- Native compiled regression tests verified collection, guard movement and death, and scheduled replenishment. The maintainer successfully tested the correction during gameplay and completed the mission.

**Supply room restocking and opponent occupancy**

- Restocking replenishes all 45 health packs while preserving living opponent markers, including overlapping guards. Packs become available when the final eligible opponent leaves or dies, and weapon targeting and Audient identification remain accurate.
- Loading a saved game reconstructs unambiguous opponent markers on supply squares while preserving the recorded health-pack terrain, including ambiguous legacy states. The ten-minute restocking interval and original notification remain.
- Native regression tests verified overlapping and controlled guards, movement, deaths, targeting, laser and needle target resolution, Audient identification, repeated restocking and legacy save round trips. Accelerated clock tests verified the approved timing threshold. The maintainer successfully completed interactive gameplay and defeated the giant rat. Further gameplay and other difficulty levels may reveal additional issues.

**TH-04 — Mind controller duration (Stage 3C)**

- The Mental Capacity Breacher now lasts 97 seconds of eligible gameplay time, close to the previously measured 97.43 seconds. The original 61 health-check checkpoints, guard release, death processing, ammunition use and sound cues are preserved.
- Pauses and menus suspend timing. Weapon switching retains the active enchantment and its progress. The original hostile targeting and player vulnerability remain.
- The original save format remains compatible, including completed checkpoint progress. Successful loads start a fresh partial checkpoint interval, and failed loads preserve existing elapsed progress.
- Automated checks passed all 61 checkpoint thresholds on all four difficulty settings. Native Windows timer delivery completed the full duration in 97.015 seconds across 6,125 callbacks. Combat, audio, recruitment, save/load and earlier timing regressions passed, followed by successful interactive acceptance testing.

**TH-04 — Water checkpoint timing (Stage 4A)**

- Underwater health depletion, automatic sinking and surface recovery now share a 1,600 ms elapsed-time checkpoint, preserving the historically experienced pace. The original damage and recovery amounts, maximum depth, swimming sounds and water-exit health restoration remain.
- Pauses, menus and stalled updates do not advance water timing. Successful loading starts a fresh checkpoint interval, while failed loading preserves progress. The original save format remains compatible.
- Native Windows testing measured a previous mean of 1,603.367 ms and a corrected mean of 1,599.923 ms. Automated water mechanics checks passed on all four difficulty settings, along with earlier gameplay regressions.
- Interactive acceptance confirmed shallow and deep damage, sinking to 30 feet, drowning, surface recovery, underwater pause/resume, entry-health restoration, the original low-health radio warning and successful underwater save/load.

**TH-04 — Water-state initialization and saved-game compatibility (Stage 4B)**

- New games and successful loads now initialize swimming inactivity consistently. Loading reconstructs surface resting or submerged status from the existing water flag and saved depth, preserving recovery and underwater damage behaviour.
- Cancelled and failed loads preserve the active water state. The 1,600 ms checkpoint, original save format, swimming mechanics and audio cues are preserved.
- Sixty save/load combinations across all four difficulties passed, along with native load-dialog, new-game and water-audio checks. Three older temporary regression harnesses were unavailable; focused native replacements passed for passage scanning, teleportation and guided-missile detonation.
- Interactive acceptance passed all five scenarios, including surface and submerged saves loaded from opposite states, cancellation while swimming, the breathing cue after resurfacing, and starting a new game after drowning.

**TH-04 — Water terrain and temporary overlay consistency (Stage 4B.1A)**

- Swimming now uses underlying terrain when opponents or active guided missiles temporarily occupy water. Blocked movement no longer incorrectly ends swimming or restores entry health, and missile overlays preserve known water terrain.
- Preserved existing water checkpoints, health and depth behaviour, sound cues and legacy save compatibility.
- Controlled native regressions passed on all four difficulties, including opponent and missile overlays, targeting, detonation and water restoration. The extended 60-case save/load suite and earlier timing and stability checks passed.
- Interactive acceptance confirmed ordinary swimming, diving, resurfacing, leaving water and combat near water.

**TH05-A — Gameplay frame stability**

- Prevented nested timer callbacks from running gameplay while an update is already in progress. The game still processes Windows messages for audio, speech, menus, and dialogs.
- The cause of the original stack-overflow incident remains unconfirmed, and this correction has not been shown to resolve that specific crash.

**TH05-B — Guard recruitment stability**

- Each reinforcement wave now tracks its own quota, so one wave can no longer interfere with another.
- The game processes guard recruitment iteratively in the original depth-first order, eliminating synchronous recruitment recursion while preserving the original reinforcement quotas, combat mechanics and audio sequencing.
- Whether these stability corrections resolve the original stack-overflow incident remains unconfirmed.

**TH05-C1 — Passage scanning stability**

- Removed redundant Windows message processing during the four short directional passage scans. Passage detection and positional audio cues are preserved.

**Opponent occupancy and targeting**

- Corrected opponent markers during movement and relocation, including when James Brutus moves directly onto the player. A square keeps its marker when another living opponent remains there.
- The targeting beeper, gun, laser and sword now agree on whether a living opponent occupies the attack square. The beeper refreshes after opponent movement, and the Audient uses current positions to identify opponents.
- Rebuilt opponent occupancy when loading saved boss encounters. A per-square index keeps cue and Audient lookups efficient.
- Reproduced the underlying targeting defects in public version 4.47. Automated checks and interactive gameplay testing verified the correction, including improved tracking of James Brutus and the giant rat.

**TH05-C2 — Teleport stability**

- Processed consecutive teleports iteratively at constant call-stack depth, preserving random destination selection, legitimate repeat visits, audio cues and arrival effects.
- When the map has no terminating destination, the player stays at the starting position, hears one access-denied cue and regains control.
- Verified with automated tests, native runtime comparisons and interactive gameplay. Sparse destination maps can still take many random draws, and long legitimate chains still play every teleport cue.

**TH05-C3 — Mind controller targeting**

- The mind controller now selects the first eligible living guard on the impact square. Stale markers, dead guards and mission opponents are skipped, so a miss can continue normally without leaving control partly initialized.
- Verified against public 4.47 and the development baseline, with native checks for overlaps, expiration and active-control saves, followed by successful interactive testing.

**TH05-C4 — Guided missile detonation**

- Guards can trigger a guided missile explosion only while the missile is active. Retained coordinates no longer trigger repeat explosions, damage or terrain destruction after a missile is spent.
- Native checks covered active and inactive missiles, overlapping guards, relaunching and save/load. Interactive testing confirmed that valid launches, explosions and combat work as expected.

**TH18 — Error logging reliability**

- Fatal error reports now append timestamped exception details, including inner exceptions and available application context. A temporary log is attempted when the installation log cannot be written.
- The error dialog reports the original exception and tells the player where the log was saved or that neither destination was available.
- Verified with native logging tests, gameplay and save/load regressions, and interactive NVDA checks of both notification outcomes.

**Minefield control centre**

- A guided missile now destroys the minefield when a guard or temporary marker covers the control centre. The existing explosion, flooding and radio sequence runs only once.
- Interactive acceptance passed. Native regression tests covered an empty centre, one guard, overlapping guards, a temporary missile marker and repeat hits.

###### Gameplay balance

- Reduced James Brutus from 7,000 to 3,500 starting HP in both encounters and the giant rat from 7,500 to 4,000 starting HP. This intentional balance change shortens the fights. Existing saves retain each boss's recorded health.

###### Accessibility

- **Audient boundary feedback.** The Audient now announces “You cannot go that way” when directional inspection reaches the map edge. Blind players can identify the boundary before attempting to move. Existing movement, inspection, and targeting cues are preserved.

###### Documentation

- **TH-12 — Remote-controlled missile movement delay.** The manual now explains that increasing the announced number slows the missile, decreasing it speeds the missile up, and zero gives maximum speed. Missile gameplay is unchanged.

##### 4.47 11/30/2018
- The footstep sounds now have a higher volume and are no longer as quiet as they used to be ([#19](../../issues/19))
- When the player presses ENTER on a sound in the "Learn Game Sounds" menu, their last position is retained and the game no longer returns to the top of the sounds menu ([#20](../../issues/20))
- The "Registration" menu option has been removed since the game no longer runs in demo mode ([#18](../../issues/18))

##### 4.46 11/19/2018
- The door alert sound to alert the player of a door in the area is fixed. The alert will no longer be interrupted and then resumed as the player walks away from a door ([#16](../../issues/16))
- The sword no longer swings so rapidly ([#15](../../issues/15))
- Saving and loading games from the main menu works again ([#14](../../issues/14))

##### 4.45 11/18/2018
- If a remote-controlled missile is shot down, the player will hear the explosion no matter how far away the missile is. This will make it obvious that the missile was destroyed ([#12](../../issues/12))
- An issue where pressing the action button while the ammunition count is being read out would fail to decrease the rounds left in the weapon has been fixed ([#13](../../issues/13))
- The game no longer relies on hard-coded frame ticks and now operates on a time elapsed basis with respect to frames. In other words, the game time might look something like `fw = t` where `f` represents the number of frames in the current session and `w` represents the width of each frame in milliseconds. Previously, Treasure Hunt was only accounting for `f` and assumed `w=100`, so the time elapsed formula would look like `100f = t`. This change allows for future adjustments to the frame rate if needed ([#5](../../issues/5))
- The game no longer uses the `Short` type and all `Short` integers have been promoted to `Integer`. This was necessary to prevent arithmetic overflow exceptions especially on account of trackers now using the frame width ([#10](../../issues/10))
- The game loop that was started in the load event handler has been replaced with a timer to control the game loop. This is less resource-intensive ([#11](../../issues/11))
- Treasure Hunt no longer uses `KeyDown` and takes advantage of `DirectInput` through the use of `BPCSharedComponent.dll`, a library I wrote for Three-D Velocity. Keys are now processed in the game loop, making key processing smoother ([#9](../../issues/9))
- The single footstep sound has been replaced with better footstep sounds ([#7](../../issues/7))
- Key presses are handled better now and weapons can be rapid-fired. A lot of the key-handling code was cleaned up ([#6](../../issues/6))
- The game loop is now much cleaner and no longer runs every tenth of a second. The slow frame rate would force the player to slow down so the game could update the state ([#4](../../issues/4))
- When the player holds down an arrow key, the character will move steadily in that direction as opposed to taking only one step ([#3](../../issues/3))

##### 4.42 11/13/2018
- Treasure Hunt now has an auto updater, and the window layout has been fixed ([#2](../../issues/2))
- Exceptions should be logged properly now ([#1](../../issues/1))
